using System.Text;
using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Platform;

internal static unsafe partial class WorkspaceStyleTests
{
    private static IEnumerable<(string,Action)> InteractionCases(string output)
    {
        yield return ("Scene Ctrl+S tracks the document, never preferences or a typed Open target", () => SaveTarget(output));
        yield return ("Unsaved New, failed save, cancelled picker, stale approval and Undo", () => SceneDecision(output));
        yield return ("Dirty Open, discard, save then open and invalid input keep exact destinations", () => OpenTarget(output));
        yield return ("Close review is modal, idempotent and bound to the reviewed revision", () => ExitDecision(output));
        yield return ("UI close review precedes scene review without losing either on Escape", () => CombinedClose(output));
        yield return ("UI path picker reveals an explicit, copyable, cancellable file review", () => UiFileDecision(output));
        yield return ("Help, keyboard capture, one-shot search and rename, safe Delete and mouse history", InteractionKeys);
        yield return ("Viewport orbit, pan, wheel, focus and outside-click isolation", ViewportGestures);
        yield return ("Transform precedes the camera, returning to a view respects scene lifetime", ReturnCamera);
    }

    private static string Value(EditorPresenter view, GuiItem item) =>
        Encoding.UTF8.GetString(view.Text.Slice((int)item.TextOffset,(int)item.TextLength));

    private static void SaveTarget(string output)
    {
        string previous=Path.Combine(output,"unrelated.ncmascene"),current=Path.Combine(output,"active.ncmascene");
        string copy=Path.Combine(output,"副本.ncmascene");
        using var owner=new EditorSessionOwner("文档");
        var w=new EditorWorkspace(owner);
        w.Save(w.Stamp,previous);
        var original=File.ReadAllBytes(previous);
        w.CreateObject(w.Stamp);w.Save(w.Stamp,current);w.CreateObject(w.Stamp);
        var store=new EditorPreferencesStore(Path.Combine(output,"stale-path.json"));
        store.Save(store.Revision,store.Current with { LastScenePath=previous });
        int prompts=0;
        var view=new EditorPresenter(w,null,preferences:store,workspaceStyle:true,
            filePicker:kind=>{prompts++;Check(kind==LocalFileKind.SaveScene,"Wrong picker.");return prompts==1?copy:null;});
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        Build();Check(view.Shortcut(83,true,false,false,true),"Ctrl+S not handled.");Build();
        Check(prompts==0 && !owner.Edit!.State.Dirty && owner.Edit.State.FilePath==current &&
            original.SequenceEqual(File.ReadAllBytes(previous)) && owner.Document.CaptureBytes().SequenceEqual(File.ReadAllBytes(current)),
            "Ctrl+S used a stale preference or left the active document dirty.");
        Input(view,24,17);Build();Input(view,24,40);Build();
        Check(Value(view,Item(view,2,1))==current && !Has(view,2,2),"Stale path or sticky discard control.");
        Input(view,2,1,previous);view.EscapeInteraction();Build();
        Input(view,2,8);Build();Input(view,24,17);Build();Input(view,25,5);Build();
        var saved=File.ReadAllBytes(current);
        Check(original.SequenceEqual(File.ReadAllBytes(previous)) && saved.SequenceEqual(owner.Document.CaptureBytes()),"Open field leaked into Save.");
        view.Shortcut(83,true,true,false,true);Build();Check(prompts==1 && owner.Edit!.State.FilePath==copy,"Missing Save As.");
        Input(view,2,8);Build();view.Shortcut(83,true,false,false,true);Build();
        Check(File.ReadAllBytes(copy).SequenceEqual(owner.Document.CaptureBytes()) && File.ReadAllBytes(current).SequenceEqual(saved),"Save As was not remembered.");
        view.Shortcut(78,true,false,false,true);Build();
        Check(owner.Edit!.State.FilePath is null && !Has(view,1,231),"Clean New triggered a review.");
        view.Shortcut(83,true,false,false,true);Build();
        Check(prompts==2 && owner.Edit.State.FilePath is null && owner.Edit.State.Dirty && File.ReadAllBytes(copy).Length>0,
            "Cancelled first save implicitly associated the preceding file.");
    }

