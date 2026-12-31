#if !NCMA_SHIPPING
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Characters;
using Ncma.Gameplay;
using Ncma.Rendering;

namespace Ncma.Player.App;

// Only the local fixture owns this control object. No route file is executable.
internal sealed record ReplayEvidence(string Route, string Input, string Source, string Tools, double? BudgetMs,
    bool ReuseBuffer = false)
{
    internal string? Applied { get; set; }
    internal string? Events { get; set; }
}

internal sealed partial class PerformanceRecorder : IDisposable
{
    private readonly TraceWriter writer;
    private readonly ReplayEvidence? replay;
    private readonly long startup;
    private long observationTicks, observationAllocated, shutdownStart, transitionStart;
    private Guid session, world;
    private ulong before, after, lastPresented, lastGeneration, sourceGeneration;
    private string sourceLevel = "";
    private bool paused, wasPaused, first = true, sampleNext;
    private (uint Width, uint Height, float Scale) view;
    private RouteState prior;
    private SceneSimulationCostReport? simulation;
    private FixedStepTiming[] steps = [];
    private CharacterBatchProfile[]? characters;
    private Ncma.Physics.PhysicsBatchTiming[]? planes;
    private ResourcePoint? beforeShutdown;

    internal static void ValidatePath(string path)
    {
        if (!Path.IsPathFullyQualified(path) || Path.GetFullPath(path) != path ||
            !path.EndsWith(".nctrace", StringComparison.OrdinalIgnoreCase) ||
            File.Exists(path) || Directory.Exists(path)) throw new ArgumentException("profile_target");
        GamePayload.DirectoryPath(Path.GetDirectoryName(path)!);
        GamePayload.RequireSegment(Path.GetFileName(path));
    }

