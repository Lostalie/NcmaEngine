namespace Ncma.Runtime;

public interface IWorldSystem
{
    void FixedUpdate(World world, double fixedDeltaSeconds);
}
// Derived-state observers run only after a successful commit, under a read-only World guard.
// They must not perform IO/IPC or claim their private state is rollbackable.
public interface ICommittedStepObserver { void StepCommitted(World world, double fixedDeltaSeconds); }

// Serial deterministic registration order. No native/AI/IPC dependency.
public sealed partial class WorldRunner
{
    private List<IWorldSystem> _systems = new();
    private readonly List<ICommittedStepObserver> _observers = [];
    private readonly Action<Action> _executeStep;
    private double _accumulator;
    private bool _advancing;
    private ScheduleExecutor? _schedule;
    private Action<IReadOnlyList<ScheduleStructure>>? _submitStructure;
    public ScheduleReport? ScheduleStatus { get { World.VerifyAccess(); return _schedule?.Inspect(); } }
    internal bool MeasureSchedule { get; set; }
    internal ScheduleReport? MeasuredSchedule { get; private set; }
    public ScheduleGraph? ScheduleGraph { get { World.VerifyAccess(); return _schedule?.Graph; } }
    public void ConfigureSchedule(ScheduleExecutor schedule) => ConfigureSchedule(schedule, null);
    internal void ConfigureSchedule(ScheduleExecutor schedule, Action<IReadOnlyList<ScheduleStructure>>? submitStructure)
    {
        World.VerifyAccess(); ArgumentNullException.ThrowIfNull(schedule);
        if (_advancing || World.IsUpdating || _schedule is not null) throw new InvalidOperationException("Configure one schedule at an idle boundary.");
        CollectScheduleResources();
        if(_retiredSchedules.Count>=MaxRetainedSchedules)throw new InvalidOperationException("Retired schedule capacity reached; existing session may continue without a new graph.");
        schedule.Attach(World); _schedule = schedule; _submitStructure = submitStructure;
    }
    public void ClearSchedule()
    {
        World.VerifyAccess();
        if (_advancing || World.IsUpdating) throw new InvalidOperationException("Cannot detach an executing schedule.");
        RetireActiveSchedule(); CollectScheduleResources();
    }
    public WorldRunner(World world, double fixedDeltaSeconds = 1.0 / 60.0, int maxStepsPerAdvance = 8)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (!double.IsFinite(fixedDeltaSeconds) || fixedDeltaSeconds < 0.001 || fixedDeltaSeconds > 1 ||
            maxStepsPerAdvance < 1 || maxStepsPerAdvance > 128) throw new ArgumentException("Invalid fixed-step budget.");
        World = world;
        FixedDeltaSeconds = fixedDeltaSeconds;
        MaxStepsPerAdvance = maxStepsPerAdvance;
        _executeStep = world.FixedStep;
    }
    // Trusted gameplay facade may include its mailbox in the same phase. Native hosts cannot call it.
    internal WorldRunner(World world, double fixedDeltaSeconds, int maxStepsPerAdvance, Action<Action> executeStep)
        : this(world, fixedDeltaSeconds, maxStepsPerAdvance) => _executeStep = executeStep;
    public World World { get; }
    public double FixedDeltaSeconds { get; }
    public int MaxStepsPerAdvance { get; }
    public bool IsFaulted { get; private set; }
    public string? LastError { get; private set; }
    public double Accumulator { get { World.VerifyAccess(); return _accumulator; } }
    public double LastDroppedSeconds { get; private set; }
    public int LastStepsExecuted { get; private set; }

    public void AddSystem(IWorldSystem system)
    {
        World.VerifyAccess();
        ArgumentNullException.ThrowIfNull(system);
        if (_advancing || World.IsUpdating) throw new InvalidOperationException("Cannot change scheduling during an update.");
        if (_systems.Contains(system)) throw new ArgumentException("System already registered.");
        _systems.Add(system);
    }
    public void AddCommittedObserver(ICommittedStepObserver observer)
    {
        World.VerifyAccess();ArgumentNullException.ThrowIfNull(observer);
        if(_advancing || World.IsUpdating || _observers.Count>=128 || _observers.Contains(observer))throw new InvalidOperationException("Cannot register a duplicate/overbudget observer or change scheduling during a step.");
        _observers.Add(observer);
    }
    public void RemoveCommittedObserver(ICommittedStepObserver observer)
    {
        World.VerifyAccess();if(_advancing || World.IsUpdating)throw new InvalidOperationException("Cannot change observers during a step.");_observers.Remove(observer);
    }
    internal Action PrepareSystems(IEnumerable<IWorldSystem> systems)
    {
        World.VerifyAccess();
        if (_advancing || World.IsUpdating) throw new InvalidOperationException("Runner is updating.");
        var prepared = systems.ToList();
        return () => _systems = prepared;
    }
    // Strict callers retain the original preflight rejection: time is never silently dropped.
    public int Advance(double deltaSeconds) => AdvanceCore(deltaSeconds, false);
    public int AdvanceInteractive(double deltaSeconds) => AdvanceCore(deltaSeconds, true);
    private int AdvanceCore(double deltaSeconds, bool interactive)
    {
        World.VerifyAccess();
        if (_advancing || IsFaulted || World.IsUpdating) throw new InvalidOperationException("Runner is updating or faulted.");
        double accepted = interactive ? Math.Min(deltaSeconds, 0.25) : deltaSeconds;
        double total = _accumulator + accepted;
        if (!double.IsFinite(deltaSeconds) || deltaSeconds < 0 || !double.IsFinite(total) ||
            (!interactive && total > FixedDeltaSeconds * MaxStepsPerAdvance + 1e-12))
            throw new ArgumentException("Advance exceeds the bounded catch-up budget or contains invalid time.");
        LastDroppedSeconds = deltaSeconds - accepted;
        LastStepsExecuted = 0;
        _accumulator = total;
        _advancing = true;
        bool scheduleFailed=false; ulong stepStartTick=World.Tick;
        try
        {
            while (_accumulator + 1e-12 >= FixedDeltaSeconds && LastStepsExecuted < MaxStepsPerAdvance)
            {
                if (MeasureSchedule) MeasuredSchedule = null;
                stepStartTick=World.Tick;
                try {
                    _executeStep(() => {
                        foreach (var system in _systems) system.FixedUpdate(World, FixedDeltaSeconds);
                        try { _schedule?.Run(FixedDeltaSeconds, _submitStructure, MeasureSchedule); }
                        catch { scheduleFailed=true;throw; }
                        finally { if (MeasureSchedule) MeasuredSchedule = _schedule?.LastAttempt; }
                    });
                }
                finally { _schedule?.FinishAttempt(); }
                _accumulator = Math.Max(0, _accumulator - FixedDeltaSeconds);
                ++LastStepsExecuted;
                // The tick is already committed. Observer failure faults the runner, never undoes that tick.
                if(_observers.Count!=0)
                    using(World.ReadOnly()) foreach(var observer in _observers)observer.StepCommitted(World,FixedDeltaSeconds);
            }
            if (interactive && _accumulator + 1e-12 >= FixedDeltaSeconds)
            {
                double debt = Math.Floor((_accumulator + 1e-12) / FixedDeltaSeconds) * FixedDeltaSeconds;
                LastDroppedSeconds += debt;
                _accumulator = Math.Max(0, _accumulator - debt);
            }
            return LastStepsExecuted;
        }
        catch (Exception exception)
        {
            IsFaulted = true;
            _scheduleFault=scheduleFailed && World.Tick==stepStartTick;
            _faultWorld=World.Identity;_faultTick=World.Tick;_faultRevision=World.Revision;
            LastError = exception.Message;
            throw;
        }
        finally { _advancing = false; }
    }

    internal void ClearAccumulator()
    {
        World.VerifyAccess();
        if (_advancing || World.IsUpdating) throw new InvalidOperationException("Runner is updating.");
        _accumulator = 0;
    }
    // Explicit recovery: precommit writes were aborted; postcommit observer failures retain
    // the committed step. Private System/callback state and IO are never rolled back here.
    public void ResetFault()
    {
        ClearAccumulator();
        // Only a schedule-origin precommit fault revokes the active graph. A failure in
        // another system/commit/observer must not retire a healthy idle/aborted/committed graph.
        // Never wait for a faulted worker here or silently rerun it on a new worker.
        if(IsFaulted && _scheduleFault)RetireActiveSchedule();
        CollectScheduleResources();
        IsFaulted = false;
        _scheduleFault=false;
        LastError = null;
    }
}
