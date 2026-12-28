using System.Collections.Immutable;
using Ncma.Application;
using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scripting;

namespace Ncma.Export;

public enum RuntimeSessionState { Prepared, Running, Faulted, ClosePending, Closed }

// Single owner, one start. Changing the composition requires a different stopped session.
// Only the bound Play dispatcher runs on a step; no plugin resolution or catalog lookup.
public sealed class RuntimePluginSession : IApplicationService
{
    private readonly int thread = Environment.CurrentManagedThreadId;
    private readonly ExtensionApplicationService group;
    private readonly ScriptCatalogService catalog;
    private readonly ScriptBindingClosure bindings;
    private readonly PlaySession play;
    private readonly ScheduleExecutor executor;
    private readonly PluginRestartRequest? restart;
    private readonly Action? verifyLibraries;
    private readonly Func<RuntimePluginSession, PluginActivationEvidence>? readActivation;
    private IDisposable? lease;
    private bool busy, drained;
    private RuntimeSessionState state;

    internal RuntimePluginSession(ExtensionApplicationService group, PlaySession play, ScheduleExecutor executor,
        ScriptCatalogService catalog, ScriptBindingClosure bindings, ImmutableArray<SceneContract> scenes,
        PluginRestartRequest? restart, Action? verifyLibraries, Func<RuntimePluginSession, PluginActivationEvidence>? readActivation)
    {
        this.group = group;
        this.play = play;
        this.executor = executor;
        this.catalog = catalog;
        this.bindings = bindings;
        Scenes = scenes;
        this.restart = restart;
        this.verifyLibraries = verifyLibraries;
        this.readActivation = readActivation;
    }

    public PluginActivationEvidence CaptureActivation()
    {
        Verify();
        return readActivation?.Invoke(this) ?? throw new InvalidOperationException("plugin_restart_not_bound");
    }

    public ImmutableArray<SceneContract> Scenes { get; }
    public ScheduleGraph Schedule => executor.Graph;
    // Explicit cold snapshot. The executor and its live buffers remain owned by Play.
    public ScheduleReport InspectSchedule() { Verify(); return executor.Inspect(); }
    public RuntimeSessionState State { get { Verify(); return state; } }
    public ExtensionGroupStatus Extensions
    {
        get
        {
            Verify();
            return group.Status with { OuterRetained = state == RuntimeSessionState.ClosePending };
        }
    }

    private void Verify()
    {
        if (Environment.CurrentManagedThreadId != thread || busy)
            throw new InvalidOperationException("runtime_session_owner_busy");
    }

    public void Start()
    {
        Verify();
        if (state != RuntimeSessionState.Prepared) throw new InvalidOperationException("runtime_session_consumed");
        busy = true;
        try
        {
            using var startLease = restart?.Begin();
            verifyLibraries?.Invoke();
            lease = catalog.AcquireFixedLease(bindings);
            group.Start();
            play.Start(catalog.Instantiate);
            state = RuntimeSessionState.Running;
        }
        catch (Exception failure)
        {
            // Group.Start already compensated its failed entries. Never retry them implicitly.
            try { Close(retry: false); }
            catch (Exception cleanup) { throw new AggregateException(failure, cleanup); }
            throw;
        }
        finally { busy = false; }
    }

    public PlayStatus AdvanceFixedStep()
    {
        Verify();
        if (state != RuntimeSessionState.Running) throw new InvalidOperationException("runtime_session_inactive");
        busy = true;
        try { return play.AdvanceFixedStep(); }
        finally
        {
            busy = false;
            if (play.State == PlayState.Faulted)
            {
                state = RuntimeSessionState.Faulted;
                group.RevokeAccess();
            }
        }
    }

    internal void BeginPresentation()
    {
        Verify();
        if (state != RuntimeSessionState.Running) throw new InvalidOperationException("runtime_session_inactive");
        busy = true;
    }

    internal void EndPresentation(bool complete)
    {
        busy = false;
        if (complete) return;
        state = RuntimeSessionState.Faulted;
        group.RevokeAccess();
    }

    public void Dispose()
    {
        Verify();
        if (state == RuntimeSessionState.Closed) return;
        if (state == RuntimeSessionState.ClosePending) throw new InvalidOperationException("runtime_close_retry_required");
        busy = true;
        try { Close(retry: false); }
        finally { busy = false; }
    }

    // Called only by a trusted owner after explicit approval, never by a frame callback.
    public void RetryClose()
    {
        Verify();
        if (state != RuntimeSessionState.ClosePending) throw new InvalidOperationException("runtime_close_retry_not_required");
        busy = true;
        try { Close(retry: true); }
        finally { busy = false; }
    }

    private void Close(bool retry)
    {
        state = RuntimeSessionState.ClosePending;
        if (group.Status.State == ExtensionGroupState.Running) group.RevokeAccess();
        if (!drained)
        {
            // Stop detaches and drains active/retired workers. On failure keep every dependency.
            play.Stop();
            executor.Dispose();
            drained = true;
        }
        if (group.Status.CloseRetryRequired)
        {
            if (!retry) return; // Failed Start already attempted rollback and will rethrow.
            group.RetryClose();
        }
        else group.Dispose();
        // Presenters must detach their scene/animation observers from a stopped, live Play.
        play.Dispose();
        lease?.Dispose();
        lease = null;
        state = RuntimeSessionState.Closed;
    }
}
