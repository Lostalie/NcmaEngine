using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Scene.Rendering;

internal static unsafe partial class WorkspaceStyleTests
{
    internal static IEnumerable<(string,Action)> PrefabHostCases(string plugins,string output)
    {
        yield return ("B07 real DX11 gallery, usage navigation, confirmed Prefab editing and undo", () => PrefabHost(plugins,output));
    }

    private static void PrefabHost(string plugins,string output)
    {
        Console.WriteLine("M11 editor evidence " + output);
        var path = M11PrefabTests.Create(output);
        var file = EditorProject.Read(path);
        using var host = new CandidatePresentation(plugins,file,true,false,false);
        host.Start();
        var view = host.VerificationPresenter;
        var owner = host.VerificationEditor;
        Check(host.PumpPlatform(), "editor unexpectedly closed");
        var initial = host.VerificationWindowState;
        ulong frame = 0;
        void Step()
        {
            var state = initial;
            state.Focused = 1;
            state.Overflow = state.InputReset = 0;
            for (int i=0; i<8; i++) state.Held[i]=0;
            host.SetWindowInputForVerification(state,[]);
            var f = new FrameContext(++frame,1.0/60);
            host.ApplyEditorIntents(f);
            host.PumpAgent(f);
            host.BeginPresentation(f);
            host.SubmitInput(f);
            host.AdvancePlay(f);
            host.Present(f);
        }
        string Snapshot(string name, bool fullWindow = false)
        {
            byte[] pixels = [];
            host.CaptureNextCompositeViewportForVerification((data,w,h) =>
            {
                pixels = data;
                WindowsGameTests.SaveFrame(Path.Combine(output,name+".bmp"),(int)w,(int)h,data);
            },fullWindow);
            Step();
            Check(pixels.Length > 0 && pixels.Distinct().Count() > 20, "empty " + name);
            return CookGraph.Hash(pixels);
        }
        string Describe() => string.Join(" | ",view.Items.ToArray().Where(i =>
                i.WidgetHigh is 3 or 17 or >= 247 and <= 254).TakeLast(28)
            .Select(i=>$"{i.WidgetHigh}/{i.WidgetLow} {Label(view,i)}"));
        void Click(ulong high, ulong low, string text = "", double number = 0)
        {
            Check(Has(view,high,low) && Item(view,high,low).Enabled != 0,
                $"missing command {high}/{low} at {frame} " + Describe());
            Input(view,high,low,text,value:number);
            Step();
        }
        void AwaitImage()
        {
            var watch = Stopwatch.StartNew();
            while (!Has(view,252,10) && watch.ElapsedMilliseconds < 8000) { Thread.Sleep(10); Step(); }
            Check(Has(view,252,10) && view.AssetPageSubmitted,"no preview " + Describe());
        }
        ulong Find(ulong group,string name) => view.Items.ToArray().First(i =>
            i.WidgetHigh == group && Label(view,i).Contains(name,StringComparison.Ordinal)).WidgetLow;
        Step(); Step();
        var baseline = owner.Document.CaptureBytes();
        var before = owner.Edit!.State;
        var resources = host.VerificationResources;
        string edit = Snapshot("scene");
        Click(17,36); AwaitImage();
        string gallery = Snapshot("gallery");
        Snapshot("shelf",true);
        Click(252,9); AwaitImage();
        string pageTwo = Snapshot("second-page");
        Click(252,8); AwaitImage();
        Click(252,10,"0.61 0.2"); AwaitImage();
        Check(view.Items.ToArray().Any(i => Label(view,i) == "Lantern"), "thumbnail selected the wrong grid cell");
        string model = Snapshot("model");
        Click(252,5);
        string rotated = Snapshot("rotated");
        Click(252,3); AwaitImage();
        Click(253,Find(253,"Amber")); AwaitImage();
        string paint = Snapshot("material");
        Check(new[] { edit, gallery, pageTwo, model, rotated, paint }.Distinct().Count() == 6,
            "preview pixels were stale");
        Check(owner.Edit.State == before && owner.Document.CaptureBytes().SequenceEqual(baseline),
            "preview touched selection, history or scene");
        Click(254,Find(254,"West")); Step();
        var released = host.VerificationResources;
        Check(released.Targets == resources.Targets && released.Materials == resources.Materials &&
            released.Textures == resources.Textures,"preview resources retained");
        var source = owner.Edit.State.Selection!.Value;
        Check(owner.Document.GetObjectName(source) == "West", "incorrect use selected");
        Click(17,35);
        Click(248,10,"路灯");
        Snapshot("create",true);
        Click(248,11); Click(248,54);
        void Place(double x)
        {
            Click(248,22,number:x); Click(248,23,number:.55); Click(248,24,number:.5);
            Click(248,25); Click(248,54);
        }
        Snapshot("library",true);
        Place(-1.75); var a = owner.Edit.State.Selection!.Value;
        Place(1.75); var b = owner.Edit.State.Selection!.Value;
        Check(a != b && b != source, "placement identity");
        Click(248,2); Click(248,31); Click(248,32); Click(248,54);
        Guid Material(Guid id) => owner.Document.GetComponent<MaterialOverrideData>(id).MaterialId;
        Guid Mesh(Guid id) => owner.Document.GetComponent<StaticMeshData>(id).MeshId;
        Guid old = Mesh(a), local = Material(b);
        Check(Material(a) != local, "instance tint missing");
        Click(248,2); Click(248,37);
        Snapshot("instance",true);
        Click(248,38);
        Snapshot("confirm",true);
        Click(248,54);
        Check(old != Mesh(a) && Mesh(a) == Mesh(b) && Material(b) == local && !owner.Edit.State.Dirty,
            "model update or local override");
        Click(248,2); Click(248,31); Click(248,35);
        Check(Has(view,248,50) && Has(view,248,51) && !Has(view,248,54), "conflict was not gated " + Describe());
        Snapshot("conflict",true);
        Click(248,50); Click(248,54);
        Check(Material(b) == local, "lost resolved override");
        Click(248,5);
        Check(view.Shortcut(90,true,false,false,true),"undo shortcut");
        Step();
        Check(view.Shortcut(90,true,false,false,true),"second undo shortcut");
        Step();
        Check(Mesh(a) == old && Mesh(b) == old && Material(b) == local && !owner.Edit.State.Dirty, "host undo");
        Check(view.Shortcut(89,true,false,false,true),"redo shortcut");
        Step();
        Snapshot("result",true);
        Click(17,37);
        Check(Has(view,248,33) && Item(view,248,33).Enabled != 0,"inspector did not open the current override");
        Click(248,41); Click(248,22,number:2.25); Click(248,42);
        Check(Has(view,248,54), "move confirmation");
        Click(248,54); Click(248,5);
        Check(owner.Document.GetComponent<Ncma.Runtime.TransformData>(b).Position.X == 2.25f &&
            Material(b) == local && Mesh(a) == Mesh(b), "linked movement changed overrides");
        var authorBytes = owner.Document.CaptureBytes();
        var history = owner.Edit.State.UndoCount;
        void WaitFor(ulong command)
        {
            var watch = Stopwatch.StartNew();
            while (!Has(view,244,command) && !Has(view,244,18) && watch.Elapsed.TotalSeconds < 60)
            {
                Thread.Sleep(30);
                Step();
            }
        }
        Click(24,30); Click(244,7);
        WaitFor(1); Click(244,1);
        WaitFor(18); Click(244,19);
        Check(owner.Play == null, "unconfirmed Play");
        Click(244,9); Step();
        var world = owner.Play?.Scene.World ?? throw new InvalidDataException("M11 approved Play failed " + Describe());
        Check(world.Get<StaticMeshData>(world.FindEntity(a)).MeshId == Mesh(a) &&
            world.Get<StaticMeshData>(world.FindEntity(b)).MeshId == Mesh(b) &&
            world.Get<MaterialOverrideData>(world.FindEntity(b)).MaterialId == local &&
            (!Has(view,17,35) || Item(view,17,35).Enabled == 0) &&
            (!Has(view,17,37) || Item(view,17,37).Enabled == 0), "Play state or editing isolation");
        string play = Snapshot("play",true);
        Click(24,32); Step();
        Check(owner.Play == null && authorBytes.SequenceEqual(owner.Document.CaptureBytes()) &&
            owner.Edit.State.UndoCount == history && !owner.Edit.State.Dirty, "Play touched author data or history");
        var stats = host.VerificationStats;
        Check(Mesh(a) != old && Mesh(b) == Mesh(a) && Material(b) == local &&
            stats.ValidationErrors == 0 && stats.ValidationWarnings == 0, "redo or GPU diagnostics");
        File.WriteAllBytes(Path.Combine(output,"m11-host.json"),JsonSerializer.SerializeToUtf8Bytes(new {
            frame, edit, gallery, pageTwo, model, rotated, paint, source, a, b, local, play, history,
            mesh = Mesh(a), stats.ValidationErrors, stats.ValidationWarnings
        }));
    }
}
