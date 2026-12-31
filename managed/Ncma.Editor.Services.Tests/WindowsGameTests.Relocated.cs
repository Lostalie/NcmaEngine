using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;

internal static partial class WindowsGameTests
{
    // Only the freshly built example from this invocation is eligible. Never a supplied EXE.
    private static void Relocated(Example example, GamePayload payload, string extracted, string user, bool soak)
    {
        RunRelocated(example.Base, example.ProjectId, "release", payload, extracted, user, soak,
            (game,tick) =>
            {
                Check(game.GetProperty("cuesPlayed").GetUInt64() > 0 &&
                    game.GetProperty("planeSteps").GetUInt64() == (example.Box ? tick : 0), "relocated session continuity");
                Check(File.ReadAllBytes(Path.Combine(user, "Saves", "slot-00.sav")) is { Length: 33 } save &&
                    save[32] == 3 && System.Security.Cryptography.SHA256.HashData(save.AsSpan(32)).AsSpan().SequenceEqual(save.AsSpan(0, 32)),
                    "relocated save");
            }, root => Replay(example, payload, root));
    }

    private static void RunRelocated(string evidence, Guid projectId, string profile, GamePayload payload,
        string extracted, string user, bool soak, Action<JsonElement,ulong> inspect, Action<string> replay, bool resume = false, string? probeScratch = null)
    {
        string root = GamePayload.DirectoryPath(extracted);
        Check(GamePayload.Verify(root, projectId, profile, payload.Identity).PlanHash == payload.PlanHash,
            "relocated package");
        using var pins = new WorkflowPhysicalPins(2048, 4096);
        pins.File(Path.Combine(root, GamePayload.IndexName), payload.Identity);
        foreach (var file in payload.Files)
            pins.File(Path.GetFullPath(Path.Combine(root, file.Path)), file.Sha256, file.Size);
        // An empty unrelated CWD, no inherited developer overrides, keys, CLR hooks or project location.
        string work = Directory.CreateDirectory(Path.Combine(evidence, "独立 启动")).FullName;
        string exe = Path.Combine(root, "NcmaPlayer.exe");
        var start = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = work };
        start.Environment.Clear();
        foreach (var key in new[] { "SystemRoot", "WINDIR", "TEMP", "TMP", "USERPROFILE", "LOCALAPPDATA", "APPDATA", "ProgramFiles", "ProgramData" })
            if (Environment.GetEnvironmentVariable(key) is { Length: > 0 } value) start.Environment[key] = value;
        start.Environment["PATH"] = Environment.SystemDirectory;
        start.Environment["NCMA_GAME_PROBE"] = probeScratch == null ? "1" : "isolated";
        if (probeScratch != null)
        {
            Check(user.StartsWith(GamePayload.IsolatedProbeDirectory(probeScratch,projectId) + Path.DirectorySeparatorChar,
                StringComparison.Ordinal), "probe slot");
            start.Environment["TEMP"] = start.Environment["TMP"] = probeScratch;
        }
        var clock = Stopwatch.StartNew();
        using var proc = Process.Start(start) ?? throw new Exception("Player start");
        long origin = proc.StartTime.ToFileTimeUtc();
        string notice = Path.Combine(user, "Logs", $"ready-{proc.Id}-{origin}.json");
        var samples = new List<Reading>();
        bool selfContained = payload.Files.Any(f => f.Path == "coreclr.dll");
        string? runtimeOrigin = null;
        double next = 0, running = 0;
        bool closed = false;
        GameReady? ready = null;
        string trace = Path.Combine(evidence, "observations.jsonl");
        Console.WriteLine($"  relocated PID {proc.Id}; soak={soak}; samples={trace}");
        bool Close()
        {
            proc.Refresh();
            return !proc.HasExited && proc.StartTime.ToFileTimeUtc() == origin && proc.MainWindowHandle != 0 &&
                string.Equals(proc.MainModule?.FileName, exe, StringComparison.OrdinalIgnoreCase) && proc.CloseMainWindow();
        }
        try
        {
            using var writer = new StreamWriter(File.Open(trace, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
                { AutoFlush = true };
            while (!proc.WaitForExit(ready is null ? 50 : 250))
            {
                double now = clock.Elapsed.TotalSeconds;
                if (ready is null)
                {
                    if (now > 90) throw new TimeoutException("relocated startup");
                    if (!File.Exists(notice)) continue;
                    byte[] bytes;
                    try { bytes = WindowsGameSdk.Read(pins, notice, 8192); }
                    catch (IOException) { continue; } // ready file is flushed exclusively
                    ready = JsonSerializer.Deserialize<GameReady>(bytes) ?? throw new InvalidDataException();
                    Check(ready.ProcessId == proc.Id && ready.StartFileTime == origin && ready.Session != Guid.Empty &&
                        ready.Ticks >= 2 && ready.Frames >= 3 && ready.PlanHash == payload.PlanHash, "ready process identity");
                    GamePayload.RequireSegment(ready.Report);
                    // Observe the apphost, not our in-process replay. A self-contained
                    // inventory alone would not prove the bundled CLR was used.
                    proc.Refresh();
                    var modules = proc.Modules.Cast<ProcessModule>().ToArray();
                    foreach (string name in new[] { "coreclr.dll", "hostpolicy.dll" })
                    {
                        var module = modules.Single(m => string.Equals(m.ModuleName, name, StringComparison.OrdinalIgnoreCase));
                        string location = Path.GetFullPath(module.FileName);
                        if (selfContained)
                            Check(string.Equals(location, Path.Combine(root, name), StringComparison.OrdinalIgnoreCase),
                                "runtime module must come from sealed game: " + name);
                        else
                            Check(!location.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                                && module.FileVersionInfo.FileMajorPart == 8, "expected shared .NET 8: " + name);
                    }
                    runtimeOrigin = selfContained ? "bundled" : "shared-net8";
                    Console.WriteLine($"  verified coreclr + hostpolicy: {runtimeOrigin}");
                    if (ready.Run.HasValue) EnterPublishedLevel(proc,exe,ready,user,resume ? TrialAction.Reopen : TrialAction.New);
                    running = clock.Elapsed.TotalSeconds;
                }
                if (now >= next)
                {
                    proc.Refresh();
                    Check(!proc.HasExited, "unexpected exit before close");
                    var row = new Reading(now - running, proc.WorkingSet64, proc.PrivateMemorySize64, proc.HandleCount,
                        proc.TotalProcessorTime.TotalMilliseconds);
                    samples.Add(row);
                    writer.WriteLine(JsonSerializer.Serialize(row));
                    if (soak && samples.Count % 60 == 1)
                        Console.WriteLine($"  {row.Seconds:F1}s private={row.PrivateBytes} handles={row.Handles}");
                    next = now + (soak ? 5 : .5);
                }
                if (now - running >= (soak ? 3601 : 2))
                {
                    closed = Close();
                    if (closed) break;
                    if (now - running > (soak ? 3621 : 22)) throw new TimeoutException("request close");
                }
            }
        }
        finally
        {
            if (!closed && !proc.HasExited) _ = Close();
            if (!proc.WaitForExit(30_000)) throw new TimeoutException($"Player {proc.Id} did not close; process retained");
        }
        Check(closed && ready != null && proc.ExitCode == 0, $"relocated close: exit {proc.ExitCode}");
        string report = Path.Combine(user, "Logs", ready!.Report);
        var reportBytes = WindowsGameSdk.Read(pins, report, 1024 * 1024);
        using var json = JsonDocument.Parse(reportBytes);
        var data = json.RootElement;
        var game = data.GetProperty("game");
        var timing = game.GetProperty("cadence");
        double duration = timing.GetProperty("durationMs").GetDouble();
        ulong frames = data.GetProperty("renderedFrames").GetUInt64();
        ulong tick = data.GetProperty("tick").GetUInt64();
        Check(data.GetProperty("projectId").GetGuid() == projectId &&
              (ready.Run.HasValue ? GameHostCommand.ValidateRoute(
                   GameContent.Read(File.ReadAllBytes(Path.Combine(root,GameContent.FileName)),
                       payload.Files.Single(f => f.Path==GameContent.FileName).Sha256,payload), data,ready,
                   payload.Files.Where(f => f.Path.StartsWith("plugins/",StringComparison.Ordinal))
                       .Select(f => Path.GetFileName(f.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase)) :
                   data.GetProperty("sessionId").GetGuid() == ready.Session) &&
              game.GetProperty("planHash").GetString() == payload.PlanHash &&
              data.GetProperty("reason").GetString() == "window_closed" &&
              data.GetProperty("exitCode").GetInt32() == 0 &&
              data.GetProperty("shutdownErrors").GetArrayLength() == 0 &&
              data.GetProperty("graphics").GetProperty("requested").GetString()==data.GetProperty("graphics").GetProperty("actual").GetString() &&
              data.GetProperty("graphics").GetProperty("validation").ValueKind == JsonValueKind.False &&
              game.GetProperty("dx11DebugLayerEnabled").ValueKind == (data.GetProperty("renderer").GetString()=="d3d11"
                  ? JsonValueKind.False : JsonValueKind.Null) &&
              game.GetProperty("nativeFailureCode").ValueKind == JsonValueKind.Null &&
              data.GetProperty("validationErrors").GetUInt64() == 0 &&
              data.GetProperty("validationWarnings").GetUInt64() == 0 &&
              frames > ready.Frames && tick > ready.Ticks, "relocated session continuity");
        inspect(game,tick);
        _ = GamePayload.Verify(root, projectId, profile, payload.Identity);
        Check(!Directory.EnumerateFileSystemEntries(work).Any(), "undeclared write under working directory");
        using var receipt = File.Open(Path.Combine(evidence, "relocated.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(receipt, new
        {
            soak, runtimeOrigin, graphics=data.GetProperty("graphics"), payload.Identity, payload.PlanHash, ready, ReportHash = CookGraph.Hash(reportBytes), frames, tick, timing,
            Exit = proc.ExitCode, SampleCount = samples.Count, Final = samples[^1], PeakPrivate = samples.Max(s => s.PrivateBytes),
            PeakWorkingSet = samples.Max(s => s.WorkingSet), MaxHandles = samples.Max(s => s.Handles)
        });
        if (!soak)
        {
            receipt.Flush(true);
            replay(root);
            return;
        }
        var pauses = timing.GetProperty("pauses");
        Console.WriteLine($"  durationMs={duration:F1} frames={frames} tick={tick} resources={samples.Count} pauses={pauses}");
        Check(duration >= 3_600_000 && samples.Count >= 660 && frames >= 3600 * 10 && tick >= 3600 * 30 &&
            timing.GetProperty("samples").GetUInt64() >= 3600 * 10, "one hour active frames required");
        // Ignore the first five minutes of loading and compare equal five-minute medians.
        static long Median(IEnumerable<long> values) => values.Order().ElementAt(29);
        var warm = samples.Skip(60).Take(60);
        var end = samples.TakeLast(60);
        Check(Median(end.Select(r => (long)r.Handles)) <= Median(warm.Select(r => (long)r.Handles)) + 32 &&
              Median(end.Select(r => r.PrivateBytes)) <= Median(warm.Select(r => r.PrivateBytes)) + 128L * 1024 * 1024,
              "one hour median handle/private memory growth");
    }

    private sealed record Reading(double Seconds, long WorkingSet, long PrivateBytes, int Handles, double CpuMs);
}
