using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Gameplay;
using Ncma.Platform;
using Ncma.Runtime;

internal static unsafe partial class WorkspaceStyleTests
{
    internal static IEnumerable<(string,Action)> AuthoringHostCases(string plugins,string output)
    {
        yield return ("A01 + A04 v2 saved scene, DX11 editor, reviewed Play, held input and Stop",
            () => AuthoringHost(plugins,output));
    }

    private static void AuthoringHost(string plugins,string output)
    {
        Console.WriteLine("M10 editor evidence: " + output);
        var newProject = ProjectCreation.Preview(output,"灯塔 工作区");
        var path = newProject.Commit();
        var file = EditorProject.Read(path);
        using var host = new CandidatePresentation(plugins,file,true,false,false);
        host.Start();
        var view = host.VerificationPresenter;
        var owner = host.VerificationEditor;
        var baseline = owner.Document.CaptureBytes();
        var id = owner.Document.CaptureSnapshot().Objects.Single(o => o.Behaviours.Length == 1).Id;
        Check(owner.Catalog.Snapshot.Types.Length == 0 && owner.Play == null, "opening the project loaded scripts");
        // Once replay starts, real Poll() cannot know our synthetic sequence.
        // Feed one ordered stream to the ordinary input accumulator.
        Check(host.PumpPlatform(), "editor unexpectedly closed");
        var initial = host.VerificationWindowState;
        ulong frame = 0, sequence = initial.Sequence;
        bool held = false;
        void Step(bool down = false)
        {
            var state = initial;
            state.Focused = 1;
            state.Overflow = state.InputReset = 0;
            for (int i = 0; i < 8; ++i) state.Held[i] = 0;
            if (down) state.Held['D'/64] = 1UL << ('D'%64);
            InputEvent[] input = held == down ? [] :
                [new() { Kind = 1, Key = 'D', Action = down ? 1u : 0u, Sequence = ++sequence }];
            state.Sequence = sequence;
            held = down;
            host.SetWindowInputForVerification(state,input);
            var f = new FrameContext(++frame,1.0/60);
            host.ApplyEditorIntents(f);
            host.PumpAgent(f);
            host.BeginPresentation(f);
            host.SubmitInput(f);
            host.AdvancePlay(f);
            host.Present(f);
        }
        string Snapshot(string name)
        {
            byte[] pixels = [];
            host.CaptureNextViewportForVerification((data,w,h) =>
            {
                pixels = data;
                WindowsGameTests.SaveFrame(Path.Combine(output,name + ".bmp"),(int)w,(int)h,data);
            });
            host.CaptureNextCompositeViewportForVerification((data,w,h) =>
                WindowsGameTests.SaveFrame(Path.Combine(output,name + "-composite.bmp"),(int)w,(int)h,data));
            Step();
            Check(pixels.Length > 0 && File.Exists(Path.Combine(output,name + "-composite.bmp")),
                "no editor viewport for " + name);
            return CookGraph.Hash(pixels);
        }
        void Click(ulong high, ulong low)
        {
            Check(Has(view,high,low) && Item(view,high,low).Enabled != 0,
                $"missing command {high}/{low} at {frame} " + string.Join(" | ",view.Items.ToArray()
                    .Where(i => i.WidgetHigh is 1 or 244).Select(i => Label(view,i)).TakeLast(14)));
            Input(view,high,low);
            Step();
        }
        void WaitFor(ulong command)
        {
            var watch = Stopwatch.StartNew();
            while (!Has(view,244,command) && !Has(view,244,18) && watch.Elapsed.TotalSeconds < 60)
            {
                Thread.Sleep(30);
                Step();
            }
        }
        Step();
        Step();
        string edit = Snapshot("edit");
        Click(24,30);
        Click(244,7);
        WaitFor(1);
        Click(244,1);
        WaitFor(18);
        Click(244,19);
        Check(owner.Play == null && owner.Catalog.Snapshot.Types.Length == 0, "started without confirmation");
        Click(244,9);
        Step();
        var play = owner.Play ?? throw new InvalidDataException("approved Play did not start");
        float X() => play.Scene.World.Get<TransformData>(play.Scene.World.FindEntity(id)).Position.X;
        string first = Snapshot("before");
        float start = X();
        for (int i = 0; i < 30; ++i) Step(true);
        Step();
        string second = Snapshot("after");
        float end = X();
        Console.WriteLine($"M10 Editor DX11 {play.State} {play.Tick} D {start} -> {end} pixels {first} -> {second}");
        Check(play.State == PlayState.Running && end > start + 1 && first != second, "Play movement or rendering failed");
        Click(24,32);
        Step();
        string returned = Snapshot("stopped");
        var stats = host.VerificationStats;
        Check(owner.Play == null && !owner.Edit!.State.Dirty && owner.Catalog.Snapshot.Types.Length == 0 &&
            owner.Document.CaptureBytes().SequenceEqual(baseline) && edit == returned &&
            stats.ValidationErrors == 0 && stats.ValidationWarnings == 0, "editor did not return to its original scene");
        File.WriteAllBytes(Path.Combine(output,"host.json"),JsonSerializer.SerializeToUtf8Bytes(new
        {
            newProject.ProjectId, id, frame, start, end, edit, first, second, returned,
            stats.ValidationErrors, stats.ValidationWarnings
        }));
    }
}
