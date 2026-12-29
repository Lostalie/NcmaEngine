using System.Diagnostics;
using System.Text.Json;
using Ncma.Characters;
using Ncma.Editor.App;
using Ncma.Editor.Core;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;

internal static partial class M10WorkspaceTests
{
    private static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception("M10: " + description);
    }

    private static void Reject(Action action, string description)
    {
        try { action(); }
        catch (Exception error) when (error is InvalidOperationException or IOException or ArgumentException or
            InvalidDataException or EditRejectedException or JsonException or ObjectDisposedException or PluginConflict)
        {
            Console.WriteLine($"Rejected {description} [{error.GetType().Name}] {error.Message}");
            return;
        }
        throw new Exception("M10 accepted " + description);
    }

    private static string DirectoryFor(string parent)
    {
        string dir = Path.Combine(parent, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static string Create(string output) => ProjectCreation.Preview(DirectoryFor(output), "灯塔 Beacon").Commit();

    internal sealed class Fixture : IDisposable
    {
        internal readonly AuthoringSession Project;
        internal readonly EditorSessionOwner Owner;
        internal readonly EditorWorkspace Workspace;
        internal readonly BehaviourWorkspace Scripts;
        internal readonly Guid Player;

        internal Fixture(string file, string output)
        {
            Project = new(file);
            Owner = new(Project.Name, components: CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module),
                validateComposition: CharacterComponents.RequireComposition);
            Workspace = new(Owner);
            Workspace.Open(Workspace.Stamp, Project.ScenePath, true);
            Owner.Edit!.Resynchronize();
            Owner.PrepareRenderAssets(Project.Root, Project.ProjectId);
            Scripts = new(Project, Workspace, output);
            Player = Owner.Document.CaptureSnapshot().Objects.Single(o => o.Behaviours.Length == 1).Id;
            Workspace.Select(Workspace.Stamp, Player);
        }

        internal void Compile(bool error = false)
        {
            var plan = Scripts.ReviewInputs();
            Check(!Directory.Exists(plan.Destination), "review created files");
            var task = Scripts.Prepare(plan);
            Wait(() => task.Waiting != null || task.Completion.IsCompleted);
            if (task.Waiting is { } awaiting) Scripts.ApproveCompile(awaiting);
            Wait(() => task.Completion.IsCompleted);
            if (error)
            {
                Reject(() => Scripts.Pump(), "broken C#");
                Check(Scripts.Stale && !Scripts.Diagnostics.IsEmpty, "missing diagnostic or stale code accepted");
                foreach (var entry in Scripts.Diagnostics) Console.WriteLine(JsonSerializer.Serialize(entry));
            }
            else
            {
                try { Check(Scripts.Pump(), "compiler did not finish"); }
                finally { foreach (var entry in Scripts.Diagnostics) Console.WriteLine(JsonSerializer.Serialize(entry)); }
                Check(!Scripts.Stale && Scripts.Types.Contains("Game.Game"), "compiled types");
                Console.WriteLine($"Script input {plan.SourceHash}, image {Scripts.LastGoodHash}, tools {plan.ToolHash}");
            }
        }

        internal PlaySession Move()
        {
            var review = Scripts.ReviewPlay();
            var play = Scripts.StartTrusted(review);
            var held = new ulong[Ncma.InputState.WordCount];
            held['D'/64] |= 1UL << ('D'%64);
            play.SubmitInput(new(play.SessionId,1,true,held,new ulong[held.Length],new ulong[held.Length]));
            var status = play.AdvanceFrame(1.0 / 30);
            Check(status.State == PlayState.Running && status.Tick > 0, "play advance " + status.Fault);
            var world = play.Scene.World;
            Check(world.Get<TransformData>(world.FindEntity(Player)).Position.X > .01f, "D did not move object");
            play.Pause();
            return play;
        }

        public void Dispose()
        {
            if (Scripts.Building is { } task)
            {
                task.Cancel();
                Wait(() => task.Completion.IsCompleted);
            }
            Owner.Dispose();
            Project.Dispose();
        }
    }

    private static void Wait(Func<bool> finished)
    {
        var timer = Stopwatch.StartNew();
        while (!finished() && timer.Elapsed < TimeSpan.FromMinutes(3)) Thread.Sleep(25);
        if (!finished()) throw new TimeoutException("M10 waiting for compiler.");
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        Console.WriteLine("M10 evidence " + output);
        yield return ("A01 preview is passive, reopen preserves identity, same names never share identity", () =>
        {
            string parent = DirectoryFor(output);
            var plan = ProjectCreation.Preview(parent,"带 空格");
            Check(!Directory.EnumerateFileSystemEntries(parent).Any() && plan.ProjectId != Guid.Empty, "preview wrote files");
            Check(plan.Files.Any(f => f.RelativePath == StarterProject.Release), "implicit profile");
            string file = plan.Commit();
            Reject(() => plan.Commit(), "replayed creation");
            using var one = new AuthoringSession(file);
            var request = EditorProjectLauncher.Prepare("NcmaEngine.exe", null, file);
            Check(request.ArgumentList.Count == 4 && request.ArgumentList[1] == file && !request.UseShellExecute, "launch path");
            var reopened = EditorProject.Read(file,request.ArgumentList[3]);
            using var second = reopened.Authoring!;
            Check(one.ProjectId == plan.ProjectId && one.ProjectId == second.ProjectId &&
                one.Profile.ProfileId == "release" && one.ScenePath == second.ScenePath && reopened.GameplayAssemblyPath == null,
                "v2 entry, profile or automatic load");
            Reject(() => one.RequireCurrent(second.Stamp), "other window's review");
            string parent2 = DirectoryFor(output);
            Directory.CreateDirectory(Path.Combine(parent2,plan.Name));
            using var third = new AuthoringSession(ProjectCreation.Preview(parent2,plan.Name).Commit());
            Check(third.ProjectId != one.ProjectId && third.Name == one.Name, "same-name creation in empty target");
            Check(one.Project.ReadProfile(StarterProject.Release).Scenes.Value.SequenceEqual([StarterProject.Main]), "release scope");
            Console.WriteLine($"Project {file} {plan.ProjectId} {one.StartupFingerprint}");
        });
        yield return ("A02 reject aliases, replacement, collisions and interrupted creation; no fallback", () =>
        {
            string dir = DirectoryFor(output);
            foreach (string invalid in new[] { "", ".", "..", "a/b", "C:x", "a.", "con.foo", "x ", "LPT1", "A\\b" })
                Reject(() => ProjectCreation.Preview(dir, invalid), "name " + invalid);
            var plan = ProjectCreation.Preview(dir, "New");
            Directory.CreateDirectory(plan.Target);
            string extra = Path.Combine(plan.Target,"keep.txt");
            File.WriteAllText(extra,"owner");
            Reject(() => plan.Commit(), "occupied after review");
            Reject(() => ProjectCreation.Preview(dir, "New"), "occupied during preview");
            Check(File.ReadAllText(extra) == "owner", "user data changed");
            Directory.CreateDirectory(Path.Combine(dir,"Empty"));
            var old = ProjectCreation.Preview(dir,"Empty");
            Directory.Move(old.Target, old.Target+"-original");
            Directory.CreateDirectory(old.Target);
            Reject(() => old.Commit(), "empty directory replacement");
            var failed = ProjectCreation.Preview(dir, "Interrupted");
            Reject(() => failed.Commit(key => { if (key == "Scripts/Game.cs") throw new IOException("injected"); }), "interrupted");
            Check(File.Exists(Path.Combine(failed.Staging,"out","project-creation.json")) && !File.Exists(failed.ProjectFile),
                "creation recovery record or partial publication");
            var delayed = ProjectCreation.Preview(dir,"Concurrent");
            Reject(() => delayed.Commit(key =>
            {
                if (key != "publish") return;
                Directory.CreateDirectory(delayed.Target);
                File.WriteAllText(Path.Combine(delayed.Target,"external"),"owner");
            }), "racing publish");
            Check(!File.Exists(delayed.ProjectFile) && File.ReadAllText(Path.Combine(delayed.Target,"external")) == "owner", "racing file lost");
            Directory.CreateDirectory(Path.Combine(dir,"Shared"));
            var shared = ProjectCreation.Preview(dir, "Shared");
            string added = Path.Combine(shared.Target,"Scripts","Unrelated.txt");
            Reject(() => shared.Commit(key =>
            {
                if (key == "published:Scripts") File.WriteAllText(added,"external data");
            }), "new file inside a published subdirectory");
            Check(!File.Exists(shared.ProjectFile) && File.ReadAllText(added) == "external data",
                "unrelated file moved out of the user's directory");
            string corrupt = Path.Combine(dir,"bad.ncmaproject");
            foreach (string json in new[] { "{}", "{\"schemaVersion\":3}", "{\"schemaVersion\":2,\"schemaVersion\":1}",
                "{\"schemaVersion\":2}", "!" })
            {
                File.WriteAllText(corrupt,json);
                Reject(() => EditorProject.Read(corrupt), "bad format");
                Check(File.ReadAllText(corrupt) == json, "corrupt input rewritten");
            }
        });
        yield return ("A03 physical project, editor selection and pending approvals remain window-local", () =>
        {
            string file = Create(output);
            using var a = new Fixture(file,output);
            using var b = new Fixture(Create(output),output);
            var aView = a.Project.Stamp;
            Reject(() => a.Project.SelectProfile(aView,"release",b.Workspace), "foreign editor workspace");
            var bBytes = b.Owner.Document.CaptureBytes();
            var first = a.Scripts.PreviewSource(a.Player,"Mover",true);
            Reject(() => b.Scripts.ConfirmSource(first), "foreign script action");
            var export = a.Project.OpenExport(aView);
            var plugins = a.Project.OpenPlugins(aView);
            a.Workspace.CreateObject(a.Workspace.Stamp);
            Reject(() => a.Scripts.ConfirmSource(first), "old selection");
            Check(!File.Exists(Path.Combine(a.Project.Root,first.Path)), "old callback wrote script");
            a.Project.TrackScene(null);
            Reject(() => plugins.Set(StarterProject.View,false), "old plugin selection");
            plugins.CancelReview();
            export.Discard();
            Reject(() => export.Preflight(new("release",Path.Combine(output,"old"))), "old export selection");
            Check(a.Owner.Edit!.State.Dirty && !b.Owner.Edit!.State.Dirty && b.Owner.Document.CaptureBytes().SequenceEqual(bBytes),
                "a draft reached the second window");
            File.Move(file,file+".old");
            File.Copy(file+".old",file);
            Reject(() => a.Project.RequireCurrent(a.Project.Stamp), "identical manifest replacement");
        });
        yield return ("A03 separate UI and animation drafts, revoke old grants and reopen", () => Drafts(output));
        yield return ("A04 offline compile, diagnostics, binding, trusted movement, pause, step and reviewed writeback", () =>
            ScriptLifecycle(output));
        yield return ("A03 menu routing, title, inspector, dirty decisions, profile and network dialogs", () =>
            WorkspaceStyleTests.AuthoringMenus(output));
        foreach (var entry in ProfileCases(output)) yield return entry;
    }
}
