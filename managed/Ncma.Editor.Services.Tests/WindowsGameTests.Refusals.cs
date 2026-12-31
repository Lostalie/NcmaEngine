using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;

internal static partial class WindowsGameTests
{
    private enum BadStart { DevelopmentArgs, MissingRenderer, DamagedScene, ReindexedContent, IncompatibleAbi }

    // Exercise both trust boundaries with an actual /MD or /MDd build from the
    // test tree. Neither the original SDK nor the approved runtime is mutated.
    private static void NativeDependencyRefusal(string source, string folder, string testOutput, bool create)
    {
        string control = Path.GetFullPath(Path.Combine(testOutput, "..", "m2", "fixtures", "NcmaFixtureWrongMajor.dll"));
        string project = Path.Combine(folder, "project");
        string target = Path.Combine(folder, "target");
        string root = Path.Combine(folder, create ? "dynamic-assets" : "dynamic-sdk");
        string output = Path.Combine(folder, "unexpected-sdk");
        var good = WindowsGameSdk.Open(source, project, target);
        var files = new Dictionary<string, byte[]>(good.Files, StringComparer.Ordinal)
        {
            ["plugins/NcmaRenderer.dll"] = File.ReadAllBytes(control)
        };
        if (!create) files.Add(WindowsGameSdk.Index, GameKit.Inventory(files));
        foreach (var (name, bytes) in files)
        {
            string relative = name;
            if (create)
            {
                if (name.StartsWith("import/", StringComparison.Ordinal)) relative = "tools/import-worker/" + name[7..];
                else if (name.Split('/')[0] is not ("assets" or "licenses" or "plugins")) continue;
            }
            string path = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var writer = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            writer.Write(bytes);
        }
        try
        {
            if (create)
                WindowsGameSdk.Create(Path.Combine(source, "host"), Path.Combine(source, "lib"),
                    Path.Combine(source, "analyzers"), root, output);
            else WindowsGameSdk.Open(root, project, target);
        }
        catch (InvalidDataException e) when (e.Message.StartsWith("export_sdk_native_dependency:NcmaRenderer.dll:", StringComparison.Ordinal))
        {
            string outside = e.Message.Split(':')[^1].ToUpperInvariant();
            Check(outside.StartsWith("MSVCP", StringComparison.Ordinal) || outside.StartsWith("VCRUNTIME", StringComparison.Ordinal) ||
                outside.StartsWith("API-MS-WIN-CRT-", StringComparison.Ordinal) || outside == "UCRTBASED.DLL", "unexpected native failure");
            Check(!Directory.Exists(output) && !Directory.Exists(target), "unexpected SDK output");
            Console.WriteLine(e.Message);
            return;
        }
        throw new InvalidDataException("dynamic VC runtime was accepted");
    }

    // Independent Flat build, never install, archive or run a user-supplied package.
    private static void Refusals(Example project, string mode, WindowsGameTools tools, string testOutput)
    {
        var workspace = new GameExportWorkspace(project.Project);
        var plan = workspace.Preflight(new("release", project.Target, DisplayName: "Relay 训练场", RuntimeMode: mode));
        var staged = Build(workspace, plan, tools);
        var product = Inspect(project, mode, staged);
        string fixture = Path.GetFullPath(Path.Combine(testOutput, "..", "m2", "fixtures", "NcmaFixtureWrongMajor.dll"));
        Directory.CreateDirectory(Path.Combine(project.Base, "NcmaProbe-" + project.ProjectId.ToString("N")));
        string user = Slot(project.ProjectId, false, project.Base);
        Check(!Directory.Exists(user) && !Directory.Exists(project.Target), "expected a new project");
        using var sources = new WorkflowPhysicalPins(2048, 4096);
        sources.File(Path.Combine(staged.Staging, GamePayload.IndexName), product.Identity);
        foreach (var f in product.Files)
            sources.File(Path.GetFullPath(Path.Combine(staged.Staging, f.Path)), f.Sha256, f.Size);
        var cases = new CaseHarness($"M9 refusal {mode}");
        foreach (var test in Enum.GetValues<BadStart>())
            cases.Case(test.ToString(), () => ProbeRefusal(project, staged.Staging, product, user, fixture, test));
        cases.Case("no install, no gameplay, no changes to staged product", () =>
        {
            Check(!Directory.Exists(project.Target) && !Directory.Exists(Path.Combine(user, "Saves")) &&
                !Directory.Exists(Path.Combine(user, "Settings")), "unexpected installation or game data");
            var logs = Path.Combine(user, "Logs");
            Check(!Directory.Exists(logs) || !Directory.EnumerateFiles(logs, "ready-*").Any(), "game reached ready");
            _ = GamePayload.Verify(staged.Staging, project.ProjectId, "release", product.Identity);
        });
        Check(cases.Finish() == 0, "shipping acceptance: one or more startup refusals failed");
    }

