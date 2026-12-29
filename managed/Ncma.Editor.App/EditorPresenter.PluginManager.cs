using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Gui;
using Ncma.Platform;

namespace Ncma.Editor.App;

// Share the modal input barrier with trusted extensions, never their grants.
internal sealed unsafe partial class EditorPresenter
{
    private const int PluginRows = 6, PluginDetailRows = 10;
    private bool _pluginManagerOpen;
    private PluginSettingsSession? _pluginSession;
    private PluginWriteReview? _pluginReview;
    private PluginDraft? _pluginDraft => _pluginSession?.Draft;
    private int _pluginIndex, _pluginTab, _pluginDetailPage;
    private string _pluginProblem = "";
    private string[] _pluginLines = [];
    private bool _pluginMore;
    private int _localSourcePage;
    private int _pluginDependencyPage;
    private int _pluginProfileIndex;
    private Func<PluginRestartRequest, PluginActivationEvidence>? _restartPlugins;

    // Only the trusted owner of a stopped composition may provide this bridge.
    // The default editor can inspect the plan but never loads project DLLs.
    internal void BindPluginRestartHost(Func<PluginRestartRequest, PluginActivationEvidence>? restart)
    {
        _pluginSession?.CancelRestart();
        _restartPlugins = restart;
    }
    private string _localNotice = "";

    // Host-only observations. Do not deserialize evidence from the selected authoring project.
    internal void ObservePluginBuild(PluginBuildReceipt receipt)
    {
        (_pluginSession ?? throw new InvalidOperationException("plugin_project_missing")).ObserveBuild(receipt);
        RefreshPluginPage();
    }

    internal void ObservePluginRuntime(PluginActivationEvidence observation)
    {
        (_pluginSession ?? throw new InvalidOperationException("plugin_project_missing")).ObserveActivation(observation);
        RefreshPluginPage();
    }

    internal void DrainPluginCompilation()
    {
        if (_pluginSession is not { Compiling: true } session) return;
        session.CancelCompilation();
        session.PumpCompilation();
        if (session.Compiling) throw new InvalidOperationException("plugin_compiler_draining");
    }

    private bool ApplyPluginManager(ActionView action, double value)
    {
        if (_pluginSession?.Compiling == true && action.Kind != "extensions_plugins_compile_cancel") return true;
        if (action.Kind != "extensions_plugins_open" &&
            (!_pluginManagerOpen || !ReferenceEquals(action.Operation, _pluginDraft))) return true;
        try
        {
            _pluginProblem = "";
            _localNotice = "";
            if (_authoring != null && action.Kind is not ("extensions_plugins_close" or "extensions_plugins_reset")) _authoring.RequireCurrent(_authoring.Stamp);
            HandlePluginAction(action, value);
        }
        catch (Exception e) when (e is IOException or ArgumentException or InvalidDataException or
            UnauthorizedAccessException or InvalidOperationException or System.Text.Json.JsonException or
            BadImageFormatException or System.Xml.XmlException)
        {
            _pluginReview = null;
            if (action.Kind.StartsWith("extensions_plugins_selection_", StringComparison.Ordinal))
                _pluginSession?.CancelSelection();
            else if (action.Kind.StartsWith("extensions_plugins_restart_", StringComparison.Ordinal))
                _pluginSession?.CancelRestart();
            else if (action.Kind.StartsWith("extensions_plugins_install_", StringComparison.Ordinal))
                _pluginSession?.CancelInstallation();
            else if (action.Kind.StartsWith("extensions_plugins_validate_", StringComparison.Ordinal))
                _pluginSession?.CancelValidation();
            else if (action.Kind.StartsWith("extensions_plugins_compile_", StringComparison.Ordinal))
                _pluginSession?.CancelCompilation();
            else if (action.Kind.StartsWith("extensions_plugins_offline_", StringComparison.Ordinal))
                _pluginSession?.CancelPreparation();
            else _pluginSession?.CancelReview();
            _pluginProblem = e switch
            {
                ManifestException m => $"{m.Code}  ·  {m.File}  ·  {m.Field}",
                PluginConflict conflict => $"{conflict.Code}  ·  {string.Join(" → ", conflict.Chain)}",
                InvalidOperationException { Message: "plugin_external_dependencies_unsupported" }
                    => "离线配方仅支持独立插件。跨插件依赖和外部能力尚未接入，未准备。",
                InvalidOperationException { Message: "plugin_preparation_expired" } => "本次审批已超时，请重新审阅离线依赖。",
                InvalidOperationException { Message: "plugin_compile_expired" } => "编译审批已过期，请重新审阅。",
                InvalidOperationException { Message: "plugin_validation_expired" } => "验证审批已过期，请重新审阅。",
                InvalidOperationException { Message: "plugin_install_expired" } => "安装审批已过期，请重新审阅。",
                InvalidOperationException { Message: "plugin_selection_expired" or "plugin_restart_expired" }
                    => "审批已过期，请重新审阅。",
                InvalidOperationException { Message: "plugin_selection_duplicate" } => "项目已有同名插件，未替换。",
                InvalidOperationException { Message: "plugin_selection_unverified" } => "引用扫描不完整或发布配置存在冲突，不能登记。",
                IOException { Message: "plugin_selection_occupied" } => "已有未引用的插件设置文件，不会覆盖。请先核对项目设置。",
                InvalidOperationException { Message: "plugin_restart_receipt_required" } => "缺少本会话核验过的安装记录，不能仅凭磁盘文件启动。",
                InvalidOperationException { Message: "plugin_restart_configuration" } => "已安装模块的配置与所选发布配置不一致。",
                InvalidOperationException { Message: "plugin_install_exists" } => "目标已有安装或未完成的文件，不会覆盖。请检查目录。",
                InvalidOperationException { Message: "plugin_install_changed" or "plugin_install_ambiguous" or "plugin_install_source_overlap" }
                    => "安装位置已变化、路径不唯一或与源码冲突，已停止安装。",
                IOException { Message: "plugin_install_modified" or "plugin_install_missing" or "plugin_install_extra" }
                    => "安装目录、产物或回执与计划不一致，不可沿用。",
                IOException { Message: "plugin_validation_modified" } => "验证目录或回执已变化，请重新验证产物。",
                InvalidOperationException { Message: "plugin_compile_changed" } => "编译环境、输出或输入已改变，旧审批失效。",
                IOException { Message: "plugin_compilation_modified" or "plugin_compilation_extra" or "plugin_compilation_missing" }
                    => "编译目录或回执与原记录不一致，不能沿用该结果。",
                InvalidOperationException { Message: "plugin_preparation_changed" or "plugin_preparation_stale" }
                    => "依赖、工具或目录身份已变化，请重新审阅。",
                InvalidOperationException { Message: "plugin_net8_pack_missing" } => "缺少本地 .NET 8 引用包，无法离线准备。",
                BadImageFormatException or System.Xml.XmlException => "本机引用包损坏或清单格式无效。",
                InvalidOperationException { Message: "plugin_template_exists" } => "Plugins/Combat 已存在，未覆盖。请检查目录或选择本地插件。",
                InvalidOperationException { Message: "plugin_local_id_collision" } => "项目已有同名插件，不允许覆盖或替代。",
                InvalidOperationException { Message: "plugin_source_changed" } => "源码或来源身份已改变，请重新选择并审阅。",
                InvalidOperationException { Message: "plugin_local_unexpected_file" } => "目录含未支持的文件，请选择只含插件清单、许可和已声明源码的独立目录。",
                InvalidOperationException { Message: "plugin_local_incomplete" } => "请检查 LICENSE.txt 及清单声明的模块目录是否齐全。",
                InvalidOperationException { Message: "plugin_local_version" } => "本地源码要求插件清单 v2，最低宿主 API 为 1.0.0。",
                InvalidOperationException { Message: "plugin_local_scope" or "plugin_local_module_shape" or "plugin_local_runtime_required" }
                    => "请提供独立的 C# Runtime 模块；可加 Editor 和 Test，各类型最多一个，不接受原生模块。",
                InvalidOperationException op when op.Message.StartsWith("plugin_", StringComparison.Ordinal) => op.Message,
                _ => "操作失败，请核对项目文件和访问权限。 " + e.GetType().Name
            };
        }
        if (_pluginManagerOpen) RefreshPluginPage();
        _generation = checked(_generation + 1);
        return true;
    }

