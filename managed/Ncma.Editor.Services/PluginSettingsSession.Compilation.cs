namespace Ncma.Editor.Services;

public sealed partial class PluginSettingsSession
{
    private PluginCompilerJob? compilerJob;
    public PluginCompilationReview? CompilationReview { get; private set; }
    public PluginCompilationReceipt? Compilation { get; private set; }
    public string? CompilationFailure { get; private set; }
    public string? AttemptedCompilation { get; private set; }
    public bool Compiling => compilerJob is not null;
    public string? CurrentModule => compilerJob?.Module;
    public string? StoppingReason => compilerJob?.StopReason;
    public bool CompilationExpired => CompilationReview is { } p && CompileExpired(p);

    private bool CompileExpired(PluginCompilationReview p)
    {
        var elapsed = clock.GetElapsedTime(p.Created);
        return elapsed < TimeSpan.Zero || elapsed >= TimeSpan.FromSeconds(PluginCompilationReview.LifetimeSeconds);
    }

    public PluginCompilationReview ReviewCompilation()
    {
        Verify();
        if (Compiling || CompilationReview is not null || ValidationReview is not null ||
            InstallationReview is not null || SelectionReview is not null || Prepared is not { } prepared)
            throw new InvalidOperationException("plugin_preparation_required");
        using var pins = new WorkflowPhysicalPins(1024);
        RequirePrepared(prepared, pins);
        using var compiler = new PluginCompilerEnvironment(prepared.Plan);
        var plan = new PluginCompilationReview(Guid.NewGuid(), prepared, ReviewedSource!.Review.Manifest!, compiler, clock.GetTimestamp());
        return CompilationReview = plan;
    }

    public void CancelCompilation()
    {
        VerifyOwner();
        CompilationReview = null;
        compilerJob?.Stop();
    }

    public void ConfirmCompilation(PluginCompilationReview approved)
    {
        Verify();
        if (approved is null || !ReferenceEquals(approved, CompilationReview) || Compiling)
            throw new InvalidOperationException("plugin_compile_not_current");
        CompilationReview = null;
        if (CompileExpired(approved)) throw new InvalidOperationException("plugin_compile_expired");
        var job = new PluginCompilerJob(this, approved, clock);
        try
        {
            job.Prepare();
            if (CompileExpired(approved)) throw new InvalidOperationException("plugin_compile_expired");
            AttemptedCompilation = approved.OutputDirectory;
            job.Reserve();
        }
        catch { job.Release(); throw; }
        CompilationFailure = null;
        InvalidateValidation();
        Compilation = null;
        compilerJob = job; // owner is reachable before the very first CreateProcess
        PumpCompilation();
    }

    public void PumpCompilation()
    {
        VerifyOwner();
        if (compilerJob is not { } job || !job.Pump()) return;
        job.Release();
        compilerJob = null;
        Compilation = job.Receipt;
        CompilationFailure = job.Failure;
        if (Compilation is not null) AttemptedCompilation = null;
    }

    public void VerifyCompilation(PluginCompilationReceipt receipt)
    {
        using var pins = new WorkflowPhysicalPins(1024);
        using var compiler = PinCompilation(receipt, pins);
    }

    // Keep the compiler tree and the observed inputs/outputs pinned through the
    // next operation, not just for a point-in-time receipt check.
    private PluginCompilerEnvironment PinCompilation(PluginCompilationReceipt receipt, WorkflowPhysicalPins pins)
    {
        Verify();
        if (receipt is null || Compiling || !ReferenceEquals(Compilation, receipt))
            throw new InvalidOperationException("plugin_compile_not_current");
        PluginCompilerEnvironment? compiler = null;
        try
        {
            RequirePrepared(receipt.Plan.Preparation, pins);
            compiler = new PluginCompilerEnvironment(receipt.Plan.Preparation.Plan);
            if (compiler.Stamp != receipt.Plan.EnvironmentStamp) throw new InvalidOperationException("plugin_compile_changed");
            new PluginCompilerOutput(receipt.Plan, pins).Verify(receipt);
            return compiler;
        }
        catch
        {
            InvalidateValidation();
            Compilation = null;
            compiler?.Dispose();
            throw;
        }
    }
}
