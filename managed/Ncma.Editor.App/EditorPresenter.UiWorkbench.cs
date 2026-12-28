using System.Globalization;
using System.Numerics;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Ui;

namespace Ncma.Editor.App;

// Dedicated view state only: never writes author content or scene layout.
internal sealed unsafe partial class EditorPresenter
{
    private static readonly EditorWorkspaceSettings DefaultUiLayout = EditorWorkspaceSettings.Default with { Left=.18f,Right=.24f,Bottom=.25f,ShowAi=false };
    private EditorWorkspaceSettings _uiLayout = DefaultUiLayout;
    private EditorWorkspaceSettings? _uiLayoutBefore;
    private EditorWorkspaceSettingsStore? _uiLayoutStore;
    private ulong _uiLayoutEpoch;
    private WorkspaceRect _uiCanvasRect;
    private bool _uiShelf=true,_uiHand;
    private string _uiSearch="";
    private readonly HashSet<Guid> _uiCollapsed=[];
    private bool _uiCloseReady;
    internal bool UiCloseReady=>_uiCloseReady;
    internal bool UiCloseReviewRequired=>_ui is {HasDraft:true}&&!_uiCloseReady;
    public void AttachUiLayout(EditorWorkspaceSettingsStore store)
    {
        _uiLayoutStore=store;_uiLayout=store.Current;
        if(store.Diagnostic.Length>0)Record(store.Diagnostic);
    }
    private void CancelUiLayout()
    {
        if(_uiLayoutBefore is not null){_uiLayout=_uiLayoutBefore;_uiLayoutBefore=null;}
    }
    internal static Vector2 UiWorkbenchPoint(Vector2 local,Vector2 pan,float zoom)
    {
        if(!float.IsFinite(local.X+local.Y+pan.X+pan.Y+zoom)||zoom<=0)throw new ArgumentException("Invalid workbench transform.");
        var point=(local-pan)/zoom;
        if(!float.IsFinite(point.X+point.Y))throw new ArgumentException("Workbench transform overflow.");
        return point;
    }
    // The platform must explicitly acknowledge the pending OS close before showing
    // this review. Returning false means no draft review is needed, not permission
    // to discard other authoring services' state.
    public bool ReviewUiClose()
    {
        if(_uiCloseReady)return false;
        if(_ui is not {HasDraft:true})return false;
        _uiMode=true;_graphMode=false;
        return RequestUiNavigation(new("ui_close_request",Operation:new UiIntent(_ui.Stamp)));
    }
    private void ArrangeUiWorkspace(float width,float height)
    {
        const float top=92,gap=6;
        float statusY=Math.Max(top+1,height-28),usable=Math.Max(1,statusY-top-gap);
        float ai=!_uiFocusCanvas&&_uiLayout.ShowAi&&width>=1200?Math.Clamp(width*_uiLayout.Ai,180,360):0;
        float available=Math.Max(1,width-(ai>0?ai+gap:0));
        float left=_uiFocusCanvas?0:available*_uiLayout.Left,right=_uiFocusCanvas?0:available*_uiLayout.Right;
        float center=Math.Max(1,available-left-right-(_uiFocusCanvas?0:2*gap));
        float bottom=!_uiFocusCanvas&&_uiShelf?usable*_uiLayout.Bottom:0,body=Math.Max(1,usable-(bottom>0?bottom+gap:0));
        float x=_uiFocusCanvas?0:left+gap;
        _uiCanvasRect=new(x,top,center,body);
        _geometry=new(new(0,top,left,body),new(x+center+gap,top,right,body),
            new(0,top+body+gap,available*_uiLayout.Assets-gap/2,bottom),
            new(available*_uiLayout.Assets+gap/2,top+body+gap,Math.Max(1,available*(1-_uiLayout.Assets)-gap/2),bottom),
            new(available+gap,top,ai,usable),new(0,statusY,width,28));
        Viewport=(x+8,top+42,Math.Max(1,center-16),Math.Max(1,body-50));
    }
    private void BuildUiToolbar(ref ulong label)
    {
        Add(GuiItemKind.ToolbarBegin,140,1,"UI 制作");SetRect(0,48,_geometry.Status.Width,40);
        float x=6;
        Button(4,"场景","ui_switch",null,58);
        Button(5,_uiTest?"退出预览":"预览","ui_test",null,70,_ui is {HasDraft:false}&&_ui.DocumentId!=Guid.Empty&&_uiPreview?.Prepared==true);
        Button(87,_uiFocusCanvas?"恢复面板":"聚焦画布","ui_focus_workspace",null,82);
        Button(610,_uiShelf?"收起工具":"文档/工具","ui_shelf",null,82);
        Button(611,"AI","ui_view_ai",null,40,true,_toolsOverlay||_geometry.Ai.Width>0);
        Button(612,"平移","ui_hand",null,52,true,_uiHand);
        Button(613,"选择","ui_tool",UiCanvasTool.Move,52,true,!_uiHand&&_uiController.Tool==UiCanvasTool.Move);
        Button(614,"缩放柄","ui_tool",UiCanvasTool.Resize,66,true,!_uiHand&&_uiController.Tool==UiCanvasTool.Resize);
        Button(615,"旋转","ui_tool",UiCanvasTool.Rotate,52,true,!_uiHand&&_uiController.Tool==UiCanvasTool.Rotate);
        Button(616,"适应","ui_fit",null,52);
        Button(617,"1:1","ui_reset",null,44);
        Button(618,"定位","ui_focus",null,52);
        Add(GuiItemKind.ToolbarEnd,0,0,"");
        void Button(ulong id,string text,string kind,object? payload,float size,bool enabled=true,bool selected=false)
        {
            if(x+size>_geometry.Status.Width-4)return;
            Add(GuiItemKind.MenuButton,31,id,text,new(kind,Operation:new UiIntent(_ui!.Stamp,payload)),value:text,number:0,min:selected?2:0,max:2,enabled:enabled);
            SetRect(x,51,size,32);x+=size+4;
        }
    }
    private void UiWorkspaceSplitters()
    {
        if(_geometry.Status.Width<640)return;
        var g=_geometry;float available=g.Inspector.X+g.Inspector.Width;
        Split(1,new(g.Objects.Width,92,6,g.Objects.Height),0,available*.12f,available*.3f);
        Split(2,new(g.Inspector.X-6,92,6,g.Inspector.Height),0,available*(1-.32f)-6,available*(1-.16f)-6);
        if(_uiShelf){
            Split(3,new(0,g.Assets.Y-6,available,6),1,92+(g.Status.Y-98)*.55f,92+(g.Status.Y-98)*.85f);
            Split(4,new(g.Console.X-6,g.Console.Y,6,g.Console.Height),0,available*.35f-3,available*.8f-3);
        }
        if(g.Ai.Width>0)Split(5,new(g.Ai.X-6,92,6,g.Ai.Height),0,g.Status.Width*(1-.28f)-6,g.Status.Width*(1-.14f)-6);
        void Split(ulong id,WorkspaceRect r,int axis,float min,float max)
        {
            Panel(330+id,"",r.X,r.Y,r.Width,r.Height);var p=_items[^1];p.Value=3;_items[^1]=p;
            Add(GuiItemKind.Splitter,144,id,"",new("ui_layout_split",Index:(int)id,Operation:_uiLayoutEpoch),number:axis,min:min,max:max);
            SetRect(r.X,r.Y,r.Width,r.Height);End();
        }
    }
    private void SaveUiLayout()
    {
        _uiLayoutStore?.Save(_uiLayoutStore.Revision,_uiLayout);
        _uiLayoutEpoch++;_generation++;
    }
    private bool ApplyUiWorkbench(ActionView action,GuiEvent e,string text)
    {
        if(action.Kind=="workspace_ai"&&_uiMode){if(e.Phase==3)ToggleTools();return true;}
        if(action.Kind=="ui_layout_split"){
            if((ulong)action.Operation! !=_uiLayoutEpoch||_ui!.HasDraft)throw new InvalidOperationException("Stale/busy UI layout.");
            if(e.Phase==1){_uiLayoutBefore=_uiLayout;return true;}
            if(_uiLayoutBefore is null)throw new InvalidOperationException("UI splitter activation required.");
            float available=_geometry.Inspector.X+_geometry.Inspector.Width;
            _uiLayout=EditorWorkspaceSettings.Validate(action.Index switch{
                1=>_uiLayout with{Left=Math.Clamp((float)e.Value/available,.12f,.3f)},
                2=>_uiLayout with{Right=Math.Clamp((available-6-(float)e.Value)/available,.16f,.32f)},
                3=>_uiLayout with{Bottom=Math.Clamp(1-((float)e.Value-92)/(_geometry.Status.Y-98),.15f,.45f)},
                4=>_uiLayout with{Assets=Math.Clamp(((float)e.Value+3)/available,.35f,.8f)},
                5=>_uiLayout with{Ai=Math.Clamp((_geometry.Status.Width-6-(float)e.Value)/_geometry.Status.Width,.14f,.28f)},
                _=>throw new ArgumentException("UI splitter.")});
            if(e.Phase==3){SaveUiLayout();_uiLayoutBefore=null;}return true;
        }
        if(action.Kind is not ("ui_search" or "ui_clear_search" or "ui_collapse" or "ui_shelf" or "ui_view_ai" or "ui_hand" or "ui_close_request"))return false;
        var intent=(UiIntent)action.Operation!;
        if(_ui is null||intent.Stamp!=_ui.Stamp)throw new InvalidOperationException("Stale UI workbench.");
        if (action.Kind=="ui_search" && e.Phase==2 && text.Length<=96)
        {
            _uiSearch=text;
            _uiOffset=0;
            return true;
        }
        if(e.Phase!=3)return true;
        switch(action.Kind){
            case "ui_search":
                if(text.Length>96)throw new ArgumentException("UI search budget.");
                _uiSearch=text;_uiOffset=0;break;
            case "ui_clear_search":_uiSearch="";_uiOffset=0;break;
            case "ui_collapse":
                Guid id=(Guid)intent.Payload!;if(!_uiCollapsed.Remove(id))_uiCollapsed.Add(id);_uiOffset=0;break;
            case "ui_shelf":_uiShelf=!_uiShelf;break;
            case "ui_view_ai":ToggleTools();return true;
            case "ui_hand":CancelUi();_uiHand=true;break;
            case "ui_close_request":_uiCloseReady=true;break;
        }
        _generation++;return true;
    }
    private UiElement[] VisibleUiLayers()
    {
        _uiCollapsed.RemoveWhere(id=>!_uiDepth.ContainsKey(id));
        if(_uiSearch.Length>0)return _uiLayers.Where(e=>e.Name.Contains(_uiSearch,StringComparison.OrdinalIgnoreCase)).ToArray();
        var parents=_uiLayers.ToDictionary(e=>e.Id,e=>e.Parent);
        return _uiLayers.Where(e=>!Hidden(e.Parent)).ToArray();
        bool Hidden(Guid id){for(int depth=0;id!=Guid.Empty&&depth<=_uiLayers.Length;depth++){if(_uiCollapsed.Contains(id))return true;id=parents[id];}return false;}
    }
    private void BuildUiMixedInspector(bool writable,ref ulong label)
    {
        var elements=_uiController.TopSelection();
        bool edit=writable&&elements.All(e=>e.Id!=_uiDefinition!.Root&&!_uiController.Locked(e.Id));
        Add(GuiItemKind.Label,30,label++,"混合值只在明确修改该属性后统一；其他属性保持各自原值。");
        Number(420,"Opacity",e=>e.Style.Opacity,0,1);
        Check(421,"Visible",e=>e.Visible,writable);
        ulong id=700;
        foreach(var field in new[]{"X","Y","Width","Height","Rotation","Gap","AnchorX","AnchorY","MinWidth","MinHeight","MaxWidth","MaxHeight"}){
            var current=field;
            float Value(UiElement e)=>current switch{"X"=>e.Layout.X,"Y"=>e.Layout.Y,"Width"=>e.Layout.Width,"Height"=>e.Layout.Height,"Rotation"=>e.Layout.Rotation,"Gap"=>e.Layout.Gap,"AnchorX"=>e.Layout.AnchorX,"AnchorY"=>e.Layout.AnchorY,"MinWidth"=>e.Layout.MinWidth,"MinHeight"=>e.Layout.MinHeight,"MaxWidth"=>e.Layout.MaxWidth,_=>e.Layout.MaxHeight};
            (float min,float max)=field switch{"Width" or "Height"=>(1,2048),"AnchorX" or "AnchorY"=>(0,1),"Gap"=>(0,1024),"Rotation"=>(-360,360),"MinWidth" or "MinHeight"=>(0,2048),"MaxWidth" or "MaxHeight"=>(1,65536),_=>(-65536,65536)};
            Number(id++,field,Value,min,max);
        }
        Check(id++,"Enabled",e=>e.Enabled,edit);Check(id++,"Locked",e=>e.Locked,writable);Check(id++,"Clip",e=>e.Style.Clip,edit);
        Number(id++,"CornerRadius",e=>e.Style.CornerRadius,0,1024);
        Text(id++,"Fill",e=>Color(e.Style.Fill));Text(id++,"Foreground",e=>Color(e.Style.Foreground));
        foreach(var field in new[]{"Flow","WidthMode","HeightMode"})Number(id++,field,e=>field=="Flow"?(int)e.Layout.Flow:field=="WidthMode"?(int)e.Layout.WidthMode:(int)e.Layout.HeightMode,0,2);
        foreach(var field in new[]{"PaddingLeft","PaddingTop","PaddingRight","PaddingBottom"})Number(id++,field,e=>field=="PaddingLeft"?e.Layout.Padding.Left:field=="PaddingTop"?e.Layout.Padding.Top:field=="PaddingRight"?e.Layout.Padding.Right:e.Layout.Padding.Bottom,0,2048);
        foreach(var field in new[]{"FillToken","ForegroundToken","OpacityToken"})Text(id++,field,e=>Token(field=="FillToken"?e.Style.FillToken:field=="ForegroundToken"?e.Style.ForegroundToken:e.Style.OpacityToken));
        if(elements.All(e=>e.Kind is UiKind.Text or UiKind.Button or UiKind.TextInput)){
            Text(id++,"Text",e=>e.Text);Text(id++,"Font",e=>Token(e.Font));Number(id++,"FontSize",e=>e.FontSize,1,256);
        }
        if(elements.All(e=>e.Kind==UiKind.Image))Text(id++,"Image",e=>Token(e.Image));
        static string Color(UiColor c)=>FormattableString.Invariant($"{c.R} {c.G} {c.B} {c.A}");
        static string Token(Guid id)=>id==Guid.Empty?"":id.ToString("D");
        string Title<T>(string name,Func<UiElement,T> value)=>name+(elements.Select(value).Distinct().Take(2).Count()>1?"（混合）":"");
        void Number(ulong low,string field,Func<UiElement,float> value,float min,float max)=>Add(GuiItemKind.Number,31,low,Title(field,value),new("ui_field",Field:field,Operation:new UiIntent(_ui!.Stamp,elements)),number:value(elements[0]),min:min,max:max,enabled:edit);
        void Check(ulong low,string field,Func<UiElement,bool> value,bool enabled)=>Add(GuiItemKind.Checkbox,31,low,Title(field,value),new("ui_field",Field:field,Operation:new UiIntent(_ui!.Stamp,elements)),number:value(elements[0])?1:0,max:1,enabled:enabled);
        void Text(ulong low,string field,Func<UiElement,string> value)=>Add(GuiItemKind.Text,31,low,Title(field,value),new("ui_field",Field:field,Operation:new UiIntent(_ui!.Stamp,elements)),value(elements[0]),enabled:edit&&elements.All(e=>System.Text.Encoding.UTF8.GetByteCount(value(e))<=1023));
    }
}
