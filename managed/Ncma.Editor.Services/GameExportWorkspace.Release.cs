using System.Diagnostics;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record GamePreviewReview(ExportReceipt Candidate, string Approval, long Created);
public sealed record GameInstallReview(ExportReceipt Candidate, string Approval, long Created);

public sealed partial class GameExportWorkspace
{
    // Used by the integration harness to give each package its own empty progress copy.
    internal string? ProbeScratch { get; init; }
    private GameBuildOperation? lastBuild;
    private ExportPlan? lastPlan;
    private GameInstallReview? install;
    private GamePreviewReview? preview;
    private Task<ExportLaunch>? playing;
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
        if (playing is { IsCompleted: false } || lastBuild is { Result.IsCompleted: false } || switched is { IsCompleted: false } || archived is { IsCompleted: false })
            throw new InvalidOperationException("export_in_progress");
    }

    // A separate single-use authorization executes a verified Staged artifact in
    // a child process. There is no path into EditSession or Play write-back.
    public GamePreviewReview ReviewLevels(ExportReceipt candidate)
    {
        RequireIdle();
        preview = null;
        if (lastBuild is not { Result.IsCompletedSuccessfully: true } || !ReferenceEquals(candidate,lastBuild.Result.Result) ||
            candidate.Step != ExportStep.Staged || candidate.Target.Project != ProjectId || lastPlan == null ||
            candidate.Target.Plan != lastPlan.Hash || switched != null)
            throw new InvalidOperationException("export_level_candidate_required");
        return preview = new(candidate,GameHostCommand.LevelApproval(candidate),Stopwatch.GetTimestamp());
    }

    public Task<ExportLaunch> PlayLevels(GamePreviewReview review, CancellationToken token)
    {
        RequireIdle();
        if (review == null || !ReferenceEquals(preview,review) || Stopwatch.GetElapsedTime(review.Created) >= TimeSpan.FromSeconds(60))
            throw new InvalidOperationException("export_level_review_expired");
        preview = null;
        if (switched != null || lastPlan == null || Capture(lastPlan.Options,out _).Hash != lastPlan.Hash)
            throw new InvalidOperationException("export_stale_candidate");
        return playing = Task.Run(() => GameHostCommand.PlayLevels(review,token,ProbeScratch));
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
        return switched = Task.Run(() => ExportTransaction.Install(review.Candidate, review.Approval,
            (directory, receipt, ct) => GameHostCommand.Probe(directory, receipt, ct, ProbeScratch), token));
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
