using Ncma.Editor.Services;
using Ncma.Gameplay;

internal static partial class M10WorkspaceTests
{
    private static void ScriptLifecycle(string output)
    {
        using var f = new Fixture(Create(output),output);
        var ws = f.Workspace;
        var scripts = f.Scripts;
        Reject(() => f.Owner.StartPlay(), "unreviewed execution");
        Reject(() => f.Owner.LoadGameplay(typeof(M10WorkspaceTests).Assembly.Location), "v1 code path");
        Reject(() => scripts.PreviewSource(f.Player, "Game", true), "overwriting Game.cs");
        Reject(() => scripts.PreviewSource(f.Player, "a/b", true), "escaping Scripts");
        var add = scripts.PreviewSource(f.Player,"Mover",true);
        scripts.ConfirmSource(add);
        string cs = Path.Combine(f.Project.Root,add.Path);
        string valid = File.ReadAllText(cs);
        var existing = f.Project.Full("Scripts/Other.cs");
        File.WriteAllText(existing, """
            namespace ProjectExtras;
            public sealed class Marker : Ncma.Behaviour { }
            public sealed class Pulse : Ncma.Behaviour
            {
                public int Count;
                protected override void OnFixedUpdate(double seconds) { Count++; }
            }
            """);
        f.Compile();
        Check(scripts.BindingTypes.SequenceEqual(["Game.Mover"]) && scripts.Types.Length == 4,
            "cross-file type list");
        Reject(() => scripts.Bind(add,"ProjectExtras.Pulse"), "unrelated type from another source file");
        string previous = scripts.LastGoodHash!;
        Check(f.Owner.Catalog.Snapshot.Types.Length == 0, "compilation executed a script");
        File.WriteAllText(cs,valid.Replace("direction * 3", "missingValue * 3", StringComparison.Ordinal));
        Reject(() => scripts.Bind(add,"Game.Mover"), "stale bind");
        f.Compile(error:true);
        Check(scripts.LastGoodHash == previous && scripts.Diagnostics.Any(d =>
            d.File == add.Path && d.Code == "CS0103" && d.Line > 0 && d.Column > 0 && d.Profile == "release"),
            "lost last good image or relative diagnostic");
        Reject(() => scripts.ReviewPlay(), "run last known DLL after error");
        File.WriteAllText(cs,valid);
        var plan = scripts.ReviewInputs();
        File.AppendAllText(cs,"\n// modified during review");
        Reject(() => scripts.Prepare(plan), "stale compilation authorization");
        Check(!Directory.Exists(plan.Destination),"old approval staged files");
        f.Compile();
        var before = f.Owner.Document.CaptureBytes();
        scripts.Bind(add,"Game.Mover");
        Check(ws.Capture().Selected!.Behaviours.Length == 2 && f.Owner.Edit!.State.Dirty,"binding absent");
        ws.History(ws.Stamp,false);
        Check(f.Owner.Document.CaptureBytes().SequenceEqual(before) && File.Exists(cs),"undo changed source or extra scene data");
        ws.History(ws.Stamp,true);
        ws.Save(ws.Stamp,null);
        var saved = f.Owner.Document.CaptureBytes();
        var first = scripts.ReviewPlay();
        File.AppendAllText(cs,"\n// changed before execution");
        Reject(() => scripts.StartTrusted(first), "changed after execution review");
        Check(f.Owner.Play == null, "stale image ran");
        f.Compile();
        var play = f.Move();
        ulong tick = play.Tick;
        Check(play.Step().Tick == tick+1 && play.State == PlayState.Paused,"single step");
        f.Owner.StopPlay();
        Check(f.Owner.Document.CaptureBytes().SequenceEqual(saved), "stop modified scene");
        Check(f.Owner.Catalog.Snapshot.Types.Length == 0, "executable catalogue retained after Stop");
        Reject(() => scripts.StartTrusted(first), "replayed trust");
        play = f.Move();
        var changes = f.Owner.RuntimeChanges!;
        var old = changes.PrepareApply(changes.Capture([f.Player]));
        play.Step();
        Reject(() => changes.ConfirmStopAndApply(old, old.Fingerprint, [f.Player]), "stale runtime diff");
        var prepared = changes.PrepareApply(changes.Capture([f.Player]));
        Check(changes.ConfirmStopAndApply(prepared,prepared.Fingerprint,[]).Changed, "writeback");
        Check(f.Owner.Play == null && !saved.SequenceEqual(f.Owner.Document.CaptureBytes()), "missing applied change");
        Check(f.Owner.Catalog.Snapshot.Types.Length == 0, "executable catalogue retained after reviewed writeback");
        ws.History(ws.Stamp,false);
        Check(saved.SequenceEqual(f.Owner.Document.CaptureBytes()), "undo writeback");
        ws.Select(ws.Stamp,f.Player);
        string? sameInputs = scripts.LastGoodHash;
        var select = scripts.PreviewSource(f.Player, existing, false);
        scripts.ConfirmSource(select);
        f.Compile();
        Check(scripts.LastGoodHash == sameInputs, "scratch paths changed the deterministic script image");
        Check(scripts.BindingTypes.SequenceEqual(["ProjectExtras.Marker","ProjectExtras.Pulse"]),
            "different namespace, empty marker or multi-type source was not resolved " + string.Join(",",scripts.BindingTypes));
        scripts.Bind(select,"ProjectExtras.Pulse");
        Check(ws.Capture().Selected!.Behaviours.Any(b => b.TypeName == "ProjectExtras.Pulse"), "existing source binding");
    }
}
