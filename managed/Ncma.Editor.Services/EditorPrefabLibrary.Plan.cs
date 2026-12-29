using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Assets.Runtime;
using Ncma.Editor.Core;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Prefabs;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.Services;

public sealed partial class EditorPrefabLibrary
{
    private PreparedSceneAssetLease PrepareAssets(SceneDocumentSnapshot scene, PrefabDocument template)
    {
        var dependencies = template.Dependencies.Select(d => new AssetRef(new(d.AssetId), Enum.Parse<AssetKind>(d.Kind)));
        using var loaded = RuntimeAssetLoader.Prepare(project.Root, project.ProjectId,
            SceneAssetPreparation.References(scene).Concat(dependencies).Distinct(), true);
        using var lease = loaded.AcquireLease();
        var view = new PreparedSceneAssetLease(lease.AcquireLease());
        try
        {
            _ = SceneRenderValidation.Inspect(scene, view.Metadata, true);
            foreach (var dependency in template.Dependencies)
                if (!view.Metadata.TryFind(dependency.AssetId, out var item) || item!.Kind.ToString() != dependency.Kind)
                    throw new EditRejectedException("prefab_dependency_unavailable");
            return view;
        }
        catch { view.Dispose(); throw; }
    }

    private static string Fingerprint(PreparedSceneAssetLease prepared) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            prepared.Assets.List().OrderBy(a => a.Id).Select(a => new { a.Id, a.Kind, a.Generation, a.ContentHash }))));

    private PrefabEditReview Plan(PrefabSource source, PrefabDocument next, PrefabInstances state, string label,
        Guid? selection, PrefabInstanceData[] affected, Guid? delete, PrefabInstanceData? detached = null,
        PrefabConflict[]? conflicts = null, ImmutableDictionary<PrefabConflictKey, PrefabResolution>? choices = null,
        Guid[]? sources = null, PrefabPoint? placement = null)
    {
        var commands = new List<OriginalEditCommand>();
        var operations = new List<object>();
        var original = source.Scene.Objects.ToDictionary(o => o.Id);
        var objects = new Dictionary<Guid, SceneObjectData>(original);
        var order = source.Scene.Objects.Select(o => o.Id).ToList();
        var changed = new List<Guid>(sources ?? []);
        var overrides = new Dictionary<Guid, bool>();
        var prior = source.State.Instances.ToDictionary(i => i.InstanceId);
        if (delete is Guid removed)
        {
            commands.Add(new("ncma.scene.delete_object", JsonSerializer.SerializeToElement(new { objectId = removed })));
            objects.Remove(removed); order.Remove(removed); changed.Add(removed);
        }
        if (detached != null && delete == null) changed.AddRange(detached.Members.Select(m => m.ObjectId));
        foreach (var instance in affected)
        {
            prior.TryGetValue(instance.InstanceId, out var previous);
            foreach (var member in instance.Members)
            {
                bool Local(PrefabInstanceData? data) => data != null &&
                    data.Overrides.Any(f => f.TemplateObjectId == member.TemplateObjectId);
                overrides.Add(member.ObjectId, Local(instance));
                if (Local(previous) != Local(instance)) changed.Add(member.ObjectId);
            }
            foreach (var item in PrefabSynchronization.Expand(instance, policy))
            {
                var id = item.Id;
                int before = operations.Count;
                if (!objects.TryGetValue(id, out var old))
                {
                    operations.Add(new { op = "create", objectId = id, name = item.Name });
                    order.Add(id);
                }
                else if (item.Name != old.Name) operations.Add(new { op = "rename", objectId = id, name = item.Name });
                foreach (var component in item.Components)
                {
                    if (old != null && old.Components.Any(c => c.TypeId == component.TypeId && Same(c, component))) continue;
                    operations.Add(new { op = "set_component", objectId = id, typeId = component.TypeId,
                        version = component.Version, data = component.Data });
                }
                if (before != operations.Count) changed.Add(id);
                objects[id] = item;
            }
        }
        int total = operations.Count + commands.Count + affected.Sum(i => i.Members.Length) +
            (detached?.Members.Length ?? 0) + (sources?.Length ?? 0);
        if (total > EditSession.MaxOperations) throw new EditRejectedException("prefab_operation_budget");
        if (operations.Count != 0) commands.Add(new("ncma.scene.transaction", JsonSerializer.SerializeToElement(new { operations })));
        if (commands.Count != 0 && !Edit.ReviewOriginalBatch(label, source.Editor.Revision, commands).PreservesProposedValues)
            throw new EditRejectedException("prefab_values_not_preserved");
        var candidate = source.Scene with { Objects = order.Select(id => objects[id]).ToArray() };
        if (Same(source.State, state) && Same(next, source.Template) && commands.Count == 0)
            throw new EditRejectedException("prefab_no_change");
        _ = state.Encode(policy);
        CheckInstances(state, candidate);
        using var prepared = PrepareAssets(candidate, next);
        Writable(source.Editor);
        // Show actual values, including the preserved local colour. Updating an instance
        // base version alone is metadata, not a reason to list its untouched siblings.
        var details = changed.Distinct().Select(id =>
        {
            var old = original.GetValueOrDefault(id);
            var after = objects.GetValueOrDefault(id);
            return new PrefabReviewedObject(id, (after ?? old!).Name, Mesh(old), Mesh(after),
                Paint(old), Paint(after), overrides.TryGetValue(id, out var local) ? local : null);
        }).ToArray();
        // A template edit still changes its default when every existing instance keeps
        // a local override. Preserve that decision in the final confirmation.
        PrefabReviewedObject? templateChange = null;
        if (source.Template is { } previousTemplate && previousTemplate.BaseVersion != next.BaseVersion)
        {
            var member = next.Objects.Single(o => !Same(previousTemplate.Objects.Single(p => p.Id == o.Id), o));
            var originalMember = previousTemplate.Objects.Single(o => o.Id == member.Id);
            var old = new SceneObjectData(member.Id, member.Name, originalMember.Components, []);
            var updated = old with { Components = member.Components };
            templateChange = new(member.Id, member.Name, Mesh(old), Mesh(updated), Paint(old), Paint(updated), null);
        }
        return new(source, next, state, label, selection, delete, details, placement, templateChange,
            commands.ToArray(), total, Fingerprint(prepared), conflicts ?? [],
            choices ?? ImmutableDictionary<PrefabConflictKey, PrefabResolution>.Empty);
    }

    private static Guid? Mesh(SceneObjectData? obj) => obj?.Components
        .SingleOrDefault(c => c.TypeId == StaticMeshData.TypeId)?.Data.GetProperty("meshId").GetGuid();
    private static Guid? Paint(SceneObjectData? obj) => obj?.Components
        .SingleOrDefault(c => c.TypeId == MaterialOverrideData.TypeId)?.Data.GetProperty("materialId").GetGuid();

    private void RequireReview(PrefabEditReview review)
    {
        Writable(review.Source.Editor);
        if (project.Stamp != review.Source.Project || Edit.State.Selection != review.Source.Selection)
            throw new EditRejectedException("prefab_review_stale");
    }

    public CapabilityResult Commit(PrefabEditReview review, Guid? confirmedDelete = null)
    {
        RequireReview(review);
        if (!review.Conflicts.IsEmpty) throw new EditRejectedException("prefab_conflict_unresolved");
        if (review.Delete != confirmedDelete) throw new EditRejectedException("delete_confirmation_required");
        var permissions = new CapabilityPermissions([EditSession.SavedProjectPermission, "ncma.scene.transaction",
            "ncma.scene.delete_object"], confirmedDelete is Guid id ? [id] : [],
            isCurrent: () => project.Stamp == review.Source.Project && workspace.Stamp == review.Source.Editor);
        var bytes = review.WritesTemplate ? PrefabDocumentCodec.Encode(review.Next, policy) : review.Source.Files.Template!;
        expectedAssetFingerprint = review.Assets;
        try
        {
            return files.Commit(review.Source.Files, bytes, review.State, review.Source.Editor.Revision,
                review.Label, review.Commands, review.Selection, permissions);
        }
        finally { expectedAssetFingerprint = null; }
    }

    private string? expectedAssetFingerprint;

    private IDisposable ValidatePublication(SceneDocumentSnapshot scene, PrefabDocument? template, PrefabInstances state)
    {
        CheckInstances(state, scene);
        if (template == null) return SceneAssetPreparation.Prepare(project.Root, project.ProjectId, scene, true);
        var resources = PrepareAssets(scene, template);
        if (expectedAssetFingerprint == null || Fingerprint(resources) == expectedAssetFingerprint) return resources;
        resources.Dispose();
        throw new EditRejectedException("prefab_assets_changed");
    }
}
