using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;

internal static partial class WindowsGameTests
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    private static void Reject(Action action, string label)
    {
        try { action(); }
        catch (InvalidOperationException) { return; }
        throw new Exception("accepted stale review: " + label);
    }

    internal static int Run(string[] args)
    {
        if (args.Length != 9 || args[3] is not ("FrameworkDependent" or "SelfContained") ||
            (args[2] is "--m12-game-tests" or "--m13-game-tests" ? args[4] is not ("Console" or "Guard") :
             args[2] == "--m11-game-tests" ? args[4] != "Prefabs" :
             args[2] == "--m10-game-tests" ? args[4] != "Starter" :
                args[4] is not ("Flat" or "FlatBox" or "Action" or "ActionBoth"))) return 2;
        string repo = Path.GetFullPath(args[0]), mode = args[3], sample = args[4];
        bool profile = args[2] == "--m13-game-tests";
        bool compare = args[2] == "--m13-pack-tests";
        bool soak = args[2] == "--windows-game-soak";
        bool refusals = args[2] == "--windows-game-refusals";
        if (refusals && sample != "Flat") return 2;
        if (soak && (mode != "SelfContained" || sample != "ActionBoth")) return 2;
        string dir = Path.Combine(repo, "out", "verification", "m9w", Guid.NewGuid().ToString("N")[..16]);
        if (Directory.Exists(dir)) throw new IOException("run_exists");
        Directory.CreateDirectory(dir);
        Console.WriteLine($"Windows game evidence: {dir}");
        string kit = Path.Combine(dir, "sdk");
        string? feed = args[8] == "cache" ? null : Path.GetFullPath(args[8]);
        bool flat = sample.StartsWith("Flat", StringComparison.Ordinal);
        bool box = sample is "FlatBox" or "ActionBoth";
        return CaseHarness.Run((profile || compare ? "M13 " : sample is "Console" or "Guard" ? "M12 " : sample == "Prefabs" ? "M11 " : sample == "Starter" ? "M10 " : "M9 ") + mode + " " + sample, Cases());
        IEnumerable<(string, Action)> Cases()
        {
            yield return ("capture approved player SDK and validate entry inventory", () =>
            {
                var hash = WindowsGameSdk.Create(Path.Combine(repo, "managed", "Ncma.Player.App"),
                    Path.GetFullPath(args[5]), Path.GetFullPath(args[6]), Path.GetFullPath(args[7]), kit);
                Console.WriteLine("SDK: " + hash);
                Check(hash == CookGraph.Hash(File.ReadAllBytes(Path.Combine(kit, WindowsGameSdk.Index))), "kit digest");
            });
            if (sample is "Console" or "Guard")
            {
                yield return ("F01-F08 staged preview, relocation, transitions, restart, recovery and route evidence",
                    () => M12Product(repo,new Example(repo,dir,kit,sample == "Console",false,levels:true),mode,new(kit,feed),profile));
                yield break;
            }
            if (sample == "Prefabs")
            {
                yield return ("B08 isolated Player keeps both updated meshes and the local material, without author data",
                    () => M11Product(dir,mode,new(kit,feed)));
                yield break;
            }
            if (sample == "Starter")
            {
                yield return ("A07 + A08 from an empty folder to two independent Windows products, ZIP, movement, recovery",
                    () => M10Products(dir,mode,new(kit,feed)));
                if (mode == "FrameworkDependent")
                    yield return ("A03, A04, A06, A07 from New Project to both ZIPs via editor control events",
                        () => WorkspaceStyleTests.AuthoringMenus(dir,kit));
                yield break;
            }
            if (compare)
            {
                yield return ("P07/P08 shared vs selected, ZIP, link audit, module snapshots, deterministic warm build",
                    () => CompareProducts(repo, new Example(repo, dir, kit, flat, box), mode, new(kit, feed)));
                yield break;
            }
            if (refusals)
            {
                yield return ("reject dynamic VC runtime before creating an SDK", () =>
                    NativeDependencyRefusal(kit, dir, Path.GetFullPath(args[1]), create: true));
                yield return ("reject dynamic VC runtime in a re-indexed SDK", () =>
                    NativeDependencyRefusal(kit, dir, Path.GetFullPath(args[1]), create: false));
                yield return ("independent shipping startup refusals", () =>
                    Refusals(new Example(repo, dir, kit, flat, box), mode, new(kit, feed), Path.GetFullPath(args[1])));
                yield break;
            }
            yield return ("offline build, package audit, three launches, saves, ZIP and cold/warm cook", () =>
                Product(new Example(repo, dir, kit, flat, box), mode, new(kit, feed), soak));
        }
    }

    private static ExportReceipt Build(GameExportWorkspace session, ExportPlan plan, WindowsGameTools tools)
    {
        Check(plan.CanBuild && plan.RequiresScriptCompilation, string.Join("; ", plan.Diagnostics) + " expected script review");
        var review = session.ReviewOffline(tools);
        Reject(() => session.PrepareOffline(review with { }), "dependencies");
        var operation = session.PrepareOffline(review);
        var started = Stopwatch.StartNew();
        string? phase = null;
        bool compiled = false;
        try
        {
            while (!operation.Result.IsCompleted)
            {
                if (phase != operation.Phase)
                {
                    phase = operation.Phase;
                    Console.WriteLine($"  {started.ElapsedMilliseconds} ms {phase}");
                }
                if (operation.Waiting is { } info)
                {
                    Check(!compiled && info.PlanHash == plan.Hash && info.Preparation.Length == 64, "build review");
                    Reject(() => operation.ApproveBuild(info with { }), "compilation");
                    operation.ApproveBuild(info);
                    Reject(() => operation.ApproveBuild(info), "compile replay");
                    compiled = true;
                }
                Thread.Sleep(25);
            }
        }
        finally
        {
            if (!operation.Result.IsCompleted)
            {
                operation.Cancel();
                _ = operation.Result.GetAwaiter().GetResult();
            }
        }
        var staged = operation.Result.GetAwaiter().GetResult();
        Console.WriteLine($"  {staged.Step} {staged.Diagnostic} {staged.Folder}");
        Check(compiled && staged.Step == ExportStep.Staged && staged.Artifact is not null &&
            staged.Target.Plan == plan.Hash && staged.CandidateRun is null && staged.InstalledRun is null, "staging " + staged.Diagnostic);
        return staged;
    }

    private static GamePayload Inspect(Example project, string mode, ExportReceipt result)
    {
        var product = ExportTransaction.Candidate(result, result.Staging);
        var game = GameContent.Read(File.ReadAllBytes(Path.Combine(result.Staging, GameContent.FileName)),
            result.Artifact!.Manifest, product);
        var paths = product.Files.Select(f => f.Path).ToHashSet(StringComparer.Ordinal);
        Check(game.Identity.ProjectId == project.ProjectId && game.Identity.RuntimeMode == mode &&
              game.Identity.PlanHash == result.Target.Plan && game.Scripts.SequenceEqual(["Relay.Session"]) &&
              game.Resources.Count(r => r.Kind == "Ui") == 1 && game.Resources.Any(r => r.Key == "tap") &&
              game.Resources.Any(r => r.Key == "channel") && game.Resources.All(r => r.Key != "not-selected"),
            "manifest/linked Behaviour/dynamic assets");
        Check(paths.Contains("NcmaPlayer.exe") && paths.Contains("Game.Logic.dll") &&
              paths.Contains("plugins/NcmaText.dll") &&
              (paths.Contains("coreclr.dll") == (mode == "SelfContained")) &&
              (paths.Contains("hostfxr.dll") == (mode == "SelfContained")), "apphost closure");
        Check(paths.Contains("plugins/NcmaPhysics.dll") == (project.Box || !project.Flat) &&
            game.Box2D == project.Box && game.Jolt == !project.Flat, "physics selection");
        Check(paths.Contains("plugins/NcmaAnimationKernel.dll") == !project.Flat &&
            (game.Display.View == "Flat2D") == project.Flat &&
            (game.Shadows is not null) == !project.Flat &&
            (game.Display.Camera != null) == !project.Flat, "renderer selection");
        Check(!paths.Any(p => Path.GetExtension(p) is ".cs" or ".ps1" or ".fbx" or ".ncmaanim" or ".ncmaui" or
            ".ncmascene" or ".nca" or ".ncmeta" or ".nupkg" or ".pdb" or ".py" ||
            p.Contains("Ncma.Editor", StringComparison.OrdinalIgnoreCase) || p.Contains("Ncma.Ai", StringComparison.OrdinalIgnoreCase) ||
            p.Contains("NcmaImport", StringComparison.OrdinalIgnoreCase) || p.Contains("Ncma.CodeGen", StringComparison.OrdinalIgnoreCase)),
            "tool/source leak");
        return product;
    }

    private static void Product(Example project, string mode, WindowsGameTools locations, bool soak)
    {
        var workspace = new GameExportWorkspace(project.Project);
        var options = new ExportOptions("release", project.Target, DisplayName: "Relay 训练场", RuntimeMode: mode);
        var plan = workspace.Preflight(options);
        Check(!Directory.Exists(project.Target) && plan.Physics.Box2D == project.Box &&
            plan.Physics.Jolt == !project.Flat, "preflight isolation");
        var cold = Build(workspace, plan, locations);
        var product = Inspect(project, mode, cold);
        Reject(() => workspace.DescribeBuild(cold with { }), "copied build observation");
        var evidence = workspace.DescribeBuild(cold);
        var manager = new PluginSettingsSession(project.Project);
        Check(!manager.TryObserveExport(evidence), "unscanned plugin settings");
        manager.Scan();
        Reject(() => manager.ObserveBuild(evidence.Build), "unverified script domain without sealed evidence");
        Check(manager.TryObserveExport(evidence) && manager.Build?.BuildId == cold.Target.Job &&
            evidence.Payload == product.Identity && manager.Runtime == null && manager.Build.Rows.Length == plan.Plugins.Length &&
            manager.Build.Rows.All(row => row.Packaged == true && row.Compilation == PluginCompilation.Precompiled),
            "verified build must not imply runtime activation");
        Check(!manager.Saved.IsConsistent && !manager.CanApply, "build must not authorize an edit");
        Check(!Directory.Exists(project.Target) && cold.Artifact!.CacheHits == 0, "cold build leaked or reused cache");
        var approval = workspace.ReviewInstall(cold);
        Reject(() => workspace.InstallAndVerify(approval with { }, default), "install");
        var receipt = workspace.InstallAndVerify(approval, default).GetAwaiter().GetResult();
        Console.WriteLine($"  {receipt.Step} {receipt.Diagnostic} {receipt.Identity}");
        Check(receipt.Step == ExportStep.Completed && receipt.CandidateRun?.Passed == true &&
            receipt.InstalledRun?.Passed == true && receipt.CandidateRun.ReportHash != receipt.InstalledRun.ReportHash,
            "two distinct runs: " + JsonSerializer.Serialize(new { receipt.Diagnostic, receipt.CandidateRun, receipt.InstalledRun }));
        Reject(() => workspace.InstallAndVerify(approval, default), "install replay");
        Check(workspace.ReviewRecovery(project.Target) == null, "complete journal pending");
        var archive = workspace.Archive(receipt, default).GetAwaiter().GetResult();
        Check(archive.Bytes > 0 && archive.Files == product.Files.Length + 1 && archive.Payload == product.Identity &&
              GamePayload.Verify(archive.Extracted, project.ProjectId, "release").Identity == product.Identity, "expanded inventory");

        string user = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NcmaGames", project.ProjectId.ToString("N"), "game");
        byte[] save = File.ReadAllBytes(Path.Combine(user, "Saves", "slot-00.sav"));
        Check(save.Length == 33 && save[32] == 2 && SHA256.HashData(save.AsSpan(32)).AsSpan().SequenceEqual(save.AsSpan(0, 32)),
            "user save continuity");
        foreach (var execution in new[] { receipt.CandidateRun!, receipt.InstalledRun! })
        {
            string report = Directory.EnumerateFiles(Path.Combine(user, "Logs"), $"player-{execution.ProcessId}-*.json")
                .Single(file => CookGraph.Hash(File.ReadAllBytes(file)) == execution.ReportHash);
            using var json = JsonDocument.Parse(File.ReadAllBytes(report));
            var game = json.RootElement.GetProperty("game");
            uint chosen = (project.Box ? 1u : 0) | (project.Flat ? 0u : 2u);
            Check(game.GetProperty("allowedSolvers").GetUInt32() == chosen &&
                game.GetProperty("activeSolvers").GetUInt32() == chosen &&
                game.GetProperty("planeSteps").GetUInt64() == (project.Box ? json.RootElement.GetProperty("tick").GetUInt64() : 0) &&
                game.GetProperty("planeBodies").GetInt32() == (project.Box ? 2 : 0), "solver activation");
            Check(game.GetProperty("cadence").GetProperty("samples").GetUInt64() >= 2, "frame observation");
            Check(game.GetProperty("savesCommitted").GetInt64() > 0 && game.GetProperty("cuesPlayed").GetInt64() > 0 &&
                game.GetProperty("cuesDropped").GetInt64() == 0, "save or delivered audio missing");
        }

        var next = workspace.Preflight(options);
        Check(next.Previous?.Identity == product.Identity, "previous inventory");
        var warm = Build(workspace, next, locations);
        Reject(() => workspace.DescribeBuild(cold), "previous build observation");
        var reused = Inspect(project, mode, warm);
        static string[] Content(GamePayload p) => p.Files.Where(f => f.Path.StartsWith("assets/", StringComparison.Ordinal) ||
            f.Path.StartsWith("scenes/", StringComparison.Ordinal)).Select(f => f.Path + ":" + f.Sha256).Order(StringComparer.Ordinal).ToArray();
        Check(Content(reused).SequenceEqual(Content(product)) && warm.Artifact!.CacheMisses == 0 &&
            warm.Artifact.CacheHits == cold.Artifact!.CacheMisses && warm.Artifact.CacheHits > 0, "warm cache divergence");
        Check(GamePayload.Verify(project.Target).Identity == product.Identity, "warm build replaced installed game");
        Console.WriteLine($"game: {project.Target}\nzip: {archive.Zip}\nuser: {user}\nsize: {product.Size} B\ncache hits: {warm.Artifact!.CacheHits}");
        Relocated(project, product, archive.Extracted, user, soak);
    }
}
