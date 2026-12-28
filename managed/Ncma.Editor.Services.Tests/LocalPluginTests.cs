using System.Text;
using System.Text.Json;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Platform;
using Ncma.Scene;

internal static class LocalPluginTests
{
    internal sealed class Project
    {
        internal readonly string Root;
        internal string FileName => Path.Combine(Root, "Game.ncmaproject");
        internal string Folder => Path.Combine(Root, "Plugins", "Combat");
        internal string Manifest => Path.Combine(Folder, "Combat.ncplugin");
        internal string Runtime => Path.Combine(Folder, "Runtime", "Damage.cs");
        internal PluginSettingsSession Session { get; }

        internal Project(string output)
        {
            Root = Path.Combine(output, "local-plugin", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(Root, "Scripts"));
            File.WriteAllBytes(Path.Combine(Root, "Main.ncmascene"), new SceneDocument().CaptureBytes());
            File.WriteAllBytes(FileName, JsonSerializer.SerializeToUtf8Bytes(new {
                schemaVersion = 2, projectId = Guid.NewGuid(), name = "Game", startupScene = "Main.ncmascene"
            }));
            Session = new(FileName);
        }

        internal void Create()
        {
            var template = Session.ReviewCombatTemplate();
            Read(Session, template);
            Session.ConfirmLocal(template);
        }
    }

    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Local plugin authoring assertion failed");
    }

    private static void Reject(Action action, string error)
    {
        try { action(); }
        catch (InvalidOperationException e) when (e.Message == error) { return; }
        throw new Exception("Expected " + error);
    }

    internal static void Read(PluginSettingsSession session, LocalPluginReview review)
    {
        for (int i = 0; i < review.Pages.Length; ++i) session.MarkRead(review, i);
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("template on an empty project is exclusive, reviewed and never enables itself", () =>
        {
            var p = new Project(output);
            var session = p.Session;
            byte[] before = File.ReadAllBytes(p.FileName);
            var preview = session.ReviewCombatTemplate();
            Check(preview.IsTemplate && !Directory.Exists(p.Folder));
            Reject(() => session.MarkRead(preview, 1), "plugin_source_page");
            Reject(() => session.ConfirmLocal(preview), "plugin_source_expired");
            Read(session, preview);
            session.CancelReview();
            Reject(() => session.ConfirmLocal(preview), "plugin_source_expired");
            Check(!Directory.Exists(p.Folder));
            p.Create();
            Check(session.ReviewedSource is null && session.Saved.Saved.IsEmpty && !Directory.Exists(Path.Combine(p.Root, "Settings")));
            Check(before.AsSpan().SequenceEqual(File.ReadAllBytes(p.FileName)));
            foreach (var file in preview.Paths)
                Check(preview.Copy(file).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(p.Folder, file))));
            Reject(() => session.ReviewCombatTemplate(), "plugin_template_exists");
        });
        yield return ("template refuses a new occupant even after final page", () =>
        {
            var p = new Project(output);
            var session = p.Session;
            var preview = session.ReviewCombatTemplate();
            Read(session, preview);
            Directory.CreateDirectory(p.Folder);
            File.WriteAllText(p.Manifest, "keep");
            Reject(() => session.ConfirmLocal(preview), "plugin_template_exists");
            Check(File.ReadAllText(p.Manifest) == "keep" && !File.Exists(p.Runtime) && session.LocalReview is null);
        });
        yield return ("retained source is immutable, escaped, project bound and single use", () =>
        {
            var p = new Project(output);
            p.Create();
            File.AppendAllText(p.Runtime, "\n// ## non-ASCII \u202e");
            var session = p.Session;
            var preview = session.ReviewLocal(p.Manifest);
            byte[] original = File.ReadAllBytes(p.Runtime);
            var encoded = string.Concat(preview.Pages.Where(x => x.File == "Runtime/Damage.cs").Select(x => x.Text));
            Check(!encoded.Contains("##") && !encoded.Contains('\u202e') &&
                JsonSerializer.Deserialize<string>(encoded) == Encoding.UTF8.GetString(original));
            Read(session, preview);
            session.ConfirmLocal(preview);
            var capture = session.ReviewedSource!;
            Check(capture.ProjectId == session.Saved.ProjectId && capture.Digest == preview.Digest &&
                capture.Revision == session.Revision && capture.Files.Length == 4);
            Reject(() => session.ConfirmLocal(preview), "plugin_source_expired");
            File.AppendAllText(p.Runtime, "\n// edited");
            capture.CopyFile("Runtime/Damage.cs")[0] ^= 1;
            Check(capture.CopyFile("Runtime/Damage.cs").AsSpan().SequenceEqual(original));
            session.Reset();
            Check(session.ReviewedSource is null);
        });
        foreach (string change in new[] { "bytes", "identity", "extra", "project", "license" })
            yield return ("reject source changed after review: " + change, () =>
            {
                var p = new Project(output);
                p.Create();
                var session = p.Session;
                var preview = session.ReviewLocal(p.Manifest);
                Read(session, preview);
                switch (change)
                {
                    case "bytes": File.AppendAllText(p.Runtime, "\n// changed"); break;
                    case "identity":
                        string old = Path.Combine(p.Root, "Retained.cs");
                        File.Move(p.Runtime, old);
                        File.Copy(old, p.Runtime);
                        break;
                    case "extra": File.WriteAllText(Path.Combine(p.Folder, "Runtime/Extra.cs"), "// added"); break;
                    case "project": File.AppendAllText(p.FileName, " "); break;
                    case "license": File.AppendAllText(Path.Combine(p.Folder, "LICENSE.txt"), " "); break;
                }
                Reject(() => session.ConfirmLocal(preview), change == "project" ? "plugin_inputs_changed" : "plugin_source_changed");
                Check(session.LocalReview is null && session.ReviewedSource is null);
            });
        foreach (string leaf in new[] { "Combat.csproj", "Tool.dll", "Prepare.ps1", "NuGet.config" })
            yield return ("unlisted input is not a build instruction: " + leaf, () =>
            {
                var p = new Project(output);
                p.Create();
                File.WriteAllText(Path.Combine(p.Folder, leaf), "not a build input");
                Reject(() => p.Session.ReviewLocal(p.Manifest), "plugin_local_unexpected_file");
                Check(p.Session.LocalReview is null && p.Session.ReviewedSource is null);
            });
        yield return ("project picker to template to local review, no settings or scene edits", () =>
        {
            var p = new Project(output);
            using var owner = new EditorSessionOwner("Local plugin");
            var state = owner.Document.CaptureBytes();
            var view = new EditorPresenter(new EditorWorkspace(owner), null, workspaceStyle: true,
                filePicker: kind => kind switch {
                    LocalFileKind.OpenAuthoringProject => p.FileName,
                    LocalFileKind.OpenPluginManifest => p.Manifest,
                    _ => throw new Exception("Unexpected dialog")
                });
            ulong frame = 1;
            view.Build(frame, 1280, 720);
            void Click(ulong key, ulong group = 87)
            {
                var action = ExtensionEditorTests.Click(view, group, key);
                view.Apply([action], []);
                view.Build(++frame, 1280, 720);
            }
            void Confirm()
            {
                Click(29); // not enabled yet
                for (int i = 0; i < 24 && view.Items.ToArray().Any(x => x.WidgetHigh == 87 && x.WidgetLow == 27 && x.Enabled != 0); ++i)
                    Click(27);
                Click(29);
            }
            Click(11, 24);
            Click(1);
            Click(2);
            Click(23);
            Check(!File.Exists(p.Manifest));
            Confirm();
            Check(File.Exists(p.Manifest));
            Click(24);
            Confirm();
            Check(Encoding.UTF8.GetString(view.Text).Contains("已捕获 4 个文件"));
            Click(4);
            Check(view.SceneHudInputAllowed && state.AsSpan().SequenceEqual(owner.Document.CaptureBytes()) &&
                !Directory.Exists(Path.Combine(p.Root, "Settings")));
        });
    }
}
