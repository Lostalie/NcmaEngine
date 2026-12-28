using System.Collections.Immutable;
using Ncma.Extensions;

namespace Ncma.Export;

/// <summary>A read-only project snapshot. Recreate after edits; never an activation or build permit.</summary>
public sealed class PluginAnalysis
{
    private static readonly UseKind[] Domains = [UseKind.Animation, UseKind.Script, UseKind.Ui, UseKind.Asset];
    internal AuthoringProject Project { get; }
    internal ExtensionVersion HostApi { get; }
    internal ImmutableSortedDictionary<string, PluginChoice> Plugins { get; }
    internal ImmutableDictionary<string, int> NativeAbis { get; }
    public ImmutableSortedDictionary<string, BuildProfile> Profiles { get; }
    private readonly ImmutableArray<PluginUse> content;
    public ImmutableArray<UseKind> UnverifiedDomains { get; }
    private readonly Lazy<ReverseIndex> reverse;

    public PluginAnalysis(AuthoringProject project, ExtensionVersion hostApi,
        IReadOnlyDictionary<string, int>? nativeAbis = null, params DomainScan[] inspections)
    {
        ArgumentNullException.ThrowIfNull(project);
        ArgumentNullException.ThrowIfNull(inspections);
        if (hostApi.Major == 0) throw new ArgumentException("Missing host API.");
        Project = project;
        HostApi = hostApi;
        NativeAbis = nativeAbis?.ToImmutableDictionary(StringComparer.Ordinal)
            ?? ImmutableDictionary<string, int>.Empty;
        Plugins = project.Selection.Plugins.ToImmutableSortedDictionary(p => p.Manifest.Id, p => p, StringComparer.Ordinal);
        var profiles = ImmutableSortedDictionary.CreateBuilder<string, BuildProfile>(StringComparer.Ordinal);
        foreach (var profile in project.Profiles())
            if (!profiles.TryAdd(profile.ProfileId, profile))
                throw new ManifestException(profile.File, "$.profileId", "duplicate_profile");
        Profiles = profiles.ToImmutable();

        var uses = project.SceneUses.ToBuilder();
        var seen = new HashSet<UseKind>();
        var complete = new HashSet<UseKind>();
        foreach (var scan in inspections)
        {
            if (scan is null || !Domains.Contains(scan.Kind) || !seen.Add(scan.Kind) ||
                !ReferenceEquals(scan.Project, project) || scan.References.IsDefault ||
                scan.References.Length > 65536 - uses.Count)
                throw new ArgumentException("Invalid project reference inspection.");
            foreach (var use in scan.References)
            {
                if (use is null || use.Kind != scan.Kind || string.IsNullOrWhiteSpace(use.Field) ||
                    use.Field.Length > 1024 || use.ObjectId == Guid.Empty)
                    throw new ArgumentException("Invalid plugin reference.");
                ExtensionDescriptor.ValidateId(use.PluginId);
                project.VerifyUseFile(use);
                uses.Add(use);
            }
            if (scan.Complete) complete.Add(scan.Kind);
        }
        content = [.. uses.OrderBy(u => u.File, StringComparer.Ordinal).ThenBy(u => u.Field, StringComparer.Ordinal)
            .ThenBy(u => u.PluginId, StringComparer.Ordinal).ThenBy(u => u.Kind).ThenBy(u => u.ObjectId)];
        UnverifiedDomains = [.. Domains.Except(complete)];
        reverse = new(BuildIndex);
    }

    // A draft reuses the same validated project snapshot and domain scans. Never reopen
    // project files in response to a checkbox, and never alter the committed analysis.
    internal PluginAnalysis(PluginAnalysis basis, ImmutableSortedDictionary<string, PluginChoice> choices)
    {
        Project = basis.Project;
        HostApi = basis.HostApi;
        NativeAbis = basis.NativeAbis;
        Plugins = choices;
        content = basis.content;
        UnverifiedDomains = basis.UnverifiedDomains;
        var profiles = basis.Profiles.ToBuilder();
        foreach (var (id, profile) in basis.Profiles)
        {
            if (profile.Plugins.Origin == ValueOrigin.Profile) continue;
            var roots = Project.Selection.Plugins.Select(p => p.Manifest.Id)
                .Where(key => choices[key].Enabled && !profile.ExcludePlugins.Value.Contains(key));
            profiles[id] = profile with { Plugins = new([.. roots], profile.Plugins.Origin) };
        }
        Profiles = profiles.ToImmutable();
        reverse = new(BuildIndex);
    }

