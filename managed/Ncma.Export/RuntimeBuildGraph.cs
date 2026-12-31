using System.Collections.Immutable;
using System.Reflection;
using Ncma.Extensions.Hosting;
using Ncma.Runtime;

namespace Ncma.Export;

// Host-supplied, already linked code. No manifest string is used as a DLL path or type name.
// Null means no generated component root, e.g. data or a native kernel with a core adapter.
public sealed record RuntimeUnitBinding(string BuildUnit, ComponentModule? Module)
{
    // Set by a trusted host for selected prelinked project modules. Never
    // resolve an assembly from a path or command supplied in a manifest.
    public Assembly? Implementation { get; init; }
    public ImmutableArray<RuntimeJob> Jobs { get; init; } = [];
}
public sealed record RuntimeJob(ScheduleTask Task, Action<ScheduleContext> Execute);
public sealed record RuntimeCore(ComponentModule Host, ImmutableArray<ComponentModule> Shared,
    ImmutableArray<string> Components)
{
    public static RuntimeCore Minimal { get; } = new(Runtime.Generated.ComponentModule.Module, [], ["ncma.transform"]);
    // Explicit contracts without a generated registration root. Only the trusted source
    // patch assembly can depend on the separately pinned descriptor contract.
    public ImmutableArray<Assembly> Contracts { get; init; } = [];
}

public sealed partial class RuntimeBuildGraph
{
    private readonly AuthoringProject project;
    private readonly PluginRestartRequest? restart;
    private readonly ImmutableDictionary<string, ImmutableArray<string>> pluginUnits;
    public PluginResolution Resolution { get; }
    public RuntimePhysicsPlan Physics { get; }
    public RuntimeRenderPlan Rendering { get; }
    public ImmutableArray<RuntimeBuildUnit> Units { get; }

    public RuntimeBuildGraph(PluginRestartRequest request) : this(request.Analysis, request.ProfileId)
        => restart = request;

    public RuntimeBuildGraph(PluginAnalysis analysis, string profileId)
    {
        ArgumentNullException.ThrowIfNull(analysis);
        project = analysis.Project;
        Resolution = analysis.Resolve(profileId);
        Physics = new(project, Resolution);
        Rendering = new(Resolution, Physics);
        if (Rendering.RequiresMigration)
            throw new PluginConflict("render_provider_migration_required", [Resolution.Profile.File, Rendering.PluginId!]);
        Units = RuntimeBuildUnit.Resolve(project, Resolution, Rendering, out pluginUnits);
    }

    private ComponentRegistry Compose(RuntimeCore core, ImmutableArray<RuntimeUnitBinding> inputs,
        ComponentRegistry editor)
    {
        if (inputs.IsDefault || inputs.Length != Units.Length || inputs.Any(x => x is null))
            throw new PluginConflict("runtime_unit_set", [Resolution.Profile.ProfileId]);
        var bindings = new Dictionary<string, ComponentModule?>(StringComparer.Ordinal);
        foreach (var input in inputs)
            if (!bindings.TryAdd(input.BuildUnit, input.Module))
                throw new PluginConflict("runtime_unit_duplicate", [input.BuildUnit]);
        if (core.Shared.IsDefault || core.Shared.Length > 127 || core.Components.IsDefault)
            throw new ArgumentException("Invalid runtime core.");
        var baseline = new HashSet<ComponentModule>(core.Shared) { core.Host, Runtime.Generated.ComponentModule.Module };
        if (!baseline.SetEquals(CompositionRegistry.Inspect(core.Host)))
            throw new PluginConflict("runtime_host_closure", [core.Host.Id]);
        var approved = new HashSet<ComponentModule>(baseline);
        var expected = new Dictionary<string, ComponentModule?>(StringComparer.Ordinal);
        foreach (var id in core.Components) expected.Add(id, null);
        var assemblies = new Dictionary<string, ComponentModule>(StringComparer.OrdinalIgnoreCase);
        foreach (var module in baseline) ValidateProvider(module, assemblies);
        foreach (var unit in Units)
        {
            if (!bindings.TryGetValue(unit.Id, out var root) ||
                root is null && (!unit.Components.IsEmpty || !unit.Behaviours.IsEmpty))
                throw new PluginConflict("runtime_unit_missing", [unit.Id]);
            if (root is null) continue;
            if (!approved.Add(root)) throw new PluginConflict("runtime_unit_alias", [unit.Id, root.Id]);
            ValidateProvider(root, assemblies);
            foreach (var id in unit.Components)
                if (!expected.TryAdd(id, root)) throw new PluginConflict("runtime_component_owner", [unit.Id, id]);
        }
        if (core.Contracts.IsDefault || core.Contracts.Length > 128)
            throw new ArgumentException("Invalid core contract list.");
        var contracts = new HashSet<string>(StringComparer.Ordinal);
        var names = assemblies.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var contract in core.Contracts)
        {
            if (contract.IsDynamic || !names.Add(contract.GetName().Name!) || !RuntimeName(contract) ||
                contract.IsDefined(typeof(GeneratedComponentModuleAttribute)) ||
                !contract.GetReferencedAssemblies().All(name => IsFramework(name) ||
                    contract == typeof(Extensions.ExtensionSourcePatch).Assembly &&
                    name.FullName == typeof(Extensions.ExtensionVersion).Assembly.FullName &&
                    core.Contracts.Contains(typeof(Extensions.ExtensionVersion).Assembly)))
                throw new PluginConflict("runtime_contract_reference", [contract.FullName!]);
            contracts.Add(contract.FullName!);
        }
        foreach (var module in baseline) VerifyReferences(module, baseline, assemblies, contracts);
        var closures = new Dictionary<string, HashSet<ComponentModule>>(StringComparer.Ordinal);
        foreach (var unit in Units)
        {
            var allowed = new HashSet<ComponentModule>(baseline);
            foreach (var dep in unit.Dependencies) allowed.UnionWith(closures[dep]);
            closures.Add(unit.Id, allowed);
            if (bindings[unit.Id] is not { } module) continue;
            allowed.Add(module);
            VerifyReferences(module, allowed, assemblies, contracts);
            var closure = CompositionRegistry.Inspect(module).ToHashSet();
            foreach (var dep in unit.Dependencies)
                if (bindings[dep] is { } required && !closure.Contains(required))
                    throw new PluginConflict("runtime_reference_missing", [unit.Id, dep]);
        }

