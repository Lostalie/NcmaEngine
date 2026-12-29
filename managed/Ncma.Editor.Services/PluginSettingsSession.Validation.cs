namespace Ncma.Editor.Services;

public sealed partial class PluginSettingsSession
{
    public PluginValidationReview? ValidationReview { get; private set; }
    public PluginValidationReceipt? Validation { get; private set; }
    public string? AttemptedValidation { get; private set; }
    public bool ValidationExpired => ValidationReview is { } review && ValidationTimedOut(review);

    private bool ValidationTimedOut(PluginValidationReview review)
    {
        var elapsed = clock.GetElapsedTime(review.Created);
        return elapsed < TimeSpan.Zero || elapsed >= TimeSpan.FromSeconds(PluginValidationReview.LifetimeSeconds);
    }

    private void InvalidateValidation()
    {
        InvalidateInstallation();
        ValidationReview = null;
        Validation = null;
    }

    public PluginValidationReview ReviewValidation()
    {
        Verify();
        if (Compiling || CompilationReview is not null || ValidationReview is not null || InstallationReview is not null ||
            SelectionReview is not null || Compilation is not { Succeeded: true } compilation)
            throw new InvalidOperationException("plugin_validation_compilation_required");
        using var pins = new WorkflowPhysicalPins(1024);
        using var compiler = PinCompilation(compilation, pins);
        return ValidationReview = new(Guid.NewGuid(), compilation, clock.GetTimestamp());
    }

    public void CancelValidation()
    {
        VerifyOwner();
        ValidationReview = null;
    }

    public PluginValidationReceipt ConfirmValidation(PluginValidationReview approved)
    {
        Verify();
        if (approved is null || !ReferenceEquals(approved, ValidationReview))
            throw new InvalidOperationException("plugin_validation_not_current");
        ValidationReview = null;
        if (ValidationTimedOut(approved)) throw new InvalidOperationException("plugin_validation_expired");
        InvalidateValidation();
        using var pins = new WorkflowPhysicalPins(1024);
        using var compiler = PinCompilation(approved.Compilation, pins);
        var modules = new PluginArtifactValidation(pins).Inspect(approved.Compilation, ReviewedSource!.Review.Manifest!);

        // Handles prevent replacement, but directory membership can still change.
        // Check the complete source/preparation/compiler/output sets again before publishing.
        VerifyCompilation(approved.Compilation);
        if (ValidationTimedOut(approved)) throw new InvalidOperationException("plugin_validation_expired");
        AttemptedValidation = approved.OutputDirectory;
        var receipt = new PluginValidationReceipt(approved, modules, pins);
        AttemptedValidation = null;
        return Validation = receipt;
    }

    // Check the current evidence, including for rejected modules. Intact evidence
    // does not imply that the reported validation succeeded.
    public void VerifyValidation(PluginValidationReceipt receipt)
    {
        using var pins = new WorkflowPhysicalPins(1024);
        using var compiler = PinValidation(receipt, pins);
    }

    private PluginCompilerEnvironment PinValidation(PluginValidationReceipt receipt, WorkflowPhysicalPins pins)
    {
        Verify();
        if (receipt is null || !ReferenceEquals(Validation, receipt))
            throw new InvalidOperationException("plugin_validation_not_current");
        var compiler = PinCompilation(receipt.Plan.Compilation, pins);
        try
        {
            receipt.Verify(pins);
            return compiler;
        }
        catch
        {
            InvalidateValidation();
            compiler.Dispose();
            throw;
        }
    }
}
