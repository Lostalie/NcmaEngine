using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record BehaviourDiagnostic(string Profile, string File, int Line, int Column, string Code, string Message);
public sealed record BehaviourPreparation(Guid Id, AuthoringStamp Selection, EditorViewStamp Edit, string SourceHash,
    string Revision, string Sdk, string Framework, string ToolHash, ImmutableArray<ProjectFilePreview> Scripts,
    string Destination, string ParentIdentity, long Created);
public sealed record BehaviourCompilation(Guid Id, string Fingerprint, string InputHash, string CommandHash, long Created);

internal sealed record BehaviourInputs(AuthoringStamp Stamp, EditorViewStamp Edit, string Hash, string Revision,
    bool Debug, ImmutableArray<ProjectFilePreview> Files, byte[][] Sources);

internal sealed class BehaviourTools : IDisposable
{
    private readonly WorkflowPhysicalPins pins = new(512);
    internal PluginOfflinePack Pack { get; }
    internal PluginCompilerEnvironment Compiler { get; }
    internal string Hash { get; }
    internal BehaviourTools()
    {
        PluginCompilerEnvironment? held = null;
        try
        {
            Pack = new(pins, PluginOfflinePack.InstalledRoot);
            Compiler = held = new(Pack.Sdk, Pack.ToolStamp);
            var api = new List<object>();
            // Match the shipping script API. Never search the authoring tree
            // for libraries, MSBuild targets, analyzers or source generators.
            foreach (var type in new[] { typeof(Behaviour), typeof(Runtime.World),
                typeof(Scene.SceneDocument), typeof(Gameplay.PlaySession) })
            {
                string path = type.Assembly.Location;
                var info = pins.Observe(path, 4 * 1024 * 1024);
                string name = "ref/" + Path.GetFileName(path);
                var bytes = pins.ReadFile(path, info.Sha256, info.Bytes, 4 * 1024 * 1024);
                if (ExportLibraries.Identity(bytes) != type.Assembly.FullName)
                    throw new InvalidDataException("行为 API 与当前宿主版本不同。");
                Pack.Images.Add(name, bytes);
                api.Add(new { name, info.Sha256, identity = pins.ObservedIdentity(path) });
            }
            Hash = WorkflowEvidenceRules.Digest(new { recipe = "ncma.behaviour.csharp12.v1",
                Pack.PackStamp, Pack.ToolStamp, Compiler.Stamp, api });
        }
        catch { held?.Dispose(); pins.Dispose(); throw; }
    }

    internal void Verify()
    {
        pins.VerifyObserved();
        Compiler.RequireCurrent();
    }

    public void Dispose() { Compiler.Dispose(); pins.Dispose(); }
}

internal sealed class BehaviourCompilerCommand
{
    internal string Executable { get; } = Path.Combine(PluginOfflinePack.InstalledRoot, "dotnet.exe");
    internal string OutputDirectory { get; }
    internal string CommandLine { get; }
    internal string EnvironmentBlock { get; }
    internal string Hash { get; }

    internal BehaviourCompilerCommand(BehaviourTools tools, string output, BehaviourInputs input)
    {
        OutputDirectory = output;
        var args = new List<string>
        {
            Executable, "exec", "--fx-version", tools.Compiler.Runtime, "--roll-forward", "Disable", tools.Compiler.Compiler,
            "-noconfig", "-nostdlib+", "-target:library", "-nologo", "-langversion:12", "-codepage:65001",
            "-deterministic+", "-warnaserror+", "-nullable:enable", "-unsafe-", "-utf8output",
            "-out:" + ExportScriptModel.FileName, "-errorlog:diagnostics.sarif,version=2.1",
            "-debug:portable", "-pdb:Game.Logic.pdb", "-checksumalgorithm:SHA256",
            "-pathmap:" + output.Replace(",",",,").Replace("=","==") + "=/_/game",
            input.Debug ? "-optimize-" : "-optimize+",
            input.Debug ? "-define:DEBUG;TRACE;NET8_0" : "-define:TRACE;RELEASE;NET8_0"
        };
        args.AddRange(tools.Pack.Images.Keys.Order(StringComparer.Ordinal).Select(path => "-reference:" + path));
        args.Add("src/GlobalUsings.g.cs");
        for (int i = 0; i < input.Files.Length; ++i) args.Add($"src/s{i:D4}.cs");
        CommandLine = string.Join(" ", args.Select(WorkflowWindowsProcess.Quote));
        if (CommandLine.Length > 30000) throw new IOException("脚本编译命令超出长度限制。");
        EnvironmentBlock = WorkflowWindowsProcess.WorkerEnvironment(Executable, output);
        Hash = WorkflowEvidenceRules.Digest(new { CommandLine, EnvironmentBlock, OutputDirectory });
    }

