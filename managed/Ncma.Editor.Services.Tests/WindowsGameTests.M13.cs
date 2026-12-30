using System.Diagnostics;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Player.App;

internal static partial class WindowsGameTests
{
    // Lab thresholds, registered before the first run. They only apply to these two fixtures.
    private const double ProfileBudgetMs = 40;
    private sealed record ReplayScene(string Base, bool Flat, string Level, Guid Hero, Guid Goal, Guid Camera,
        Guid Anchor, Guid Amber, Guid Mint, Guid Lantern, Guid Warm, Guid Cool)
    {
        internal static ReplayScene From(Example e) => new(e.Base, e.Flat, e.Level, e.Hero, e.Goal,
            e.Camera, e.Anchor, e.Amber, e.Mint, e.Lantern, e.Warm, e.Cool);
    }
    private sealed record ReplayCase(ReplayScene Scene, Guid Project, string Identity, int Phase, string Folder,
        bool Enabled, string Source, string Tools, int Cycles = 0, bool Regress = false, bool ReuseBuffer = false);
    private sealed record ReplayMeasurement(int Pid, Guid Session, bool Enabled, string Events, ulong Ticks, ulong Frames,
        GameFrameSummary Cadence, long Allocated, double Elapsed, long Private, long Working, int Handles,
        ulong Impacts, ulong Hits, long Cues, long Drops, long Unavailable);

    // Only in the local test executable. Input assertions, timings, and injected
    // failures are compiled in. The development Player never executes a trace.
    internal static int ReplayChild()
    {
        if (!Console.IsInputRedirected) return 2;
        string? body = Console.ReadLine();
        if (body is not { Length: > 0 and < 8192 }) return 2;
        var request = JsonSerializer.Deserialize<ReplayCase>(body)!;
        if (request.Phase is < 0 or > 3 || request.Cycles is not (0 or 10) ||
            request.Scene.Level != (request.Scene.Flat ? "console" : "yard")) return 2;
        GamePayload.RequireSegment(request.Folder);
        string dir = GamePayload.DirectoryPath(Path.Combine(request.Scene.Base, request.Folder));
        string root = GamePayload.DirectoryPath(Path.Combine(request.Scene.Base, "Portable"));
        var payload = GamePayload.Verify(root, request.Project, "release", request.Identity);
        var script = payload.Files.Single(f => f.Path == "Game.Logic.dll");
        var bytes = File.ReadAllBytes(Path.Combine(root, script.Path));
        Check(CookGraph.Hash(bytes) == script.Sha256, "unexpected replay assembly");
        using var source = new MemoryStream(bytes, writable:false);
        var linked = AssemblyLoadContext.Default.LoadFromStream(source);
        var link = new ShippingLink(payload.Files.Single(f => f.Path == GameContent.FileName).Sha256,
            [linked], [global::NcmaPlayer.Generated.ComponentModule.Module]);
        _ = Walk(request.Scene, payload, root, dir, link, request.Phase, false, request);
        return 0;
    }

