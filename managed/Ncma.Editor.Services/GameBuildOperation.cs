using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Runtime;

namespace Ncma.Export;

public sealed record GameDependencyReview(Guid Id, ExportPlan Plan, WindowsGameTools Locations, GameToolEvidence Tools,
    string Fingerprint, long Created)
{
    public required GameGraphicsReview Graphics { get; init; }
}
public sealed record GameGraphicsReview(DeviceFeatures Required, string Programs, ImmutableArray<WorkflowEvidenceFile> Files);
public sealed record GameBuildReview(Guid Id, string Preparation, string PlanHash, string WorkingDirectory,
    string Fingerprint, long Created);

public sealed class GameBuildOperation
{
    private readonly CancellationTokenSource stop = new();
    private readonly TaskCompletionSource<bool> approval = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private GameBuildReview? waiting;
    private string phase = "start";
    public string Phase => Volatile.Read(ref phase);
    public GameBuildReview? Waiting => Volatile.Read(ref waiting);
    public Task<ExportReceipt> Result { get; }
    internal GamePayload? Verified { get; private set; }
    internal uint BinarySolvers { get; private set; }
    private readonly Action? revalidate;

    internal GameBuildOperation(GameDependencyReview request, Dictionary<string, byte[]> capture, Action? revalidate = null)
    {
        this.revalidate = revalidate;
        Result = Task.Factory.StartNew(() => Run(request, capture), CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    public void ApproveBuild(GameBuildReview request)
    {
        if (request is null || Result.IsCompleted || stop.IsCancellationRequested ||
            Stopwatch.GetElapsedTime(request.Created) >= TimeSpan.FromSeconds(60) ||
            !ReferenceEquals(Waiting,request))
            throw new InvalidOperationException("export_build_approval_expired");
        try { revalidate?.Invoke(); }
        catch { Cancel(); throw; }
        if (!ReferenceEquals(Interlocked.CompareExchange(ref waiting, null, request), request) ||
            stop.IsCancellationRequested || Stopwatch.GetElapsedTime(request.Created) >= TimeSpan.FromSeconds(60) ||
            !approval.TrySetResult(true))
            throw new InvalidOperationException("export_build_approval_expired");
    }

    public void Cancel() => stop.Cancel();
    private void PhaseChanged(string value) => Volatile.Write(ref phase, value);

    private ExportReceipt Run(GameDependencyReview request, Dictionary<string, byte[]> capture)
    {
        try
        {
            PhaseChanged("checking-tools");
            using var tools = new GameToolchain(request.Locations, request.Plan);
            if (tools.Evidence.Fingerprint != request.Tools.Fingerprint) throw new IOException("export_tools_changed");
            BinarySolvers = tools.Evidence.Solvers.Binary;
            return ExportTransaction.Build(request.Plan, tools.Evidence.Fingerprint, request.Fingerprint,
                (folders, token) => Produce(request, capture, tools, folders, token), stop.Token, product => Verified = product);
        }
        finally { Interlocked.Exchange(ref waiting, null); PhaseChanged("finished"); }
    }

    private ProductBuild Produce(GameDependencyReview request, Dictionary<string, byte[]> capture,
        GameToolchain tools, ExportFolders dirs, CancellationToken token)
    {
        var plan = request.Plan;
        PhaseChanged("offline-restore");
        using var compiler = new GameBuildInputs(plan, tools, dirs.Work, capture);
        compiler.Prepare(token);
        Guid id = Guid.NewGuid();
        string key = WorkflowEvidenceRules.Digest(new { id, request.Fingerprint, compiler.Preparation,
            target = dirs.Payload, scope = "game-compile-cook-publish-only" });
        var review = new GameBuildReview(id, compiler.Preparation, plan.Hash, dirs.Work, key, Stopwatch.GetTimestamp());
        PhaseChanged("await-compile");
        Volatile.Write(ref waiting, review);
        if (!approval.Task.Wait(TimeSpan.FromSeconds(60), token))
            throw new OperationCanceledException("export_compile_review_expired");
        token.ThrowIfCancellationRequested();
        PhaseChanged("compile");
        var model = compiler.Compile(token);
        PhaseChanged("cook");
        var components = CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module);
        var render = new GameRenderInputs(plan, dirs.Payload);
        var cooker = new GameCooker(plan, capture, tools.Kit.Cook(dirs.Work, tools.Dotnet) with { SolverKey = tools.Evidence.Solvers.Key }, token);
        var sceneTypes = new List<string[]>();
        var result = cooker.Run(dirs.Scratch, dirs.Cache, dirs.Payload, components, snapshot =>
        {
            model.Validate(snapshot);
            sceneTypes.Add(snapshot.Objects.SelectMany(o => o.Components.Select(c => c.TypeId))
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());
            render.Observe(snapshot);
        });
        using var payload = new CookFiles(dirs.Payload, GamePayload.MaxTotal);
        var manifest = render.Write(payload, tools.Kit, result, model, capture, tools.Evidence.Solvers);
        var bytes = manifest.Encode();
        string hash = CookGraph.Hash(bytes);
        payload.Put(GameContent.FileName, bytes);
        PhaseChanged("publish");
        compiler.Publish(hash, token);
        PhaseChanged("verify");
        var (symbols, runtimeFiles) = PublishedGame.Copy(plan, dirs, compiler, tools, capture, payload, token);
        var evidence = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schemaVersion = 1, plan.Hash, plan.InputHash, plan.RecipeHash, plan.Inputs, plan.Modules, plan.Units,
            plan.Profile, plan.Plugins, plan.ToolUnits, plan.RequiresScriptCompilation,
            plan.PluginRequests, plan.Closure.Providers, plan.Closure.Edges, plan.Closure.Roots,
            generatedTypes = components.Describe().Select(c => c.TypeId).Order(StringComparer.Ordinal).ToArray(),
            sceneTypes, assets = cooker.SelectedAssets, references = WindowsGameSdk.Libraries,
            runtime = new { plan.Physics.Box2D, plan.Physics.Jolt, RetentionReason = tools.Evidence.Solvers.Reason,
                view = plan.Render.View.ToString(), sceneVariants = manifest.Shaders.Packages,
                fullShaderGroup = manifest.Shadows != null || manifest.Post != null,
                sharedLibraries = WindowsGameSdk.Libraries, linkage = "Player and transitive managed core; native solver coverage in tools.Solvers" },
            tools = tools.Evidence, approvedOffline = request.Fingerprint, approvedBuild = review.Fingerprint,
            compiler.Preparation, compiler.ScriptHash, model.Names, symbols, runtimeFiles, manifest = hash,
            result.Cache, result.Paths, result.PackageIndexHash, result.Scenes, result.Resources
        });
        if (evidence.Length > 16 * 1024 * 1024) throw new IOException("export_evidence_budget");
        using var output = new FileStream(dirs.Evidence, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        output.Write(evidence);
        output.Flush(true);
        int hits = result.Cache.Count(c => c.Hit);
        return new(hash, hits, result.Cache.Length - hits);
    }
}
