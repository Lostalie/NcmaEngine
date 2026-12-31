using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Runtime;

namespace Ncma.Export;

public sealed record ExportOptions(string ProfileId, string OutputDirectory, string? StartupScene = null,
    string? DisplayName = null, string? RuntimeMode = null, string? Renderer = null, bool UseNeutralView = false);
public sealed record ExportSceneGraphics(string File, string Profile, bool Skinning, bool HighShadows, bool PostProcessing);
public sealed record ExportLevelView(string Id, Guid? Camera, Guid? UiDocument);
public sealed record ExportInput(string File, long Length, string Sha256);
public sealed record PreviousGame(string Identity, long Size, ImmutableArray<string> Modules, string DirectoryIdentity);
public sealed record ExportModule(string PluginId, string Id, string BuildUnit, int? NativeAbi)
{
    public string Key => PluginId + ":" + Id;
}
public sealed record ExportPlugin(string Id, string Version, string ManifestSha256, string Source, string License);

// Cold, immutable plan. Never an authorization; neither a command line nor a live scene.
public sealed class ExportPlan
{
    public const string Recipe = GraphicsBackends.Dx11Recipe;
    public string TargetRecipe => Render.Backend.WindowsRecipe();
    public ImmutableArray<ExportSceneGraphics> Graphics { get; }
    public ImmutableArray<ExportLevelView> LevelViews { get; }
    public string SourceRoot { get; }
    public string SourceRevision { get; }
    public ExportOptions Options { get; }
    public string ParentIdentity { get; }
    public BuildProfile Profile { get; }
    public PluginResolution Closure { get; }
    public RuntimePhysicsPlan Physics { get; }
    public RuntimeRenderPlan Render { get; }
    public ImmutableArray<ExportModule> Modules { get; }
    public ImmutableArray<ExportPlugin> Plugins { get; }
    public ImmutableSortedDictionary<string, bool> PluginRequests { get; }
    public ImmutableArray<RuntimeBuildUnit> Units { get; }
    public ImmutableArray<string> ToolUnits { get; }
    public ImmutableArray<ExportInput> Inputs { get; }
    public ImmutableArray<string> Diagnostics { get; }
    public PreviousGame? Previous { get; }
    public string InputHash { get; }
    public string RecipeHash { get; }
    public string Hash { get; }
    public long InputBytes { get; }
    public long EstimatedBytes { get; }
    public string ScriptRoot { get; }
    public bool RequiresScriptCompilation { get; }
    public bool CanBuild => Diagnostics.IsEmpty;
    public ImmutableArray<string> AddedModules => Difference(Modules.Select(m => m.Key), Previous?.Modules ?? []);
    public ImmutableArray<string> RemovedModules => Difference(Previous?.Modules ?? [], Modules.Select(m => m.Key));

