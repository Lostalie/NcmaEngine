using Ncma.Gameplay;

namespace Ncma.Player.App;

internal sealed partial class GameLaunch
{
    // Retain the initial handshake plus the last transitions and aggregate the
    // discarded middle. Long sessions cannot overflow the bounded exit report.
    private readonly List<GameLevelSegment> segments = new(193);
    private ulong earlierTicks, earlierFrames, earlierHits, startFrame, operationId;
    private string operation = "Launch";
    private string[] native = [], managed = [];
    internal ulong PriorTicks, PriorSteps, PriorHits;
    internal long PriorCues, PriorDrops, PriorSaves, PriorEffects, PriorInterface, PriorUnavailable;
    internal ulong PriorImpacts;

    private GameLevelSegment Segment(PlayStatus status, ulong submitted) =>
        new(Flow!.Active.LevelId, operation, status.SessionId, status.WorldId, Flow.Active.Generation,
            operationId, status.Tick, submitted - startFrame, Services.LandedHits, Flow.Active.CheckpointId,
            Native, Modules);

    internal GameLevelSegment EndLevel(PlayStatus status, ulong submitted) => Segment(status, submitted);

    internal void ChangeServices(GameServices next, GameLevelSegment retired, LevelRequest request)
    {
        if (segments.Count == 192)
        {
            earlierTicks += segments[1].Ticks;
            earlierFrames += segments[1].Frames;
            earlierHits += segments[1].Hits;
            segments.RemoveAt(1);
        }
        segments.Add(retired);
        PriorTicks += retired.Ticks;
        PriorSteps += Services.Plane?.Steps ?? 0;
        PriorCues += Services.CuesPlayed;
        PriorDrops += Services.CuesDropped;
        PriorEffects += Services.EffectsPlayed;
        PriorInterface += Services.InterfacePlayed;
        PriorImpacts += Services.ImpactRequests;
        PriorUnavailable += Services.Unavailable;
        PriorSaves += Services.SavesCommitted;
        PriorHits += retired.Hits;
        startFrame += retired.Frames;
        operation = request.Operation.ToString();
        operationId = request.Sequence;
        Services.RetireTo(next);
        Services = next;
    }

    internal void ObserveTransition()
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        native = native.Union(Native, StringComparer.OrdinalIgnoreCase).ToArray();
        managed = managed.Union(Modules, StringComparer.Ordinal).ToArray();
        ReadModules(process);
    }

    internal GameRouteReport? Route(PlayStatus? final, ulong rendered)
    {
        if (final == null || Flow == null || rendered < startFrame) return null;
        var route = new GameRouteReport(Flow.RunId, [.. segments, Segment(final, rendered)], earlierTicks, earlierFrames, earlierHits,
            Flow.Rejected, Flow.Failures, Flow.CloseFailures, Flow.SaveFailures, Flow.LastFailure, Flow.LastSaveFailure,
            Flow.Store.Writes, Flow.Store.Migrations, Flow.Store.Restores, Flow.Store.Current?.Revision ?? 0,
            Flow.Store.Current?.Completed ?? false);
        Native = native.Union(Native, StringComparer.OrdinalIgnoreCase).Order(StringComparer.Ordinal).ToArray();
        Modules = managed.Union(Modules, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        return route;
    }
}
