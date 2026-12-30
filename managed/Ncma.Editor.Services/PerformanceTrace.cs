using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Rendering;
using Ncma.Physics;

namespace Ncma.Editor.Services;

/// <summary>Bounded offline data. Opening a capture never opens its project, code, or resources.</summary>
public sealed partial class PerformanceTrace
{
    internal TraceHeader Header { get; }
    internal TraceFrame[] Frames { get; }
    internal TraceFooter Footer { get; }
    public string Sha256 { get; }
    public Guid Run => Header.Run;
    public string? Route => Header.Route;
    public int Count => Frames.Length;
    public bool Complete => Footer.ExitCode == 0 && Footer.ShutdownClean && Count > 0 &&
        Footer.Produced == Footer.Written && Footer.Result != null && Frames.All(f => f.Loop.Outcome != LoopCostOutcome.Faulted);

    private PerformanceTrace(TraceHeader header, TraceFrame[] frames, TraceFooter footer, string sha256)
    {
        Header = header;
        Frames = frames;
        Footer = footer;
        Sha256 = sha256;
        Index();
    }

    public static PerformanceTrace Open(string file, CancellationToken cancellation = default)
    {
        if (!Path.IsPathFullyQualified(file) || !file.EndsWith(".nctrace", StringComparison.OrdinalIgnoreCase) ||
            file != Path.GetFullPath(file)) throw new InvalidDataException("profile_path");
        GamePayload.DirectoryPath(Path.GetDirectoryName(file)!);
        GamePayload.RequireSegment(Path.GetFileName(file));
        if ((File.GetAttributes(file) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidDataException("profile_link");
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan);
        return Read(stream, cancellation);
    }

    internal static PerformanceTrace Read(Stream input, CancellationToken cancellation = default)
    {
        if (!input.CanSeek || input.Position != 0 || input.Length is < 56 or > TraceFormat.MaxBytes)
            throw new InvalidDataException("profile_size");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var fileHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Take(Span<byte> target)
        {
            if (input.Length - input.Position < target.Length + 32L) throw new InvalidDataException("profile_truncated");
            input.ReadExactly(target);
            hash.AppendData(target);
            fileHash.AppendData(target);
        }
        var buffer = new byte[TraceFormat.MaxBlock];
        int Length()
        {
            Span<byte> prefix = stackalloc byte[4];
            Take(prefix);
            int n = BinaryPrimitives.ReadInt32LittleEndian(prefix);
            if (n is 0 or < -TraceFormat.MaxBlock or > TraceFormat.MaxBlock) throw new InvalidDataException("profile_block");
            return n;
        }
        T Block<T>(int length)
        {
            if (length < 1) throw new InvalidDataException("profile_order");
            var data = buffer.AsSpan(0, length);
            Take(data);
            var value = JsonSerializer.Deserialize<T>(data, TraceFormat.Json);
            // v1 is canonical. Missing, repeated, reordered and unknown members are rejected.
            if (value is null || !data.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(value, TraceFormat.Json)))
                throw new InvalidDataException("profile_noncanonical");
            return value;
        }
        Take(buffer.AsSpan(0, 8));
        if (!buffer.AsSpan(0, 8).SequenceEqual(TraceFormat.Magic)) throw new InvalidDataException("profile_magic");
        var h = Block<TraceHeader>(Length());
        Validate(h);
        var frames = new List<TraceFrame>();
        ulong previous = 0;
        long end = 0;
        int size;
        while ((size = Length()) > 0)
        {
            cancellation.ThrowIfCancellationRequested();
            if (frames.Count >= TraceFormat.MaxFrames) throw new InvalidDataException("profile_frame_budget");
            var f = Block<TraceFrame>(size);
            if (f.Loop.Sequence <= previous || f.Loop.StartedTimestamp < end) throw new InvalidDataException("profile_order");
            if (f.View?.SameDrawsAs is ulong reference)
            {
                if (frames.Count == 0 || reference != previous || f.View.Scene?.Draws is not { Length: 0 } ||
                    !TraceFormat.CanReuse(frames[^1], f))
                    throw new InvalidDataException("profile_draw_reference");
                f = f with { View = f.View with { SameDrawsAs = null,
                    Scene = f.View.Scene with { Draws = frames[^1].View!.Scene!.Draws } } };
            }
            Validate(f);
            previous = f.Loop.Sequence;
            end = f.Loop.EndedTimestamp;
            frames.Add(f);
        }
        var footer = Block<TraceFooter>(-size);
        if (input.Length - input.Position != 32) throw new InvalidDataException("profile_trailer");
        Span<byte> actual = stackalloc byte[32];
        input.ReadExactly(actual);
        fileHash.AppendData(actual);
        if (!CryptographicOperations.FixedTimeEquals(actual, hash.GetHashAndReset()))
            throw new InvalidDataException("profile_digest");
        if (footer.Written != (ulong)frames.Count || footer.Produced < previous ||
            footer.Produced > long.MaxValue || footer.Produced < footer.Written ||
            footer.QueueDrops > footer.Produced - footer.Written ||
            footer.Produced - footer.Written - footer.QueueDrops != footer.BudgetDrops ||
            footer.StartupTicks < 0 || footer.ShutdownTicks < 0 || footer.ProducerTicks < 0 || footer.ProducerAllocated < 0 ||
            footer.WriterTicks < 0 || footer.WriterAllocated < 0 || footer.ObservationTicks < 0 || footer.ObservationAllocated < 0 ||
            footer.SteadyWriterTicks < 0 || footer.SteadyWriterTicks > footer.WriterTicks ||
            footer.SteadyWriterAllocated < 0 || footer.SteadyWriterAllocated > footer.WriterAllocated ||
            !Digest(footer.Result) || !Digest(footer.InputDigest) || !Digest(footer.EventDigest))
            throw new InvalidDataException("profile_accounting");
        Validate(footer.BeforeShutdown);
        Validate(footer.AfterShutdown);
        return new(h, frames.ToArray(), footer, Convert.ToHexString(fileHash.GetHashAndReset()));
    }

