using System.Collections.Immutable;
using Ncma.Extensions;

namespace Ncma.Export;

public sealed record PluginChange(string Id, bool Before, bool After);
public sealed record PluginProfilePreview(string ProfileId, string File, PluginResolution? Before,
    PluginResolution? After, PluginConflict? PreviousProblem, PluginConflict? Problem)
{
    // Null means the closure is unknown. Never report all plugins as removed on a failed resolution.
    public bool Comparable => Before is not null && After is not null;
    public ImmutableArray<string> Added => Difference(After, Before);
    public ImmutableArray<string> Removed => Difference(Before, After);
    private static ImmutableArray<string> Difference(PluginResolution? left, PluginResolution? right) =>
        left is null || right is null ? [] :
        [.. left.StartupOrder.Select(p => p.Manifest.Id).Except(right.StartupOrder.Select(p => p.Manifest.Id), StringComparer.Ordinal)];
}

// Immutable, host-side authoring model. Not a runtime target or authorization. No DLL
// discovery, callbacks, persistence, hot reload or inference from the last saved switches.
public sealed class PluginDraft
{
    private readonly PluginAnalysis original;
    private readonly PluginAnalysis draft;
    private readonly ImmutableDictionary<string, (PluginResolution? Plan, PluginConflict? Problem)> baseline;
    public Guid ProjectId => original.Project.ProjectId;
    public string Name => original.Project.Name;
    public ImmutableArray<PluginChoice> Saved => original.Project.Selection.Plugins;
    public ImmutableArray<PluginChange> Changes { get; }
    public ImmutableArray<PluginProfilePreview> Profiles { get; }
    public ImmutableArray<UseKind> Unverified => draft.UnverifiedDomains;
    public ImmutableArray<PluginConflict> Conflicts { get; }
    public bool RestartRequired => !Changes.IsEmpty;
    public bool IsConsistent => Unverified.IsEmpty && Conflicts.IsEmpty;

    public PluginDraft(PluginAnalysis source) : this(source, source, null) { }

    private PluginDraft(PluginAnalysis source, PluginAnalysis proposed, PluginDraft? prior)
    {
        ArgumentNullException.ThrowIfNull(source);
        original = source;
        draft = proposed;
        baseline = prior?.baseline ?? source.Profiles.Keys.ToImmutableDictionary(id => id, id => Resolve(source, id), StringComparer.Ordinal);
        Changes = [.. source.Plugins.Where(p => p.Value.Enabled != draft.Plugins[p.Key].Enabled)
            .Select(p => new PluginChange(p.Key, p.Value.Enabled, !p.Value.Enabled))];
        var problems = ImmutableArray.CreateBuilder<PluginConflict>();
        var previews = ImmutableArray.CreateBuilder<PluginProfilePreview>();
        foreach (var (id, profile) in draft.Profiles)
        {
            var before = baseline[id];
            var after = ReferenceEquals(draft, source) ? before : Resolve(draft, id);
            previews.Add(new(id, profile.File, before.Plan, after.Plan, before.Problem, after.Problem));
            if (after.Problem is not null) problems.Add(after.Problem);
        }
        Profiles = previews.ToImmutable();

        // Explicit references outside the selected profiles (e.g. another scene or
        // pinned provider) still block removal. Check the whole proposed set together.
        foreach (var change in Changes.Where(c => !c.After))
        {
            var impact = draft.InspectDisable(change.Id);
            if (impact.References.FirstOrDefault(r => r.Strong) is { } use)
                problems.Add(new("plugin_referenced", [change.Id, use.File, use.Field, use.PluginId]));
        }
        Conflicts = problems.ToImmutable();
    }

    private static (PluginResolution? Plan, PluginConflict? Problem) Resolve(PluginAnalysis analysis, string id)
    {
        try
        {
            var plan = analysis.Resolve(id);
            var physics = new RuntimePhysicsPlan(analysis.Project, plan);
            _ = new RuntimeRenderPlan(plan, physics);
            return (plan, null);
        }
        catch (PluginConflict conflict) { return (null, conflict); }
        catch (ExtensionRejectedException rejected) { return (null, new(rejected.Code, [id])); }
    }

    public bool Enabled(string id) => draft.Plugins.TryGetValue(id, out var choice)
        ? choice.Enabled : throw new PluginConflict("plugin_missing", [id]);

    public DisableImpact Inspect(string id) => draft.InspectDisable(id);

    public PluginDraft Set(string id, bool enabled)
    {
        if (Enabled(id) == enabled) return this;
        var choices = draft.Plugins.SetItem(id, draft.Plugins[id] with { Enabled = enabled });
        return new(original, new PluginAnalysis(original, choices), this);
    }
}
