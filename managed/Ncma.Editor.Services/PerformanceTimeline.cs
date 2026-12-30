using Ncma.Application;
using Ncma.Rendering;

namespace Ncma.Editor.Services;

public enum ProfileLane { Frame, Main, Skin, Ui }
public enum ProfileFilter { All, Slowest, Events, Retry, Checkpoint, Hit, Transition, Pause, Focus, Recovery, Upload, MissingGpu, Resources, Writes }
public sealed record GpuCoverage(ProfileLane Lane, int Expected, int Valid, int MissingOrigin, int Pending,
    int Disjoint, int Invalid, int Failed, int Unknown, ulong Skipped, int RepeatedReads, int Late);
public sealed record IntervalSummary(int Count, double? P50, double? P95, double? P99, double? Max,
    double? Budget, int? Exceeded, int? LongestStreak, ulong? SlowestLoop);
public sealed record RecordedEvent(int Index, ulong Loop, string Level, ulong Generation, ulong Tick,
    string Name, string? Checkpoint, ulong Revision, ulong Hits, ulong Impacts, double DurationMs);

public sealed partial class PerformanceTrace
{
    private readonly record struct Query(ProfileLane Lane, ulong Generation, ulong Sequence, ulong Origin, ulong Horizon,
        ulong Skips, GpuSampleState State, double Ms, ulong Resource, ulong Revision, ulong ReadAt);
    private readonly Dictionary<(int, ProfileLane), Query> gpu = [];
    private readonly List<RecordedEvent> markers = [];
    private readonly List<GpuCoverage> coverage = [];
    public IReadOnlyList<GpuCoverage> Gpu => coverage;
    public IReadOnlyList<RecordedEvent> Markers => markers;
    public double StartupMs => Milliseconds(Footer.StartupTicks);
    public double ShutdownMs => Milliseconds(Footer.ShutdownTicks);
    private double Milliseconds(long ticks) => ticks * 1000d / Header.Frequency;
    private double Wall(TraceFrame f) => Milliseconds(f.Loop.EndedTimestamp - f.Loop.StartedTimestamp);

    private static IEnumerable<Query> Samples(TraceFrame frame)
    {
        if (frame.Presentation is not { } p) yield break;
        Query Part(AttributedGpuCost cost, ProfileLane lane)
        {
            var t = cost.Sample.Timing;
            if ((uint)t.Domain != (uint)lane || !Enum.IsDefined(cost.Attribution))
                throw new InvalidDataException("profile_domain");
            return new(lane, t.Generation, t.Sequence, t.OriginFrame, t.ObservedFrame, t.SkippedSamples,
                t.State, t.Milliseconds, cost.Sample.Resource, cost.Sample.ContentRevision, frame.Loop.Sequence);
        }
        Query Whole(FrameTimingReading s) => new(ProfileLane.Frame, s.Generation, s.Sequence, s.OriginFrame,
            s.ObservedFrame, s.SkippedSamples, s.State, s.Milliseconds, 0, 0, frame.Loop.Sequence);
        if (frame.FrameGpu is { } whole)
        {
            yield return Whole(whole.Current);
            yield return Whole(whole.LastResolved);
        }
        if (p.Main.HasValue) yield return Part(p.Main.Value, ProfileLane.Main);
        if (p.MainResolved.HasValue) yield return Part(p.MainResolved.Value, ProfileLane.Main);
        if (p.Skin.HasValue) yield return Part(p.Skin.Value, ProfileLane.Skin);
        if (p.SkinResolved.HasValue) yield return Part(p.SkinResolved.Value, ProfileLane.Skin);
        if (p.Ui.HasValue) yield return Part(p.Ui.Value, ProfileLane.Ui);
        if (p.UiResolved.HasValue) yield return Part(p.UiResolved.Value, ProfileLane.Ui);
    }

    private static bool Expected(in TraceFrame f, ProfileLane lane) => f.Presentation is { } p && lane switch
    {
        ProfileLane.Skin => p.Counters?.SkinBatches > 0,
        ProfileLane.Ui => p.Counters?.UiProductions > 0,
        ProfileLane.Main => p.Counters?.MainSubmissions > 0,
        _ => true
    };

