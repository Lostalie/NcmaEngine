namespace Ncma.Editor.Services;

public sealed partial class PluginSettingsSession
{
    private readonly TimeProvider clock = TimeProvider.System;
    internal PluginSettingsSession(string file, TimeProvider time) : this(file) => clock = time;

    public PluginPreparationReview? PreparationReview { get; private set; }
    public PluginPreparationReceipt? Prepared { get; private set; }
    public string? AttemptedPreparation { get; private set; }
    public bool PreparationExpired => PreparationReview is { } request && Expired(request);

    private bool Expired(PluginPreparationReview request)
    {
        var elapsed = clock.GetElapsedTime(request.Created);
        return elapsed < TimeSpan.Zero || elapsed >= TimeSpan.FromSeconds(PluginPreparationReview.LifetimeSeconds);
    }

    private ReviewedPluginSource RequireCapture(WorkflowPhysicalPins pins)
    {
        if (Stale || Draft.RestartRequired || ReviewedSource is not { } capture || capture.Revision != Revision)
            throw new InvalidOperationException("plugin_capture_required");
        try
        {
            Recheck(capture.Review, PinProject(pins));
            PluginPreparationReview.RequireStandalone(capture);
            return capture;
        }
        catch
        {
            InvalidateReview();
            throw;
        }
    }

    public PluginPreparationReview ReviewPreparation(PluginPreparationConfiguration configuration)
    {
        Verify();
        if (!Enum.IsDefined(configuration) || PreparationReview is not null || Prepared is not null)
            throw new InvalidOperationException("plugin_preparation_blocked");
        using var pins = new WorkflowPhysicalPins(1024);
        var source = RequireCapture(pins);
        var pack = new PluginOfflinePack(pins, PluginOfflinePack.InstalledRoot);
        var id = Guid.NewGuid();
        var output = new PluginPreparationOutput(pins, path, id);
        return PreparationReview = new(id, source, configuration, pack, output, clock.GetTimestamp());
    }

    public void CancelPreparation()
    {
        VerifyOwner();
        PreparationReview = null;
    }

    // Separate local approval. No arguments selecting a compiler path, feed, executable
    // or output root. No re-use of M8's engine-specific restore/build permissions.
    public PluginPreparationReceipt ConfirmPreparation(PluginPreparationReview request)
    {
        Verify();
        if (request is null || !ReferenceEquals(request, PreparationReview))
            throw new InvalidOperationException("plugin_preparation_not_current");
        PreparationReview = null;
        if (Expired(request)) throw new InvalidOperationException("plugin_preparation_expired");
        using var pins = new WorkflowPhysicalPins(1024);
        var source = RequireCapture(pins);
        var pack = new PluginOfflinePack(pins, PluginOfflinePack.InstalledRoot);
        var output = new PluginPreparationOutput(pins, path, request.Id);
        var observed = new PluginPreparationReview(request.Id, source, request.Configuration, pack, output, request.Created);
        if (request.Fingerprint != observed.Fingerprint)
            throw new InvalidOperationException("plugin_preparation_changed");
        if (Expired(request)) throw new InvalidOperationException("plugin_preparation_expired");
        AttemptedPreparation = request.OutputDirectory;
        var result = output.Publish(request, source, pack);
        AttemptedPreparation = null;
        return Prepared = result;
    }

    // Point-in-time evidence check, not an authorization. The future compilation
    // lease must repeat it and keep the pins alive through the entire build.
    public void VerifyPreparation(PluginPreparationReceipt receipt)
    {
        Verify();
        if (Compiling) throw new InvalidOperationException("plugin_compiler_draining");
        using var pins = new WorkflowPhysicalPins(1024);
        RequirePrepared(receipt, pins);
    }

    internal void RequirePrepared(PluginPreparationReceipt receipt, WorkflowPhysicalPins pins)
    {
        Verify();
        if (receipt is null || !ReferenceEquals(receipt, Prepared))
            throw new InvalidOperationException("plugin_preparation_not_current");
        try
        {
            var source = RequireCapture(pins);
            var plan = receipt.Plan;
            var pack = new PluginOfflinePack(pins, PluginOfflinePack.InstalledRoot);
            if (source.CaptureId != plan.CaptureId || source.Digest != plan.CaptureDigest ||
                pack.ToolStamp != plan.ToolStamp || pack.PackStamp != plan.PackStamp)
                throw new InvalidOperationException("plugin_preparation_stale");
            new PluginPreparationOutput(pins, path, plan.Id, prepared: true).Verify(receipt);
        }
        catch
        {
            Prepared = null;
            InvalidateValidation();
            CompilationReview = null;
            Compilation = null;
            throw;
        }
    }
}
