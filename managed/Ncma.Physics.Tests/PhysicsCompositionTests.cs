using System.Diagnostics;
using Ncma.Export;
using Ncma.Export.Physics;
using Ncma.Extensions;
using Ncma.Gameplay;
using Ncma.Interop;
using Ncma.Physics;
using Ncma.Runtime;
using Ncma.Scripting;

internal static class PhysicsCompositionTests
{
    private static RuntimeBuildGraph Graph(string profile)
    {
        var project = AuthoringProject.Load(Path.Combine(AppContext.BaseDirectory, "Solvers/Solvers.ncmaproject"));
        // Closed fixture only: no script bindings, animation, UI or asset references.
        var analysis = new PluginAnalysis(project, new ExtensionVersion(1, 0, 0),
            new Dictionary<string, int> { [RuntimePhysicsPlan.SharedUnit] = 1 },
            new DomainScan(project, UseKind.Script, true, []), new DomainScan(project, UseKind.Asset, true, []),
            new DomainScan(project, UseKind.Ui, true, []), new DomainScan(project, UseKind.Animation, true, []));
        return new(analysis, profile);
    }

    private static RuntimeTarget Target(ScriptCatalogService scripts) =>
        new(RuntimeCore.Minimal, [], scripts, new([], [], [], []), []);

    private static void Check(bool value, string reason)
    {
        if (!value) throw new Exception(reason);
    }

