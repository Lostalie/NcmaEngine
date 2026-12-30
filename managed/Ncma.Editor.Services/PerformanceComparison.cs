using Ncma.Application;
using Ncma.Rendering;

namespace Ncma.Editor.Services;

public sealed record ProfileComparison(bool Comparable, string[] Differences, int? FirstDivergence,
    RecordedEvent? Left, RecordedEvent? Right, int Aligned, IntervalSummary Baseline, IntervalSummary Candidate);
public sealed record ResourceChange(string Status, string Owner, Guid Asset, ulong Revision, string Hash,
    ulong Cache, ulong Created, ulong LastAcquired, ulong Bytes, int References);
public sealed record DomainChange(RendererResourceDomain Domain, long LogicalBytes, long LiveResources);
public sealed record ResourceComparison(ulong Before, ulong After, bool SameState, bool SameDevice, bool FullInventory,
    long? PrivateBytes, long? WorkingSet, long Allocated, int? Handles, int? Voices, long? CueBytes,
    ResourceChange[] Assets, DomainChange[] Domains);

public sealed partial class PerformanceTrace
{
    private static bool SameResult(TraceFrame a, TraceFrame b) => a.SourceLevel == b.SourceLevel &&
        a.SourceGeneration == b.SourceGeneration && a.Events == b.Events && a.TickAfter == b.TickAfter &&
        a.State == b.State && a.Paused == b.Paused && a.Unfocused == b.Unfocused && a.NoSurface == b.NoSurface;

    public ProfileComparison Compare(PerformanceTrace candidate, bool compareWriter = false)
    {
        var a = Header;
        var b = candidate.Header;
        List<string> differences = [];
        void Require(bool condition, string reason) { if (!condition) differences.Add(reason); }
        Require(a.Run != b.Run, "same_run");
        Require((a.ReusesBuffer != b.ReusesBuffer) == compareWriter, "writer_mode");
        Require(a.Project == b.Project && a.Profile == b.Profile, "project/profile");
        Require(a.Plan == b.Plan && a.Content == b.Content && a.Product == b.Product, "plan/content/product");
        Require(a.Mode == b.Mode && a.Camera == b.Camera, "view/camera");
        Require(a.Route != null && a.Route == b.Route, "route");
        Require(a.ReplayHash != null && a.ReplayHash == b.ReplayHash &&
            a.ReplayHash == Footer.InputDigest && b.ReplayHash == candidate.Footer.InputDigest, "input");
        Require(a.InitialProgress != null && a.InitialProgress == b.InitialProgress, "initial_progress");
        Require(a.SourceHash != null && a.SourceHash == b.SourceHash && a.Build == b.Build, "source/build");
        Require(a.Runtime == b.Runtime && a.Toolchain != null && a.Toolchain == b.Toolchain, "runtime/sdk");
        Require(a.Platform == b.Platform && a.Cpu == b.Cpu, "platform/cpu");
        Require(a.Renderer == b.Renderer && (a.Renderer == "null" ||
            a.Adapter != null && a.Adapter == b.Adapter && a.Driver != null && a.Driver == b.Driver &&
            a.VSync.HasValue && a.VSync == b.VSync && a.DebugLayer.HasValue && a.DebugLayer == b.DebugLayer), "renderer/adapter/driver");
        Require(a.Width == b.Width && a.Height == b.Height && a.Dpi == b.Dpi && a.Quality == b.Quality, "size/dpi/quality");
        Require(a.FixedDelta == b.FixedDelta && a.FrameLimit == b.FrameLimit && a.BudgetMs == b.BudgetMs, "clock/budget");
        Require(!Frames.Any(f => f.Readback) && !candidate.Frames.Any(f => f.Readback), "image_readback");
        Require(Complete && candidate.Complete, "missing_samples_or_exit");
        Require(!Frames.Concat(candidate.Frames).Any(f => f.Steps.Any(s => s.Schedule is { Omitted: > 0 })),
            "task_coverage");
        Require(Frames.All(StepsCovered) && candidate.Frames.All(StepsCovered), "step_coverage");
        static IEnumerable<(string Level, ulong Generation, ulong Tick, bool Settings, int Attempts, int Saved, long Bytes)>
            Writes(IEnumerable<TraceFrame> frames)
        {
            foreach (var frame in frames)
            {
                if (frame.Preferences is { } p)
                    yield return (frame.SourceLevel, frame.SourceGeneration, frame.TickAfter, true, p.Attempts, p.Saved, p.EncodedBytes);
                if (frame.Progress is { } s)
                    yield return (frame.SourceLevel, frame.SourceGeneration, frame.TickAfter, false, s.Attempts, s.Saved, s.EncodedBytes);
            }
        }
        Require(Writes(Frames).SequenceEqual(Writes(candidate.Frames)), "record_writes");
        int aligned = 0;
        while (aligned < markers.Count && aligned < candidate.markers.Count &&
            SameResult(Frames[markers[aligned].Index], candidate.Frames[candidate.markers[aligned].Index])) ++aligned;
        int? first = aligned < markers.Count || aligned < candidate.markers.Count ? aligned : null;
        Require(first == null, "event_order_or_result");
        Require(Footer.EventDigest != null && Footer.EventDigest == candidate.Footer.EventDigest, "event_digest");
        Require(Footer.Ticks == candidate.Footer.Ticks && Footer.Result != null && Footer.Result == candidate.Footer.Result, "final_state");
        return new(differences.Count == 0, differences.ToArray(), first,
            first is int left ? markers.ElementAtOrDefault(left) : null,
            first is int right ? candidate.markers.ElementAtOrDefault(right) : null, aligned, Gameplay, candidate.Gameplay);
    }

