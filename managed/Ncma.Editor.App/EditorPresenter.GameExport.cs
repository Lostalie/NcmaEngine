using System.Text;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Gui;
using Ncma.Platform;
using Ncma.Runtime;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private bool _exportOpen;
    private ExportLaunch? _previousTrial;
    private bool _trialHistorical;
    private static readonly string[] GraphicsTargets = ["Direct3D11", "Vulkan", "OpenGL"];
    private GameExportWorkspace? _export;
    private ExportOptions? _exportOptions;
    private int _exportProfile, _exportPage;
    private string[] _exportLines = [];
    private string _exportIssue = "";
    private AndroidReview? _androidReview;
    private AndroidBuildTools? _androidTools;
    private string _androidTarget = "", _androidNotice = "";
    private MiniGameReview? _miniReview;
    private MiniGameBuildTools? _miniTools;
    private string _miniTarget = "", _miniNotice = "";

    private void SelectProduct(int index)
    {
        var profile = _export!.Profiles[index];
        _exportProfile = index;
        _exportOptions = new(profile.ProfileId, "");
        ClearExport();
    }

    private void ClearExport()
    {
        if (_previousTrial != null) _trialHistorical = true;
        ResetGameReview();
        if (_authoring != null && _export != null && !_export.IsSelectionCurrent) _export = null;
        _export?.Discard();
        _exportPage = 0;
        _androidReview = null;
        _androidTools = null;
        _androidNotice = "";
        _miniReview = null;
        _miniTools = null;
        _miniNotice = "";
        _exportLines = [];
    }

    private bool ApplyGameExport(ActionView action, string text)
    {
        const string release = "extensions_export_release_";
        if (action.Kind.StartsWith(release, StringComparison.Ordinal))
        {
            if (!_exportOpen || _export == null || _page?.Play != null) return true;
            try
            {
                _exportIssue = "";
                ReleaseIntent(action.Kind[release.Length..], text, action.Operation);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                if (!GameBusy) { _gameCancel?.Dispose(); _gameCancel = null; }
                _exportIssue = BoundMessage(error.Message, 480);
            }
            _generation = checked(_generation + 1);
            return true;
        }
        if (GameBusy) return true;
        if (action.Kind is "extensions_export_mini_stage" or "extensions_export_mini_build")
        {
            if (!_exportOpen || _miniReview == null || !ReferenceEquals(action.Operation,_miniReview)) return true;
        }
        else if (action.Kind is "extensions_export_android_stage" or "extensions_export_android_build")
        {
            if (!_exportOpen || _androidReview == null || !ReferenceEquals(action.Operation,_androidReview)) return true;
        }
        else if (action.Kind != "extensions_export_open" && (!_exportOpen || !ReferenceEquals(action.Operation, _exportOptions)))
            return true;
        if (_page?.Play is not null && action.Kind != "extensions_export_close") return true;
        try
        {
            _exportIssue = "";
            var options = _exportOptions;
            switch (action.Kind)
            {
                case "extensions_export_open":
                    if (HasAuthoringDraft || _showExtensions) break;
                    _exportOpen = _showExtensions = true;
                    _activeMenu = -1;
                    _showPreferences = _toolsOverlay = false;
                    ClearExport();
                    if (_authoring != null) OpenCurrentExport();
                    break;
                case "extensions_export_close":
                    _exportOpen = _showExtensions = false;
                    ClearExport();
                    break;
                case "extensions_export_pick":
                    if (_authoring != null) { ClearExport(); OpenCurrentExport(); break; }
                    if (filePicker?.Invoke(LocalFileKind.OpenAuthoringProject) is not { } file) break;
                    ClearExport();
                    _export = null;
                    _exportOptions = null;
                    _export = new(file);
                    int releaseIndex = _export.Profiles.Select(p => p.Purpose).ToList().IndexOf(BuildPurpose.Release);
                    SelectProduct(Math.Max(0, releaseIndex));
                    break;
                case "extensions_export_profile":
                    ChangeProduct(action.Index);
                    break;
                case "extensions_export_renderer":
                    if ((uint)action.Index >= GraphicsTargets.Length) break;
                    ClearExport();
                    _exportOptions = options! with { Renderer = GraphicsTargets[action.Index], UseNeutralView = false };
                    break;
                case "extensions_export_migrate":
                    if (_export?.Plan?.Render.RequiresMigration != true) break;
                    ClearExport();
                    _exportOptions = options! with { UseNeutralView = !options!.UseNeutralView };
                    if (_authoring != null) RequireSaved();
                    _exportLines = DescribePlan(_export.Preflight(_exportOptions)).Select(line => BoundMessage(line, 512)).ToArray();
                    break;
                case "extensions_export_mode":
                    ClearExport();
                    _exportOptions = options! with { RuntimeMode =
                        (options!.RuntimeMode ?? _export!.Profiles[_exportProfile].RuntimeMode.Value) == "SelfContained"
                            ? "FrameworkDependent" : "SelfContained" };
                    break;
                case "extensions_export_brand":
                case "extensions_export_output":
                    ClearExport();
                    if (Encoding.UTF8.GetByteCount(text) > 1000 || text.Any(char.IsControl)) throw new ArgumentException("export_field_budget");
                    _exportOptions = action.Kind == "extensions_export_output" ? options! with { OutputDirectory = text } :
                        options! with { DisplayName = text.Length == 0 ? null : text };
                    break;
                case "extensions_export_entry":
                    ClearExport();
                    var scenes = _export!.Profiles[_exportProfile].Scenes.Value;
                    _exportOptions = options! with { StartupScene = scenes[action.Index] };
                    break;
                case "extensions_export_mini_target":
                    ClearExport();
                    if (text.Length>512 || text.Any(char.IsControl)) throw new ArgumentException("minigame_target_path");
                    _miniTarget=text;
                    break;
                case "extensions_export_mini":
                    ClearExport();
                    if (_authoring != null) RequireSaved();
                    var profileId = _export!.Profiles[_exportProfile].ProfileId;
                    var mini = _miniTarget.Length==0 ? new MiniGameTarget(profileId,"wechat",1) :
                        MiniGameTarget.Read(_miniTarget);
                    if (mini.Profile!=profileId) throw new InvalidDataException("请先选择小游戏目标对应的发布配置。");
                    _miniReview=_export.ReviewMiniGame(mini,options!.OutputDirectory);
                    try { _miniTools=MiniGameBuildTools.Discover(); }
                    catch (Exception e) when (e is not OutOfMemoryException)
                    {
                        _miniNotice="仅可导出构建输入。"+BoundMessage(e.Message,300);
                    }
                    break;
                case "extensions_export_mini_stage":
                case "extensions_export_mini_build":
                    if (_authoring != null) RequireSaved();
                    var approved = _miniReview!;
                    if (_miniTarget.Length!=0 && MiniGameTarget.Read(_miniTarget)!=approved.Target)
                        throw new InvalidOperationException("小游戏目标已变化，请重新预检。");
                    if (action.Kind=="extensions_export_mini_build")
                    {
                        if (_miniTools==null) throw new InvalidOperationException("请重新核对小游戏工具链。");
                        var cancel=new CancellationTokenSource();
                        try { _buildingMiniGame=_export!.BuildMiniGame(approved,approved.Hash,_miniTools,cancel.Token); }
                        catch { cancel.Dispose(); throw; }
                        _gameCancel=cancel;
                        _miniReview=null;
                        _miniTools=null;
                        _miniNotice="";
                        break;
                    }
                    _export!.StageMiniGame(approved,approved.Hash);
                    ClearExport();
                    _miniNotice="已导出小游戏构建输入。使用 Build-MG1.ps1 打包，核对摘要 " + approved.Hash;
                    break;
                case "extensions_export_android_target":
                    ClearExport();
                    if (text.Length>512 || text.Any(char.IsControl)) throw new ArgumentException("android_target_path");
                    _androidTarget=text;
                    break;
                case "extensions_export_android":
                    ClearExport();
                    if (_authoring != null) RequireSaved();
                    var selected = _export!.Profiles[_exportProfile];
                    var target = _androidTarget.Length==0 ? AndroidTarget.Default(_export.ProjectId,selected) :
                        AndroidTarget.Read(_androidTarget);
                    if (target.Profile!=selected.ProfileId) throw new InvalidDataException("请先选择目标配置对应的发布配置。");
                    _androidReview=_export.ReviewAndroid(target,options!.OutputDirectory);
                    try { _androidTools=AndroidBuildTools.Discover(target); }
                    catch (Exception e) when (e is not OutOfMemoryException)
                    {
                        _androidNotice=(target.Scene3D ? "暂时无法构建 3D 包。" : "仅可导出构建输入。")+BoundMessage(e.Message,300);
                    }
                    break;
                case "extensions_export_android_stage":
                case "extensions_export_android_build":
                    if (_authoring != null) RequireSaved();
                    var reviewed=_androidReview!;
                    if (_androidTarget.Length!=0 && AndroidTarget.Read(_androidTarget)!=reviewed.Target)
                        throw new InvalidOperationException("目标配置已变化，请重新预检。");
                    if (action.Kind=="extensions_export_android_build")
                    {
                        if (_androidTools==null) throw new InvalidOperationException("请重新核对 Android 工具链。");
                        var stop=new CancellationTokenSource();
                        try { _buildingAndroid=_export!.BuildAndroid(reviewed,reviewed.Hash,_androidTools,stop.Token); }
                        catch { stop.Dispose(); throw; }
                        _gameCancel=stop;
                        _androidReview=null;
                        _androidTools=null;
                        _androidNotice="";
                        break;
                    }
                    _export!.StageAndroid(reviewed,reviewed.Hash);
                    ClearExport();
                    _androidNotice="已生成构建输入。用 Build-Android.ps1 核对以下摘要后生成测试 APK。";
                    _androidNotice+="  " + reviewed.Hash;
                    break;
                case "extensions_export_preview":
                    ClearExport();
                    if (_authoring != null) RequireSaved();
                    var plan = _export!.Preflight(options!);
                    _exportLines = DescribePlan(plan).Select(line => BoundMessage(line, 512)).ToArray();
                    break;
                case "extensions_export_page": _exportPage = action.Index; break;
                case "extensions_export_clear": ClearExport(); break;
            }
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or InvalidDataException
            or System.Text.Json.JsonException or InvalidOperationException or NotSupportedException or PluginConflict)
        {
            ClearExport();
            _exportIssue = BoundMessage(e.Message, 480);
        }
        _generation = checked(_generation + 1);
        return true;
    }

    private IEnumerable<string> DescribePlan(ExportPlan plan)
    {
        var p = plan.Profile;
        yield return $"编辑器预览 DX11    /    目标 {plan.Render.Backend}    /    {plan.TargetRecipe}";
        yield return "设备要求    " + plan.Render.Backend.Requirement() + "    ·    实机能力由独立 Player 核验";
        yield return $"画面提供者    {plan.Render.PluginId}    →    {plan.Render.BuildUnit}";
        foreach (var demand in plan.Graphics)
            yield return $"{demand.File}    ·    {demand.Profile}  蒙皮 {demand.Skinning}  高质量阴影 {demand.HighShadows}  后处理 {demand.PostProcessing}";
        if (_export!.DependenciesReview is { } reviewed)
        {
            yield return "设备特性    " + reviewed.Graphics.Required;
            yield return "程序摘要    " + reviewed.Graphics.Programs;
            foreach (var item in reviewed.Graphics.Files) yield return $"图形文件    {item.Path}  ·  {item.Bytes:N0} B  {item.Sha256}";
        }
        yield return "计划 SHA256  " + plan.Hash;
        yield return $"输入  {plan.Inputs.Length} 项 · {plan.InputBytes:N0} B   |   " +
            (plan.Previous is null ? "所选原始数据估计（不含宿主）" : "上次实测包体") + $" {plan.EstimatedBytes:N0} B";
        yield return $"窗口  {p.Window.Value.Width} × {p.Window.Value.Height}   {p.Quality.Value}   ·   存档槽 {p.DataSlot}   ·   " +
            (p.Distributable ? "发布" : p.Probes ? "负载测试" : "开发");
        yield return $"视图 {plan.Render.View}   ·   Box2D {plan.Physics.Box2D}   ·   Jolt {plan.Physics.Jolt}";
        foreach (var scene in p.Scenes.Value) yield return $"场景    {scene}" + (p.StartupScene.Value == scene ? "   ·   入口" : "");
        for (int i = 0; i < p.Levels.Length; i++)
        {
            var level = p.Levels[i];
            yield return $"关卡    {level.Id}   →   scene-{i:D3}.ncruntime   /   {level.Scene}";
            var selection = plan.LevelViews[i];
            if (selection.Camera is { } camera) yield return $"相机    {camera:D}";
            if (selection.UiDocument is { } ui) yield return $"界面    {ui:D}";
            if (level.Aliases.Length > 0) yield return "兼容旧关卡    " + string.Join(" / ", level.Aliases);
            foreach (var point in level.Checkpoints)
                yield return $"检查点    {point.Id}   →   {point.ObjectId:D}" +
                    (point.Aliases.IsEmpty ? "" : "    兼容 " + string.Join(" / ", point.Aliases));
        }
        foreach (var dynamicAsset in p.DynamicAssets.Value) yield return "动态资源    " + dynamicAsset;
        foreach (var excluded in p.ExcludePlugins.Value) yield return "明确排除    " + excluded;
        foreach (var provider in plan.Closure.Providers) yield return $"能力    {provider.Key}    ←    {provider.Value}";
        foreach (var problem in plan.Diagnostics) yield return "阻断  " + problem;
        foreach (var root in plan.Closure.Roots) yield return $"保留  {root.PluginId} ← {root.Kind} · {root.File} · {root.Field}";
        foreach (var edge in plan.Closure.Edges) yield return $"依赖  {edge.Consumer} → {edge.Dependency} · {edge.Reason}";
        foreach (var plugin in plan.Plugins) yield return $"{plugin.Id}  {plugin.Version}  {plugin.Source}   ·   许可 {plugin.License}   {plugin.ManifestSha256}";
        foreach (var unit in plan.Units) yield return "运行单元  " + unit.Id + "  ←  " + string.Join(", ", unit.Dependencies);
        foreach (var tool in plan.ToolUnits) yield return "仅构建工具  " + tool;
        foreach (var added in plan.AddedModules) yield return "+ " + added;
        foreach (var removed in plan.RemovedModules) yield return "− " + removed;
        foreach (var link in _export!.Dependencies) yield return $"资源  {link.Consumer} → {link.Dependency} · {link.Reason}";
        yield return "上次成品  " + (plan.Previous?.Identity ?? "首次发布");
        if (plan.RequiresScriptCompilation) yield return "脚本待编译核验  ·  编译和引用检查完成前不得运行";
        yield return "输入 SHA256  " + plan.InputHash;
        yield return "配方 SHA256  " + plan.RecipeHash;
        foreach (var input in plan.Inputs) yield return $"{input.Length:N0} B · {input.Sha256}  {input.File}";
    }

    private void BuildGameExport(float width, float height, ref ulong label)
    {
        var options = _exportOptions;
        ActionView Act(string name, int index = 0) => new("extensions_export_" + name, Index: index, Operation: options);
        void Button(ulong key, string name, string intent, bool enabled = true, int index = 0, Visual visual = Visual.Default) =>
            AddStyled(GuiItemKind.Button, 88, key, name, Act(intent, index), enabled: enabled, visual: visual);

        BeginProjectDialog(432, "构建设置", "Windows x64   /   Android   /   小游戏   /   编辑器预览 DX11", width, height);
        PollGameExport();
        if (GameBusy)
        {
            if (_exportIssue.Length > 0) Note(ref label, _exportIssue, Visual.Error);
            GameReleasePanel(ref label);
            End(); return;
        }
        Button(2, _authoring == null ? "选择作者项目…" : "重新读取当前项目", "pick", _authoring != null || filePicker is not null, visual: Visual.Primary);
        Line(); Button(3, "关闭", "close");
        Line(); Add(GuiItemKind.Button, 88, 34, "包体对比…", new("extensions_diagnosis_packages", Operation: options));
        if (_exportIssue.Length > 0) Note(ref label, _exportIssue, Visual.Error);
        if (_export is null || options is null)
        {
            Note(ref label, "选择 v2 .ncmaproject，检查已保存的场景、插件与发布配置。工作区未保存的改动不会进入成品。");
            End(); return;
        }

        if (_authoring != null) Note(ref label, BoundMessage(SavedState() + "    ·    " + _authoring.Root, 780));
        var profiles = _export.Profiles;
        var p = profiles[_exportProfile];
        Note(ref label, $"{_export.Name}    /    {p.ProfileId} · {p.Purpose}  {_exportProfile + 1}/{profiles.Length}", Visual.Heading);
        Button(4, "上一配置", "profile", _exportProfile > 0, _exportProfile - 1);
        Line(); Button(5, "下一配置", "profile", _exportProfile + 1 < profiles.Length, _exportProfile + 1);
        Line(); Button(6, (options.RuntimeMode ?? p.RuntimeMode.Value) == "SelfContained" ? "自包含" : "框架依赖", "mode");
        string selectedBackend = options.Renderer ?? p.Renderer.Value;
        Note(ref label, "目标后端    " + selectedBackend + "    ·    更改后需重新构建并试跑，编辑器始终使用 DX11");
        for (int i = 0; i < GraphicsTargets.Length; i++)
        {
            if (i > 0) Line();
            Button(checked((ulong)(40+i)), GraphicsTargets[i], "renderer", GraphicsTargets[i] != selectedBackend, i);
        }
        if (_export.Plan?.Render.RequiresMigration == true)
        {
            Note(ref label, "旧画面提供者固定使用 DX11。本次可将内置提供者映射到 ncma.render.view.v1，项目与插件清单保留原样。", Visual.Warning);
            Button(43, options.UseNeutralView ? "撤销本次适配" : "确认仅为本次构建适配", "migrate");
        }
        if (_previousTrial is { } trial)
        {
            var info = trial.Graphics;
            Note(ref label, $"{(_trialHistorical ? "历史试跑" : "本次试跑")}    编辑器 DX11    请求 {info?.Requested ?? "未知"}    实际 {info?.Actual ?? "未创建设备"}    {trial.Reason}",
                trial.Passed ? Visual.Heading : Visual.Warning);
            if (GraphicsBackends.FailureGuidance(info?.FailedStage) is { } guidance)
                Note(ref label, guidance, Visual.Warning);
            if (info?.Adapter != null) Note(ref label, BoundMessage($"{info.Adapter}    API {info.ApiVersion}    驱动 {info.Driver}", 480));
        }
        string entry = options.StartupScene ?? p.StartupScene.Value;
        Note(ref label, $"入口  {BoundMessage(entry, 240)}    /    {p.Configuration.Value}");
        if (p.Scenes.Value.Length > 1 && p.Purpose != BuildPurpose.LowSpec)
            Button(7, "切换入口", "entry", true, (p.Scenes.Value.IndexOf(entry) + 1) % p.Scenes.Value.Length);
        Note(ref label, "默认品牌  " + p.Brand.Value.DisplayName + "   ·   图标  " + BoundMessage(p.Icon ?? "引擎默认", 160));
        Add(GuiItemKind.Text, 88, 8, "游戏名称（留空沿用配置）", Act("brand"), options.DisplayName ?? "");
        Add(GuiItemKind.Text, 88, 9, "游戏输出目录（绝对路径）", Act("output"), options.OutputDirectory);
        Button(10, "只读预检", "preview", options.OutputDirectory.Length != 0, visual: Visual.Primary);
        Line(); Button(11, "放弃预检", "clear", _export.Plan is not null || _androidReview != null || _miniReview != null);
        Note(ref label, "小游戏 2D  ·  使用已保存的发布配置和上方输出目录，忽略 Windows 临时选项。");
        Add(GuiItemKind.Text, 88, 48, "小游戏 .ncexport 路径（留空默认微信版本 1）", Act("mini_target"), _miniTarget);
        Button(49, "小游戏只读预检", "mini", options.OutputDirectory.Length != 0);
        if (_miniReview is { } mg)
        {
            var platform = mg.Target.Platform switch { "wechat"=>"微信", "douyin"=>"抖音", "kuaishou"=>"快手", _=>"微信、抖音、快手" };
            Note(ref label, $"{platform}  v{mg.Target.Version}  ·  Canvas 2D  {mg.Width} × {mg.Height}  ·  系统字体");
            Note(ref label, $"入口 {mg.Entry}  ·  {mg.Scenes} 关卡  ·  {mg.Scripts} 脚本  ·  {mg.Items} 界面元素");
            Note(ref label, $"存档 {mg.Slot} 格式 {mg.Target.ProgressFormat}  ·  内容 {mg.ContentBytes:N0} 字节（不含运行时）");
            Note(ref label, mg.Hash);
            if (_miniTools!=null)
            {
                Note(ref label, "仅编译可信项目。使用本机依赖缓存和测试标识，完成后导入对应平台目录。");
                AddStyled(GuiItemKind.Button, 88, 51, "确认并离线构建小游戏", new("extensions_export_mini_build",Operation:mg),
                    enabled:true,visual:Visual.Primary);
            }
            Note(ref label, "单独导出的构建输入包含项目源码，仅供本机打包。", Visual.Warning);
            Add(GuiItemKind.Button, 88, 50, "导出小游戏构建输入", new("extensions_export_mini_stage",Operation:mg));
        }
        if (_miniNotice.Length!=0) Note(ref label, _miniNotice);
        Note(ref label, "Android  ·  使用已保存的发布配置和上方输出目录。3D 请选择 AndroidVulkan 目标文件。");
        Add(GuiItemKind.Text, 88, 44, "Android .ncexport 路径（留空生成 Canvas 2D 版本 1）", Act("android_target"), _androidTarget);
        Button(45, "Android 只读预检", "android", options.OutputDirectory.Length != 0);
        if (_androidReview is { } mobile)
        {
            bool scene=mobile.Target.Scene3D;
            string renderer=scene ? "Vulkan 1.2 + Jolt · API 31+" : "Android Canvas · API 26+";
            Note(ref label, $"{mobile.Target.ApplicationId}   v{mobile.Target.Version}   ·   {renderer}   ·   ARM64 / x64");
            Note(ref label, $"入口 {mobile.Entry}   ·   {mobile.Scenes} 关卡   ·   {mobile.Scripts} 脚本   ·   {mobile.Items} 界面元素");
            Note(ref label, $"存档 {mobile.Slot} 格式 {mobile.Target.ProgressFormat}   ·   内容 {mobile.ContentBytes:N0} 字节（不含运行时和模型包）");
            if (scene)
            {
                Note(ref label,"仅支持单角色与无纹理不透明材质。使用原生动画内核与 GPU 蒙皮。");
                Note(ref label,$"待烘焙源文件 {mobile.SceneSources.Length} 个，共 {mobile.SceneSources.Sum(s=>s.Bytes):N0} 字节。");
                foreach (var item in mobile.SceneSources) Note(ref label,$"{item.File}   ·   {item.Bytes:N0} 字节");
            }
            foreach (var resource in mobile.Resources) Note(ref label, resource);
            Note(ref label, mobile.Hash);
            if (_androidTools!=null)
            {
                Note(ref label, _androidTools.Description);
                Note(ref label, "仅构建可信工程。使用本地测试签名，输出 APK 和构建记录，不安装到设备。");
                AddStyled(GuiItemKind.Button, 88, 47, "确认并生成测试 APK", new("extensions_export_android_build",Operation:mobile),
                    enabled:true,visual:Visual.Primary);
                Line();
            }
            if (!scene) Add(GuiItemKind.Button, 88, 46, "仅导出构建输入", new("extensions_export_android_stage",Operation:mobile));
        }
        if (_androidNotice.Length!=0) Note(ref label, _androidNotice);
        Add(GuiItemKind.Button, 88, 33,
            _solverPackaging == SolverPackaging.Shared ? "物理打包  ·  共享库" : "物理打包  ·  只含已选求解器",
            new("extensions_export_release_solver", Operation: options));
        Note(ref label, _solverPackaging == SolverPackaging.Shared ? "选中任一求解器会带入两种实现和许可。" :
            "按已选开发层能力匹配 SDK。缺少独立库或链接证明时终止发布。切换后请重新预检。");
        Add(GuiItemKind.Text, 88, 19, "可信 Windows 游戏 SDK（绝对路径）", new("extensions_export_release_sdk", Operation: options), _kitPath);
        if ((options.RuntimeMode ?? p.RuntimeMode.Value) == "SelfContained")
            Add(GuiItemKind.Text, 88, 20, "运行时离线包目录（留空用本机缓存）", new("extensions_export_release_feed", Operation: options), _packFeed);
        Note(ref label, "只读预检不写文件。准备依赖、构建及切换分别确认，输出不覆盖编辑器。");
        GameReleasePanel(ref label);
        if (_export.Plan is { } plan)
        {
            const int pageSize = 12;
            int pages = (_exportLines.Length + pageSize - 1) / pageSize;
            Note(ref label, (plan.CanBuild ? "计划可审阅" : "预检受阻") + $"   ·   {_exportPage + 1} / {pages}",
                plan.CanBuild ? Visual.Heading : Visual.Warning);
            Button(14, "上一页", "page", _exportPage > 0, _exportPage - 1);
            Line(); Button(15, "下一页", "page", _exportPage + 1 < pages, _exportPage + 1);
            foreach (var line in _exportLines.Skip(_exportPage * pageSize).Take(pageSize)) Note(ref label, line);
        }
        End();
    }
}
