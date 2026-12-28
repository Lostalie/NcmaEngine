namespace Ncma.Editor.Services;

// Owner-thread state machine. Poll only the OS job while a module runs. Never
// release any pin based solely on timeout, cancellation or the root exit code.
internal sealed class PluginCompilerJob(PluginSettingsSession session, PluginCompilationReview plan, TimeProvider clock)
{
    private readonly WorkflowPhysicalPins pins = new(1024);
    private PluginCompilerEnvironment? environment;
    private PluginCompilerOutput? output;
    private WorkflowWindowsProcess? process;
    private int index;
    private long started;
    internal string Module => plan.Modules[index].ModuleId;
    internal PluginCompilationReceipt? Receipt { get; private set; }
    internal string? StopReason { get; private set; }
    internal string? Failure { get; private set; }

    internal void Prepare()
    {
        session.RequirePrepared(plan.Preparation, pins);
        environment = new(plan.Preparation.Plan);
        var current = new PluginCompilationReview(plan.Id, plan.Preparation, session.ReviewedSource!.Review.Manifest!,
            environment, plan.Created);
        if (current.Fingerprint != plan.Fingerprint) throw new InvalidOperationException("plugin_compile_changed");
    }

    internal void Reserve()
    {
        output = new(plan, pins);
        output.Create();
        started = clock.GetTimestamp();
    }

    internal void Stop() => StopReason ??= "cancelled";

    private void Budget()
    {
        var elapsed = clock.GetElapsedTime(started);
        if (elapsed < TimeSpan.Zero || elapsed >= TimeSpan.FromSeconds(PluginCompilationReview.TimeoutSeconds))
            StopReason ??= "timed_out";
    }

    internal bool Pump()
    {
        Budget();
        int? exit = null;
        bool launched = process is not null;
        if (process is not null)
        {
            try
            {
                var state = process.Observe();
                if (!state.RootExited || state.ActiveProcesses != 0) return false;
                exit = state.ExitCode;
                process.CloseDrained();
                process = null;
            }
            catch (IOException)
            {
                StopReason ??= "observation_lost";
                return false; // keep ownership and try proof of drain again
            }
        }

        try
        {
            if (launched)
            {
                string status = output!.Record(index, exit, StopReason);
                if (status != "compiled") return Finish(status);
                // Recheck inventory, tool selection and original source at module boundaries.
                // The retained handles cover the complete execution interval as well.
                using var current = new WorkflowPhysicalPins(1024);
                session.RequirePrepared(plan.Preparation, current);
                environment!.RequireCurrent();
                Budget();
                if (StopReason is not null) return Finish(StopReason);
                if (index + 1 == plan.Commands.Length) return Finish("compiled");
                index++;
            }

            environment!.RequireCurrent();
            output!.CheckFiles();
            Budget();
            if (StopReason is not null) return Finish(StopReason);
            process = new WorkflowWindowsProcess();
            process.StartCompiler(plan.Commands[index]);
            return false;
        }
        catch (Exception e) when (e is not OutOfMemoryException and not AccessViolationException)
        {
            // A failed start may still have a job. Even then Observe/CloseDrained
            // must prove all processes gone before we release the inputs.
            Failure = e is IOException or InvalidOperationException && e.Message.StartsWith("plugin_", StringComparison.Ordinal)
                ? e.Message : "plugin_compile_" + e.GetType().Name;
            if (process is not null)
            {
                StopReason ??= "launch_failed";
                return false;
            }
            return true;
        }
    }

    private bool Finish(string status)
    {
        pins.VerifyObserved();
        Receipt = output!.Seal(status);
        return true;
    }

    internal void Release()
    {
        if (process is not null) throw new InvalidOperationException("plugin_compiler_draining");
        environment?.Dispose();
        pins.Dispose();
    }
}
