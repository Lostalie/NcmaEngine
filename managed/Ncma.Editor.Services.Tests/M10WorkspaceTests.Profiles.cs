using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Game.Network;

internal static partial class M10WorkspaceTests
{
    private static IEnumerable<(string, Action)> ProfileCases(string output)
    {
        yield return ("A05 one optional plugin; missing, cyclic, wrong scope, version and untrusted modules", () => NetworkSelection(output));
        yield return ("A06 isolated peers, committed snapshots, repeat, reconnect, disable, release all endpoints", () => NetworkLifecycle(output));
        yield return ("A06 bounded inbox, delay, loss, reordering, protocol, authority, flood, retry", NetworkFaults);
        yield return ("A07 independently editable profiles, explicit scene closure and slot, offline preflight", () => Demo(output));
        yield return ("A08 crash recovery, path collision, stale authorizations and unchanged inputs", () => InterruptedChanges(output));
        yield return ("A08 interrupted registration and activation restore only verified project inputs", () => PluginRecovery(output));
        yield return ("A09 direct and selected fixed-step replay and dispatch audit", () => Benchmark(output));
    }

    internal static void ApplyChange(Fixture f, ProjectChangeKind kind)
    {
        var change = new ProjectChanges(f.Project, f.Workspace, f.Scripts);
        var review = change.Preview(kind);
        Check(review.Files.Length > 0 && review.Candidate != review.Before, "empty project change");
        change.Commit(review);
        Reject(() => change.Commit(review), "reused project review");
        Check(f.Project.Stamp.Generation > review.Selection.Generation &&
            f.Project.Snapshot(f.Project.Stamp,true).Revision == review.Candidate, "project selection not updated");
        Console.WriteLine($"Committed {kind} {review.Fingerprint} {review.Candidate}");
    }

    private static ExportPlan Plan(Fixture f, string output, bool demo, bool network)
    {
        var project = f.Project;
        var export = project.OpenExport(project.Stamp);
        string scene = demo ? "Scenes/Demo.ncmascene" : StarterProject.Main;
        string id = demo ? "demo" : "release";
        var plan = export.Preflight(new(id, Path.Combine(DirectoryFor(output),id)));
        Check(plan.CanBuild, string.Join(", ", plan.Diagnostics));
        Check(plan.Profile.Scenes.Value.SequenceEqual([scene]) && plan.Profile.StartupScene.Value == scene &&
            plan.Profile.Configuration.Value == "Release" && plan.Profile.DataSlot == (demo ? "demo" : "game") &&
            plan.Profile.ExcludePlugins.Value.Contains(NetworkPackage.Id) == network &&
            plan.Plugins.Select(p => p.Id).SequenceEqual([StarterProject.View]) &&
            plan.Modules.All(m => !m.Id.StartsWith("net.", StringComparison.Ordinal)) &&
            export.SelectedAssets.Any(a => a.File == "Assets/edition.txt") == !demo &&
            export.Dependencies.Any(d => d.Consumer == scene), "wrong profile closure: " + plan.Profile.File);
        Console.WriteLine(JsonSerializer.Serialize(new { plan.Hash, plan.InputHash, plan.Profile.ProfileId,
            scene, plan.Plugins, plan.Modules, plan.Profile.DataSlot, export.SelectedAssets }));
        return plan;
    }

    private static void Demo(string output)
    {
        using var f = new Fixture(Create(output), output);
        var project = f.Project;
        byte[] release = File.ReadAllBytes(project.Full(StarterProject.Release));
        byte[] main = File.ReadAllBytes(project.ScenePath);
        var old = project.OpenExport(project.Stamp);
        var view = project.Stamp;
        Plan(f,output,false,false);
        const string demo = "Scenes/Demo.ncmascene";
        var preview = new ProjectChanges(project, f.Workspace, f.Scripts);
        var change = preview.Preview(ProjectChangeKind.AddDemo);
        Check(change.Files.Length == 3 && !File.Exists(project.Full(demo)) && view == project.Stamp, "demo preview wrote files");
        Check(preview.Comparison.Any(s => s.Contains("正式版") && s.Contains("Assets/edition.txt")) &&
            preview.Comparison.Any(s => s.Contains("试玩版") && s.Contains(demo)), "missing Demo comparison");
        preview.Cancel();
        Reject(() => preview.Commit(change), "cancelled demo");
        ApplyChange(f,ProjectChangeKind.AddDemo);
        Reject(() => preview.Preview(ProjectChangeKind.AddDemo), "overwrite Demo");
        Reject(() => old.Preflight(new("release", Path.Combine(output,"obsolete"))), "old export workspace");
        var current = project.OpenExport(project.Stamp);
        Reject(() => current.Preflight(new("demo", Path.Combine(output,"other"))), "unselected profile");
        f.Workspace.CreateObject(f.Workspace.Stamp);
        var draft = f.Owner.Document.CaptureBytes();
        Reject(() => project.SelectProfile(project.Stamp,"demo",f.Workspace), "lose dirty draft");
        Check(f.Owner.Edit!.State.Dirty && f.Owner.Document.CaptureBytes().SequenceEqual(draft), "draft lost");
        project.SelectProfile(project.Stamp,"demo",f.Workspace,true);
        Check(project.ScenePath == project.Full(demo) && f.Owner.Edit.State.FilePath == project.ScenePath, "profile switch");
        f.Workspace.CreateObject(f.Workspace.Stamp);
        f.Workspace.Save(f.Workspace.Stamp,null);
        var demoPlan = Plan(f,output,true,false);
        f.Compile();
        f.Move();
        f.Owner.StopPlay();
        project.SelectProfile(project.Stamp,"release",f.Workspace);
        var releasePlan = Plan(f,output,false,false);
        Check(demoPlan.Hash != releasePlan.Hash && File.ReadAllBytes(project.ScenePath).SequenceEqual(main) &&
            File.ReadAllBytes(project.Full(StarterProject.Release)).SequenceEqual(release), "Release modified");
        using var reopened = new AuthoringSession(project.FilePath);
        Check(reopened.ProjectId == project.ProjectId && reopened.Profiles.Length == 2, "reopen demo");
    }

