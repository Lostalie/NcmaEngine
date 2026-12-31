#if !NCMA_SHIPPING
using System.Diagnostics;
using System.Runtime.InteropServices;
using Ncma.Rendering;

namespace Ncma.Player.App;

// Only the current process, at the existing resource sample points. Avoid
// building a process/thread inventory to read three local counters on Windows.
internal static class ProfileProcess
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryCounters
    {
        internal uint Size, PageFaultCount;
        internal nuint PeakWorkingSet, WorkingSet, PeakPaged, Paged, PeakNonPaged, NonPaged,
            PageFile, PeakPageFile, PrivateUsage;
    }

    [DllImport("kernel32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetCurrentProcess();
    [DllImport("kernel32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int K32GetProcessMemoryInfo(nint process, ref MemoryCounters counters, uint size);
    [DllImport("kernel32.dll", ExactSpelling = true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetProcessHandleCount(nint process, out uint count);

    internal static (long Private, long WorkingSet, int Handles) Read()
    {
        if (OperatingSystem.IsWindows())
        {
            nint current = GetCurrentProcess(); // Pseudo handle. No close.
            var memory = new MemoryCounters { Size = (uint)Marshal.SizeOf<MemoryCounters>() };
            if (K32GetProcessMemoryInfo(current, ref memory, memory.Size) != 0 &&
                GetProcessHandleCount(current, out uint count) != 0)
                return checked(((long)memory.PrivateUsage, (long)memory.WorkingSet, (int)count));
        }
        using var process = Process.GetCurrentProcess();
        return (process.PrivateMemorySize64, process.WorkingSet64, process.HandleCount);
    }
}

// The game thread owns each record. Only aggregate durations and encoded byte
// counts cross into the writer. No file names, text, keys or save bytes escape.
internal sealed class RecordClock : IDisposable
{
    private int attempts, saved;
    private long total, bytes, flush, publish, start, mark;
    private Stage stage;
    private enum Stage { Idle, Prepare, Flush, Check, Publish }

    internal void Reset()
    {
        attempts = saved = 0;
        total = bytes = flush = publish = 0;
        stage = Stage.Idle;
    }

    internal RecordClock? Begin(int length)
    {
        // A rejected recursive request is included in the outer call, never
        // allowed to reset its timestamps or change the locking behavior.
        if (stage != Stage.Idle) return null;
        ++attempts;
        bytes += length;
        stage = Stage.Prepare;
        start = Stopwatch.GetTimestamp();
        return this;
    }

    internal void Flushing() { mark = Stopwatch.GetTimestamp(); stage = Stage.Flush; }
    internal void CheckedFlush() { flush += Stopwatch.GetTimestamp() - mark; stage = Stage.Check; }
    internal void Switching() { mark = Stopwatch.GetTimestamp(); stage = Stage.Publish; }
    internal void Committed() => ++saved;

    public void Dispose()
    {
        long end = Stopwatch.GetTimestamp();
        if (stage == Stage.Flush) flush += end - mark;
        if (stage == Stage.Publish) publish += end - mark;
        total += end - start;
        stage = Stage.Idle;
    }

    internal RecordWrites? Capture() => attempts == 0 ? null : new(attempts, saved, bytes, total, flush, publish);
}

internal sealed partial class GameLaunch
{
    internal readonly string ContentIdentity;
    internal string LevelOperation => operation;
}

internal sealed partial class PlayerPresentation
{
    internal bool ProfileEnabled;
    internal (uint Width, uint Height, float Scale) ProfileView =>
        (_state.FramebufferWidth, _state.FramebufferHeight, _state.ScaleX);
    internal AdapterDescription? DeviceDescription => _renderer?.DescribeFrameDevice();
    internal FrameTimingPair? FrameTiming => _renderer?.ReadFrameTiming();
    internal string ProfileDeviceDiagnostics() =>
        _loader.Modules.Single(m=>m.Kind==Ncma.Interop.ModuleKind.Renderer).ReadDiagnostics();
    internal RendererResourceLedger? ProfileLedger => _renderer?.CaptureResourceLedger();
    internal RenderResourceCache? ProfileCache => _view.Cache;

    internal ViewWork ProfileWork(ulong frame, ulong generation, ViewWork? previous)
    {
        var ui = _view.Ui?.Runtime;
        var reuse = generation != 0 && previous?.Cache == generation ? previous.Scene : null;
        return new(generation, _view.Scene?.CopySubmittedScene(frame, reuse), ui?.Stamp.Instance,
            ui?.PresentationRevision, ui?.LayoutPasses);
    }
}

public sealed partial class PlayerRunner
{
    private LevelRelease? lastRelease;

    // Kept by the lease only until all five owners have closed. The trace gets
    // scalar observations, never a view, a PlaySession or a retired game.
    private sealed class LeaseWatch(ulong request, string target, LevelContext active)
    {
        private readonly ulong generation = active.Generation;
        private readonly string level = active.LevelId;
        private int attempt;
        private bool previous;
        private long clock = Stopwatch.GetTimestamp();
        private long? load, prepare, start, publish;
        private LeaseOwners held;
        private int? voices, bodies, entries;

        private long Elapsed()
        {
            long now = Stopwatch.GetTimestamp();
            long duration = now - clock;
            clock = now;
            return duration;
        }

        internal void Loaded() => load = Elapsed();
        internal void Prepared() => prepare = Elapsed();
        internal void Started() => start = Elapsed();
        internal void Switched(bool published)
        {
            previous = published;
            if (published) publish = Elapsed();
        }

        private static LeaseOwners Held(LevelLease lease) =>
            (lease.View != null ? LeaseOwners.View : 0) | (lease.Owner != null ? LeaseOwners.Session : 0) |
            (lease.Services != null ? LeaseOwners.Services : 0) | (lease.Assets != null ? LeaseOwners.Assets : 0) |
            (lease.Ui != null ? LeaseOwners.Ui : 0);

        internal void BeforeClose(LevelLease lease)
        {
            ++attempt;
            if (attempt > 1) load = prepare = start = publish = null;
            held = Held(lease);
            voices = lease.Services?.ActiveVoices;
            bodies = lease.Services?.Plane?.Bodies;
            entries = lease.View?.Cache?.Count;
            clock = Stopwatch.GetTimestamp();
        }

        internal LevelRelease Closed(LevelLease lease) =>
            new(request, target, previous ? level : target, previous ? generation : generation + 1, previous,
                attempt, held, Held(lease), voices, bodies, entries, load, prepare, start, publish, Elapsed());
    }
}

internal sealed partial class PerformanceRecorder
{
    private ulong cacheGeneration;
    private WeakReference<RenderResourceCache>? previousCache;

    private ViewWork? viewWork, previousView;

    private ulong CacheId(RenderResourceCache? cache)
    {
        if (cache == null) return 0;
        if (previousCache == null || !previousCache.TryGetTarget(out var last) || last != cache)
        {
            ++cacheGeneration;
            previousCache = new(cache);
        }
        return cacheGeneration;
    }

    // Snapshot draw ownership while the old view is still active. A level switch
    // in the remainder of this same loop may dispose it and install another one.
    internal void Presented(PlayerPresentation? screen)
    {
        if (screen?.LastPresentationCosts is not { } costs ||
            (costs.Generation, costs.HostFrame) == (lastGeneration, lastPresented)) return;
        long t = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
        viewWork = screen.ProfileWork(costs.HostFrame, CacheId(screen.ProfileCache),
            costs.Generation == lastGeneration ? previousView : null);
        observationAllocated += GC.GetAllocatedBytesForCurrentThread() - bytes;
        observationTicks += Stopwatch.GetTimestamp() - t;
    }

    private ResourcePoint Resources(PlayerPresentation? screen, GameLaunch? game)
    {
        RendererResourceLedger? ledger = null;
        AssetReading[] assets = [];
        int omitted = 0;
        bool available = true;
        ulong? reuses = null;
        try
        {
            ledger = screen?.ProfileLedger;
            if (screen?.ProfileCache is { } cache)
            {
                CacheId(cache);
                reuses = cache.Reuses;
                var list = cache.CaptureResidency(128, out omitted);
                assets = new AssetReading[list.Length];
                for (int i = 0; i < list.Length; i++)
                {
                    var item = list[i];
                    assets[i] = new(item.Version.AssetId, item.Kind switch
                    {
                        1 => "mesh", 2 => "texture", 3 => "material", 4 => "bind-pose", 5 => "environment", _ => "other"
                    }, item.Version.Generation, item.Bytes, item.LastAcquired, item.Created, item.References, item.Fingerprint,
                        item.Version.ContentHash, item.Dependencies.Length == 0 ? null : item.Dependencies);
                }
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException) { available = false; assets = []; }
        long privateBytes = -1, workingSet = -1;
        int handles = -1;
        try
        {
            (privateBytes, workingSet, handles) = ProfileProcess.Read();
        }
        catch (Exception error) when (error is not OutOfMemoryException) { available = false; }
        var heap = GC.GetGCMemoryInfo();
        return new(privateBytes, workingSet, handles, GC.GetTotalMemory(false), GC.GetTotalAllocatedBytes(false),
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2), ledger, assets, omitted, available,
            reuses.HasValue ? cacheGeneration : 0, game?.Services.ActiveVoices, game?.Services.CueBytes, reuses,
            heap.TotalCommittedBytes, heap.FragmentedBytes, AppDomain.CurrentDomain.GetAssemblies().Length,
            System.Runtime.Loader.AssemblyLoadContext.All.Count());
    }
}
#endif
