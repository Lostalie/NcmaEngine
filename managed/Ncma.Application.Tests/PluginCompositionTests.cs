using Ncma.Export;
using Ncma.Extensions;
using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scripting;

internal static partial class PluginAnalysisTests
{
    private sealed class Probe(string id, List<string> log) : IManagedExtension
    {
        internal bool FailStart, FailClose;
        public ExtensionAccess? Access;
        public void Start(ExtensionAccess access)
        {
            Access = access;
            Blocked(access.RequireActive);
            log.Add("start:" + id);
            if (FailStart) throw new InvalidOperationException("start probe");
        }
        public void Dispose()
        {
            if (Access is not null) Blocked(Access.RequireActive);
            log.Add("stop:" + id);
            if (FailClose) throw new InvalidOperationException("close probe");
        }
    }

    private static void Blocked(Action action)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new Exception("Expected inactive/revoked access.");
    }

    private static void Conflict(string code, Action action)
    {
        try { action(); }
        catch (PluginConflict e) when (e.Code == code) { return; }
        throw new Exception("Expected runtime conflict: " + code);
    }

    private static RuntimeBuildGraph Graph(Fixture f)
    {
        var p = AuthoringProject.Load(f.Project);
        return new(new PluginAnalysis(p, Host, null, new DomainScan(p, UseKind.Ui, true, []),
            new DomainScan(p, UseKind.Animation, true, []), new DomainScan(p, UseKind.Asset, true, []),
            new DomainScan(p, UseKind.Script, true, [])), "game");
    }

    private static RuntimeTarget Target(RuntimeBuildGraph graph, ScriptCatalogService scripts, List<string> log,
        Func<string, Probe>? factory = null) => new(RuntimeCore.Minimal,
        [.. graph.Units.Select(u => new RuntimeUnitBinding(u.Id, null))], scripts, new([], [], [], []),
        [.. graph.Resolution.Plan.StartupOrder.Select(d => new ExtensionRegistration(d, c =>
        {
            log.Add("factory:" + d.Id);
            c.Attach(factory?.Invoke(d.Id) ?? new Probe(d.Id, log));
        }))]);

    public static void RegisterComposition(CaseHarness harness, string root, string sampleAssembly)
    {
        void Case(string name, Action<Fixture, ScriptCatalogService, List<string>> action) =>
            harness.Case("M9 composition " + name, () =>
            {
                var f = new Fixture(root);
                f.Prepare(new Spec("combat", Dependency: "base"), new Spec("base"));
                using var scripts = new ScriptCatalogService();
                action(f, scripts, []);
            });

        static Ncma.Editor.Services.PluginSettingsSession Review(Fixture f)
        {
            f.Write("Game.ncmaproject", new { schemaVersion = 2, projectId = ProjectId, name = "Arena",
                startupScene = "Arena.ncmascene", pluginSettings = "Settings/Plugins.json" });
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(f.Project)!, "Scripts/Main.cs"), "");
            var settings = new Ncma.Editor.Services.PluginSettingsSession(f.Project);
            settings.Scan();
            return settings;
        }

        Case("one restart authorizes one actual group; close invalidates evidence", (f, scripts, log) =>
        {
            var settings = Review(f);
            var request = settings.ConfirmRestart(settings.ReviewRestart("game"));
            var graph = new RuntimeBuildGraph(request);
            using var session = graph.Prepare(Target(graph, scripts, log), CompositionRegistry.Build(), scripts);
            Blocked(() => session.CaptureActivation());
            session.Start();
            var proof = session.CaptureActivation();
            settings.ObserveActivation(proof);
            Check(proof.IsRunning && settings.Runtime!.Rows.Length == 2 &&
                settings.Runtime.Rows.All(row => row.Active && !row.TypesRegistered));
            Blocked(() => settings.ObserveActivation(proof));
            session.Dispose();
            Check(!proof.IsRunning && settings.Runtime is null);
            using var replay = graph.Prepare(Target(graph, scripts, log), CompositionRegistry.Build(), scripts);
            Blocked(replay.Start);
            Check(log.Count(item => item.StartsWith("start:", StringComparison.Ordinal)) == 2);
        });

        Case("edited source blocks restart before the first factory", (f, scripts, log) =>
        {
            var settings = Review(f);
            var graph = new RuntimeBuildGraph(settings.ConfirmRestart(settings.ReviewRestart("game")));
            using var session = graph.Prepare(Target(graph, scripts, log), CompositionRegistry.Build(), scripts);
            File.AppendAllText(Path.Combine(Path.GetDirectoryName(f.Project)!, "Scripts/Main.cs"), " ");
            Blocked(session.Start);
            Check(log.Count == 0 && settings.Stale && settings.Runtime is null);
        });

        Case("activation is not a task edge", (f, scripts, log) =>
        {
            var graph = Graph(f);
            Check(graph.Units.All(u => u.Dependencies.IsEmpty));
            ScheduleTask Task(string id) => new(id, 0, ScheduleAffinity.OwnerThread, [], [], []);
            var target = Target(graph, scripts, log) with
            {
                Units = [
                    new("combat", null) { Jobs = [new(Task("combat"), _ => log.Add("step:combat"))] },
                    new("base", null) { Jobs = [new(Task("base"), _ => log.Add("step:base"))] }
                ]
            };
            var s = graph.Prepare(target, CompositionRegistry.Build(), scripts);
            Check(log.Count == 0 && s.Schedule.EdgeCount == 0 && s.Scenes.Single().File == "Arena.ncmascene");
            s.Start();
            Blocked(scripts.Clear);
            var frame = s.AdvanceFixedStep();
            Check(frame.Tick == 1 && frame.State == PlayState.Running);
            s.Dispose();
            Blocked(s.Start);
            scripts.Clear();
            Check(log.SequenceEqual(["factory:base", "start:base", "factory:combat", "start:combat",
                "step:base", "step:combat", "stop:combat", "stop:base"]));
        });

        Case("rollback failure keeps dependencies until explicit retry", (f, scripts, log) =>
        {
            var graph = Graph(f);
            var combat = new Probe("combat", log) { FailStart = true, FailClose = true };
            var target = Target(graph, scripts, log, id => id == "combat" ? combat : new Probe(id, log));
            var s = graph.Prepare(target, CompositionRegistry.Build(), scripts);
            try { s.Start(); throw new Exception("Expected rollback failure."); }
            catch (AggregateException) { }
            Check(s.Extensions is { OuterRetained: true, CloseRetryRequired: true, RetainedServices: 2,
                RetainedExtensionId: "combat" });
            Blocked(s.Dispose);
            Blocked(scripts.Clear);
            Blocked(combat.Access!.RequireActive);
            Check(log.Count(x => x == "stop:combat") == 1 && !log.Contains("stop:base"));
            combat.FailClose = false;
            s.RetryClose();
            scripts.Clear();
            Check(s.Extensions is { OuterRetained: false, RetainedServices: 0, CloseRetryRequired: false });
            Check(log.TakeLast(2).SequenceEqual(["stop:combat", "stop:base"]));
            Blocked(s.RetryClose);
        });
        Case("ordinary close revokes before callbacks", (f, scripts, log) =>
        {
            var graph = Graph(f);
            var combat = new Probe("combat", log) { FailClose = true };
            var s = graph.Prepare(Target(graph, scripts, log, id => id == "combat" ? combat : new Probe(id, log)),
                CompositionRegistry.Build(), scripts);
            s.Start();
            combat.Access!.RequireActive();
            try { s.Dispose(); throw new Exception("Expected close failure."); }
            catch (AggregateException) { }
            Blocked(combat.Access.RequireActive);
            Blocked(() => s.AdvanceFixedStep());
            Check(s.State == RuntimeSessionState.ClosePending && !log.Contains("stop:base"));
            combat.FailClose = false;
            s.RetryClose();
            Check(s.State == RuntimeSessionState.Closed);
        });
        Case("scan gaps and stale scene", (f, scripts, log) =>
        {
            var incomplete = new RuntimeBuildGraph(new(AuthoringProject.Load(f.Project), Host), "game");
            Conflict("runtime_scan_incomplete", () => incomplete.Prepare(Target(incomplete, scripts, log),
                CompositionRegistry.Build(), scripts));
            var graph = Graph(f);
            f.Write("Arena.ncmascene", new { version = 1, name = "Other", objects = Array.Empty<object>() });
            try
            {
                graph.Prepare(Target(graph, scripts, log), CompositionRegistry.Build(), scripts);
                throw new Exception("Expected stale scene.");
            }
            catch (ManifestException e) when (e.Code == "scene_analysis_stale") { }
            Check(log.Count == 0);
        });

        Case("stale binding and hot replacement", (f, scripts, log) =>
        {
            var graph = Graph(f);
            var editor = CompositionRegistry.Build();
            using var stale = graph.Prepare(Target(graph, scripts, log), editor, scripts);
            using var first = scripts.LoadCandidate(sampleAssembly);
            scripts.CommitCandidate(first);
            Blocked(stale.Start);
            Check(log.Count == 0 && stale.State == RuntimeSessionState.Closed);
            using var current = graph.Prepare(Target(graph, scripts, log), editor, scripts);
            using var next = scripts.LoadCandidate(sampleAssembly);
            current.Start();
            Blocked(() => scripts.CommitCandidate(next));
            current.Dispose();
            scripts.CommitCandidate(next);
        });
        Case("generated closure and component owner", (f, scripts, log) =>
        {
            f.Write("Plugins/combat/combat.ncplugin", new
            {
                schemaVersion = 1, id = "combat", displayName = "Combat", version = "1.0.0",
                minimumHostApi = "1.0.0", platforms = new[] { "Windows" }, license = "Test",
                modules = new[] { new { id = "combat", scope = "Runtime", buildUnit = "combat",
                    contributions = new[] { "ncma.extensions.sample-tag" } } }
            });
            var graph = Graph(f);
            var sample = Ncma.Extensions.Hosting.Generated.ComponentModule.Module;
            var editor = CompositionRegistry.Build(sample);
            var target = Target(graph, scripts, log) with
            {
                Core = new RuntimeCore(Ncma.Application.Generated.ComponentModule.Module,
                    [Ncma.Scene.Generated.ComponentModule.Module], ["ncma.transform"])
                {
                    Contracts = [typeof(ExtensionVersion).Assembly, typeof(ExtensionSourcePatch).Assembly, typeof(Ncma.Assets.AssetKind).Assembly]
                },
                Units = [new("combat", sample)]
            };
            using var s = graph.Prepare(target, editor, scripts);
            Conflict("runtime_contract_reference", () => graph.Prepare(target with
            {
                Core = target.Core with { Contracts = [typeof(ExtensionSourcePatch).Assembly, typeof(Ncma.Assets.AssetKind).Assembly] }
            }, editor, scripts));
            Conflict("runtime_component_contract", () => graph.Prepare(target, CompositionRegistry.Build(), scripts));
            Conflict("runtime_unit_missing", () => graph.Prepare(target with { Units = [new("combat", null)] }, editor, scripts));
            Conflict("runtime_host_closure", () => graph.Prepare(target with
                { Core = target.Core with { Host = sample } }, editor, scripts));
            Check(log.Count == 0);
        });
        Case("unknown or indirect build inputs", (f, scripts, log) =>
        {
            var graph = Graph(f);
            var target = Target(graph, scripts, log);
            var editor = CompositionRegistry.Build();
            Conflict("runtime_unit_set", () => graph.Prepare(target with { Units = [] }, editor, scripts));
            Conflict("runtime_unit_duplicate", () => graph.Prepare(target with
                { Units = [new("combat", null), new("combat", null)] }, editor, scripts));
            Conflict("runtime_generated_reference", () => graph.Prepare(target with
                { Units = [new("base", null), new("combat", Ncma.Extensions.Hosting.Generated.ComponentModule.Module)] },
                editor, scripts));
            Conflict("runtime_generated_provider", () => graph.Prepare(target with
                { Units = [new("base", null), new("combat", Ncma.Editor.Services.Generated.ComponentModule.Module)] },
                editor, scripts));
            Check(log.Count == 0);
        });
        Case("no callback before graph and executor validation", (f, scripts, log) =>
        {
            var graph = Graph(f);
            var target = Target(graph, scripts, log);
            void Reject(RuntimeSystems systems, string message)
            {
                try { graph.Prepare(target with { Systems = systems }, CompositionRegistry.Build(), scripts); }
                catch (ArgumentException e) when (e.Message.Contains(message, StringComparison.Ordinal)) { return; }
                throw new Exception("Expected schedule rejection: " + message);
            }
            Reject(new([new("work", 0, ScheduleAffinity.Worker,
                [ScheduleAccess.Resource("input", ScheduleAccessMode.Read)], [], [])],
                [new("input")], [], []), "Owner-thread resource");
            Reject(new([new("work", 0, ScheduleAffinity.OwnerThread, [], [], [])], [], [], []), "kernel bindings");
            Check(log.Count == 0);
        });
    }
}