    private static void Denied(Action action)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new Exception("Unexpected solver access.");
    }

    private static void CheckModules(string? root)
    {
        using var process = Process.GetCurrentProcess();
        var modules = process.Modules.Cast<ProcessModule>()
            .Where(m => m.ModuleName.Equals("NcmaPhysics.dll", StringComparison.OrdinalIgnoreCase)).ToArray();
        Check(root is null ? modules.Length == 0 : modules.Length == 1 &&
            string.Equals(modules[0].FileName, Path.GetFullPath(Path.Combine(root, "NcmaPhysics.dll")),
                StringComparison.OrdinalIgnoreCase), "Expected exact shared DLL load set.");
    }

    private static Box2D Body2 => new() { Position = new(1, 4), HalfExtents = new(.5f, .5f),
        Dynamic = 1, Density = 1, Correlation = 20 };
    private static Box3D Body3 => new() { Position = new(2, 4, 0), HalfExtents = new(.5f, .5f, .5f),
        Dynamic = 1, Density = 1, Correlation = 30 };

    private static void Run(string root, string profile, PhysicsSolvers selected)
    {
        CheckModules(null);
        var graph = Graph(profile);
        bool two = (selected & PhysicsSolvers.Box2D) != 0, three = (selected & PhysicsSolvers.Jolt) != 0;
        int count = (two ? 1 : 0) + (three ? 1 : 0);
        var plan = graph.Physics;
        Check(plan.Box2D == two && plan.Jolt == three && graph.Resolution.Plan.StartupOrder.Count == count,
            "Effective solver selection.");
        Check(count == 0
            ? graph.Units.IsEmpty && plan.NativeFiles.IsEmpty && plan.LicenseGroups.IsEmpty && plan.RetentionReason is null
            : graph.Units.Single().Id == RuntimePhysicsPlan.SharedUnit && plan.NativeFiles.Single() == "NcmaPhysics.dll" &&
              plan.LicenseGroups.SequenceEqual(["box2d", "JoltPhysics"]) && plan.RetentionReason == "shared_box2d_jolt_binary",
            "L1 must report both licenses even for one solver.");

        using var scripts = new ScriptCatalogService();
        Box2D[] b2 = two ? [Body2] : [];
        Box3D[] b3 = three ? [Body3] : [];
        using var preview = PhysicsPreview.Prepare(graph, Target(scripts), CompositionRegistry.Build(), scripts,
            count == 0 ? Path.Combine(root, "missing") : root, b2, b3);
        Array.Clear(b2);
        Array.Clear(b3);
        CheckModules(null);
        Check(preview.Inspect().Service is null && preview.Session.Schedule.TaskCount == 0, "Cold preview only.");
        preview.Session.Start();
        CheckModules(count == 0 ? null : root);
        for (ulong tick = 1; tick <= 12; tick++)
        {
            var status = preview.Session.AdvanceFixedStep();
            Check(status.State == PlayState.Running && status.Tick == tick, "One committed fixed step.");
        }
        var report = preview.Inspect();
        Check((report.Box2D is not null) == two && (report.Jolt is not null) == three, "No spare solver world.");
        if (count == 0)
            Check(report.Service is null && report.CommittedSteps == 0, "No physics service.");
        else
        {
            Check(report.Service is { ModuleLoaded: true, AbiMajor: 1, AbiMinor: 1 } service &&
                service.Worlds == count && service.AllowedSolvers == selected && service.ActiveSolvers == selected &&
                report.CommittedSteps == 12 && report.SnapshotValid, "Selected worlds in one service.");
            foreach (var world in new[] { report.Box2D, report.Jolt }.OfType<PhysicsWorldInspection>())
                Check(world.ServiceId == report.Service!.ServiceId && world.PublishedSequence == 12 &&
                    world.Native.LiveWorlds == count && world.Native.LiveBodies == 1 && world.Native.LiveJobs == 0,
                    "Native resource/sequence mismatch.");
        }
        var states2 = new BodyState2D[1];
        var states3 = new BodyState3D[1];
        if (two) Check(preview.CopyStates2D(states2) == 1 && states2[0].Position.Y < 4 &&
            states2[0].Correlation == 20 && states2[0].Sequence == 12, "Box2D moved.");
        else Denied(() => preview.CopyStates2D(states2));
        if (three) Check(preview.CopyStates3D(states3) == 1 && states3[0].Position.Y < 4 &&
            states3[0].Correlation == 30 && states3[0].Sequence == 12, "Jolt moved.");
        else Denied(() => preview.CopyStates3D(states3));
        preview.Dispose();
        Denied(() => preview.CopyStates2D(states2));
        Denied(() => preview.CopyStates3D(states3));
        Check(preview.Inspect().Service is null && preview.Session.Extensions.RetainedServices == 0, "Disposed.");
        CheckModules(null);
    }

    public static void Register(CaseHarness harness, string root)
    {
        foreach (var (name, selection) in new[] { ("none", PhysicsSolvers.None), ("box2d", PhysicsSolvers.Box2D),
            ("jolt", PhysicsSolvers.Jolt), ("both", PhysicsSolvers.Both) })
            harness.Case("M9 solver preview " + name, () => Run(root, name, selection));

        harness.Case("M9 service restricts solver dimensions", () =>
        {
            using (var service = new PhysicsService(root, PhysicsSolvers.Box2D))
            {
                Denied(() => service.CreateWorld(PhysicsSimulationSettings.ThreeD));
                Denied(() => service.CreateCharacterDomain(default));
                Check(service.Inspect().ActiveSolvers == PhysicsSolvers.None, "Disabled solver was created.");
            }
            using (var service = new PhysicsService(root, PhysicsSolvers.Jolt))
            {
                Denied(() => service.CreateWorld(PhysicsSimulationSettings.TwoD));
                Denied(() => service.CreateCharacterDomain(default));
            }
            CheckModules(null);
        });
        harness.Case("M9 undeclared bodies and missing host binding", () =>
        {
            using var scripts = new ScriptCatalogService();
            var graph = Graph("box2d");
            var editor = CompositionRegistry.Build();
            try
            {
                PhysicsPreview.Prepare(graph, Target(scripts), editor, scripts, root, boxes3D: [Body3]);
                throw new Exception("3D input silently dropped.");
            }
            catch (PluginConflict e) when (e.Code == "physics_solver_not_selected") { }
            try
            {
                graph.Prepare(Target(scripts), editor, scripts);
                throw new Exception("Missing native binding was accepted.");
            }
            catch (PluginConflict e) when (e.Code == "physics_binding_required") { }
            CheckModules(null);
        });
        harness.Case("M9 second solver startup rollback", () =>
        {
            using var scripts = new ScriptCatalogService();
            var graph = Graph("both");
            using var preview = PhysicsPreview.Prepare(graph, Target(scripts), CompositionRegistry.Build(),
                scripts, root, [Body2], [Body3 with { Density = 0 }]);
            try { preview.Session.Start(); throw new Exception("Invalid body accepted."); }
            catch (PluginException e) when (e.Result == PluginResult.InvalidArgument) { }
            Check(preview.Session.State == RuntimeSessionState.Closed &&
                preview.Session.Extensions.StartupFailure?.ExtensionId == RuntimePhysicsPlan.JoltPlugin &&
                preview.Session.Extensions.RetainedServices == 0 && preview.Inspect().Service is null,
                "Second solver failure leaked the first solver.");
            CheckModules(null);
        });
        harness.Case("M9 ECS failure prevents irreversible solver work", () =>
        {
            using var scripts = new ScriptCatalogService();
            var target = Target(scripts) with
            {
                Systems = new([new("reject", 0, ScheduleAffinity.OwnerThread, [], [], [])], [],
                    [new("reject", _ => throw new InvalidOperationException("fixture"))], [])
            };
            using var preview = PhysicsPreview.Prepare(Graph("both"), target, CompositionRegistry.Build(), scripts, root);
            preview.Session.Start();
            var status = preview.Session.AdvanceFixedStep();
            Check(status.State == PlayState.Faulted && status.Tick == 0 && preview.Inspect() is
                { CommittedSteps: 0, SnapshotValid: false, Box2D.Native.Sequence: 0, Jolt.Native.Sequence: 0 },
                "Rejected ECS frame advanced a solver.");
            Denied(() => preview.CopyStates3D(new BodyState3D[1]));
            preview.Dispose();
            CheckModules(null);
        });
    }
}
