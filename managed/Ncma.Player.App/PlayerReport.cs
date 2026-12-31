using System.Text.Json;
using System.Text.Json.Serialization;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Rendering;
using Ncma.Interop;
namespace Ncma.Player.App;

public sealed record GamePauseSummary(ulong Episodes, double TotalMs, double UnfocusedMs, double CannotPresentMs,
    double KeyMs, double ScriptMs, bool Paused, bool Unfocused, bool CannotPresent, bool Key, bool Script);
public sealed record GameFrameSummary(ulong Samples, double DurationMs, double P50Ms, double P95Ms,
    double P99Ms, double PeakMs, ulong Over80Ms, GamePauseSummary Pauses);
public sealed record GameLevelSegment(string Level, string Operation, Guid Session, Guid World, ulong Generation,
    ulong Sequence, ulong Ticks, ulong Frames, ulong Hits, string? Checkpoint, string[] Native, string[] Managed);
public sealed record GameRouteReport(Guid Run, GameLevelSegment[] Segments, ulong EarlierTicks, ulong EarlierFrames, ulong EarlierHits,
    ulong Rejected, ulong Failures, ulong CloseFailures, ulong SaveFailures, string? LastFailure, string? LastSaveFailure,
    int Writes, int Migrations, int Restores, ulong Revision, bool Completed);
public sealed record GameSessionReport(string PlanHash, long CuesPlayed, long CuesDropped, long SavesCommitted,
    string[] Managed, string[] Native, string[] Types, uint AllowedSolvers, uint ActiveSolvers,
    ulong PlaneSteps, int PlaneBodies, ulong LandedHits, GameFrameSummary? Cadence, string? FailureStage, string? FailureSite)
{
    // null = no device was created. Zero counters alone never prove validation ran.
    public bool? Dx11DebugLayerEnabled { get; init; }
    public string? NativeFailureCode { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public uint? BinarySolvers { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Payload { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? ClosingNative { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string[]? ClosingManaged { get; init; }
    public ulong ImpactRequests { get; init; }
    public long EffectsPlayed { get; init; }
    public long InterfacePlayed { get; init; }
    public long AudioUnavailable { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GameRouteReport? Route { get; init; }
}
public readonly record struct GraphicsFrameTotals(ulong Submitted, ulong Presented, ulong Abandoned, bool Pending);

public sealed record PlayerGraphicsReport(string Requested, string? Compiled, string? Actual, string Requirement,
    string? Adapter, string? Driver, string? ApiVersion, ulong? Generation, uint? VendorId, uint? DeviceId,
    DeviceFeatures Required, DeviceFeatures? Features, bool? Validation, bool? SyncValidation, bool? ResetNotification,
    string? FailedStage, string? Guidance, NativeFailureDiagnostic? FirstFault, int Recoveries)
{
    public GraphicsFrameTotals? Frames { get; init; }
    internal static PlayerGraphicsReport Capture(GraphicsBackend request, GraphicsBackend? compiled,
        RendererDevice? device, DeviceFeatures required, string? failure, NativeFailureDiagnostic? fault, int recoveries)
    {
        string? guidance = GraphicsBackends.FailureGuidance(failure);
        return new(request.ToString(), compiled?.ToString(), device?.Backend.ToString(), request.Requirement(),
            device?.Adapter, device?.Driver, device?.ApiVersion.ToString(), device?.Generation, device?.VendorId, device?.DeviceId,
            required, device?.Features, device?.Supports(DeviceFeatures.Validation),
            request == GraphicsBackend.Vulkan ? device?.Supports(DeviceFeatures.SyncValidation) : null,
            request == GraphicsBackend.OpenGL ? device?.Supports(DeviceFeatures.ResetNotification) : null,
            failure, guidance, fault, recoveries);
    }
}

public sealed record PlayerModule(string Id, uint AbiMajor, uint AbiMinor, ulong Capabilities = 0);
public sealed record PlayerReport(int SchemaVersion, string Mode, string Renderer, Guid ProjectId, Guid SessionId,
    Guid WorldId, ulong? TargetTicks, ulong Tick, double FixedDeltaSeconds, PlayState State, int ExitCode,
    string Reason, PlayFault? Fault, string[] ShutdownErrors, string? ReportError, string? StateSha256,
    int ObjectCount, double ElapsedSeconds, PlayerModule[] Modules, ulong RenderedFrames, ulong ValidationErrors, ulong ValidationWarnings)
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public Ncma.Rendering.PresentationCostReport? PresentationCosts { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public Ncma.Characters.SceneSimulationCostReport? SimulationCosts { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public Ncma.Application.LoopCostReport? LoopCosts { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public int? FrameRateLimit { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public Ncma.Application.PresentationStageReport? PresentationStages { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public PlayerOutputReport? Output { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public Ncma.Application.ProcessMemoryReport? MemoryCheckpoints { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public Ncma.Rendering.RendererMemoryReport? ResourceMemory { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public GameSessionReport? Game { get; init; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public PlayerGraphicsReport? Graphics { get; init; }
}

public static class PlayerReports
{
    public const int MaxBytes = 1024 * 1024;
    // Check before any runtime startup. CreateNew is the final no-overwrite guard, not a TOCTOU assumption.
    public static void ValidateTarget(string path)
    {
        if (!Path.IsPathFullyQualified(path) || !path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || File.Exists(path) || Directory.Exists(path))
            throw new ArgumentException("report_target_invalid_or_exists");
        for (var part = new DirectoryInfo(Path.GetDirectoryName(path)!); part is not null; part = part.Parent)
            if (part.Exists && (part.Attributes & FileAttributes.ReparsePoint) != 0) throw new ArgumentException("report_reparse_path");
    }
    public static void Write(string path, PlayerReport report)
    {
        ValidateTarget(path);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(report, PlayerReportJsonContext.Default.PlayerReport);
        if (bytes.Length > MaxBytes) throw new ArgumentException("report_budget");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        ValidateTarget(path);
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        file.Write(bytes); file.Flush(true);
    }
}
