using Ncma.Gui;
using Ncma.Platform;
using Ncma.Runtime;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private uint _cameraDrag;
    private Guid _lastSceneCamera;
    private ulong _cameraDocument;
    private double _dragX, _dragY;
    private bool _dismissOnRelease;

    private static bool ContainsPoint(GuiItem panel, double x, double y) =>
        x >= panel.Rect[0] && y >= panel.Rect[1] &&
        x < panel.Rect[0]+panel.Rect[2] && y < panel.Rect[1]+panel.Rect[3];

    private bool OnViewport(double x, double y)
    {
        if (!(x>=Viewport.X && x<Viewport.X+Viewport.Width && y>=Viewport.Y && y<Viewport.Y+Viewport.Height))
            return false;
        foreach (var item in _items)
            if (item.Kind==(uint)GuiItemKind.PanelBegin && item.Value==2 && ContainsPoint(item,x,y)) return false;
        return true;
    }

    // Input positions and the managed viewport are both logical pixels. Never
    // rescale them by framebuffer DPI or route these gestures to a scene Camera.
    internal bool WorkspacePointer(ReadOnlySpan<InputEvent> events, double x, double y, bool blocked)
    {
        if (!workspaceStyle || _page is null || WorkspaceDialogOpen || _uiNavigation is not null ||
            _showKeepPlay || _showExtensions || AiAuthoringModal)
        { _cameraDrag=0; _dismissOnRelease=false; return false; }

        if (_activeMenu>=0 || _showPreferences || _toolsOverlay)
        {
            _cameraDrag=0;
            foreach (var e in events)
            {
                if (e.Kind!=2 || e.Key!=0) continue;
                if (e.Action==1)
                {
                    _dismissOnRelease=false;
                    if (e.Y<48) continue;
                    ulong panel=_activeMenu>=0?91UL:_showPreferences?95UL:_graphMode?406UL:93UL;
                    foreach (var item in _items)
                        if (item.Kind==(uint)GuiItemKind.PanelBegin && item.WidgetLow==panel)
                        { _dismissOnRelease=!ContainsPoint(item,e.X,e.Y); break; }
                }
                else if (e.Action==0 && _dismissOnRelease)
                {
                    _dismissOnRelease=false;
                    if (_activeMenu>=0) OpenMenu(-1);
                    else EscapeInteraction();
                    return true;
                }
            }
            return false;
        }
        _dismissOnRelease=false;
        if (blocked || transientSceneMeasurement || !SceneHudInputAllowed || workspace.Owner.Play is not null ||
            _page.State.Frozen || _page.Stamp!=workspace.Stamp || workspace.HasDraft)
        { _cameraDrag=0; return false; }

        bool moved=false;
        try
        {
            foreach (var e in events)
            {
                if (e.Kind==2 && e.Key is 1 or 2)
                {
                    if (e.Action==1 && OnViewport(e.X,e.Y)) { _cameraDrag=e.Key; _dragX=e.X; _dragY=e.Y; }
                    if (e.Action==0 && e.Key==_cameraDrag) _cameraDrag=0;
                }
                else if (e.Kind==3 && _cameraDrag!=0)
                {
                    if (!OnViewport(e.X,e.Y)) { _cameraDrag=0; continue; }
                    float dx=(float)(e.X-_dragX),dy=(float)(e.Y-_dragY);
                    _dragX=e.X;_dragY=e.Y;
                    if (dx==0 && dy==0) continue;
                    if (_cameraDrag==1)
                        _orbit.Orbit(MathF.IEEERemainder(_orbit.Yaw-dx*.007f,MathF.Tau),_orbit.Pitch+dy*.007f);
                    else
                    {
                        float units=2*MathF.Tan(MathF.PI/6)*_orbit.Distance/Math.Max(1,Viewport.Height);
                        _orbit.Pan(Math.Clamp(-dx*units,-1000,1000),Math.Clamp(dy*units,-1000,1000));
                    }
                    moved=true;
                }
                else if (e.Kind==4 && double.IsFinite(e.Y) && e.Y!=0 && OnViewport(x,y))
                {
                    float distance=_orbit.Distance*MathF.Pow(.86f,Math.Clamp((float)e.Y,-32,32));
                    _orbit.Zoom(Math.Clamp(distance,.05f,10000));
                    moved=true;
                }
            }
        }
        catch (ArgumentException) { _cameraDrag=0; Feedback("浏览相机已到移动边界，按 Home 重置",true); }
        if (moved)
        {
            if (SceneCamera!=Guid.Empty) Feedback("已切换到独立浏览相机");
            SceneCamera=Guid.Empty;
            _pickScene=null;
        }
        return moved;
    }

    private bool CanReturnToSceneCamera()
    {
        var document=workspace.Owner.Document;
        return _cameraDocument==workspace.Stamp.Generation && _lastSceneCamera!=Guid.Empty &&
            document.ContainsObject(_lastSceneCamera) &&
            document.Components.TryDescribe(Ncma.Scene.Rendering.CameraData.TypeId,out _) &&
            document.HasComponent<Ncma.Scene.Rendering.CameraData>(_lastSceneCamera) &&
            document.HasComponent<TransformData>(_lastSceneCamera);
    }

    private void ReturnToSceneCamera()
    {
        if (!CanReturnToSceneCamera())
        { Feedback("请先选择场景中的相机，再从菜单使用它",true); return; }
        SceneCamera=_lastSceneCamera;
        _cameraDrag=0;
        _pickScene=null;
        Feedback("已返回场景相机  "+workspace.Owner.Document.GetObjectName(SceneCamera));
    }

    private void FocusSceneObject()
    {
        var document=workspace.Owner.Document;
        if (workspace.Owner.Edit!.State.Selection is not { } id || !document.HasComponent<TransformData>(id))
        { Feedback("请先选择带有变换组件的对象",true); return; }
        var t=document.GetComponent<TransformData>(id);
        float extent=Math.Max(Math.Abs(t.Scale.X),Math.Max(Math.Abs(t.Scale.Y),Math.Abs(t.Scale.Z)));
        try { _orbit.Focus(t.Position,Math.Clamp(extent*3.5f,.25f,10000)); }
        catch (ArgumentException) { Feedback("对象超出浏览相机的可定位范围",true); return; }
        SceneCamera=Guid.Empty;
        _pickScene=null;
        Feedback("浏览相机已对准  "+document.GetObjectName(id));
    }
}
