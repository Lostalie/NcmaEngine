using System.Collections.Immutable;

namespace Ncma.Export;

public sealed record RuntimeBuildUnit(string Id, ImmutableArray<string> Dependencies,
    ImmutableArray<string> Components, ImmutableArray<string> Behaviours)
{
    internal static ImmutableArray<RuntimeBuildUnit> Resolve(AuthoringProject project, PluginResolution resolution, RuntimeRenderPlan rendering,
        out ImmutableDictionary<string, ImmutableArray<string>> pluginUnits)
    {
        var modules = resolution.StartupOrder.SelectMany(p => p.Manifest.Modules
            .Where(m => m.Scope == ModuleScope.Runtime).Select(m => (Plugin: p.Manifest, Module: m))).ToArray();
        pluginUnits = modules.GroupBy(x => x.Plugin.Id).ToImmutableDictionary(g => g.Key,
            g => g.Select(x => rendering.ResolveUnit(x.Module.BuildUnit)).Distinct().Order(StringComparer.Ordinal).ToImmutableArray(),
            StringComparer.Ordinal);
        var excluded = project.Selection.Plugins.SelectMany(p => p.Manifest.Modules)
            .Where(m => m.Scope != ModuleScope.Runtime).Select(m => rendering.ResolveUnit(m.BuildUnit)).ToHashSet(StringComparer.Ordinal);
        var units = new SortedDictionary<string, RuntimeBuildUnit>(StringComparer.Ordinal);
        static ImmutableArray<string> Sorted(IEnumerable<string> ids) =>
            [.. ids.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];

        // Local module edges are compile references. Plugin activation edges are NOT.
        foreach (var group in modules.GroupBy(x => rendering.ResolveUnit(x.Module.BuildUnit)))
        {
            if (excluded.Contains(group.Key)) throw new PluginConflict("runtime_mixed_scope", [group.Key]);
            if (units.Count >= 128) throw new PluginConflict("runtime_unit_budget", [group.Key]);
            var dependencies = group.SelectMany(x => x.Module.Dependencies.Select(d =>
                rendering.ResolveUnit(x.Plugin.Modules.Single(m => m.Id == d && m.Scope == ModuleScope.Runtime).BuildUnit)));
            units.Add(group.Key, new(group.Key, Sorted(dependencies.Where(d => d != group.Key)),
                Sorted(group.SelectMany(x => x.Module.Contributions.Except(x.Plugin.Provides))),
                Sorted(group.SelectMany(x => x.Module.Behaviours))));
        }
        var active = new HashSet<string>(StringComparer.Ordinal);
        var done = new HashSet<string>(StringComparer.Ordinal);
        var ordered = ImmutableArray.CreateBuilder<RuntimeBuildUnit>();
        void Visit(string id)
        {
            if (done.Contains(id)) return;
            if (!active.Add(id)) throw new PluginConflict("runtime_unit_cycle", [id]);
            foreach (var dependency in units[id].Dependencies) Visit(dependency);
            active.Remove(id);
            ordered.Add(units[id]);
            done.Add(id);
        }
        foreach (var id in units.Keys) Visit(id);
        return ordered.ToImmutable();
    }
}
