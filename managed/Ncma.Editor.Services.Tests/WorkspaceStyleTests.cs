using System.Numerics;
using System.Text;
using Ncma.Application;
using Ncma.Assets;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Gui;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;

internal static unsafe partial class WorkspaceStyleTests
{
    internal static IEnumerable<(string,Action)> Cases(string root,string plugins,string output)
    {
        yield return ("Workspace layout, original commands and GPU color", () => WorkspaceTests.Run(root,plugins,output));
        yield return ("Splitter state, cancellation and draft isolation", () => UiGeometryTests.Run(output));
        yield return ("Scene grid toggle, hotkey, old layouts and local persistence", () => SceneGridControls(output));
        yield return ("Object search before pagination, stable selection and protected deletion", Search);
        yield return ("Inspector disclosure, literal names and vector draft identity", Inspector);
        yield return ("Inspector component folding, per-axis locking, defaults and undo", InspectorAxes);
        foreach (var test in ComponentMetadataPresenterTests.Cases()) yield return test;
        foreach (var test in EnvironmentInspectorTests.Cases(output)) yield return test;
        yield return ("Command anchors, preferences and Play controls", () => Commands(output));
        yield return ("Menu bar, compact sections, keyboard and input guards", MenuBar);
        yield return ("Menu reclick closes only its dropdown or dismissible window", () => MenuReclick(output));
        yield return ("Menu editing, Play lifecycle, local layout and guarded exit", () => MenuOperations(output));
        yield return ("Project menu validates paths and never replaces the current document", () => ProjectMenu(output));
        yield return ("Asset browser, import and exact read pages", () => Assets(output));
        foreach (var test in InteractionCases(output)) yield return test;
        yield return ("Real editor close acknowledgement, Escape, commands and pointer routing", () => HostInteraction(plugins));
        yield return ("Scene viewport grid follows the camera and leaves raw pixels intact", () => SceneGridHost(root,plugins,output));
        yield return ("Animation graph shortcuts preserve drafts and require reviewed save", () => GraphAuthoringTests.WorkspaceShortcuts(output,root));
        yield return ("Scene editor at 100, 150 and 200 percent", () => Capture(plugins,output));
        yield return ("UI authoring, preview and GPU interaction", () => UiWorkspaceTests.Run(root,plugins,output));
    }

    private static void Check(bool valid, string message)
    {
        if (!valid) throw new InvalidOperationException(message);
    }

    private static GuiItem Item(EditorPresenter view,ulong high,ulong low) =>
        view.Items.ToArray().Single(i=>i.WidgetHigh==high && i.WidgetLow==low);
    private static string Label(EditorPresenter view,GuiItem i) =>
        Encoding.UTF8.GetString(view.Text.Slice((int)i.LabelOffset,(int)i.LabelLength));
    private static bool Has(EditorPresenter view,ulong high,ulong low) =>
        view.Items.ToArray().Any(i=>i.WidgetHigh==high && i.WidgetLow==low);

    private static void Input(EditorPresenter view,ulong high,ulong low,string text="",uint phase=3,double value=0)
    {
        var item=Item(view,high,low);
        var frame=view.Frame;
        byte[] bytes=Encoding.UTF8.GetBytes(text);
        view.Apply([new GuiEvent { Kind=item.Kind, WidgetHigh=high, WidgetLow=low, Phase=phase, Frame=frame.Frame,
            ViewGeneration=frame.ViewGeneration, DocumentGeneration=frame.DocumentGeneration, Revision=frame.Revision,
            TextLength=(uint)bytes.Length,Value=value }],bytes);
    }