    private static void SceneDecision(string output)
    {
        using var owner=new EditorSessionOwner("新建前");
        var w=new EditorWorkspace(owner);w.CreateObject(w.Stamp);
        var original=owner.Document.CaptureBytes();
        string broken=Path.Combine(output,"keep-invalid.ncmascene"),scene=Path.Combine(output,"save-before-new.ncmascene");
        File.WriteAllText(broken,"preserve");
        var replies=new Queue<string?>([null,broken,scene]);
        var view=new EditorPresenter(w,null,workspaceStyle:true,filePicker:_=>replies.Dequeue());
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        Build();Input(view,24,17);Build();Input(view,25,3);Build();
        Check(Has(view,1,231) && !view.SceneHudInputAllowed,"Missing replacement review.");
        Input(view,2,8);view.Shortcut(89,true,false,false,true);Build();
        Check(original.SequenceEqual(owner.Document.CaptureBytes()),"Background commands escaped the review.");
        Input(view,238,1);Build();
        Check(Has(view,1,231) && owner.Edit!.State.Dirty && replies.Count==2,"Picker cancellation did not preserve review.");
        Input(view,238,1);Build();
        Check(Has(view,1,231) && owner.Edit!.State.Dirty && File.ReadAllText(broken)=="preserve" &&
            original.SequenceEqual(owner.Document.CaptureBytes()),"Failed save navigated, changed memory or overwrote invalid data.");
        Input(view,238,1);Build();
        Check(!Has(view,1,231) && owner.Document.ObjectCount==0 && File.ReadAllBytes(scene).SequenceEqual(original),
            "Save then New lost the generation change.");
        Input(view,24,80);Build();
        Check(owner.Edit!.State.FilePath==scene && owner.Document.CaptureBytes().SequenceEqual(original),"Undo did not restore saved association.");
        w.CreateObject(w.Stamp);Build();view.Shortcut(78,true,false,false,true);Build();
        w.CreateObject(w.Stamp);Build();
        Check(Item(view,238,1).Enabled==0 && Item(view,238,2).Enabled==0,"Stale review was actionable.");
        Input(view,238,2);Build();Input(view,238,3);Build();
        Check(owner.Document.ObjectCount==3 && !Has(view,1,231),"Stale decision replaced current edits.");
    }

    private static void OpenTarget(string output)
    {
        string path=Path.Combine(output,"打开.ncmascene"),saved=Path.Combine(output,"切换前.ncmascene");
        using var owner=new EditorSessionOwner("Scene");
        var w=new EditorWorkspace(owner);
        w.CreateObject(w.Stamp);w.Save(w.Stamp,path);
        var first=File.ReadAllBytes(path);
        w.CreateObject(w.Stamp);w.Save(w.Stamp,saved);w.CreateObject(w.Stamp);
        var previous=owner.Document.CaptureBytes();
        var view=new EditorPresenter(w,null,workspaceStyle:true,filePicker:kind=>kind==LocalFileKind.OpenScene?path:null);
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        Build();view.Shortcut(79,true,false,false,true);Build();view.EscapeInteraction();Build();
        Check(!Has(view,1,231) && owner.Document.CaptureBytes().SequenceEqual(previous) && owner.Edit!.State.Dirty,"Escape lost current scene.");
        Input(view,24,17);Build();Input(view,25,40);Build();Input(view,238,1);Build();
        Check(owner.Edit!.State.FilePath==path && owner.Document.CaptureBytes().SequenceEqual(first) &&
            File.ReadAllBytes(saved).SequenceEqual(previous),"Save and Open used the wrong file.");
        w.CreateObject(w.Stamp);Build();Input(view,24,17);Build();Input(view,24,40);Build();
        Input(view,2,1,saved);Build();Input(view,2,4);Build();Input(view,238,2);Build();
        Check(File.ReadAllBytes(path).SequenceEqual(first) && owner.Document.CaptureBytes().SequenceEqual(previous),
            "Discard saved the wrong scene or opened the wrong destination.");
        Input(view,24,17);Build();Input(view,24,40);Build();Input(view,2,1,"relative.ncmascene");Build();Input(view,2,4);Build();
        Check(Has(view,1,1) && owner.Edit.State.FilePath==saved && owner.Document.CaptureBytes().SequenceEqual(previous),"Invalid path was accepted.");
    }

