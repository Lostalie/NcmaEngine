using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Gui;
using Ncma.Platform;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private ProjectChanges? _changes;
    private NetworkExperiment? _experiment;
    private ProjectRecovery? _restoreProject;
    private bool _profilesDialog;
    private string _profileIssue = "";
    private int _profilePage;
    private int _comparisonPage = -1;
    private const string NetworkPluginId = "game.network";
    private bool UsesLoopback => _authoring?.Profile.ProfileId == "loopback";

    private void OpenProfiles()
    {
        ClosePopovers();
        _profilesDialog = true;
        _profilePage = 0;
        _comparisonPage = -1;
        _profileIssue = "";
        _generation++;
    }

    private void LoadRecovery()
    {
        if (filePicker?.Invoke(LocalFileKind.ProjectRecovery) is not { } path) return;
        var pending = ProjectRecovery.Preview(path);
        if (string.Equals(pending.Root, projectRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("请先关闭有关项目，再从空窗口复核恢复记录。");
        _restoreProject = pending;
        OpenProfiles();
    }

    private void ForgetSelections()
    {
        workspace.Owner.Workflows?.SelectPluginProject(null);
        _pluginSession?.CancelReview();
        _pluginSession = null;
        _pluginReview = null;
        _pluginDetailPage = _pluginIndex = _pluginTab = _pluginProfileIndex = 0;
        _export = null;
        _exportOptions = null;
        ClearExport();
        _behaviours?.Dismiss();
        _behaviours?.CancelBinding();
    }

    private void SwitchTo(string id, bool discard = false)
    {
        _authoring!.SelectProfile(_authoring.Stamp, id, workspace, discard);
        ForgetSelections();
        UpdateAuthoringTitle();
        Feedback($"当前配置    {id}  /  {Path.GetFileName(_authoring.ScenePath)}");
    }

    private void ProfileCommand(ActionView action, GuiEvent e, string text)
    {
        if (action.Kind is "level_name" or "level_checkpoint")
        {
            if (e.Phase != 1 && _levels != null && ReferenceEquals(action.Operation, _levels))
            {
                if (action.Kind == "level_name") _levelName = text;
                else _checkpointName = text;
            }
            return;
        }
        if (e.Phase != 3) return;
        _profileIssue = "";
        try
        {
            if (action.Kind.StartsWith("level_", StringComparison.Ordinal)) LevelCommand(action);
            else switch (action.Kind)
            {
                case "dialog_close":
                    DismissWorkspaceDialog();
                    return;
                case "project_restore" when _restoreProject != null && ReferenceEquals(_restoreProject,action.Operation):
                    _restoreProject.Restore();
                    DismissWorkspaceDialog();
                    Feedback("原文件已恢复，请重新打开项目。");
                    return;
                case "profiles_page": _profilePage = action.Index; break;
                case "profiles_select":
                    if (UnsavedPlugins || HasAuthoringDraft)
                        throw new InvalidOperationException(SavedState() + "。请先在相应面板保存或取消草稿。");
                    if (workspace.Owner.Edit!.State.Dirty)
                    {
                        var next = _authoring!.Profiles.Single(p => p.ProfileId == action.Field);
                        RequestSceneChange(Destination.Profile, Path.Combine(_authoring.Root,next.StartupScene.Value), action.Field);
                        return;
                    }
                    SwitchTo(action.Field);
                    break;
                case "profiles_compare":
                    RequireSaved();
                    if (_changes!.Review == null && _comparisonPage < 0) _changes.CompareEditions();
                    _comparisonPage = action.Index;
                    if (_comparisonPage < 0 && _changes.Review == null) _changes.Cancel();
                    break;
                case "profiles_change":
                    RequireSaved();
                    _changes!.Preview((ProjectChangeKind)action.Index);
                    break;
                case "profiles_back":
                    _changes?.Cancel();
                    _experiment?.Dispose();
                    break;
                case "profiles_commit":
                    RequireSaved();
                    var review = (ProjectChangeReview)action.Operation!;
                    _changes!.Commit(review);
                    _levels = null;
                    ForgetSelections();
                    var id = review.Kind switch
                    {
                        ProjectChangeKind.AddDemo => "demo",
                        ProjectChangeKind.EnableLoopback => "loopback",
                        ProjectChangeKind.DisableLoopback when UsesLoopback => "release",
                        _ => _authoring!.Profile.ProfileId
                    };
                    SwitchTo(id);
                    _profilePage = 0;
                    break;
                case "network_review": RequireSaved(); _experiment!.Preview(); break;
                case "network_start": RequireSaved(); _experiment!.Start((NetworkReview)action.Operation!); break;
                case "network_move": _experiment!.Move(action.Index); break;
                case "network_duplicate": _experiment!.Move(1, true); break;
                case "network_disconnect": _experiment!.Disconnect(); break;
                case "network_reconnect": _experiment!.Reconnect(); break;
                case "network_stop": _experiment!.Dispose(); break;
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        {
            _profileIssue = error.Message;
            Feedback(BoundMessage(_profileIssue,450), true);
        }
        _generation++;
    }

    private void ProfileButton(ulong id, string text, string action, bool enabled = true, bool primary = false,
        object? review = null, int index = 0, string field = "") =>
        AddStyled(GuiItemKind.Button,246,id,text,new(action,Index:index,Field:field,Operation:review),
            enabled:enabled,visual:primary ? Visual.Primary : Visual.Default);

    private void ProfilesDialog(ref ulong label)
    {
        BeginDialog(245, _restoreProject == null ? "项目配置与联网试验" : "恢复中断的项目变更",750,588);
        if (_profileIssue.Length != 0) Note(ref label,BoundMessage(_profileIssue,880),Visual.Error);
        if (_restoreProject is { } restore)
        {
            Note(ref label,BoundMessage(Path.Combine(restore.Root,restore.Project),860),Visual.Heading);
            Note(ref label,"将核对原件、暂存文件和目标身份。发生冲突时保留现场。",Visual.Warning);
            foreach (var file in restore.Targets) Note(ref label,file);
            ProfileButton(1,"恢复上述文件","project_restore",primary:true,review:restore);
        }
        else
        {
            var project = _authoring!;
            Note(ref label,$"{project.Name}    /    {project.Profile.ProfileId}    ·    {SavedState()}", Visual.Heading);
            Note(ref label,BoundMessage(project.Root,840),Visual.Muted);
            if (_comparisonPage >= 0 && _changes != null)
            {
                const int size = 11;
                var lines = _changes.Comparison;
                int last = (lines.Length - 1) / size;
                string heading = _changes.Review?.Kind == ProjectChangeKind.EditLevels ? "关卡与重生点" : "Release 与 Demo";
                Note(ref label,$"{heading}    ·    第 {_comparisonPage+1}/{last+1} 页    ·    仅比较，构建需另行预检",Visual.Heading);
                foreach (var item in lines.Skip(_comparisonPage*size).Take(size)) Note(ref label,BoundMessage(item,740));
                ProfileButton(160,"上一页","profiles_compare",_comparisonPage>0,index:_comparisonPage-1);
                Line(); ProfileButton(161,"下一页","profiles_compare",_comparisonPage<last,index:_comparisonPage+1);
                Line(); ProfileButton(162,"返回","profiles_compare",index:-1);
            }
            else if (_changes?.Review is { } change)
            {
                Note(ref label,"即将更改的文件    ·    " + change.Files.Length,Visual.Heading);
                foreach (var file in change.Files)
                {
                    Note(ref label,$"{(file.Before == null ? "新建" : "修改")}   {file.Path}   ·   {file.Summary}");
                    Note(ref label,(file.Before == null ? "" : file.Before[..16] + " → ") + file.After, Visual.Muted);
                }
                Note(ref label,"审批摘要    " + change.Fingerprint, Visual.Muted);
                if (!_changes.Comparison.IsEmpty) ProfileButton(163,change.Kind == ProjectChangeKind.EditLevels ? "核对关卡与检查点" : "查看两个版本的差异","profiles_compare");
                ProfileButton(2,"确认并写入","profiles_commit",primary:true,review:change);
                Line(); ProfileButton(3,"返回预览前","profiles_back");
            }
            else if (_experiment is { } lab && (lab.Running || lab.Review != null)) NetworkPanel(ref label, lab);
            else if (_levels != null) LevelsDialog(ref label, _levels);
            else ProfileChoices(ref label, project);
        }
        AddStyled(GuiItemKind.Button,238,4,_experiment?.Running == true ? "停止并返回工作区" : "返回工作区",
            new("dialog_close"),visual:Visual.Full);
        End();
    }

    private void ProfileChoices(ref ulong label, AuthoringSession project)
    {
        var profiles = project.Profiles;
        const int pageSize = 4;
        for (int i = _profilePage * pageSize; i < Math.Min(profiles.Length, (_profilePage+1)*pageSize); i++)
        {
            var p = profiles[i];
            bool active = p.ProfileId == project.Profile.ProfileId;
            bool selected = active && string.Equals(workspace.Owner.Edit!.State.FilePath,
                Path.GetFullPath(Path.Combine(project.Root,p.StartupScene.Value)),StringComparison.OrdinalIgnoreCase);
            ProfileButton((ulong)(10+i), (selected ? "当前  " : "选择  ") + p.ProfileId, "profiles_select",
                !selected, active, field:p.ProfileId);
            Line(); Note(ref label,$"{p.Purpose}  ·  {p.Configuration.Value}  ·  {p.StartupScene.Value}  ·  存档 {p.DataSlot}");
        }
        if (profiles.Length > pageSize)
            ProfileButton(151,"下一页配置","profiles_page",index:(_profilePage+1)%((profiles.Length+pageSize-1)/pageSize));
        if (!profiles.Any(p=>p.Purpose == BuildPurpose.Demo))
            ProfileButton(4,"从 Release 创建 Demo…","profiles_change",project.Profile.ProfileId=="release",
                index:(int)ProjectChangeKind.AddDemo);
        if (profiles.Any(p=>p.ProfileId=="demo") && profiles.Any(p=>p.ProfileId=="release"))
            ProfileButton(163,"比较 Release 与 Demo","profiles_compare");
        ProfileButton(170,"编辑关卡目录…","level_open",project.Profile.Purpose != BuildPurpose.LowSpec);
        Note(ref label,"开发层插件    /    game.network",Visual.Heading);
        var plugin = project.Selection.Saved.SingleOrDefault(c=>c.Manifest.Id == NetworkPluginId);
        if (plugin == null)
            ProfileButton(5,"登记内置联网示例…","profiles_change",index:(int)ProjectChangeKind.RegisterNetwork);
        else
        {
            ProfileButton(6,plugin.Enabled ? "关闭联网…" : "启用回环配置…","profiles_change",
                index:(int)(plugin.Enabled ? ProjectChangeKind.DisableLoopback : ProjectChangeKind.EnableLoopback));
            Line(); ProfileButton(7,"复核本机回环","network_review",plugin.Enabled && UsesLoopback,true);
        }
        Note(ref label,"试验仅使用内置传输、会话和同步模块。共享脚本须先独立编译，发布配置排除回环。",Visual.Muted);
        if (_experiment?.Last is { Closed:true } previous)
            Note(ref label,$"上次试验已关闭    ·    端点 {previous.Endpoints}    ·    映射 {previous.Mappings}    ·    Tick {previous.Tick}");
    }

    private void NetworkPanel(ref ulong label, NetworkExperiment lab)
    {
        if (lab.Review is { } run)
        {
            Note(ref label,"Development   ·   两个独立 World   ·   无端口、无跨机连接",Visual.Heading);
            Note(ref label,"只读取演示对象的起始位置，不执行项目脚本。停止后不写回编辑场景。");
            Note(ref label,"对象    " + run.Actor + "    ·    初始位置 " + run.InitialPosition);
            Note(ref label,"game.network    ·    " + run.Manifest, Visual.Muted);
            ProfileButton(152,"启动本机回环","network_start",primary:true,review:run);
            Line(); ProfileButton(153,"取消","profiles_back");
            return;
        }
        if (lab.Last is not { } s) return;
        Note(ref label,$"第 {s.Generation} 次连接    ·    Tick {s.Tick}    ·    {(lab.Connected?"已连接":"已断开")}",Visual.Heading);
        Note(ref label,$"模拟端    {s.Authority:D}    ·    X {s.Committed:F4}");
        Note(ref label,$"观察端    {s.Observer:D}    ·    X {s.Replicated:F4}");
        Note(ref label,$"已应用 {s.Applied}    ·    快照 {s.Snapshots}    ·    拒绝 {s.Rejected}    ·    重复 {s.Duplicates}    ·    旧连接 {s.OldGeneration}");
        Note(ref label,$"队列峰值 {s.Peak}/32    ·    背压 {s.Backpressure}    ·    丢弃 {s.Dropped}    ·    已复制 {s.CopiedBytes} B");
        Note(ref label,$"端点 {s.Endpoints}    ·    映射 {s.Mappings}    ·    net.transport / net.session / net.sync");
        if (lab.CloseFailure is { } reason) Note(ref label,BoundMessage(reason,580),Visual.Error);
        else if (lab.Connected)
        {
            ProfileButton(154,"向左一步","network_move",index:-1);
            Line(); ProfileButton(155,"向右一步","network_move",index:1);
            Line(); ProfileButton(156,"重复发送右移","network_duplicate");
            Line(); ProfileButton(157,"断开","network_disconnect");
        }
        else ProfileButton(158,"重连并重送旧输入","network_reconnect");
        ProfileButton(159,lab.CloseFailure == null ? "停止试验" : "重试停止","network_stop",primary:true);
    }
}
