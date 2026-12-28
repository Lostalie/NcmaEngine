using System.Collections.Immutable;
using Ncma.Scene;

namespace Ncma.Export;

public enum UseKind { Component, Behaviour, Plugin, Provider, Profile, Animation, Script, Ui, Asset }
public sealed record PluginUse(string PluginId, UseKind Kind, string File, string Field,
    Guid? ObjectId = null, bool Strong = true);

// Only a trusted host may supply domain inspection results. Never read an approval from a manifest.
public sealed record DomainScan(AuthoringProject Project, UseKind Kind, bool Complete, ImmutableArray<PluginUse> References);

public sealed record DisableImpact(string PluginId, ImmutableArray<PluginUse> References,
    ImmutableArray<UseKind> Unverified, ImmutableArray<string> AffectedPlugins)
{
    public bool CanDisable => Unverified.IsEmpty && !References.Any(r => r.Strong);
}

// Consume the exact scene that passed ProjectFiles validation. Do not retain or reparse its JSON.
internal sealed class ScenePluginIndex
{
    private readonly Dictionary<string, string> components = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> behaviours = new(StringComparer.Ordinal);
    private readonly ImmutableArray<PluginUse>.Builder uses = ImmutableArray.CreateBuilder<PluginUse>();

    public ScenePluginIndex(PluginSelection selection)
    {
        foreach (var choice in selection.Plugins.OrderBy(p => p.Manifest.Id, StringComparer.Ordinal))
        foreach (var module in choice.Manifest.Modules.Where(m => m.Scope == ModuleScope.Runtime))
        {
            void Claim(Dictionary<string, string> map, string key)
            {
                if (!map.TryAdd(key, choice.Manifest.Id) && map[key] != choice.Manifest.Id)
                    throw new ManifestException(choice.Manifest.File, "$.modules", "ambiguous_type_owner");
            }
            foreach (var id in module.Contributions.Except(choice.Manifest.Provides)) Claim(components, id);
            foreach (var name in module.Behaviours) Claim(behaviours, name);
        }
    }

    internal void Collect(string file, SceneDocumentSnapshot scene)
    {
        for (int i = 0; i < scene.Objects.Length; i++)
        {
            var obj = scene.Objects[i];
            void Add(string owner, UseKind kind, string path)
            {
                if (uses.Count >= 65536) throw new ManifestException(file, "$.objects", "plugin_reference_budget");
                uses.Add(new(owner, kind, file, $"$.objects[{i}].{path}", obj.Id));
            }
            for (int j = 0; j < obj.Components.Length; j++)
            {
                string type = obj.Components[j].TypeId;
                if (components.TryGetValue(type, out var owner))
                    Add(owner, UseKind.Component, $"components[{j}].typeId");
                // Character components belong to their own module, but also need Jolt.
                if (owner != RuntimePhysicsPlan.JoltPlugin && RuntimePhysicsPlan.RequiresCharacterDomain(type))
                    Add(RuntimePhysicsPlan.JoltPlugin, UseKind.Component, $"components[{j}].typeId");
            }
            for (int j = 0; j < obj.Behaviours.Length; j++)
                if (behaviours.TryGetValue(obj.Behaviours[j].TypeName, out var owner))
                    Add(owner, UseKind.Behaviour, $"behaviours[{j}].typeName");
        }
    }

    internal ImmutableArray<PluginUse> Freeze() => uses.ToImmutable();
}