    private static void ExitDecision(string output)
    {
        string path=Path.Combine(output,"exit.ncmascene");
        using var owner=new EditorSessionOwner("关闭检查");
        var w=new EditorWorkspace(owner);w.CreateObject(w.Stamp);
        var view=new EditorPresenter(w,null,workspaceStyle:true,filePicker:_=>path);
        ulong frame=0;
        void Build()=>view.Build(++frame,800,600);
        Build();
        Check(!view.RequestEditorClose()&&!view.RequestEditorClose(),"Repeated OS close bypassed review.");
        Build();Input(view,238,3);Build();
        Check(!view.SceneCloseReady&&!Has(view,1,231),"Cancel still approved close.");
        Check(!view.RequestEditorClose(),"Dirty close bypassed review.");Build();
        Input(view,238,2);Check(view.SceneCloseReady && !File.Exists(path),"Discard wrote to disk.");
        w.CreateObject(w.Stamp);
        Check(!view.RequestEditorClose(),"A new edit reused an old close token.");Build();
        Input(view,238,1);Build();
        Check(view.SceneCloseReady && view.RequestEditorClose() && !view.SceneCloseReady &&
            owner.Document.CaptureBytes().SequenceEqual(File.ReadAllBytes(path)) && !owner.Edit!.State.Dirty,"Close did not save or consume approval.");
        Check(view.RequestEditorClose(),"Clean close required confirmation.");
        w.CreateObject(w.Stamp);Build();
        Check(!view.RequestEditorClose(),"Expected final approval.");Build();
        Input(view,238,2);
        Check(view.RequestEditorClose() && !view.RequestEditorClose(),"Discard approval was not single-use.");
    }

    private static void CombinedClose(string output)
    {
        using var f=new UiNavigationTests.Fixture(output);
        f.Draft();
        Check(!f.View.RequestEditorClose(),"OS close ignored outstanding UI draft.");f.Build();
        Check(Has(f.View,130,3) && !Has(f.View,238,1),"The UI and scene reviews must not overlap.");
        f.View.EscapeInteraction();f.Build();
        Check(f.Ui.HasDraft && !f.View.UiCloseReady && !Has(f.View,130,3),"Escape discarded a draft.");
        Check(!f.View.RequestEditorClose(),"Missing repeat review.");f.Build();f.Click(130,2);f.Build();
        Check(f.View.UiCloseReady && !f.View.RequestEditorClose(),"Unreviewed scene exited with UI draft.");f.Build();
        Check(Has(f.View,238,1) && !f.Ui.HasDraft && !f.View.UiCloseReady && f.View.UiWorkspaceActive,"Scene review not visible in UI.");
        f.Click(238,3);f.Build();
        Check(!f.View.SceneCloseReady && f.View.UiWorkspaceActive && f.PickerCalls==0,"Stay changed workspace or started file picker.");
        f.Unchanged();
        Check(f.View.Shortcut(70,true,false,false,true),"UI search shortcut not handled.");f.Build();
        Check(Item(f.View,142,1).Minimum==32,"UI search did not target layer browser.");
        f.View.Shortcut(290,false,false,false,true);f.Build();
        Check(Has(f.View,1,232) && Label(f.View,Item(f.View,1,232)).Contains("UI 创作"),"Wrong help for UI.");
    }

