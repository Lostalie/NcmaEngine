using System.Text;
using System.Text.Json;
using Ncma.Animation;
using Ncma.Assets;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Scene;
using Ncma.Ui;

internal static class PluginSettingsTests
{
    internal sealed class Fixture
    {
        internal readonly string Root;
        internal readonly Guid ProjectId = Guid.NewGuid();
        internal string Settings => Path.Combine(Root, "Settings/Plugins.json");
        internal string Script => Path.Combine(Root, "Scripts/Actor.cs");
        internal string Project => Path.Combine(Root, "Demo.ncmaproject");
        internal readonly Guid Clip = Guid.NewGuid(), Rig = Guid.NewGuid(), Image = Guid.NewGuid();
        internal Fixture(string output)
        {
            Root = Path.Combine(output, "plugin-manager", Guid.NewGuid().ToString("N"));
            foreach (var directory in new[] { "Scripts", "Assets", "Plugins/Sample/Assets", "Settings/BuildProfiles" })
                Directory.CreateDirectory(Path.Combine(Root, directory));
            void Write(string file, object data) => File.WriteAllBytes(Path.Combine(Root, file), JsonSerializer.SerializeToUtf8Bytes(data));
            File.WriteAllBytes(Path.Combine(Root, "Main.ncmascene"), new SceneDocument().CaptureBytes());
            File.WriteAllText(Script, "namespace Example; public sealed class Actor : Ncma.Behaviour { }");
            Write(Project, new { schemaVersion = 2, projectId = ProjectId, name = "Demo", startupScene = "Main.ncmascene",
                pluginSettings = "Settings/Plugins.json", assetRoots = new[] { "Assets" } });
            Write("Settings/BuildProfiles/Release.ncexport", new { schemaVersion = 1, profileId = "release" });
            Write("Plugins/Sample/Sample.ncplugin", new { schemaVersion = 2, id = "sample", version = "1.0.0",
                displayName = "Sample", minimumHostApi = "1.0.0", license = "Test", platforms = new[] { "Windows" },
                assetRoots = new[] { "Assets" }, modules = new[] { new { id = "sample", buildUnit = "sample",
                    scope = "Runtime", behaviours = new[] { "Sample.Controller" } } } });
            File.WriteAllText(Settings, """
                { "schemaVersion": 2, "plugins": [
                  { "enabled" : true, "version": "1.0.0", "manifest": "Plugins/Sample/Sample.ncplugin", "id": "sample" }
                ] }
                """);
        }

        internal PluginSettingsSession Open()
        {
            var session = new PluginSettingsSession(Project);
            Check(!session.Saved.IsConsistent && session.Domains.IsEmpty);
            session.Scan();
            return session;
        }

