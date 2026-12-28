using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scripting;
using Config = Ncma.Editor.Services.PluginPreparationConfiguration;

internal static partial class PluginSelectionTests
{
    private delegate void ApplyDamage(Span<int> health, ReadOnlySpan<int> hits);

    private sealed class CombatLifetime : IManagedExtension
    {
        public ExtensionAccess? Access { get; private set; }
        public bool Closed { get; private set; }
        public void Start(ExtensionAccess access) => Access = access;
        public void Dispose() => Closed = true;
    }

    // Trusted fixture only: never discover assemblies from project manifests. Only the
    // editor's own template from this invocation may be bound in this test process.
    private static void ActivateCombat(string output)
    {
#if DEBUG
        const Config configuration = Config.Debug;
#else
        const Config configuration = Config.Release;
#endif
        const string plugin = "game.combat", unit = "game.combat.runtime";
        const string file = "Ncma.Plugin.game.combat.Runtime.dll";
        var project = new LocalPluginTests.Project(output);
        var profiles = Directory.CreateDirectory(Path.Combine(project.Root, "Settings", "BuildProfiles"));
        File.WriteAllBytes(Path.Combine(profiles.FullName, "Game.ncexport"), JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 2, profileId = "game", purpose = "Development", configuration = configuration.ToString()
        }));
        var settings = Installed(project, new(), configuration);
        var selection = settings.ReviewSelection();
        var install = selection.Installation.Plan;
        var preparation = install.Validation.Plan.Compilation.Plan.Preparation.Plan;
        var expected = CombatPluginTemplate.Files();
        foreach (var item in preparation.Inputs.Where(x => x.Path.StartsWith("source/", StringComparison.Ordinal)))
        {
            Check(expected.Remove(item.Path["source/".Length..], out var source) &&
                item.Sha256 == Convert.ToHexString(SHA256.HashData(source)));
        }
        Check(expected.Count == 0 && preparation.Configuration == configuration && install.PluginId == plugin);
        settings.ConfirmSelection(selection);
        Check(!settings.Saved.Enabled(plugin) && settings.Runtime is null);
        settings.Set(plugin, true);
        settings.Commit(settings.Prepare());

        using var scripts = new ScriptCatalogService();
        var lifetime = new CombatLifetime();
        int factories = 0;
        PluginRestartRequest Request() => settings.ConfirmRestart(settings.ReviewRestart("game"));
        RuntimePluginSession Prepare(RuntimeBuildGraph graph, RuntimeUnitBinding binding)
        {
            Check(graph.Units is [{ Id: unit }]);
            var descriptor = graph.Resolution.Plan.StartupOrder.Single();
            Check(descriptor.Id == plugin);
            var target = new RuntimeTarget(RuntimeCore.Minimal, [binding], scripts, new([], [], [], []),
                [new(descriptor, context => { ++factories; context.Attach(lifetime); })]);
            return graph.Prepare(target, CompositionRegistry.Build(), scripts);
        }

        var rejected = new RuntimeBuildGraph(Request());
        using (var wrong = Prepare(rejected, new(unit, null) { Implementation = typeof(PluginSelectionTests).Assembly }))
        {
            try { wrong.Start(); throw new Exception("Wrong implementation accepted."); }
            catch (PluginConflict ex) when (ex.Code == "restart_library_identity" && ex.Chain.SequenceEqual([plugin, unit])) { }
            Check(factories == 0 && settings.Runtime is null && settings.PendingRestart(plugin));
        }

        var request = Request();
        var library = request.Libraries.Single();
        var artifact = install.Files.Single(f => f.Path == "Runtime/" + file);
        Check(library.PluginId == plugin && library.BuildUnit == unit && library.File == file &&
            library.Sha256 == artifact.Sha256 && library.Mvid != Guid.Empty);
        string path = Path.Combine(install.OutputDirectory, "Runtime", file);
        using var pins = new WorkflowPhysicalPins();
        pins.File(path, artifact.Sha256, artifact.Bytes);
        var host = new AssemblyLoadContext("M9 Combat fixture");
        var image = host.LoadFromAssemblyPath(path);
        Check(image.Location == path && image.ManifestModule.ModuleVersionId == library.Mvid);
        var apply = image.GetType("Game.Combat.Damage", throwOnError: true)!
            .GetMethod("Apply", BindingFlags.Public | BindingFlags.Static)!.CreateDelegate<ApplyDamage>();

        int[] health = [20, 4, 7], hits = [3, 8, -2];
        var task = new ScheduleTask("combat", 0, ScheduleAffinity.OwnerThread, [], [], []);
        var bound = new RuntimeUnitBinding(unit, null)
        {
            Implementation = image, Jobs = [new(task, _ => apply(health, hits))]
        };
        var graph = new RuntimeBuildGraph(request);
        using var live = Prepare(graph, bound);
        live.Start();
        var proof = live.CaptureActivation();
        settings.ObserveActivation(proof);
        Check(factories == 1 && lifetime.Access?.ExtensionId == plugin && !lifetime.Closed &&
            proof.IsRunning && proof.Request == request && settings.Runtime?.SessionId == proof.SessionId &&
            proof.Rows is [{ Id: plugin, Active: true, TypesRegistered: false }] && !settings.PendingRestart(plugin));
        lifetime.Access!.RequireActive();
        Check(live.AdvanceFixedStep() is { State: PlayState.Running, Tick: 1 } && health.SequenceEqual([17, 0, 7]));
        live.Dispose();
        Check(lifetime.Closed && !proof.IsRunning && settings.Runtime is null);
        Reject(() => settings.ObserveActivation(proof), "plugin_activation_not_current");
        using var replay = Prepare(graph, bound);
        Reject(replay.Start, "plugin_restart_consumed");
        Check(factories == 1);
        Console.WriteLine($"  Combat {configuration} project={request.ProjectId:N} session={proof.SessionId:N} " +
            $"MVID={library.Mvid:N} SHA256={library.Sha256} rejected=wrong-binding tick=1 health=17/0/7 closed replay-denied");
    }
}
