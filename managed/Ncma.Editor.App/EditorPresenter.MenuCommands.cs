using Ncma.Editor.Services;
using Ncma.Gameplay;
using Ncma.Gui;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    // Keep the original toolbar widget identities. Compact sections share the same
    // command builders, so no separate permission or shortcut table can drift.
    private const int ProjectMenu=0, EditMenu=1, ToolsMenu=2, GameMenu=3, AiMenu=4,
        WindowMenu=5, HelpMenu=6, FileMenu=7;
    private const ulong MenuDomain=240;
    private bool SceneWorkspace => !_uiMode && !_graphMode;
    private bool HasAuthoringDraft => workspace.HasDraft || _ui?.HasDraft==true || _graphAuthor?.HasDraft==true;
    private bool CanEditHistory => !HasAuthoringDraft && !_uiTest && _page!.Play is null &&
        _page.State is { Frozen:false, EditBusy:false, HistoryInvalidated:false };
    private bool CanStartPlay => CanEditHistory && !transientSceneMeasurement;
    private bool CompactMenu => _geometry.Status.Width < 1100;
    private int _compactGroup = -1;
    private bool MenuHome => CompactMenu && _activeMenu==WindowMenu && _compactGroup<0;
    private int CurrentMenu => CompactMenu && _activeMenu==WindowMenu && _compactGroup>=0 ? _compactGroup : _activeMenu;
    private bool _showFbxTools, _cameraMenu;
    private bool _showProjectInfo;

    private void BuildMenuCommands(ref ulong label, bool writable)
    {
        _menuRows.Clear();
        if (_activeMenu<0) return;
        int menu=CurrentMenu;
        bool home=MenuHome, nested=CompactMenu && _activeMenu==WindowMenu && !home;
        float width=Math.Clamp(_geometry.Status.Width-12,1,menu is GameMenu or ToolsMenu or AiMenu || home ? 364 : 324);
        float left=Math.Max(0,Math.Min(_geometry.Status.Width-width-6,_menuAnchor));
        int panelIndex=_items.Count;
        Panel(91,_cameraMenu?"浏览相机与预览":home?"菜单":MenuNames[menu],left,48,width,1,
            nested||_cameraMenu?"Esc  返回":"Esc  关闭",Visual.Popover);
        int first=_items.Count;
        if (_cameraMenu)
        {
            Command(109,"返回游戏菜单",new("menu_camera_back"),true,"Esc");
            BuildBrowserControls();
        }
        else if (home)
        {
            foreach (int group in FullMenus)
                if (group is not (FileMenu or ProjectMenu))
                    Command((ulong)(100+group),MenuNames[group],new("menu_group",Index:group),true,"›");
            Note(ref label,"常用",Visual.Heading);
            WorkspaceLinks();
            if (transientSceneMeasurement) AiMenuEntry();
        }
        else
        {
            if (nested) Command(108,"返回全部菜单",new("menu_back"),true,"Esc");
            switch (menu)
            {
                case FileMenu: FileCommands(writable); break;
                case ProjectMenu:
                    Note(ref label,BoundMessage(string.IsNullOrWhiteSpace(projectName)?"未打开项目":projectName.Trim(),60),Visual.Heading);
                    Command(13,"新建项目…",new("project_new"),_launchProject is not null && !HasAuthoringDraft);
                    Command(10,"项目信息",new("project_info"));
                    if (_authoring != null)
                    {
                        Command(14,"C# 行为与试跑…",new("script_open"),CanStartPlay);
                        Command(15,"项目配置与联网试验…",new("project_profiles"),CanStartPlay);
                    }
                    else if (projectRoot == null && filePicker != null)
                        Command(16,"恢复中断的项目变更…",new("project_recover"),CanStartPlay);
                    Command(11,"在新窗口打开项目…",new("project_open"),filePicker is not null && _launchProject is not null && !HasAuthoringDraft);
                    PluginManagerLink();
                    if (projectRoot is not null) RefreshAssetsLink();
                    break;
                case EditMenu: EditCommands(); break;
                case ToolsMenu: ToolCommands(); break;
                case GameMenu: GameCommands(ref label); break;
                case AiMenu:
                    ToolsLink();
                    AiMenuEntry();
                    InspectionLinks();
                    break;
                case WindowMenu:
                    WorkspaceLinks();
                    if (HasSceneGrid)
                        Command(30,ShowSceneGrid?"隐藏场景网格":"显示场景网格",new("scene_grid"),!HasAuthoringDraft,"G");
                    if (_uiMode)
                        UiMenuCommand(624,_uiFocusCanvas?"恢复工作面板":"聚焦画布","ui_focus_workspace",true);
                    Command(12,"恢复默认布局",new("menu_reset_layout"),!HasAuthoringDraft && _layoutBefore is null && _uiLayoutBefore is null);
                    break;
                case HelpMenu:
                    Add(GuiItemKind.Button,238,5,"操作指南",new("workspace_guide"),value:"F1",enabled:!workspace.HasDraft && _ui?.HasDraft!=true);
                    Note(ref label,"F10 打开菜单，← → 切换分类，↑ ↓ 选择，Enter 执行。");
                    Note(ref label,"NcmaEngine  ·  Windows / DX11",Visual.Default);
                    Note(ref label,"AI  ·  "+AiHeaderStatus);
                    break;
            }
        }
        Add(GuiItemKind.Button,24,45,"关闭菜单",new("workspace_close_menu"),value:nested||_cameraMenu?"":"Esc");
        float height=48;
        for (int i=first;i<_items.Count;i++)
        {
            var item=_items[i];
            height+=item.Kind==(uint)GuiItemKind.SameLine ? 0 : item.Kind==(uint)GuiItemKind.Label && item.LabelLength>54 ? 55 : 33;
            if (item.Kind!=(uint)GuiItemKind.Button) continue;
            item.Minimum=item.Maximum=(int)Visual.Command;
            var key=(item.WidgetHigh,item.WidgetLow);
            if (item.Enabled!=0 && _actions.TryGetValue(key,out var action) && !AllowedWithDraft(action.Kind))
                item.Enabled=0;
            if (item.Enabled!=0) _menuRows.Add(key);
            if (item.Enabled!=0 && _menuCursor==key) item.Value=_scrollToCommand?2:1;
            else if (_resetMenuScroll && i==first) item.Value=3;
            _items[i]=item;
        }
        _scrollToCommand=_resetMenuScroll=false;
        if (_menuCursor is {} cursor && !_menuRows.Contains(cursor)) _menuCursor=null;
        var panel=_items[panelIndex];
        panel.Value=2;
        panel.Rect[3]=Math.Max(1,Math.Min(height,_geometry.Status.Y-54));
        _items[panelIndex]=panel;
        End();
    }

    private bool AllowedWithDraft(string kind)
    {
        if (kind is "workspace_close_menu" or "menu_exit" or "menu_back" or "menu_group") return true;
        if (_graphMode && _graphAuthor?.HasDraft==true)
            return kind is "anim_prepare" or "anim_arrange" or "menu_key" or "workspace_guide" or "project_info";
        if (_uiMode && _ui?.HasDraft==true)
            return kind is "ui_switch" or "anim_switch" or "ui_focus_workspace" or "ui_choose_open" or "ui_choose_new" or "ui_save";
        return !workspace.HasDraft;
    }

    private void Command(ulong id,string label,ActionView action,bool enabled=true,string shortcut="") =>
        Add(GuiItemKind.Button,MenuDomain,id,label,action,value:shortcut,enabled:enabled);

    private void UiMenuCommand(ulong id,string text,string kind,bool enabled,string hint="") =>
        Add(GuiItemKind.Button,31,id,text,new(kind,Operation:new UiIntent(_ui!.Stamp)),value:hint,enabled:enabled);

    private void FileCommands(bool writable)
    {
        bool ready=writable && CanEditHistory;
        if (_uiMode && _ui is not null)
        {
            UiMenuCommand(620,"新建 UI…","ui_choose_new",filePicker is not null && !_uiTest && !_page!.State.Frozen,"Ctrl+N");
            UiMenuCommand(621,"打开 UI…","ui_choose_open",filePicker is not null && !_uiTest,"Ctrl+O");
            UiMenuCommand(622,_ui.HasDraft?"保存 UI 草稿":"校验 UI 文件","ui_save",_ui.DocumentId!=Guid.Empty&&!_uiTest,"Ctrl+S");
            UiMenuCommand(623,"UI 文档、权限与发布","ui_files",!_ui.HasDraft);
        }
        else if (_graphMode)
        {
            Command(20,"填写新图参数",new("menu_key",Index:78),ready,"Ctrl+N");
            GraphLink(2,"打开动画图…","Ctrl+O");
            GraphLink(8,"开始编辑草稿");
            GraphLink(10,"验证并准备保存","Ctrl+S");
            Add(GuiItemKind.Button,238,10,"返回场景工作区",new("anim_switch"),enabled:!HasAuthoringDraft);
        }
        else
        {
            Standard(3,"新建场景","new",ready,"Ctrl+N");
            Standard(40,"打开场景…","browse_open",ready && filePicker is not null,"Ctrl+O");
            Standard(5,"保存场景","save",ready && CanSaveScene,"Ctrl+S");
            Standard(41,"场景另存为…","browse_save",ready && filePicker is not null,"Ctrl+Shift+S");
            Add(GuiItemKind.Button,24,40,"场景文件与路径",new("workspace_files"),enabled:ready);
        }
        Add(GuiItemKind.Button,88,1,"构建设置…",new("extensions_export_open"),
            enabled:ready && !HasAuthoringDraft && filePicker is not null && _page?.Play is null);
        Command(1,"退出编辑器",new("menu_exit"),true,"Alt+F4");
    }

    private void Standard(ulong id,string label,string kind,bool enabled,string shortcut="") =>
        Add(GuiItemKind.Button,25,id,label,new(kind),value:shortcut,enabled:enabled);

    // Reuse the graph panel's stamped action and its existing edit gate.
    private void GraphLink(ulong id,string label,string hint="")
    {
        var item=_items.Find(i=>i.WidgetHigh==50 && i.WidgetLow==id && i.Kind==(uint)GuiItemKind.Button);
        _actions.TryGetValue((50,id),out var action);
        Add(GuiItemKind.Button,MenuDomain,200+id,label,action,value:hint,
            enabled:action is not null && item.Enabled!=0 && (id is not (11 or 12) || CanEditHistory));
    }

    private void EditCommands()
    {
        var page=_page!;
        bool ready=CanEditHistory;
        if (_graphMode)
        {
            GraphLink(11,"撤销","Ctrl+Z");
            GraphLink(12,"重做","Ctrl+Y");
            Command(21,"搜索节点",new("menu_key",Index:70),_animDefinition is not null,"Ctrl+F");
            GraphLink(27,"自动排列节点");
        }
        else
        {
            Standard(6,"撤销","undo",ready && page.State.UndoCount>0,"Ctrl+Z");
            Standard(7,"重做","redo",ready && page.State.RedoCount>0,"Ctrl+Y");
            if (_uiMode)
            {
                bool editing=ready && !_uiFocusCanvas && _uiDefinition is not null;
                Command(21,"搜索图层",new("menu_key",Index:70),editing,"Ctrl+F");
                Command(22,"重命名图层",new("menu_key",Index:291),editing && _ui!.Writable &&
                    _uiController.Selection.Length==1 && !_uiController.Locked(_uiController.Selection[0]),"F2");
                UiMenuCommand(625,"定位所选图层","ui_focus",!_uiTest && !HasAuthoringDraft && _uiDefinition is not null,"F");
                UiMenuCommand(626,"恢复画布比例","ui_reset",!_uiTest && !HasAuthoringDraft,"1:1");
            }
            else
            {
                Command(23,"新建对象",new("create"),ready);
                Command(21,"搜索对象",new("menu_key",Index:70),!HasAuthoringDraft,"Ctrl+F");
                Command(24,"搜索资源",new("menu_assets"),!HasAuthoringDraft && _assetWorkflow is not null &&
                    (_assetWorkflow.Count>0 || _assetSearch.Length>0),"Ctrl+Shift+F");
                Command(22,"重命名对象",new("menu_key",Index:291),ready && page.Selected is not null,"F2");
                Command(25,"删除对象…",new("menu_key",Index:261),ready && page.Selected is not null,"Delete");
            }
        }
        PluginManagerLink();
    }

    private void PluginManagerLink() =>
        Add(GuiItemKind.Button,87,1,"插件管理器",new("extensions_plugins_open"),enabled:!HasAuthoringDraft);
    private void RefreshAssetsLink() =>
        Add(GuiItemKind.Button,14,3,"刷新渲染资源",new("render_refresh"),enabled:CanEditHistory);
    private void ToolsLink() =>
        Add(GuiItemKind.Button,24,44,CompactTools?(_toolsOverlay?"收起 AI 工具面板":"打开 AI 工具面板"):
            (_uiMode?_uiLayout.ShowAi:_showAiTools)?"隐藏 AI 工具侧栏":"显示 AI 工具侧栏",new("workspace_ai"),enabled:!HasAuthoringDraft);

    private void WorkspaceLinks()
    {
        ToolsLink();
        SwitchLinks();
    }

    private void ToolCommands()
    {
        bool ready=!HasAuthoringDraft;
        Add(GuiItemKind.Button,24,41,"本机偏好",new("preferences_toggle"),enabled:ready && preferences is not null);
        if (SceneWorkspace)
        {
            bool previews=preferences?.Current.ShowPreviews!=false;
            Command(26,_showFbxTools?"收起 FBX 预览":"FBX 独立预览",new("menu_fbx"),ready && previews && fbxPreview is not null);
            Add(GuiItemKind.Button,24,42,_showAnimation?"收起动作动画实验室":"动作动画实验室",new("animation_toggle"),enabled:ready && previews && animationPreview is not null);
            Add(GuiItemKind.Button,24,43,_showCharacters?"收起角色调试":"角色调试",new("character_toggle"),enabled:ready && _characters is not null);
        }
        if (_uiMode)
            UiMenuCommand(627,_uiTest?"退出隔离预览":"启动隔离预览","ui_test",ready && _ui!.DocumentId!=Guid.Empty && _uiPreview?.Prepared==true);
        ExtensionMenuEntry();
        InspectionLinks();
        ReviewPlayLink();
        SwitchLinks();
    }

    private void SwitchLinks()
    {
        bool canLeave=_graphAuthor?.HasDraft!=true && !workspace.HasDraft;
        Add(GuiItemKind.Button,24,46,_uiMode?"场景工作区":"UI 创作工作区",new("ui_switch"),enabled:canLeave && _ui is not null);
        Add(GuiItemKind.Button,24,48,_graphMode?"场景工作区":"动画图创作工作区",new("anim_switch"),enabled:canLeave && _graphAuthor is not null);
    }

    private void InspectionLinks()
    {
        if (!_uiMode) Add(GuiItemKind.Button,24,47,"动画图检查 / 只读 MCP 审批",new("graph_toggle"),enabled:_graphs is not null);
        if (SceneWorkspace) Add(GuiItemKind.Button,24,49,"动画图运行观察 / MCP 审批",new("animruntime_toggle"),enabled:_animationRuntime is not null);
        Add(GuiItemKind.Button,24,70,"AI 工作流审批 / 回执",new("wf_toggle"),enabled:workspace.Owner.Workflows is not null);
        if (SceneWorkspace)
        {
            Add(GuiItemKind.Button,24,74,"AI 领域提案 / 精确观察 / 差异确认",new("domain_toggle"),enabled:workspace.Owner.DomainProposals is not null);
            Add(GuiItemKind.Button,24,71,"运行对象检查 / 只读 MCP 审批",new("runtime_toggle"),enabled:_runtimeInspection is not null);
        }
        Add(GuiItemKind.Button,24,77,"性能诊断…",new("extensions_diagnosis_open"),enabled:!HasAuthoringDraft);
        Add(GuiItemKind.Button,24,73,"任务调度 / 本地只读诊断",new("schedule_toggle"));
    }

    private void ReviewPlayLink() =>
        Add(GuiItemKind.Button,24,72,"审阅并保留 Play 改动（本地）",new("keep_play_toggle"),enabled:workspace.Owner.RuntimeChanges is not null);

    private void GameCommands(ref ulong label)
    {
        var page=_page!;
        bool enabled=!HasAuthoringDraft && !_uiTest;
        bool paused=page.Play?.State==PlayState.Paused;
        Standard(15,"运行","start",CanStartPlay);
        Standard(16,"暂停","pause",enabled && page.Play?.State==PlayState.Running);
        Standard(17,"继续","resume",enabled && paused);
        Standard(18,"固定步单步","step",enabled && paused);
        Standard(19,"重新运行","restart",enabled && page.Play is not null);
        Standard(21,"停止","stop",!HasAuthoringDraft && page.Play is not null);
        Standard(20,"重载已配置 C# 逻辑","reload",gameplayAssembly is not null && CanEditHistory,SceneWorkspace?"Ctrl+Shift+R":"");
        ReviewPlayLink();
        if (!SceneWorkspace) return;
        Note(ref label,"场景视口",Visual.Heading);
        Command(27,"对准所选对象",new("menu_key",Index:70,Field:"focus"),CanEditHistory && page.Selected is not null,"F");
        Command(28,"重置浏览相机",new("menu_key",Index:268),CanEditHistory,"Home");
        Add(GuiItemKind.Button,14,1,"独立浏览相机",new("browser_camera"),enabled:CanEditHistory);
        Add(GuiItemKind.Button,14,2,"使用选中场景相机",new("scene_camera",page.Selected?.Id??Guid.Empty),
            enabled:CanEditHistory && page.Selected?.Components.Any(c=>c.TypeId==CameraData.TypeId)==true);
        Add(GuiItemKind.Button,14,4,"返回上次场景相机",new("return_camera"),value:"Shift+Home",
            enabled:CanEditHistory && SceneCamera==Guid.Empty && CanReturnToSceneCamera());
        if (projectRoot is not null) RefreshAssetsLink();
        Command(29,"浏览相机与预览参数",new("menu_camera"),CanEditHistory,"›");
    }
}
