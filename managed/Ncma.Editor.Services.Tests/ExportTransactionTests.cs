using System.Security.Cryptography;
using Ncma.Application;
using Ncma.Assets;
using Ncma.Editor.Services;
using Ncma.Export;

internal static class ExportTransactionTests
{
    private static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data));
    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Export transaction assertion");
    }
    private static void Reject(Action run)
    {
        try { run(); } catch (Exception e) when (e is IOException or InvalidOperationException or InvalidDataException) { return; }
        throw new Exception("Expected guarded refusal");
    }

    // Structural fault injection only. No sentinels are loaded, launched or credited as a Windows smoke run.
    private static ExportReceipt Stage(ColdCookTests.Fixture f, CancellationToken token = default)
    {
        var host = new GameExportWorkspace(f.Project);
        var plan = host.Preflight(new("release", f.Target));
        _ = host.Consume(plan, plan.Hash);
        ExportReceipt r = ExportTransaction.Build(plan, Hash([1]), Hash([2]), (paths, _) =>
        {
            using var writer = new CookFiles(paths.Payload, GamePayload.MaxTotal);
            string Put(string key, byte value) { writer.Put(key, [value]); return Hash([value]); }
            Put(ExportTransaction.Executable, 1);
            Put("plugins/NcmaPlatform.dll", 2);
            Put("plugins/NcmaRenderer.dll", 3);
            const string scene = "scenes/scene-000.ncruntime", shader = "assets/shaders/flat.ncshader";
            var content = new GameContent(1, new(f.Id, "release", plan.Hash, "试验", "1.0.0", "game", "Release", "FrameworkDependent"),
                new(640, 480, false, "Low", "Flat2D", null, null, 30), 0,
                [new(scene, Put(scene, 4), 0)], [], Put("assets/packages.index", 5),
                new ShaderPackageSelection(2, [new(shader, Put(shader, 6), "Flat2D", false, false)]),
                null, null, false, false, [.. plan.Modules.Select(m => m.Key).Order(StringComparer.Ordinal)], []);
            byte[] manifest = content.Encode();
            writer.Put(GameContent.FileName, manifest);
            File.WriteAllText(paths.Evidence, "{}");
            return new(Hash(manifest), 1, 2);
        }, token);
        if (r.Step == ExportStep.Failed) throw new IOException("Stage: " + r.Diagnostic);
        return r;
    }

    private static ExportLaunch Passed(string path, ExportReceipt r, CancellationToken token)
    {
        Check(GamePayload.Verify(path).Identity == r.Artifact!.Identity);
        return new(1, true, 0, 2, 1, "window_closed", Hash([3]), 12);
    }

    private static ExportReceipt Install(ExportReceipt r, ProbeGame? probe = null,
        CancellationToken token = default, Action<ExportStep>? checkpoint = null)
        => ExportTransaction.Install(r, ExportTransaction.ApproveInstall(r), probe ?? Passed, token, checkpoint);

    private static GamePayload Old(ColdCookTests.Fixture f)
    {
        Directory.CreateDirectory(f.Target);
        File.WriteAllText(Path.Combine(f.Target, "prior.dat"), "existing");
        return GamePayload.Seal(f.Target, f.Id, "release", Hash([9]), []);
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("pre-cancel, insufficient disk and no silent installation", () =>
        {
            var f = new ColdCookTests.Fixture(output);
            Reject(() => ExportTransaction.RequireSpace(60, 100));
            var cancel = Stage(f, new(true));
            Check(cancel.Step == ExportStep.Cancelled && !Directory.Exists(f.Target));
            var staged = Stage(f);
            Check(staged.Step == ExportStep.Staged && !Directory.Exists(f.Target));
            Reject(() => ExportTransaction.Install(staged, Hash([4]), Passed, default));
            Check(Install(staged, token: new(true)).Step == ExportStep.Cancelled);
            Reject(() => Install(staged));
        });
        yield return ("verified dual launch, rollback copy and one-use review", () =>
        {
            var f = new ColdCookTests.Fixture(output);
            var old = Old(f);
            var stage = Stage(f);
            var done = Install(stage);
            Check(done.Step == ExportStep.Completed && done.CandidateRun!.Passed && done.InstalledRun!.Passed);
            Check(GamePayload.Verify(done.Backup).Identity == old.Identity &&
                GamePayload.Verify(f.Target).Identity == stage.Artifact!.Identity);
            Reject(() => Install(stage));
        });
        yield return ("locked old payload or changed candidate keeps original", () =>
        {
            var f = new ColdCookTests.Fixture(output);
            var old = Old(f);
            var r = Stage(f);
            using (File.Open(Path.Combine(f.Target, "prior.dat"), FileMode.Open, FileAccess.Read, FileShare.Read))
                Check(Install(r).Step == ExportStep.Failed);
            var changed = Stage(f);
            File.AppendAllText(Path.Combine(changed.Staging, ExportTransaction.Executable), "!");
            Check(Install(changed).Step == ExportStep.Failed && GamePayload.Verify(f.Target).Identity == old.Identity);
        });
        yield return ("switch recheck reports a sharing failure without disclosing the path or moving the candidate", () =>
        {
            var f = new ColdCookTests.Fixture(output);
            var staged = Stage(f);
            FileStream? held = null;
            try
            {
                var result = Install(staged, checkpoint: step =>
                {
                    if (step == ExportStep.StageVerified)
                        held = File.Open(Path.Combine(staged.Staging, ExportTransaction.Executable),
                            FileMode.Open, FileAccess.Read, FileShare.Read);
                });
                Check(result.Step == ExportStep.Failed && result.Diagnostic == "export_switch_verify_io_80070020" &&
                      result.CandidateRun?.Passed == true && result.InstalledRun is null &&
                      Directory.Exists(staged.Staging) && !Directory.Exists(f.Target));
            }
            finally { held?.Dispose(); }
            Check(GamePayload.Verify(staged.Staging).Identity == staged.Artifact!.Identity);
        });
        foreach (string variant in new[] { "released", "cancelled", "changed", "target_taken" })
            yield return ("read-only switch wait / " + variant, () =>
            {
                var f = new ColdCookTests.Fixture(output);
                var stage = Stage(f);
                string file = Path.Combine(stage.Staging, ExportTransaction.Executable);
                using var cancellation = new CancellationTokenSource();
                int waits = 0, launches = 0, installed = 0;
                FileStream? blocker = null;
                try
                {
                    var result = Install(stage, (path, r, ct) =>
                    {
                        ++launches;
                        return Passed(path, r, ct);
                    }, cancellation.Token, step =>
                    {
                        if (step == ExportStep.StageVerified)
                            blocker = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.Read);
                        if (step == ExportStep.SwitchIntent)
                        {
                            ++waits;
                            blocker!.Dispose();
                            blocker = null;
                            if (variant == "cancelled") cancellation.Cancel();
                            if (variant == "changed") File.AppendAllText(file, "changed after initial verification");
                            if (variant == "target_taken") Directory.CreateDirectory(f.Target);
                        }
                        if (step == ExportStep.Installed) ++installed;
                    });
                    Check(waits == 1 && result.CandidateRun?.Passed == true);
                    if (variant == "released")
                    {
                        Check(launches == 2 && installed == 1 && result.Step == ExportStep.Completed &&
                            GamePayload.Verify(f.Target).Identity == stage.Artifact!.Identity);
                        Check(Directory.GetFiles(Path.Combine(stage.Folder, "journal"), "*.json")
                            .Count(p => File.ReadAllText(p).Contains("export_switch_ready_after_", StringComparison.Ordinal)) == 1);
                    }
                    else
                    {
                        Check(launches == 1 && installed == 0 && result.InstalledRun is null &&
                            result.Step == (variant == "cancelled" ? ExportStep.Cancelled : ExportStep.Failed) &&
                            Directory.Exists(stage.Staging) && !Directory.Exists(stage.Rejected));
                        if (variant == "target_taken")
                            Check(result.Diagnostic == "export_path_occupied" && !Directory.EnumerateFileSystemEntries(f.Target).Any());
                        else Check(!Directory.Exists(f.Target));
                        if (variant == "changed") Check(result.Diagnostic == nameof(InvalidDataException));
                    }
                }
                finally { blocker?.Dispose(); }
            });
        yield return ("cancel after backup or install restores only verified prior", () =>
        {
            foreach (var point in new[] { ExportStep.BackedUp, ExportStep.Installed })
            {
                var f = new ColdCookTests.Fixture(output);
                var old = Old(f);
                using var cancel = new CancellationTokenSource();
                var r = Install(Stage(f), token: cancel.Token, checkpoint: step => { if (step == point) cancel.Cancel(); });
                Check(r.Step == ExportStep.Restored && GamePayload.Verify(f.Target).Identity == old.Identity);
                Check(Directory.Exists(point == ExportStep.BackedUp ? r.Staging : r.Rejected));
            }
        });
        yield return ("failed launch after switch: rollback or first install recovery", () =>
        {
            foreach (bool first in new[] { true, false })
            {
                var f = new ColdCookTests.Fixture(output);
                var old = first ? null : Old(f);
                var r = Install(Stage(f), (path, receipt, ct) =>
                    path != f.Target ? Passed(path, receipt, ct) : new(2, true, 3, 0, 0, "fault", null, 1));
                Check(r.Step == (first ? ExportStep.RecoveryRequired : ExportStep.Restored));
                if (first) Check(ExportTransaction.Inspect(f.Target, Path.GetDirectoryName(f.Project)!, f.Id).Single().RestoreApproval == null);
                else Check(GamePayload.Verify(f.Target).Identity == old!.Identity);
            }
        });
        yield return ("interrupted backup is reconciled with a separate approval", () =>
        {
            var f = new ColdCookTests.Fixture(output);
            var old = Old(f);
            var r = Stage(f);
            using (var journal = new ExportJournal(f.Target, r.Target.ParentIdentity, false))
            {
                journal.Resume(r);
                journal.Step(ExportStep.StageLaunch, approval: ExportTransaction.ApproveInstall(r));
                journal.Step(ExportStep.StageVerified, stage: Passed(r.Staging, r, default));
                journal.Step(ExportStep.BackupIntent);
                Directory.Move(f.Target, r.Backup);
            }
            var review = ExportTransaction.Inspect(f.Target, Path.GetDirectoryName(f.Project)!, f.Id).Single();
            Check(review.RestoreApproval != null && !Directory.Exists(f.Target));
            Reject(() => ExportTransaction.Restore(review, Hash([0])));
            Check(ExportTransaction.Restore(review, review.RestoreApproval!).Step == ExportStep.Restored);
            Check(GamePayload.Verify(f.Target).Identity == old.Identity);
            Reject(() => ExportTransaction.Restore(review, review.RestoreApproval!));
        });
        yield return ("external edit survives failure and blocks recovery; broken journal refused", () =>
        {
            var f = new ColdCookTests.Fixture(output);
            var old = Old(f);
            var r = Install(Stage(f), (path, receipt, ct) =>
            {
                var result = Passed(path, receipt, ct);
                if (path == f.Target) File.WriteAllText(Path.Combine(path, "external.txt"), "keep");
                return result;
            });
            Check(r.Step == ExportStep.RecoveryRequired && GamePayload.Verify(r.Backup).Identity == old.Identity);
            Check(File.ReadAllText(Path.Combine(f.Target, "external.txt")) == "keep");
            var review = ExportTransaction.Inspect(f.Target, Path.GetDirectoryName(f.Project)!, f.Id).Single();
            Check(review.RestoreApproval is null);
            File.AppendAllText(Path.Combine(r.Folder, "journal", "001.json"), " ");
            Reject(() => ExportTransaction.Inspect(f.Target, Path.GetDirectoryName(f.Project)!, f.Id));
        });
    }
}