    private static void Search()
    {
        using var owner=new EditorSessionOwner("Scene");
        var workspace=new EditorWorkspace(owner);
        for(int i=0;i<34;i++)workspace.CreateObject(workspace.Stamp);
        var target=workspace.Capture(32).Rows.Last().Id;
        workspace.Transaction(workspace.Stamp,"Name", [new { op="rename", objectId=target, name="灯光 ##Spot" }], target);
        var view=new EditorPresenter(workspace,null,workspaceStyle:true);
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        Build();
        var original=owner.Document.CaptureBytes();
        int history=owner.Edit!.State.UndoCount;
        int reads=workspace.SnapshotReads;
        Check(Item(view,2,10).Enabled==1,"Page two is missing.");
        ulong generation=view.Frame.ViewGeneration;
        Input(view,24,50,"spo",2);Build();
        Check(view.Frame.ViewGeneration==generation,"Typing lost text focus.");
        var match=view.Items.ToArray().Single(i=>i.WidgetHigh==4);
        Check(Label(view,match)=="灯光 ##Spot" && !Has(view,2,9) && !Has(view,2,10),"Filtered row / pager.");
        Input(view,24,50,"找不到");Build();
        Check(!view.Items.ToArray().Any(i=>i.WidgetHigh==4) && view.Selected?.Id==target,"Filter changed selection.");
        Input(view,24,51);Build();
        Check(view.Items.ToArray().Count(i=>i.WidgetHigh==4)==32 && !Has(view,2,13),"Reset or delete disclosure failed.");
        Input(view,24,53);Build();
        Input(view,2,12,Guid.NewGuid().ToString());Build();
        Check(Item(view,2,13).Enabled==0,"Wrong UUID was accepted.");
        Input(view,2,12,target.ToString());Build();
        Check(Item(view,2,13).Enabled==1,"Exact UUID should allow confirmation.");
        Input(view,24,53);Build();Input(view,24,53);Build();
        Check(Item(view,2,13).Enabled==0,"Reopened deletion retained confirmation.");
        Check(owner.Edit.State.UndoCount==history && owner.Document.CaptureBytes().SequenceEqual(original)
              && workspace.SnapshotReads==reads,"View-only interaction changed or recaptured the document.");
        Input(view,24,50,"spot");Build();
        workspace.Transaction(workspace.Stamp,"Rename",[new { op="rename",objectId=target,name="灯光" }],target);
        Build();
        Check(!view.Items.ToArray().Any(i=>i.WidgetHigh==4),"Stale search results after rename.");
    }

    private static void Inspector()
    {
        using var owner=new EditorSessionOwner("Inspector");
        var workspace=new EditorWorkspace(owner);
        Guid target=workspace.CreateObject(workspace.Stamp);
        workspace.Transaction(workspace.Stamp,"Name",[new { op="rename",objectId=target,name="Name" }],target);
        var view=new EditorPresenter(workspace,null,workspaceStyle:true);
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        GuiItem Field(string label)=>view.Items.ToArray().Single(i=>Label(view,i)==label);
        Build();
        Check(Field("Name").WidgetHigh==4 && Field("名称").WidgetHigh==2,"A user name was translated.");
        var add=Field("添加变换");
        Input(view,add.WidgetHigh,add.WidgetLow);Build();
        var y=Field("位置 Y");
        int undo=owner.Edit!.State.UndoCount;
        Input(view,24,54);Build();
        Check(!Has(view,y.WidgetHigh,y.WidgetLow) && Has(view,24,55),"Closing components hid unrelated controls.");
        Input(view,24,54);Build();
        Input(view,24,55);Build();
        Check(Label(view,Item(view,y.WidgetHigh,y.WidgetLow))=="位置 Y" && owner.Edit.State.UndoCount==undo,"Folding mutated data.");
        Input(view,y.WidgetHigh,y.WidgetLow,phase:1);
        Input(view,y.WidgetHigh,y.WidgetLow,phase:2,value:2.125);
        Input(view,y.WidgetHigh,y.WidgetLow,phase:3,value:2.125);
        var position=owner.Document.GetComponent<Ncma.Runtime.TransformData>(target).Position;
        Check(position.X==0 && position.Y==2.125 && position.Z==0 && owner.Edit.State.UndoCount==undo+1,
            "Editing one axis must commit exactly once.");
        workspace.History(workspace.Stamp,false);Build();
        Check(Field("位置 Y").Value==0,"Axis undo did not restore its initial value.");
    }