    private void HandlePluginAction(ActionView action, double value)
    {
        var session = _pluginSession;
        switch (action.Kind)
        {
            case "extensions_plugins_open":
                _showExtensions = _pluginManagerOpen = true;
                _activeMenu = -1;
                _toolsOverlay = _showPreferences = false;
                if (_authoring != null && (session == null || !session.IsSelectionCurrent && !UnsavedPlugins))
                {
                    _pluginSession = _authoring.OpenPlugins(_authoring.Stamp);
                    _pluginProfileIndex = Math.Max(0, _pluginSession.Saved.Profiles.Select(p=>p.ProfileId).ToList().IndexOf(_authoring.Profile.ProfileId));
                }
                break;
            case "extensions_plugins_close":
                _showExtensions = _pluginManagerOpen = false;
                session?.CancelReview();
                _pluginReview = null;
                break;
            case "extensions_plugins_pick":
                if (_pluginDraft is { RestartRequired: true } || session?.LocalReview is not null) break;
                string? file = _authoring?.FilePath ?? filePicker?.Invoke(LocalFileKind.OpenAuthoringProject);
                if (file is null) break;
                workspace.Owner.Workflows?.SelectPluginProject(null);
                session?.CancelReview();
                _pluginSession = null;
                _pluginSession = _authoring == null ? new(file) : _authoring.OpenPlugins(_authoring.Stamp);
                _pluginTab = _pluginIndex = _pluginDetailPage = 0;
                _pluginProfileIndex = Math.Max(0, _pluginSession.Saved.Profiles.Select(p=>p.ProfileId).ToList()
                    .IndexOf(_authoring?.Profile.ProfileId ?? ""));
                break;
            case "extensions_plugins_template":
                if (_page?.Play is not null) break;
                session!.ReviewCombatTemplate();
                _localSourcePage = 0;
                break;
            case "extensions_plugins_local":
                if (_page?.Play is not null) break;
                string? manifest = filePicker?.Invoke(LocalFileKind.OpenPluginManifest);
                if (manifest is null) break;
                session!.ReviewLocal(manifest);
                _localSourcePage = 0;
                break;
            case "extensions_plugins_read":
                session!.MarkRead(session.LocalReview!, _localSourcePage);
                if (session.ReviewedPages < session.LocalReview!.Pages.Length) _localSourcePage++;
                break;
            case "extensions_plugins_browse":
                _localSourcePage = action.Index;
                break;
            case "extensions_plugins_capture":
                if (_page?.Play is not null) break;
                var source = session!.LocalReview!;
                session.ConfirmLocal(source);
                if (source.IsTemplate)
                    _localNotice = "已新建 Plugins/Combat。未注册或启用；请选择其中的 Combat.ncplugin 审阅本地源码。";
                break;
            case "extensions_plugins_offline_plan":
                if (_page?.Play is not null) break;
                session!.ReviewPreparation((PluginPreparationConfiguration)action.Index);
                _pluginDependencyPage = 0;
                break;
            case "extensions_plugins_offline_page":
                _pluginDependencyPage = action.Index;
                break;
            case "extensions_plugins_offline_cancel":
                session!.CancelPreparation();
                break;
            case "extensions_plugins_offline_confirm":
                if (_page?.Play is not null) break;
                session!.ConfirmPreparation(session.PreparationReview!);
                break;
            case "extensions_plugins_offline_verify":
                if (_page?.Play is not null) break;
                session!.VerifyPreparation(session.Prepared!);
                _localNotice = "已复核来源、工具链、文件集合及回执。本次核对不授权编译。";
                break;
            case "extensions_plugins_compile_plan":
                if (_page?.Play is null) session!.ReviewCompilation();
                break;
            case "extensions_plugins_compile_confirm":
                if (_page?.Play is null) session!.ConfirmCompilation(session.CompilationReview!);
                break;
            case "extensions_plugins_compile_cancel":
                session!.CancelCompilation();
                break;
            case "extensions_plugins_compile_verify":
                if (_page?.Play is not null) break;
                session!.VerifyCompilation(session.Compilation!);
                _localNotice = "编译记录及产物已复核。本次复核未运行或安装插件。";
                break;
            case "extensions_plugins_validate_plan":
                if (_page?.Play is null) session!.ReviewValidation();
                break;
            case "extensions_plugins_validate_confirm":
                if (_page?.Play is null) session!.ConfirmValidation(session.ValidationReview!);
                break;
            case "extensions_plugins_validate_cancel":
                session!.CancelValidation();
                break;
            case "extensions_plugins_validate_verify":
                if (_page?.Play is not null) break;
                session!.VerifyValidation(session.Validation!);
                _localNotice = "已确认验证回执及其输入未变，原检查结论不变。";
                break;
            case "extensions_plugins_install_plan":
                if (_page?.Play is null) session!.ReviewInstallation();
                break;
            case "extensions_plugins_install_confirm":
                if (_page?.Play is null) session!.ConfirmInstallation(session.InstallationReview!);
                break;
            case "extensions_plugins_install_cancel":
                session!.CancelInstallation();
                break;
            case "extensions_plugins_install_verify":
                if (_page?.Play is not null) break;
                session!.VerifyInstallation(session.Installation!);
                _localNotice = "已复核安装文件、回执与输入。项目选择未改变。";
                break;
            case "extensions_plugins_selection_plan":
                if (_page?.Play is null) session!.ReviewSelection();
                break;
            case "extensions_plugins_selection_cancel":
                session!.CancelSelection();
                break;
            case "extensions_plugins_selection_confirm":
                if (_page?.Play is not null) break;
                var selected = session!.ConfirmSelection(session.SelectionReview!);
                _pluginIndex = session.Saved.Saved.Length - 1;
                _pluginTab = _pluginDetailPage = 0;
                _localNotice = $"已登记 {selected.PluginId}，默认关闭。备份：{selected.BackupFile}";
                break;
            case "extensions_plugins_restart_profile":
                if (_authoring == null && action.Index >= 0 && action.Index < session!.Saved.Profiles.Length)
                    _pluginProfileIndex = action.Index;
                break;
            case "extensions_plugins_restart_plan":
                if (_page?.Play is null && action.Index >= 0 && action.Index < session!.Saved.Profiles.Length &&
                    (_authoring == null || session.Saved.Profiles[action.Index].ProfileId == _authoring.Profile.ProfileId))
                    session.ReviewRestart(session.Saved.Profiles[action.Index].ProfileId);
                break;
            case "extensions_plugins_restart_cancel":
                session!.CancelRestart();
                break;
            case "extensions_plugins_restart_confirm":
                if (_page?.Play is not null || _restartPlugins is not { } restart) break;
                ObservePluginRuntime(restart(session!.ConfirmRestart(session.RestartReview!)));
                _localNotice = "已复核新运行会话的激活证据。";
                break;
            case "extensions_plugins_workflow_bind":
            case "extensions_plugins_workflow_unbind":
                if (_page?.Play is not null) break;
                workspace.Owner.Workflows!.SelectPluginProject(action.Kind == "extensions_plugins_workflow_bind" ? session : null);
                break;
            case "extensions_plugins_suggestion_accept":
            case "extensions_plugins_suggestion_decline":
                if (_page?.Play is not null || session is null || workspace.Owner.Workflows is not { } workflows ||
                    workflows.PendingPluginSuggestion() is not { } suggestion || suggestion.RequestId != action.Object) break;
                bool accept = action.Kind == "extensions_plugins_suggestion_accept";
                workflows.ReviewPluginSuggestion(suggestion, session, accept);
                if (!accept) break;
                if (suggestion.Operation == "plugin.create.propose") _localSourcePage = 0;
                else if (suggestion.Operation == "build.request")
                {
                    _pluginProfileIndex = session.Saved.Profiles.Select(p => p.ProfileId).ToList().IndexOf(suggestion.Target);
                    _localNotice = "已选择配置 " + suggestion.Target + "，尚未构建。";
                }
                else { _pluginTab = 2; _pluginDetailPage = 0; }
                break;
            case "extensions_plugins_scan":
                workspace.Owner.Workflows?.SelectPluginProject(null);
                session!.Scan();
                if (_gameEvidence != null) session.TryObserveExport(_gameEvidence);
                _pluginIndex = _pluginDetailPage = 0;
                _pluginTab = 3;
                break;
            case "extensions_plugins_review":
            case "extensions_plugins_undo":
                _pluginReview = session!.Prepare(action.Kind == "extensions_plugins_undo");
                _pluginTab = 2;
                _pluginDetailPage = 0;
                break;
            case "extensions_plugins_confirm":
                if (_pluginReview is null || _pluginMore || _page?.Play is not null) return;
                session!.Commit(_pluginReview);
                _pluginReview = null;
                _pluginTab = _pluginDetailPage = 0;
                break;
            case "extensions_plugins_cancel":
                session!.CancelReview();
                _pluginReview = null;
                _pluginDetailPage = 0;
                break;
            case "extensions_plugins_reset":
                session!.Reset();
                _pluginDetailPage = 0;
                break;
            case "extensions_plugins_select":
                _pluginIndex = action.Index;
                _pluginTab = _pluginDetailPage = 0;
                break;
            case "extensions_plugins_change":
                if (value is not (0 or 1)) return;
                var id = session!.Draft.Saved[action.Index].Manifest.Id;
                session.Set(id, value == 1);
                _pluginIndex = action.Index;
                _pluginTab = 2;
                _pluginDetailPage = 0;
                break;
            case "extensions_plugins_tab":
                _pluginTab = action.Index;
                _pluginDetailPage = 0;
                break;
            case "extensions_plugins_page":
                _pluginDetailPage = action.Index;
                break;
            default: throw new InvalidOperationException("plugin_manager_intent_invalid");
        }
    }