    public PluginResolution Resolve(string profileId)
    {
        if (!Profiles.TryGetValue(profileId, out var profile)) throw new PluginConflict("profile_missing", [profileId]);
        var plan = new PluginResolver(this, profile).Resolve();
        ProfilePolicy.CompareLowSpec(this, plan);
        return plan;
    }

    internal ImmutableArray<PluginUse> Roots(BuildProfile profile)
    {
        var roots = ImmutableArray.CreateBuilder<PluginUse>();
        foreach (var id in profile.Plugins.Value.Order(StringComparer.Ordinal))
            roots.Add(new(id, UseKind.Profile, profile.File, "$.plugins"));
        foreach (var use in content)
            if (use.Strong && (use.Kind == UseKind.Script || profile.Scenes.Value.Contains(use.File) ||
                profile.AssetRoots.Value.Any(r => use.File.StartsWith(r + "/", StringComparison.Ordinal))))
                roots.Add(use);
        return roots.ToImmutable();
    }

    private sealed class ReverseIndex
    {
        internal readonly Dictionary<string, HashSet<PluginUse>> References = new(StringComparer.Ordinal);
        internal readonly Dictionary<string, SortedSet<string>> Dependants = new(StringComparer.Ordinal);
        internal bool Unresolved;

        internal void Add(PluginUse use, string? consumer = null)
        {
            if (!References.TryGetValue(use.PluginId, out var uses)) References.Add(use.PluginId, uses = []);
            uses.Add(use);
            if (consumer is null || !use.Strong) return;
            if (!Dependants.TryGetValue(use.PluginId, out var ids))
                Dependants.Add(use.PluginId, ids = new(StringComparer.Ordinal));
            ids.Add(consumer);
        }
    }

    private ReverseIndex BuildIndex()
    {
        var index = new ReverseIndex();
        foreach (var use in content) index.Add(use);
        foreach (var pair in Project.Selection.Providers)
            index.Add(new(pair.Value, UseKind.Provider, "Settings/Plugins.json", pair.Key));
        foreach (var choice in Plugins.Values)
        {
            var m = choice.Manifest;
            foreach (var dep in m.Required)
                index.Add(new(dep.Id, UseKind.Plugin, m.File, "$.required", Strong: choice.Enabled), m.Id);
            foreach (var dep in m.Optional)
                index.Add(new(dep.Id, UseKind.Plugin, m.File, "$.optional",
                    Strong: choice.Enabled && !HasFallback(m, dep.Id)), m.Id);
        }
        foreach (var profile in Profiles.Values)
        {
            foreach (var root in profile.Plugins.Value)
                index.Add(new(root, UseKind.Profile, profile.File, "$.plugins",
                    Strong: profile.Plugins.Origin == ValueOrigin.Profile));
            try
            {
                foreach (var edge in Resolve(profile.ProfileId).Edges)
                {
                    if (!edge.Reason.StartsWith("capability:", StringComparison.Ordinal)) continue;
                    index.Add(new(edge.Dependency, UseKind.Provider, profile.File, edge.Reason), edge.Consumer);
                }
            }
            catch (PluginConflict) { index.Unresolved = true; }
        }
        return index;
    }

    internal static bool HasFallback(PluginManifest m, string dependency) =>
        m.Fallbacks.TryGetValue(dependency, out var module) &&
        m.Modules.Any(x => x.Id == module && x.Scope == ModuleScope.Runtime);

    public DisableImpact InspectDisable(string id)
    {
        if (!Plugins.ContainsKey(id)) throw new PluginConflict("plugin_missing", [id]);
        var index = reverse.Value;
        var affected = new SortedSet<string>(StringComparer.Ordinal) { id };
        var queue = new Queue<string>();
        queue.Enqueue(id);
        while (queue.TryDequeue(out var current))
            if (index.Dependants.TryGetValue(current, out var consumers))
                foreach (string consumer in consumers)
                    if (affected.Add(consumer)) queue.Enqueue(consumer);
        var uses = affected.Where(index.References.ContainsKey).SelectMany(key => index.References[key])
            .OrderBy(u => u.PluginId, StringComparer.Ordinal).ThenBy(u => u.Kind)
            .ThenBy(u => u.File, StringComparer.Ordinal).ThenBy(u => u.Field, StringComparer.Ordinal)
            .ThenBy(u => u.ObjectId).ThenBy(u => u.Strong).ToImmutableArray();
        affected.Remove(id);
        return new(id, uses, index.Unresolved ? UnverifiedDomains.Add(UseKind.Profile) : UnverifiedDomains, [.. affected]);
    }
}