    private static void InspectorAxes()
    {
        using var owner=new EditorSessionOwner("Inspector axes");
        var workspace=new EditorWorkspace(owner);
        var other=workspace.CreateObject(workspace.Stamp);
        var target=workspace.CreateObject(workspace.Stamp);
        var view=new EditorPresenter(workspace,null,workspaceStyle:true);
        ulong frame=0;
        void Build()=>view.Build(++frame,1280,720);
        GuiItem Field(string label)=>view.Items.ToArray().Single(i=>Label(view,i)==label);
        void Click(string label) { var item=Field(label); Input(view,item.WidgetHigh,item.WidgetLow); Build(); }
        Build(); Click("添加变换");
        var scale=Field("缩放 X");
        var before=owner.Edit!.State.UndoCount;
        Check(Field("重置缩放 X").Enabled==0 && Field("旋转 W").Value==1,"Unexpected default.");
        Click("锁定缩放 X");
        Check(Field("缩放 X").Enabled==0 && Field("缩放 Y").Enabled==1,"Wrong lock scope.");
        Click("变换");
        Check(!Has(view,scale.WidgetHigh,scale.WidgetLow) && Has(view,24,55),"Fold leaked a field or hid scripts.");
        Click("变换");
        Check(Field("缩放 X").Enabled==0 && owner.Edit.State.UndoCount==before,"Fold changed locks or history.");
        Click("解锁缩放 X");
        foreach(uint phase in new uint[]{1,2,3}) Input(view,scale.WidgetHigh,scale.WidgetLow,phase:phase,value:2.5);
        Build(); Click("锁定缩放 X"); Click("重置缩放 X");
        Check(Field("缩放 X").Value==2.5 && owner.Edit.State.UndoCount==before+1,"Locked reset was applied.");
        Click("解锁缩放 X"); Click("重置缩放 X");
        Check(Field("缩放 X").Value==1 && owner.Edit.State.UndoCount==before+2,"Expected one default-value transaction.");
        workspace.History(workspace.Stamp,false); Build();
        Check(Field("缩放 X").Value==2.5,"Reset undo lost the previous value.");
        Click("锁定缩放 Y");
        workspace.Select(workspace.Stamp,other); Build(); Click("添加变换");
        Check(Field("缩放 Y").Enabled==1,"Lock leaked to another selection.");
        workspace.Select(workspace.Stamp,target); Build();
        Check(Field("缩放 Y").Enabled==1,"Inspector-only lock persisted after changing selection.");
    }

