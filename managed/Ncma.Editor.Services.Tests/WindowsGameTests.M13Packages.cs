using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;
using static Ncma.Export.SolverPackagingRules;

internal static partial class WindowsGameTests
{
    private static void CompareProducts(string repository, Example project, string mode, WindowsGameTools tools)
    {
        string source = SourceFingerprint(repository, project.Base);
        var workspace = new GameExportWorkspace(project.Project);
        var options = new ExportOptions("release", project.Target, DisplayName: "Relay 训练场", RuntimeMode: mode);
        var plan = workspace.Preflight(options);
        uint mask = (project.Box ? 1u : 0u) | (project.Flat ? 0u : 2u);
        Check(plan.Physics.Mask == mask && !Directory.Exists(project.Target), "isolated project");
        string user = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NcmaGames", project.ProjectId.ToString("N"), "game");

        bool recovery = mask == 1 && mode == "FrameworkDependent";
        (PackageReview Review, GameArchive Archive) Deliver(ExportReceipt stage, GamePayload payload, bool strict)
        {
            uint binary = strict || mask == 0 ? mask : 3;
            int launches = strict ? (recovery ? 8 : 6) : 3;
            string id = strict ? "selected" : "shared";
            var approved = workspace.ReviewInstall(stage);
            var completed = workspace.InstallAndVerify(approved, default).GetAwaiter().GetResult();
            Check(completed.Step == ExportStep.Completed && completed.CandidateRun?.Passed == true &&
                completed.InstalledRun?.Passed == true, "launch " + JsonSerializer.Serialize(new {
                    completed.Step, completed.Diagnostic, completed.CandidateRun, completed.InstalledRun }));
            var archive = workspace.Archive(completed, default).GetAwaiter().GetResult();
            var result = PackageReview.Open(archive.Zip);
            var row = result.Summary;
            Check(row.Job == completed.Target.Job && row.Product == payload.Identity && row.Mode == mode &&
                row.Files == payload.Files.Length + 1 && row.IndexBytes > 0 && row.Bytes == payload.Size &&
                row.ZipBytes == archive.Bytes && row.ExpandedBytes == row.Bytes &&
                result.Files.Sum(f => f.Bytes) == row.Bytes && result.Files.All(f => f.CompressedBytes.HasValue) &&
                row.LaunchReport == completed.InstalledRun!.ReportHash && row.BuildReport == completed.Artifact!.Evidence &&
                result.Gaps.Count == 0, "inventory, index, run and file correspondence " + string.Join(", ", result.Gaps));
            var installed = PackageReview.Open(project.Target);
            Check(installed.Summary.ZipSha256 == row.ZipSha256 && installed.Summary.LaunchReport == row.LaunchReport &&
                installed.Summary.Job == row.Job, "installed identity");
            Check(row.Required == mask && row.Binary == binary && row.Active == mask && row.PlaneSteps.HasValue &&
                (row.PlaneSteps > 0) == project.Box && row.Coverage.Contains("退出前") &&
                row.Native.Contains("NcmaPhysics.dll") == (mask != 0) && row.RegisteredTypes.Length != 0 &&
                result.SceneTypes.Count > 0 && result.GeneratedTypes.Count > 0, "runtime vs link vs registration");
            Check(result.Files.Count(f => f.Path == Library) == (mask != 0 ? 1 : 0) &&
                result.Files.Any(f => f.Path == BoxLicense) == ((binary & 1) != 0) &&
                result.Files.Any(f => f.Path == JoltLicense) == ((binary & 2) != 0) &&
                result.Files.All(f => f.Category != "来源待核" && !f.Path.EndsWith(".nctrace") &&
                    !f.Path.EndsWith("/solver.json")), "sharing and license closure");
            // The CLR contains System.Net.NetworkInformation.dll. Attribute it to
            // the signed-off runtime package, independently of the game plugin.
            var network = result.Files.Where(f => f.Path.Contains("network", StringComparison.OrdinalIgnoreCase)).ToArray();
            Check(network.All(f => f.Category == ".NET 运行时" &&
                f.Reasons.Any(r => r.Contains("microsoft.netcore.app.runtime.win-x64.") && r.EndsWith("/" + f.Path))) &&
                network.Any(f => f.Path == "System.Net.NetworkInformation.dll") == (mode == "SelfContained"),
                "runtime pack identity vs game.network");
            Check(result.Plugins.Single(x => x.Id == "game.network") is { Selected:false, Packaged:false, Loaded:false },
                "offline runtime");
            foreach (var (plugin, bit) in new[] { (RuntimePhysicsPlan.Box2DPlugin,1u), (RuntimePhysicsPlan.JoltPlugin,2u) })
            {
                bool enabled = (mask & bit) != 0, present = (binary & bit) != 0;
                var module = result.Plugins.Single(m => m.Id == plugin);
                Check(module.Selected == enabled && module.Active == enabled && module.Packaged == present &&
                    module.Loaded == present && module.ExclusionProven == !present &&
                    (!present || enabled || module.Reasons.Any(s => s.Contains("shared_box2d_jolt_binary"))),
                    "module evidence " + JsonSerializer.Serialize(module));
            }
            if (strict && mask is 1 or 2)
                Check(result.Link?.Mask == mask && result.Link.Sha256.ToUpperInvariant() ==
                    result.Files.Single(f => f.Path == Library).Sha256, "actual variant");
            if (!project.Flat) Check(result.Assets.Count > 0, "3D assets are inspectable");
            foreach (var pack in result.Assets.GroupBy(a => a.Container))
            {
                long end = 0, bytes = result.Files.Single(f => f.Path == pack.Key).Bytes;
                var container = File.ReadAllBytes(Path.Combine(archive.Extracted, pack.Key));
                foreach (var asset in pack.OrderBy(a => a.Offset))
                {
                    Check(asset.Offset > 16 && asset.Offset >= end && asset.Bytes > 0 &&
                        Convert.ToHexString(SHA256.HashData(container.AsSpan(asset.Offset,asset.Bytes))) == asset.Sha256,
                        "asset file interval and digest");
                    end = checked((long)asset.Offset + asset.Bytes);
                }
                Check(end == bytes, "payload range");
            }

            var evidence = Directory.CreateDirectory(Path.Combine(project.Base, id)).FullName;
            // The ZIP job can be longer than MAX_PATH. Verify a second, genuinely
            // standalone extraction and launch from its shorter unbound directory.
            string portable = Path.Combine(evidence, "Portable");
            if (Directory.Exists(portable) || File.Exists(portable)) throw new IOException("portable_exists");
            Directory.CreateDirectory(portable);
            using (var zip = File.OpenRead(archive.Zip))
            {
                Check(Convert.ToHexString(SHA256.HashData(zip)) == archive.Sha256, "archive changed");
                zip.Position = 0;
                GameArchiveWriter.Extract(zip, payload, portable, default);
            }
            var detached = PackageReview.Open(portable);
            Check(detached.Summary.Product == row.Product && detached.Summary.LaunchReport == null &&
                detached.Summary.Job == null && detached.Plugins.All(m => !m.ExclusionProven && m.Loaded == null),
                "standalone folder must retain unknowns");
            RunRelocated(evidence, project.ProjectId, "release", payload, portable, user, false,
                (game, ticks) =>
                {
                    Check(game.GetProperty("binarySolvers").GetUInt32() == binary &&
                        game.GetProperty("activeSolvers").GetUInt32() == mask &&
                        game.GetProperty("planeSteps").GetUInt64() == (project.Box ? ticks : 0) &&
                        game.GetProperty("cuesPlayed").GetUInt64() > 0, id + " relocated workload");
                    byte[] data = File.ReadAllBytes(Path.Combine(user, "Saves", "slot-00.sav"));
                    Check(data.Length == 33 && data[32] == launches &&
                        SHA256.HashData(data.AsSpan(32)).AsSpan().SequenceEqual(data.AsSpan(0,32)), id + " save continuity");
                }, root => { if (strict) Replay(project, payload, root); });
            return (result, archive);
        }

        var shared = Build(workspace, plan, tools);
        var original = Inspect(project, mode, shared);
        var baseline = Deliver(shared, original, false);
        var selected = tools with { Solvers = SolverPackaging.SelectedOnly };
        plan = workspace.Preflight(options);
        Check(plan.Previous?.Identity == original.Identity, "expected previous game");
        if (mask is 1 or 2) RefuseSolverMismatch(project, tools, plan.Physics);
        var cold = Build(workspace, plan, selected);
        var first = Inspect(project, mode, cold);
        var staged = PackageReview.Open(cold.Staging);
        Check(cold.Artifact!.CacheMisses > 0 && cold.Artifact.CacheHits == 0 &&
            staged.Summary.LaunchReport == null && staged.Plugins.All(m => !m.ExclusionProven && m.Loaded == null),
            "cache key and no exclusion claims before launch");
        var samePlan = workspace.Preflight(options);
        Check(plan.Hash == samePlan.Hash && GamePayload.Verify(project.Target).Identity == original.Identity,
            "preparing a candidate cannot change the installed product");
        var warm = Build(workspace, samePlan, selected);
        var reused = Inspect(project, mode, warm);
        Check(cold.Target.Job != warm.Target.Job && first.Identity == reused.Identity &&
            warm.Artifact!.CacheMisses == 0 && warm.Artifact.CacheHits == cold.Artifact.CacheMisses,
            "warm identity differs: " + string.Join(", ", first.Files.Except(reused.Files).Select(f => f.Path)));
        // Both candidates target the same installed directory. Prove the original directory
        // really returns and still runs before switching it a second time with the warm build.
        if (recovery) VerifyRestoration(project, user, original, cold);
        var candidate = Deliver(warm, reused, true);
        var delta = new PackageComparison(PackageReview.Open(baseline.Archive.Extracted), candidate.Review);
        Check(delta.SameDelivery && delta.SameContent && delta.A.Summary.Job == baseline.Review.Summary.Job &&
            delta.A.Summary.ZipSha256 == baseline.Review.Summary.ZipSha256 &&
            delta.A.SelectionKey != delta.B.SelectionKey && delta.Delta == reused.Size - original.Size &&
            delta.ArchiveDelta == candidate.Archive.Bytes - baseline.Archive.Bytes &&
            delta.Changes.Sum(d => d.Delta) == delta.Delta, "covered package totals");
        Check(delta.Overview()[0].StartsWith("目录差 (B - A)  ", StringComparison.Ordinal),
            "package delta direction must be legible with the editor font");
        int index = mask == 0 ? 0 : delta.Changes.ToList().FindIndex(c => c.File == Library);
        Check(index >= 0 && delta.Select(PackageFilter.Native).Length != 0, "native file selection");
        if (mask is 1 or 2)
        {
            var binary = delta.Changes[index];
            Check(binary.State == "变化" && binary.OldHash != binary.NewHash &&
                delta.Changes.Single(c => c.File == (mask == 1 ? JoltLicense : BoxLicense)).State == "移除",
                "changed binary and corresponding license");
        }
        string report = Path.Combine(project.Base, "package-review");
        delta.Export(report + ".md", index);
        delta.Export(report + ".json", index);
        Check(!File.ReadAllText(report + ".md").Contains(project.Base) &&
            !File.ReadAllText(report + ".json").Contains(JsonSerializer.Serialize(project.Base)[1..^1]),
            "private path in report");
        using var output = File.Open(Path.Combine(project.Base, "m13-package.json"), FileMode.CreateNew);
        JsonSerializer.Serialize(output, new
        {
            Schema = 1, Source = source, Mode = mode, Mask = mask, Cold = cold.Artifact, Warm = warm.Artifact,
            A = baseline.Archive, B = candidate.Archive, delta.Delta, delta.ArchiveDelta,
            delta.SameDelivery, delta.SameContent, CacheIdentity = first.Identity == reused.Identity
        });
        Console.WriteLine($"M13  mask {mask}  directory {delta.Delta:+#;-#;0} B  ZIP {delta.ArchiveDelta:+#;-#;0} B  {report}");
    }

