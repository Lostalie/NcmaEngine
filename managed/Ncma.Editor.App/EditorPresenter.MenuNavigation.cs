using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Platform;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private readonly List<(ulong High,ulong Low)> _menuRows=[];
    private (ulong High,ulong Low)? _menuCursor;
    private bool _scrollToCommand, _resetMenuScroll, _menuExit;
    private ulong? _menuCommandFrame;
    // The source is the logical section, even when it lives under the compact menu.
    private (int Menu, ulong High, ulong Low)? _menuWindow;
    private Action<string>? _launchProject;

    internal void AttachProjectLauncher(Action<string> launch) => _launchProject=launch;

    private void OpenMenu(int menu,bool play=false,int group=-1)
    {
        // Changing menus must not cancel an editor-owned draft or grant access to it.
        _activeMenu=menu;
        _playMenu=menu>=0 && play;
        _menuWindow=null;
        _compactGroup=group;
        _cameraMenu=false;
        _menuCursor=null;
        _menuRows.Clear();
        _resetMenuScroll=true;
        _toolsOverlay=_showPreferences=false;
        _cameraDrag=0;
        _focusRequest=null;
        if (!HasAuthoringDraft) _generation=checked(_generation+1);
    }

    private bool MenuKey(uint key,bool control,bool shift)
    {
        if (WorkspaceDialogOpen || _uiNavigation is not null || _layoutBefore is not null || _uiLayoutBefore is not null)
            return false;
        if (key==299 && !control && !shift) // GLFW F10
        {
            OpenMenu(_activeMenu>=0 ? -1 : FileMenu);
            return true;
        }
        if (_activeMenu<0) return false;
        if (!control && !shift)
        {
            if (key is 262 or 263)
            {
                int index=Array.IndexOf(FullMenus,CurrentMenu);
                int next=FullMenus[(index+(key==262?1:-1)+FullMenus.Length)%FullMenus.Length];
                if (CompactMenu && next is not (FileMenu or ProjectMenu)) OpenMenu(WindowMenu,group:next);
                else OpenMenu(next);
                return true;
            }
            if (key is 264 or 265)
            {
                int count=_menuRows.Count;
                if (count==0) return true;
                int i=_menuCursor is {} cursor?_menuRows.IndexOf(cursor):-1;
                i=i<0 ? (key==264?0:count-1) : (i+(key==264?1:-1)+count)%count;
                _menuCursor=_menuRows[i];
                _scrollToCommand=true;
                return true;
            }
            if (key is 257 or 335)
            {
                if (_menuCursor is {} row && _menuRows.Contains(row))
                {
                    // The normal dispatcher checks enabled state, frame, permissions and document revision.
                    Apply([new GuiEvent {Kind=(uint)GuiItemKind.Button,Phase=3,WidgetHigh=row.High,WidgetLow=row.Low,
                        Frame=_frame.Frame,ViewGeneration=_frame.ViewGeneration,DocumentGeneration=_frame.DocumentGeneration,
                        Revision=_frame.Revision}],[]);
                }
                return true;
            }
        }
        if (control || key is 290 or 291 or 261 or 268 or 70) _activeMenu=-1;
        return false;
    }

    // Ignore queued clicks on the workspace behind a popover. A command can change
    // the target document or start a local confirmation before another frame is built.
    private bool MenuBlocks(GuiEvent e)
    {
        if (_menuCommandFrame==e.Frame) return true;
        if (e.WidgetHigh==24 && e.Kind==(uint)GuiItemKind.MenuButton)
        {
            if (e.Phase!=3) return true;
            _menuCommandFrame=e.Frame;
            return false;
        }
        if (_activeMenu<0) return false;
        if (_cameraMenu && e.WidgetHigh==19) return false;
        return !_menuRows.Contains((e.WidgetHigh,e.WidgetLow));
    }

    private bool RouteMenu(ActionView action, GuiEvent e)
    {
        if (action.Kind is "workspace_menu" or "workspace_close_menu" or "menu_group" or "menu_back" or "menu_camera" or "menu_camera_back")
        {
            if (e.Phase!=3) return true;
            if (action.Kind=="workspace_menu")
            {
                bool play=e.WidgetLow==31;
                OpenMenu(_activeMenu==action.Index && _playMenu==play ? -1 : action.Index,play);
            }
            else if (action.Kind=="workspace_close_menu") OpenMenu(-1);
            else if (action.Kind is "menu_camera" or "menu_camera_back")
            {
                OpenMenu(_activeMenu,_playMenu,_compactGroup);
                _cameraMenu=action.Kind=="menu_camera";
            }
            else OpenMenu(WindowMenu,group:action.Kind=="menu_back"?-1:action.Index);
            return true;
        }
        if (e.Phase!=3 || _activeMenu<0 || !_menuRows.Contains((e.WidgetHigh,e.WidgetLow))) return false;
        if (_cameraMenu && e.WidgetHigh==19) return false;
        _menuCommandFrame=e.Frame;
        _menuWindow=action.Kind switch
        {
            "project_profiles" or "project_recover" or "script_open" or "project_new" or "project_info" or "workspace_files" or "workspace_guide" => (CurrentMenu,238,4),
            "extensions_plugins_open" => (CurrentMenu,87,4),
            "extensions_diagnosis_open" => (CurrentMenu,89,1),
            "extensions_export_open" => (CurrentMenu,88,3),
            "extensions_toggle" => (CurrentMenu,84,1),
            "preferences_toggle" => (CurrentMenu,24,52),
            "workspace_ai" when CompactTools => (CurrentMenu,24,69),
            _ => null
        };
        _activeMenu=-1;
        _menuCursor=null;
        switch(action.Kind)
        {
            case "menu_key":
                WorkspaceShortcut((uint)action.Index, action.Field!="focus" && action.Index is 70 or 78, false);
                return true;
            case "menu_assets":
                _assetTab=AssetTab.Browse;
                WorkspaceShortcut(70,true,true);
                return true;
            case "menu_exit":
                _menuExit=true; // PumpPlatform runs the same dirty-document checks as WM_CLOSE.
                return true;
            case "menu_reset_layout":
                if (_uiMode)
                {
                    var defaults=DefaultUiLayout;
                    _uiLayoutStore?.Save(_uiLayoutStore.Revision,defaults);
                    _uiLayout=defaults;
                    _uiLayoutEpoch++;
                    _uiFocusCanvas=false;
                }
                else
                {
                    _layoutStore?.Save(_layoutStore.Revision,EditorWorkspaceSettings.Default);
                    _layout=EditorWorkspaceSettings.Default;
                    _showAiTools=_layout.ShowAi;
                }
                _generation++;
                Feedback("已恢复当前工作区的默认布局");
                return true;
            case "menu_fbx":
                _showFbxTools=!_showFbxTools;
                Feedback(_showFbxTools?"已在控制台展开 FBX 预览":"已收起 FBX 预览");
                return true;
            case "project_profiles": OpenProfiles(); return true;
            case "project_recover": LoadRecovery(); return true;
            case "project_new":
                _newProject = true;
                _creation = null;
                _creationIssue = "";
                _generation++;
                return true;
            case "project_info":
                _showProjectInfo=true;
                _generation++;
                return true;
            case "project_open":
                if (filePicker?.Invoke(LocalFileKind.OpenAuthoringProject) is {} file)
                    _launchProject!(file);
                return true;
        }
        return false;
    }

    // Bind only to the close control actually offered in this frame. In
    // particular, reuse the plugin draft / export options stamped on that action.
    private void BindMenuWindow()
    {
        if (_menuWindow is not { } window || _activeMenu>=0 || _sceneReview is not null ||
            ReviewingUiFile || _uiNavigation is not null || _showKeepPlay || AiAuthoringModal) return;
        var key=(window.High,window.Low);
        if (!_actions.TryGetValue(key,out var close))
        {
            // An in-progress build temporarily replaces the normal close button.
            if (!_exportOpen) _menuWindow=null;
            return;
        }
        if (!_items.Exists(i=>i.WidgetHigh==window.High && i.WidgetLow==window.Low &&
            i.Kind==(uint)GuiItemKind.Button && i.Enabled!=0)) return;

        int section=CompactMenu && window.Menu is not (FileMenu or ProjectMenu) ? WindowMenu : window.Menu;
        ulong owner=(ulong)(10+section);
        int bar=_items.FindIndex(i=>i.Kind==(uint)GuiItemKind.ToolbarBegin && i.WidgetHigh==23 && i.WidgetLow==1);
        if (bar<0 || !_actions.ContainsKey((24,owner))) return;
        bool modal=WorkspaceDialogOpen || _showExtensions;
        if (modal)
        {
            var toolbar=_items[bar];
            toolbar.Value=1; // Native dialog exception for this bar's sole enabled button.
            _items[bar]=toolbar;
        }
        for (int i=bar+1;i<_items.Count && _items[i].Kind!=(uint)GuiItemKind.ToolbarEnd;i++)
        {
            var item=_items[i];
            if (item.Kind!=(uint)GuiItemKind.MenuButton) continue;
            if (item.WidgetLow==owner)
            {
                item.Minimum=2;
                _actions[(24,owner)]=close;
            }
            else if (modal) item.Enabled=0;
            _items[i]=item;
        }
    }

    private void ProjectInfo(ref ulong label)
    {
        BeginDialog(241,"项目信息",660,_authoring == null ? 400 : 536);
        Note(ref label,string.IsNullOrWhiteSpace(projectName)?"未命名项目":projectName,Visual.Heading);
        Note(ref label,"项目目录",Visual.Muted);
        Note(ref label,BoundMessage(projectRoot??"当前为独立场景。可从项目菜单在新窗口打开工程。",768),Visual.Default);
        Note(ref label,"当前场景",Visual.Muted);
        Note(ref label,BoundMessage(_page!.State.FilePath??"尚未关联场景文件",768),Visual.Default);
        Note(ref label,"游戏逻辑",Visual.Muted);
        if (_authoring is { } project)
        {
            Note(ref label,$"v2   ·   {project.Profile.ProfileId}   ·   {SavedState()}    ·    {project.Project.ScriptRoot.Value}/");
            Note(ref label,$"项目 ID    {project.ProjectId:D}");
            Note(ref label,$"入口    {project.Profile.StartupScene.Value}   ·   {project.Profiles.Length} 份配置");
            Note(ref label,$"开发层插件    {string.Join("、",project.Profile.Plugins.Value)}");
            var selected = project.Selection.Profiles.FirstOrDefault(p=>p.ProfileId==project.Profile.ProfileId);
            if (selected?.Problem != null) Note(ref label,BoundMessage(selected.Problem.Message, 400),Visual.Error);
            Note(ref label,"打开 v2 项目仅读取项目数据。C# 代码需单独审核后才可运行。",Visual.Muted);
        }
        else Note(ref label,gameplayAssembly is null?"未配置":System.IO.Path.GetFileName(gameplayAssembly),Visual.Default);
        Note(ref label,$"Windows / DX11    ·    {workspace.Owner.Document.ObjectCount} 个场景对象");
        AddStyled(GuiItemKind.Button,238,4,"返回工作区",new("dialog_close"),visual:Visual.Full);
        End();
    }
}