    private static string? CpuName()
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            return (key?.GetValue("ProcessorNameString") as string)?.Trim();
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return null; }
    }

    private static string Progress(GameFlowRun flow)
    {
        // Hash settings and the logical save, never write text, keys or player data to the trace.
        var options = flow.Settings.Value;
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
        {
            flow.Store.Current, flow.Store.Recovery, flow.Store.Blocked,
            options.Name, keys = options.Bindings.CopyKeys(), options.Master, options.Interface, options.Effects, options.Muted
        })));
    }

    internal PerformanceRecorder(PlayerOptions options, PlayerSource project, string renderer, PlayerPresentation? screen,
        GameLaunch? game, ReplayEvidence? evidence, Stopwatch clock)
    {
        string path = options.ProfileOutput!;
        ValidatePath(path);
        if (string.Equals(path, options.Report, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path, options.LoopStream, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("profile_target_conflict");
        replay = evidence;
        prior = State(game);
        view = screen?.ProfileView ?? default;
        var adapter = screen?.DeviceDescription;
        var type = typeof(PlayerRunner).Assembly;
#if DEBUG
        const string configuration = "Debug";
#else
        const string configuration = "Release";
#endif
        string build = $"{configuration}/{type.ManifestModule.ModuleVersionId:N}";
        var header = new TraceHeader(TraceFormat.Version, Guid.NewGuid(), project.Configuration.ProjectId,
            game?.Content.Identity.ProfileId ?? "development", game?.Content.Identity.PlanHash, build,
            game?.ContentIdentity, RuntimeInformation.OSDescription,
            $"{CpuName() ?? RuntimeInformation.ProcessArchitecture.ToString()} ({Environment.ProcessorCount})",
            adapter?.Adapter, adapter?.Driver, renderer, screen?.Identity?.Supports(Ncma.Runtime.DeviceFeatures.Validation) ?? screen?.Dx11DebugLayerEnabled, adapter?.VSync,
            game?.Content.Display.Quality ?? "project", view.Width, view.Height, view.Scale,
            options.FrameRateLimit, options.FixedDelta, Stopwatch.Frequency, evidence?.Route,
            game?.Flow is { } flow ? Progress(flow) : null, evidence?.Input, evidence?.BudgetMs,
            RuntimeInformation.FrameworkDescription, evidence?.Source, evidence?.Tools, game?.PayloadIdentity,
            project.Configuration.SceneCamera, game?.Content.Display.View ?? (screen == null ? "headless" : "development"),
            Resources(screen, game), evidence?.ReuseBuffer ?? false);
        var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.SequentialScan);
        try { writer = new(header, output); }
        catch { output.Dispose(); throw; }
        if (screen != null) screen.ProfileEnabled = true;
        startup = clock.ElapsedTicks;
    }

    private static RouteState State(GameLaunch? g)
    {
        var flow = g?.Flow;
        var level = flow?.Active;
        var progress = flow?.Store.Current;
        return new(level?.LevelId ?? "project", level?.Generation ?? 1, level?.IsTitle ?? false,
            level?.SavedCheckpoint ?? level?.CheckpointId, progress?.Revision ?? 0,
            g == null ? 0 : g.PriorHits + g.Services.LandedHits, g == null ? 0 : g.PriorImpacts + g.Services.ImpactRequests,
            flow?.Store.Writes ?? 0, flow?.SaveFailures ?? 0, flow?.Failures ?? 0, level?.Failure != null,
            progress?.Completed ?? false, level?.Health, g?.Services.Plane?.Bodies ?? 0,
            g == null ? 0 : g.PriorSteps + (g.Services.Plane?.Steps ?? 0),
            g == null ? 0 : g.PriorCues + g.Services.CuesPlayed, g == null ? 0 : g.PriorDrops + g.Services.CuesDropped,
            g?.AllowedSolvers ?? 0, g?.ActiveSolvers ?? 0, flow?.Retiring ?? false, flow?.Store.Restores ?? 0);
    }

    internal void Begin(PlaySession play, ScenePlayRuntime? runtime, GameLaunch? game)
    {
        long t = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
        characters = null;
        planes = null;
        runtime?.Characters?.BeginBatchCapture();
        game?.Services.Plane?.BeginBatchCapture();
        game?.Flow?.Settings.Record.ObserveWrites();
        game?.Flow?.Store.File.ObserveWrites();
        previousView = session == play.SessionId && world == play.Scene.World.Identity ? viewWork : null;
        session = play.SessionId;
        world = play.Scene.World.Identity;
        before = after = play.Tick;
        paused = play.State == PlayState.Paused;
        sourceLevel = prior.Level;
        sourceGeneration = prior.Generation;
        transitionStart = 0;
        steps = [];
        simulation = null;
        viewWork = null;
        observationAllocated += GC.GetAllocatedBytesForCurrentThread() - bytes;
        observationTicks += Stopwatch.GetTimestamp() - t;
    }

    internal void Simulated(PlaySession play, SceneSimulationCostReport? costs, ScenePlayRuntime? runtime, GameLaunch? game)
    {
        long t = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
        after = play.Tick;
        paused = play.State == PlayState.Paused;
        simulation = costs;
        steps = play.FixedStepTimings.ToArray();
        if (runtime?.Characters is { } actor) characters = actor.CapturedBatches.ToArray();
        if (game?.Services.Plane is { } plane) planes = plane.CapturedBatches.ToArray();
        observationAllocated += GC.GetAllocatedBytesForCurrentThread() - bytes;
        observationTicks += Stopwatch.GetTimestamp() - t;
    }

    internal void Transition() => transitionStart = Stopwatch.GetTimestamp();

    private TraceEvent Events(RouteState state, GameLaunch? game)
    {
        TraceEvent events = first ? TraceEvent.Start : 0;
        if (state.Generation != prior.Generation)
        {
            events |= state.Title ? TraceEvent.Return : TraceEvent.Enter;
            events |= game?.LevelOperation switch
            {
                "Retry" => TraceEvent.Retry, "Continue" => TraceEvent.Continue, "Complete" => TraceEvent.Complete,
                "Recover" => TraceEvent.Restore, _ => 0
            };
        }
        if (state.Checkpoint != null && state.Revision != prior.Revision) events |= TraceEvent.Checkpoint;
        if (state.Defeated && !prior.Defeated) events |= TraceEvent.Defeat;
        if (state.Complete && !prior.Complete) events |= TraceEvent.Complete;
        if (state.Hits > prior.Hits) events |= TraceEvent.Hit;
        if (state.FailedSaves > prior.FailedSaves) events |= TraceEvent.SaveFailed;
        if (state.FailedChanges > prior.FailedChanges) events |= TraceEvent.TransitionFailed;
        if (state.Restores > prior.Restores) events |= TraceEvent.Restore;
        if (paused != wasPaused) events |= paused ? TraceEvent.Pause : TraceEvent.Resume;
        return events;
    }

    internal void Publish(LoopCostSample loop, PlayerPresentation? screen, GameLaunch? game, bool advanced, LevelRelease? release)
    {
        long t = Stopwatch.GetTimestamp(), bytes = GC.GetAllocatedBytesForCurrentThread();
        var state = State(game);
        var events = Events(state, game);
        var size = screen?.ProfileView ?? default;
        if (size != view) events |= TraceEvent.ViewChanged;
        if (loop.Outcome == LoopCostOutcome.Recovered) events |= TraceEvent.DeviceRecovery;
        var costs = screen?.LastPresentationCosts;
        if (costs is { } c)
        {
            if ((c.Generation, c.HostFrame) == (lastGeneration, lastPresented) || loop.Phases.Presentation == 0)
                costs = null;
            else (lastGeneration, lastPresented) = (c.Generation, c.HostFrame);
        }
        var gpu = costs.HasValue && loop.Outcome != LoopCostOutcome.Recovered ? screen?.FrameTiming : null;
        long transition = transitionStart != 0 && (advanced || state.Retiring || prior.Retiring ||
            state.Writes != prior.Writes || state.FailedSaves != prior.FailedSaves) ?
            Math.Max(0, loop.EndedTimestamp - transitionStart) : 0;
        bool sample = release != null || sampleNext || events != 0 || state.Retiring != prior.Retiring || loop.Sequence % 60 == 0 ||
            loop.Outcome != LoopCostOutcome.Completed || costs?.Counters is { MeshUploadedBytes: > 0 } or { ResourceUploadedBytes: > 0 };
        var point = sample ? Resources(screen, game) : null;
        sampleNext = first || state.Generation != prior.Generation || loop.Outcome == LoopCostOutcome.Recovered;
        writer.Publish(new(loop, session, world, before, after, paused, screen?.Unfocused ?? false,
            screen?.CannotPresent ?? false, costs?.IncludesDiagnosticCapture ?? false, sourceLevel, sourceGeneration,
            state, events, transition, steps, simulation, costs, gpu, point, size.Width, size.Height, size.Scale,
            costs == null ? null : viewWork, characters, planes, release,
            game?.Flow?.Settings.Record.Measurement?.Capture(), game?.Flow?.Store.File.Measurement?.Capture()));
        prior = state;
        wasPaused = paused;
        view = size;
        first = false;
        observationAllocated += GC.GetAllocatedBytesForCurrentThread() - bytes;
        observationTicks += Stopwatch.GetTimestamp() - t;
    }

    internal void Closing(PlayerPresentation? screen, GameLaunch? game)
    {
        beforeShutdown = Resources(screen, game);
        shutdownStart = Stopwatch.GetTimestamp();
    }

    internal TraceFooter Finish(int exit, ulong ticks, ulong frames, string? result, bool clean)
    {
        long shutdown = Stopwatch.GetTimestamp() - shutdownStart;
        return writer.Finish(new(0, 0, 0, 0, 0, 0, 0, 0, exit, ticks, frames, result, Resources(null, null),
            startup, shutdown, clean, replay?.Applied, replay?.Events, beforeShutdown, observationTicks, observationAllocated));
    }

    public void Dispose() => writer.Dispose();
}
#endif
