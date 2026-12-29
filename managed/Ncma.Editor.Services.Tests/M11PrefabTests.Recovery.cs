using System.Diagnostics;
using Ncma.Assets.Authoring;
using Ncma.Editor.App;
using Ncma.Scene.Rendering;

internal static partial class M11PrefabTests
{
    private static void Compensate(string output)
    {
        bool armed = false;
        using var f = new Fixture(Create(output), at =>
        {
            if (armed && at == "published:2") throw new IOException("injected failure");
        });
        var (id, a, _) = Lamps(f);
        var paths = new[] { f.Template(id), f.Sidecar, f.Project.ScenePath };
        var before = paths.Select(File.ReadAllBytes).ToArray();
        var state = f.Edit.State;
        var plan = f.Library.ReviewTemplateModel(f.Stamp,a,f.Model("lantern"));
        armed = true;
        Reject(() => f.Commit(plan), "injected failure");
        Check(f.Edit.State == state && paths.Select((p,i) => File.ReadAllBytes(p).SequenceEqual(before[i])).All(x => x) &&
            !File.Exists(f.Template(id) + ".journal"), "compensation changed state");
        armed = false;
        f.Commit(plan);
    }

    internal static int Interrupt(string file, string point)
    {
        if (point is not ("backup:2" or "commit_decided") || !File.Exists(file + ".m11-fixture")) return 2;
        using var f = new Fixture(file, at =>
        {
            if (at == point) Environment.Exit(73);
        });
        var a = f.Library.Members().First().Id;
        f.Commit(f.Library.ReviewTemplateModel(f.Stamp,a,f.Model("lantern")));
        return 3;
    }

    private static void Recover(string output)
    {
        foreach (string point in new[] { "backup:2", "commit_decided" })
        {
            var file = Create(output);
            Guid a, b, id;
            using (var f = new Fixture(file)) (id,a,b) = Lamps(f);
            File.WriteAllText(file + ".m11-fixture", point);
            var start = new ProcessStartInfo(Environment.ProcessPath!)
            {
                UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden
            };
            if (Path.GetFileNameWithoutExtension(start.FileName).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(typeof(M11PrefabTests).Assembly.Location);
            start.ArgumentList.Add("--m11-interrupt-child");
            start.ArgumentList.Add(file);
            start.ArgumentList.Add(point);
            using var child = Process.Start(start)!;
            Check(child.WaitForExit(30000) && child.ExitCode == 73, "publication did not reach " + point);
            string root = Path.GetDirectoryName(file)!;
            string journal = Path.Combine(root, "Assets", id.ToString("N") + ".ncprefab.journal");
            Check(File.Exists(journal) && File.Exists(Path.Combine(root, "Scenes", "Main.ncmascene")) ==
                (point == "commit_decided"), "interruption point");
            using (var project = EditorProject.Read(file).Authoring!) Check(!File.Exists(journal), "journal retained");
            using var opened = new Fixture(file);
            Check(opened.Mesh(a) == opened.Model(point == "commit_decided" ? "lantern" : "block") &&
                opened.Mesh(a) == opened.Mesh(b) && opened.Material(b) == opened.Paint("Mint") &&
                opened.Library.List().Single().Version == (point == "commit_decided" ? 2UL : 1UL), "restart decision");
            Check(!PrefabFiles.RecoverPending(file, () => RenderPrefabPolicy.Create(opened.Document.Components)),
                "recovery replayed");
        }
    }
}
