using System.Collections.Immutable;
using Ncma.Extensions;

namespace Ncma.Export;

public sealed class PluginConflict(string code, IEnumerable<string> chain, IEnumerable<string>? candidates = null)
    : ArgumentException($"{code}: {string.Join(" -> ", chain)}")
{
    public string Code { get; } = code;
    public ImmutableArray<string> Chain { get; } = [.. chain];
    public ImmutableArray<string> Candidates { get; } = [.. (candidates ?? []).Order(StringComparer.Ordinal)];
}

public sealed record PluginEdge(string Consumer, string Dependency, string Reason);
public sealed record PluginFallback(string Consumer, string Dependency, string Module);
public sealed record PluginResolution(BuildProfile Profile, ExtensionPlan Plan,
    ImmutableArray<PluginChoice> StartupOrder, ImmutableArray<PluginUse> Roots,
    ImmutableArray<PluginEdge> Edges, ImmutableArray<PluginFallback> Fallbacks,
    ImmutableSortedDictionary<string, string> Providers, ImmutableArray<UseKind> UnverifiedDomains);

// One isolated computation per profile. Never publishes a partial graph to an active host.
internal sealed class PluginResolver(PluginAnalysis analysis, BuildProfile profile)
{
    private readonly Dictionary<string, ImmutableArray<string>> paths = new(StringComparer.Ordinal);
    private readonly Queue<string> pending = new();
    private readonly List<PluginEdge> edges = [];
    private readonly List<PluginFallback> fallbacks = [];
    private readonly SortedDictionary<string, string> providers = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<string>> dependencies = new(StringComparer.Ordinal);
    private readonly HashSet<string> excluded = new(profile.ExcludePlugins.Value, StringComparer.Ordinal);

    internal PluginResolution Resolve()
    {
        var roots = analysis.Roots(profile);
        foreach (var use in roots)
            Include(use.PluginId, [use.File, use.Field, use.PluginId]);

        // First close mandatory dependencies and provider choices. Optional edges must
        // not depend on which root happened to be traversed first.
        while (pending.TryDequeue(out string? id))
        {
            var m = analysis.Plugins[id].Manifest;
            foreach (var dep in m.Required.OrderBy(d => d.Id, StringComparer.Ordinal))
            {
                Link(id, dep.Id, "required");
                if (!Compatible(dep)) throw new PluginConflict("plugin_version", paths[id].Add(dep.Id));
            }
            foreach (string capability in m.Requires.Order(StringComparer.Ordinal))
            {
                string provider = Provider(id, capability);
                providers[capability] = provider;
                if (id != provider) Link(id, provider, "capability:" + capability);
            }
        }

        var descriptors = new List<ExtensionDescriptor>();
        int total = 0;
        foreach (var id in paths.Keys.Order(StringComparer.Ordinal).ToArray())
        {
            var m = analysis.Plugins[id].Manifest;
            foreach (var dep in m.Optional.OrderBy(d => d.Id, StringComparer.Ordinal))
            {
                if (paths.ContainsKey(dep.Id) && Compatible(dep))
                    Link(id, dep.Id, "optional");
                else if (PluginAnalysis.HasFallback(m, dep.Id))
                    fallbacks.Add(new(id, dep.Id, m.Fallbacks[dep.Id]));
                else throw new PluginConflict("plugin_fallback_required", paths[id].Add(dep.Id));
            }
            var deps = dependencies[id];
            if (deps.Count > ExtensionDescriptor.MaxDependencies || (total += deps.Count) > ExtensionPlan.MaxEdges)
                throw new PluginConflict("plugin_dependency_budget", paths[id]);
            var pins = deps.Select(target =>
            {
                var version = analysis.Plugins[target].Manifest.Version;
                return new ExtensionDependency(target, version, version);
            }).ToArray();
            descriptors.Add(new(id, m.Version, m.MinimumHostApi, pins));
        }

        CheckCycles();
        var plan = ExtensionPlan.Compile(analysis.HostApi, descriptors.ToArray());
        return new(profile, plan, [.. plan.StartupOrder.Select(d => analysis.Plugins[d.Id])],
            roots, [.. edges], [.. fallbacks], providers.ToImmutableSortedDictionary(StringComparer.Ordinal),
            analysis.UnverifiedDomains);
    }

    private bool Compatible(ExtensionDependency dep)
    {
        var v = analysis.Plugins[dep.Id].Manifest.Version;
        return dep.Minimum.CompareTo(v) <= 0 && dep.Maximum.CompareTo(v) >= 0;
    }

