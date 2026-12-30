using System.Collections.Immutable;

namespace Ncma.Export;

// Product purpose is independent of the compiler's Debug/Release flag.
public enum BuildPurpose { Development, Release, Demo, LowSpec, CombatTest, Benchmark }

public sealed record ProfileDelta(ImmutableArray<string> AddedPlugins, ImmutableArray<string> RemovedPlugins,
    ImmutableArray<string> AddedScenes, ImmutableArray<string> RemovedScenes,
    ImmutableArray<string> AddedAssets, ImmutableArray<string> RemovedAssets,
    bool QualityChanged, bool StartupChanged)
{
    private static ImmutableArray<string> Only(IEnumerable<string> a, IEnumerable<string> b) =>
        [.. a.Except(b, StringComparer.Ordinal).Order(StringComparer.Ordinal)];

    public static ProfileDelta Compare(PluginResolution before, PluginResolution after)
    {
        var a = before.Profile; var b = after.Profile;
        if (a.ProjectId != b.ProjectId) throw new ArgumentException("profile_project_mismatch");
        var left = before.StartupOrder.Select(p => p.Manifest.Id).ToArray();
        var right = after.StartupOrder.Select(p => p.Manifest.Id).ToArray();
        return new(Only(right, left), Only(left, right),
            Only(b.Scenes.Value, a.Scenes.Value), Only(a.Scenes.Value, b.Scenes.Value),
            Only(b.DynamicAssets.Value, a.DynamicAssets.Value), Only(a.DynamicAssets.Value, b.DynamicAssets.Value),
            a.Quality.Value != b.Quality.Value, a.StartupScene.Value != b.StartupScene.Value);
    }
}

internal static class ProfilePolicy
{
    internal static BuildPurpose Purpose(Field f, int schema, string id)
    {
        if (schema >= 2)
            return Enum.Parse<BuildPurpose>(f.Need("purpose").OneOf(Enum.GetNames<BuildPurpose>()));
        // The original closed schema has no purpose property. Only its reserved IDs carry a preset.
        return id switch {
            "demo" => BuildPurpose.Demo, "development" => BuildPurpose.Development,
            "combat-test" => BuildPurpose.CombatTest, "benchmark" => BuildPurpose.Benchmark,
            "low-spec" => BuildPurpose.LowSpec,
            _ => !f.Child("configuration").Missing && f.Child("configuration").Text() == "Debug"
                ? BuildPurpose.Development : BuildPurpose.Release
        };
    }

    internal static void Validate(Field f, BuildProfile p, string projectEntry)
    {
        if (p.Distributable && p.Configuration.Value != "Release")
            throw f.Child("configuration").Error("shipping_requires_release");
        if (p.Purpose == BuildPurpose.LowSpec)
        {
            if (p.Quality.Value != "Low") throw f.Child("quality").Error("low_spec_quality");
            if (p.ReferenceProfile == p.ProfileId) throw f.Child("referenceProfile").Error("profile_self_reference");
        }
        else if (!f.Child("referenceProfile").Missing)
            throw f.Child("referenceProfile").Error("unexpected_reference");
        if (p.Purpose is BuildPurpose.Demo or BuildPurpose.CombatTest or BuildPurpose.Benchmark)
        {
            if (p.Scenes.Origin != ValueOrigin.Profile || p.StartupScene.Origin != ValueOrigin.Profile ||
                p.StartupScene.Value == projectEntry)
                throw f.Child("startupScene").Error("separate_entry_required");
        }
    }

    internal static void CompareLowSpec(PluginAnalysis analysis, PluginResolution target)
    {
        BuildProfile low = target.Profile;
        if (low.Purpose != BuildPurpose.LowSpec) return;
        if (!analysis.Profiles.TryGetValue(low.ReferenceProfile!, out var main) || main.Purpose != BuildPurpose.Release)
            throw new PluginConflict("release_reference_required", [low.ProfileId, low.ReferenceProfile!]);
        var baseline = new PluginResolver(analysis, main).Resolve();
        var delta = ProfileDelta.Compare(baseline, target);
        if (delta.StartupChanged || !delta.AddedScenes.IsEmpty || !delta.RemovedScenes.IsEmpty ||
            !delta.RemovedPlugins.IsEmpty || !delta.AddedPlugins.IsEmpty ||
            !delta.AddedAssets.IsEmpty || !delta.RemovedAssets.IsEmpty ||
            !main.AssetRoots.Value.Order(StringComparer.Ordinal).SequenceEqual(low.AssetRoots.Value.Order(StringComparer.Ordinal)) ||
            !baseline.Providers.SequenceEqual(target.Providers) || !LevelCatalog.Compatible(main.Levels, low.Levels))
            throw new PluginConflict("low_spec_content_mismatch", [low.ProfileId, main.ProfileId]);
    }
}