    internal int? Run(CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        var job = new WorkflowWindowsProcess();
        long started = Stopwatch.GetTimestamp();
        int? exit = null;
        bool failedObservation = false;
        try { job.StartBehaviour(this); }
        finally
        {
            // A failed start or cancellation may still leave child processes.
            // Keep all pins and the job until the entire tree drains.
            for (;;)
            {
                try
                {
                    var state = job.Observe();
                    if (state.RootExited && state.ActiveProcesses == 0)
                    {
                        exit = state.ExitCode;
                        job.CloseDrained();
                        break;
                    }
                }
                catch (IOException) { failedObservation = true; }
                Thread.Sleep(40);
            }
        }
        cancellation.ThrowIfCancellationRequested();
        if (failedObservation || Stopwatch.GetElapsedTime(started) > TimeSpan.FromMinutes(2))
            throw new IOException("脚本编译超时或进程状态不明，未采用产物。");
        return exit;
    }
}

internal sealed record BehaviourImage(byte[] Bytes, string Hash, ExportScriptModel Metadata,
    ImmutableDictionary<string,ImmutableArray<string>> Definitions);

public sealed class BehaviourBuild
{
    private readonly CancellationTokenSource stop = new();
    private readonly TaskCompletionSource<bool> approval = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private BehaviourCompilation? waiting;
    public BehaviourCompilation? Waiting => Volatile.Read(ref waiting);
    public BehaviourPreparation Review { get; }
    public Task Completion { get; }
    public ImmutableArray<BehaviourDiagnostic> Diagnostics { get; private set; } = [];
    internal BehaviourImage? Image { get; private set; }