    private void Link(string from, string to, string reason)
    {
        Include(to, paths[from].Add(reason).Add(to));
        dependencies[from].Add(to);
        edges.Add(new(from, to, reason));
    }

    private void Include(string id, ImmutableArray<string> path)
    {
        if (paths.ContainsKey(id)) return;
        if (excluded.Contains(id)) throw new PluginConflict("plugin_required_excluded", path);
        if (!analysis.Plugins.TryGetValue(id, out var plugin)) throw new PluginConflict("plugin_missing", path);
        if (!plugin.Enabled) throw new PluginConflict("plugin_enable_required", path);
        if (Incompatible(plugin.Manifest) is { } reason) throw new PluginConflict(reason, path);
        ValidateModules(plugin.Manifest, path);
        paths.Add(id, path);
        dependencies.Add(id, new(StringComparer.Ordinal));
        pending.Enqueue(id);
    }

    private string? Incompatible(PluginManifest plugin)
    {
        if (!plugin.Platforms.Contains(profile.Platform.Value)) return "plugin_platform";
        var api = plugin.MinimumHostApi;
        if (api.Major != analysis.HostApi.Major || api.CompareTo(analysis.HostApi) > 0) return "plugin_host_api";
        if (!plugin.Modules.Any(m => m.Scope == ModuleScope.Runtime)) return "plugin_runtime_missing";
        foreach (var module in plugin.Modules.Where(m => m.Scope == ModuleScope.Runtime))
            if (module.NativeAbi is int abi && (!analysis.NativeAbis.TryGetValue(module.BuildUnit, out int actual) || actual != abi))
                return "plugin_native_abi";
        return null;
    }

    private string Provider(string id, string capability)
    {
        if (providers.TryGetValue(capability, out var provider)) return provider;
        var available = analysis.Plugins.Values.Where(p => p.Manifest.Provides.Contains(capability)).ToArray();
        var path = paths[id].Add("capability:" + capability);
        if (analysis.Project.Selection.Providers.TryGetValue(capability, out var pinned))
        {
            Include(pinned, path.Add(pinned));
            return pinned;
        }
        var viable = available.Where(p => p.Enabled && !excluded.Contains(p.Manifest.Id) &&
            Incompatible(p.Manifest) is null).Select(p => p.Manifest.Id).ToArray();
        if (viable.Length == 1) return viable[0];
        if (viable.Length > 1) throw new PluginConflict("plugin_provider_ambiguous", path, viable);
        throw new PluginConflict("plugin_provider_missing", path, available.Select(p => p.Manifest.Id));
    }

    internal static void ValidateModules(PluginManifest plugin, ImmutableArray<string> path)
    {
        var modules = plugin.Modules.ToDictionary(m => m.Id, StringComparer.Ordinal);
        var done = new HashSet<string>(StringComparer.Ordinal);
        var active = new HashSet<string>(StringComparer.Ordinal);
        void Visit(ModuleManifest module, ImmutableArray<string> chain)
        {
            if (done.Contains(module.Id)) return;
            if (!active.Add(module.Id)) throw new PluginConflict("plugin_module_cycle", chain);
            foreach (var dep in module.Dependencies.Order(StringComparer.Ordinal))
            {
                if (!modules.TryGetValue(dep, out var target))
                    throw new PluginConflict("plugin_module_missing", chain.Add(dep));
                if (target.Scope != ModuleScope.Runtime && target.Scope != module.Scope)
                    throw new PluginConflict("plugin_module_scope", chain.Add(dep));
                Visit(target, chain.Add(dep));
            }
            active.Remove(module.Id);
            done.Add(module.Id);
        }
        foreach (var module in plugin.Modules.OrderBy(m => m.Id, StringComparer.Ordinal))
            Visit(module, path.Add(module.Id));
    }

    private void CheckCycles()
    {
        // ExtensionPlan enforces this too, but a preflight error needs the full cycle.
        var done = new HashSet<string>(StringComparer.Ordinal);
        var stack = new List<string>();
        void Visit(string id)
        {
            if (done.Contains(id)) return;
            int start = stack.IndexOf(id);
            if (start >= 0) throw new PluginConflict("plugin_dependency_cycle",
                paths[stack[0]].Concat(stack.Skip(1)).Append(id));
            stack.Add(id);
            foreach (var dep in dependencies[id].Order(StringComparer.Ordinal)) Visit(dep);
            stack.RemoveAt(stack.Count - 1);
            done.Add(id);
        }
        foreach (var id in paths.Keys.Order(StringComparer.Ordinal)) Visit(id);
    }
}
