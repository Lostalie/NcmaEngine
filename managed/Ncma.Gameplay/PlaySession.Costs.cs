using System.Diagnostics;

namespace Ncma.Gameplay;

public enum SimulationAdvanceKind { Frame, FixedStep, PausedStep }
public readonly record struct SimulationCostReport(Guid SessionId, Guid WorldId, ulong AdvanceSequence,
    ulong SourceFrameCount, SimulationAdvanceKind Kind, PlayState State, ulong TickBefore, ulong TickAfter,
    bool Completed, bool IncludesUpdate, double RequestedDeltaSeconds, double CpuWallMilliseconds,
    long OwnerThreadAllocatedBytes)
{
    public int Version => 1;
    public string Scope => "one Play advance call; includes its fixed quanta and optional OnUpdate; excludes input preparation/render/startup and observer setup";
    public ulong CommittedSteps => TickAfter >= TickBefore ? TickAfter - TickBefore : 0;
    public bool FullPerformanceAccepted => false;
}

// Relative order is the deterministic schedule order. Execution may overlap across
// threads. Unfinished workers have no end timestamp or allocation delta.
public readonly record struct FixedTaskTiming(string Id, string State, int? Thread, long? Start,
    long? Duration, long? Allocated, long? BudgetBytes);
public sealed record FixedTaskBatch(string Graph, int Omitted, FixedTaskTiming[] Tasks);

// One attempted quantum. Offsets are owner-thread Stopwatch ticks. On failure
// unfinished phases are null. Only the published world tick establishes commit.
public readonly record struct FixedStepTiming(ulong Attempt, bool Committed, long Start, long End,
    long? Setup, long? Callbacks, long? Input, long? Preflight, long? Coupled, long? Prepare, long? Install,
    long? Observer, long? Metadata, long? Instances, long? Receipts, long? Render,
    int Owner = 0, FixedTaskBatch? Schedule = null);

public sealed partial class PlaySession
{
    private FixedStepTiming[]? _stepTimeline;
    private int _stepCount, _taskCount;

    private FixedTaskBatch? CopyTasks()
    {
        if (_runner.MeasuredSchedule is not { } report || report.AttemptTick != _attemptTick) return null;
        int count = Math.Min(96 - _taskCount, report.Tasks.Length);
        var copy = new FixedTaskTiming[count];
        for (int i = 0; i < count; i++)
        {
            var task = report.Tasks[i];
            bool done = task.Thread != 0;
            copy[i] = new(task.TaskId, task.State, done ? task.Thread : null, done ? task.Started : null,
                done ? task.ElapsedTimestampTicks : null, task.AllocatedBytes, task.Bytes);
        }
        _taskCount += count;
        return new(report.GraphHash, report.Tasks.Length - count, copy);
    }
    public ReadOnlySpan<FixedStepTiming> FixedStepTimings
    {
        get { Verify(); return _stepTimeline.AsSpan(0, _stepCount); }
    }

    public void EnableStepTimeline()
    {
        Control();
        if (State != PlayState.Stopped) throw new InvalidOperationException("Enable timing before Start.");
        _stepTimeline ??= new FixedStepTiming[Math.Min(64, _runner.MaxStepsPerAdvance)];
        _runner.MeasureSchedule = true;
        MeasureSteps = true;
        _simulationCostsEnabled = true;
    }

    private bool _simulationCostsEnabled;
    private bool _simulationUpdateEntered;
    private ulong _simulationCostSequence;
    private SimulationCostReport? _lastSimulationCosts;
    public SimulationCostReport? LastSimulationCosts { get { Verify(); return _lastSimulationCosts; } }

    // Explicit trusted host opt-in before Start. No remote capability, callback or extra runner.
    public void EnableSimulationCosts()
    {
        Control();
        if (State != PlayState.Stopped) throw new InvalidOperationException("Enable simulation costs before Start.");
        _simulationCostsEnabled = true;
    }

    private void ResetSimulationCosts() { _stepCount = 0; _lastSimulationCosts = null; _simulationCostSequence = 0; }
    private SimulationCostScope BeginSimulationCosts(SimulationAdvanceKind kind, double delta) =>
        _simulationCostsEnabled ? new(this, kind, delta) : default;

    // Value scope: no delegate/boxing/list, no clock or allocation reads on the disabled path.
    private readonly struct SimulationCostScope : IDisposable
    {
        private readonly PlaySession? _owner;
        private readonly Guid _session, _world;
        private readonly ulong _tick, _sequence;
        private readonly SimulationAdvanceKind _kind;
        private readonly double _delta;
        private readonly long _time, _allocated;
        internal SimulationCostScope(PlaySession owner, SimulationAdvanceKind kind, double delta)
        {
            owner._stepCount = owner._taskCount = 0;
            _owner = owner; _session = owner.SessionId; _world = owner._scene.World.Identity;
            _tick = owner._scene.World.Tick; _sequence = checked(++owner._simulationCostSequence);
            _kind = kind; _delta = delta; owner._simulationUpdateEntered = false;
            _allocated = GC.GetAllocatedBytesForCurrentThread(); _time = Stopwatch.GetTimestamp();
        }
        public void Dispose()
        {
            if (_owner is not { } owner) return;
            double elapsed = Stopwatch.GetElapsedTime(_time).TotalMilliseconds;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - _allocated;
            ulong tick = owner._scene.World.Tick;
            bool completed = owner.SessionId == _session && owner._scene.World.Identity == _world && tick >= _tick &&
                owner.State is PlayState.Running or PlayState.Paused;
            owner._lastSimulationCosts = new(_session, _world, _sequence, owner._frameCount, _kind, owner.State, _tick,
                tick, completed, owner._simulationUpdateEntered, _delta, elapsed, allocated);
        }
    }
}