    // Relative names only. Bind observations to the native/managed inputs as well as
    // the actual SDK contents. Do not hash generated output trees under bin or obj.
    private static string SourceFingerprint(string repo, string output)
    {
        var files = new List<string> { "CMakeLists.txt" };
        void Walk(string relative)
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(Path.Combine(repo, relative)))
            {
                var name = Path.GetFileName(path);
                if (name is "bin" or "obj" or "out" || name.StartsWith('.')) continue;
                var attributes = File.GetAttributes(path);
                if ((attributes & FileAttributes.ReparsePoint) != 0) continue;
                var child = relative + "/" + name;
                if ((attributes & FileAttributes.Directory) != 0) Walk(child);
                else if (Path.GetExtension(name) is ".cs" or ".csproj" or ".props" or ".targets" or ".h" or
                    ".hpp" or ".c" or ".cpp" or ".inl" or ".hlsl" or ".hlsli" or ".cmake") files.Add(child);
            }
        }
        foreach (string area in new[] { "managed", "engine/source", "engine/sdk" }) Walk(area);
        var manifest = JsonSerializer.SerializeToUtf8Bytes(files.Order(StringComparer.Ordinal).Select(path =>
            new { path, digest = CookGraph.Hash(File.ReadAllBytes(Path.Combine(repo, path))) }));
        using var target = File.Open(Path.Combine(output,"m13-source.json"),FileMode.CreateNew,FileAccess.Write,FileShare.None);
        target.Write(manifest);
        return CookGraph.Hash(manifest);
    }

    private static void ProfileLevels(string repository, Example project, GamePayload product, string root, WindowsGameTools tools)
    {
        var map = ReplayScene.From(project);
        string source = SourceFingerprint(repository, project.Base);
        string kit = CookGraph.Hash(File.ReadAllBytes(Path.Combine(tools.Kit, WindowsGameSdk.Index)));
        string sdk = typeof(WindowsGameTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "M13Sdk")?.Value ?? "local";
        Check(root == Path.Combine(map.Base, "Portable"), "unexpected replay location");
        string[] phases = ["retry", "continue", "recover", "reopen"];
        var rows = new List<object>();
        var sessions = new HashSet<Guid>();
        ReplayMeasurement Run(string folder, int phase, bool enabled, int cycles = 0, bool regress = false, bool reuse = false)
        {
            string dir = Path.Combine(map.Base, folder);
            if (phase == 0 && Directory.Exists(dir)) throw new IOException("repeated profile folder");
            Directory.CreateDirectory(dir);
            var request = new ReplayCase(map, project.ProjectId, product.Identity, phase, folder, enabled, source,
                $"SDK {sdk} / win-x64 / {kit}", cycles, regress, reuse);
            string host = Environment.ProcessPath ?? throw new InvalidOperationException("test_host");
            var start = new ProcessStartInfo(host)
            {
                UseShellExecute = false, WorkingDirectory = dir, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false)
            };
            if (Path.GetFileNameWithoutExtension(host).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                start.ArgumentList.Add(typeof(WindowsGameTests).Assembly.Location);
            start.ArgumentList.Add("--m13-replay-child");
            using var child = Process.Start(start) ?? throw new IOException("replay_process");
            var stdout = child.StandardOutput.ReadToEndAsync();
            var stderr = child.StandardError.ReadToEndAsync();
            child.StandardInput.WriteLine(JsonSerializer.Serialize(request));
            child.StandardInput.Close();
            if (!child.WaitForExit(240_000))
            {
                if (!child.HasExited) child.Kill();
                child.WaitForExit();
                throw new TimeoutException("replay_process");
            }
            string log = stdout.GetAwaiter().GetResult() + stderr.GetAwaiter().GetResult();
            string prefix = Path.Combine(dir, phases[phase]);
            File.WriteAllText(prefix + "-process.log", log);
            Check(child.ExitCode == 0, $"{folder}/{phases[phase]} process failed {child.ExitCode}: {log}");
            var data = JsonSerializer.Deserialize<ReplayMeasurement>(File.ReadAllBytes(prefix + "-measure.json"))!;
            Check(data.Pid == child.Id && sessions.Add(data.Session) && data.Enabled == enabled &&
                data.Drops == 0 && data.Impacts == data.Hits && data.Cadence.Samples != 0, "profile process evidence");
            if (cycles == 0)
            {
                string expected = File.ReadAllText(Path.Combine(map.Base, "route-0", phases[phase] + "-events.sha256"));
                Check(expected == data.Events, "P01 F08 replay output drift");
            }
            string trace = prefix + ".nctrace";
            Check(File.Exists(trace) == enabled, "profiling must be explicit");
            if (enabled)
            {
                var review = PerformanceTrace.Open(trace);
                Check(review.Header.ReusesBuffer == reuse && review.Complete && review.Header.Product == product.Identity &&
                    review.Header.ReplayHash == review.Footer.InputDigest && review.Footer.EventDigest != null &&
                    review.Footer.Ticks == data.Ticks && review.Footer.Frames == data.Frames &&
                    !review.Frames.Any(f => f.Readback), "P01 trace identity/coverage");
                Check(review.Gpu.Single(g => g.Lane == ProfileLane.Frame).Expected > 0, "P03 expected frames");
                Check(review.Frames.Any(f => f.View?.Ui != null && f.Presentation?.Counters?.UiUploadedBytes > 0),
                    "P04 UI work tied to an instance");
                if (!map.Flat && phase < 2)
                {
                    var submissions = review.Frames.Where(f => f.View?.Scene != null).ToArray();
                    Check(submissions.Length > 0 && submissions.All(f => f.View!.Scene!.Omitted == 0) &&
                        submissions.Any(f => f.View!.Scene!.Draws.Any(d => d.Skinned && d.Object == map.Hero)) &&
                        submissions.Any(f => f.View!.Scene!.Draws.Any(d => d.Shadow)) &&
                        submissions.Any(f => f.View!.Scene!.Animation?.PaletteEntries > 0), "P04 Guard draw and skin coverage");
                    Check(review.Frames.Any(f => f.Characters is [{ Movement: { Characters: > 0, CopiedBytes: > 0 } }]) &&
                        review.Frames.Where(f => f.Characters != null).All(f =>
                            (ulong)f.Characters!.Length == f.TickAfter - f.TickBefore), "P02 Jolt batch coverage");
                }
                var select = review.Select(phase == 1 && !map.Flat ? ProfileFilter.Hit :
                    phase == 0 ? ProfileFilter.Retry : ProfileFilter.Events);
                Check(select.Length > 0, "P02 missing route marker");
                if (phase == 0)
                {
                    var checkpoint = review.Markers.First(e => e.Checkpoint == "amber");
                    var defeat = review.Markers.First(e => e.Name.Contains("Defeat", StringComparison.Ordinal));
                    var retry = review.Markers.First(e => e.Index > defeat.Index && e.Name.Contains("Retry", StringComparison.Ordinal));
                    Check(checkpoint.Index < defeat.Index && retry.Checkpoint == "amber" && retry.Revision == 2,
                        "P01 checkpoint/defeat/retry");
                    Check(review.Frames[checkpoint.Index] is { TransitionTicks:>0, Progress:{Saved:>0,EncodedBytes:>0} },
                        "checkpoint write belongs to transition");
                    Check(review.Select(ProfileFilter.Writes).Length > 1 &&
                        review.Frames.Any(f => f.Preferences is { Saved:>0, EncodedBytes:>0 }) &&
                        review.Frames.Where(f => f.Preferences.HasValue).All(f =>
                            f.Preferences!.Value.Total <= f.Loop.EndedTimestamp - f.Loop.StartedTimestamp),
                        "P02 changes to settings and saves on their actual loops");
                    var releases = review.Frames.Select(f => f.Release).OfType<Ncma.Editor.Services.LevelRelease>().ToArray();
                    Check(releases.Any(r => !r.Previous && r.Remaining == 0 && r.PrepareView.HasValue) &&
                        releases.Any(r => !r.Previous && r.Remaining == 0 && r.Start.HasValue) &&
                        releases.Any(r => r.Previous && r.Remaining != 0 &&
                            releases.Any(later => later.Request == r.Request && later.Generation == r.Generation &&
                                later.Attempt == r.Attempt + 1 && later.Held == r.Remaining && later.Remaining == 0)),
                        "P04 rejected candidate, delayed teardown and retry of the same owners");
                    select = [retry.Index];
                }
                if (cycles > 0)
                {
                    var steady = review.Frames.Where(f => f.SourceGeneration == 4 && f.State.Generation == 4 &&
                        !f.Paused && !f.Unfocused && !f.NoSurface && !f.Readback && f.TransitionTicks == 0 &&
                        f.Loop.Outcome == LoopCostOutcome.Completed && f.TickAfter == f.TickBefore + 1).TakeLast(120).ToArray();
                    Check(steady.Length == 120 && steady[^1].Loop.Sequence - steady[0].Loop.Sequence == 119 &&
                        steady.All(f => f.State.Revision == 2 && !f.State.Title), "steady interval must be contiguous");
                    var times = PerformanceTrace.Summarize(steady.Select(f => (f.Loop.Sequence,
                        (double?)((f.Loop.EndedTimestamp - f.Loop.StartedTimestamp) * 1000d / review.Header.Frequency))),
                        review.Header.BudgetMs);
                    File.WriteAllBytes(prefix + "-steady.json", JsonSerializer.SerializeToUtf8Bytes(new
                    {
                        review.Run, review.Sha256, start = steady[0].Loop.Sequence, last = steady[^1].Loop.Sequence, times
                    }));
                    var titles = review.Frames.Where(f => f.State.Title && f.State.Generation > 1 &&
                        f.SourceGeneration == f.State.Generation && !f.Paused && !f.Unfocused && !f.NoSurface &&
                        f.Memory != null && f.State.Revision == 2 && !f.State.Retiring)
                        .GroupBy(f => f.State.Generation).Select(group => group.First()).ToArray();
                    Check(titles.Select(f => f.State.Generation).Distinct().Count() == 10 &&
                        titles.All(f => f.State.Bodies == 0 && f.Memory!.Available), "P04 retained title resources");
                    var first = Array.IndexOf(review.Frames, titles.First());
                    var last = Array.LastIndexOf(review.Frames, titles.Last());
                    var comparison = review.CompareResources(first, last);
                    Check(comparison.SameDevice && comparison.SameState && comparison.FullInventory &&
                        !comparison.Domains.Any(d => d.Domain.ToString() is "Skin" or "Meshes" && d.LiveResources > 0) &&
                        titles.First().Memory!.Assets.Select(x => x.Asset).Order().SequenceEqual(
                            titles.Last().Memory!.Assets.Select(x => x.Asset).Order()), "P04 same-state cycle comparison");
                    File.WriteAllBytes(prefix + "-cycle.json", JsonSerializer.SerializeToUtf8Bytes(comparison));
                }
                if (regress)
                {
                    var spike = review.Frames.Single(f => f.Loop.Sequence == 8);
                    Check(spike.Loop.Phases.Platform >= review.Header.Frequency * .03, "P06 CPU injection mislabeled");
                }
                review.Export(prefix + "-review.json", select[0]);
                review.Export(prefix + "-review.md", select[0]);
            }
            rows.Add(new { folder, route = phases[phase], reuse, data });
            Console.WriteLine($"  {folder}/{phases[phase]} pid={child.Id} frames={data.Frames} p95={data.Cadence.P95Ms} ms");
            return data;
        }

        // Each segment has a separate process. Only the two halves of one run
        // share the isolated checkpoint. The picture baseline remains separate.
#if DEBUG
        const int groups = 1;
#else
        const int groups = 3;
#endif
        for (int group = 0; group < groups; ++group)
        {
            string Name(int n) => $"abba-{group}-{n}";
            for (int n = 0; n < 4; ++n)
            {
                var a = Run(Name(n), 0, n is 1 or 2);
                var b = Run(Name(n), 1, n is 1 or 2);
                Check(a.Session != b.Session && a.Pid != b.Pid, "P01 independent continue process");
            }
            foreach (var phase in new[] { "retry", "continue" })
            {
                PerformanceTrace Open(int n) => PerformanceTrace.Open(Path.Combine(map.Base, Name(n), phase + ".nctrace"));
                var left = Open(1);
                var right = Open(2);
                var comparison = left.Compare(right);
                File.WriteAllBytes(Path.Combine(map.Base, $"abba-{group}-{phase}.json"), JsonSerializer.SerializeToUtf8Bytes(comparison));
                Check(comparison.FirstDivergence == null && comparison.Aligned >= 2 &&
                    comparison.Differences.All(d => d == "renderer/adapter/driver"),
                    "P01 paired traces " + string.Join(" ", comparison.Differences));
                left.Export(Path.Combine(map.Base, $"abba-{group}-{phase}.md"), left.Markers[^1].Index, right);
            }
        }
        Run("recovery", 2, true);
        Run("recovery", 3, true);
        var repeat = Run("cycle-input", 0, false, 10);
        var observed = Run("cycle-observed", 0, true, 10);
        Check(observed.Events == repeat.Events, "P04 repeated switching drift");
        Run("regression", 0, true, regress:true);

        // P06. Both arms profile the same scripts with readback disabled. Only
        // frame serialization changes. Keep cold costs and per-round deltas.
        for (int group = 0; group < groups; group++)
        {
            string Folder(int i) => $"writer-{group}-{i}";
            for (int i = 0; i < 4; i++)
            {
                Run(Folder(i), 0, true, reuse: i is 1 or 2);
                Run(Folder(i), 1, true, reuse: i is 1 or 2);
            }
            foreach (var phase in new[] { "retry", "continue" })
            {
                PerformanceTrace ReadTrace(int n) => PerformanceTrace.Open(Path.Combine(map.Base, Folder(n), phase + ".nctrace"));
                var runs = Enumerable.Range(0, 4).Select(ReadTrace).ToArray();
                var first = runs[0].Compare(runs[1], compareWriter:true);
                var last = runs[3].Compare(runs[2], compareWriter:true);
                Check(!runs[0].Compare(runs[1]).Comparable && new[] { first,last }.All(pair =>
                    pair.FirstDivergence == null && pair.Differences.All(d => d == "renderer/adapter/driver")),
                    "P06 output changed across writers");
                var metrics = runs.Select(r => new
                {
                    r.Header.ReusesBuffer, r.Run, r.Sha256, r.Count, r.Footer.Ticks, r.Footer.Result,
                    r.Footer.WriterTicks, r.Footer.WriterAllocated, r.Footer.SteadyWriterAllocated,
                    r.Footer.SteadyWriterTicks, r.Header.Frequency, r.Loops, r.Gameplay, r.Returns
                });
                File.WriteAllBytes(Path.Combine(map.Base,$"writer-{group}-{phase}.json"),
                    JsonSerializer.SerializeToUtf8Bytes(new { first, last, metrics }));
            }
        }
        File.WriteAllBytes(Path.Combine(map.Base, "m13.json"), JsonSerializer.SerializeToUtf8Bytes(new
        {
            schema = 1, product.Identity, product.PlanHash, source, sdk, kit, groups,
            labFrameBudgetMs = ProfileBudgetMs, configuration = groups == 1 ? "Debug" : "Release", rows
        }));
    }
}