    private static void UiFileDecision(string output)
    {
        string root=Path.Combine(output,"ui-review"),path=Path.Combine(root,"assets","体验.ncmaui");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var owner=new EditorSessionOwner("UI");
        var w=new EditorWorkspace(owner);
        using var ui=new EditorUiWorkspace(w,root);
        owner.ConfigureAssets(root,Guid.NewGuid(),1,uiScope:ui.Scope);
        var view=new EditorPresenter(w,null,root,workspaceStyle:true,filePicker:_=>path);
        view.AttachUi(ui,null);
        ulong frame=0;
        void Build(){view.SynchronizeUi();view.Build(++frame,1280,720);}
        void Click(ulong h,ulong l){Input(view,h,l);Build();}
        Build();Click(24,15);Click(24,46);
        Click(31,610);Click(31,87);
        Check(!Has(view,1,204),"File shelf not hidden.");
        view.Shortcut(78,true,false,false,true);Build();
        Check(Has(view,1,233) && Has(view,1,204) && !Has(view,1,91) && ui.Review is {Create:true},
            "File approval was hidden by the focused canvas.");
        var first=ui.Review!;
        Check(view.Items.ToArray().Any(i=>i.Minimum==37 && Label(view,i)==first.Document.ToString("D")),"Missing copyable document UUID.");
        Click(31,4);Check(view.UiWorkspaceActive,"Review did not block switching workspace.");
        Input(view,31,14,first.Document.ToString("D"),2);Build();Click(31,15);
        Check(!File.Exists(path) && Item(view,31,15).Enabled==0,"Creating a UI file skipped write approval.");
        view.EscapeInteraction();Build();
        Check(!File.Exists(path) && ui.Review is null && !Has(view,1,233) && owner.Edit!.State.UndoCount==0,"Cancel created a file or history.");
        Click(24,17);Click(31,620);var second=ui.Review!;
        Check(!Has(view,1,91) && second.Review!=first.Review && Item(view,31,13).Value==0 && Value(view,Item(view,31,14))=="",
            "A new review reused permission or UUID input.");
        ui.CancelFileReview(first.Review);
        Input(view,31,13,value:1);Build();Input(view,31,14,first.Document.ToString());Build();Click(31,15);
        Check(!File.Exists(path) && ui.Review==second && Item(view,31,15).Enabled==0,"Wrong review UUID was accepted.");
        Input(view,31,14,second.Document.ToString());Build();Click(31,15);
        Check(File.Exists(path) && ui.Writable && !Has(view,1,233) && owner.Edit!.State.UndoCount==1,"Exact file creation did not commit once.");
        byte[] original=File.ReadAllBytes(path);
        view.Shortcut(79,true,false,false,true);Build();
        Check(ui.Review is {Create:false} && Item(view,31,13).Value==0,"Reopen inherited a write grant.");
        Input(view,31,14,second.Document.ToString(),2);Build();Click(31,15);
        Check(!ui.Writable && ui.DocumentId==second.Document && original.SequenceEqual(File.ReadAllBytes(path)),"Read-only Open changed file or permissions.");
        Input(view,142,1,"no-match",2);Build();Click(142,2);
        Check(Value(view,Item(view,142,1))=="" && !Has(view,142,2),"Clearing layer search failed.");
    }