    private static void Commands(string output)
    {
        using var owner=new EditorSessionOwner("Commands");
        var workspace=new EditorWorkspace(owner);
        LocalFileKind? picked=null;
        var view=new EditorPresenter(workspace,null,workspaceStyle:true,filePicker:kind=>{picked=kind;return null;},
            preferences:new EditorPreferencesStore(Path.Combine(output,"local.json")));
        ulong frame=0;
        void Build()=>view.Build(++frame,1440,900);
        Build();
        foreach(ulong id in new ulong[]{17,10,11,12,13,14,15,16})
        {
            var button=Item(view,24,id);
            Input(view,24,id);Build();
            var menu=Item(view,1,91);
            Check(menu.Rect[0]==button.Rect[0],"Wrong menu anchor.");
        }
        Input(view,24,34);Build();
        Check(Has(view,1,95)&&!Has(view,1,91)&&Has(view,11,8),"Preferences must be separate from the console.");
        Input(view,24,52);Build();
        Check(!Has(view,1,95),"Preferences stayed open.");
        Input(view,24,17);Build();Input(view,25,5);Build();
        Check(picked==LocalFileKind.SaveScene && owner.Edit!.State.FilePath is null,"Saving an untitled scene should offer a path and respect cancel.");
        Input(view,24,30);Build();
        Check(Label(view,Item(view,24,30))=="暂停","Missing direct pause.");
        Guid idBefore=owner.Play!.SessionId;
        Check(!view.ShowSceneGrid,"The editor grid must be hidden while playing.");
        Input(view,24,30);Build();
        Check(Label(view,Item(view,24,30))=="继续","Missing direct resume.");
        Input(view,24,30);Build();
        Check(owner.Play.SessionId==idBefore && Label(view,Item(view,24,30))=="暂停","Resume replaced the session.");
        Input(view,24,32);Build();
        Check(owner.Play is null && Item(view,24,32).Enabled==0,"Stop did not return to editing.");
        Check(view.ShowSceneGrid,"Stopping Play must restore the editor grid.");
        var settings=new EditorWorkspaceSettingsStore(Path.Combine(output,"narrow-layout.json"));
        view.AttachLayout(settings);
        void Compact()=>view.Build(++frame,800,600);
        Compact();
        Check(!Has(view,1,93),"Narrow screens should free space for the scene.");
        Input(view,24,15);Compact();Input(view,24,44);Compact();
        Check(Has(view,1,93) && Has(view,24,69) && Has(view,5,1),"The narrow tool panel was unreachable.");
        Input(view,24,69);Compact();
        Check(!Has(view,1,93),"Temporary panel stayed open.");
        Build();
        Check(Has(view,1,93) && !Has(view,24,69) && settings.Revision==0,"Temporary panel changed the saved layout.");
    }

    private static void TestCatalog(string folder, IEnumerable<string> sources)
    {
        Directory.CreateDirectory(Path.Combine(folder,"assets"));
        foreach(var source in sources)
            File.WriteAllBytes(Path.Combine(folder,"assets",source+".ncmeta"),AssetRecordCodec.Encode(
                new(1,Guid.NewGuid(),AssetKind.Texture,"assets/"+source,new string('A',64),"image",1,new(1,60,true),[],[],null)));
    }

    private static void Assets(string output)
    {
        string folder=Path.Combine(output,"asset-browser");
        TestCatalog(folder,Enumerable.Range(0,19).Select(i=>$"image-{i:00}.png"));
        using var owner=new EditorSessionOwner("Assets");
        var workspace=new EditorWorkspace(owner);
        var project=Guid.NewGuid();
        using var browser=new EditorAssetWorkflow(workspace,folder,project,1);
        owner.ConfigureAssets(folder,project,1,browser.Scope);
        var view=new EditorPresenter(workspace,null,folder,assetWorkflow:browser,workspaceStyle:true);
        view.Build(1,1280,720);
        Check(Has(view,17,2) && Item(view,17,2).Enabled==1,"An asset page was lost.");
        string last=Path.GetFileName(browser.List(16).Last().Source);
        ulong generation=view.Frame.ViewGeneration;
        Input(view,17,33,last.ToUpperInvariant(),2);view.Build(2,1280,720);
        var hit=view.Items.ToArray().Single(i=>i.WidgetHigh==16);
        Check(Label(view,hit).Contains(last) && !Has(view,17,2) && generation==view.Frame.ViewGeneration,
            "Asset search must precede pagination without resetting IME focus.");
        Input(view,17,34);view.Build(3,1280,720);
        var row=view.Items.ToArray().First(i=>i.WidgetHigh==16);
        Check(!Has(view,21,1) && !Has(view,17,3),"Browse page was buried by tools.");
        Input(view,16,row.WidgetLow);view.Build(4,1280,720);
        Check(row.Minimum!=Item(view,16,row.WidgetLow).Minimum,"Missing asset selection state.");
        Input(view,17,31);view.Build(5,1280,720);
        Check(Has(view,17,3) && !Has(view,16,row.WidgetLow),"Import is not isolated.");
        Input(view,17,32);view.Build(6,1280,720);
        Check(Has(view,20,row.WidgetLow) && Item(view,21,1).Enabled==0 && owner.Endpoint is null,
            "Read page bypassed the original selection / pairing requirement.");
        Check(owner.Edit!.State.UndoCount==0 && browser.Job is null,"Tab switch launched a job or wrote history.");
    }

