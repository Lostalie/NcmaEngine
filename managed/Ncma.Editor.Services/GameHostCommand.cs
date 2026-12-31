using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Runtime;
using Ncma.Editor.Services;

namespace Ncma.Export;

// Approved two-location smoke or separately reviewed staged level trial. No game
// arguments, working-directory probing, arbitrary executable or remote launch.
internal sealed class GameHostCommand
{
    private int consumed;
    internal void ConsumeVerifiedLaunch()
    {
        if (Interlocked.Exchange(ref consumed, 1) != 0 || !Path.IsPathFullyQualified(Executable) ||
            Path.GetFileName(Executable) != ExportTransaction.Executable)
            throw new InvalidOperationException("export_single_use_launch_required");
    }
    internal string Executable { get; }
    internal string WorkingDirectory { get; }
    internal string EnvironmentBlock { get; }
    private GameHostCommand(string directory, ExportReceipt receipt, bool preview, string? scratch)
    {
        Executable = Path.Combine(directory, ExportTransaction.Executable);
        WorkingDirectory = receipt.Folder;
        EnvironmentBlock = WorkflowWindowsProcess.WorkerEnvironment(Path.Combine(PluginOfflinePack.InstalledRoot, "dotnet.exe"),
            scratch ?? Path.Combine(receipt.Folder, "work", "local"), preview, gameProbe: true, isolated: scratch != null);
    }

    internal static string LevelApproval(ExportReceipt receipt) =>
        WorkflowEvidenceRules.Digest(new { scope = "staged-isolated-level-preview-v1", receipt.Identity });

    internal static ExportLaunch PlayLevels(GamePreviewReview review, CancellationToken token, string? scratch)
    {
        if (review.Candidate.Step != ExportStep.Staged || review.Approval != LevelApproval(review.Candidate))
            throw new InvalidOperationException("export_level_approval");
        return Launch(review.Candidate.Staging,review.Candidate,token,true,scratch);
    }

    internal static ExportLaunch Probe(string folder, ExportReceipt receipt, CancellationToken token)
        => Probe(folder,receipt,token,null);

    internal static ExportLaunch Probe(string folder, ExportReceipt receipt, CancellationToken token, string? scratch)
        => Launch(folder,receipt,token,false,scratch);

    private static ExportLaunch Launch(string folder, ExportReceipt receipt, CancellationToken token, bool preview, string? scratch)
    {
        token.ThrowIfCancellationRequested();
        var expectedFolder = receipt.Step switch
        {
            ExportStep.Staged when preview => receipt.Staging,
            ExportStep.StageLaunch when !preview => receipt.Staging,
            ExportStep.InstalledLaunch when receipt.CandidateRun?.Passed == true => receipt.Target.Destination,
            _ => throw new InvalidOperationException("export_wrong_launch_phase")
        };
        if (folder != expectedFolder || !preview && (receipt.InstallApproval is not { Length: 64 } authorization ||
            !authorization.All(char.IsAsciiHexDigitUpper)) || receipt.Artifact == null)
            throw new InvalidOperationException("export_not_approved_for_launch");
        var product = ExportTransaction.Candidate(receipt, folder, exclusive: true);
        // Retain every executable dependency, including the self-contained runtime, until the job drains.
        using var pins = new WorkflowPhysicalPins(maximumFiles: 2048);
        var file = product.Files.Single(f => f.Path == GameContent.FileName);
        var manifest = GameContent.Read(pins.ReadFile(Path.Combine(folder, file.Path), file.Sha256, file.Size, GameContent.MaxBytes),
            receipt.Artifact!.Manifest, product);
        pins.File(Path.Combine(folder, GamePayload.IndexName), receipt.Artifact.Identity);
        foreach (var binary in product.Files.Where(f =>
            f.Path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
            f.Path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
            f.Path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && !f.Path.Contains('/')))
        {
            token.ThrowIfCancellationRequested();
            pins.File(Path.GetFullPath(Path.Combine(folder, binary.Path)), binary.Sha256, binary.Size);
        }
        if (pins.ObservedIdentity(folder) != receipt.Artifact.DirectoryIdentity)
            throw new IOException("export_directory_changed");
        var command = new GameHostCommand(folder, receipt, preview, scratch);
        string logs = Path.Combine(scratch == null ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) :
            GamePayload.IsolatedProbeDirectory(scratch, receipt.Target.Project),
            "NcmaGames", preview ? "Previews" : "", receipt.Target.Project.ToString("N"), manifest.Identity.DataSlot, "Logs");
        var clock = Stopwatch.StartNew();
        var job = new WorkflowWindowsProcess();
        bool timeout = false, closed = false;
        GameReady? ready = null;
        int? exit = null;
        Process? player = null;
        int id = 0;
        long created = 0;
        ExportGraphics observedGraphics = new(manifest.Backend.ToString(), null, null, null, null, null, null);
        try
        {
            token.ThrowIfCancellationRequested();
            job.StartVerifiedPlayer(command);
            id = checked((int)job.ProcessId);
            player = Process.GetProcessById(id);
            created = player.StartTime.ToFileTimeUtc();
            string signal = Path.Combine(logs, $"ready-{id}-{created}.json");
            while (true)
            {
                var state = job.Observe();
                if (state.RootExited) { exit = state.ExitCode; break; }
                timeout |= (!preview || ready == null) && clock.Elapsed >= TimeSpan.FromSeconds(90);
                if (ready is null && File.Exists(signal))
                {
                    if (TryReady(pins, signal, out var observed))
                    {
                        if (observed!.ProcessId != id || observed.StartFileTime != created ||
                            observed.PlanHash != receipt.Target.Plan || observed.Session == Guid.Empty ||
                            observed.Ticks < 2 || observed.Frames < 3 || observed.Run == Guid.Empty ||
                            observed.Run.HasValue != (manifest.Levels != null))
                            throw new InvalidDataException("export_ready_identity");
                        GamePayload.RequireSegment(observed.Report);
                        ready = observed;
                    }
                }
                if (!closed && (!preview && ready != null || timeout || token.IsCancellationRequested))
                    closed = RequestClose(player, command.Executable);
                Thread.Sleep(50);
            }
        }
        finally
        {
            if (player != null && !closed) _ = RequestClose(player, command.Executable);
            player?.Dispose();
            for (;;)
            {
                try
                {
                    var state = job.Observe();
                    if (state.RootExited && state.ActiveProcesses == 0)
                    {
                        job.CloseDrained();
                        break;
                    }
                }
                catch (IOException) { timeout = true; }
                Thread.Sleep(100);
            }
        }