    private static void InteractionKeys()
    {
        using var owner=new EditorSessionOwner("快捷键");
        var w=new EditorWorkspace(owner);var id=w.CreateObject(w.Stamp);
        var view=new EditorPresenter(w,null,workspaceStyle:true);
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        Build();
        Check(!view.Shortcut(70,true,false,true,true) && !view.Shortcut(291,false,false,false,false),
            "Text input or an unfocused window lost its keyboard.");
        Check(view.Shortcut(70,true,false,false,true),"Find was ignored.");Build();
        Check(Item(view,24,50).Minimum==32,"Find did not request focus.");Build();
        Check(Item(view,24,50).Minimum==10,"Search kept stealing focus.");
        Check(view.Shortcut(291,false,false,false,true),"F2 was ignored.");Build();
        Check(Item(view,2,11).Minimum==31,"F2 targeted the wrong input.");
        Input(view,2,11,"",1);Input(view,2,11,"命名",2);Input(view,2,11,"命名");Build();
        Check(owner.Document.GetObjectName(id)=="命名","Rename did not commit.");
        Input(view,24,80);Build();Check(owner.Document.GetObjectName(id)!="命名" && Item(view,24,81).Enabled==1,"Toolbar undo failed.");
        Input(view,24,81);Build();Check(owner.Document.GetObjectName(id)=="命名","Toolbar redo failed.");
        Check(view.Shortcut(261,false,false,false,true),"Delete guard shortcut was ignored.");Build();
        Check(Item(view,2,12).Minimum==31 && Item(view,2,13).Enabled==0 && owner.Document.ObjectCount==1,"Delete shortcut bypassed UUID.");
        Input(view,2,12,Guid.NewGuid().ToString(),2);Build();
        Check(Item(view,2,13).Enabled==0,"Wrong UUID enabled Delete.");
        Input(view,2,12,id.ToString(),2);Build();
        Check(Item(view,2,13).Enabled==1,"Exact UUID did not enable Delete.");
        view.EscapeInteraction();Build();
        Check(Item(view,2,13).Enabled==0 && owner.Document.ObjectCount==1,"Escape retained deletion approval.");
        Input(view,24,16);Build();Input(view,238,5);Build();
        Check(Has(view,1,232) && !view.SceneHudInputAllowed,"Guide did not own input.");
        Input(view,2,8);view.Shortcut(78,true,false,false,true);Build();
        Check(owner.Document.ObjectCount==1 && !Has(view,1,231),"Guide allowed background edits.");
        Input(view,238,4);Build();view.Shortcut(290,false,false,false,true);Build();
        Check(Has(view,1,232),"F1 did not reopen help.");
        view.EscapeInteraction();Build();
        Check(!Has(view,1,232) && view.SceneHudInputAllowed,"Escape did not restore focus.");
    }

