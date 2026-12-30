using System.Collections.Immutable;
using Ncma.Extensions;

namespace Ncma.Export;

// A description can never supply code, an assembly path, a permission or a callback.
public enum ModuleScope { Runtime, Editor, Developer, Test, Tool }
public sealed record ModuleManifest(string Id, ModuleScope Scope, string BuildUnit,
    ImmutableArray<string> Dependencies, ImmutableArray<string> Contributions)
{
    public int? NativeAbi { get; init; }
    public ImmutableArray<string> Behaviours { get; init; } = [];
}
public sealed record PluginManifest(string File, string Id, string DisplayName, ExtensionVersion Version,
    ExtensionVersion MinimumHostApi, ImmutableArray<ModuleManifest> Modules,
    ImmutableArray<ExtensionDependency> Required, ImmutableArray<ExtensionDependency> Optional,
    ImmutableArray<string> Provides, ImmutableArray<string> Requires, ImmutableArray<string> AssetRoots,
    ImmutableArray<string> Platforms, string License)
{
    public ImmutableDictionary<string, string> Fallbacks { get; init; } = ImmutableDictionary<string, string>.Empty;
    public string ManifestSha256 { get; internal init; } = "";
}
public enum PluginSource { Project, Engine, Shared, ThirdParty }
public sealed record PluginChoice(PluginManifest Manifest, bool Enabled, PluginSource Source = PluginSource.Project);
public sealed record PluginSelection(ImmutableArray<PluginChoice> Plugins, ImmutableDictionary<string, string> Providers);

public enum ValueOrigin { Default, Project, Profile, Review }
public readonly record struct Setting<T>(T Value, ValueOrigin Origin);
public sealed record WindowSettings(int Width, int Height, bool Fullscreen);
public sealed record GameBrand(string DisplayName, ExtensionVersion Version);

// Only local selections and defaults. This is NOT a resolved dependency graph or an export approval.
public sealed record BuildProfile(string File, Guid ProjectId, string ProfileId, Setting<string> Platform,
    Setting<string> Rid, Setting<string> Renderer, Setting<string> Configuration,
    Setting<string> RuntimeMode, Setting<string> Quality,
    Setting<string> StartupScene, Setting<ImmutableArray<string>> Scenes, Setting<ImmutableArray<string>> AssetRoots,
    Setting<ImmutableArray<string>> DynamicAssets, Setting<ImmutableArray<string>> Plugins,
    Setting<ImmutableArray<string>> ExcludePlugins, Setting<WindowSettings> Window, Setting<GameBrand> Brand)
{
    public BuildPurpose Purpose { get; internal init; }
    public ImmutableArray<LevelDefinition> Levels { get; internal init; } = [];
    public string? ReferenceProfile { get; internal init; }
    public string? Icon { get; internal init; }
    public bool Distributable => Purpose is BuildPurpose.Release or BuildPurpose.LowSpec or BuildPurpose.Demo;
    public bool Probes => Purpose is BuildPurpose.Benchmark or BuildPurpose.CombatTest;
    public string DataSlot => Purpose is BuildPurpose.Release or BuildPurpose.LowSpec ? "game" : Purpose.ToString().ToLowerInvariant();
}

public sealed class ManifestException(string file, string field, string code)
    : ArgumentException($"{file}: {field}: {code}")
{
    public string File { get; } = file;
    public string Field { get; } = field;
    public string Code { get; } = code;
}
