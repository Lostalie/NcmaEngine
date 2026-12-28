using Ncma.Application;
using Ncma.Editor.Services;

namespace Ncma.Export;

internal sealed record ExportFolders(string Work, string Scratch, string Cache, string Payload, string Evidence);
internal sealed record ProductBuild(string ManifestHash, int Hits, int Misses);
internal delegate ExportLaunch ProbeGame(string folder, ExportReceipt receipt, CancellationToken cancellation);
public sealed record ExportRecovery(ExportReceipt Last, string Finding, string? RestoreApproval);

internal static class ExportTransaction
{
    private const long SafetyMargin = 64L * 1024 * 1024;
    internal const string Executable = "NcmaPlayer.exe";
    private const string Evidence = "build-report.json";

    internal static void RequireSpace(long available, long requested)
    {
        if (requested < 0 || available < checked(requested + SafetyMargin)) throw new IOException("export_disk_space");
    }

    private static void Space(string path, long bytes) =>
        RequireSpace(new DriveInfo(Path.GetPathRoot(path)!).AvailableFreeSpace, bytes);

    private static string Error(Exception failure, string? operation = null)
    {
        // Do not persist arbitrary tool output, paths, script messages or secrets in journal fields.
        string code = failure.Message;
        if (code.Length is > 0 and <= 100 && code.StartsWith("export_", StringComparison.Ordinal) &&
            code.All(c => char.IsAsciiLetterOrDigit(c) || c == '_')) return code;
        return operation != null && failure is (IOException or UnauthorizedAccessException)
            ? $"export_{operation}_io_{failure.HResult:X8}" : failure.GetType().Name;
    }

    private static void Empty(string path)
    {
        GamePayload.DirectoryPath(path, allowMissingLeaf: true);
        if (File.Exists(path) || Directory.Exists(path)) throw new IOException("export_path_occupied");
    }

    private static GamePayload Match(string path, ExportTarget target, string identity, string directory,
        bool exclusive = false, CancellationToken token = default)
    {
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(path);
        if (pins.ObservedIdentity(path) != directory) throw new IOException("export_directory_changed");
        var product = GamePayload.Verify(path, target.Project, target.Profile, identity, token);
        foreach (string item in product.Files.Select(f => f.Path).Append(GamePayload.IndexName))
        {
            token.ThrowIfCancellationRequested();
            using var file = File.Open(Path.Combine(path, item), FileMode.Open, FileAccess.Read,
                exclusive ? FileShare.None : FileShare.Read);
            WorkflowPhysicalPins.ValidateHandle(file.SafeFileHandle, false);
        }
        return product;
    }

    private static void Original(ExportReceipt receipt, bool exclusive = false)
    {
        var t = receipt.Target;
        if (t.OldIdentity == null) Empty(t.Destination);
        else Match(t.Destination, t, t.OldIdentity, t.OldDirectory!, exclusive);
    }

    private static string EvidenceHash(ExportReceipt r)
    {
        using var pins = new WorkflowPhysicalPins();
        var entry = pins.Observe(Path.Combine(r.Folder, Evidence), 16 * 1024 * 1024);
        return entry.Sha256;
    }

    internal static GamePayload Candidate(ExportReceipt r, string path, bool exclusive = false)
    {
        RequireEvidence(r);
        return MatchCandidate(r, path, exclusive, default);
    }

    private static void RequireEvidence(ExportReceipt r)
    {
        if (EvidenceHash(r) != r.Artifact!.Evidence) throw new IOException("export_evidence_changed");
    }

    private static GamePayload MatchCandidate(ExportReceipt r, string path, bool exclusive, CancellationToken token)
    {
        var a = r.Artifact!;
        var product = Match(path, r.Target, a.Identity, a.DirectoryIdentity, exclusive, token);
        if (product.PlanHash != r.Target.Plan || product.Size != a.Size || product.Files.Length != a.Files)
            throw new IOException("export_candidate_changed");
        return product;
    }