    private static bool StepsCovered(TraceFrame frame) => frame.TickAfter - frame.TickBefore ==
        (ulong)frame.Steps.Count(step => step.Committed) &&
        (frame.Loop.Outcome == LoopCostOutcome.Stopped || frame.Simulation != null) &&
        (frame.Characters == null || (ulong)frame.Characters.Length == frame.TickAfter - frame.TickBefore) &&
        (frame.Planes == null || (ulong)frame.Planes.Length == frame.TickAfter - frame.TickBefore);

    // A comparison uses only the selected, copied snapshots. An incomplete inventory
    // or failed reader cannot turn a missing entry into a successful release.
    public ResourceComparison CompareResources(int before, int after)
    {
        if (before < 0 || before >= after || after >= Count) throw new ArgumentOutOfRangeException(nameof(before));
        var x = Frames[before];
        var y = Frames[after];
        var a = x.Memory ?? throw new InvalidOperationException("profile_snapshot_before");
        var b = y.Memory ?? throw new InvalidOperationException("profile_snapshot_after");
        bool sameDevice = a.Ledger != null && b.Ledger?.Generation == a.Ledger.Generation;
        bool sameState = x.State.Level == y.State.Level && x.State.Checkpoint == y.State.Checkpoint &&
            x.State.Title == y.State.Title && x.State.Defeated == y.State.Defeated && x.State.Retiring == y.State.Retiring &&
            x.State.Complete == y.State.Complete && x.State.Revision == y.State.Revision &&
            x.State.Health == y.State.Health && x.State.ActiveSolvers == y.State.ActiveSolvers &&
            x.Width == y.Width && x.Height == y.Height && x.Dpi == y.Dpi && x.Paused == y.Paused &&
            x.Unfocused == y.Unfocused && x.NoSurface == y.NoSurface;
        bool full = a.Available && b.Available && a.OmittedAssets == 0 && b.OmittedAssets == 0;
        List<ResourceChange> changes = [];
        bool sameCache = sameDevice && a.CacheGeneration == b.CacheGeneration;
        static bool SameItem(AssetReading l, AssetReading r) =>
            l.Asset == r.Asset && l.Kind == r.Kind && l.Revision == r.Revision && l.Hash == r.Hash && l.Content == r.Content;
        void Add(string status, AssetReading item, ulong generation) =>
            changes.Add(new(status, $"RenderResourceCache/{item.Kind}", item.Asset, item.Revision, item.Hash,
                generation, item.Created, item.LastAcquired, item.Bytes, item.References));
        foreach (var item in b.Assets)
        {
            var prior = Array.Find(a.Assets, old => SameItem(item, old));
            bool retained = sameCache && prior.Asset != Guid.Empty && prior.Created == item.Created;
            string status = retained ? item.References == 0 ? "缓存待回收" :
                item.LastAcquired > prior.LastAcquired ? "复用" : "持有" :
                prior.Asset != Guid.Empty ? sameDevice ? "重新创建" : "设备更换后重建" :
                full ? "新增" : "首次观察";
            Add(status, item, b.CacheGeneration);
        }
        foreach (var item in a.Assets)
        {
            if (sameCache && b.Assets.Any(next => SameItem(next, item) && item.Created == next.Created)) continue;
            Add(!full ? "后续未知" : y.State.Retiring ? "旧关卡排空中" : "已离开活动缓存", item, a.CacheGeneration);
        }
        var deltas = a.Ledger == null || b.Ledger == null ? [] : b.Ledger.Domains.Select(current =>
        {
            var old = a.Ledger.Domains.Single(d => d.Domain == current.Domain);
            return new DomainChange(current.Domain, checked((long)current.LogicalBytes - (long)old.LogicalBytes),
                checked((long)current.LiveResources - (long)old.LiveResources));
        }).ToArray();
        return new(x.Loop.Sequence, y.Loop.Sequence, sameState, sameDevice, full,
            a.PrivateBytes >= 0 && b.PrivateBytes >= 0 ? b.PrivateBytes - a.PrivateBytes : null,
            a.WorkingSet >= 0 && b.WorkingSet >= 0 ? b.WorkingSet - a.WorkingSet : null,
            b.Allocated - a.Allocated, a.Handles >= 0 && b.Handles >= 0 ? b.Handles - a.Handles : null,
            b.Voices - a.Voices, b.CueBytes - a.CueBytes, changes.ToArray(), deltas);
    }

    public int[] ResourceHistory(string level, string? checkpoint) => Enumerable.Range(0, Count).Where(i =>
        Frames[i].Memory != null && Frames[i].State.Level == level && Frames[i].State.Checkpoint == checkpoint).ToArray();

    public int Align(int index, PerformanceTrace other)
    {
        if ((uint)index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
        var f = Frames[index];
        if (f.Events != 0)
        {
            int ordinal = markers.FindIndex(e => e.Index == index);
            return other.markers.ElementAtOrDefault(ordinal)?.Index ?? -1;
        }
        int occurrence = 0;
        bool Match(TraceFrame x) => x.SourceGeneration == f.SourceGeneration &&
            x.SourceLevel == f.SourceLevel && x.TickAfter == f.TickAfter && x.Events == f.Events;
        for (int i = 0; i < index; ++i) if (Match(Frames[i])) ++occurrence;
        for (int i = 0; i < other.Count; ++i) if (Match(other.Frames[i]) && occurrence-- == 0) return i;
        return -1;
    }
}
