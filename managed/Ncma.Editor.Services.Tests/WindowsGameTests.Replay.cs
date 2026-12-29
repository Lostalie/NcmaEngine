using System.Runtime.Loader;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Gameplay;
using Ncma.Export;
using Ncma.Platform;
using Ncma.Player.App;

internal static partial class WindowsGameTests
{
    // Additional in-process integration coverage. The three real launches and
    // their save chain remain independent. Only use our newly generated, sealed
    // fixture under the relocation test's live file pins. No user game parameter.
    private static void Replay(Example example, GamePayload payload, string root)
    {
        var script = payload.Files.Single(f => f.Path == "Game.Logic.dll");
        var scriptBytes = File.ReadAllBytes(Path.Combine(root, script.Path));
        Check(CookGraph.Hash(scriptBytes) == script.Sha256, "script changed during replay");
        using var buffer = new MemoryStream(scriptBytes, writable: false);
        var linked = AssemblyLoadContext.Default.LoadFromStream(buffer);
        var link = new ShippingLink(payload.Files.Single(f => f.Path == GameContent.FileName).Sha256,
            [linked], [global::NcmaPlayer.Generated.ComponentModule.Module]);
        var probe = Directory.CreateDirectory(Path.Combine(example.Base, "replay")).FullName;
        var first = RunReplay(example, root, link, probe, null);
        // Only scalar expectations survive. The next GameLaunch must reopen the
        // same save directory after the first runner and services have closed.
        RunReplay(example, root, link, probe, first);
    }

    private readonly record struct ReplaySave(Guid Session, byte Level, ulong Hits);