    internal BehaviourBuild(BehaviourPreparation review, BehaviourInputs inputs)
    {
        Review = review;
        Completion = Task.Factory.StartNew(() => Build(inputs), CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    internal void Approve(BehaviourCompilation reviewed)
    {
        if (reviewed == null || stop.IsCancellationRequested || Completion.IsCompleted ||
            Stopwatch.GetElapsedTime(reviewed.Created) >= TimeSpan.FromSeconds(60) ||
            !ReferenceEquals(Interlocked.CompareExchange(ref waiting, null, reviewed), reviewed) ||
            !approval.TrySetResult(true))
            throw new InvalidOperationException("编译确认已过期。");
    }

    public void Cancel() => stop.Cancel();

    private void Build(BehaviourInputs input)
    {
        using var tools = new BehaviourTools();
        if (tools.Hash != Review.ToolHash) throw new IOException("编译工具或引用已变化。");
        using var pins = new WorkflowPhysicalPins(1536);
        string parent = Path.GetDirectoryName(Review.Destination)!;
        pins.Directory(parent);
        if (pins.ObservedIdentity(parent) != Review.ParentIdentity) throw new IOException("暂存父目录已替换。");
        stop.Token.ThrowIfCancellationRequested();
        string work = pins.CreateStageChild(parent, Path.GetFileName(Review.Destination));
        using var stage = new CookFiles(work, 96 * 1024 * 1024);
        var inventory = new List<WorkflowEvidenceFile>();
        void Pin(string key, byte[] data)
        {
            string hash = CookGraph.Hash(data);
            pins.File(Path.GetFullPath(Path.Combine(work, key)), hash, data.Length);
            inventory.Add(new(key, data.Length, hash));
        }
        void Write(string key, byte[] data)
        {
            stop.Token.ThrowIfCancellationRequested();
            stage.Put(key, data);
            Pin(key, data);
        }
        stage.PutReviewed(tools.Pack.Images, Pin, stop.Token);
        for (int i = 0; i < input.Files.Length; ++i) Write($"src/s{i:D4}.cs", input.Sources[i]);
        Write("src/GlobalUsings.g.cs", """
            global using global::System;
            global using global::System.Collections.Generic;
            global using global::System.IO;
            global using global::System.Linq;
            global using global::System.Net.Http;
            global using global::System.Threading;
            global using global::System.Threading.Tasks;
            """u8.ToArray());
        var command = new BehaviourCompilerCommand(tools, work, input);
        string fingerprint = WorkflowEvidenceRules.Digest(new { Review.Id, input.Hash, command = command.Hash, inventory,
            tools = tools.Hash, directory = pins.ObservedIdentity(work) });
        var prepared = new BehaviourCompilation(Guid.NewGuid(), fingerprint, input.Hash, command.Hash, Stopwatch.GetTimestamp());
        try
        {
            Volatile.Write(ref waiting, prepared);
            if (!approval.Task.Wait(TimeSpan.FromSeconds(60), stop.Token)) throw new TimeoutException("等待编译确认超时。");
        }
        finally { Interlocked.Exchange(ref waiting, null); }
        tools.Verify();
        if (!Directory.EnumerateFileSystemEntries(work).Select(Path.GetFileName).Order(StringComparer.Ordinal)
            .SequenceEqual(["ref", "src"])) throw new IOException("编译输出目录被占用。");
        int? exit = command.Run(stop.Token);
        tools.Verify();
        byte[] Read(string name)
        {
            string path = Path.Combine(work, name);
            var file = pins.Observe(path, 4194304);
            return pins.ReadFile(path, file.Sha256, file.Bytes, 4194304);
        }
        Diagnostics = ReadDiagnostics(Read("diagnostics.sarif"), input);
        if (exit != 0 || !Diagnostics.IsEmpty) throw new InvalidDataException("C# 编译失败，请根据诊断修复后重试。");
        byte[] image = Read(ExportScriptModel.FileName);
        var allowed = tools.Pack.Images.Values.Select(ExportLibraries.Identity).ToHashSet(StringComparer.Ordinal);
        var model = new ExportScriptModel(image, allowed);
        if (model.Names.Length == 0) throw new InvalidDataException("没有可用的 Ncma.Behaviour 类型。");
        stop.Token.ThrowIfCancellationRequested();
        var definitions = BehaviourSourceIndex.Read(image,Read("Game.Logic.pdb"),input,model);
        Image = new(image, CookGraph.Hash(image), model, definitions);
    }

    private static ImmutableArray<BehaviourDiagnostic> ReadDiagnostics(byte[] report, BehaviourInputs input)
    {
        int offset = report.AsSpan().StartsWith(new byte[] { 0xef, 0xbb, 0xbf }) ? 3 : 0;
        using var document = JsonDocument.Parse(report.AsMemory(offset));
        var result = ImmutableArray.CreateBuilder<BehaviourDiagnostic>();
        foreach (var item in document.RootElement.GetProperty("runs")[0].GetProperty("results").EnumerateArray())
        {
            if (item.TryGetProperty("level", out var level) && level.GetString() is "note" or "none") continue;
            string path = "Scripts", code = item.GetProperty("ruleId").GetString() ?? "CS";
            int line = 0, column = 0;
            if (item.TryGetProperty("locations", out var locations) && locations.GetArrayLength() > 0 &&
                locations[0].TryGetProperty("physicalLocation", out var physical))
            {
                if (physical.TryGetProperty("region", out var region))
                {
                    if (region.TryGetProperty("startLine", out var l)) line = l.GetInt32();
                    if (region.TryGetProperty("startColumn", out var c)) column = c.GetInt32();
                }
                string name = Path.GetFileName(physical.GetProperty("artifactLocation").GetProperty("uri").GetString()) ?? "";
                if (name.Length == 8 && name.StartsWith('s') && name.EndsWith(".cs", StringComparison.Ordinal) &&
                    int.TryParse(name.AsSpan(1,4), out int index) && (uint)index < input.Files.Length)
                    path = input.Files[index].RelativePath;
            }
            string message = item.GetProperty("message").GetProperty("text").GetString() ?? "C#";
            result.Add(new(input.Stamp.ProfileId, path, line, column, code, message[..Math.Min(512, message.Length)]));
            if (result.Count >= 128) break;
        }
        return result.ToImmutable();
    }
}