    private void Index()
    {
        var map = new Dictionary<(ulong Device, ulong Render), int>();
        var samples = new Dictionary<(ulong, ProfileLane, ulong), Query>();
        var skips = new Dictionary<(ulong, ProfileLane), ulong>();
        var repeats = new int[4];
        var orphans = new int[4];
        for (int i = 0; i < Count; i++)
        {
            ref readonly var f = ref Frames[i];
            if (f.Events != 0)
                markers.Add(new(i, f.Loop.Sequence, f.SourceLevel, f.SourceGeneration, f.TickAfter, f.Events.ToString(),
                    f.State.Checkpoint, f.State.Revision, f.State.Hits, f.State.Impacts, Wall(f)));
            if (f.Presentation is not { } p) continue;
            if (!map.TryAdd((p.Generation, p.HostFrame), i)) throw new InvalidDataException("profile_repeated_frame");
            foreach (var q in Samples(f))
            {
                skips[(q.Generation, q.Lane)] = Math.Max(q.Skips, skips.GetValueOrDefault((q.Generation, q.Lane)));
                if (q.Sequence == 0) continue;
                var key = (q.Generation, q.Lane, q.Sequence);
                if (samples.TryGetValue(key, out var last))
                {
                    if (last.Origin != q.Origin || last.Resource != q.Resource || last.Revision != q.Revision)
                        throw new InvalidDataException("profile_reassigned_query");
                    // Destroying the last skin or UI target invalidates the current query
                    // without erasing LastResolved. Both readings can have the same sequence.
                    // Preserve the historical result, including when first seen in that pair.
                    static bool Retired(GpuSampleState state) => state is GpuSampleState.Abandoned or GpuSampleState.Failed;
                    static bool Resolved(GpuSampleState state) => state is GpuSampleState.Valid or GpuSampleState.Disjoint or GpuSampleState.Invalid;
                    if (Resolved(last.State) && Retired(q.State)) continue;
                    if (Retired(last.State) && Resolved(q.State) && last.ReadAt == q.ReadAt)
                    {
                        samples[key] = q;
                        continue;
                    }
                    if (last.State is not (GpuSampleState.Recording or GpuSampleState.Pending))
                    {
                        if (last.State != q.State || last.Ms != q.Ms) throw new InvalidDataException("profile_conflicting_result");
                        ++repeats[(int)q.Lane];
                        continue;
                    }
                    if (q.State == last.State) { ++repeats[(int)q.Lane]; continue; }
                }
                samples[key] = q;
            }
        }
        foreach (var q in samples.Values)
        {
            if (!map.TryGetValue((q.Generation, q.Origin), out int index)) { ++orphans[(int)q.Lane]; continue; }
            if (Frames[index].Loop.Sequence > q.ReadAt) throw new InvalidDataException("profile_future_query");
            // Several productions can share a frame. Prefer a resolved sample, never add their costs.
            if (!gpu.TryGetValue((index, q.Lane), out var first) || first.State != GpuSampleState.Valid)
                gpu[(index, q.Lane)] = q;
        }
        foreach (var lane in Enum.GetValues<ProfileLane>())
        {
            int n = 0, valid = 0, pending = 0, invalid = 0, failed = 0, disjoint = 0, unknown = 0, late = 0;
            for (int i = 0; i < Count; i++)
            {
                if (!Expected(Frames[i], lane)) continue;
                ++n;
                var q = gpu.GetValueOrDefault((i, lane));
                switch (q.State)
                {
                    case GpuSampleState.Valid: ++valid; if (q.ReadAt != Frames[i].Loop.Sequence) ++late; break;
                    case GpuSampleState.Pending or GpuSampleState.Recording: ++pending; break;
                    case GpuSampleState.Disjoint: ++disjoint; break;
                    case GpuSampleState.Invalid: ++invalid; break;
                    case GpuSampleState.Failed or GpuSampleState.Abandoned: ++failed; break;
                    default: ++unknown; break;
                }
            }
            ulong skipped = 0;
            foreach (var pair in skips) if (pair.Key.Item2 == lane) skipped = checked(skipped + pair.Value);
            coverage.Add(new(lane, n, valid, orphans[(int)lane], pending, disjoint, invalid, failed, unknown,
                skipped, repeats[(int)lane], late));
        }
    }

