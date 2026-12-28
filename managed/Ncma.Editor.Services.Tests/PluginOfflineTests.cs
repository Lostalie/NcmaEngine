using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Editor.App;
using Ncma.Editor.Services;
using Ncma.Platform;
using Project = LocalPluginTests.Project;
using Config = Ncma.Editor.Services.PluginPreparationConfiguration;

internal static class PluginOfflineTests
{
    internal sealed class Clock : TimeProvider
    {
        internal long Seconds;
        public override long TimestampFrequency => 1;
        public override long GetTimestamp() => Seconds;
    }

    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Plugin offline preparation contract failed.");
    }

    private static void Reject(Action action, string code)
    {
        try { action(); }
        catch (InvalidOperationException e) when (e.Message == code) { return; }
        throw new Exception("Expected " + code);
    }

    internal static PluginSettingsSession Capture(Project project, TimeProvider? time = null)
    {
        var session = new PluginSettingsSession(project.FileName, time ?? TimeProvider.System);
        var preview = session.ReviewLocal(project.Manifest);
        LocalPluginTests.Read(session, preview);
        session.ConfirmLocal(preview);
        return session;
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("no preparation without source or with unknown configuration", () =>
        {
            var project = new Project(output);
            Reject(() => project.Session.ReviewPreparation(Config.Debug), "plugin_capture_required");
            Reject(() => project.Session.ReviewPreparation((Config)123), "plugin_preparation_blocked");
            Check(!Directory.Exists(Path.Combine(project.Root, "out")));
        });
        yield return ("cancellation, expiry and foreign sessions do not create output", () =>
        {
            var project = new Project(output);
            project.Create();
            var time = new Clock();
            var session = Capture(project, time);
            var cancelled = session.ReviewPreparation(Config.Debug);
            session.CancelPreparation();
            Reject(() => session.ConfirmPreparation(cancelled), "plugin_preparation_not_current");
            var plan = session.ReviewPreparation(Config.Release);
            var foreign = Capture(project);
            Reject(() => foreign.ConfirmPreparation(plan), "plugin_preparation_not_current");
            Check(plan.Fingerprint != cancelled.Fingerprint && !session.PreparationExpired);
            time.Seconds += PluginPreparationReview.LifetimeSeconds;
            Check(session.PreparationExpired);
            Reject(() => session.ConfirmPreparation(plan), "plugin_preparation_expired");
            Reject(() => session.ConfirmPreparation(plan), "plugin_preparation_not_current");
            Check(!Directory.Exists(Path.Combine(project.Root, "out")));
        });
        yield return ("source edit after proposal invalidates capture", () =>
        {
            var project = new Project(output);
            project.Create();
            var session = Capture(project);
            var plan = session.ReviewPreparation(Config.Debug);
            File.AppendAllText(project.Runtime, "\n// drift");
            Reject(() => session.ConfirmPreparation(plan), "plugin_source_changed");
            Check(session.Prepared is null && session.ReviewedSource is null && !Directory.Exists(plan.OutputDirectory));
        });
        yield return ("output collision preserves occupant and consumes the request", () =>
        {
            var project = new Project(output);
            project.Create();
            var session = Capture(project);
            var plan = session.ReviewPreparation(Config.Debug);
            Directory.CreateDirectory(plan.OutputDirectory);
            string sentinel = Path.Combine(plan.OutputDirectory, "retained.txt");
            File.WriteAllText(sentinel, "preserve");
            Reject(() => session.ConfirmPreparation(plan), "plugin_output_collision");
            Reject(() => session.ConfirmPreparation(plan), "plugin_preparation_not_current");
            Check(File.ReadAllText(sentinel) == "preserve" && Directory.GetFileSystemEntries(plan.OutputDirectory).Length == 1);
        });
        yield return ("unknown cross-plugin requirements are never treated as resolved", () =>
        {
            var project = new Project(output);
            project.Create();
            var doc = JsonNode.Parse(File.ReadAllBytes(project.Manifest))!.AsObject();
            doc["requires"] = new JsonArray("another.service");
            File.WriteAllText(project.Manifest, doc.ToJsonString());
            var session = Capture(project);
            Reject(() => session.ReviewPreparation(Config.Debug), "plugin_external_dependencies_unsupported");
            Check(session.PreparationReview is null && !Directory.Exists(Path.Combine(project.Root, "out")));
        });
        yield return ("incomplete and redirected framework inventory refused", () =>
        {
            const string Header = "<FileList TargetFrameworkIdentifier=\".NETCoreApp\" TargetFrameworkVersion=\"8.0\" FrameworkName=\"Microsoft.NETCore.App\">";
            const string Row = "<File Type=\"Managed\" Path=\"ref/net8.0/System.Runtime.dll\" AssemblyName=\"System.Runtime\" AssemblyVersion=\"8.0.0.0\"/>";
            static byte[] Xml(string rows) => Encoding.UTF8.GetBytes(Header + rows + "</FileList>");
            Reject(() => PluginOfflinePack.ReferenceList(Xml(Row)), "plugin_pack_incomplete");
            Reject(() => PluginOfflinePack.ReferenceList(Xml(Row + Row)), "plugin_pack_entry");
            Reject(() => PluginOfflinePack.ReferenceList(Xml(Row.Replace("ref/net8.0/", "../"))), "plugin_pack_entry");
        });
        foreach (Config config in Enum.GetValues<Config>())
            yield return ("real local pack, exact receipt, currentness and replay: " + config, () =>
            {
                var project = new Project(output);
                project.Create();
                byte[] original = File.ReadAllBytes(project.FileName);
                var session = Capture(project);
                var capture = session.ReviewedSource!;
                var plan = session.ReviewPreparation(config);
                Check(!Directory.Exists(plan.OutputDirectory) && plan.CaptureId == capture.CaptureId &&
                    plan.ReferenceCount > 0 && plan.Configuration == config && plan.Inputs.Length == plan.ReferenceCount + capture.Files.Length);
                var result = session.ConfirmPreparation(plan);
                Reject(() => session.ConfirmPreparation(plan), "plugin_preparation_not_current");
                string receiptFile = Path.Combine(plan.OutputDirectory, "preparation.json");
                var bytes = File.ReadAllBytes(receiptFile);
                Check(Convert.ToHexString(SHA256.HashData(bytes)) == result.ReceiptSha256);
                using var doc = JsonDocument.Parse(bytes);
                var body = doc.RootElement;
                Check(body.GetProperty("planSha256").GetString() == plan.Fingerprint &&
                    body.GetProperty("captureSha256").GetString() == capture.Digest &&
                    body.GetProperty("configuration").GetString() == config.ToString() &&
                    !body.GetProperty("networkAuthorized").GetBoolean() && !body.GetProperty("buildAuthorized").GetBoolean() &&
                    !body.GetProperty("installAuthorized").GetBoolean());
                foreach (string file in capture.Files)
                    Check(File.ReadAllBytes(Path.Combine(plan.OutputDirectory, "source", file)).AsSpan().SequenceEqual(capture.CopyFile(file)));
                Check(File.ReadAllBytes(project.FileName).AsSpan().SequenceEqual(original) &&
                    !Directory.Exists(Path.Combine(project.Root, "Settings")));
                session.VerifyPreparation(result);
                if (config == Config.Debug)
                {
                    File.WriteAllText(Path.Combine(plan.OutputDirectory, "extra.txt"), "unexpected");
                    Reject(() => session.VerifyPreparation(result), "plugin_output_extra");
                }
                else
                {
                    bytes[0] ^= 1;
                    File.WriteAllBytes(receiptFile, bytes);
                    Reject(() => session.VerifyPreparation(result), "plugin_output_modified");
                }
                Check(session.Prepared is null);
                Reject(() => session.VerifyPreparation(result), "plugin_preparation_not_current");
            });
        yield return ("modal capture, independent approval, cancel and recheck through the presenter", () =>
        {
            var project = new Project(output);
            project.Create();
            using var owner = new EditorSessionOwner("Offline preparation");
            var scene = owner.Document.CaptureBytes();
            var view = new EditorPresenter(new EditorWorkspace(owner), null, workspaceStyle: true,
                filePicker: kind => kind switch {
                    LocalFileKind.OpenAuthoringProject => project.FileName,
                    LocalFileKind.OpenPluginManifest => project.Manifest,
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
            string Labels() => Encoding.UTF8.GetString(view.Text);
            Click(11, 24);
            Click(1);
            Click(2);
            Click(24);
            for (int i = 0; i < 24 && view.Items.ToArray().Any(x => x.WidgetHigh == 87 && x.WidgetLow == 27 && x.Enabled != 0); ++i)
                Click(27);
            Click(29);
            Click(31);
            Check(Labels().Contains("仅批准离线准备") && Labels().Contains("Debug"));
            Click(34);
            Click(35);
            Check(!Directory.Exists(Path.Combine(project.Root, "out")));
            Click(32);
            Check(Labels().Contains("Release"));
            Click(36);
            Check(Labels().Contains("回执 SHA-256") && !Labels().Contains("仅批准离线准备"));
            Click(37);
            Check(Labels().Contains("已复核来源"));
            Click(4);
            Check(view.SceneHudInputAllowed && scene.AsSpan().SequenceEqual(owner.Document.CaptureBytes()));
        });
    }
}
