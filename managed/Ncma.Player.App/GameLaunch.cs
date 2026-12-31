using System.Reflection;
using System.Security.Cryptography;
using Ncma.Application;
using Ncma.Application.Runtime;
using Ncma.Assets.Runtime;
using Ncma.Characters;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Scripting;
using Ncma.Ui;

namespace Ncma.Player.App;

internal sealed record PlayerSource(string Root, ProjectConfiguration Configuration, string GameplayAssemblyPath);
internal sealed record ShippingLink(string ContentHash, Assembly[] Scripts, ComponentModule[] Roots);

// Attribute each cadence interval to its opening frame. Causes may overlap;
// the total counts a paused interval only once. No event list or per-frame objects.
internal struct GamePauseTimes
{
    private ulong episodes;
    private double total, focusMs, surfaceMs, keyMs, scriptMs;
    private bool paused, unfocused, cannotPresent, key, script;

    internal void Observe(double intervalMs, bool isPaused, bool lostFocus, bool noSurface, bool byKey, bool byScript)
    {
        if (paused)
        {
            total += intervalMs;
            if (unfocused) focusMs += intervalMs;
            if (cannotPresent) surfaceMs += intervalMs;
            if (key) keyMs += intervalMs;
            if (script) scriptMs += intervalMs;
        }
        else if (isPaused) ++episodes;
        paused = isPaused;
        unfocused = isPaused && lostFocus;
        cannotPresent = isPaused && noSurface;
        key = isPaused && byKey;
        script = isPaused && byScript;
    }

    internal readonly GamePauseSummary Summary() => new(episodes, total, focusMs, surfaceMs, keyMs, scriptMs,
        paused, unfocused, cannotPresent, key, script);
}

// No alternate project, probing folder or caller-supplied argument parsing in the shipping entry.
internal sealed partial class GameLaunch : IDisposable
{
    private readonly RuntimeSceneImage[] images;
    private readonly Assembly[] scripts;
    private readonly ComponentRegistry components;
    internal readonly PlayerSource Source;
    internal readonly GameContent Content;
    internal GameServices Services { get; private set; }
    internal GameFlowRun? Flow { get; }
    internal bool Ready => ready;
    internal bool RequiresCharacterPhysics { get; }
    internal (RuntimeSceneImage Image, ComponentRegistry Components) Select(int index) => (images[index], components);
    internal readonly PlayerOptions Options;
    internal (RuntimeSceneImage Image, ComponentRegistry Components) Baked => (images[Content.Entry], components);

