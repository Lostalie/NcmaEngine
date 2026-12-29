using Ncma.Gameplay;
using Ncma.Gui;
using Ncma.Editor.Services;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private int _activeMenu = -1;
    private bool _playMenu;
    private float _menuAnchor;
    private static readonly string[] MenuNames = ["项目","编辑","工具","游戏","AI","窗口","帮助","文件"];
    private static readonly int[] FullMenus = [7,0,1,2,3,4,5,6], CompactMenus = [7,0,5];
    private bool _showAiTools = true, _showSceneFiles;
    private bool _toolsOverlay;
    private bool CompactTools => _geometry.Status.Width < 1200 || (_uiMode && _uiFocusCanvas);
    private string _objectSearch = "";
    private WorkspaceGeometry _geometry;
    private EditorWorkspaceSettingsStore? _layoutStore;
    private EditorWorkspaceSettings _layout=EditorWorkspaceSettings.Default;
    private EditorWorkspaceSettings? _layoutBefore;
    public void AttachLayout(EditorWorkspaceSettingsStore store){_layoutStore=store;_layout=store.Current;_showAiTools=_layout.ShowAi;if(store.Diagnostic.Length>0)Record(store.Diagnostic);}
    private readonly record struct WorkspaceRect(float X,float Y,float Width,float Height);
    private readonly record struct WorkspaceGeometry(WorkspaceRect Objects,WorkspaceRect Inspector,WorkspaceRect Assets,WorkspaceRect Console,WorkspaceRect Ai,WorkspaceRect Status);
    private void ArrangeWorkspace(float width,float height)
    {
        const float top=48,gap=6,status=28;
        float usable=Math.Max(1,height-top-status-gap);
        float bottom=usable*_layout.Bottom,body=Math.Max(1,usable-bottom-gap);
        float ai=_showAiTools&&width>=1200?Math.Clamp(width*_layout.Ai,180,400):0;
        float available=width-(ai>0?ai+gap:0);
        float left=Math.Clamp(available*_layout.Left,140,400),right=Math.Clamp(available*_layout.Right,190,440);
        if(available<640){left=available*.22f;right=available*.27f;}
        float center=Math.Max(1,available-left-right-gap*2);
        _geometry=new(new(0,top,left,body),new(left+gap+center+gap,top,right,body),
            new(0,top+body+gap,left+gap+center*_layout.Assets,bottom),
            new(left+gap+center*_layout.Assets+gap,top+body+gap,Math.Max(1,available-left-gap-center*_layout.Assets-gap),bottom),
            new(available+gap,top,ai,usable),new(0,height-status,width,status));
        Viewport=(left+gap+8,top+34+8,Math.Max(1,center-16),Math.Max(1,body-34-16));
    }
    private void WorkspaceSplitters(){
        if(_layoutStore is null||_geometry.Status.Width<640)return;
        var g=_geometry;float available=g.Inspector.X+g.Inspector.Width,center=g.Inspector.X-g.Objects.Width-12;
        Split(1,new(g.Objects.Width,48,6,g.Objects.Height),0,available*.12f,available*.3f);
        Split(2,new(g.Inspector.X-6,48,6,g.Inspector.Height),0,available*(1-.32f)-6,available*(1-.16f)-6);
        Split(3,new(0,g.Assets.Y-6,available,6),1,48+(g.Status.Y-54)*.55f,48+(g.Status.Y-54)*.85f);
        Split(4,new(g.Console.X-6,g.Console.Y,6,g.Console.Height),0,g.Objects.Width+6+center*.35f,g.Objects.Width+6+center*.8f);
        if(g.Ai.Width>0)Split(5,new(g.Ai.X-6,48,6,g.Ai.Height),0,g.Status.Width*(1-.28f)-6,g.Status.Width*(1-.14f)-6);
        void Split(ulong id,WorkspaceRect rect,int axis,float min,float max){Panel(300+id,"",rect.X,rect.Y,rect.Width,rect.Height);var panel=_items[^1];panel.Value=3;_items[^1]=panel;Add(GuiItemKind.Splitter,32,id,"",new("layout_split",Index:(int)id,Operation:_layoutStore.Revision),number:axis,min:min,max:max);var item=_items[^1];item.Rect[0]=rect.X;item.Rect[1]=rect.Y;item.Rect[2]=rect.Width;item.Rect[3]=rect.Height;_items[^1]=item;End();}
    }
    private bool ApplyLayout(ActionView action,GuiEvent e){
        if(action.Kind!="layout_split")return false;if(_layoutStore is null||(ulong)action.Operation! !=_layoutStore.Revision)throw new InvalidOperationException("Stale workspace split.");
        if(e.Phase==1){CancelUi();workspace.CancelDraft();_layoutBefore=_layout;return true;}
        if(_layoutBefore is null)throw new InvalidOperationException("Workspace split missing start.");
        float available=_geometry.Inspector.X+_geometry.Inspector.Width,center=_geometry.Inspector.X-_geometry.Objects.Width-12;
        _layout=EditorWorkspaceSettings.Validate(action.Index switch{
            1=>_layout with{Left=Math.Clamp((float)e.Value/available,.12f,.3f)},2=>_layout with{Right=Math.Clamp((available-6-(float)e.Value)/available,.16f,.32f)},
            3=>_layout with{Bottom=Math.Clamp(1-((float)e.Value-48)/(_geometry.Status.Y-54),.15f,.45f)},4=>_layout with{Assets=Math.Clamp(((float)e.Value-_geometry.Objects.Width-6)/center,.35f,.8f)},
            5=>_layout with{Ai=Math.Clamp((_geometry.Status.Width-6-(float)e.Value)/_geometry.Status.Width,.14f,.28f)},_=>throw new ArgumentException("Workspace split axis.")});
        // A drag keeps its presentation identity until deactivation. Changing it on
        // every motion clears ImGui's active ID and drops the remaining gesture.
        if(e.Phase==3){_layoutStore.Save(_layoutStore.Revision,_layout with{ShowAi=_showAiTools});_layoutBefore=null;_generation++;}return true;
    }
    private void Region(ulong id,string name,WorkspaceRect rect,string headerStatus = "")
    {
        var icon = id switch
        {
            2 or 201 or 401 => Visual.Objects, 3 or 203 or 403 => Visual.Inspector,
            202 or 402 or 404 => Visual.Viewport, 92 or 204 => Visual.Folder,
            4 or 205 or 405 => Visual.Console, 93 or 406 => Visual.Tools, _ => Visual.Default
        };
        Panel(id,name,rect.X,rect.Y,rect.Width,rect.Height,headerStatus,icon);
        if(id is 94 or 408){var item=_items[^1];item.Value=1;_items[^1]=item;}
    }
    private void ToggleTools()
    {
        _activeMenu=-1;
        if (CompactTools)
        {
            // Narrow windows and focused canvases cannot fit a docked pane.
            // Opening their temporary pane must not overwrite the wide layout.
            _toolsOverlay=!_toolsOverlay;
            _showPreferences=false;
            _generation=checked(_generation+1);
        }
        else if (_uiMode)
        {
            _uiLayout=_uiLayout with { ShowAi=!_uiLayout.ShowAi };
            SaveUiLayout();
        }
        else
        {
            _showAiTools=!_showAiTools;
            _layoutStore?.Save(_layoutStore.Revision,_layout with { ShowAi=_showAiTools });
            _generation=checked(_generation+1);
        }
    }

    private bool BeginTools(ulong id=93,string title="AI 工具")
    {
        if (!CompactTools) _toolsOverlay=false;
        if (_geometry.Ai.Width>0) Region(id,title,_geometry.Ai,AiHeaderStatus);
        else if (_toolsOverlay || (SceneWorkspace && _activeMenu==AiMenu))
        {
            float width=Math.Max(1,Math.Min(340,_geometry.Status.Width-12)), top=_uiMode ? 92 : 48;
            Panel(id,title,_geometry.Status.Width-width-6,top,width,_geometry.Status.Y-top-6,AiHeaderStatus,_toolsOverlay?Visual.Popover:Visual.Tools);
            if (_toolsOverlay)
            {
                var panel=_items[^1];panel.Value=2;_items[^1]=panel;
                Add(GuiItemKind.Button,24,69,"收起工具面板",new("workspace_ai"));
            }
        }
        else return false;
        return true;
    }

    private void WorkspaceToolbar(float width)
    {
        // Keep the current section attached to a visible button after a resize.
        if (_activeMenu>=0 && !_playMenu)
        {
            if (CompactMenu && _activeMenu is not (FileMenu or ProjectMenu or WindowMenu))
            { _compactGroup=_activeMenu; _activeMenu=WindowMenu; }
            else if (!CompactMenu && _activeMenu==WindowMenu && _compactGroup>=0)
            { _activeMenu=_compactGroup; _compactGroup=-1; }
        }
        var page=_page!;
        Panel(90,"",0,0,1,1);Add(GuiItemKind.Theme,24,90,"",number:3);End();
        Add(GuiItemKind.ToolbarBegin,23,1,"NcmaEngine menu");SetRect(0,0,width,48);
        float x=8;
        _menuAnchor = 8;
        foreach(int menu in width>=1100?FullMenus:CompactMenus)
            Menu((ulong)(10+menu),width<1100&&menu==5?"菜单":MenuNames[menu],"workspace_menu",menu,48,0,
                _activeMenu==menu && !(menu==3 && _playMenu) ? 2 : 0);
        float controls = width-(width>=1100?330:202);
        bool locked = HasAuthoringDraft || _uiTest;
        if (x+98<=controls && !_graphMode && !_uiMode)
        {
            Add(GuiItemKind.ToolbarDivider,23,8,"");SetRect(x+4,13,1,22);x+=12;
            bool editable = CanEditHistory;
            Menu(80,"","undo",0,34,11,0,editable && page.State.UndoCount>0);
            Menu(81,"","redo",0,34,12,0,editable && page.State.RedoCount>0);
        }
        x=Math.Max(x+8,controls);
        bool paused=page.Play?.State==PlayState.Paused;
        bool running=page.Play?.State==PlayState.Running;
        Menu(30,running?"暂停":paused?"继续":"运行",running?"pause":paused?"resume":"start",0,80,running?8:7,1,
            !locked && (running || paused || CanStartPlay));
        x-=3;
        Menu(31,"","workspace_menu",3,30,14,_activeMenu==3&&_playMenu?2:0);
        Menu(32,"","stop",0,34,10,0,page.Play is not null && !HasAuthoringDraft);
        if(width>=1100)
        {
            Add(GuiItemKind.ToolbarDivider,23,9,"");SetRect(x+4,13,1,22);x+=10;
            Menu(33,"Windows / DX11",null,0,118,0,0,false);
        }
        Menu(34,"","preferences_toggle",0,34,4,_showPreferences?2:0,preferences is not null && !HasAuthoringDraft);
        Add(GuiItemKind.ToolbarEnd,0,0,"");
        void Menu(ulong id,string label,string? action,int index,float size,int icon,int role=0,bool enabled=true)
        {
            if(x+size>width-6)return;
            if (role==2) _menuAnchor=x;
            string tip=id==33?"当前平台和渲染 API":id==34?"编辑器本机偏好":id==32?"停止 Play":id==31?"运行控制":label;
            if (id == 80) tip = "撤销  Ctrl+Z  " + HistoryLabel(page.State.UndoLabel);
            if (id == 81) tip = "重做  Ctrl+Y  " + HistoryLabel(page.State.RedoLabel);
            Add(GuiItemKind.MenuButton,24,id,label,action is null?null:new(action,Index:index),value:tip,number:icon,min:role,max:2,enabled:enabled&&action is not null);SetRect(x,7,size,34);x+=size+4;
        }
    }
    internal static string WindowTitle(string? name)=>"NcmaEngine - "+BoundMessage(string.IsNullOrWhiteSpace(name)?"未命名项目":name.Trim(),200);
    private static string WorkspaceLabel(string label)=>label switch {
        "+ GameObject"=>"+ 新建对象","Previous page"=>"上一页","Next page"=>"下一页","Name"=>"名称",
        "Previous components"=>"上一页组件","Next components"=>"下一页组件","Add Transform"=>"添加变换",
        "Component JSON"=>"组件 JSON","Component JSON page"=>"组件 JSON 分页",
        "Previous JSON page"=>"上一页 JSON","Next JSON page"=>"下一页 JSON",
        "Previous bindings"=>"上一页脚本","Next bindings"=>"下一页脚本","Previous script types"=>"上一页类型","Next script types"=>"下一页类型",
        "Type UUID to confirm deletion"=>"确认删除 UUID","Delete confirmed object"=>"删除已确认对象",
        "Enable local MCP"=>"启用本机 MCP","Disable local MCP"=>"停用本机 MCP",
        "Older Console page"=>"上一页日志","Newer Console page"=>"下一页日志","Latest Console page"=>"最新日志",
        "Previous assets"=>"上一页资源","Next assets"=>"下一页资源",
        "Position X"=>"位置 X","Position Y"=>"位置 Y","Position Z"=>"位置 Z",
        "Rotation X"=>"旋转 X","Rotation Y"=>"旋转 Y","Rotation Z"=>"旋转 Z","Rotation W"=>"旋转 W",
        "Scale X"=>"缩放 X","Scale Y"=>"缩放 Y","Scale Z"=>"缩放 Z",
        "Browser yaw"=>"水平角度","Browser pitch"=>"俯仰角度","Browser distance"=>"相机距离",
        "Pan left"=>"向左","Pan right"=>"向右","Pan up"=>"向上","Pan down"=>"向下",
        "Reset independent camera"=>"重置浏览相机","Hide Action Animation Lab"=>"收起动作动画实验室",
        "Pause isolated Edit animation clock"=>"暂停编辑器动画预览","Edit clip scrub seconds (nonpersistent)"=>"预览时间（秒）",
        "Absolute FBX path"=>"FBX 完整路径","Import FBX"=>"导入预览","Open FBX..."=>"选择 FBX…",
        "Preview Undo"=>"撤销预览操作","Preview Redo"=>"重做预览操作",
        "Show Console"=>"显示控制台日志","Show isolated previews"=>"显示独立预览",
        "Font path (restart)"=>"字体路径","Font size (restart)"=>"字号",
        "Save local preferences"=>"保存本机偏好","Preferences Undo"=>"撤销偏好","Preferences Redo"=>"重做偏好",
        "Previous subassets"=>"上一页子资源","Next subassets"=>"下一页子资源",
        "Placement X"=>"放置 X","Placement Y"=>"放置 Y","Placement Z"=>"放置 Z",
        "Prepare model placement / drag model to viewport"=>"准备放置模型，或将模型拖入视口",
        "Assign to selected object"=>"分配给选中对象",
        "Create prepared model objects (one Undo)"=>"创建已准备的模型对象（可一次撤销）",
        "Static-only import"=>"仅导入静态网格","Start approved import"=>"开始已批准的导入",
        "Review exact asset-read scope / paired audience"=>"审阅读取范围与已配对客户端",
        "Revoke all asset-read grants"=>"撤销全部资源读取授权","Clear asset-read selection"=>"清空读取选择",
        "New"=>"新建","Open"=>"打开","Save"=>"保存","Undo"=>"撤销","Redo"=>"重做",
        "Open Scene..."=>"打开场景…","Save Scene As..."=>"场景另存为…",
        "Confirm replacing unsaved document"=>"确认替换未保存的文档","Scene path (.ncmascene)"=>"场景路径 (.ncmascene)",
        "Width"=>"宽度","Height"=>"高度","Rotation"=>"旋转","FontSize"=>"字号","Opacity"=>"不透明度",
        "CornerRadius"=>"圆角半径","Gap"=>"间距","AnchorX"=>"锚点 X","AnchorY"=>"锚点 Y",
        "MinWidth"=>"最小宽度","MinHeight"=>"最小高度","MaxWidth"=>"最大宽度","MaxHeight"=>"最大高度",
        "PaddingLeft"=>"左内边距","PaddingTop"=>"上内边距","PaddingRight"=>"右内边距","PaddingBottom"=>"下内边距",
        "Flow：0/1/2"=>"排列方式 0/1/2","WidthMode：0/1/2"=>"宽度模式 0/1/2","HeightMode：0/1/2"=>"高度模式 0/1/2",
        "Visible"=>"可见","Locked"=>"锁定","Clip"=>"裁剪","Fill RGBA / 0..1"=>"填充 RGBA（0 到 1）",
        "Foreground RGBA"=>"前景 RGBA","预览 Width"=>"预览宽度","预览 Height"=>"预览高度","预览 Safe"=>"预览安全边距",
        "Enabled"=>"启用","Remove binding"=>"移除脚本绑定",_=>label
    };
    private void WorkspaceMenu(ref ulong labelId,bool writable)
    {
        if (_showPreferences && preferences is not null && _pendingPreferences is { } prefs)
        {
            float pw = Math.Min(400, _geometry.Status.Width - 12);
            Panel(95, "本机偏好", _geometry.Status.Width-pw-6, 48, pw, Math.Min(342, _geometry.Status.Y-54), visual:Visual.Popover);
            var panel = _items[^1]; panel.Value = 2; _items[^1] = panel;
            Add(GuiItemKind.Button, 24, 52, "关闭偏好", new("preferences_toggle"));
            BuildLocalPreferences(preferences, prefs, ref labelId);
            End();
        }
        BuildMenuCommands(ref labelId, writable);
    }
}
