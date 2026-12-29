using System.Collections.Immutable;
using Ncma.Assets;
using Ncma.Editor.Core;
using Ncma.Scene.Prefabs;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.Services;

public sealed partial class EditorPrefabLibrary
{
    public PrefabEditReview ReviewSync(EditorViewStamp stamp, Guid prefab)
    {
        var source = Capture(stamp, prefab);
        return Sync(source, source.Template!, "同步当前场景实例", ImmutableDictionary<PrefabConflictKey, PrefabResolution>.Empty);
    }

    public PrefabEditReview ReviewTemplateMaterial(EditorViewStamp stamp, Guid id, Guid material)
    {
        var (source, _, member) = Target(stamp, id);
        if (material == Guid.Empty) throw new ArgumentException("Missing material.");
        return ChangeTemplate(source, "更新模板材质", Material(member, material));
    }

    public PrefabEditReview ReviewApplyMaterial(EditorViewStamp stamp, Guid id)
    {
        var (source, instance, member) = Target(stamp, id);
        var field = instance.Overrides.SingleOrDefault(f => f.TemplateObjectId == member)
            ?? throw new EditRejectedException("prefab_no_override");
        return ChangeTemplate(source, "应用实例材质到模板", field);
    }

    public PrefabEditReview ReviewTemplateModel(EditorViewStamp stamp, Guid id, Guid mesh)
    {
        var (source, _, member) = Target(stamp, id);
        var catalog = Assets.Snapshot.Catalog;
        if (!catalog.TryResolve(new(new(mesh), AssetKind.StaticMesh), out var root, out string code))
            throw new EditRejectedException(code);
        var part = Assets.Imports.Generations.CopyManifest(root!).Meshes.SingleOrDefault(m => m.Mesh == mesh)
            ?? throw new EditRejectedException("prefab_static_mesh_required");
        return ChangeTemplate(source, "更新模板模型",
            new(member, StaticMeshData.TypeId, "/meshId", mesh),
            new(member, StaticMeshData.TypeId, "/materialSetId", part.Materials));
    }

    private PrefabEditReview ChangeTemplate(PrefabSource source, string label, params PrefabFieldOverride[] fields)
    {
        var template = source.Template!;
        if (source.State.Instances.Any(i => i.Base.AssetId == template.AssetId && !Same(i.Base, template)))
            throw new EditRejectedException("prefab_sync_first");
        if (fields.All(f => PrefabSynchronization.Read(template, policy, f) == f.AssetId))
            throw new EditRejectedException("prefab_no_change");
        var next = PrefabSynchronization.Update(template, policy, fields);
        return Sync(source, next, label, ImmutableDictionary<PrefabConflictKey, PrefabResolution>.Empty);
    }

    private PrefabEditReview Sync(PrefabSource source, PrefabDocument template, string label,
        ImmutableDictionary<PrefabConflictKey, PrefabResolution> choices)
    {
        var affected = new List<PrefabInstanceData>();
        var conflicts = new List<PrefabConflict>();
        var state = source.State with { Instances = source.State.Instances.Select(instance =>
        {
            if (instance.Base.AssetId != template.AssetId) return instance;
            var merged = PrefabSynchronization.Merge(instance, template, policy, choices);
            conflicts.AddRange(merged.Conflicts);
            affected.Add(merged.Instance);
            return merged.Instance;
        }).ToArray() };
        if (affected.Count == 0) throw new EditRejectedException("prefab_no_instances");
        return Plan(source, template, state, label, source.Selection, affected.ToArray(), null,
            conflicts: conflicts.ToArray(), choices: choices);
    }

    public PrefabEditReview Resolve(PrefabEditReview review, PrefabConflictKey key, PrefabResolution choice)
    {
        RequireReview(review);
        if (!review.Conflicts.Any(c => c.Key == key) || !Enum.IsDefined(choice))
            throw new EditRejectedException("prefab_resolution_invalid");
        return Sync(review.Source, review.Next, review.Label, review.Choices.Add(key, choice));
    }
}