    private static ImmutableArray<string> Difference(IEnumerable<string> left, IEnumerable<string> right)
        => [.. left.Except(right, StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    private static string Digest(object value) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    internal ExportPlan(string root, string revision, PluginAnalysis analysis, ExportOptions options,
        ImmutableArray<ExportInput> inputs, string parentIdentity, PreviousGame? previous, bool deferredScripts, IEnumerable<string> problems,
        ImmutableArray<ExportLevelView> levelViews, ImmutableArray<ExportSceneGraphics> graphics)
    {
        Graphics = graphics;
        LevelViews = levelViews;
        SourceRoot = root;
        SourceRevision = revision;
        Previous = previous;
        ParentIdentity = parentIdentity;
        Options = options;
        PluginRequests = analysis.Project.Selection.Plugins.ToImmutableSortedDictionary(
            choice => choice.Manifest.Id, choice => choice.Enabled, StringComparer.Ordinal);
        var resolution = analysis.Resolve(options.ProfileId);
        var p = resolution.Profile;
        if (options.StartupScene is { } entry)
        {
            if (!p.Scenes.Value.Contains(entry) || p.Purpose == BuildPurpose.LowSpec && entry != p.StartupScene.Value ||
                (p.Purpose is BuildPurpose.CombatTest or BuildPurpose.Demo or BuildPurpose.Benchmark) &&
                entry == analysis.Project.StartupScene) throw new ArgumentException("export_entry_scope");
            p = p with { StartupScene = new(entry, ValueOrigin.Review) };
        }
        if (options.DisplayName is { } name)
        {
            if (string.IsNullOrWhiteSpace(name) || name != name.Trim() || name.Length > 128 || name.Any(char.IsControl))
                throw new ArgumentException("export_display_name");
            p = p with { Brand = new(p.Brand.Value with { DisplayName = name }, ValueOrigin.Review) };
        }
        if (options.RuntimeMode is { } runtime)
        {
            if (runtime is not ("FrameworkDependent" or "SelfContained")) throw new ArgumentException("export_runtime_mode");
            p = p with { RuntimeMode = new(runtime, ValueOrigin.Review) };
        }
        if (options.Renderer is { } renderer)
        {
            _ = GraphicsBackends.Parse(renderer);
            p = p with { Renderer = new(renderer, ValueOrigin.Review) };
        }
        if (!LevelViews.Select(l => l.Id).SequenceEqual(p.Levels.Select(l => l.Id)))
            throw new InvalidDataException("export_level_views");
        Profile = p;
        ScriptRoot = analysis.Project.ScriptRoot.Value;
        RequiresScriptCompilation = deferredScripts;
        Closure = resolution with { Profile = p };
        Physics = new(analysis.Project, Closure);
        Render = new(Closure, Physics);
        Plugins = [.. Closure.StartupOrder.Select(c => new ExportPlugin(c.Manifest.Id, $"{c.Manifest.Version.Major}.{c.Manifest.Version.Minor}.{c.Manifest.Version.Patch}",
            c.Manifest.ManifestSha256, c.Source.ToString(), c.Manifest.License))];
        Modules = [.. Closure.StartupOrder.SelectMany(c => c.Manifest.Modules.Where(m => m.Scope == ModuleScope.Runtime)
            .Select(m => new ExportModule(c.Manifest.Id, m.Id, Render.ResolveUnit(m.BuildUnit), m.NativeAbi)))];
        Units = RuntimeBuildUnit.Resolve(analysis.Project, Closure, Render, out _);
        ToolUnits = [.. Closure.StartupOrder.SelectMany(c => c.Manifest.Modules)
            .Where(m => m.Scope == ModuleScope.Tool).Select(m => m.BuildUnit).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
        var diagnostics = new SortedSet<string>(problems, StringComparer.Ordinal);
        // A successful preflight may authorize compiling the captured .cs set, never executing it.
        // Plugin disable/preview still require a fully resolved domain. Build must close this proof.
        if (Closure.UnverifiedDomains.Any(d => d != UseKind.Script || !RequiresScriptCompilation))
            diagnostics.Add("export_incomplete_scan");
        if (p.Configuration.Value != "Release" && p.Distributable) diagnostics.Add("shipping_requires_release");
        if (Render.View == RuntimeView.None) diagnostics.Add("export_renderer_required");
        // A reviewed migration substitutes the engine-owned adapter for this build only.
        // Source pins and their original hashes remain intact in the authoring snapshot.
        if (Render.RequiresMigration && !options.UseNeutralView)
            diagnostics.Add($"render_provider_migration_required:{Render.PluginId}:{RuntimeRenderPlan.SharedUnit}->{RuntimeRenderPlan.NeutralUnit}");
        if (Modules.Select(m => m.Key).Distinct(StringComparer.Ordinal).Count() != Modules.Length)
            diagnostics.Add("export_duplicate_runtime_module");
        Diagnostics = [.. diagnostics];
        Inputs = inputs;
        InputBytes = inputs.Sum(i => i.Length);
        // Last measured package if available, otherwise raw selected data only. Neither is a size guarantee.
        EstimatedBytes = previous?.Size ?? inputs.Where(i => p.Scenes.Value.Contains(i.File) || p.DynamicAssets.Value.Contains(i.File)
            || p.AssetRoots.Value.Any(r => i.File.StartsWith(r + "/", StringComparison.Ordinal))).Sum(i => i.Length);
        InputHash = Digest(inputs);
        RecipeHash = Digest(new { Recipe = TargetRecipe, Profile, LevelViews, Graphics, ScriptRoot, RequiresScriptCompilation, Plugins, Modules, Units, ToolUnits, Physics.Box2D, Physics.Jolt, Render.View,
            providers = Closure.Providers.ToArray(), edges = Closure.Edges, fallbacks = Closure.Fallbacks });
        Hash = Digest(new { SourceRoot, SourceRevision, InputHash, RecipeHash, Options, ParentIdentity, Previous, Diagnostics });
    }
}
