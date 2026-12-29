using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Platform;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private AuthoringSession? _authoring;
    private Action<string>? _setProjectTitle;
    private (AuthoringStamp Stamp, bool Scene, bool Ui, bool Graph, bool Plugins)? _titleState;
    private bool _newProject;
    private ProjectCreation? _creation;
    private string _newName = "Beacon", _newParent = "", _creationIssue = "";
    private int _newPage;

    internal void AttachAuthoring(AuthoringSession session, Action<string> setTitle, string userDataRoot)
    {
        if (_authoring != null || !string.Equals(session.Root, projectRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("项目窗口与项目根目录不匹配。");
        if (workspace.Owner.Assets != null) _prefabs = new EditorPrefabLibrary(session, workspace);
        _behaviours = new(session, workspace, userDataRoot);
        _changes = new(session, workspace, _behaviours);
        _experiment = new(session, workspace, _behaviours);
        _authoring = session;
        _setProjectTitle = setTitle;
        UpdateAuthoringTitle();
    }

    private bool UnsavedPlugins => _pluginDraft?.RestartRequired == true;
    private string SavedState()
    {
        var names = new List<string>();
        if (workspace.Owner.Edit!.State.Dirty || workspace.HasDraft) names.Add("场景");
        if (_ui?.HasDraft == true) names.Add("UI");
        if (_graphAuthor?.HasDraft == true) names.Add("动画图");
        if (UnsavedPlugins) names.Add("插件选择");
        return names.Count == 0 ? "已保存" : "未保存 · " + string.Join("、", names);
    }

    internal void UpdateAuthoringTitle()
    {
        if (_authoring == null) return;
        var edit = workspace.Owner.Edit!.State;
        _authoring.TrackScene(edit.FilePath);
        var next = (_authoring.Stamp, edit.Dirty || workspace.HasDraft, _ui?.HasDraft == true,
            _graphAuthor?.HasDraft == true, UnsavedPlugins);
        if (next == _titleState) return;
        _titleState = next;
        _setProjectTitle!(WindowTitle($"{_authoring.Name}  /  {_authoring.Profile.ProfileId}  ·  {SavedState()}  ·  " +
            $"{Path.GetFileName(edit.FilePath) ?? "未命名场景"}  ·  {_authoring.Root}"));
    }

    private void RequireSaved()
    {
        if (workspace.Owner.Edit!.State.Dirty || HasAuthoringDraft || UnsavedPlugins)
            throw new InvalidOperationException(SavedState() + "。请先保存，或返回对应面板取消更改。");
        _authoring?.RequireCurrent(_authoring.Stamp);
    }

    private void OpenCurrentExport()
    {
        var project = _authoring!;
        _export = null;
        _exportOptions = null;
        _export = project.OpenExport(project.Stamp);
        int index = _export.Profiles.Select(p => p.ProfileId).ToList().IndexOf(project.Profile.ProfileId);
        if (index < 0) throw new InvalidOperationException("当前发布配置已删除。请重新打开工程。");
        SelectProduct(index);
    }

    private void ChangeProduct(int index)
    {
        if (_authoring == null) { SelectProduct(index); return; }
        RequireSaved();
        string id = _export!.Profiles[index].ProfileId;
        ClearExport();
        SwitchTo(id);
        OpenCurrentExport();
        Feedback($"已切换到 {id} · {Path.GetFileName(_authoring.ScenePath)}");
    }

    private void NewProjectDialog(ref ulong label)
    {
        BeginDialog(242,"新建 v2 项目",680,545);
        Note(ref label, $"模板   {ProjectCreation.Template}    ·    Windows x64 / DX11    ·    默认离线",Visual.Heading);
        if (_creation == null)
        {
            Add(GuiItemKind.Text, 239, 1, "父目录", new("project_parent"), _newParent);
            Add(GuiItemKind.Text, 239, 2, "项目名", new("project_name"), _newName);
            AddStyled(GuiItemKind.Button, 239, 3, "浏览位置并命名…", new("project_browse"), enabled:filePicker != null);
            Note(ref label,"将在父目录下建立同名文件夹。取消预览不会创建文件。");
            Note(ref label,"按 A / D 移动方块。在导出的游戏中按空格保存位置。");
            AddStyled(GuiItemKind.Button,239,4,"预览文件",new("project_preview"),
                enabled:_newParent.Length != 0 && _newName.Length != 0,visual:Visual.Primary);
        }
        else
        {
            const int count = 7;
            int last = (_creation.Files.Length - 1) / count;
            Note(ref label,BoundMessage(_creation.ProjectFile,920));
            Note(ref label,$"项目 ID   {_creation.ProjectId:D}    ·    Release");
            Note(ref label,$"将创建 {_creation.Files.Length} 份文件    ·    第 {_newPage+1}/{last+1} 页",Visual.Heading);
            foreach (var file in _creation.Files.Skip(_newPage * count).Take(count))
                Note(ref label,$"{file.RelativePath}    ·    {file.Bytes:N0} B");
            AddStyled(GuiItemKind.Button,239,5,"上一页",new("project_page",Index:_newPage-1),enabled:_newPage>0);
            Line(); AddStyled(GuiItemKind.Button,239,6,"下一页",new("project_page",Index:_newPage+1),enabled:_newPage<last);
            Line(); AddStyled(GuiItemKind.Button,239,7,"调整位置",new("project_edit"));
            AddStyled(GuiItemKind.Button,239,8,"创建并在新窗口打开",new("project_create",Operation:_creation),visual:Visual.Primary);
        }
        Line(); AddStyled(GuiItemKind.Button,238,4,"取消",new("dialog_close"));
        if (_creationIssue.Length != 0) Note(ref label,BoundMessage(_creationIssue,900),Visual.Error);
        End();
    }

    private void CreationCommand(ActionView action, GuiEvent e, string text)
    {
        if (action.Kind is "project_name" or "project_parent")
        {
            if (action.Kind == "project_name") _newName = text; else _newParent = text;
            _creationIssue = "";
            return;
        }
        if (e.Phase != 3) return;
        try
        {
            _creationIssue = "";
            switch (action.Kind)
            {
                case "dialog_close": DismissWorkspaceDialog(); return;
                case "project_browse":
                    if (filePicker?.Invoke(LocalFileKind.NewProjectName) is { } path)
                    {
                        _newParent = Path.GetDirectoryName(path)!;
                        _newName = Path.GetFileNameWithoutExtension(path);
                    }
                    break;
                case "project_preview":
                    _newPage = 0;
                    _creation = ProjectCreation.Preview(_newParent, _newName);
                    break;
                case "project_page": _newPage = action.Index; break;
                case "project_edit": _creation = null; break;
                case "project_create" when _creation != null && ReferenceEquals(action.Operation, _creation):
                    var reviewed = _creation;
                    _creation = null;
                    string created = reviewed.Commit();
                    DismissWorkspaceDialog();
                    Feedback("创建完成 " + created);
                    _launchProject!(created);
                    break;
            }
            _generation++;
        }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        {
            _creationIssue = error.Message;
            Feedback(BoundMessage(error.Message,400), true);
        }
    }
}