    private static ReplaySave RunReplay(Example example, string root, ShippingLink link, string probe, ReplaySave? prior)
    {
        using var game = new GameLaunch(root, link, probe);
        using var runner = new PlayerRunner();
        bool repeat = prior.HasValue;
        string name = repeat ? "reentry" : "replay";
        if (prior is { } previous)
        {
            Check(game.Services.Load(0) is [1] && game.Services.Load(1) is [var checkpoint] &&
                checkpoint == previous.Level, "reopen checkpoint before input");
            Check(example.Flat ? game.Services.Load(2) is null :
                game.Services.Load(2) is { Length: 8 } old && BitConverter.ToUInt64(old) == previous.Hits,
                "reopen hit progress before input");
        }
        else Check(game.Services.Load(0) is null && game.Services.Load(1) is null &&
            game.Services.Load(2) is null, "isolated replay storage must start empty");
        int frame = 0;
        ulong sequence = 0, pausedAt = 0;
        bool paused = false, resumed = false, muted = false, unmuted = false;
        var pixels = new List<string>();
        bool Input(PlaySession play, PlayerPresentation player, WindowState state)
        {
            ++frame;
            state.Focused = frame is 90 or 91 ? 0u : 1u;
            state.InputReset = state.Overflow = 0;
            InputEvent[] Key(char key) => [
                new() { Kind = 1, Key = key, Action = 1, Sequence = ++sequence },
                new() { Kind = 1, Key = key, Action = 0, Sequence = ++sequence }];
            InputEvent[] Tap(double x, double y) => [
                new() { Kind = 2, Action = 1, X = x, Y = y, Sequence = ++sequence },
                new() { Kind = 2, Action = 0, X = x, Y = y, Sequence = ++sequence }];

            if (frame == 5) pausedAt = play.Tick;
            if (frame == 8) paused = play.State == PlayState.Paused && play.Tick == pausedAt;
            if (frame == 12) resumed = play.State == PlayState.Running && play.Tick > pausedAt;
            if (frame == 15) muted = game.Services.Muted;
            if (frame == 19) unmuted = !game.Services.Muted;
            InputEvent[] events = frame switch
            {
                5 or 8 => Key('P'),
                12 or 15 => Key('M'),
                // On re-entry save without touching the fader. A script that
                // forgot to load its checkpoint would overwrite it with zero.
                20 when !example.Flat => Key('J'),
                20 when !repeat => Tap(462, 366),
                26 => example.Flat ? Tap(125, 450) : Tap(125, 490),
                _ => []
            };
            state.Sequence = sequence;
            if (events is [{ Kind: 2 } e, ..]) { state.PointerX = e.X; state.PointerY = e.Y; }
            player.ProcessInput(play, state, events);
            return frame is 3 or 40 or 80;
        }

        void Capture(byte[] rgba, uint w, uint h)
        {
            Check(rgba.Length == w * h * 4 && w > 0 && h > 0, "readback extent");
            int bright = 0, dark = 0;
            for (int i = 0; i < rgba.Length; i += 4)
            {
                int light = rgba[i] + rgba[i + 1] + rgba[i + 2];
                if (light > 490) ++bright;
                if (light < 240) ++dark;
            }
            Console.WriteLine($"  capture {frame} {w}x{h} dark={dark} bright={bright}");
            Check(bright > 100 && dark > 100, "empty image");
            pixels.Add(CookGraph.Hash(rgba));
            string file = repeat ? $"reentry-frame-{frame}.bmp" : $"frame-{frame}.bmp";
            SaveFrame(Path.Combine(probe, file), (int)w, (int)h, rgba);
        }

        var report = runner.VerifyGame(game, Input, Capture);
        var observed = report.Game!;
        var level = game.Services.Load(1);
        var hitBytes = game.Services.Load(2);
        ulong totalHits = hitBytes is { Length: 8 } ? BitConverter.ToUInt64(hitBytes) : 0;
        var evidence = new { report.ProjectId, report.SessionId, report.ExitCode, report.Tick, report.RenderedFrames,
            report.Reason, observed, paused, resumed, muted, unmuted, pixels, prior,
            checkpoint = level is [var value] ? (int?)value : null, totalHits };
        using var output = File.Open(Path.Combine(probe, name + ".json"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        JsonSerializer.Serialize(output, evidence);
        Console.WriteLine($"  {name} {report.Reason} {observed.FailureStage} {observed.FailureSite}; frame={frame} tick={report.Tick} pause={paused}/{resumed} mute={muted}/{unmuted} hits={observed.LandedHits} total={totalHits} cues={observed.CuesPlayed} saves={observed.SavesCommitted}");
        Check(report.ExitCode == 0 && report.Tick >= 155 && report.Fault is null && report.ShutdownErrors.Length == 0 &&
            observed.Dx11DebugLayerEnabled == true && observed.NativeFailureCode is null &&
            report.ValidationErrors == 0 && report.ValidationWarnings == 0, "replay host");
        Check(paused && resumed && muted && unmuted && pixels.Count == 3 &&
            pixels.Distinct().Count() > 1, "pause, mute or image change");
        Check(observed.Cadence?.Pauses is { Episodes: 2, Paused: false, KeyMs: > 0, UnfocusedMs: > 0,
            ScriptMs: 0, CannotPresentMs: 0 } pauses &&
            Math.Abs(pauses.TotalMs - pauses.KeyMs - pauses.UnfocusedMs) < .001,
            "manual and focus pauses must be isolated, observed and resumed");
        Check(report.ProjectId == example.ProjectId && report.SessionId != Guid.Empty &&
            report.SessionId != prior?.Session && game.Services.Load(0) is [var launches] &&
            launches == (repeat ? 2 : 1), "fresh session, same project and launch counter");
        Check(level is [var saved] && (example.Flat ? saved is >= 49 and <= 51 : saved == 0) &&
            (!repeat || saved == prior!.Value.Level),
            "checkpoint input or slider");
        Check(observed.CuesDropped == 0 && observed.CuesPlayed == (example.Flat ? 2 : 3) &&
            observed.SavesCommitted == observed.CuesPlayed, "committed audio and saves");
        Check(example.Flat ? observed.LandedHits == 0 && hitBytes is null :
            observed.LandedHits == 1 && totalHits == (repeat ? 2UL : 1UL),
            "one damage commit per strike, cumulative across sessions");
        ArchiveReplayNotice(game, report, probe, name);
        return new(report.SessionId, level![0], totalHits);
    }

    // A shipping apphost has exactly one session per PID/start time. This test
    // host has two. Consume each successful ready signal into its own evidence
    // file before the next run, without changing the shipping create-new rule.
    private static void ArchiveReplayNotice(GameLaunch game, PlayerReport report, string probe, string name, string slot = "game")
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var id = game.Content.Identity;
        string logs = Path.Combine(probe, "NcmaGames", id.ProjectId.ToString("N"), slot, "Logs");
        Check(id.DataSlot == slot && (slot is "game" or "demo") && (name is "replay" or "reentry") &&
            Path.GetDirectoryName(game.Options.Report) == logs, "isolated replay logs");
        var expected = new GameReady(process.Id, process.StartTime.ToFileTimeUtc(), id.PlanHash,
            report.SessionId, 0, 0, Path.GetFileName(game.Options.Report));
        string source = Path.Combine(logs, expected.Name);
        string archive = Path.Combine(probe, (slot == "game" ? "" : "demo-") + name + "-ready.json");
        byte[] bytes;
        using (var pins = new WorkflowPhysicalPins())
            bytes = WindowsGameSdk.Read(pins, source, 8192);
        var ready = JsonSerializer.Deserialize<GameReady>(bytes) ?? throw new InvalidDataException("ready_missing");
        Check(ready == (expected with { Ticks = ready.Ticks, Frames = ready.Frames }) &&
            ready.Ticks >= 2 && ready.Ticks <= report.Tick && ready.Frames >= 3 &&
            ready.Frames <= report.RenderedFrames, "replay ready identity and progress");
        File.Move(source, archive, overwrite: false);
        using var archived = new WorkflowPhysicalPins();
        archived.File(archive, CookGraph.Hash(bytes), bytes.Length);
    }

    internal static void SaveFrame(string path, int width, int height, byte[] rgba)
    {
        // Top-down 32-bit BMP from the test framebuffer (no desktop capture).
        using var writer = new BinaryWriter(File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None));
        writer.Write((ushort)0x4D42);
        writer.Write(checked(54 + rgba.Length));
        writer.Write(0); writer.Write(54); writer.Write(40);
        writer.Write(width); writer.Write(-height); writer.Write((ushort)1); writer.Write((ushort)32);
        writer.Write(0); writer.Write(rgba.Length); writer.Write(0L); writer.Write(0L);
        for (int i = 0; i < rgba.Length; i += 4) (rgba[i], rgba[i+2]) = (rgba[i+2], rgba[i]);
        writer.Write(rgba);
    }
}