    private static bool Digest(string? value) => value is null || TraceFormat.Hash(value);
    private static bool Label(string? value, int maximum = 256) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maximum && !value.Any(char.IsControl) &&
        !value.Contains(@":\") && !value.Contains(@"\\");
    private static void Validate(TraceHeader h)
    {
        if (h.Version != TraceFormat.Version || h.Run == Guid.Empty || h.Project == Guid.Empty ||
            h.Frequency is <= 0 or > 100_000_000_000 || h.FixedDelta is <= 0 or > 1 ||
            h.FrameLimit is < 1 or > 240 || h.BudgetMs is <= 0 or > 60000 ||
            h.Width > 65536 || h.Height > 65536 || h.Dpi is < 0 or > 256 ||
            !Label(h.Profile) || !Label(h.Platform) || !Label(h.Build) || !Label(h.Cpu) ||
            !Label(h.Quality) || !Label(h.Mode) || !Label(h.Renderer) || !Label(h.Runtime) ||
            h.Route != null && !Label(h.Route) || h.Toolchain != null && !Label(h.Toolchain) ||
            h.Adapter != null && !Label(h.Adapter) || h.Driver != null && !Label(h.Driver) ||
            !Digest(h.InitialProgress) || !Digest(h.Content) || !Digest(h.SourceHash) ||
            !Digest(h.Product) || !Digest(h.ReplayHash) || !Digest(h.Plan))
            throw new InvalidDataException("profile_identity");
        Validate(h.Ready);
    }

    private static void Validate(ResourcePoint? point)
    {
        if (point == null) return;
        if (point.Assets is null or { Length: > 128 } || point.OmittedAssets is < 0 or > 512 ||
            point.Available && (point.PrivateBytes < 0 || point.WorkingSet < 0 || point.Handles < 0) ||
            point.Managed < 0 || point.Allocated < 0 || point.Gen0 < 0 || point.Gen1 < 0 || point.Gen2 < 0 ||
            point.Voices is < 0 or > 8 || point.CueBytes < 0 || point.GcCommitted < 0 ||
            point.GcFragmented < 0 || point.Assemblies < 0 || point.Contexts < 0 ||
            point.Assets.Select(a => a.Created).Distinct().Count() != point.Assets.Length ||
            point.Assets.Any(a => a.Asset == Guid.Empty || !Label(a.Kind, 32) || !TraceFormat.Hash(a.Hash) ||
                a.Content != null && !TraceFormat.Hash(a.Content) || a.Textures is { Length: > 6 } ||
                a.Textures != null && (a.Kind != "material" || a.Textures.Any(id => id == 0 || id >= a.Created)) ||
                a.Created > a.LastAcquired || a.References < 0 || a.Bytes > long.MaxValue) ||
            point.Ledger is { } ledger && (ledger.Generation == 0 || ledger.Domains is not { Length: 8 } ||
                ledger.Domains.Select(x => x.Domain).Distinct().Count() != 8 ||
                ledger.Domains.Any(x => !Enum.IsDefined(x.Domain) || x.LogicalBytes > long.MaxValue || x.LiveResources > long.MaxValue)))
            throw new InvalidDataException("profile_resources");
    }

    private static void ValidateBatch(PhysicsBatchTiming batch, PhysicsDimension dimension, ulong? previous)
    {
        if (batch.Dimension != dimension || batch.Sequence == 0 ||
            previous.HasValue && batch.Sequence - 1 != previous.Value ||
            batch.Bodies < 0 || batch.Characters < 0 || batch.VelocityInputs < 0 || batch.Contacts < 0 ||
            batch.Preparation < 0 || batch.Upload < 0 || batch.Invoke < 0 || batch.ReadStates < 0 ||
            batch.Publish < 0 || batch.NativeMilliseconds < 0 ||
            dimension == PhysicsDimension.Two && (batch.Characters != 0 || batch.Contacts != 0 ||
                batch.VelocityInputs > batch.Bodies) ||
            dimension == PhysicsDimension.Three && (batch.VelocityInputs != batch.Characters || batch.Upload.HasValue))
            throw new InvalidDataException("profile_numerical_batch");
    }

    private static void Validate(in TraceFrame f)
    {
        var l = f.Loop;
        var p = l.Phases;
        if (l.StartedTimestamp < 0 || l.EndedTimestamp < l.StartedTimestamp || !Enum.IsDefined(l.Outcome) ||
            l.OwnerAllocatedBytes < 0 || f.Session == Guid.Empty || f.World == Guid.Empty || f.TickAfter < f.TickBefore ||
            f.TransitionTicks < 0 || f.TransitionTicks > l.EndedTimestamp - l.StartedTimestamp ||
            p.Control < 0 || p.Platform < 0 || p.Intents < 0 || p.Agent < 0 || p.BeginPresentation < 0 ||
            p.Input < 0 || p.Simulation < 0 || p.Presentation < 0 || p.Recovery < 0 || p.Pacing < 0 ||
            (decimal)p.Control + p.Platform + p.Intents + p.Agent + p.BeginPresentation + p.Input +
                p.Simulation + p.Presentation + p.Recovery + p.Pacing != l.EndedTimestamp - l.StartedTimestamp ||
            l.PresentReturnIntervalTicks < 0 || l.PresentReturnTimestamp < l.StartedTimestamp || l.PresentReturnTimestamp > l.EndedTimestamp ||
            f.Width > 65536 || f.Height > 65536 || f.Dpi is < 0 or > 256 || !Label(f.SourceLevel) ||
            f.SourceGeneration == 0 || f.State.Generation < f.SourceGeneration || !Label(f.State.Level) ||
            f.State.Checkpoint != null && !Label(f.State.Checkpoint) || f.State.AllowedSolvers > 3 ||
            (f.State.ActiveSolvers & ~f.State.AllowedSolvers) != 0 || ((int)f.Events & ~65535) != 0 ||
            f.Steps is null or { Length: > 64 })
            throw new InvalidDataException("profile_frame");
        ulong tick = f.TickBefore;
        long last = l.StartedTimestamp;
        int tasks = 0;
        foreach (var step in f.Steps)
        {
            if (step.Start < last || step.End < step.Start || step.End > l.EndedTimestamp || tick == ulong.MaxValue ||
                step.Attempt != tick + 1 || step.Setup < 0 || step.Callbacks < 0 || step.Input < 0 || step.Preflight < 0 ||
                step.Coupled < 0 || step.Prepare < 0 || step.Install < 0 || step.Observer < 0 || step.Metadata < 0 ||
                step.Instances < 0 || step.Receipts < 0 || step.Render < 0 || step.Owner < 0 ||
                (decimal)(step.Setup ?? 0) + (step.Callbacks ?? 0) + (step.Input ?? 0) + (step.Preflight ?? 0) +
                    (step.Coupled ?? 0) + (step.Prepare ?? 0) + (step.Install ?? 0) + (step.Observer ?? 0) > step.End - step.Start ||
                (decimal)(step.Metadata ?? 0) + (step.Instances ?? 0) + (step.Receipts ?? 0) + (step.Render ?? 0) > (step.Prepare ?? 0))
                throw new InvalidDataException("profile_step");
            if (step.Schedule is { } batch)
            {
                if (step.Owner == 0 || !TraceFormat.Hash(batch.Graph) || batch.Omitted is < 0 or > 128 ||
                    batch.Tasks == null || (tasks += batch.Tasks.Length) > 96 || batch.Omitted + batch.Tasks.Length > 128)
                    throw new InvalidDataException("profile_task_budget");
                foreach (var task in batch.Tasks)
                {
                    if (!Label(task.Id, 128) || task.State is not ("computed" or "failed" or "unfinished") ||
                        task.Allocated < 0 || task.BudgetBytes < 0 ||
                        (task.State == "unfinished"
                            ? task.Start != null || task.Duration != null || task.Thread != null ||
                                task.Allocated != null || task.BudgetBytes != null
                            : task.Thread is null or <= 0 || task.Start is not long origin || task.Duration is not long span ||
                                span < 0 || origin < step.Start || origin > step.End || span > step.End - origin))
                        throw new InvalidDataException("profile_task");
                }
            }
            if (step.Committed) tick++;
            last = step.End;
        }
        if (tick > f.TickAfter || f.Simulation is { } sim && (sim.Advance.SessionId != f.Session ||
            sim.Advance.WorldId != f.World || sim.Advance.TickBefore != f.TickBefore ||
            sim.Advance.TickAfter != f.TickAfter || sim.Advance.CpuWallMilliseconds < 0 ||
            !Enum.IsDefined(sim.Advance.Kind) || !Enum.IsDefined(sim.Advance.State) ||
            sim.LastCharacterStep is { } c && (c.PlaySessionId != f.Session || c.WorldId != f.World ||
                c.Tick != f.TickAfter || c.Native.LastStepMilliseconds < 0)))
            throw new InvalidDataException("profile_simulation");
        int committed = f.Steps.Count(step => step.Committed);
        if (f.Characters?.Length > committed || f.Planes?.Length > committed)
            throw new InvalidDataException("profile_uncommitted_batch");
        ulong? movement = null, plane = null;
        ulong characterTick = f.TickBefore;
        foreach (var batch in f.Characters ?? [])
        {
            var actor = batch.Character;
            ValidateBatch(batch.Movement, PhysicsDimension.Three, movement);
            movement = batch.Movement.Sequence;
            if (actor.Tick != ++characterTick || actor.Tick > f.TickAfter || actor.PlaySessionId != f.Session ||
                actor.WorldId != f.World || actor.Native.Sequence != movement || actor.Native.Dimension != PhysicsDimension.Three ||
                actor.PreparationMilliseconds < 0 || actor.ActionMilliseconds < 0 || actor.RootMilliseconds < 0 ||
                actor.CombatMilliseconds < 0 || actor.QueryMilliseconds < 0 || actor.CommitObserverMilliseconds < 0 ||
                actor.Native.LastStepMilliseconds != batch.Movement.NativeMilliseconds)
                throw new InvalidDataException("profile_character");
        }
        foreach (var batch in f.Planes ?? [])
        {
            ValidateBatch(batch, PhysicsDimension.Two, plane);
            plane = batch.Sequence;
        }
        if (f.Presentation is { } view)
        {
            if (view.Generation == 0 || view.HostFrame == 0 || view.OwnerThreadAllocatedBytes < 0 ||
                view.CpuWallMilliseconds < 0 || view.IncludesDiagnosticCapture != f.Readback)
                throw new InvalidDataException("profile_present");
            foreach (var sample in Samples(f))
            {
                if (sample.Generation != view.Generation || sample.Origin > view.HostFrame ||
                    !Enum.IsDefined(sample.State) || sample.Ms < 0 ||
                    sample.State != GpuSampleState.Valid && sample.Ms != 0 ||
                    sample.Sequence == 0 != (sample.Origin == 0) ||
                    sample.Sequence == 0 && sample.State is >= GpuSampleState.Recording and <= GpuSampleState.Invalid ||
                    sample.Sequence != 0 && sample.State == GpuSampleState.Unavailable)
                    throw new InvalidDataException("profile_gpu");
            }
        }
        else if (f.FrameGpu.HasValue || f.Readback || f.View != null) throw new InvalidDataException("profile_no_present");
        if (f.View is { } work && (work.Ui == Guid.Empty || work.Ui.HasValue != work.UiRevision.HasValue ||
            work.Ui.HasValue != work.LayoutPasses.HasValue || work.Scene is { } scene && (
                work.Cache == 0 || scene.Frame != f.Presentation?.HostFrame || !scene.Cpu.GpuSubmitted ||
                scene.Draws is null or { Length: > Ncma.Rendering.Scene.SceneRenderSession.MaxCapturedDraws } || scene.Omitted is < 0 or > 8192 ||
                scene.Cpu.GeometryDraws is < 0 or > 4096 || scene.Cpu.ShadowDraws is < 0 or > 4096 ||
                scene.Cpu.GeometryDraws + scene.Cpu.ShadowDraws != scene.Draws.Length + scene.Omitted ||
                scene.Cpu.ExtractionMilliseconds < 0 || scene.Cpu.EncodeMilliseconds < 0 ||
                scene.Draws.Any(d => d.Object == Guid.Empty || d.Mesh == Guid.Empty || d.Revision == 0 ||
                    !TraceFormat.Hash(d.Hash) || d.Material == Guid.Empty || d.MaterialEntry == 0) ||
                scene.SkinSubmissionMilliseconds < 0 || scene.Animation is { } animation &&
                    (animation.Characters < 0 || animation.Bones < 0 || animation.PaletteEntries < 0 ||
                        animation.PaletteMilliseconds < 0 || animation.SampleMilliseconds < 0))))
            throw new InvalidDataException("profile_bindings");
        static bool InvalidWrites(RecordWrites? sample) => sample is { } w &&
            (w.Attempts <= 0 || w.Saved < 0 || w.Saved > w.Attempts || w.EncodedBytes < 0 ||
             w.Total < 0 || w.Flush < 0 || w.Publish < 0 || (decimal)w.Flush + w.Publish > w.Total);
        if (InvalidWrites(f.Preferences) || InvalidWrites(f.Progress) ||
            (decimal)(f.Preferences?.Total ?? 0) + (f.Progress?.Total ?? 0) > l.EndedTimestamp - l.StartedTimestamp)
            throw new InvalidDataException("profile_record_cost");
        if (f.Release is { } release && (release.Request == 0 || release.Generation == 0 ||
            !Label(release.Level) || !Label(release.Target) || release.Attempt < 1 ||
            ((int)release.Held & ~31) != 0 || (release.Remaining & ~release.Held) != 0 ||
            release.Voices is < 0 or > 8 || release.PlaneBodies < 0 || release.CacheEntries is < 0 or > 512 ||
            release.Load < 0 || release.PrepareView < 0 || release.Start < 0 || release.Switch < 0 || release.Close < 0 ||
            (decimal)(release.Load ?? 0) + (release.PrepareView ?? 0) + (release.Start ?? 0) +
                (release.Switch ?? 0) + release.Close > f.TransitionTicks ||
            release.Attempt > 1 && (release.Load != null || release.PrepareView != null || release.Start != null ||
                release.Switch != null) || (release.Remaining != 0) != f.State.Retiring))
            throw new InvalidDataException("profile_release");
        Validate(f.Memory);
    }
}