    private void RefreshPluginPage()
    {
        _pluginLines = [];
        _pluginMore = false;
        var draft = _pluginReview?.Draft ?? _pluginDraft;
        if (draft is null || draft.Saved.IsEmpty) return;
        var page = PluginDetails(draft, draft.Saved[_pluginIndex]).SelectMany(Chunks)
            .Skip(_pluginDetailPage * PluginDetailRows).Take(PluginDetailRows + 1).ToArray();
        _pluginMore = page.Length > PluginDetailRows;
        _pluginLines = _pluginMore ? page[..PluginDetailRows] : page;
    }

    private IEnumerable<string> PluginDetails(PluginDraft draft, PluginChoice choice)
    {
        var m = choice.Manifest;
        static string Version(Ncma.Extensions.ExtensionVersion v) => $"{v.Major}.{v.Minor}.{v.Patch}";
        static string State(bool on) => on ? "启用" : "停用";
        if (_pluginTab == 0)
        {
            string source = choice.Source switch { PluginSource.Project => "项目", PluginSource.Engine => "引擎",
                PluginSource.Shared => "共享", _ => "第三方" };
            yield return $"{m.Id}   ·   {Version(m.Version)}   ·   {source}   ·   最低 API {Version(m.MinimumHostApi)}";
            var session = _pluginSession!;
            yield return $"项目期望：{State(choice.Enabled)}    草稿：{State(draft.Enabled(m.Id))}";
            if (session.PendingRestart(m.Id)) yield return "状态：待重启或重新组合，尚未确认生效";
            if (!session.Stale && session.Runtime is { } actual)
            {
                var row = actual.Rows.Single(r => r.Id == m.Id);
                yield return $"运行配置 {actual.ProfileId}    实际激活：{row.Active}    注册类型：{row.TypesRegistered}";
            }
            else yield return "运行状态：未连接或证据已失效";
            if (!session.Stale && session.Build is { } build)
            {
                var row = build.Rows.Single(r => r.Id == m.Id);
                yield return $"构建 {build.ProfileId}    编译：{row.Compilation}    入包：{row.Packaged?.ToString() ?? "未核实"}";
                yield return $"回执 {build.BuildId:D}    {row.Reason}";
            }
            else yield return "上次构建载荷：无可核实回执    ·    当前按 L1 功能开关审阅，未验证裁剪";
            yield return $"声明：{m.File}    许可：{m.License}";
            foreach (var module in m.Modules)
                yield return $"{module.Scope}  /  {module.Id}  →  {module.BuildUnit}" +
                    (module.NativeAbi is { } abi ? $"    ABI {abi}" : "");
            foreach (var dep in m.Required) yield return $"必需  {dep.Id}   {Version(dep.Minimum)} – {Version(dep.Maximum)}";
            foreach (var dep in m.Optional) yield return $"可选  {dep.Id}   {Version(dep.Minimum)} – {Version(dep.Maximum)}";
            foreach (var cap in m.Requires) yield return "需要能力  " + cap;
            foreach (var cap in m.Provides) yield return "提供能力  " + cap;
        }
        else if (_pluginTab == 3)
        {
            if (_pluginSession!.Domains.IsEmpty) yield return "点击扫描引用，读取项目声明的脚本和资产目录。不会执行代码。";
            foreach (var domain in _pluginSession.Domains)
                yield return $"{domain.Domain}    文件 {domain.Files}    引用 {domain.References}    {(domain.Complete ? "已检查" : "未核实")}";
            foreach (var issue in _pluginSession.Issues) yield return $"{issue.Domain}  ·  {issue.Code}  ·  {issue.File}";
        }
        else if (_pluginTab == 1)
        {
            var impact = draft.Inspect(m.Id);
            yield return $"反向引用 {impact.References.Length} 项    ·    受影响插件 {impact.AffectedPlugins.Length} 个";
            foreach (var id in impact.AffectedPlugins) yield return "连带影响  " + id;
            foreach (var use in impact.References)
                yield return $"{(use.Strong ? "强引用" : "提示")}  {use.PluginId}  ←  {use.File}  {use.Field}  {use.ObjectId:D}";
        }
        else
        {
            yield return $"草稿变更 {draft.Changes.Length} 项    ·    已知冲突 {draft.Conflicts.Length} 项";
            foreach (var c in draft.Changes) yield return $"{c.Id}   {State(c.Before)} → {State(c.After)}";
            foreach (var problem in draft.Conflicts)
            {
                yield return problem.Message;
                foreach (var candidate in problem.Candidates) yield return "候选  " + candidate;
            }
            foreach (var p in draft.Profiles)
            {
                yield return p.File;
                if (p.PreviousProblem is { } old) yield return "原配置冲突：" + old.Message;
                if (p.Problem is { } issue) yield return "草稿冲突：" + issue.Message;
                if (p.Comparable)
                {
                    foreach (var id in p.Added) yield return "+ 新增  " + id;
                    foreach (var id in p.Removed) yield return "− 移除  " + id;
                }
                if (p.After is { } plan)
                    foreach (var edge in plan.Edges)
                        yield return $"依赖  {edge.Consumer} → {edge.Dependency}  [{edge.Reason}]";
            }
        }
    }

