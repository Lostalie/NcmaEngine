using Ncma.Runtime;

namespace Ncma.Scene.Prefabs;

public sealed record PrefabConflictKey(Guid InstanceId, Guid TemplateObjectId, string TypeId, string FieldPath);
public sealed record PrefabConflict(PrefabConflictKey Key, Guid ObjectId, Guid Original, Guid Template, Guid Local);
public enum PrefabResolution { KeepLocal, UseTemplate }
public sealed record PrefabMerge(PrefabInstanceData Instance, PrefabConflict[] Conflicts);

public static class PrefabSynchronization
{
    // Only a policy-declared asset reference can change. No caller-provided JSON pointers,
    // reflection setters or list indexes are applied to arbitrary component data.
    private static PrefabReferenceField Asset(PrefabPolicy policy, ComponentSnapshot component, string path) =>
        policy.Rule(component).References.SingleOrDefault(r => r.Role == PrefabReferenceRole.Asset && r.FieldPath == path)
            ?? throw new ArgumentException("prefab_unregistered_field");

    public static Guid Read(PrefabDocument source, PrefabPolicy policy, PrefabFieldOverride field)
    {
        var component = source.Objects.Single(o => o.Id == field.TemplateObjectId).Components.Single(c => c.TypeId == field.TypeId);
        return policy.Reference(component, Asset(policy, component, field.FieldPath));
    }

    private static PrefabObject[] Replace(PrefabDocument source, PrefabPolicy policy, PrefabFieldOverride[] fields)
    {
        if (fields.Length > PrefabDocumentCodec.MaxReferences ||
            fields.Select(f => (f.TemplateObjectId, f.TypeId, f.FieldPath)).Distinct().Count() != fields.Length)
            throw new ArgumentException("prefab_override_identity");
        foreach (var field in fields) _ = Read(source, policy, field);
        return source.Objects.Select(o => o with
        {
            Components = o.Components.Select(c =>
            {
                foreach (var field in fields.Where(f => f.TemplateObjectId == o.Id && f.TypeId == c.TypeId))
                    c = PrefabFields.Replace(c, field.FieldPath, field.AssetId);
                return c;
            }).ToArray()
        }).ToArray();
    }

    public static PrefabDocument Update(PrefabDocument source, PrefabPolicy policy, params PrefabFieldOverride[] fields)
    {
        var objects = Replace(source, policy, fields);
        var dependencies = new HashSet<PrefabDependency>();
        foreach (var c in objects.SelectMany(o => o.Components))
            foreach (var f in policy.Rule(c).References.Where(f => f.Role == PrefabReferenceRole.Asset))
            {
                Guid id = policy.Reference(c, f);
                if (id != Guid.Empty) dependencies.Add(new(id, f.AssetKind!));
            }
        var next = source with { BaseVersion = checked(source.BaseVersion + 1), Objects = objects,
            Dependencies = dependencies.OrderBy(d => d.AssetId).ToArray() };
        return PrefabDocumentCodec.Decode(PrefabDocumentCodec.Encode(next, policy), policy);
    }

    public static SceneObjectData[] Expand(PrefabInstanceData instance, PrefabPolicy policy)
    {
        var source = instance.Base;
        var delta = instance.Placement.ToVector() - source.Pivot.ToVector();
        var ids = instance.Members.ToDictionary(m => m.TemplateObjectId, m => m.ObjectId);
        var objects = Replace(source, policy, instance.Overrides);
        if (objects.Any(o => o.Behaviours.Length != 0)) throw new ArgumentException("prefab_binding_sync_unsupported");
        return objects.Where(o => ids.ContainsKey(o.Id)).Select(o => new SceneObjectData(ids[o.Id], o.Name,
            PrefabTemplates.ExpandComponents(o, policy, ids, delta), [])).ToArray();
    }

    public static PrefabMerge Merge(PrefabInstanceData instance, PrefabDocument next, PrefabPolicy policy,
        IReadOnlyDictionary<PrefabConflictKey, PrefabResolution> resolutions)
    {
        var original = instance.Base;
        if (original.AssetId != next.AssetId || next.BaseVersion < original.BaseVersion)
            throw new ArgumentException("prefab_template_stale");
        if (original.BaseVersion == next.BaseVersion &&
            !PrefabDocumentCodec.Encode(original, policy).AsSpan().SequenceEqual(PrefabDocumentCodec.Encode(next, policy)))
            throw new ArgumentException("prefab_same_version_changed");
        var objects = next.Objects.ToDictionary(o => o.Id);
        foreach (var old in original.Objects)
        {
            if (!objects.TryGetValue(old.Id, out var current)) throw new ArgumentException("prefab_template_member_removed");
            if (!old.Components.Select(c => (c.TypeId, c.Version)).ToHashSet()
                .SetEquals(current.Components.Select(c => (c.TypeId, c.Version))))
                throw new ArgumentException("prefab_component_structure_changed");
            if (current.Behaviours.Length != 0) throw new ArgumentException("prefab_binding_sync_unsupported");
        }
        if (objects.Count != original.Objects.Length) throw new ArgumentException("prefab_template_member_added");
        var conflicts = new List<PrefabConflict>();
        var kept = new List<PrefabFieldOverride>();
        foreach (var field in instance.Overrides)
        {
            var baseline = Read(original, policy, field);
            var incoming = Read(next, policy, field);
            if (field.AssetId == incoming || field.AssetId == baseline) continue;
            if (incoming != baseline)
            {
                var key = new PrefabConflictKey(instance.InstanceId, field.TemplateObjectId, field.TypeId, field.FieldPath);
                Guid objectId = instance.Members.Single(m => m.TemplateObjectId == field.TemplateObjectId).ObjectId;
                var conflict = new PrefabConflict(key, objectId, baseline, incoming, field.AssetId);
                if (!resolutions.TryGetValue(key, out var choice)) conflicts.Add(conflict);
                else if (choice == PrefabResolution.UseTemplate) continue;
                else if (choice != PrefabResolution.KeepLocal) throw new ArgumentException("prefab_resolution_invalid");
            }
            kept.Add(field);
        }
        return new(instance with { Base = next, Overrides = kept.ToArray() }, conflicts.ToArray());
    }
}
