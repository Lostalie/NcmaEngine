using System.Text.Json;
using System.Text.Json.Serialization;
using Ncma.Application;
using Ncma.Characters;
using Ncma.Gameplay;
using Ncma.Physics;
using Ncma.Rendering;
using Ncma.Rendering.Scene;

#if NCMA_PROFILE_PLAYER
namespace Ncma.Player.App;
#else
namespace Ncma.Editor.Services;
#endif

// Source-linked by the development host and the offline reader only. No runtime
// callback, user input, document reference, native address or executable path.
internal static class TraceFormat
{
    internal const int Version = 1, MaxFrames = 32_768, MaxBlock = 128 * 1024;
    internal const long MaxBytes = 128L * 1024 * 1024;
    internal static readonly JsonSerializerOptions Json = new()
    {
        IgnoreReadOnlyProperties = true,
        MaxDepth = 18, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    internal static ReadOnlySpan<byte> Magic => "NCMATR01"u8;

    // A back-reference can only name the preceding written frame. Never alias
    // a draw across a discontinuity, a scene change or a device reset.
    internal static bool CanReuse(in TraceFrame a, in TraceFrame b) =>
        a.Loop.Sequence + 1 == b.Loop.Sequence && a.Session == b.Session && a.World == b.World &&
        a.SourceGeneration == b.SourceGeneration && a.SourceLevel == b.SourceLevel &&
        a.Presentation?.Generation == b.Presentation?.Generation && a.View?.Cache == b.View?.Cache &&
        a.View?.Scene is { Draws.Length: > 0 } x && b.View?.Scene is { } y && x.Omitted == y.Omitted;
    internal static bool Hash(string? value) =>
        value is { Length:64 } && value.All(char.IsAsciiHexDigit);
}

internal sealed record TraceHeader(int Version, Guid Run, Guid Project, string Profile, string? Plan,
    string Build, string? Content, string Platform, string Cpu, string? Adapter, string? Driver,
    string Renderer, bool? DebugLayer, bool? VSync, string Quality, uint Width, uint Height, float Dpi,
    int? FrameLimit, double FixedDelta, long Frequency, string? Route, string? InitialProgress,
    string? ReplayHash, double? BudgetMs, string Runtime, string? SourceHash, string? Toolchain,
    string? Product, Guid? Camera, string Mode, ResourcePoint? Ready, bool ReusesBuffer = false);

[Flags]
internal enum TraceEvent
{
    None=0, Start=1, Checkpoint=2, Defeat=4, Retry=8, Hit=16, Enter=32, Return=64,
    Complete=128, Pause=256, Resume=512, SaveFailed=1024, TransitionFailed=2048, DeviceRecovery=4096,
    Continue=8192, Restore=16384, ViewChanged=32768
}

internal readonly record struct RouteState(string Level, ulong Generation, bool Title, string? Checkpoint,
    ulong Revision, ulong Hits, ulong Impacts, int Writes, ulong FailedSaves, ulong FailedChanges,
    bool Defeated, bool Complete, float? Health, int Bodies, ulong PlaneSteps, long Cues, long Drops,
    uint AllowedSolvers, uint ActiveSolvers, bool Retiring, int Restores);

internal sealed record ResourcePoint(long PrivateBytes, long WorkingSet, int Handles, long Managed,
    long Allocated, int Gen0, int Gen1, int Gen2, RendererResourceLedger? Ledger,
    AssetReading[] Assets, int OmittedAssets, bool Available, ulong CacheGeneration = 0,
    int? Voices = null, long? CueBytes = null, ulong? CacheReuses = null,
    long? GcCommitted = null, long? GcFragmented = null, int? Assemblies = null, int? Contexts = null);

internal readonly record struct AssetReading(Guid Asset, string Kind, ulong Revision, ulong Bytes,
    ulong LastAcquired, ulong Created, int References, string Hash, string? Content = null, ulong[]? Textures = null);

[Flags]
internal enum LeaseOwners { None=0, View=1, Session=2, Services=4, Assets=8, Ui=16 }

internal readonly record struct RecordWrites(int Attempts, int Saved, long EncodedBytes, long Total, long Flush, long Publish);

internal sealed record LevelRelease(ulong Request, string Target, string Level, ulong Generation, bool Previous,
    int Attempt, LeaseOwners Held, LeaseOwners Remaining, int? Voices, int? PlaneBodies, int? CacheEntries,
    long? Load, long? PrepareView, long? Start, long? Switch, long Close);

internal sealed record ViewWork(ulong Cache, SubmittedScene? Scene, Guid? Ui, ulong? UiRevision, ulong? LayoutPasses, ulong? SameDrawsAs = null);

internal readonly record struct TraceFrame(LoopCostSample Loop, Guid Session, Guid World,
    ulong TickBefore, ulong TickAfter, bool Paused, bool Unfocused, bool NoSurface, bool Readback,
    string SourceLevel, ulong SourceGeneration, RouteState State, TraceEvent Events, long TransitionTicks,
    FixedStepTiming[] Steps,
    SceneSimulationCostReport? Simulation, PresentationCostReport? Presentation, FrameTimingPair? FrameGpu,
    ResourcePoint? Memory, uint Width, uint Height, float Dpi, ViewWork? View = null,
    CharacterBatchProfile[]? Characters = null, PhysicsBatchTiming[]? Planes = null, LevelRelease? Release = null,
    RecordWrites? Preferences = null, RecordWrites? Progress = null);

internal sealed record TraceFooter(ulong Produced, ulong Written, ulong QueueDrops, ulong BudgetDrops,
    long WriterTicks, long WriterAllocated, long ProducerTicks, long ProducerAllocated,
    int ExitCode, ulong Ticks, ulong Frames, string? Result, ResourcePoint? AfterShutdown,
    long StartupTicks, long ShutdownTicks, bool ShutdownClean, string? InputDigest, string? EventDigest,
    ResourcePoint? BeforeShutdown = null, long ObservationTicks = 0, long ObservationAllocated = 0,
    long SteadyWriterTicks = 0, long SteadyWriterAllocated = 0);
