using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;

namespace Ncma.Export;

// Only called by the human-approved two-location smoke operation. No game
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
    private GameHostCommand(string directory, ExportReceipt receipt)
    {
        Executable = Path.Combine(directory, ExportTransaction.Executable);
        WorkingDirectory = receipt.Folder;
        EnvironmentBlock = WorkflowWindowsProcess.WorkerEnvironment(Path.Combine(PluginOfflinePack.InstalledRoot, "dotnet.exe"),
            Path.Combine(receipt.Folder, "work", "local"));
    }

    internal static ExportLaunch Probe(string folder, ExportReceipt receipt, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var expectedFolder = receipt.Step switch
        {
            ExportStep.StageLaunch => receipt.Staging,
            ExportStep.InstalledLaunch when receipt.CandidateRun?.Passed == true => receipt.Target.Destination,
            _ => throw new InvalidOperationException("export_wrong_launch_phase")
        };
        if (folder != expectedFolder || receipt.InstallApproval is not { Length: 64 } authorization ||
            !authorization.All(char.IsAsciiHexDigitUpper) || receipt.Artifact == null)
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
        var command = new GameHostCommand(folder, receipt);
        string logs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NcmaGames", receipt.Target.Project.ToString("N"), manifest.Identity.DataSlot, "Logs");
        var clock = Stopwatch.StartNew();
        var job = new WorkflowWindowsProcess();
        bool timeout = false, closed = false;
        GameReady? ready = null;
        int? exit = null;
        Process? player = null;
        int id = 0;
        try
        {
            token.ThrowIfCancellationRequested();
            job.StartVerifiedPlayer(command);
            id = checked((int)job.ProcessId);
            player = Process.GetProcessById(id);
            long created = player.StartTime.ToFileTimeUtc();
            string signal = Path.Combine(logs, $"ready-{id}-{created}.json");
            while (true)
            {
                var state = job.Observe();
                if (state.RootExited) { exit = state.ExitCode; break; }
                timeout |= clock.Elapsed >= TimeSpan.FromSeconds(90);
                if (ready is null && File.Exists(signal))
                {
                    if (TryReady(pins, signal, out var observed))
                    {
                        if (observed!.ProcessId != id || observed.StartFileTime != created ||
                            observed.PlanHash != receipt.Target.Plan || observed.Session == Guid.Empty ||
                            observed.Ticks < 2 || observed.Frames < 3)
                            throw new InvalidDataException("export_ready_identity");
                        GamePayload.RequireSegment(observed.Report);
                        ready = observed;
                    }
                }
                if (!closed && (ready != null || timeout || token.IsCancellationRequested))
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

        ExportLaunch Fail(string reason) => new(id, true, exit, 0, 0, reason, null, clock.ElapsedMilliseconds);
        if (token.IsCancellationRequested) return Fail("cancelled");
        if (timeout || clock.Elapsed >= TimeSpan.FromSeconds(90)) return Fail("timeout");
        if (exit != 0 || ready is null || !closed) return Fail("launch_incomplete");
        byte[] data = WindowsGameSdk.Read(pins, Path.Combine(logs, ready.Report), 1024 * 1024);
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        var game = root.GetProperty("game");
        if (game.GetProperty("planHash").GetString() != receipt.Target.Plan ||
            root.GetProperty("sessionId").GetGuid() != ready.Session ||
            root.GetProperty("projectId").GetGuid() != manifest.Identity.ProjectId ||
            root.GetProperty("exitCode").GetInt32() != 0 ||
            root.GetProperty("renderer").GetString() != "d3d11" ||
            root.GetProperty("validationErrors").GetUInt64() != 0 ||
            root.GetProperty("validationWarnings").GetUInt64() != 0 ||
            root.GetProperty("shutdownErrors").GetArrayLength() != 0)
            return Fail("runtime_report_mismatch");
        string[] loaded = game.GetProperty("native").Deserialize<string[]>()!;
        var expected = product.Files.Where(f => f.Path.StartsWith("plugins/", StringComparison.Ordinal))
            .Select(f => Path.GetFileName(f.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!expected.SetEquals(loaded)) return Fail("runtime_native_set");
        var assemblies = game.GetProperty("managed").Deserialize<string[]>()!;
        if (!assemblies.Contains("Game.Logic") ||
            assemblies.Any(name => !product.Files.Any(f => f.Path == name + ".dll")))
            return Fail("runtime_managed_set");
        ulong frames = root.GetProperty("renderedFrames").GetUInt64();
        ulong ticks = root.GetProperty("tick").GetUInt64();
        if (frames < ready.Frames || ticks < ready.Ticks) return Fail("runtime_empty");
        uint solvers = (manifest.Box2D ? 1u : 0) | (manifest.Jolt ? 2u : 0);
        uint active = game.GetProperty("activeSolvers").GetUInt32();
        if (game.GetProperty("allowedSolvers").GetUInt32() != solvers || (active & ~solvers) != 0 ||
            ((active & 1) != 0) != manifest.Box2D || game.GetProperty("planeSteps").GetUInt64() != (manifest.Box2D ? ticks : 0))
            return Fail("runtime_physics_set");
        return new(id, true, exit, frames, ticks, root.GetProperty("reason").GetString()!, CookGraph.Hash(data), clock.ElapsedMilliseconds);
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