    // Bounded internal locations only. A game or SDK exception message, filename,
    // arbitrary Data payload and stack text must never become export diagnostics.
    internal static string FailureSite(Exception error)
    {
        Exception origin = error;
        for (int i = 0; i < 4 && error.InnerException is { } cause; ++i)
        {
            error = cause;
            if (error.TargetSite is not null) origin = error;
        }
        var trace = new System.Diagnostics.StackTrace(origin, fNeedFileInfo: false);
        string code = error is System.ComponentModel.Win32Exception native
            ? $"win32-{native.NativeErrorCode}" : $"{error.HResult:X8}";
        for (int i = 0; i < Math.Min(24, trace.FrameCount); ++i)
        {
            var method = trace.GetFrame(i)?.GetMethod();
            if (method?.DeclaringType is not { } type) continue;
            string? assembly = type.Assembly.GetName().Name;
            if (assembly != "NcmaPlayer" && assembly?.StartsWith("Ncma.", StringComparison.Ordinal) != true) continue;
            string site = $"{type.Name}.{method.Name}";
            if (site.Length <= 96 && site.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_'))
                return code + ":" + site;
        }
        return code;
    }

    internal GameLaunch(string root, ShippingLink linked, string localData, bool preview = false, bool isolated = false)
    {
        var seal = GamePayload.Verify(root);
        PayloadIdentity = seal.Identity;
#if !NCMA_SHIPPING
        ContentIdentity = linked.ContentHash;
#endif
        var inventory = seal.Files.ToDictionary(f => f.Path, StringComparer.Ordinal);
        byte[] Read(string relative, int budget)
        {
            if (!inventory.TryGetValue(relative, out var item) || item.Size < 0 || item.Size > budget)
                throw new InvalidDataException("game_read_budget");
            string path = Path.Combine(root, relative);
            using var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (file.Length != item.Size) throw new InvalidDataException("game_file_changed");
            var bytes = new byte[(int)item.Size];
            file.ReadExactly(bytes);
            if (Convert.ToHexString(SHA256.HashData(bytes)) != item.Sha256)
                throw new InvalidDataException("game_bytes_changed");
            return bytes;
        }
        Content = GameContent.Read(Read(GameContent.FileName, GameContent.MaxBytes), linked.ContentHash, seal);
        var id = Content.Identity;
        var display = Content.Display;
        Source = new(root, new(1, id.ProjectId, id.DisplayName, "", "", Content.Backend.ToString(), [], Content.Box2D || Content.Jolt,
            display.Camera, null, Content.Shaders, Content.Post, null, Content.Shadows), "");
        scripts = linked.Scripts;
        components = CompositionRegistry.Build(linked.Roots);
        images = new RuntimeSceneImage[Content.Scenes.Length];
        long total = 0;
        for (int i = 0; i < images.Length; ++i)
        {
            var info = Content.Scenes[i];
            var bytes = Read(info.File, World.MaxSnapshotBytes);
            if ((total += bytes.Length) > 256 * 1024 * 1024) throw new InvalidDataException("game_scene_bytes");
            var image = RuntimeSceneImage.Read(bytes, info.Sha256, components);
            if (image.ObjectCount != info.ObjectCount) throw new InvalidDataException("game_object_count");
            var snapshot = image.CopySnapshot();
            CharacterComponents.RequireComposition(snapshot);
            if (Content.Levels != null && CharacterComponents.HasPhysics(snapshot)) RequiresCharacterPhysics = true;
            if (CharacterComponents.HasPhysics(snapshot) && !Content.Jolt)
                throw new InvalidDataException("game_scene_jolt_required");
            if (SceneUiState.Resolve(snapshot, null) is { } ui &&
                !Content.Resources.Any(r => r.Kind == "Ui" && r.File == ui.Path && r.Sha256 == ui.Hash.ToUpperInvariant()))
                throw new InvalidDataException("game_scene_ui_missing");
            if (Ncma.Rendering.Scene.ScenePostProcessPreflight.HasGeometry(snapshot))
            {
                if (display.View == "Flat2D") throw new InvalidDataException("game_scene_geometry");
                if (SceneShadowState.Read(snapshot)?.Quality == Ncma.Assets.SceneShadowQuality.High && Content.Shadows is null)
                    throw new InvalidDataException("game_scene_shadows");
                if (Ncma.Rendering.Scene.ScenePostProcessPreflight.HasSettings(snapshot) && Content.Post is null)
                    throw new InvalidDataException("game_scene_post");
            }
            if (Content.Levels is { } catalog)
            {
                GameLevel level = catalog[i];
                if (level.Skin != snapshot.Objects.Any(o => o.Components.Any(c => c.TypeId == SkinnedMeshData.TypeId)) ||
                    level.Fonts && SceneUiState.Resolve(snapshot, null) == null)
                    throw new InvalidDataException("game_level_modules");
                if (display.View == "Flat2D")
                {
                    if (SceneUiState.Resolve(snapshot, null) == null || SceneAssetPreparation.References(snapshot).Length != 0 ||
                        snapshot.Objects.SelectMany(o => o.Components).Any(c =>
                            c.TypeId.StartsWith("ncma.render.", StringComparison.Ordinal) ||
                            c.TypeId.StartsWith("ncma.animation.", StringComparison.Ordinal) ||
                            c.TypeId == "ncma.action.definition"))
                        throw new InvalidDataException("game_flat_scene");
                }
                else
                {
                    var cameras = snapshot.Objects.Where(o => o.Components.Any(c => c.TypeId == CameraData.TypeId)).ToArray();
                    if (!Ncma.Rendering.Scene.ScenePostProcessPreflight.HasGeometry(snapshot) ||
                        cameras.Length != 1 || cameras[0].Id != level.Camera)
                        throw new InvalidDataException("game_level_camera");
                }
                foreach (var point in level.Checkpoints)
                    if (!snapshot.Objects.Any(o => o.Id == point.ObjectId && o.Components.Any(c => c.TypeId == "ncma.transform")))
                        throw new InvalidDataException("game_level_anchor");
            }
            images[i] = image;
        }
        if (isolated) localData = GamePayload.IsolatedProbeDirectory(Path.GetTempPath(), id.ProjectId);
        var storage = new GameStorage(id, localData, preview);
        Options = new(null, false, Content.Backend.PlayerKey(), null, 1d / 60, double.PositiveInfinity, storage.Report, false, false)
        {
            FrameRateLimit = display.FrameLimit,
            WindowSize = new((uint)display.Width, (uint)display.Height),
            WindowMode = display.Fullscreen ? Platform.WindowMode.BorderlessPixels : Platform.WindowMode.Windowed
        };
        if (Content.Levels != null) Flow = new(Content, storage);
        Services = new(storage, Content.Resources, (r, limit) => Read(r.File, limit)) { Level = Flow?.Active };
        Services.Activate();
    }

    // Bounded launch-to-close cadence, not a GPU timer. Includes pacing, pause and minimized spans.
    // Quantize to upper deciles of one millisecond; keep the actual peak including the overflow bin.
    private readonly ulong[] intervals = new ulong[10_001];
    private long lastStamp;
    private GamePauseTimes pauseTimes;
    private ulong samples, hitches;
    private double milliseconds, peak;
    internal uint AllowedSolvers, ActiveSolvers, BinarySolvers;
    internal string[]? ClosingNative, ClosingManaged;
    internal readonly string PayloadIdentity;

    internal void ObserveBeforeClose()
    {
        if (!ready) return;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        ClosingNative = LoadedNative(process);
        ClosingManaged = LoadedManaged();
    }

    internal GameFrameSummary? Cadence()
    {
        if (samples == 0) return null;
        double Percent(int percent)
        {
            ulong cumulative = 0, target = (samples * (ulong)percent + 99) / 100;
            for (int i = 0; i < intervals.Length - 1; ++i)
                if ((cumulative += intervals[i]) >= target) return i / 10d;
            return peak;
        }
        return new(samples, milliseconds, Percent(50), Percent(95), Percent(99), peak, hitches, pauseTimes.Summary());
    }

    private void ObserveCadence(PlayStatus status, PlayerPresentation presentation)
    {
        long stamp = System.Diagnostics.Stopwatch.GetTimestamp();
        double dt = 0;
        if (lastStamp != 0)
        {
            dt = System.Diagnostics.Stopwatch.GetElapsedTime(lastStamp, stamp).TotalMilliseconds;
            intervals[(int)Math.Min(intervals.Length - 1, Math.Ceiling(dt * 10))]++;
            ++samples;
            if (dt > 80) ++hitches;
            milliseconds += dt;
            peak = Math.Max(peak, dt);
        }
        pauseTimes.Observe(dt, status.State == PlayState.Paused, presentation.Unfocused,
            presentation.CannotPresent, Services.KeyPause, Services.ScriptPause);
        lastStamp = stamp;
    }

    private bool ready;
    internal string[] Modules { get; private set; } = [];
    internal string[] Types { get; private set; } = [];
    internal string[] Native { get; private set; } = [];

    internal void ObserveFrame(PlayStatus status, PlayerPresentation presentation)
    {
        ObserveCadence(status, presentation);
        if (ready || status.Tick < 2) return;
        ulong presented = presentation.TotalPresentedFrames;
        if (presented < 3) return;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        ReadModules(process);
        Signal(process, status, presented);
    }

    private void ReadModules(System.Diagnostics.Process process)
    {
        Modules = LoadedManaged();
        Native = LoadedNative(process);
        Types = components.Describe().Select(c => c.TypeId).Order(StringComparer.Ordinal).ToArray();
    }

    private static string[] LoadedManaged() => AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic)
            .Select(a => a.GetName().Name ?? "").Where(n => n.StartsWith("Ncma", StringComparison.Ordinal) || n == "Game.Logic")
            .Order(StringComparer.Ordinal).ToArray();
    private string[] LoadedNative(System.Diagnostics.Process process) =>
        process.Modules.Cast<System.Diagnostics.ProcessModule>()
            .Where(m => string.Equals(Path.GetDirectoryName(m.FileName), Path.Combine(Source.Root, "plugins"), StringComparison.OrdinalIgnoreCase))
            .Select(m => m.ModuleName).Order(StringComparer.Ordinal).ToArray();