        var contributions = new List<ExtensionComponentContribution>();
        foreach (var descriptor in Resolution.Plan.StartupOrder)
        {
            var roots = pluginUnits[descriptor.Id].Select(id => bindings[id]).OfType<ComponentModule>().ToArray();
            if (roots.Length > 0) contributions.Add(ExtensionComponentContribution.ForModules(descriptor, roots));
        }
        var target = ExtensionComposition.Build(Resolution.Plan, core.Host, [.. contributions]);
        foreach (var descriptor in target.Describe())
        {
            var id = descriptor.TypeId;
            if (!expected.Remove(id, out var owner)) throw new PluginConflict("runtime_component_extra", [id]);
            var source = target.RegistrationSource(id);
            if (source is null || (owner is null ? !baseline.Contains(source) : owner != source))
                throw new PluginConflict("runtime_component_owner", [id]);
            if (!target.MatchesContract(editor, id)) throw new PluginConflict("runtime_component_contract", [id]);
        }
        if (expected.Count != 0) throw new PluginConflict("runtime_component_missing", expected.Keys.Order(StringComparer.Ordinal));
        return target;
    }

    private static void ValidateProvider(ComponentModule module, Dictionary<string, ComponentModule> assemblies)
    {
        var provider = module.RegistrationProvider;
        if (provider is null || provider.Assembly.FullName != module.Id || !RuntimeName(provider.Assembly) ||
            provider.Assembly.GetCustomAttribute<GeneratedComponentModuleAttribute>()?.Provider != provider ||
            !ReferenceEquals(provider.GetProperty("Module", BindingFlags.Public | BindingFlags.Static)?.GetValue(null), module) ||
            !assemblies.TryAdd(provider.Assembly.GetName().Name!, module))
            throw new PluginConflict("runtime_generated_provider", [module.Id]);
    }

    private static void VerifyReferences(ComponentModule root, HashSet<ComponentModule> allowed,
        Dictionary<string, ComponentModule> assemblies, HashSet<string> contracts)
    {
        foreach (var dependency in CompositionRegistry.Inspect(root))
            if (!allowed.Contains(dependency))
                throw new PluginConflict("runtime_generated_reference", [root.Id, dependency.Id]);

        // Read metadata from the linked provider, never resolve or load an assembly from a project.
        foreach (var name in root.RegistrationProvider!.Assembly.GetReferencedAssemblies())
        {
            if (assemblies.TryGetValue(name.Name!, out var selected) && allowed.Contains(selected) &&
                selected.Id == name.FullName) continue;
            if (IsFramework(name) || contracts.Contains(name.FullName)) continue;
            throw new PluginConflict("runtime_assembly_reference", [root.Id, name.FullName]);
        }
    }

    private static bool RuntimeName(Assembly assembly) => !assembly.GetName().Name!.Split('.').Any(part =>
        part is "Editor" or "Developer" or "Test" or "Tests" or "Tool" or "Tools" or "Export" or "CodeGen");

    private static bool IsFramework(AssemblyName name)
    {
        string token = Convert.ToHexString(name.GetPublicKeyToken() ?? []);
        if (name.Name == "Microsoft.Win32.Primitives") return token == "B03F5F7F11D50A3A";
        return (name.Name is "System" or "mscorlib" or "netstandard" || name.Name!.StartsWith("System.", StringComparison.Ordinal))
            && token is "B03F5F7F11D50A3A" or "7CEC85D7BEA7798E" or "CC7B13FFCD2DDD51" or "B77A5C561934E089";
    }
}