    private static void PluginRecovery(string output)
    {
        using var f = new Fixture(Create(output),output);
        var project = f.Project;
        foreach (var kind in new[] { ProjectChangeKind.RegisterNetwork, ProjectChangeKind.EnableLoopback,
            ProjectChangeKind.DisableLoopback })
        {
            if (kind != ProjectChangeKind.RegisterNetwork) f.Compile();
            var changes = new ProjectChanges(project, f.Workspace, f.Scripts);
            var review = changes.Preview(kind);
            FileStream? blocked = null;
            try
            {
                Reject(() => changes.Commit(review, null, () =>
                {
                    blocked = File.Open(project.Full(PluginProjectSnapshot.Settings),FileMode.Open,FileAccess.Read,FileShare.None);
                    throw new IOException("interrupt " + kind);
                }), "interrupted " + kind);
                Check(blocked != null, "missing final switch " + kind);
            }
            finally { blocked?.Dispose(); }
            var recovery = ProjectRecovery.Preview(changes.RecoveryPath!);
            Check(recovery.Targets.SequenceEqual(review.Files.Select(f => f.Path)), "changed paths in " + kind);
            recovery.Restore();
            Check(project.Snapshot(project.Stamp,true).Revision == review.Before, "did not recover " + kind);
            ApplyChange(f,kind);
        }
    }

    private static void InterruptedChanges(string output)
    {
        using var f = new Fixture(Create(output), output);
        var project = f.Project;
        string scene = project.Full("Scenes/Demo.ncmascene");
        byte[] original = File.ReadAllBytes(project.FilePath);
        var changes = new ProjectChanges(project,f.Workspace,f.Scripts);
        var old = changes.Preview(ProjectChangeKind.AddDemo);
        File.WriteAllText(scene,"external");
        Reject(() => changes.Commit(old), "external scene");
        Check(File.ReadAllText(scene) == "external", "lost external scene");
        File.Move(scene,Path.Combine(project.Root,"kept.txt"));
        for (int i = 0; i < 3; i++)
        {
            var review = changes.Preview(ProjectChangeKind.AddDemo);
            Reject(() => changes.Commit(review, step => { if (i == step) throw new IOException("injected " + step); }),
                "interrupted project switch " + i);
            var journal = changes.RecoveryPath!;
            Check(File.Exists(journal) && File.Exists(Path.Combine(Path.GetDirectoryName(journal)!,"restored")) &&
                !File.Exists(scene) && File.ReadAllBytes(project.FilePath).SequenceEqual(original) &&
                project.Snapshot(project.Stamp,true).Revision == review.Before, "incomplete rollback at " + i);
            Reject(() => ProjectRecovery.Preview(journal), "completed journal");
        }
        var pending = changes.Preview(ProjectChangeKind.AddDemo);
        FileStream? locked = null;
        try
        {
            Reject(() => changes.Commit(pending, null, () =>
            {
                locked = File.Open(scene, FileMode.Open,FileAccess.Read,FileShare.None);
                throw new IOException("interrupted before finalize");
            }), "locked recovery path");
            Check(locked != null, "did not reach interrupted state");
        }
        finally { locked?.Dispose(); }
        string record = changes.RecoveryPath!;
        var journalBytes = File.ReadAllBytes(record);
        var saved = JsonSerializer.Deserialize<ProjectJournal>(journalBytes)!;
        File.WriteAllBytes(record, StarterProject.Json(saved with
        {
            Steps = [saved.Steps[0] with { Path = StarterProject.Release }, ..saved.Steps[1..]]
        }));
        Reject(() => ProjectRecovery.Preview(record), "forged journal claims original Release");
        File.WriteAllBytes(record, StarterProject.Json(saved with { Before = saved.After }));
        var wrong = ProjectRecovery.Preview(record);
        Reject(() => wrong.Restore(), "incorrect project hash before recovery");
        Check(File.Exists(scene) && File.Exists(project.Full(ProjectChanges.DemoProfile)) &&
            !File.ReadAllBytes(project.FilePath).SequenceEqual(original), "forged journal moved project files");
        File.WriteAllBytes(record,journalBytes);
        Reject(() => wrong.Restore(), "superseded recovery review");
        var recovery = ProjectRecovery.Preview(record);
        Check(recovery.Root == project.Root && recovery.Targets.Count == 3, "recovery review");
        File.AppendAllText(scene," ");
        Reject(() => recovery.Restore(), "external change before rollback");
        var bytes = File.ReadAllBytes(scene);
        File.WriteAllBytes(scene,bytes[..^1]);
        recovery.Restore();
        Reject(() => recovery.Restore(), "replay recovery");
        Check(!File.Exists(scene) && project.Snapshot(project.Stamp,true).Revision == pending.Before &&
            File.ReadAllBytes(project.FilePath).SequenceEqual(original), "restored wrong bytes");
        var session = project.OpenExport(project.Stamp);
        var plan = session.Preflight(new("release", Path.Combine(DirectoryFor(output),"Target")));
        File.AppendAllText(project.Full("Scripts/Game.cs"),"\n// external");
        Reject(() => session.Consume(plan,plan.Hash), "changed source after preflight");
    }
}