    // Only the final, read-only candidate check can wait. Nothing in this loop
    // probes a game, touches the destination, writes the journal or moves a folder.
    private static int RequireSwitchReady(ExportReceipt review, CancellationToken token, Action<ExportStep>? checkpoint)
    {
        const int sharingViolation = unchecked((int)0x80070020);
        const int budgetMs = 2_000;
        token.ThrowIfCancellationRequested();
        RequireEvidence(review);
        try
        {
            MatchCandidate(review, review.Staging, true, token);
            return 0;
        }
        catch (IOException conflict) when (OperatingSystem.IsWindows() && conflict.HResult == sharingViolation)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
            budget.CancelAfter(budgetMs);
            // Internal transaction test seam, after all failed-attempt pins are closed.
            checkpoint?.Invoke(ExportStep.SwitchIntent);
            int delay = 25, checks = 0;
            while (clock.ElapsedMilliseconds < budgetMs)
            {
                token.ThrowIfCancellationRequested();
                int left = budgetMs - (int)clock.ElapsedMilliseconds;
                if (left <= 0 || budget.Token.WaitHandle.WaitOne(Math.Min(left, delay))) break;
                if (clock.ElapsedMilliseconds >= budgetMs) break;
                RequireEvidence(review); // evidence failures are never retried
                if (clock.ElapsedMilliseconds >= budgetMs || budget.IsCancellationRequested) break;
                ++checks;
                try
                {
                    MatchCandidate(review, review.Staging, true, budget.Token);
                    if (clock.ElapsedMilliseconds >= budgetMs || budget.IsCancellationRequested) break;
                    return checks;
                }
                catch (OperationCanceledException) when (budget.IsCancellationRequested) { break; }
                catch (IOException busy) when (busy.HResult == sharingViolation)
                {
                    delay = Math.Min(delay * 2, 200);
                }
            }
            token.ThrowIfCancellationRequested();
            throw; // keep the original sharing violation and switch_verify diagnostic
        }
    }

    internal static ExportReceipt Build(ExportPlan plan, string tools, string approval,
        Func<ExportFolders, CancellationToken, ProductBuild> build, CancellationToken token,
        Action<GamePayload>? verified = null)
    {
        if (!plan.CanBuild) throw new InvalidOperationException("export_unresolved");
        WorkflowEvidenceRules.Hash(approval);
        WorkflowEvidenceRules.Hash(tools);
        string target = ExportOutput.Check(plan.Options.OutputDirectory, plan.SourceRoot);
        using var log = new ExportJournal(target, plan.ParentIdentity, create: true);
        log.Start(plan, tools, approval);
        try
        {
            token.ThrowIfCancellationRequested();
            Original(log.Current);
            Space(target, checked(plan.EstimatedBytes + plan.InputBytes));
            using var pins = new WorkflowPhysicalPins();
            pins.Directory(log.Area);
            string cache = Path.Combine(log.Area, "cook-cache");
            if (!Directory.Exists(cache)) pins.CreateStageChild(log.Area, "cook-cache");
            else pins.Directory(cache);
            string folder = log.Current.Folder;
            pins.Directory(folder);
            var dirs = new ExportFolders(pins.CreateStageChild(folder, "work"), pins.CreateStageChild(folder, "scratch"),
                cache, pins.CreateStageChild(folder, "payload"), Path.Combine(folder, Evidence));
            string physical = pins.ObservedIdentity(dirs.Payload);
            var result = build(dirs, token);
            token.ThrowIfCancellationRequested();
            if (result.Hits < 0 || result.Misses < 0) throw new IOException("export_cache_count");
            var product = GamePayload.Seal(dirs.Payload, plan.Profile.ProjectId, plan.Options.ProfileId,
                plan.Hash, plan.Modules.Select(m => m.Key), token);
            if (!product.Files.Any(f => f.Path == Executable && f.Size > 0))
                throw new InvalidDataException("export_executable_missing");
            var bytes = pins.ReadFile(Path.Combine(dirs.Payload, GameContent.FileName), result.ManifestHash,
                product.Files.Single(f => f.Path == GameContent.FileName).Size, GameContent.MaxBytes);
            _ = GameContent.Read(bytes, result.ManifestHash, product);
            var artifact = new ExportArtifact(product.Identity, physical, product.Size, product.Files.Length,
                result.ManifestHash, EvidenceHash(log.Current), result.Hits, result.Misses);
            Original(log.Current);
            token.ThrowIfCancellationRequested();
            verified?.Invoke(product);
            return log.Step(ExportStep.Staged, artifact: artifact);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return log.Step(e is OperationCanceledException ? ExportStep.Cancelled : ExportStep.Failed, Error(e));
        }
    }

    internal static string ApproveInstall(ExportReceipt candidate)
    {
        if (candidate.Step != ExportStep.Staged) throw new InvalidOperationException("export_candidate_required");
        return WorkflowEvidenceRules.Digest(new { scope = "launch-candidate-switch-launch-installed-v1", candidate.Identity });
    }

    internal static ExportReceipt Install(ExportReceipt review, string approval, ProbeGame probe,
        CancellationToken token, Action<ExportStep>? checkpoint = null)
    {
        if (approval != ApproveInstall(review)) throw new InvalidOperationException("export_install_not_approved");
        var t = review.Target;
        using var log = new ExportJournal(t.Destination, t.ParentIdentity, create: false);
        log.Resume(review);
        bool moved = false, inProbe = false;
        string? operation = null;
        ExportLaunch? before = null, after = null;
        try
        {
            token.ThrowIfCancellationRequested();
            Original(review, true);
            Empty(review.Backup);
            Empty(review.Rejected);
            Candidate(review, review.Staging, exclusive: true);
            Space(t.Destination, 0);
            log.Step(ExportStep.StageLaunch, approval: approval);
            before = probe(review.Staging, log.Current, token);
            token.ThrowIfCancellationRequested();
            if (!before.Passed) throw new IOException("export_stage_launch");
            Candidate(review, review.Staging, exclusive: true);
            log.Step(ExportStep.StageVerified, stage: before);
            checkpoint?.Invoke(log.Current.Step);
            token.ThrowIfCancellationRequested();
            Original(review, true);
            if (t.OldIdentity != null)
            {
                log.Step(ExportStep.BackupIntent);
                Empty(review.Backup);
                Directory.Move(t.Destination, review.Backup);
                moved = true;
                Match(review.Backup, t, t.OldIdentity, t.OldDirectory!);
                log.Step(ExportStep.BackedUp);
                checkpoint?.Invoke(log.Current.Step);
            }
            token.ThrowIfCancellationRequested();
            log.Step(ExportStep.SwitchIntent);
            // A failed first install leaves the same journal step for all three
            // operations. Never guess a file owner or retry an ambiguous move.
            operation = "switch_verify";
            int additionalChecks = RequireSwitchReady(review, token, checkpoint);
            token.ThrowIfCancellationRequested();
            operation = "switch_destination";
            Empty(t.Destination);
            operation = "switch_move";
            Directory.Move(review.Staging, t.Destination);
            moved = true;
            operation = "switch_recheck";
            Candidate(review, t.Destination);
            operation = "switch_record";
            log.Step(ExportStep.Installed, additionalChecks == 0 ? null : $"export_switch_ready_after_{additionalChecks}_rechecks");
            operation = null;
            checkpoint?.Invoke(log.Current.Step);
            token.ThrowIfCancellationRequested();
            log.Step(ExportStep.InstalledLaunch);
            inProbe = true;
            after = probe(t.Destination, log.Current, token);
            inProbe = !after.Exited;
            token.ThrowIfCancellationRequested();
            if (!after.Passed) throw new IOException("export_installed_launch");
            Candidate(review, t.Destination);
            if (t.OldIdentity != null) Match(review.Backup, t, t.OldIdentity, t.OldDirectory!);
            return log.Step(ExportStep.Completed, installed: after);
        }
        catch (Exception failure) when (failure is not OutOfMemoryException)
        {
            string code = Error(failure, operation);
            if (!moved) return log.Step(failure is OperationCanceledException ? ExportStep.Cancelled : ExportStep.Failed,
                code, stage: before);
            if (t.OldIdentity == null || inProbe)
                return log.Step(ExportStep.RecoveryRequired, code, installed: after);
            return Rollback(log, code, after);
        }
    }

    private static ExportReceipt Rollback(ExportJournal log, string diagnostic, ExportLaunch? result)
    {
        var r = log.Current;
        var t = r.Target;
        try
        {
            if (t.OldIdentity == null) throw new IOException("export_first_install");
            Match(r.Backup, t, t.OldIdentity, t.OldDirectory!, true);
            bool replaced = Directory.Exists(t.Destination);
            if (replaced)
            {
                Candidate(r, t.Destination, exclusive: true);
                Empty(r.Rejected);
            }
            else Empty(t.Destination);
            log.Step(ExportStep.RollbackIntent, diagnostic, installed: result);
            if (replaced)
            {
                Directory.Move(t.Destination, r.Rejected);
                Candidate(r, r.Rejected);
                log.Step(ExportStep.Quarantined, diagnostic);
            }
            Match(r.Backup, t, t.OldIdentity, t.OldDirectory!, true);
            Empty(t.Destination);
            Directory.Move(r.Backup, t.Destination);
            Original(r);
            return log.Step(ExportStep.Restored, diagnostic);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return log.Step(ExportStep.RecoveryRequired, Error(error), installed: result);
        }
    }

    internal static IReadOnlyList<ExportRecovery> Inspect(string destination, string projectRoot, Guid project)
    {
        string target = ExportOutput.Check(destination, projectRoot);
        if (!Directory.Exists(Path.GetDirectoryName(ExportJournal.Location(target, Guid.Empty)))) return [];
        using var log = new ExportJournal(target, ExportJournal.Stamp(Path.GetDirectoryName(target)!), create: false);
        return log.History().Where(r => r.RequiresRecovery && r.Target.Project == project)
            .Select(Review).ToArray();
    }

    private static ExportRecovery Review(ExportReceipt r)
    {
        var t = r.Target;
        if (t.OldIdentity == null) return new(r, "first_install_requires_manual_review", null);
        try
        {
            string state;
            if (!Directory.Exists(r.Backup))
            {
                Empty(r.Backup);
                Original(r);
                state = "original_already_present";
            }
            else
            {
                Match(r.Backup, t, t.OldIdentity, t.OldDirectory!, true);
                if (Directory.Exists(t.Destination))
                {
                    Empty(r.Rejected);
                    Candidate(r, t.Destination, exclusive: true);
                    state = "verified_candidate_and_backup";
                }
                else
                {
                    Empty(t.Destination);
                    if (Directory.Exists(r.Rejected)) Candidate(r, r.Rejected);
                    else Candidate(r, r.Staging);
                    state = "verified_backup_and_empty_target";
                }
            }
            return new(r, state, WorkflowEvidenceRules.Digest(new { scope = "restore-previous-v1", r.Identity, state }));
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return new(r, "manual_review_" + Error(e), null);
        }
    }

    internal static ExportReceipt Restore(ExportRecovery review, string approval)
    {
        var r = review.Last;
        var t = r.Target;
        if (!r.RequiresRecovery || review.RestoreApproval == null || review.RestoreApproval != approval)
            throw new InvalidOperationException("export_recovery_not_approved");
        using var log = new ExportJournal(t.Destination, t.ParentIdentity, create: false);
        log.Resume(r);
        if (Review(log.Current) != review) throw new IOException("export_recovery_stale");
        if (review.Finding == "original_already_present")
        {
            log.Step(ExportStep.RollbackIntent, "export_reconfirmed");
            Original(r);
            return log.Step(ExportStep.Restored, "export_reconfirmed");
        }
        return Rollback(log, "export_explicit_recovery", null);
    }
}