    private static void ProbeRefusal(Example project, string original, GamePayload product, string user, string fixture, BadStart test)
    {
        const string renderer = "plugins/NcmaRenderer.dll";
        string scene = product.Files.Single(f => f.Path.EndsWith(".ncruntime", StringComparison.Ordinal)).Path;
        bool abi = test == BadStart.IncompatibleAbi;
        bool reindex = test == BadStart.ReindexedContent || abi;
        string folder = Path.Combine(project.Base, "拒绝启动 " + test);
        string root = Path.Combine(folder, "game"), work = Path.Combine(folder, "empty");
        Check(!Directory.Exists(folder), "refuse to reuse output");
        Directory.CreateDirectory(work);
        Directory.CreateDirectory(root);
        using var pins = new WorkflowPhysicalPins(2048, 4096);
        pins.Directory(root);
        var expected = new List<PayloadFile>();
        foreach (var f in product.Files)
        {
            if (test == BadStart.MissingRenderer && f.Path == renderer) continue;
            string dest = Path.GetFullPath(Path.Combine(root, f.Path));
            pins.Directory(Directory.CreateDirectory(Path.GetDirectoryName(dest)!).FullName);
            string src = Path.GetFullPath(Path.Combine(original, f.Path));
            PayloadFile actual = f;
            if (abi && f.Path == renderer)
            {
                // This test-only fixture accepts minor 0; the actual renderer requests 1.2.
                // The negative must get past GamePayload.Verify and fail at negotiation.
                var bytes = WindowsGameSdk.Read(pins, fixture, 16 * 1024 * 1024);
                actual = new(f.Path, bytes.Length, CookGraph.Hash(bytes));
                Check(actual.Sha256 != f.Sha256, "ABI control equals production module");
                using var file = File.Open(dest, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                file.Write(bytes);
            }
            else if (test == BadStart.DamagedScene && f.Path == scene ||
                     test == BadStart.ReindexedContent && f.Path == GameContent.FileName)
            {
                var bytes = File.ReadAllBytes(src);
                // A trailing space keeps the JSON semantically unchanged but breaks
                // the embedded GameLink content binding even with a fresh index.
                if (test == BadStart.DamagedScene) bytes[^1] ^= 1;
                else bytes = [.. bytes, (byte)' '];
                actual = new(f.Path, bytes.Length, CookGraph.Hash(bytes));
                using var file = File.Open(dest, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                file.Write(bytes);
            }
            else File.Copy(src, dest, overwrite: false);
            pins.File(dest, actual.Sha256, actual.Size);
            expected.Add(actual);
        }
        string index = Path.Combine(root, GamePayload.IndexName);
        string seal = product.Identity;
        if (reindex)
        {
            var next = GamePayload.Seal(root, project.ProjectId, "release", product.PlanHash, product.Modules);
            Check(next.Identity != product.Identity && next.Files.SequenceEqual(expected), "incorrect fault inventory");
            seal = next.Identity;
        }
        else File.Copy(Path.Combine(original, GamePayload.IndexName), index, overwrite: false);
        pins.File(index, seal);
        if (test is BadStart.DamagedScene or BadStart.MissingRenderer)
        {
            bool rejected = false;
            try { _ = GamePayload.Verify(root, project.ProjectId, "release", seal); }
            catch (InvalidDataException e) when (e.Message == "payload_inventory_changed") { rejected = true; }
            Check(rejected, "expected exactly the injected inventory fault");
        }
        else _ = GamePayload.Verify(root, project.ProjectId, "release", seal);

        string exe = Path.Combine(root, "NcmaPlayer.exe");
        var start = new ProcessStartInfo(exe)
        {
            UseShellExecute = false, WorkingDirectory = work, CreateNoWindow = true, RedirectStandardError = true
        };
        start.Environment.Clear();
        foreach (string key in new[] { "SystemRoot", "WINDIR", "TEMP", "TMP", "USERPROFILE", "LOCALAPPDATA", "APPDATA", "ProgramFiles", "ProgramData" })
            if (Environment.GetEnvironmentVariable(key) is { Length: > 0 } value) start.Environment[key] = value;
        start.Environment["PATH"] = Environment.SystemDirectory;
        start.Environment["NCMA_GAME_PROBE"] = "isolated";
        start.Environment["TEMP"] = start.Environment["TMP"] = project.Base;
        bool arguments = test == BadStart.DevelopmentArgs;
        if (arguments)
            foreach (var option in new[] { "--headless", "--ticks", "1", "--project", "absent.ncmaproject", "--report", "invalid.json" })
                start.ArgumentList.Add(option);
        using var proc = Process.Start(start) ?? throw new Exception("negative startup failed");
        var error = proc.StandardError.ReadToEndAsync();
        if (!proc.WaitForExit(30_000)) throw new TimeoutException($"startup refusal PID {proc.Id} retained");
        string diagnostic = error.WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult().Trim();
        int exit = proc.ExitCode;
        string logs = Path.Combine(user, "Logs");
        string[] reports = Directory.Exists(logs) ? Directory.GetFiles(logs, $"player-{proc.Id}-*.json") : [];
        Console.WriteLine($"  {test} PID={proc.Id} exit={exit} index={seal} reports={reports.Length} stderrChars={diagnostic.Length}");
        Check(!Directory.EnumerateFileSystemEntries(work).Any(), "unexpected write under working directory");
        Check(exit == (arguments ? 2 : 3) && reports.Length == (abi ? 1 : 0), "wrong failure boundary");
        if (!abi)
        {
            Check(diagnostic == (arguments ? "" : "game_start_failed:InvalidDataException"), "unexpected startup diagnostic");
            return;
        }

        byte[] bytesReport = WindowsGameSdk.Read(pins, reports[0], 1024 * 1024);
        using var json = JsonDocument.Parse(bytesReport);
        var data = json.RootElement;
        var game = data.GetProperty("game");
        string? site = game.GetProperty("failureSite").GetString();
        Console.WriteLine($"  renderer failure={site} report={CookGraph.Hash(bytesReport)}");
        Check(data.GetProperty("projectId").GetGuid() == project.ProjectId &&
            game.GetProperty("planHash").GetString() == product.PlanHash &&
            game.GetProperty("failureStage").GetString() == "renderer" &&
            site?.EndsWith(":PluginModule.Check", StringComparison.Ordinal) == true &&
            data.GetProperty("reason").GetString() == "dependency_failed" &&
            data.GetProperty("exitCode").GetInt32() == exit &&
            data.GetProperty("tick").GetUInt64() == 0 &&
            data.GetProperty("renderedFrames").GetUInt64() == 0 &&
            data.GetProperty("shutdownErrors").GetArrayLength() == 0 &&
            game.GetProperty("savesCommitted").GetUInt64() == 0 &&
            game.GetProperty("cuesPlayed").GetUInt64() == 0, "expected renderer ABI refusal before gameplay");
        _ = GamePayload.Verify(root, project.ProjectId, "release", seal);
    }
}