    private static void VerifyRestoration(Example project, string user, GamePayload original, ExportReceipt cold)
    {
        const string fault = "m13_injected_start_failure";
        string Save(int expected)
        {
            byte[] data = File.ReadAllBytes(Path.Combine(user, "Saves", "slot-00.sav"));
            Check(data.Length == 33 && data[32] == expected &&
                SHA256.HashData(data.AsSpan(32)).AsSpan().SequenceEqual(data.AsSpan(0,32)), "restored save continuity");
            return Convert.ToHexString(SHA256.HashData(data));
        }
        string prior = Save(3);
        string? beforeSwitch = null;
        var result = ExportTransaction.Install(cold, ExportTransaction.ApproveInstall(cold), (path, receipt, token) =>
        {
            if (receipt.Step == ExportStep.StageLaunch)
            {
                var stage = GameHostCommand.Probe(path, receipt, token);
                beforeSwitch = Save(4);
                return stage;
            }
            Check(receipt.Step == ExportStep.InstalledLaunch && path == project.Target &&
                GamePayload.Verify(path).Identity == cold.Artifact!.Identity, "strict candidate installed before fault");
            // Inject a failed start at the process boundary. No installed PID or fabricated run report.
            return new(0, true, null, 0, 0, fault, null, 0);
        }, default);
        string after = Save(4);
        Check(result.Step == ExportStep.Restored && result.CandidateRun?.Passed == true &&
            result.InstalledRun?.Reason == fault && beforeSwitch == after && prior != after &&
            GamePayload.Verify(project.Target).Identity == original.Identity &&
            GamePayload.Verify(result.Rejected).Identity == cold.Artifact!.Identity,
            "same directory and same save after failed switch");
        string folder = Directory.CreateDirectory(Path.Combine(project.Base, "restored")).FullName;
        RunRelocated(folder, project.ProjectId, "release", original, project.Target, user, false,
            (game, ticks) => Check(game.GetProperty("binarySolvers").GetUInt32() == 3 &&
                game.GetProperty("planeSteps").GetUInt64() == ticks, "restored shared workload"), _ => {});
        using var file = File.Open(Path.Combine(folder, "recovery.json"), FileMode.CreateNew);
        JsonSerializer.Serialize(file, new
        {
            cold.Target.Job, Original = original.Identity, Rejected = cold.Artifact!.Identity, Prior = prior,
            BeforeSwitch = beforeSwitch, After = after, Continued = Save(5), Fault = fault, Step = result.Step.ToString()
        });
    }