    public static IntervalSummary Summarize(IEnumerable<(ulong Loop, double? Milliseconds)> sequence, double? budget = null)
    {
        if (budget is <= 0 || budget.HasValue && !double.IsFinite(budget.Value)) throw new ArgumentOutOfRangeException(nameof(budget));
        var sorted = new List<double>();
        double max = -1;
        ulong previous = 0;
        ulong? slowest = null;
        int exceeded = 0, run = 0, longest = 0;
        foreach (var (loop, duration) in sequence)
        {
            if (loop <= previous) throw new ArgumentException("profile_series_order");
            if (previous + 1 != loop) run = 0;
            previous = loop;
            if (!duration.HasValue) { run = 0; continue; }
            if (!double.IsFinite(duration.Value) || duration < 0) throw new ArgumentException("profile_duration");
            sorted.Add(duration.Value);
            if (duration > max) { max = duration.Value; slowest = loop; }
            if (duration > budget) { ++exceeded; longest = Math.Max(longest, ++run); }
            else run = 0;
        }
        sorted.Sort();
        int n = sorted.Count;
        double? P(double quantile) => n == 0 ? null : sorted[(int)Math.Ceiling(quantile * n) - 1];
        bool judged = n > 0 && budget.HasValue;
        return new(n, P(.50), P(.95), P(.99), P(1), budget, judged ? exceeded : null, judged ? longest : null, slowest);
    }

    public IntervalSummary Loops => Summarize(Frames.Select(f => (f.Loop.Sequence, (double?)Wall(f))), Header.BudgetMs);
    public IntervalSummary Gameplay => Summarize(Frames.Select(f => (f.Loop.Sequence,
        f.Paused || f.Unfocused || f.NoSurface || f.Readback || f.State.Title || f.TransitionTicks != 0 ||
        f.Loop.Outcome != LoopCostOutcome.Completed ? null : (double?)Wall(f))), Header.BudgetMs);
    public IntervalSummary Transitions => Summarize(Frames.Select(f =>
        (f.Loop.Sequence, f.TransitionTicks == 0 ? null : (double?)Milliseconds(f.TransitionTicks))));
    public IntervalSummary Returns => Summarize(Frames.Select(f =>
        (f.Loop.Sequence, f.Loop.PresentReturnIntervalTicks is long t ? (double?)Milliseconds(t) : null)));
    public IntervalSummary Lane(ProfileLane lane) => Summarize(Frames.Select((f, i) =>
        (f.Loop.Sequence, Expected(f, lane) && gpu.TryGetValue((i, lane), out var q) &&
            q.State == GpuSampleState.Valid ? (double?)q.Ms : null)));

    /// <summary>Look up the original host loop, preserving holes in partial captures.</summary>
    public int FindLoop(ulong sequence)
    {
        // Read() validates strictly increasing loop numbers. They need not be contiguous.
        int low = 0, high = Count - 1;
        while (low <= high)
        {
            int mid = low + ((high - low) >> 1);
            ulong number = Frames[mid].Loop.Sequence;
            if (number == sequence) return mid;
            if (number < sequence) low = mid + 1;
            else high = mid - 1;
        }
        return -1;
    }

    public int[] Select(ProfileFilter filter)
    {
        var indices = Enumerable.Range(0, Count);
        if (filter == ProfileFilter.Slowest) return indices.OrderByDescending(i => Wall(Frames[i])).ToArray();
        return indices.Where(i =>
        {
            var f = Frames[i];
            var c = f.Presentation?.Counters;
            return filter switch
            {
                ProfileFilter.All => true,
                ProfileFilter.Events => f.Events != 0,
                ProfileFilter.Retry => (f.Events & (TraceEvent.Retry | TraceEvent.Defeat)) != 0,
                ProfileFilter.Checkpoint => (f.Events & (TraceEvent.Checkpoint | TraceEvent.SaveFailed | TraceEvent.Restore)) != 0,
                ProfileFilter.Hit => (f.Events & TraceEvent.Hit) != 0,
                ProfileFilter.Transition => f.TransitionTicks > 0,
                ProfileFilter.Pause => f.Paused || (f.Events & TraceEvent.Resume) != 0,
                ProfileFilter.Focus => f.Unfocused || f.NoSurface,
                ProfileFilter.Recovery => (f.Events & TraceEvent.DeviceRecovery) != 0,
                ProfileFilter.Upload => c?.PaletteBytes > 0 || c?.UiUploadedBytes > 0 || c?.MeshUploadedBytes > 0 ||
                    c?.ResourceUploadedBytes > 0 || c?.EnvironmentUploadedBytes > 0,
                ProfileFilter.MissingGpu => Expected(f, ProfileLane.Frame) &&
                    gpu.GetValueOrDefault((i, ProfileLane.Frame)).State != GpuSampleState.Valid,
                ProfileFilter.Resources => f.Memory != null,
                ProfileFilter.Writes => f.Preferences != null || f.Progress != null,
                _ => false
            };
        }).ToArray();
    }
}
