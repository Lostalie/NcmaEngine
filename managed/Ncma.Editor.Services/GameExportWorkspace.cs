using System.Collections.Immutable;
using System.Security.Cryptography;
using Ncma.Application;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed partial class GameExportWorkspace
{
    private readonly string source;
    private readonly int owner = Environment.CurrentManagedThreadId;
    private readonly PluginProjectSnapshot initial;
    private readonly string sourceIdentity;
    public ImmutableArray<BuildProfile> Profiles { get; }
    public string Name => initial.Saved.Name;
    public Guid ProjectId => initial.Saved.ProjectId;
    public string Revision => initial.Revision;
    public ExportPlan? Plan { get; private set; }
    public ImmutableArray<CookLink> Dependencies { get; private set; } = [];
    public ImmutableArray<CookAsset> SelectedAssets { get; private set; } = [];
    private Dictionary<string, byte[]>? approvedInputs;

    private readonly AuthoringSession? authoring;
    private readonly AuthoringStamp selection;
    public GameExportWorkspace(string projectFile) : this(projectFile, null, default) { }
    internal GameExportWorkspace(string projectFile, AuthoringSession? session, AuthoringStamp stamp)
    {
        authoring = session;
        selection = stamp;
        source = Path.GetFullPath(projectFile);
        GamePayload.DirectoryPath(Path.GetDirectoryName(source)!);
        using var pins = new WorkflowPhysicalPins();
        sourceIdentity = ProjectIdentity(source, pins);
        initial = new(source, scan: true, export: true);
        Profiles = [.. initial.Analysis.Profiles.Values];
    }

    internal static string ProjectIdentity(string source, WorkflowPhysicalPins pins)
    {
        var bytes = pins.Observe(source, 65536);
        return WorkflowEvidenceRules.Digest(new { file = pins.ObservedIdentity(source),
            parent = pins.ObservedIdentity(Path.GetDirectoryName(source)!), bytes.Sha256 });
    }

    public bool IsSelectionCurrent => authoring == null || authoring.Stamp == selection;

    private void Verify()
    {
        if (owner != Environment.CurrentManagedThreadId) throw new InvalidOperationException("export_owner_thread");
        authoring?.RequireCurrent(selection);
        authoring?.RequireOffline();
    }

    public void Discard()
    {
        RequireNoOperations();
        mobile = null;
        install = null;
        preview = null;
        recovery = null;
        Plan = null;
        DependenciesReview = null;
        Dependencies = [];
        SelectedAssets = [];
        approvedInputs = null;
    }

    private ExportPlan Capture(ExportOptions options, out Dictionary<string, byte[]> inputs)
    {
        using var pins = new WorkflowPhysicalPins();
        if (authoring != null && options.ProfileId != selection.ProfileId)
            throw new InvalidOperationException("构建配置与当前工程选择不同，请重新预检。");
        if (ProjectIdentity(source, pins) != sourceIdentity) throw new InvalidOperationException("export_source_replaced");
        var capture = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        void Observe(string file, byte[] data)
        {
            if (!capture.TryAdd(file, data) && !capture[file].AsSpan().SequenceEqual(data))
                throw new InvalidOperationException("export_capture_changed");
        }
        var snapshot = new PluginProjectSnapshot(source, scan: true, capture: Observe, export: true);
        authoring?.RequireSavedEntry(selection,snapshot);
        if (snapshot.Revision != Revision || snapshot.Saved.ProjectId != ProjectId)
            throw new InvalidOperationException("export_inputs_changed");
        var root = Path.GetDirectoryName(source)!;
        var destination = ExportOutput.Check(options.OutputDirectory, root);
        string parent = Path.GetDirectoryName(destination)!;
        pins.Directory(parent);
        if (Directory.Exists(destination)) pins.Directory(destination);
        var prior = Directory.Exists(destination) ? GamePayload.Verify(destination, ProjectId, options.ProfileId) : null;
        var compiler = snapshot.Issues.Any(NeedsCompiler);
        if (snapshot.Analysis.Resolve(options.ProfileId).StartupOrder.Any(p => p.Manifest.Id == NetworkPackage.Id))
            throw new InvalidOperationException("本机回环仅用于开发试验，请使用排除 game.network 的发布配置。");
        var problems = snapshot.Issues.Where(i => !NeedsCompiler(i)).Select(i => $"{i.Domain}:{i.File}:{i.Code}").ToList();
        ExportLibraries.Capture(snapshot, options.ProfileId, problems);
        var levels = GameRenderInputs.Review(snapshot.Analysis, options.ProfileId, options.StartupScene, capture, problems, out var graphics);
        inputs = capture;
        return new ExportPlan(root, Revision + ":" + sourceIdentity, snapshot.Analysis, options,
            [.. capture.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p =>
                new ExportInput(p.Key, p.Value.LongLength, Convert.ToHexString(SHA256.HashData(p.Value))))],
            pins.ObservedIdentity(parent), prior is null ? null : new(prior.Identity, prior.Size, prior.Modules, pins.ObservedIdentity(destination)),
            compiler, problems, levels, graphics);
    }

    internal static bool NeedsCompiler(PluginScanIssue issue) => issue.Domain == UseKind.Script &&
        issue.Code == "semantic_scan_required" && issue.File.EndsWith(".cs", StringComparison.Ordinal);

    public GameDependencyReview? DependenciesReview { get; private set; }

    public GameDependencyReview ReviewOffline(WindowsGameTools locations)
    {
        Verify();
        DependenciesReview = null;
        if (Plan is not { CanBuild: true } plan) throw new InvalidOperationException("export_plan_required");
        using var tools = new GameToolchain(locations, plan);
        Guid id = Guid.NewGuid();
        string stamp = WorkflowEvidenceRules.Digest(new { id, scope = "offline-prepare-only-v1",
            plan.Hash, locations, tools.Evidence.Fingerprint });
        return DependenciesReview = new(id, plan, locations, tools.Evidence, stamp,
            System.Diagnostics.Stopwatch.GetTimestamp())
        {
            Graphics = GameRenderInputs.Describe(plan, tools.Kit, SelectedAssets, approvedInputs!)
        };
    }

    public GameBuildOperation PrepareOffline(GameDependencyReview request)
    {
        RequireIdle();
        if (request is null || !ReferenceEquals(request, DependenciesReview) ||
            System.Diagnostics.Stopwatch.GetElapsedTime(request.Created) >= TimeSpan.FromSeconds(60))
            throw new InvalidOperationException("export_prepare_review_expired");
        var inputs = Consume(request.Plan, request.Plan.Hash);
        lastPlan = request.Plan;
        switched = null;
        archived = null;
        return lastBuild = new(request, inputs, () =>
        {
            Verify();
            if (Capture(request.Plan.Options, out _).Hash != request.Plan.Hash)
                throw new InvalidOperationException("export_build_inputs_changed");
        });
    }

    public ExportPlan Preflight(ExportOptions options)
    {
        Verify();
        Discard();
        var result = Capture(options, out var data);
        if (result.CanBuild)
        {
            var graph = new CookGraph(result, data);
            Dependencies = graph.Trace;
            SelectedAssets = graph.Assets;
        }
        approvedInputs = data;
        return Plan = result;
    }

    internal Dictionary<string, byte[]> Consume(ExportPlan expected, string hash)
    {
        Verify();
        if (expected is null || !ReferenceEquals(expected, Plan) || approvedInputs is null ||
            !expected.CanBuild || expected.Hash != hash) throw new InvalidOperationException("export_review_invalid");
        var inputs = approvedInputs;
        Discard();
        if (Capture(expected.Options, out _).Hash != expected.Hash)
            throw new InvalidOperationException("export_review_stale");
        // The second pass only verifies freshness. Compile and cook from the actual reviewed bytes.
        return inputs;
    }
}