    private static void RefuseSolverMismatch(Example project, WindowsGameTools tools, RuntimePhysicsPlan physics)
    {
        var original = WindowsGameSdk.Open(tools.Kit, Path.GetDirectoryName(project.Project)!, project.Target);
        string name = physics.Box2D ? "box2d" : "Jolt";
        string path = Binary(name), record = Proof(name);
        string other = Binary(physics.Box2D ? "Jolt" : "box2d");
        void RejectMutation(string reason, Action<Dictionary<string,byte[]>> change)
        {
            var copy = new Dictionary<string,byte[]>(original.Files);
            change(copy);
            try { Select(new GameKit(original.Root, copy, original.Hash, original.Physical), physics, SolverPackaging.SelectedOnly); }
            catch (InvalidDataException e) when (e.Message.StartsWith(reason, StringComparison.Ordinal)) { return; }
            throw new InvalidDataException("accepted unproven variant: " + reason);
        }
        RejectMutation("export_solver_required", files => { files.Remove(path); files.Remove(record); });
        RejectMutation("export_solver_incomplete", files => files.Remove(record));
        RejectMutation("export_solver_license", files => files.Remove(physics.Box2D ? BoxLicense : JoltLicense));
        RejectMutation("export_solver_provenance", files => files[path] = files[other]);
        RejectMutation("export_solver_provenance", files =>
        {
            files[path] = files[Library];
            var old = JsonSerializer.Deserialize<SolverProof>(files[record])!;
            files[record] = JsonSerializer.SerializeToUtf8Bytes(old with { Sha256 = CookGraph.Hash(files[path]) });
        });
    }
}
