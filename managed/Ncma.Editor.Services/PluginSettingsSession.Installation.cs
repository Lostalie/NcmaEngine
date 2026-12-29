namespace Ncma.Editor.Services;

public sealed partial class PluginSettingsSession
{
    public PluginInstallationReview? InstallationReview { get; private set; }
    public PluginInstallationReceipt? Installation { get; private set; }
    public string? AttemptedInstallation { get; private set; }
    public bool InstallationExpired => InstallationReview is { } request && InstallationTimedOut(request);

    private bool InstallationTimedOut(PluginInstallationReview request)
    {
        var elapsed = clock.GetElapsedTime(request.Created);
        return elapsed < TimeSpan.Zero || elapsed >= TimeSpan.FromSeconds(PluginInstallationReview.LifetimeSeconds);
    }

    private void InvalidateInstallation()
    {
        // Discard session authority only. The installed files are never removed.
        SelectionReview = null;
        InstallationReview = null;
        Installation = null;
    }

    public PluginInstallationReview ReviewInstallation()
    {
        Verify();
        if (Compiling || CompilationReview is not null || ValidationReview is not null ||
            InstallationReview is not null || Installation is not null || Validation is not { Succeeded: true } validation)
            throw new InvalidOperationException("plugin_install_validation_required");
        using var pins = new WorkflowPhysicalPins(1024);
        using var compiler = PinValidation(validation, pins);
        var source = ReviewedSource!;
        var output = new PluginInstallationOutput(pins, path, source, validation);
        return InstallationReview = new(Guid.NewGuid(), validation, source.Review.Manifest!, output, clock.GetTimestamp());
    }

    public void CancelInstallation()
    {
        VerifyOwner();
        InstallationReview = null;
    }

    public PluginInstallationReceipt ConfirmInstallation(PluginInstallationReview approved)
    {
        Verify();
        if (approved is null || !ReferenceEquals(approved, InstallationReview))
            throw new InvalidOperationException("plugin_install_not_current");
        InstallationReview = null;
        if (InstallationTimedOut(approved)) throw new InvalidOperationException("plugin_install_expired");
        using var pins = new WorkflowPhysicalPins(1024);
        using var compiler = PinValidation(approved.Validation, pins);
        var source = ReviewedSource!;
        var output = new PluginInstallationOutput(pins, path, source, approved.Validation);
        var current = new PluginInstallationReview(approved.Id, approved.Validation, source.Review.Manifest!, output, approved.Created);
        if (current.Fingerprint != approved.Fingerprint)
            throw new InvalidOperationException("plugin_install_changed");
        if (InstallationTimedOut(approved)) throw new InvalidOperationException("plugin_install_expired");
        AttemptedInstallation = approved.OutputDirectory;
        var result = output.Publish(approved, () => VerifyValidation(approved.Validation));
        AttemptedInstallation = null;
        return Installation = result;
    }

    public void VerifyInstallation(PluginInstallationReceipt receipt)
    {
        Verify();
        if (receipt is null || !ReferenceEquals(receipt, Installation))
            throw new InvalidOperationException("plugin_install_not_current");
        try
        {
            using var pins = new WorkflowPhysicalPins(1024);
            using var compiler = PinValidation(receipt.Plan.Validation, pins);
            new PluginInstallationOutput(pins, path, ReviewedSource!, receipt.Plan.Validation, installed: true).Verify(receipt);
        }
        catch
        {
            InvalidateInstallation();
            throw;
        }
    }
}