    private static void ViewportGestures()
    {
        using var owner=new EditorSessionOwner("相机");
        var w=new EditorWorkspace(owner);var id=w.CreateObject(w.Stamp);
        var view=new EditorPresenter(w,null,workspaceStyle:true);
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        Build();
        var transform=view.Items.ToArray().Single(i=>Label(view,i)=="添加变换");
        Input(view,transform.WidgetHigh,transform.WidgetLow);Build();
        int history=owner.Edit!.State.UndoCount;
        var original=owner.Document.CaptureBytes();
        var viewport=view.Viewport;
        double x=viewport.X+viewport.Width/2, y=viewport.Y+viewport.Height/2;
        var camera=view.BrowserCamera(640,480);
        InputEvent Mouse(uint button,uint action)=>new(){Kind=2,Key=button,Action=action,X=x,Y=y};
        var wheel=new InputEvent { Kind=4,Y=1 };
        bool Drag(uint button)=>view.WorkspacePointer([Mouse(button,1),new(){Kind=3,X=x+30,Y=y+8},Mouse(button,0)],x,y,false);
        Check(!Drag(0) && !view.WorkspacePointer([wheel],10,60,false) && !view.WorkspacePointer([wheel],x,y,true) &&
            view.BrowserCamera(640,480)==camera,"Left click, captured input or sidebar wheel moved the camera.");
        var originalCamera=Guid.NewGuid();view.SelectStartupCamera(originalCamera);
        Check(Drag(1) && view.BrowserCamera(640,480)!=camera && view.SceneCamera==Guid.Empty,"Right drag did not enter browser orbit.");
        var rotated=view.BrowserCamera(640,480);
        Check(Drag(2) && view.BrowserCamera(640,480)!=rotated,"Middle drag did not pan.");
        var panned=view.BrowserCamera(640,480);
        Check(view.WorkspacePointer([wheel],x,y,false) && view.BrowserCamera(640,480)!=panned,"Wheel did not zoom.");
        var zoomed=view.BrowserCamera(640,480);
        Check(view.Shortcut(70,false,false,false,true) && view.BrowserCamera(640,480)!=zoomed,"F did not focus selection.");
        Check(view.Shortcut(268,false,false,false,true) && view.BrowserCamera(640,480)==camera,"Home did not restore default view.");
        Input(view,24,17);Build();
        Check(!Drag(1) && !view.WorkspacePointer([wheel],x,y,false) && view.BrowserCamera(640,480)==camera,"Menu leaked a gesture.");
        Check(view.WorkspacePointer([Mouse(0,1),Mouse(0,0)],x,y,false),"Outside click was not consumed.");Build();
        Check(!Has(view,1,91) && owner.Edit.State.Selection==id,"Dismissing a menu picked through it.");
        view.Shortcut(290,false,false,false,true);Build();
        Check(!Drag(1) && !Drag(2) && !view.WorkspacePointer([wheel],x,y,false),"Camera moved behind help.");
        view.EscapeInteraction();Build();
        view.WorkspacePointer([Mouse(1,1)],x,y,false);view.CancelInteraction();Build();
        Check(!view.WorkspacePointer([new(){Kind=3,X=x+17,Y=y+2}],x,y,false),"A cancelled drag resumed after focus loss.");
        w.PlayControl(w.Stamp,"start");Build();
        Check(!Drag(1) && !Drag(2) && !view.WorkspacePointer([wheel],x,y,false) &&
            !view.Shortcut(70,false,false,false,true),"Editor camera intercepted Play input.");
        w.PlayControl(w.Stamp,"stop");Build();
        Check(owner.Edit.State.UndoCount==history && owner.Document.CaptureBytes().SequenceEqual(original),
            "Camera navigation edited scene contents or history.");
    }

    private static void ReturnCamera()
    {
        using var owner=new EditorSessionOwner("相机切换",
            components:global::Ncma.Runtime.CompositionRegistry.Build(global::Ncma.Scene.Rendering.Generated.ComponentModule.Module),
            validateComposition:Ncma.Scene.Rendering.SceneRenderValidation.RequireComposition);
        Guid id=owner.Document.CreateObject("主相机");
        owner.Document.SetComponent(id,Ncma.Runtime.TransformData.Identity);
        owner.Document.SetComponent(id,Ncma.Scene.Rendering.CameraData.Default);
        owner.Edit!.Resynchronize();
        var w=new EditorWorkspace(owner);
        w.Select(w.Stamp,id);
        var view=new EditorPresenter(w,null,workspaceStyle:true);
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        void Home(bool shift)
        {
            Check(view.Shortcut(268,false,shift,false,true),"Camera key not consumed.");
            Build();
        }
        var original=owner.Document.CaptureBytes();
        int history=owner.Edit.State.UndoCount;
        view.SelectStartupCamera(id);
        Build();
        var labels=view.Items.ToArray().Select(i=>Label(view,i)).ToList();
        Check(labels.IndexOf("位置 X")>=0 && labels.IndexOf("位置 X")<labels.IndexOf("相机"),
            "Transform must remain accessible before camera metadata.");
        Home(false);
        Check(view.SceneCamera==Guid.Empty && !view.Shortcut(268,false,true,true,true),"Captured shortcut leaked.");
        Home(true);
        Check(view.SceneCamera==id,"Could not return to startup camera.");
        Home(false);
        Input(view,24,13);Build();
        Check(Item(view,14,4).Enabled==1,"Camera command unavailable.");
        Input(view,14,4);Build();
        Check(!Has(view,1,91) && view.SceneCamera==id && owner.Edit.State.UndoCount==history &&
            original.SequenceEqual(owner.Document.CaptureBytes()),"Menu camera switch changed content/history.");
        w.Delete(w.Stamp,id,id);Build();Home(true);
        Check(view.SceneCamera==Guid.Empty,"A deleted camera was reused.");
        w.History(w.Stamp,false);Build();
        w.Select(w.Stamp,id);Build();
        Input(view,24,13);Build();Input(view,14,2);Build();
        Check(view.SceneCamera==id,"Explicit camera selection failed.");
        w.New(w.Stamp,true);Build();Home(true);
        Check(view.SceneCamera==Guid.Empty && owner.Document.ObjectCount==0,"Camera leaked into a new scene.");
    }

