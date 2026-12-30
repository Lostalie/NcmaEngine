using Ncma.Physics;
using Ncma.Runtime;

namespace Ncma.Player.App;

// Each activation owns a simulation in the run's service. The observer sees only
// committed ticks, including multiple fixed steps in the same frame; pausing does not step it.
internal sealed class GamePlane : IGamePhysics2D, ICommittedStepObserver, IDisposable
{
    private const int Limit = 4096;
    private readonly PhysicsSimulation world;
    private readonly int owner = Environment.CurrentManagedThreadId;
    private readonly Dictionary<ulong, PhysicsBodyReference> map = new(Limit);
    private readonly HashSet<ulong> unique = new(Limit);
    private readonly PhysicsBodyReference[] references = new PhysicsBodyReference[Limit];
    private readonly Box2D[] boxes = new Box2D[Limit];
    private readonly PhysicsVelocity2D[] velocities = new PhysicsVelocity2D[Limit];
    private readonly BodyState2D[] states = new BodyState2D[Limit];
    internal ulong Steps { get; private set; }
    internal int Bodies => map.Count;
#if !NCMA_SHIPPING
    private PhysicsBatchTiming[]? observed;
    private int captured;
    internal void BeginBatchCapture()
    {
        if (observed == null)
        {
            world.EnableBatchTiming();
            observed = new PhysicsBatchTiming[64];
        }
        captured = 0;
    }
    internal ReadOnlySpan<PhysicsBatchTiming> CapturedBatches => observed.AsSpan(0, captured);
#endif

    internal GamePlane(PhysicsService service)
    {
        world = service.CreateWorld(PhysicsSimulationSettings.TwoD);
        world.Resume();
    }

    public void Dispose() => world.Dispose();

    private void Require(int count)
    {
        if (owner != Environment.CurrentManagedThreadId || world.State != PhysicsSimulationState.Running)
            throw new InvalidOperationException("game_plane_inactive");
        if (count is < 0 or > Limit) throw new ArgumentOutOfRangeException(nameof(count));
    }

    public void Create(ReadOnlySpan<GameBox2D> values)
    {
        Require(values.Length);
        if (values.IsEmpty) return;
        if (values.Length > Limit - map.Count) throw new ArgumentException("game_plane_full");
        unique.Clear();
        for (int i = 0; i < values.Length; ++i)
        {
            ref readonly var v = ref values[i];
            if (v.Id == 0 || map.ContainsKey(v.Id) || !unique.Add(v.Id)) throw new ArgumentException("game_plane_id");
            boxes[i] = new() { Correlation = v.Id, Position = v.Center, HalfExtents = v.HalfSize,
                Dynamic = v.Dynamic ? 1u : 0u, Density = v.Density };
        }
        world.CreateBoxes2D(boxes.AsSpan(0, values.Length), references);
        for (int i = 0; i < values.Length; ++i) map.Add(boxes[i].Correlation, references[i]);
    }

    private PhysicsBodyReference Lookup(ulong id) => map.TryGetValue(id, out var body) ? body :
        throw new ArgumentException("game_plane_unknown_id");

    public void Remove(ReadOnlySpan<ulong> ids)
    {
        Require(ids.Length);
        if (ids.IsEmpty) return;
        for (int i = 0; i < ids.Length; ++i) references[i] = Lookup(ids[i]);
        world.DestroyBodies(references.AsSpan(0, ids.Length));
        foreach (var id in ids) map.Remove(id);
    }

    public void SetVelocities(ReadOnlySpan<GameVelocity2D> values)
    {
        Require(values.Length);
        for (int i = 0; i < values.Length; ++i) velocities[i] = new(Lookup(values[i].Id), values[i].Value);
        world.StageVelocities2D(velocities.AsSpan(0, values.Length));
    }

    public int Read(Span<GameBody2D> output, int offset = 0)
    {
        Require(output.Length);
        int count = world.CopyStates2D(states.AsSpan(0, output.Length), offset);
        for (int i = 0; i < count; ++i)
        {
            ref readonly var s = ref states[i];
            output[i] = new(s.Correlation, s.Position, s.Velocity, s.Angle, s.Sequence);
        }
        return count;
    }

    void ICommittedStepObserver.StepCommitted(World committed, double delta)
    {
        if ((float)delta != 1f / 60 || world.Step() != ++Steps)
            throw new InvalidOperationException("game_plane_sequence");
#if !NCMA_SHIPPING
        if (observed != null && captured < observed.Length && world.LastBatchTiming is { } batch)
            observed[captured++] = batch;
#endif
    }
}