    private void BuildPluginManager(float width, float height, ref ulong label)
    {
        var draft = _pluginDraft;
        void Button(ulong key, string title, string intent, int index = 0, bool enabled = true, Visual style = Visual.Default)
            => AddStyled(GuiItemKind.Button, 87, key, title, new("extensions_plugins_" + intent,
                Index: index, Operation: draft), enabled: enabled, visual: style);

        BeginProjectDialog(431, "插件管理器", "作者项目  /  v2", width, height);
        Button(2, _authoring == null ? "选择项目…" : "重新读取当前项目", "pick", enabled: _pluginReview is null && _pluginSession?.LocalReview is null &&
            _pluginSession?.PreparationReview is null && _pluginSession?.ValidationReview is null &&
            _pluginSession?.InstallationReview is null &&
            _pluginSession?.SelectionReview is null && _pluginSession?.RestartReview is null &&
            _pluginSession?.CompilationReview is null && _pluginSession?.Compiling != true &&
            (_authoring != null || filePicker is not null) && draft?.RestartRequired != true, style: Visual.Primary);
        Line(); Button(3, "撤销全部草稿", "reset", enabled: _pluginReview is null && draft?.RestartRequired == true);
        Line(); Button(4, "关闭", "close", enabled: _pluginSession?.Compiling != true);
        if (_pluginProblem.Length != 0) Note(ref label, BoundMessage(_pluginProblem, 460), Visual.Error);
        if (draft is null)
        {
            Note(ref label, "选择 .ncmaproject 查看插件。不会切换当前项目或执行插件代码。", Visual.Heading);
            Note(ref label, "支持 v2 作者项目；开发版 Player 的 v1 配置不在这里修改。");
            if (filePicker is null) Note(ref label, "当前宿主未提供本地文件选择器。", Visual.Warning);
            End();
            return;
        }
        var session = _pluginSession!;
        Note(ref label, $"{BoundMessage(draft.Name, 80)}   ·   {draft.Saved.Length} 个插件   ·   {draft.Profiles.Length} 份发布配置", Visual.Heading);
        if (_authoring != null)
        {
            Note(ref label, BoundMessage(_authoring.Profile.ProfileId + "    ·    " + SavedState() + "    ·    " + _authoring.Root,780));
            if (draft.Saved.Any(p => p.Manifest.Id == NetworkPluginId))
                Note(ref label, "game.network 的启停和运行请打开 项目 → 项目配置与联网试验。", Visual.Muted);
        }
        if (session.Stale || !session.IsSelectionCurrent) Note(ref label, "输入已失效，请放弃草稿后重新扫描。若替换失败，请先核对设置目录中的备份。", Visual.Error);
        if (session.RecoveryName is { } backup)
            Note(ref label, $"请检查备份和暂存文件：{backup}，未自动重试。", Visual.Warning);
        if (session.AttemptedPreparation is { } failed)
        {
            Note(ref label, "依赖准备未完成，如有残留已保留，请检查：", Visual.Warning);
            foreach (var line in Chunks(System.Text.Json.JsonSerializer.Serialize(failed))) Note(ref label, line);
        }
        if (session.Compiling)
        {
            Note(ref label, "正在编译模块   ·   " + session.CurrentModule, Visual.Heading);
            if (session.StoppingReason is { } reason)
                Note(ref label, $"已停止后续步骤，正在等待进程退出：{reason}", Visual.Warning);
            Note(ref label, "编译全部进程退出前保留输入句柄。取消不会强行结束进程。");
            Button(40, "取消编译", "compile_cancel", enabled: session.StoppingReason is null);
            End();
            return;
        }
        if (session.AttemptedValidation is { } unfinished)
            foreach (var line in Chunks("请核对验证目录：" + System.Text.Json.JsonSerializer.Serialize(unfinished)))
                Note(ref label, line, Visual.Warning);
        if (session.SelectionReview is { } selection)
        {
            Note(ref label, $"登记到项目   ·   {selection.Installation.Plan.PluginId}   ·   默认关闭", Visual.Heading);
            Note(ref label, selection.FirstSelection
                ? "首次登记：新建 Settings/Plugins.json，在项目声明中加入引用，保留项目原件。"
                : "追加到 Settings/Plugins.json，保留设置原件，不修改其他插件的选择。");
            Note(ref label, "不会启用、加载或重启。开关需单独审阅。", Visual.Warning);
            foreach (string line in Chunks(selection.Installation.RelativeManifest)) Note(ref label, line);
            Note(ref label, $"已核对 {selection.Profiles.Length} 份配置   ·   安装回执 {selection.Installation.ReceiptSha256}");
            Note(ref label, "候选项目   " + selection.ProjectSha256);
            Note(ref label, "候选设置   " + selection.SettingsSha256);
            Note(ref label, "登记计划   " + selection.Fingerprint);
            Button(51, "取消", "selection_cancel");
            Line(); Button(52, session.SelectionExpired ? "审批已过期" : "确认登记（默认关闭）", "selection_confirm",
                enabled: !session.SelectionExpired && _page?.Play is null, style: Visual.Primary);
            End();
            return;
        }
        if (session.RestartReview is { } launch)
        {
            Note(ref label, $"重启前复核   ·   {launch.ProfileId}", Visual.Heading);
            Note(ref label, "启动计划   " + launch.Fingerprint);
            foreach (var id in launch.StartupOrder) Note(ref label, "启动   " + id);
            foreach (var lib in launch.Libraries) Note(ref label, $"{lib.File}   ·   {lib.Sha256}");
            if (_restartPlugins is null) Note(ref label, "当前宿主未接入受信启动器。仅可查看计划，不会执行。", Visual.Warning);
            Button(56, "返回", "restart_cancel");
            Line(); Button(57, session.RestartExpired ? "审批已过期" : "确认启动新组合", "restart_confirm",
                enabled: !session.RestartExpired && _restartPlugins is not null && _page?.Play is null, style: Visual.Primary);
            End();
            return;
        }
        if (session.AttemptedInstallation is { } incomplete)
            foreach (var line in Chunks("请核对安装目录：" + System.Text.Json.JsonSerializer.Serialize(incomplete)))
                Note(ref label, line, Visual.Warning);
        if (session.InstallationReview is { } install)
        {
            var input = install.Validation.Plan.Compilation.Plan.Preparation.Plan;
            Note(ref label, $"项目插件安装   ·   {install.PluginId}   /   {install.Version}   /   {input.Configuration}", Visual.Heading);
            Note(ref label, "只新建此目录，不覆盖已有安装。不写项目设置，不启用、不重启、不加载。", Visual.Warning);
            Note(ref label, "排除测试模块、源码、框架引用和编译日志。失败时保留现场。");
            foreach (var line in Chunks("安装位置：" + System.Text.Json.JsonSerializer.Serialize(install.OutputDirectory)))
                Note(ref label, line);
            Note(ref label, "验证回执   " + install.Validation.ReceiptSha256);
            Note(ref label, "安装计划   " + install.Fingerprint);
            Note(ref label, $"共 {install.Files.Length} 个文件   ·   {install.Files.Sum(f => f.Bytes)} 字节   ·   另写 installation.json");
            foreach (var file in install.Files)
            {
                foreach (string line in Chunks($"{file.Path}   ·   {file.Bytes} 字节")) Note(ref label, line);
                Note(ref label, "SHA-256   " + file.Sha256);
            }
            Button(48, "取消审阅", "install_cancel");
            Line(); Button(47, session.InstallationExpired ? "审批已过期" : "仅确认本次安装", "install_confirm",
                enabled: !session.InstallationExpired && _page?.Play is null, style: Visual.Primary);
            Note(ref label, $"审批有效期 {PluginInstallationReview.LifetimeSeconds} 秒。");
            End();
            return;
        }
        if (session.ValidationReview is { } check)
        {
            var compiled = check.Compilation;
            var source = compiled.Plan.Preparation.Plan;
            Note(ref label, $"静态验证   ·   {source.PluginId}   /   {source.Configuration}", Visual.Heading);
            Note(ref label, "检查 DLL 身份、实际引用、原生互操作和模块初始化器。仅写入验证回执。");
            Note(ref label, "不加载插件、不执行测试、不安装。静态检查不能保证代码运行安全。", Visual.Warning);
            Note(ref label, "编译回执   " + compiled.ReceiptSha256);
            Note(ref label, "验证计划   " + check.Fingerprint);
            foreach (var module in compiled.Modules)
            {
                Note(ref label, $"{module.Id}   ·   {module.Assembly!.Path}");
                Note(ref label, "SHA-256   " + module.Assembly.Sha256);
            }
            foreach (var line in Chunks("输出目录：" + System.Text.Json.JsonSerializer.Serialize(check.OutputDirectory)))
                Note(ref label, line);
            Button(44, "取消审阅", "validate_cancel");
            Line(); Button(43, session.ValidationExpired ? "审批已过期" : "仅批准静态验证", "validate_confirm",
                enabled: !session.ValidationExpired && _page?.Play is null, style: Visual.Primary);
            Note(ref label, $"审批有效期 {PluginValidationReview.LifetimeSeconds} 秒。");
            End();
            return;
        }
        if (session.CompilationReview is { } build)
        {
            var input = build.Preparation.Plan;
            Note(ref label, $"独立编译审批   ·   {input.PluginId}   /   {input.Configuration}   /   net8.0", Visual.Heading);
            Note(ref label, $"本机 SDK {input.Sdk}   ·   编译器运行时 {build.CompilerRuntime}   ·   框架引用 {input.ReferenceCount} 个");
            Note(ref label, "仅编译受检副本，生成 DLL 与本地诊断文件。不会运行测试、安装或启用插件。", Visual.Warning);
            Note(ref label, "准备回执   " + build.Preparation.ReceiptSha256);
            Note(ref label, "工具环境   " + build.EnvironmentStamp);
            Note(ref label, "编译计划   " + build.Fingerprint);
            foreach (var module in build.Modules)
            {
                Note(ref label, $"{module.Scope}   ·   {module.ModuleId}   /   {module.Sources.Length} 个源文件", Visual.Default);
                Note(ref label, "生成   " + module.Assembly);
                foreach (var dependency in module.References) Note(ref label, "引用   " + dependency);
            }
            Note(ref label, "输出目录：");
            foreach (var line in Chunks(System.Text.Json.JsonSerializer.Serialize(build.OutputDirectory))) Note(ref label, line);
            Button(40, "取消审阅", "compile_cancel");
            Line(); Button(39, session.CompilationExpired ? "审批已过期" : "仅批准本次编译", "compile_confirm",
                enabled: !session.CompilationExpired && _page?.Play is null, style: Visual.Primary);
            Note(ref label, $"审批有效期 {PluginCompilationReview.LifetimeSeconds} 秒。编译超时后不再启动后续模块。");
            End();
            return;
        }
        if (session.CompilationFailure is { } failure) Note(ref label, "编译未完成   ·   " + failure, Visual.Error);
        if (session.AttemptedCompilation is { } attempted)
            foreach (var line in Chunks("请核对编译目录：" + System.Text.Json.JsonSerializer.Serialize(attempted)))
                Note(ref label, line, Visual.Warning);
        if (session.PreparationReview is { } request)
        {
            bool expired = session.PreparationExpired;
            Note(ref label, $"离线依赖审批   ·   {request.PluginId}   /   {request.Configuration}   /   net8.0", Visual.Heading);
            Note(ref label, "仅写入捕获副本、框架引用和回执。不联网、不执行代码、不批准编译或安装。", Visual.Warning);
            Note(ref label, $"SDK {request.Sdk}   ·   Microsoft.NETCore.App.Ref {request.PackVersion}   ·   {request.ReferenceCount} 个引用");
            Note(ref label, "捕获  " + request.CaptureDigest);
            Note(ref label, "计划  " + request.Fingerprint);
            Note(ref label, "目标目录：");
            foreach (var line in Chunks(System.Text.Json.JsonSerializer.Serialize(request.OutputDirectory))) Note(ref label, line);
            const int rows = 4;
            int total = request.Tools.Length + request.Inputs.Length;
            int pages = (total + rows - 1) / rows;
            Note(ref label, $"工具与输入清单   {_pluginDependencyPage + 1} / {pages}");
            for (int i = _pluginDependencyPage * rows; i < Math.Min(total, (_pluginDependencyPage + 1) * rows); ++i)
            {
                bool tool = i < request.Tools.Length;
                var item = tool ? request.Tools[i] : request.Inputs[i - request.Tools.Length];
                foreach (var line in Chunks((tool ? "[只读工具] " : "") + item.Path + "   ·   " + item.Bytes + " B"))
                    Note(ref label, line, Visual.Default);
                Note(ref label, item.Sha256);
            }
            Button(33, "上一页", "offline_page", _pluginDependencyPage - 1, _pluginDependencyPage > 0);
            Line(); Button(34, "下一页", "offline_page", _pluginDependencyPage + 1, _pluginDependencyPage + 1 < pages);
            Line(); Button(35, "取消准备", "offline_cancel");
            Line(); Button(36, expired ? "审批已过期" : "仅批准离线准备", "offline_confirm",
                enabled: !expired && _page?.Play is null, style: Visual.Primary);
            Note(ref label, $"计划仅 {PluginPreparationReview.LifetimeSeconds} 秒内有效，取消后可重新发起。");
            End();
            return;
        }
        if (session.LocalReview is { } local)
        {
            var part = local.Pages[_localSourcePage];
            Note(ref label, (local.IsTemplate ? "新建模板   /   Plugins/Combat" : "本地来源   /   仅捕获到当前会话") +
                $"   ·   {local.PluginId}   ·   {local.Paths.Length} 个文件", Visual.Heading);
            foreach (var line in Chunks(local.SourceLabel)) Note(ref label, line);
            Note(ref label, local.IsTemplate ? "将新建目录并写入下列文件，不覆盖已有文件。失败时保留已创建的内容。"
                : "仅阅读并保留副本。不授权还原、编译、安装或执行；运行可信 C# 代码不受沙箱隔离。", Visual.Warning);
            Note(ref label, $"{part.Role}   ·   {part.File}   ·   {part.Bytes} 字节");
            Note(ref label, "SHA-256   " + part.Sha256);
            Note(ref label, $"UTF-8 / JSON 转义文本    {_localSourcePage + 1} / {local.Pages.Length} 页    已读 {session.ReviewedPages} 页");
            for (int offset = 0; offset < part.Text.Length; offset += 80)
                Note(ref label, part.Text.Substring(offset, Math.Min(80, part.Text.Length - offset)), Visual.Default);
            Button(25, "上一页", "browse", _localSourcePage - 1, _localSourcePage > 0);
            Line(); Button(26, "下一页", "browse", _localSourcePage + 1,
                _localSourcePage < session.ReviewedPages && _localSourcePage + 1 < local.Pages.Length);
            Line(); Button(27, "已读本页", "read", enabled: _localSourcePage == session.ReviewedPages);
            Line(); Button(28, "取消审阅", "cancel");
            Line(); Button(29, local.IsTemplate ? "确认新建模板" : "确认捕获副本", "capture",
                enabled: session.ReviewedPages == local.Pages.Length && _page?.Play is null, style: Visual.Primary);
            End();
            return;
        }
        if (_pluginReview is null)
        {
            bool ready = session.CanReviewLocal && _page?.Play is null;
            Button(23, "新建战斗模板", "template", enabled: ready);
            Line(); Button(24, "审阅本地插件…", "local", enabled: ready && filePicker is not null);
            if (_localNotice.Length != 0) Note(ref label, _localNotice, Visual.Success);
            if (_page?.Play is not null && draft.Saved.IsEmpty) Note(ref label, "请先停止 Play 再审阅本地来源。", Visual.Warning);
            if (session.ReviewedSource is { } captured)
            {
                Note(ref label, $"{captured.PluginId}   ·   已捕获 {captured.Files.Length} 个文件", Visual.Success);
                Note(ref label, "捕获摘要  " + captured.Digest);
                if (session.Prepared is { } prepared)
                {
                    Note(ref label, $"上次离线准备  {prepared.Plan.Configuration}  ·  {prepared.Plan.ReferenceCount} 个框架引用");
                    Note(ref label, "回执 SHA-256  " + prepared.ReceiptSha256);
                    foreach (var line in Chunks(System.Text.Json.JsonSerializer.Serialize(prepared.Plan.OutputDirectory)))
                        Note(ref label, line);
                    Button(37, "复核准备结果", "offline_verify", enabled: ready);
                    Line(); Button(38, "审阅编译计划", "compile_plan", enabled: ready);
                    if (session.Compilation is { } result)
                    {
                        Note(ref label, result.Succeeded ? "编译通过，尚未运行测试" : "编译未通过   ·   " + result.Status,
                            result.Succeeded ? Visual.Success : Visual.Error);
                        foreach (var row in result.Modules)
                            Note(ref label, $"{row.Id}   ·   {row.Status}   ·   {row.Diagnostic ?? row.Assembly?.Path ?? "—"}");
                        Note(ref label, "编译回执   " + result.ReceiptSha256);
                        foreach (var line in Chunks(System.Text.Json.JsonSerializer.Serialize(result.Plan.OutputDirectory))) Note(ref label, line);
                        Button(41, "复核编译结果", "compile_verify", enabled: ready);
                        if (result.Succeeded)
                        {
                            Line(); Button(42, "审阅产物验证", "validate_plan", enabled: ready);
                        }
                        if (session.Validation is { } report)
                        {
                            Note(ref label, report.Succeeded ? "静态验证通过" : "静态验证未通过",
                                report.Succeeded ? Visual.Success : Visual.Error);
                            foreach (var row in report.Modules)
                                Note(ref label, $"{row.Scope}   ·   {row.Id}   ·   " +
                                    (row.Diagnostic ?? $"通过，实际引用 {row.References.Length} 项"),
                                    row.Diagnostic is null ? Visual.Default : Visual.Error);
                            Note(ref label, "验证回执   " + report.ReceiptSha256);
                            foreach (var line in Chunks(System.Text.Json.JsonSerializer.Serialize(report.Plan.OutputDirectory)))
                                Note(ref label, line);
                            Button(45, "复核验证回执", "validate_verify", enabled: ready);
                            if (session.Installation is { } installed)
                            {
                                Note(ref label, "已安装到项目，未更改插件选择或加载状态。", Visual.Success);
                                foreach (string line in Chunks(installed.RelativeManifest)) Note(ref label, line);
                                Note(ref label, "安装回执   " + installed.ReceiptSha256);
                                Button(49, "复核安装结果", "install_verify", enabled: ready);
                            Line(); Button(50, "登记到项目…", "selection_plan", enabled: ready);
                            }
                            else if (report.Succeeded)
                            {
                                Line(); Button(46, "审阅安装计划", "install_plan", enabled: ready);
                            }
                        }
                    }
                }
                else
                {
                    Button(31, "审阅 Debug 依赖", "offline_plan", (int)PluginPreparationConfiguration.Debug, ready);
                    Line(); Button(32, "审阅 Release 依赖", "offline_plan", (int)PluginPreparationConfiguration.Release, ready);
                }
                Line();
                Button(30, "放弃本次捕获", "cancel");
            }
            else if (!draft.Profiles.IsEmpty && !draft.Saved.IsEmpty)
            {
                _pluginProfileIndex = Math.Clamp(_pluginProfileIndex, 0, draft.Profiles.Length - 1);
                var profile = draft.Profiles[_pluginProfileIndex];
                Note(ref label, $"启动配置  {profile.ProfileId}    ·    {_pluginProfileIndex + 1}/{draft.Profiles.Length}");
                Button(53, "上一配置", "restart_profile", _pluginProfileIndex - 1, _authoring == null && _pluginProfileIndex > 0);
                Line(); Button(54, "下一配置", "restart_profile", _pluginProfileIndex + 1, _authoring == null && _pluginProfileIndex + 1 < draft.Profiles.Length);
                Line(); Button(55, "重启前复核", "restart_plan", _pluginProfileIndex, ready && draft.IsConsistent);
                if (!draft.IsConsistent) Note(ref label, "请先扫描引用并解决冲突。");
            }
        }
        if (workspace.Owner.Workflows is { } workflows && session.CanReviewLocal && _pluginReview is null &&
            _page?.Play is null && session.ReviewedSource is null && session.RestartReview is null)
        {
            if (workflows.PluginSource is null)
            {
                Button(58, "纳入工作流审阅", "workflow_bind", enabled: draft.IsConsistent && !session.Domains.IsEmpty);
                Line(); Note(ref label, "需先扫描。切换将撤销已有工作流授权，随后请单独审阅受众和计划。");
            }
            else
            {
                Button(59, "解除工作流关联", "workflow_unbind");
                Line(); Note(ref label, "关闭本窗口保留关联，授权限时 60 秒。建议不会直接写入或构建。");
                if (workflows.PendingPluginSuggestion() is { } suggestion)
                {
                    Note(ref label, $"待审建议  {suggestion.Operation}  ·  {suggestion.Target}", Visual.Heading);
                    Note(ref label, $"连接 {suggestion.Connection:D}  ·  请求 {suggestion.RequestId:D}");
                    Note(ref label, "工作流 SHA256 " + suggestion.PlanHash);
                    AddStyled(GuiItemKind.Button, 87, 60, suggestion.Operation == "build.request" ? "选择配置" : "转为本地草稿",
                        new("extensions_plugins_suggestion_accept", suggestion.RequestId, Operation: draft), visual: Visual.Primary);
                    Line(); AddStyled(GuiItemKind.Button, 87, 61, "拒绝",
                        new("extensions_plugins_suggestion_decline", suggestion.RequestId, Operation: draft));
                }
            }
        }
        if (draft.Saved.IsEmpty)
        {
            Note(ref label, "此项目未配置可选插件。编辑器核心、项目管理和恢复入口始终可用。");
            End();
            return;
        }
        if (_pluginReview is { } review)
        {
            Note(ref label, (review.Undo ? "撤销上次写入" : "应用开关草稿") + "  ·  仅替换 Settings/Plugins.json，保留原文件备份。", Visual.Warning);
            Note(ref label, $"项目  {review.Draft.ProjectId:D}   ·   不会热卸载，需重启或重新组合。");
            Note(ref label, "目标 SHA-256  " + review.ExpectedHash);
            foreach (var line in _pluginLines) Note(ref label, line, Visual.Default);
            Pages();
            Button(20, "取消审阅", "cancel"); Line();
            Button(21, review.Undo ? "确认恢复原配置" : "确认写入配置", "confirm",
                enabled: !_pluginMore && _page?.Play is null, style: Visual.Primary);
            End();
            return;
        }

        Button(17, "扫描引用", "scan", enabled: !draft.RestartRequired);
        Line(); Button(18, "审阅应用", "review", enabled: session.CanApply && _page?.Play is null);
        Line(); Button(19, "撤销上次写入", "undo", enabled: session.CanUndo && _page?.Play is null);
        if (_page?.Play is not null) Note(ref label, "请先停止 Play 再写入项目设置。", Visual.Warning);
        if (draft.RestartRequired) Note(ref label, "草稿未写入。重新扫描前请先撤销草稿。", Visual.Warning);
        if (!draft.Unverified.IsEmpty)
            Note(ref label, "未核实：" + string.Join(" / ", draft.Unverified) + "。请先扫描或查看扫描结果。", Visual.Warning);
        if (session.LastWrite is { } receipt)
            Note(ref label, (receipt.Undo ? "已撤销" : "已写入") + "  ·  备份  Settings/" + receipt.BackupName, Visual.Success);

        int start = _pluginIndex / PluginRows * PluginRows;
        for (int i = start; i < Math.Min(start + PluginRows, draft.Saved.Length); i++)
        {
            var item = draft.Saved[i];
            bool on = draft.Enabled(item.Manifest.Id);
            Add(GuiItemKind.Checkbox, 87, (ulong)i + 100, "启用",
                new("extensions_plugins_change", Index: i, Operation: draft), number: on ? 1 : 0, max: 1);
            Line();
            Button((ulong)i + 200, BoundMessage(item.Manifest.DisplayName, 52) +
                (on != item.Enabled ? "    ·   已修改" : ""), "select", i,
                style: i == _pluginIndex ? Visual.ActiveTab : Visual.Tab);
        }
        if (draft.Saved.Length > PluginRows)
        {
            Button(5, "上一组", "select", start - PluginRows, start > 0);
            Line(); Button(6, "下一组", "select", start + PluginRows, start + PluginRows < draft.Saved.Length);
        }
        string[] tabs = ["插件信息", "反向引用", $"变更审阅  {draft.Conflicts.Length} 项冲突", "扫描结果"];
        for (int i = 0; i < tabs.Length; i++)
        {
            if (i > 0) Line();
            Button((ulong)i + 10, tabs[i], "tab", i, style: _pluginTab == i ? Visual.ActiveTab : Visual.Tab);
        }
        foreach (var line in _pluginLines) Note(ref label, line, Visual.Default);
        Pages();
        End();

        void Pages()
        {
            if (_pluginDetailPage == 0 && !_pluginMore) return;
            Button(15, "上一页", "page", _pluginDetailPage - 1, _pluginDetailPage > 0);
            Line(); Button(16, "下一页", "page", _pluginDetailPage + 1, _pluginMore);
        }
    }
}
