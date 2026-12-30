using System.Text;
using Ncma.Editor.Core;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Platform;
using Ncma.Scene;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private enum Destination { New, Open, Close, Profile }
    private sealed record SceneReview(EditorViewStamp Stamp, Destination Next, string? Path, string? ProfileId, AuthoringStamp? Project);
    private SceneReview? _sceneReview;
    private EditorViewStamp? _closeApproved;
    private string _fileProblem = "";
    internal bool SceneCloseReady => _menuExit || _closeApproved is not null;
    private bool WorkspaceDialogOpen => AssetPreviewActive || _prefabDialog || _profilesDialog || _scriptDialog || _newProject || _showGuide || _showProjectInfo || _sceneReview is not null || _showSceneFiles || ReviewingUiFile;
    private bool CanSaveScene => workspace.Owner.Play is null && !workspace.HasDraft &&
        workspace.Owner.Edit!.State is { Frozen:false, EditBusy:false, HistoryInvalidated:false } state &&
        (state.FilePath is not null || filePicker is not null);

    private void DismissWorkspaceDialog()
    {
        if (AssetPreviewActive) CloseAssetShelf();
        if (_prefabDialog) ClosePrefabDialog();
        if (_profilesDialog)
        {
            _experiment?.Dispose();
            _changes?.Cancel();
            _restoreProject = null;
            _profilesDialog = false;
            _levels = null;
        }
        if (ReviewingUiFile) CancelUiFileReview();
        _newProject = _showProjectInfo = _showGuide = _showSceneFiles = false;
        if (_scriptDialog) _behaviours?.Dismiss();
        _scriptDialog = false;
        _creation = null;
        _sceneReview = null;
        _fileProblem = "";
        _focusRequest = null;
        _generation = checked(_generation + 1);
    }

    private void ClosePopovers()
    {
        _activeMenu = -1;
        _toolsOverlay = _showPreferences = false;
        _focusRequest = null;
    }

    private static string ScenePath(string path)
    {
        if (!Path.IsPathFullyQualified(path) || Encoding.UTF8.GetByteCount(path) > 1023)
            throw new ArgumentException("请填写完整的 .ncmascene 文件路径。");
        return SceneDocumentFiles.ResolvePath(path);
    }

    private string? PickScene(LocalFileKind kind)
    {
        if (filePicker is null) throw new InvalidOperationException("系统文件窗口不可用。");
        var before = workspace.Stamp;
        var path = filePicker(kind);
        if (before != workspace.Stamp) throw new EditRejectedException("revision_conflict");
        return path is null ? null : ScenePath(path);
    }

    private bool SaveScene(bool saveAs)
    {
        // The path field and LastScenePath are never implicit write targets. Only
        // the document association or an explicit system Save As can select one.
        string? chosen = null;
        if (saveAs || workspace.Owner.Edit!.State.FilePath is null)
        {
            chosen = PickScene(LocalFileKind.SaveScene);
            if (chosen is null) { Feedback("已取消保存，场景未切换"); return false; }
        }
        workspace.Save(workspace.Stamp, chosen);
        Feedback("已保存 " + Path.GetFileName(workspace.Owner.Edit!.State.FilePath));
        return true;
    }

    private void RequestSceneChange(Destination next, string? path = null, string? profile = null)
    {
        ClosePopovers();
        DismissWorkspaceDialog();
        var request = new SceneReview(workspace.Stamp, next, path, profile, _authoring?.Stamp);
        if (workspace.Owner.Edit!.State.Dirty) _sceneReview = request;
        else ContinueSceneChange(request, false);
    }

    private void ContinueSceneChange(SceneReview review, bool discard)
    {
        // Saving an untitled document can change the association and generation.
        // Only the current stamp can be used after our own successful save.
        switch (review.Next)
        {
            case Destination.Profile:
                if (_authoring == null || review.Project != _authoring.Stamp)
                    throw new InvalidOperationException("项目已变化。");
                SwitchTo(review.ProfileId!, discard);
                break;
            case Destination.Close: _closeApproved = workspace.Stamp; break;
            case Destination.New:
                workspace.New(workspace.Stamp, discard);
                Feedback("已新建场景，按 Ctrl+S 选择保存位置");
                break;
            case Destination.Open:
                try { workspace.Open(workspace.Stamp, review.Path!, discard); }
                catch
                {
                    // Allow correction or a different picker choice. A new attempt
                    // always performs its own dirty check and review.
                    _path=review.Path!;
                    _showSceneFiles=true;
                    throw;
                }
                Feedback("已打开 " + Path.GetFileName(review.Path));
                break;
        }
    }

    private void FileFailure(Exception error, bool saving)
    {
        Record(error is EditRejectedException rejected ? rejected.Code : error.Message);
        _fileProblem = error switch
        {
            FileNotFoundException or DirectoryNotFoundException => "找不到文件或目录，请检查路径。",
            UnauthorizedAccessException => "没有访问权限，请检查文件权限或更换位置。",
            EditRejectedException { Code: "revision_conflict" } => "文档已变化，请重新操作。",
            _ when saving => "保存失败，请检查路径、写入权限和磁盘空间。",
            _ => "无法打开场景，请检查路径和 .ncmascene 文件内容。"
        };
        Feedback(_fileProblem, true);
    }

    private void SceneCommand(string command)
    {
        if (_uiMode || _graphMode || workspace.Owner.Play is not null || workspace.HasDraft) return;
        ClosePopovers();
        _fileProblem = "";
        try
        {
            switch (command)
            {
                case "workspace_files":
                    _showSceneFiles = true;
                    _path = CurrentPathField();
                    _generation = checked(_generation + 1);
                    break;
                case "new": RequestSceneChange(Destination.New); break;
                case "open": RequestSceneChange(Destination.Open, ScenePath(_path.Trim().Trim('"'))); break;
                case "browse_open":
                    if (PickScene(LocalFileKind.OpenScene) is { } path) RequestSceneChange(Destination.Open, path);
                    break;
                case "save": case "browse_save":
                    if (SaveScene(command == "browse_save") && _showSceneFiles) DismissWorkspaceDialog();
                    break;
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        { FileFailure(error, command is "save" or "browse_save"); }
    }

    private string CurrentPathField() => workspace.Owner.Edit!.State.FilePath is { } path &&
        Encoding.UTF8.GetByteCount(path) <= 1023 ? path : "";

    // WM_CLOSE is acknowledged independently of approval. First finish any UI
    // document review, then review the scene, even when another workspace is visible.
    internal bool RequestEditorClose()
    {
        _menuExit=false;
        if (GameBusy) { StopGameExport(); return false; }
        _showProjectInfo=false;
        var approved = _closeApproved;
        _closeApproved = null;
        _uiCloseReady = false;
        if (_sceneReview is not null || _uiNavigation is not null) return false;
        if (_showKeepPlay || AiAuthoringModal || _showExtensions)
        {
            Feedback("请先关闭当前审阅窗口，再退出编辑器", true);
            return false;
        }
        if (UnsavedPlugins)
        {
            Feedback("插件选择尚未保存，请在插件管理器中应用或撤销草稿。", true);
            return false;
        }
        if (UiCloseReviewRequired) { ReviewUiClose(); return false; }
        if (!workspaceStyle || transientSceneMeasurement) return true;
        if (_graphAuthor?.HasDraft == true)
        {
            Feedback("请先在动画图中保存或取消草稿，再退出", true);
            return false;
        }
        if (workspace.HasDraft || workspace.Owner.Edit!.State.EditBusy)
        {
            Feedback("请先完成当前编辑，再关闭窗口", true);
            return false;
        }
        var state = workspace.Owner.Edit!.State;
        if (approved == workspace.Stamp || !state.Dirty) return true;
        if (projectRoot is null && state.FilePath is null && !state.HistoryInvalidated &&
            state.UndoCount==0 && state.RedoCount==0 && workspace.Owner.Document.ObjectCount==0 &&
            workspace.Owner.Document.Name=="Presentation smoke") return true;
        RequestSceneChange(Destination.Close);
        return false;
    }

    private bool ApplyWorkspaceDialog(ActionView action, GuiEvent e, string text)
    {
        if (AssetPreviewActive) { ShelfCommand(action, e, text); return true; }
        if (_prefabDialog) { PrefabCommand(action, e, text); return true; }
        if (_profilesDialog) { ProfileCommand(action, e, text); return true; }
        if (_scriptDialog) { ScriptCommand(action, e, text); return true; }
        if (_newProject) { CreationCommand(action, e, text); return true; }
        if (ReviewingUiFile)
        {
            if (action.Kind=="dialog_close" && e.Phase==3) DismissWorkspaceDialog();
            return action.Kind is not ("ui_confirm_text" or "ui_write" or "ui_confirm");
        }
        if (_sceneReview is { } review)
        {
            if (e.Phase != 3 || !ReferenceEquals(action.Operation, review)) return true;
            if (action.Kind == "scene_stay") { DismissWorkspaceDialog(); return true; }
            if (review.Stamp != workspace.Stamp || action.Kind is not ("scene_save" or "scene_discard")) return true;
            bool saving = action.Kind == "scene_save";
            try
            {
                if (saving && (!CanSaveScene || !SaveScene(false))) return true;
                DismissWorkspaceDialog();
                ContinueSceneChange(review, !saving);
            }
            catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
            {
                // Retain the decision on a failed save, never retry the destination automatically.
                FileFailure(error, saving && _sceneReview is not null);
            }
            return true;
        }
        if (_showGuide || _showSceneFiles || _showProjectInfo)
        {
            if (action.Kind == "dialog_close" && e.Phase == 3) { DismissWorkspaceDialog(); return true; }
            if (_showGuide || _showProjectInfo) return true;
            return action.Kind is not ("path" or "open" or "browse_save" or "browse_open");
        }
        return false;
    }

    private void BeginDialog(ulong id, string title, float desiredWidth, float desiredHeight)
    {
        float w = _geometry.Status.Width, h = _geometry.Status.Y;
        float width = Math.Clamp(w - 16, 1, desiredWidth), height = Math.Clamp(h - 60, 1, desiredHeight);
        Panel(id, title, Math.Max(0,(w-width)/2), Math.Max(48,(h+48-height)/2), width, height, "Esc  返回", Visual.Dialog);
        var panel = _items[^1]; panel.Value = 2; _items[^1] = panel;
    }

    private void WorkspaceDialogs(ref ulong label)
    {
        if (_sceneReview is { } review)
        {
            bool current = review.Stamp == workspace.Stamp;
            string next = review.Next switch { Destination.New => "新建场景", Destination.Open => "打开场景", Destination.Profile => "切换配置", _ => "关闭编辑器" };
            BeginDialog(231, "保存场景更改？", 488, 248);
            string name = Path.GetFileName(_page!.State.FilePath) ?? DisplaySceneName();
            AddStyled(GuiItemKind.Label,3,label++,$"“{BoundMessage(name,72)}”有未保存的更改。",
                value:CurrentPathField(), visual:Visual.Default);
            if (review.Path is { } path)
                AddStyled(GuiItemKind.Label, 3, label++, "即将打开 " + BoundMessage(Path.GetFileName(path), 64), value:path, visual:Visual.Muted);
            else Note(ref label, "下一步  " + next);
            if (!current) Note(ref label, "场景已变化。请返回后重新操作。", Visual.Warning);
            else if (_fileProblem.Length != 0) Note(ref label, _fileProblem, Visual.Error);
            else if (!CanSaveScene) Note(ref label, _page.Play is not null ? "请先返回并停止运行，再保存场景。" : "当前无法保存，请先返回检查编辑状态。", Visual.Warning);
            else Note(ref label, "选择“不保存”会放弃当前场景的更改。", Visual.Warning);
            AddStyled(GuiItemKind.Button, 238, 1, "保存并" + next, new("scene_save", Operation:review),
                enabled:current && CanSaveScene, visual:Visual.Primary);
            AddStyled(GuiItemKind.Button, 238, 2, "不保存，继续" + next, new("scene_discard", Operation:review),
                enabled:current, visual:Visual.Danger);
            AddStyled(GuiItemKind.Button, 238, 3, "取消，返回编辑器", new("scene_stay", Operation:review), visual:Visual.Full);
            End();
        }
        else if (_showSceneFiles)
        {
            BeginDialog(1, "场景文件", 592, 243);
            Note(ref label, "当前文件", Visual.Heading);
            Note(ref label, BoundMessage(_page!.State.FilePath ?? "尚未保存到磁盘", 200), Visual.Default);
            Add(GuiItemKind.Text, 2, 1, "打开路径", new("path"), _path);
            Note(ref label, _fileProblem.Length > 0 ? _fileProblem : "填写 .ncmascene 完整路径。Ctrl+S 始终保存当前场景。",
                _fileProblem.Length > 0 ? Visual.Error : Visual.Muted);
            Button(4, "打开此路径", "open", !string.IsNullOrWhiteSpace(_path)); Line();
            Button(40, "浏览打开…", "browse_open", filePicker is not null); Line();
            Button(41, "另存为…", "browse_save", CanSaveScene && filePicker is not null);
            AddStyled(GuiItemKind.Button, 238, 4, "返回编辑器", new("dialog_close"), visual:Visual.Full);
            End();
        }
        else if (_uiMode && _ui?.Review is { } file) BuildUiFileReview(file,ref label);
        else if (_showGuide) WorkspaceGuide(ref label);
        else if (_prefabDialog) PrefabDialog(ref label);
        else if (_profilesDialog) ProfilesDialog(ref label);
        else if (_scriptDialog) ScriptDialog(ref label);
        else if (_newProject) NewProjectDialog(ref label);
        else if (_showProjectInfo) ProjectInfo(ref label);
        BindMenuWindow();
        // A focus request belongs to one presentation only, even if its field disappeared.
        _focusRequest = null;
    }
}
