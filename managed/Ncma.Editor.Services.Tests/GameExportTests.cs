using System.Text;
using Ncma.Application;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Export;

internal static class GameExportTests
{
    private static void Check(bool value)
    {
        if (!value) throw new Exception("M9 build settings assertion.");
    }

    private static void Reject(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is ArgumentException or InvalidDataException or IOException or InvalidOperationException) { return; }
        throw new Exception("Unreviewed game export accepted.");
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        string Target() => Path.Combine(output, "游戏 发布 " + Guid.NewGuid().ToString("N"));
        yield return ("default Release, override provenance and preflight never materialize settings or outputs", () =>
        {
            var project = new LocalPluginTests.Project(output);
            var ui = new GameExportWorkspace(project.FileName);
            Check(ui.Profiles.Single().Purpose == BuildPurpose.Release);
            var options = new ExportOptions("release", Target(), DisplayName: "中文名称", RuntimeMode: "FrameworkDependent");
            var plan = ui.Preflight(options);
            Check(!plan.CanBuild && plan.Diagnostics.Contains("export_renderer_required"));
            Check(plan.Profile.Brand.Origin == ValueOrigin.Review && plan.Profile.Brand.Value.DisplayName == "中文名称");
            Check(!Directory.Exists(options.OutputDirectory) && !Directory.Exists(Path.Combine(project.Root, "Settings")));
            Check(ui.Preflight(options).Hash == plan.Hash && ui.Preflight(options with { DisplayName = "不同" }).Hash != plan.Hash);
            Reject(() => ui.Preflight(options with { StartupScene = "External.ncmascene" }));
            Check(ui.Plan is null);
        });
        yield return ("foreign, changed or unrecognized destinations and stale source are never reused", () =>
        {
            var project = new PluginSettingsTests.Fixture(output);
            var ui = new GameExportWorkspace(project.Project);
            ExportOptions Options(string path) => new("release", path);
            Reject(() => ui.Preflight(Options(Path.Combine(project.Root, "Releases"))));
            Reject(() => ui.Preflight(Options(Directory.CreateDirectory(Target()).FullName)));
            Reject(() => ui.Preflight(Options(Path.Combine(output, "..", "other"))));
            Reject(() => ui.Preflight(Options(Path.Combine(output, "NUL.txt"))));
            var before = ui.Preflight(Options(Target()));
            Check(before.Modules.Single().Key == "sample:sample" && before.Units.Single().Id == "sample");
            File.AppendAllText(project.Script, "// changed");
            Reject(() => ui.Preflight(before.Options));
            Check(ui.Plan is null);
        });
        yield return ("inventory rejects unlisted additions, wrong identities, identical-length damage and unknown files", () =>
        {
            var project = new PluginSettingsTests.Fixture(output);
            var ui = new GameExportWorkspace(project.Project);
            foreach (bool extra in new[] { true, false })
            {
                var path = Directory.CreateDirectory(Target()).FullName;
                string data = Path.Combine(path, "Game.bin");
                File.WriteAllBytes(data, [1, 2, 3]);
                var seal = GamePayload.Seal(path, ui.ProjectId, "release", new string('A', 64), ["sample:sample"]);
                Reject(() => GamePayload.Verify(path, Guid.NewGuid()));
                Reject(() => GamePayload.Verify(path, ui.ProjectId, "demo"));
                Reject(() => GamePayload.Verify(path, identity: new string('B', 64)));
                Check(ui.Preflight(new("release", path)).Previous?.Identity == seal.Identity);
                File.WriteAllBytes(extra ? Path.Combine(path, "intruder.bin") : data, [1, 3, 2]);
                Reject(() => ui.Preflight(new("release", path)));
                Check(ui.Plan is null);
            }
        });
        yield return ("file menu opens independent build settings without changing workspace", () =>
        {
            var project = new PluginSettingsTests.Fixture(output);
            using var owner = new EditorSessionOwner("Export");
            var original = owner.Document.CaptureBytes();
            var view = new EditorPresenter(new EditorWorkspace(owner), null, workspaceStyle: true,
                filePicker: kind => kind == Ncma.Platform.LocalFileKind.OpenAuthoringProject ? project.Project : null);
            ulong frame = 1;
            view.Build(frame, 1280, 720);
            void Click(ulong group, ulong key)
            {
                var action = ExtensionEditorTests.Click(view, group, key);
                action.Value = 0;
                view.Apply([action], []);
                view.Build(++frame, 1280, 720);
            }
            Click(24, 17); Click(88, 1); Click(88, 2);
            Check(Encoding.UTF8.GetString(view.Text).Contains("release"));
            Click(88, 3);
            Check(original.AsSpan().SequenceEqual(owner.Document.CaptureBytes()) && owner.Edit!.State.UndoCount == 0);
        });
    }
}
