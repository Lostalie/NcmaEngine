using System.Numerics;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Interop;
using Ncma.Platform;

internal static unsafe class UiWorkbenchTests
{
    private static void Check(bool value,string message){if(!value)throw new Exception(message);}
    private static GuiEvent Event(EditorPresenter p,ulong high,ulong low,uint phase=3,double value=0){
        var item=p.Items.ToArray().Single(i=>i.WidgetHigh==high&&i.WidgetLow==low);
        return new(){Kind=item.Kind,WidgetHigh=high,WidgetLow=low,Phase=phase,Value=value,Frame=p.Frame.Frame,
            ViewGeneration=p.Frame.ViewGeneration,DocumentGeneration=p.Frame.DocumentGeneration,Revision=p.Frame.Revision};
    }
    public static IEnumerable<(string,Action)> Cases(string output)
    {
        yield return ("UI workbench: document coordinates preserve zoom/pan round trips",()=>{
            foreach(float zoom in new[]{.125f,.5f,1,4,8})
            foreach(var pan in new[]{Vector2.Zero,new Vector2(-153,47),new Vector2(250,-300)}){
                var point=new Vector2(37,81);var screen=point*zoom+pan;
                Check(Vector2.Distance(EditorPresenter.UiWorkbenchPoint(screen,pan,zoom),point)<.001f,"Coordinate conversion drift.");
            }
            bool rejected=false;try{EditorPresenter.UiWorkbenchPoint(Vector2.Zero,Vector2.Zero,0);}catch(ArgumentException){rejected=true;}Check(rejected,"Invalid zoom accepted.");
        });
        yield return ("UI workbench: independent layout persistence never writes scene layout or history",()=>{
            using var f=new UiNavigationTests.Fixture(output);
            string root=Path.Combine(output,"ui-layout-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            var scene=new EditorWorkspaceSettingsStore(Path.Combine(root,"scene.json"));scene.Save(scene.Revision,scene.Current);
            byte[] original=File.ReadAllBytes(Path.Combine(root,"scene.json"));
            var ui=new EditorWorkspaceSettingsStore(Path.Combine(root,"ui.json"));f.View.AttachLayout(scene);f.View.AttachUiLayout(ui);f.Build();
            f.View.Apply([Event(f.View,144,1,1)],[]);
            f.View.Apply([Event(f.View,144,1,2,220)],[]);
            f.View.CancelInteraction();f.Build();Check(ui.Revision==0,"Cancelled splitter saved view state.");
            f.View.Apply([Event(f.View,144,1,1)],[]);f.View.Apply([Event(f.View,144,1,3,220)],[]);f.Build();
            Check(ui.Revision==1&&File.Exists(Path.Combine(root,"ui.json"))&&original.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(root,"scene.json"))),"UI layout changed scene settings.");
            var restored=new EditorWorkspaceSettingsStore(Path.Combine(root,"ui.json"));Check(restored.Current==ui.Current,"UI layout did not round trip.");f.Unchanged();
        });
        yield return ("UI workbench: temporary compact tools leave the wide layout untouched",()=>{
            using var f=new UiNavigationTests.Fixture(output);
            bool Tools()=>f.View.Items.ToArray().Any(i=>i.WidgetHigh==1&&i.WidgetLow==93);
            bool initial=Tools();
            f.View.Build(101,800,600);Check(!Tools(),"Narrow pane was not folded.");
            f.Click(31,611);f.View.Build(102,800,600);Check(Tools(),"Toolbar did not show compact tools.");
            f.Click(24,69);f.View.Build(103,800,600);Check(!Tools(),"Compact UI tools stayed open.");
            f.View.Build(104,1280,720);Check(Tools()==initial,"Temporary tools changed wide UI layout.");f.Unchanged();
        });
        yield return ("UI workbench: shelf/focus modes only change geometry",()=>{
            using var f=new UiNavigationTests.Fixture(output);float original=f.View.Viewport.Height;
            f.Click(31,610);f.Build();Check(f.View.Viewport.Height>original,"Shelf did not release canvas area.");
            Check(f.View.Items.ToArray().All(i=>i.WidgetHigh!=1||i.WidgetLow!=204),"Hidden document shelf remained active.");f.Unchanged();
            f.Click(31,610);f.Build();Check(f.View.Viewport.Height==original,"Shelf geometry was not restored.");
            Check(!f.View.SceneHudInputAllowed,"UI authoring permits scene/game input.");f.Unchanged();
        });
        yield return ("UI workbench: layer collapse/search preserve file and original history",()=>{
            using var f=new UiNavigationTests.Fixture(output);var definition=f.Ui.Capture()!;
            var child=Ncma.Ui.UiElement.Create(Guid.NewGuid(),"Needle",Ncma.Ui.UiKind.Rectangle,definition.Root);
            f.Ui.Edit(f.Ui.Stamp,[new(Ncma.Ui.UiEditKind.Add,child.Id,child)]);f.Build();
            byte[] before=File.ReadAllBytes(f.Path);int history=f.Owner.Edit!.State.UndoCount;
            f.View.Apply([Event(f.View,141,1)],[]);f.Build();
            Check(f.View.Items.ToArray().Count(i=>i.Kind==(uint)GuiItemKind.SelectionButton&&i.WidgetHigh==31)==1,"Collapse did not hide descendants.");
            byte[] query=System.Text.Encoding.UTF8.GetBytes("Needle");
            ulong generation=f.View.Frame.ViewGeneration;
            var typing=Event(f.View,142,1,2);typing.TextLength=(uint)query.Length;f.View.Apply([typing],query);f.Build();
            Check(f.View.Frame.ViewGeneration==generation && f.View.Items.ToArray().Any(i=>i.WidgetHigh==31&&i.WidgetLow==10002),
                "Typing did not filter in place.");
            var input=Event(f.View,142,1);input.TextLength=(uint)query.Length;f.View.Apply([input],query);f.Build();
            Check(f.View.Items.ToArray().Count(i=>i.Kind==(uint)GuiItemKind.SelectionButton&&i.WidgetHigh==31)==1&&f.View.Items.ToArray().Any(i=>i.WidgetHigh==31&&i.WidgetLow==10002),"Search failed to reveal collapsed descendant.");
            Check(before.AsSpan().SequenceEqual(File.ReadAllBytes(f.Path))&&f.Owner.Edit.State.UndoCount==history,"Layer view changed content.");
        });
        yield return ("UI workbench: close review stay preserves draft then explicit discard closes",()=>{
            using var f=new UiNavigationTests.Fixture(output);f.Draft();Check(f.View.UiCloseReviewRequired&&f.View.ReviewUiClose(),"Close bypassed draft.");
            f.Build();f.Click(130,3);f.Build();Check(f.Ui.HasDraft&&!f.View.UiCloseReady,"Stay lost draft/closed.");
            Check(f.View.ReviewUiClose(),"Repeated close not reviewable.");f.Build();f.Click(130,2);f.Build();
            Check(f.View.UiCloseReady&&!f.Ui.HasDraft,"Discard did not resolve close.");f.Unchanged();
        });
        yield return ("UI workbench: close commit is one original transaction",()=>{
            using var f=new UiNavigationTests.Fixture(output);f.Draft();f.View.ReviewUiClose();f.Build();f.Click(130,1);f.Build();
            Check(f.View.UiCloseReady&&!f.Ui.HasDraft&&f.Owner.Edit!.State.UndoCount==f.History+1,"Close commit bypassed original history.");
            f.Workspace.History(f.Workspace.Stamp,false);f.Ui.Synchronize();f.Unchanged();
        });
    }
    internal static void RealCanvasAndMixed(EditorPresenter view,EditorUiWorkspace ui,EditorUiPreview preview,EditorWorkspace workspace,ref ulong sequence)
    {
        ulong next=sequence;byte[] before=Ncma.Ui.UiCodec.Encode(ui.Capture()!);int history=workspace.Owner.Edit!.State.UndoCount;
        void Build(){view.SynchronizeUi();view.Build(next++,1280,720);}
        void Click(ulong id,double value=0)=>view.Apply([Event(view,31,id,value:value)],[]);
        Build();Click(10002);Build();Click(10003,1);Build();
        // Mixed X changes only X for both elements, even while other values differ.
        var original=ui.Capture()!.Elements.Where(e=>e.Name is "A" or "B").ToArray();
        var x=Event(view,31,700,1);view.Apply([x],[]);view.Apply([Event(view,31,700,2,77)],[]);view.Apply([Event(view,31,700,3,77)],[]);Build();
        Check(!ui.HasDraft&&workspace.Owner.Edit.State.UndoCount==history+1,"Mixed field did not form one transaction.");
        foreach(var e in original){var changed=ui.Capture()!.Elements.Single(r=>r.Id==e.Id);Check(changed==(e with{Layout=e.Layout with{X=77}}),"Mixed field changed another property.");}
        workspace.History(workspace.Stamp,false);Build();Check(before.AsSpan().SequenceEqual(Ncma.Ui.UiCodec.Encode(ui.Capture()!)),"Mixed field Undo drift.");
        Click(75);Build();Click(612);Build(); // Fit then explicit hand tool, including outside the image.
        var token=preview.Acquire(view.Frame.Frame)!.Value;view.AttachUiImage(token);
        var image=view.Items.ToArray().Single(i=>i.Kind==(uint)GuiItemKind.CachedImage&&i.WidgetHigh==31);
        float oldX=image.Rect[0],oldY=image.Rect[1];
        void Pointer(uint phase,string text){byte[] bytes=System.Text.Encoding.UTF8.GetBytes(text);var e=Event(view,31,90,phase);e.TextLength=(uint)bytes.Length;view.Apply([e],bytes);}
        Pointer(1,"0.95 0.95 0");Pointer(2,"0.90 0.90 0");Pointer(3,"0.85 0.85 0");
        preview.ReleasePresentation();Build();token=preview.Acquire(view.Frame.Frame)!.Value;view.AttachUiImage(token);
        image=view.Items.ToArray().Single(i=>i.Kind==(uint)GuiItemKind.CachedImage&&i.WidgetHigh==31);
        Check(Math.Abs(image.Rect[0]-oldX+view.Viewport.Width*.10f)<.02f&&Math.Abs(image.Rect[1]-oldY+view.Viewport.Height*.10f)<.02f,"Workbench hand pan is not screen-space stable.");
        Check(view.Items.ToArray().Single(i=>i.WidgetHigh==31&&i.WidgetLow==90).Kind==(uint)GuiItemKind.CanvasInput,"Workbench not independent of cached image.");
        preview.ReleasePresentation();Check(!ui.HasDraft&&workspace.Owner.Edit.State.UndoCount==history,"View gesture wrote document/history.");
        Build();Click(617);Build();Click(613);Build(); // Reset view/tool without content edits.
        sequence=next;
    }
    internal static void NativeClose(string plugins)
    {
        using var loader=new PluginLoader();loader.Load(plugins,[new("platform",ModuleKind.Platform,"NcmaPlatform.dll","NcmaPlatform.dll",1,3,[])]);
        using var window=new PlatformWindow(loader.Modules.Single(),"Close acknowledgement contract",320,240,false);
        Check(window.State.CloseRequested==0,"Unexpected initial close.");
        window.RequestClose();Check(window.Poll().CloseRequested==1,"Close request missing.");
        window.CancelClose();Check(window.Poll().CloseRequested==0,"Close acknowledgement sticky.");
        window.RequestClose();Check(window.Poll().CloseRequested==1,"Later close request swallowed.");
        window.CancelClose();Check(window.State.CloseRequested==0,"State retained stale close.");
        Console.WriteLine("UI close acknowledgement 1.3: request/cancel/repeat passed; no OS human acceptance.");
    }
}