        ExportLaunch Fail(string reason) => new(id, true, exit, 0, 0, reason, null, clock.ElapsedMilliseconds) { Graphics = observedGraphics };
        if (token.IsCancellationRequested) return Fail("cancelled");
        if (timeout || !preview && clock.Elapsed >= TimeSpan.FromSeconds(90)) return Fail("timeout");
        if (exit != 0 && File.Exists(Path.Combine(logs, $"failed-{id}-{created}.json")) &&
            TryReady(pins, Path.Combine(logs, $"failed-{id}-{created}.json"), out var failed) &&
            failed!.ProcessId == id && failed.StartFileTime == created && failed.PlanHash == receipt.Target.Plan)
        {
            GamePayload.RequireSegment(failed.Report);
            using var report = JsonDocument.Parse(WindowsGameSdk.Read(pins, Path.Combine(logs, failed.Report), 1024 * 1024));
            var error = report.RootElement;
            if (error.GetProperty("game").GetProperty("planHash").GetString() == receipt.Target.Plan &&
                error.GetProperty("exitCode").GetInt32() == exit && error.TryGetProperty("graphics", out var failure))
            {
                observedGraphics = ReadGraphics(failure);
                return Fail("graphics_failed:" + observedGraphics.FailedStage);
            }
        }
        if (exit != 0 || ready is null || !preview && !closed) return Fail("launch_incomplete");
        byte[] data = WindowsGameSdk.Read(pins, Path.Combine(logs, ready.Report), 1024 * 1024);
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        var game = root.GetProperty("game");
        if (!root.TryGetProperty("graphics", out var graphics)) return Fail("runtime_graphics_report_missing");
        observedGraphics = ReadGraphics(graphics);
        if (observedGraphics.Requested != manifest.Backend.ToString() || observedGraphics.Actual != observedGraphics.Requested ||
            graphics.GetProperty("compiled").GetString() != observedGraphics.Requested || observedGraphics.FailedStage != null ||
            string.IsNullOrEmpty(observedGraphics.Adapter) || string.IsNullOrEmpty(observedGraphics.ApiVersion) ||
            graphics.GetProperty("generation").GetUInt64() == 0)
            return Fail("runtime_graphics_mismatch");
        if (game.GetProperty("planHash").GetString() != receipt.Target.Plan ||
            manifest.Levels == null && root.GetProperty("sessionId").GetGuid() != ready.Session ||
            root.GetProperty("projectId").GetGuid() != manifest.Identity.ProjectId ||
            root.GetProperty("exitCode").GetInt32() != 0 ||
            root.GetProperty("renderer").GetString() != manifest.Backend.PlayerKey() ||
            root.GetProperty("validationErrors").GetUInt64() != 0 ||
            root.GetProperty("validationWarnings").GetUInt64() != 0 ||
            root.GetProperty("shutdownErrors").GetArrayLength() != 0)
            return Fail("runtime_report_mismatch");
        string[] loaded = game.GetProperty("native").Deserialize<string[]>()!;
        var expected = product.Files.Where(f => f.Path.StartsWith("plugins/", StringComparison.Ordinal))
            .Select(f => Path.GetFileName(f.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (manifest.Levels == null)
        {
            if (!expected.SetEquals(loaded)) return Fail("runtime_native_set");
        }
        else if (!ValidateRoute(manifest, root, ready, expected)) return Fail("runtime_level_report");
        var assemblies = game.GetProperty("managed").Deserialize<string[]>()!;
        if (!assemblies.Contains("Game.Logic") ||
            assemblies.Any(name => !product.Files.Any(f => f.Path == name + ".dll")))
            return Fail("runtime_managed_set");
        ulong frames = root.GetProperty("renderedFrames").GetUInt64();
        ulong ticks = root.GetProperty("tick").GetUInt64();
        if (frames < ready.Frames || ticks < ready.Ticks) return Fail("runtime_empty");
        uint solvers = (manifest.Box2D ? 1u : 0) | (manifest.Jolt ? 2u : 0);
        uint active = game.GetProperty("activeSolvers").GetUInt32();
        if (game.TryGetProperty("payload", out var identity) && identity.GetString() != product.Identity)
            return Fail("runtime_payload_identity");
        if (manifest.PhysicsLink != null &&
            (!game.TryGetProperty("binarySolvers", out var compiled) || compiled.GetUInt32() != manifest.PhysicsLink.Solvers ||
             !game.TryGetProperty("closingNative", out var closing) ||
             !closing.EnumerateArray().Any(v => v.GetString() == "NcmaPhysics.dll")))
            return Fail("runtime_solver_binary");
        if (game.GetProperty("allowedSolvers").GetUInt32() != solvers || (active & ~solvers) != 0 ||
            ((active & 1) != 0) != manifest.Box2D || game.GetProperty("planeSteps").GetUInt64() != (manifest.Box2D ? ticks : 0))
            return Fail("runtime_physics_set");
        string reportHash = CookGraph.Hash(data);
        if (!preview)
        {
            // Preserve the exact bytes whose hash is recorded by the journal. Never
            // search a user data folder for a similarly named report during review.
            string jobFolder = GamePayload.DirectoryPath(receipt.Folder);
            if (ExportJournal.Stamp(jobFolder) != receipt.Target.JobIdentity) return Fail("runtime_job_identity");
            using var copy = new FileStream(Path.Combine(jobFolder, "run-" + reportHash + ".json"),
                FileMode.CreateNew, FileAccess.Write, FileShare.None);
            copy.Write(data);
            copy.Flush(true);
        }
        return new(id, true, exit, frames, ticks, root.GetProperty("reason").GetString()!, reportHash, clock.ElapsedMilliseconds)
            { Graphics = observedGraphics };
    }

    private static ExportGraphics ReadGraphics(JsonElement data)
    {
        string? Field(string name)
        {
            var value = data.GetProperty(name).GetString();
            if (value is { Length: > 256 } || value?.Any(char.IsControl) == true)
                throw new InvalidDataException("runtime_graphics_field");
            return value;
        }
        return new(Field("requested")!, Field("actual"), Field("adapter"), Field("driver"), Field("apiVersion"),
            data.GetProperty("validation").Deserialize<bool?>(), Field("failedStage"));
    }

    internal static bool ValidateRoute(GameContent content, JsonElement root, GameReady ready, HashSet<string> packaged)
    {
        var game = root.GetProperty("game");
        if (content.Levels == null || ready.Run==null || ready.Run==Guid.Empty || ready.Ticks<2 || ready.Frames<3 ||
            ready.PlanHash!=content.Identity.PlanHash || game.GetProperty("planHash").GetString()!=ready.PlanHash ||
            !game.TryGetProperty("route", out var route) || route.GetProperty("run").GetGuid()!=ready.Run) return false;
        var segments = route.GetProperty("segments");
        int count = segments.GetArrayLength();
        if (count is < 1 or > 193 || segments[0].GetProperty("session").GetGuid() != ready.Session ||
            segments[0].GetProperty("level").GetString() != content.Levels[content.Entry].Id ||
            segments[0].GetProperty("ticks").GetUInt64() < ready.Ticks ||
            segments[0].GetProperty("frames").GetUInt64() < ready.Frames ||
            segments[count-1].GetProperty("session").GetGuid() != root.GetProperty("sessionId").GetGuid() ||
            segments[count-1].GetProperty("world").GetGuid() != root.GetProperty("worldId").GetGuid()) return false;
        ulong ticks = route.GetProperty("earlierTicks").GetUInt64(), frames = route.GetProperty("earlierFrames").GetUInt64();
        ulong hits = route.GetProperty("earlierHits").GetUInt64();
        bool compacted = count==193 && segments[1].GetProperty("generation").GetUInt64()>2;
        if (!compacted && (ticks!=0 || frames!=0 || hits!=0)) return false;
        ulong generation = 0, sequence = 0;
        int previous = -1;
        var sessions = new HashSet<Guid> { Guid.Empty };
        var worlds = new HashSet<Guid> { Guid.Empty };
        var observed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var combined = new HashSet<string>(game.GetProperty("native").Deserialize<string[]>()!, StringComparer.OrdinalIgnoreCase);
        var assemblies = new HashSet<string>(game.GetProperty("managed").Deserialize<string[]>()!, StringComparer.Ordinal);
        var seenManaged = new HashSet<string>(StringComparer.Ordinal);
        if (!combined.IsSubsetOf(packaged) || !assemblies.Contains("Game.Logic")) return false;
        foreach (var part in segments.EnumerateArray())
        {
            int index = content.LevelIndex(part.GetProperty("level").GetString()!);
            ulong stamp = part.GetProperty("generation").GetUInt64(), request = part.GetProperty("sequence").GetUInt64();
            if (index < 0 || stamp <= generation || !sessions.Add(part.GetProperty("session").GetGuid()) ||
                !worlds.Add(part.GetProperty("world").GetGuid()) ||
                (generation == 0 ? stamp != 1 || request != 0 : request <= sequence)) return false;
            bool gap = compacted && generation==1;
            if ((!gap && stamp!=checked(generation+1)) || request<stamp-1) return false;
            string? operation = part.GetProperty("operation").GetString();
            bool title = index==content.Entry;
            bool valid = operation switch
            {
                "Launch" => generation==0 && title,
                "NewGame" or "Recover" or "Continue" => !title && (gap || previous==content.Entry),
                "Retry" => !title && (gap || previous==index),
                "Enter" => !title && (gap || previous!=content.Entry),
                "Complete" or "Title" => title && generation!=0 && (gap || previous!=content.Entry),
                _ => false
            };
            if (!valid || generation==0 && operation!="Launch") return false;
            if (part.GetProperty("checkpoint").GetString() is { } point &&
                (operation is not ("Continue" or "Retry" or "Recover") ||
                 !content.Levels[index].Checkpoints.Any(c=>c.Id==point))) return false;
            generation = stamp;
            sequence = request;
            previous = index;
            hits = checked(hits + part.GetProperty("hits").GetUInt64());
            ticks = checked(ticks + part.GetProperty("ticks").GetUInt64());
            frames = checked(frames + part.GetProperty("frames").GetUInt64());
            var level = content.Levels[index];
            var names = new HashSet<string>(part.GetProperty("native").Deserialize<string[]>()!, StringComparer.OrdinalIgnoreCase);
            var required = packaged.Where(n => n switch
            {
                "NcmaAnimationKernel.dll" => level.Skin,
                "NcmaText.dll" => level.Fonts,
                _ => true
            });
            var loaded = part.GetProperty("managed").Deserialize<string[]>()!;
            if (!names.IsSubsetOf(packaged) || !names.IsSupersetOf(required) ||
                !loaded.Contains("Game.Logic") || !assemblies.IsSupersetOf(loaded)) return false;
            seenManaged.UnionWith(loaded);
            observed.UnionWith(names);
        }
        return combined.IsSupersetOf(observed) &&
            (compacted || combined.SetEquals(observed) && assemblies.SetEquals(seenManaged)) &&
            hits == game.GetProperty("landedHits").GetUInt64() &&
            ticks == root.GetProperty("tick").GetUInt64() && frames == root.GetProperty("renderedFrames").GetUInt64();
    }

    private static bool TryReady(WorkflowPhysicalPins pins, string path, out GameReady? value)
    {
        value = null;
        byte[] data;
        try { data = WindowsGameSdk.Read(pins, path, 8192); }
        catch (IOException) { return false; } // writer still owns FileShare.None
        value = JsonSerializer.Deserialize<GameReady>(data) ?? throw new InvalidDataException("export_ready_invalid");
        return true;
    }

    private static bool RequestClose(Process player, string executable)
    {
        try
        {
            player.Refresh();
            return !player.HasExited && player.MainWindowHandle != 0 &&
                string.Equals(player.MainModule?.FileName, executable, StringComparison.OrdinalIgnoreCase) &&
                player.CloseMainWindow();
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { return false; }
    }
}