    private static void HostInteraction(string plugins)
    {
        using var host=new CandidatePresentation(plugins,null,true,false,false);
        host.Start();
        var view=host.VerificationPresenter;
        var window=(PlatformWindow)typeof(CandidatePresentation).GetField("_window",
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(host)!;
        ulong frame=0;
        void Render()
        {
            var f=new FrameContext(++frame,1d/60);
            host.ApplyEditorIntents(f);host.PumpAgent(f);host.BeginPresentation(f);
            host.SubmitInput(f);host.AdvancePlay(f);host.Present(f);
        }
        Check(host.PumpPlatform(),"Initial poll failed.");Render();
        Input(view,2,8);
        Check(host.VerificationEditor.Document.ObjectCount==1,"Real host must have an unsaved edit.");
        window.RequestClose();
        Check(host.PumpPlatform() && window.State.CloseRequested==0,"OS close was not acknowledged.");Render();
        Check(Has(view,1,231),"Real close did not show the scene review.");
        window.RequestClose();
        Check(host.PumpPlatform() && window.State.CloseRequested==0,"Repeated close bypassed review.");Render();
        var state=window.State;
        state.Focused=1;state.Overflow=state.InputReset=0;
        ulong sequence=state.Sequence;
        void Step(params InputEvent[] input)
        {
            for(int i=0;i<input.Length;i++) input[i].Sequence=++sequence;
            state.Sequence=sequence;
            host.SetWindowInputForVerification(state,input);
            Render();
        }
        void Press(uint key,bool control=false)
        {
            var next=state;
            next.Held[341/64]=control?1UL<<(341%64):0;
            state=next;
            Step(new InputEvent {Kind=1,Key=key,Action=1});
        }
        Press(256);Check(!Has(view,1,231),"Escape left scene review open.");
        Press(290);Check(Has(view,1,232),"Window F1 not routed to guide.");
        Press(78,true);Check(Has(view,1,232) && !Has(view,1,231),"Ctrl+N leaked through guide.");
        Press(256);Step();
        var v=view.Viewport;double x=v.X+v.Width/2,y=v.Y+v.Height/2;
        var start=view.BrowserCamera(640,360);
        Step(new InputEvent{Kind=2,Key=1,Action=1,X=x,Y=y},new InputEvent{Kind=3,X=x+24,Y=y+7},
            new InputEvent{Kind=2,Key=1,Action=0,X=x+24,Y=y+7});
        Check(view.BrowserCamera(640,360)!=start,"Window drag not routed.");
        Press(268);Check(view.BrowserCamera(640,360)==start,"Reset not routed.");
        Press(78,true);Check(Has(view,1,231),"Ctrl+N ignored dirty scene.");
        Press(256);Step();Press(70,true);Check(Item(view,24,50).Minimum==32,"Ctrl+F not routed to search.");
        Step();Step();
        Check(host.VerificationEditor.Document.ObjectCount==1 && host.VerificationStats.ValidationErrors==0 &&
            host.VerificationStats.ValidationWarnings==0,"Unexpected mutation or renderer validation failure.");
    }
}
