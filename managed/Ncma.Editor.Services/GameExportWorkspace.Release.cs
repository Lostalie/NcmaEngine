using System.Diagnostics;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record GameInstallReview(ExportReceipt Candidate, string Approval, long Created);

public sealed partial class GameExportWorkspace
{
    private GameBuildOperation? lastBuild;
    private ExportPlan? lastPlan;
    private GameInstallReview? install;
    private ExportRecovery? recovery;
    private Task<ExportReceipt>? switched;
    private Task<GameArchive>? archived;

    private void RequireIdle()
    {
        Verify();
        RequireNoOperations();
    }

    private void RequireNoOperations()
    {
        if (owner != Environment.CurrentManagedThreadId) throw new InvalidOperationException("export_owner_thread");
        if (lastBuild is { Result.IsCompleted: false } || switched is { IsCompleted: false } || archived is { IsCompleted: false })
            throw new InvalidOperationException("export_in_progress");
    }

    public GameInstallReview ReviewInstall(ExportReceipt candidate)
    {
        RequireIdle();
        install = null;
        if (lastBuild is not { Result.IsCompletedSuccessfully: true } || !ReferenceEquals(candidate, lastBuild.Result.Result) ||
            candidate.Target.Project != ProjectId || candidate.Target.Plan != lastPlan?.Hash)
            throw new InvalidOperationException("export_unknown_candidate");
        return install = new(candidate, ExportTransaction.ApproveInstall(candidate), Stopwatch.GetTimestamp());
    }

    public Task<ExportReceipt> InstallAndVerify(GameInstallReview review, CancellationToken token)
    {
        RequireIdle();
        if (review == null || !ReferenceEquals(install, review) || Stopwatch.GetElapsedTime(review.Created) >= TimeSpan.FromSeconds(60))
            throw new InvalidOperationException("export_install_review_expired");
        install = null;
        if (lastPlan is null || Capture(lastPlan.Options, out _).Hash != lastPlan.Hash)
            throw new InvalidOperationException("export_stale_candidate");
        return switched = Task.Run(() => ExportTransaction.Install(review.Candidate, review.Approval, GameHostCommand.Probe, token));
    }

    public Task<GameArchive> Archive(ExportReceipt product, CancellationToken token)
    {
        RequireIdle();
        bool ours = lastBuild is { Result.IsCompletedSuccessfully: true } && ReferenceEquals(lastBuild.Result.Result, product) ||
            switched is { IsCompletedSuccessfully: true } && ReferenceEquals(switched.Result, product);
        if (!ours || product.Target.Project != ProjectId) throw new InvalidOperationException("export_unknown_receipt");
        return archived = Task.Run(() => GameArchiveWriter.Write(product, token));
    }

    public ExportRecovery? ReviewRecovery(string destination)
    {
        RequireIdle();
        recovery = null;
        return recovery = ExportTransaction.Inspect(destination, Path.GetDirectoryName(source)!, ProjectId).SingleOrDefault();
    }

    public Task<ExportReceipt> RestorePrevious(ExportRecovery review)
    {
        RequireIdle();
        if (review == null || !ReferenceEquals(review, recovery) || review.RestoreApproval == null)
            throw new InvalidOperationException("export_no_safe_recovery");
        recovery = null;
        return switched = Task.Run(() => ExportTransaction.Restore(review, review.RestoreApproval));
    }
}
