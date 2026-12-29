using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Game.Network;

internal static partial class M10WorkspaceTests
{
    private const int Warmup = 300, Samples = 1800;

    private sealed class Replay(LoopbackPair pair)
    {
        internal readonly long[] Ticks = new long[Samples];
        internal readonly long[] Allocations = new long[Samples];
        internal LoopbackFrame Run(int i, int axis)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var frame = pair.Move(axis);
            Ticks[i] = Stopwatch.GetTimestamp() - start;
            Allocations[i] = GC.GetAllocatedBytesForCurrentThread() - before;
            return frame;
        }

        internal (double P95, double MeanBytes) Report(string label, string output)
        {
            var ordered = Ticks.Order().ToArray();
            double Ms(int p) => ordered[(p * Samples + 99) / 100 - 1] * 1000d / Stopwatch.Frequency;
            double p95 = Ms(95), mean = Allocations.Average();
            long copied = pair.Commands.BytesCopied + pair.Snapshots.BytesCopied;
            var data = new
            {
                label, Warmup, Samples, Stopwatch.Frequency, P50Ms = Ms(50), P95Ms = p95, P99Ms = Ms(99), MaxMs = Ms(100),
                MeanBytes = mean, MaxBytes = Allocations.Max(), BytesCopied = copied,
                Peak = Math.Max(pair.Commands.Peak,pair.Snapshots.Peak),
                Backpressure = pair.Commands.Full + pair.Snapshots.Full, Dropped = pair.Commands.Lost + pair.Snapshots.Lost,
                Rejected = pair.Server.RejectedCount + pair.Client.RejectedCount, pair.Frame
            };
            Console.WriteLine(JsonSerializer.Serialize(data));
            File.WriteAllBytes(Path.Combine(output,"a09-" + label + ".json"),
                JsonSerializer.SerializeToUtf8Bytes(new { data, Ticks, Allocations }));
            Check(data.Backpressure == 0 && data.Dropped == 0 && data.Rejected == 0 && data.Peak == 1 &&
                data.BytesCopied == (Warmup + Samples) * WirePacket.Size * 4L, "wire budget");
            Check(data.P95Ms <= 8 && data.P99Ms <= 16.67 && mean <= 256 * 1024, label + " fixed step budget");
            return (p95, mean);
        }
    }

    private static void Benchmark(string output)
    {
        NetworkCalls.Validate(output);
        using var fixture = ConnectedFixture(output);
        using var lab = new NetworkExperiment(fixture.Project, fixture.Workspace, fixture.Scripts);
        long initial = NetworkPackage.Checks;
        var approval = lab.Preview();
        lab.Start(approval);
        long checks = NetworkPackage.Checks;
        Check(checks > initial, "no module verification on startup");
        using var direct = new LoopbackPair(approval.InitialPosition);
        var selected = lab.Pair;
        var a = new Replay(direct);
        var b = new Replay(selected);
        static int Axis(int i) => i % 60 < 30 ? 1 : -1;
        for (int i = 0; i < Warmup; ++i)
            Check(direct.Move(Axis(i)) == selected.Move(Axis(i)), "warmup mismatch");

        using var host = Process.GetCurrentProcess();
        long Resident() { host.Refresh(); return host.WorkingSet64; }
        static void Collect() { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
        Collect();
        long baseline = Resident(), peak = baseline, privateStart = host.PrivateMemorySize64;
        var cpu = host.TotalProcessorTime;
        var start = Stopwatch.GetTimestamp();
        for (int i = 0; i < Samples; ++i)
        {
            LoopbackFrame left, right;
            int axis = Axis(i);
            if ((i & 1) == 0) { left = a.Run(i,axis); right = b.Run(i,axis); }
            else { right = b.Run(i,axis); left = a.Run(i,axis); }
            Check(left == right && left.Tick == (ulong)(Warmup+i+1) && left.Authority == left.Observer &&
                left.Applied == Warmup+i+1 && left.Snapshots == left.Applied, "fixed step mismatch");
            if ((i+1) % 60 == 0) peak = Math.Max(peak,Resident());
        }
        var duration = Stopwatch.GetElapsedTime(start);
        var cpuElapsed = host.TotalProcessorTime - cpu;
        long hotChecks = NetworkPackage.Checks - checks;
        lab.Dispose();
        direct.Dispose();
        Collect();
        long after = Resident();
        var summary = new
        {
            RuntimeInformation.OSDescription, RuntimeInformation.FrameworkDescription, RuntimeInformation.ProcessArchitecture,
            Environment.ProcessorCount, Host = typeof(LoopbackPair).Assembly.ManifestModule.ModuleVersionId,
            approval.Manifest, approval.Revision, ColdChecks = checks - initial, HotChecks = hotChecks,
            ProcessCpuMs = cpuElapsed.TotalMilliseconds, ElapsedMs = duration.TotalMilliseconds,
            Baseline = baseline, Peak = peak, After = after, PrivateStart = privateStart, PrivateAfter = host.PrivateMemorySize64,
            Exit = new[] { direct,selected }.Select(p => new { p.Closed,p.Mappings,p.Endpoints,
                Pending = p.Commands.Count + p.Snapshots.Count }).ToArray()
        };
        Console.WriteLine(JsonSerializer.Serialize(summary));
        File.WriteAllBytes(Path.Combine(output,"a09.json"),JsonSerializer.SerializeToUtf8Bytes(summary));
        var reference = a.Report("direct",output);
        var plugin = b.Report("selected",output);
        Check(hotChecks == 0 && plugin.P95 <= reference.P95 * 1.25 + .25 &&
            Math.Abs(plugin.MeanBytes - reference.MeanBytes) <= 1024 && peak - baseline <= 128L * 1024 * 1024 &&
            after - baseline <= 32L * 1024 * 1024, "selection budget");
        Check(summary.Exit.All(s => s.Closed && s.Mappings == 0 && s.Endpoints == 0 && s.Pending == 0), "residual mapping");
        Reject(() => selected.Move(1), "reuse disposed selected implementation");
        Reject(() => direct.Move(1), "reuse disposed reference implementation");
    }
}