        internal void References()
        {
            File.WriteAllText(Script, "namespace Example; public sealed class Actor : Sample.Controller { }");
            var data = new AssetRecord(1, Rig, AssetKind.Skeleton, "assets/Rig.fbx", new string('A', 64),
                "test", 1, new(1, 30, true), [new(Clip, AssetKind.Clip, "clip", "Clip", false),
                    new(Image, AssetKind.Texture, "img", "Image", false)], [], null);
            File.WriteAllBytes(Path.Combine(Root, "Plugins/Sample/Assets/Rig.fbx.ncmeta"), AssetRecordCodec.Encode(data));
            var material = MaterialDefinition.Default(Guid.NewGuid()) with { BaseTexture = Image };
            File.WriteAllBytes(Path.Combine(Root, "Assets/Hero.ncmaterial"), MaterialCodec.Encode(material));
            var ui = UiDefinition.Create(Guid.NewGuid(), "Demo");
            var picture = UiElement.Create(Guid.NewGuid(), "Picture", UiKind.Image, ui.Root) with { Image = Image };
            File.WriteAllBytes(Path.Combine(Root, "Assets/Hud.ncmaui"), UiCodec.Encode(ui with { Elements = [ui.Elements[0], picture] }));
            var a = AnimationGraphNode.Create(Guid.NewGuid(), "Idle", AnimationNodeKind.Clip) with { ClipId = Clip, Loop = true, Speed = 1 };
            var b = AnimationGraphNode.Create(Guid.NewGuid(), "Output", AnimationNodeKind.Output) with { X = 300 };
            var graph = new AnimationGraphDefinition(AnimationGraphCodec.CurrentVersion, Guid.NewGuid(), "Hero", Rig, Guid.Empty,
                [], [a,b], [new(Guid.NewGuid(), a.Id, "pose", b.Id, "pose")], [], []);
            File.WriteAllBytes(Path.Combine(Root, "Assets/Hero.ncmaanim"), AnimationGraphCodec.Encode(graph));
        }
    }

    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Plugin settings contract failed.");
    }

    private static void Reject(Action action, string code)
    {
        try { action(); }
        catch (InvalidOperationException e) when (e.Message == code) { return; }
        throw new Exception("Expected " + code);
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("presenter requires separate confirmation and leaves scene history alone", () =>
        {
            var f = new Fixture(output);
            byte[] original = File.ReadAllBytes(f.Settings);
            using var owner = new EditorSessionOwner("Plugin settings");
            var scene = owner.Document.CaptureBytes();
            var history = owner.Edit!.State.UndoCount;
            var view = new EditorPresenter(new EditorWorkspace(owner), null, workspaceStyle: true,
                filePicker: kind => kind == Ncma.Platform.LocalFileKind.OpenAuthoringProject ? f.Project : null);
            ulong frame = 1;
            view.Build(frame, 1280, 720);
            void Click(ulong key, ulong group = 87)
            {
                var action = ExtensionEditorTests.Click(view, group, key);
                action.Value = 0;
                view.Apply([action], []);
                view.Build(++frame, 1280, 720);
            }
            Click(11, 24);
            Click(1);
            Click(2);
            Click(17);  // scan
            Click(100); // disable sample
            Click(18);
            Click(20);  // cancel
            Check(original.AsSpan().SequenceEqual(File.ReadAllBytes(f.Settings)));
            Click(18);
            Click(21);
            Check(Encoding.UTF8.GetString(view.Text).Contains("待重启") &&
                File.ReadAllText(f.Settings) == Encoding.UTF8.GetString(original).Replace("true", "false", StringComparison.Ordinal));
            Click(19);
            Check(!original.AsSpan().SequenceEqual(File.ReadAllBytes(f.Settings)));
            Click(21);
            Check(original.AsSpan().SequenceEqual(File.ReadAllBytes(f.Settings)) &&
                history == owner.Edit.State.UndoCount && scene.AsSpan().SequenceEqual(owner.Document.CaptureBytes()));
        });
        yield return ("disk drift invalidates an otherwise matching observation and review", () =>
        {
            var f = new Fixture(output);
            var session = f.Open();
            var evidence = new PluginBuildReceipt(f.ProjectId, session.Revision, "release", Guid.NewGuid(),
                [new("sample", PluginCompilation.Compiled, true, "runtime")]);
            session.ObserveBuild(evidence);
            session.Set("sample", false);
            var approval = session.Prepare();
            File.AppendAllText(f.Script, " ");
            Reject(() => session.ObserveBuild(evidence), "plugin_observation_stale");
            Check(session.Stale && session.Build is null);
            Reject(() => session.Commit(approval), "plugin_review_expired");
        });
        yield return ("four typed reference domains prevent removal", () =>
        {
            var f = new Fixture(output);
            f.References();
            var before = File.ReadAllBytes(f.Settings);
            var session = f.Open();
            Check(session.Domains.Length == 4 && session.Domains.All(d => d.Complete && d.References > 0));
            session.Set("sample", false);
            var uses = session.Draft.Inspect("sample").References;
            foreach (var domain in session.Domains)
                Check(uses.Any(u => u.Kind == domain.Domain && u.Strong));
            Reject(() => session.Prepare(), "plugin_write_blocked");
            Check(File.ReadAllBytes(f.Settings).AsSpan().SequenceEqual(before));
        });
        yield return ("unrecognized script and malformed asset never count as scanned", () =>
        {
            var f = new Fixture(output);
            File.WriteAllText(f.Script, "namespace Example; public sealed class Actor : Ncma.Behaviour { int counter; }");
            File.WriteAllText(Path.Combine(f.Root, "Assets/Hud.ncmaui"), "{}");
            File.WriteAllText(Path.Combine(f.Root, "Assets/Hero.unknown"), "data");
            var session = f.Open();
            Check(session.Issues.Select(i => i.Domain).ToHashSet().SetEquals([UseKind.Script, UseKind.Ui, UseKind.Asset]));
            session.Set("sample", false);
            Reject(() => session.Prepare(), "plugin_write_blocked");
        });
        yield return ("unresolved resource ownership blocks writes", () =>
        {
            var f = new Fixture(output);
            var material = MaterialDefinition.Default(Guid.NewGuid()) with { BaseTexture = f.Image };
            File.WriteAllBytes(Path.Combine(f.Root, "Assets/NoOwner.ncmaterial"), MaterialCodec.Encode(material));
            var session = f.Open();
            Check(session.Issues.Single().Code == "unresolved_asset:" + f.Image.ToString("D"));
            session.Set("sample", false);
            Reject(() => session.Prepare(), "plugin_write_blocked");
        });
        yield return ("review cancellation, exact bytes, restart and one-step undo", () =>
        {
            var f = new Fixture(output);
            byte[] before = File.ReadAllBytes(f.Settings);
            var session = f.Open();
            Check(session.Saved.IsConsistent);
            session.Set("sample", false);
            var expired = session.Prepare();
            session.CancelReview();
            Reject(() => session.Commit(expired), "plugin_review_expired");
            var review = session.Prepare();
            Check(File.ReadAllBytes(f.Settings).AsSpan().SequenceEqual(before));
            var receipt = session.Commit(review);
            Check(session.PendingRestart("sample") && session.CanUndo && !session.Saved.Enabled("sample"));
            Check(File.ReadAllText(f.Settings) == Encoding.UTF8.GetString(before).Replace("true", "false", StringComparison.Ordinal));
            Check(File.ReadAllBytes(Path.Combine(f.Root, "Settings", receipt.BackupName)).AsSpan().SequenceEqual(before));
            Reject(() => session.Commit(review), "plugin_review_expired");
            var undo = session.Prepare(undo: true);
            Check(undo.Undo && undo.Draft.Enabled("sample"));
            session.Commit(undo);
            Check(File.ReadAllBytes(f.Settings).AsSpan().SequenceEqual(before) &&
                !session.CanUndo && !session.PendingRestart("sample"));
        });

        foreach (string changed in new[] { "settings", "profile", "scene", "script", "inventory" })
            yield return ("stale review: " + changed, () =>
            {
                var f = new Fixture(output);
                var session = f.Open();
                session.Set("sample", false);
                var review = session.Prepare();
                string file = changed switch
                {
                    "settings" => f.Settings,
                    "profile" => Path.Combine(f.Root, "Settings/BuildProfiles/Release.ncexport"),
                    "scene" => Path.Combine(f.Root, "Main.ncmascene"),
                    "script" => f.Script,
                    _ => Path.Combine(f.Root, "Assets/New.txt")
                };
                File.AppendAllText(file, " ");
                byte[] before = File.ReadAllBytes(f.Settings);
                Reject(() => session.Commit(review), "plugin_inputs_changed");
                Check(session.Stale && File.ReadAllBytes(f.Settings).AsSpan().SequenceEqual(before));
            });
        yield return ("build evidence does not imply runtime activation", () =>
        {
            var f = new Fixture(output);
            var session = f.Open();
            session.Set("sample", false);
            session.Commit(session.Prepare());
            var evidence = new PluginBuildReceipt(f.ProjectId, session.Revision, "release", Guid.NewGuid(),
                [new("sample", PluginCompilation.Precompiled, true, "shared_unit")]);
            Reject(() => session.ObserveBuild(evidence with { ProjectId = Guid.NewGuid() }), "plugin_observation_stale");
            session.ObserveBuild(evidence);
            Check(session.Runtime is null && session.PendingRestart("sample"));
            session.ObserveRuntime(new(f.ProjectId, session.Revision, "release", Guid.NewGuid(), [new("sample", false, false)]));
            Check(!session.PendingRestart("sample") && session.Build == evidence);
            session.Commit(session.Prepare(undo: true));
            Check(session.Runtime is null && session.Build is null && session.PendingRestart("sample"));
            Reject(() => session.ObserveBuild(evidence), "plugin_observation_stale");
        });
    }
}
