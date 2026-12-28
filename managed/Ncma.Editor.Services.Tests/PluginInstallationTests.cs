using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Editor.Services;
using Ncma.Export;
using Project = LocalPluginTests.Project;

internal static class PluginInstallationTests
{
    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Project plugin installation contract failed.");
    }

    private static void Reject(Action action, string error)
    {
        try { action(); }
        catch (Exception e) when ((e is IOException or InvalidOperationException) && e.Message == error) { return; }
        throw new Exception("Expected " + error);
    }

    private static PluginSettingsSession Verified(Project project, TimeProvider? clock = null)
    {
        var session = PluginCompileTests.Prepare(project, PluginPreparationConfiguration.Release, clock);
        Check(PluginCompileTests.Run(session).Succeeded);
        Reject(() => session.ReviewInstallation(), "plugin_install_validation_required");
        Check(session.ConfirmValidation(session.ReviewValidation()).Succeeded);
        Check(session.InstallationReview is null && session.Installation is null);
        return session;
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("review is local, one-shot, cancellable and expires before any write", () =>
        {
            var project = new Project(output);
            project.Create();
            var clock = new PluginOfflineTests.Clock();
            var session = Verified(project, clock);
            var cancelled = session.ReviewInstallation();
            session.CancelInstallation();
            Reject(() => session.ConfirmInstallation(cancelled), "plugin_install_not_current");
            var plan = session.ReviewInstallation();
            Reject(() => project.Session.ConfirmInstallation(plan), "plugin_install_not_current");
            Reject(() => session.ReviewValidation(), "plugin_validation_compilation_required");
            clock.Seconds += PluginInstallationReview.LifetimeSeconds;
            Check(session.InstallationExpired);
            Reject(() => session.ConfirmInstallation(plan), "plugin_install_expired");
            Reject(() => session.ConfirmInstallation(plan), "plugin_install_not_current");
            Check(!Directory.Exists(plan.OutputDirectory) && session.Validation is { Succeeded: true });
        });
        yield return ("install selected payload only, no activation, no replacement, modified receipt rejected", () =>
        {
            var p = new Project(output);
            p.Create();
            var manifest = JsonNode.Parse(File.ReadAllBytes(p.Manifest))!;
            manifest["modules"]!.AsArray().Add(new JsonObject {
                ["id"] = "combat.editor", ["scope"] = "Editor", ["buildUnit"] = "game.combat.editor",
                ["dependencies"] = new JsonArray("combat.runtime")
            });
            manifest["assetRoots"] = new JsonArray("Assets");
            File.WriteAllText(p.Manifest, manifest.ToJsonString());
            Directory.CreateDirectory(Path.Combine(p.Folder, "Editor"));
            File.WriteAllText(Path.Combine(p.Folder, "Editor/Panel.cs"), "public static class Panel {}");
            Directory.CreateDirectory(Path.Combine(p.Folder, "Assets"));
            File.WriteAllText(Path.Combine(p.Folder, "Assets/Icon.ncmeta"), "{}");
            byte[] project = File.ReadAllBytes(p.FileName), source = File.ReadAllBytes(p.Manifest);
            var session = Verified(p);
            var plan = session.ReviewInstallation();
            Check(plan.Version == "1.0.0" && !Directory.Exists(plan.OutputDirectory));
            Check(plan.Files.Select(f => f.Path).ToHashSet(StringComparer.Ordinal).SetEquals([
                "Combat.ncplugin", "LICENSE.txt", "Assets/Icon.ncmeta", "Runtime/Ncma.Plugin.game.combat.Runtime.dll",
                "Editor/Ncma.Plugin.game.combat.Editor.dll"
            ]));
            var result = session.ConfirmInstallation(plan);
            session.VerifyInstallation(result);
            Reject(() => session.ConfirmInstallation(plan), "plugin_install_not_current");
            Check(project.AsSpan().SequenceEqual(File.ReadAllBytes(p.FileName)) &&
                source.AsSpan().SequenceEqual(File.ReadAllBytes(p.Manifest)) &&
                source.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(p.Root, result.RelativeManifest))) &&
                session.Runtime is null && session.Build is null && !Directory.Exists(Path.Combine(p.Root, "Settings")) &&
                new PluginSettingsSession(p.FileName).Saved.Saved.IsEmpty);
            foreach (var row in plan.Files)
            {
                byte[] copy = File.ReadAllBytes(Path.Combine(plan.OutputDirectory, row.Path));
                Check(row.Bytes == copy.Length && row.Sha256 == Convert.ToHexString(SHA256.HashData(copy)));
            }
            string receipt = Path.Combine(plan.OutputDirectory, "installation.json");
            byte[] bytes = File.ReadAllBytes(receipt);
            using var doc = JsonDocument.Parse(bytes);
            var root = doc.RootElement;
            Check(Convert.ToHexString(SHA256.HashData(bytes)) == result.ReceiptSha256 &&
                root.GetProperty("validation").GetString() == plan.Validation.ReceiptSha256 &&
                !root.GetProperty("loadAuthorized").GetBoolean() && !root.GetProperty("selectionChanged").GetBoolean() &&
                !root.GetProperty("restartAuthorized").GetBoolean());
            File.AppendAllText(receipt, " ");
            Reject(() => session.VerifyInstallation(result), "plugin_install_modified");
            Check(session.Installation is null);
            Reject(() => session.VerifyInstallation(result), "plugin_install_not_current");
            Reject(() => session.ReviewInstallation(), "plugin_install_exists");
        });
        yield return ("a new occupant after review is never overwritten", () =>
        {
            var p = new Project(output);
            p.Create();
            var session = Verified(p);
            var review = session.ReviewInstallation();
            Directory.CreateDirectory(review.OutputDirectory);
            string owner = Path.Combine(review.OutputDirectory, "existing.txt");
            File.WriteAllText(owner, "preserve");
            Reject(() => session.ConfirmInstallation(review), "plugin_install_exists");
            Check(Directory.GetFileSystemEntries(review.OutputDirectory).SequenceEqual([owner]) &&
                File.ReadAllText(owner) == "preserve" && session.Installation is null);
        });
        yield return ("upstream evidence changed after review prevents installation", () =>
        {
            var p = new Project(output);
            p.Create();
            var session = Verified(p);
            var review = session.ReviewInstallation();
            File.AppendAllText(Path.Combine(review.Validation.Plan.OutputDirectory, "validation.json"), " ");
            Reject(() => session.ConfirmInstallation(review), "plugin_validation_modified");
            Check(session.Validation is null && session.InstallationReview is null && session.Installation is null &&
                !Directory.Exists(review.OutputDirectory));
        });
    }
}