    private static void Capture(string plugins,string output)
    {
        using var owner=new EditorSessionOwner("主场景");
        var workspace=new EditorWorkspace(owner);
        using var log=new ApplicationLog(Path.Combine(output,"workspace.jsonl"));
        var preferences=new EditorPreferencesStore(Path.Combine(output,"workspace-prefs.json"));
        var picker=new WindowsFilePicker();
        var view=new EditorPresenter(workspace,null,workspaceStyle:true,log:log,preferences:preferences,filePicker:picker.Choose);
        view.AttachLayout(new(Path.Combine(output,"layout.json")));
        using var loader=new PluginLoader();
        loader.Load(plugins,[new("platform",ModuleKind.Platform,"NcmaPlatform.dll","NcmaPlatform.dll",1,0,[]),
            new("renderer",ModuleKind.Renderer,"NcmaRenderer.dll","NcmaRenderer.dll",1,2,["platform"]),
            new("gui",ModuleKind.Gui,"NcmaGui.dll","NcmaGui.dll",1,9,["platform","renderer"])]);
        ulong frame=0;
        void Draw(string name,uint w,uint h,float scale,float fontSize=18)
        {
            uint width=(uint)(w*scale),height=(uint)(h*scale);
            using var window=new PlatformWindow(loader.Modules.Single(m=>m.Kind==ModuleKind.Platform),"Workspace",width,height,false);
            using var renderer=new RendererSession(loader.Modules.Single(m=>m.Kind==ModuleKind.Renderer),window,width,height);
            using var gui=new GuiSession(loader.Modules.Single(m=>m.Kind==ModuleKind.Gui),window,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"msyh.ttc"),fontSize:fontSize);
            gui.AttachRenderer(renderer);
            view.Build(++frame,w,h);
            var v=view.Viewport;
            using var target=renderer.CreateViewTarget((uint)Math.Ceiling(v.Width*scale),(uint)Math.Ceiling(v.Height*scale));
            var pixels=new byte[width*height*4];
            for(int i=0;i<4;i++)
            {
                var state=window.Poll();
                state.Width=w;state.Height=h;state.FramebufferWidth=width;state.FramebufferHeight=height;
                state.ScaleX=state.ScaleY=scale;
                gui.Begin(state,1d/60);view.Build(++frame,w,h);
                var packet=view.UiWorkspaceActive?view.Frame:view.AttachViewport(target.ImageToken);
                var stats=gui.Draw(packet,view.Items,view.Text);
                if (!view.UiWorkspaceActive) Check(Has(view,15,5)==(owner.Document.ObjectCount==0),"Empty-view hint and scene disagree.");
                Check(stats.EventOverflow==0 && stats.Vertices>0,"Invalid workspace draw.");
                renderer.SubmitResources(frame,[],new(0,0,target.Width,target.Height),new(.018f,.028f,.045f,1),
                    new(new(0,0,5),-Vector3.UnitY,Vector4.One),target);
                if (view.ShowSceneGrid) {
                    var camera=view.BrowserCamera(target.Width,target.Height);
                    gui.RenderSceneGrid(frame,target.ImageToken,camera.ViewProjection,camera.Position);
                } else gui.RenderGpu();
                if(i==3)renderer.Capture(pixels);
                renderer.Present();
            }
            Check(renderer.Stats.ValidationErrors==0 && renderer.Stats.ValidationWarnings==0,"DX11 validation.");
            // A logical-size DX11 viewport would leave the lower-right corner
            // clear at 150% / 200%, even though the vertex count still passes.
            int footer=pixels.Length-4*((int)width*3+4);
            if (view.Items.ToArray().Any(i=>i.Kind==(uint)GuiItemKind.PanelBegin && i.Minimum==33))
                Check(pixels[footer]<12 && pixels[footer+1]<23 && pixels[footer+2]<36,"Missing modal backdrop at "+scale);
            else Check(pixels[footer]==12 && pixels[footer+1]==23 && pixels[footer+2]==36,
                "Status bar did not reach the physical bottom edge at "+scale);
            if (name=="inspector")
            {
                int selection=0,play=0;
                for(int y=0;y<height/2;y++)
                    for(int x=0;x<width;x++)
                    {
                        int p=(y*(int)width+x)*4;
                        if(x<width/5 && pixels[p]==27 && pixels[p+1]==74 && pixels[p+2]==119) selection++;
                        if(y<48 && pixels[p+1]>85 && pixels[p+1]>pixels[p+2] && pixels[p+1]>2*pixels[p]) play++;
                    }
                Check(selection>500 && play>300,"Selection or Play affordance was lost.");
            }
            UiWorkspaceTests.SaveBmp(Path.Combine(output,name+".bmp"),pixels,(int)width,(int)height);
            if (name is "empty" or "grid-hidden" or "inspector" or "grid-on" or "grid-off")
            {
                int red=0,green=0;
                for(int y=(int)v.Y+1;y<v.Y+v.Height-1;y++)
                    for(int x=(int)v.X+1;x<v.X+v.Width-1;x++)
                    {
                        int p=4*(y*(int)width+x);
                        int r=pixels[p],g=pixels[p+1],b=pixels[p+2];
                        if(r>100 && r>g+40 && r>b+35) red++;
                        if(g>100 && g>r+22 && g>b+30) green++;
                    }
                Check(name is "grid-hidden" or "grid-off" ? red==0 && green==0 : red>60 && green>60,
                    $"Unexpected scene axes in {name} ({red} red, {green} green).");
            }
        }
        Draw("empty",1280,720,1);
        Input(view,15,6);
        Draw("grid-hidden",1280,720,1);
        Input(view,15,6);
        string folder=Path.Combine(output,"project-view");
        TestCatalog(folder,["floor_albedo.png","floor_normal.png","wall_albedo.png","wall_normal.png"]);
        var project=Guid.NewGuid();
        using var browser=new EditorAssetWorkflow(workspace,folder,project,1);
        using var ui=new EditorUiWorkspace(workspace,folder);
        owner.ConfigureAssets(folder,project,1,browser.Scope,uiScope:ui.Scope);
        owner.ConfigureDomainProposals(project);
        view=new EditorPresenter(workspace,null,folder,workspaceStyle:true,log:log,preferences:preferences,
            assetWorkflow:browser,projectName:"工作区测试",filePicker:picker.Choose);
        view.AttachProjectLauncher(_=>throw new InvalidOperationException("Capture must not launch another process."));
        view.AttachLayout(new(Path.Combine(output,"layout.json")));
        foreach(string name in new[]{"主相机","方向光","天空盒","地形","灯光组 / 南侧入口 / 长名称与 ## 字符","角色"})
        {
            var id=workspace.CreateObject(workspace.Stamp);
            workspace.Transaction(workspace.Stamp,"Name",[new { op="rename",objectId=id,name }],id);
        }
        view.Build(++frame,1440,900);
        var transform=view.Items.ToArray().Single(i=>Label(view,i)=="添加变换");
        Input(view,transform.WidgetHigh,transform.WidgetLow);
        Check(owner.Document.HasComponent<Ncma.Runtime.TransformData>(view.Selected!.Id),"Transform command failed.");
        log.Write("info","editor.scene",$"场景对象 {owner.Document.ObjectCount}",owner.Document.SessionId);
        Draw("inspector",1600,900,1);
        Draw("grid-on",1280,720,1);
        Input(view,15,6);
        Draw("grid-off",1280,720,1);
        Input(view,15,6);
        view.Build(++frame,1600,900);
        var axis=view.Items.ToArray().Single(i=>Label(view,i)=="位置 X");
        foreach(uint phase in new uint[]{1,2,3}) Input(view,axis.WidgetHigh,axis.WidgetLow,phase:phase,value:2.932);
        view.Build(++frame,1440,900);
        Input(view,862,2); Draw("inspector-locked",1440,900,1);
        Input(view,862,2); view.Build(++frame,1280,720);
        workspace.History(workspace.Stamp,false);view.Build(++frame,1280,720);
        Input(view,861,1); Draw("inspector-folded",1280,720,1);
        Input(view,861,1); Draw("inspector-restored",1280,720,1);
        Draw("inspector-narrow",620,900,1);
        Draw("compact",520,360,1);
        Input(view,24,15);view.Build(++frame,800,600);
        Input(view,24,44);Draw("compact-tools",800,600,1);
        Input(view,24,69);
        Draw("large-font",1280,720,1,26);
        Draw("dpi150",1280,720,1.5f);
        Draw("dpi200",800,600,2);
        Input(view,17,31);Draw("asset-import",1440,900,1);
        Input(view,17,30);view.Build(++frame,1280,720);
        Input(view,24,53);Draw("delete-guard",1440,900,1);
        Input(view,24,53);view.Build(++frame,1280,720);
        Input(view,24,17);Draw("file-menu",1280,720,1);
        Input(view,24,11);Draw("menu-edit",1440,900,1);
        Input(view,24,12);Draw("menu-tools",1440,900,1);
        Input(view,24,13);Draw("menu-game",1440,900,1);
        Input(view,240,29);Draw("menu-camera",1280,720,1);
        view.EscapeInteraction();view.Build(++frame,1440,900);
        Input(view,24,14);Draw("menu-ai",1280,720,1);
        Input(view,24,15);Draw("menu-window",1280,720,1);
        Input(view,24,16);Draw("menu-help",1280,720,1);
        Input(view,24,15);Draw("menu-compact",800,600,1);
        Input(view,240,101);view.Build(++frame,520,360);
        view.Shortcut(264,false,false,false,true);
        Draw("menu-keyboard",520,360,1.5f);
        view.EscapeInteraction();view.EscapeInteraction();
        view.Build(++frame,1280,720);
        Input(view,24,10);Draw("menu-project",1280,720,1);
        Input(view,240,10);Draw("project-info",1280,720,1);
        view.EscapeInteraction();view.Build(++frame,1280,720);
        Input(view,24,34);Draw("preferences",1280,720,1);
        view.EscapeInteraction();
        view.Shortcut(290,false,false,false,true);
        Draw("help",1280,720,1);
        Draw("help-narrow",520,360,1.5f);
        view.EscapeInteraction();
        view.Shortcut(78,true,false,false,true);
        Draw("unsaved-review",1280,720,1);
        Draw("unsaved-narrow",520,360,2);
        view.EscapeInteraction();
        view.Build(++frame,1280,720);
        Input(view,24,17);view.Build(++frame,1280,720);
        Input(view,24,40);Draw("scene-files",1280,720,1);
        view.EscapeInteraction();
        view.Shortcut(90,true,false,false,true);
        Draw("undo-feedback",1280,720,1);
        view.AttachUi(ui,null);
        Input(view,24,15);view.Build(++frame,1280,720);
        Input(view,24,46);view.Build(++frame,1280,720);
        Input(view,24,17);Draw("menu-ui",1280,720,1);
        view.EscapeInteraction();view.Build(++frame,1280,720);
        Input(view,31,11);Draw("ui-file-review",1280,720,1);
        view.EscapeInteraction();
        view.Shortcut(290,false,false,false,true);
        Draw("ui-help",1280,720,1);
    }
}
