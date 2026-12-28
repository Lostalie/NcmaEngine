using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Physics;
using Ncma.Runtime;
using Ncma.Scripting;

namespace Ncma.Export.Physics;

public sealed record PhysicsPreviewStatus(PhysicsServiceInspection? Service, PhysicsWorldInspection? Box2D,
    PhysicsWorldInspection? Jolt, ulong CommittedSteps, bool SnapshotValid);

// Host-only L1 composition. Non-physics registrations are supplied by the ordinary trusted host.
// Neither the plugin root nor a factory is taken from a manifest.
public sealed class PhysicsPreview : IDisposable
{
    private readonly SolverPair? pair;
    public RuntimePluginSession Session { get; }
    private PhysicsPreview(RuntimePluginSession session, SolverPair? pair)
    {
        Session = session;
        this.pair = pair;
    }

    public static PhysicsPreview Prepare(RuntimeBuildGraph graph, RuntimeTarget target, ComponentRegistry editor,
        ScriptCatalogService editorScripts, string pluginRoot,
        ReadOnlySpan<Box2D> boxes2D = default, ReadOnlySpan<Box3D> boxes3D = default)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(target);
        var plan = graph.Physics;
        if ((!plan.Box2D && !boxes2D.IsEmpty) || (!plan.Jolt && !boxes3D.IsEmpty))
            throw new PluginConflict("physics_solver_not_selected", [graph.Resolution.Profile.ProfileId]);
        if (!plan.Enabled) return new(graph.Prepare(target, editor, editorScripts), null);
        if (boxes2D.Length > PhysicsWorld.MaximumBatch || boxes3D.Length > PhysicsWorld.MaximumBatch)
            throw new ArgumentException("Physics startup batch budget exceeded.");
        if (target.Units.IsDefault || target.Units.Length != graph.Units.Length - 1 ||
            target.Extensions.Length != graph.Resolution.Plan.StartupOrder.Count - (plan.Box2D && plan.Jolt ? 2 : 1))
            throw new PluginConflict("physics_target_set", [graph.Resolution.Profile.ProfileId]);

        var pair = new SolverPair(plan, Path.GetFullPath(pluginRoot), boxes2D.ToArray(), boxes3D.ToArray());
        var registrations = target.Extensions.ToList();
        foreach (var descriptor in graph.Resolution.Plan.StartupOrder)
        {
            if (descriptor.Id == RuntimePhysicsPlan.Box2DPlugin)
                registrations.Add(new(descriptor, c => c.Attach(pair.Two!)));
            if (descriptor.Id == RuntimePhysicsPlan.JoltPlugin)
                registrations.Add(new(descriptor, c => c.Attach(pair.Three!)));
        }
        var bound = target with
        {
            Units = target.Units.Add(new(RuntimePhysicsPlan.SharedUnit, null)),
            Extensions = [.. registrations]
        };
        return new(graph.PrepareCore(bound, editor, editorScripts, p => p.AttachCoupledParticipant(pair)), pair);
    }

    public PhysicsPreviewStatus Inspect()
    {
        var state = Session.State;
        var service = pair?.Service?.Inspect();
        var two = pair?.Two?.World?.Inspect();
        var three = pair?.Three?.World?.Inspect();
        if (two is { SnapshotValid: false } or { NativeAvailable: false } ||
            three is { SnapshotValid: false } or { NativeAvailable: false })
            pair?.Faulted(); // Never publish the other half of an invalid paired snapshot.
        bool valid = state == RuntimeSessionState.Running && pair is { Valid: true };
        return new(service, two, three, pair?.CommittedSteps ?? 0, valid);
    }

    private PhysicsSimulation Require(SolverPair.Solver? solver)
    {
        if (Session.State != RuntimeSessionState.Running || pair is not { Valid: true } || solver?.World is not { } world)
            throw new InvalidOperationException("Physics snapshot unavailable.");
        return world;
    }

    public int CopyStates2D(Span<BodyState2D> output, int offset = 0) => Require(pair?.Two).CopyStates2D(output, offset);
    public int CopyStates3D(Span<BodyState3D> output, int offset = 0) => Require(pair?.Three).CopyStates3D(output, offset);
    public void Dispose() => Session.Dispose();
}
