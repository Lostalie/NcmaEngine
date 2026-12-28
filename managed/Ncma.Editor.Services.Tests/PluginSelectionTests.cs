using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Editor.Services;
using Project = LocalPluginTests.Project;
using Config = Ncma.Editor.Services.PluginPreparationConfiguration;

internal static partial class PluginSelectionTests
{
    private static void Check(bool value)
    {
        if (!value) throw new Exception("Plugin project selection contract failed.");
    }

    private static void Reject(Action action, string error)
    {
        try { action(); }
        catch (Exception e) when ((e is IOException or InvalidOperationException) && e.Message == error) { return; }
        throw new Exception("Expected " + error);
    }

    private static PluginSettingsSession Installed(Project project, PluginOfflineTests.Clock clock, Config configuration = Config.Release)
    {
        // These cases populate settings after creating the base project. The
        // initial session remains stale; review the template against the final files.
        var setup = new PluginSettingsSession(project.FileName);
        var template = setup.ReviewCombatTemplate();
        LocalPluginTests.Read(setup, template);
        setup.ConfirmLocal(template);
        var session = PluginCompileTests.Prepare(project, configuration, clock);
        Check(PluginCompileTests.Run(session).Succeeded);
        Check(session.ConfirmValidation(session.ReviewValidation()).Succeeded);
        session.ConfirmInstallation(session.ReviewInstallation());
        return session;
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("installed Combat library matches the live restart and executes on a fixed step", () => ActivateCombat(output));
        yield return ("first selection is explicitly disabled, backs up the project and can be enabled separately", () =>
        {
            var p = new Project(output);
            Directory.CreateDirectory(Path.Combine(p.Root, "Settings/BuildProfiles"));
            File.WriteAllText(Path.Combine(p.Root, "Settings/BuildProfiles/Game.ncexport"),
                """{"schemaVersion":1,"profileId":"game"}""");
            byte[] project = File.ReadAllBytes(p.FileName);
            var clock = new PluginOfflineTests.Clock();
            var s = Installed(p, clock);
            var review = s.ReviewSelection();
            Check(review.FirstSelection && !File.Exists(Path.Combine(p.Root, "Settings/Plugins.json")));
            Reject(() => p.Session.ConfirmSelection(review), "plugin_selection_not_current");
            clock.Seconds += PluginSelectionReview.LifetimeSeconds;
            Reject(() => s.ConfirmSelection(review), "plugin_selection_expired");
            Check(File.ReadAllBytes(p.FileName).AsSpan().SequenceEqual(project));
            review = s.ReviewSelection();
            var selection = s.ConfirmSelection(review);
            Reject(() => s.ConfirmSelection(review), "plugin_selection_not_current");
            Check(File.ReadAllBytes(Path.Combine(p.Root, selection.BackupFile)).AsSpan().SequenceEqual(project) &&
                s.Revision == review.ProposedRevision && !s.Saved.Enabled("game.combat") &&
                !new PluginSettingsSession(p.FileName).Saved.Enabled("game.combat") && s.Runtime is null);
            s.Set("game.combat", true);
            s.Commit(s.Prepare());
            var restart = s.ReviewRestart("game");
            Check(restart.Libraries is [{ PluginId: "game.combat" }] && s.PendingRestart("game.combat"));
            clock.Seconds += PluginRestartReview.LifetimeSeconds;
            Reject(() => s.ConfirmRestart(restart), "plugin_restart_expired");
            restart = s.ReviewRestart("game");
            File.AppendAllText(Path.Combine(review.Installation.Plan.OutputDirectory, "installation.json"), " ");
            Reject(() => s.ConfirmRestart(restart), "plugin_install_modified");
            Check(s.Runtime is null && s.PendingRestart("game.combat"));
        });
        yield return ("append keeps settings format, providers and existing choices", () =>
        {
            var p = new Project(output);
            var doc = JsonNode.Parse(File.ReadAllBytes(p.FileName))!;
            doc["pluginSettings"] = "Settings/Plugins.json";
            File.WriteAllText(p.FileName, doc.ToJsonString());
            Directory.CreateDirectory(Path.Combine(p.Root, "Settings"));
            Directory.CreateDirectory(Path.Combine(p.Root, "Plugins/Base"));
            File.WriteAllText(Path.Combine(p.Root, "Plugins/Base/Base.ncplugin"), """
                {"schemaVersion":2,"id":"base","displayName":"Base","version":"1.0.0","minimumHostApi":"1.0.0",
                 "modules":[{"id":"base","scope":"Runtime","buildUnit":"base"}],"provides":["base.feature"],
                 "platforms":["Windows"],"license":"Test"}
                """);
            string settings = Path.Combine(p.Root, "Settings/Plugins.json");
            const string old = """
                { "schemaVersion":2, "plugins": [{"id":"base","version":"1.0.0","enabled":true,"manifest":"Plugins/Base/Base.ncplugin"}],
                  "providers":[{"capability":"base.feature","plugin":"base"}] }
                """;
            File.WriteAllText(settings, old);
            var s = Installed(p, new());
            var cancelled = s.ReviewSelection();
            s.CancelSelection();
            Reject(() => s.ConfirmSelection(cancelled), "plugin_selection_not_current");
            Check(File.ReadAllText(settings) == old);
            var receipt = s.ConfirmSelection(s.ReviewSelection());
            string written = File.ReadAllText(settings);
            int split = old.IndexOf(']');
            Check(written.StartsWith(old[..split] + ",", StringComparison.Ordinal) &&
                written.EndsWith(old[split..], StringComparison.Ordinal) &&
                File.ReadAllText(Path.Combine(p.Root, receipt.BackupFile)) == old &&
                s.Saved.Enabled("base") && !s.Saved.Enabled("game.combat"));
        });
        yield return ("unreferenced settings arriving after approval are not adopted or overwritten", () =>
        {
            var p = new Project(output);
            var s = Installed(p, new());
            var review = s.ReviewSelection();
            Directory.CreateDirectory(Path.Combine(p.Root, "Settings"));
            string occupied = Path.Combine(p.Root, "Settings/Plugins.json");
            File.WriteAllText(occupied, "preserve");
            Reject(() => s.ConfirmSelection(review), "plugin_selection_occupied");
            Check(File.ReadAllText(occupied) == "preserve" && s.LastSelection is null);
        });
    }
}