    internal void SignalFailure(PlayerReport result)
    {
        if (result.ReportError != null || result.ExitCode == 0 || result.Graphics?.FailedStage == null) return;
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var notice = new GameReady(process.Id, process.StartTime.ToFileTimeUtc(), Content.Identity.PlanHash,
            result.SessionId, result.Tick, result.RenderedFrames, Path.GetFileName(Options.Report));
        string path = Path.Combine(Path.GetDirectoryName(Options.Report)!, $"failed-{process.Id}-{notice.StartFileTime}.json");
        using var stream = File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        System.Text.Json.JsonSerializer.Serialize(stream, notice);
        stream.Flush(true);
    }

    private void Signal(System.Diagnostics.Process process, PlayStatus status, ulong submitted)
    {
        var notice = new GameReady(process.Id, process.StartTime.ToFileTimeUtc(), Content.Identity.PlanHash,
            status.SessionId, status.Tick, submitted, Path.GetFileName(Options.Report)) { Run = Flow?.RunId };
        string file = Path.Combine(Path.GetDirectoryName(Options.Report)!, notice.Name);
        using var signal = File.Open(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        System.Text.Json.JsonSerializer.Serialize(signal, notice);
        signal.Flush(true);
        ready = true;
    }

    internal void Link(ScriptCatalogService catalog)
    {
        catalog.InstallLinked(scripts);
        if (!Content.Scripts.SequenceEqual(catalog.Snapshot.Types.Select(t => t.TypeName).Order(StringComparer.Ordinal)))
            throw new InvalidDataException("game_script_catalog");
        foreach (var image in images) _ = catalog.ResolveBindings(image);
    }

    internal PreparedSceneAssetLease Prepare(int? target = null)
    {
        var refs = images.SelectMany(i => SceneAssetPreparation.References(i.CopySnapshot())).Distinct();
        using var packages = RuntimePackageSet.Prepare(Source.Root, Content.Identity.ProjectId, refs, Content.PackagesHash);
        using var lease = packages.AcquireLease();
        if (target is int index) return SceneAssetPreparation.FromLease(images[index].CopySnapshot(), lease);
        for (int i = 0; i < images.Length; ++i)
        {
            if (i == Content.Entry) continue;
            using var prepared = SceneAssetPreparation.FromLease(images[i].CopySnapshot(), lease);
        }
        return SceneAssetPreparation.FromLease(images[Content.Entry].CopySnapshot(), lease);
    }

    internal static SceneUiActions Actions(UiDefinition definition) => LevelUiRoutes.Describe(definition);

    public void Dispose()
    {
        Flow?.Close();
        Services.Dispose();
    }
}
