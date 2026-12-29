using System.Text.Json;
using System.Text.Json.Serialization;
using Ncma.Runtime;

namespace Ncma.Scene.Prefabs;

// The sidecar is editor data. A baked object and the runtime registry never acquire
// a parent, a template dependency, a property bag or an authoring component.
public readonly record struct PrefabMembershipData(Guid PrefabId, Guid InstanceId, Guid TemplateObjectId,
    ulong BaseVersion, Guid OverrideSetId);
public sealed record PrefabFieldOverride([property: JsonRequired] Guid TemplateObjectId,
    [property: JsonRequired] string TypeId, [property: JsonRequired] string FieldPath,
    [property: JsonRequired] Guid AssetId);
public sealed record PrefabInstanceData([property: JsonRequired] Guid InstanceId,
    [property: JsonRequired] Guid OverrideSetId, [property: JsonRequired] PrefabPoint Placement,
    [property: JsonRequired] PrefabObjectMapping[] Members, [property: JsonRequired] PrefabDocument Base,
    [property: JsonRequired] PrefabFieldOverride[] Overrides)
{
    public PrefabMembershipData Membership(Guid objectId) => new(Base.AssetId, InstanceId,
        Members.Single(m => m.ObjectId == objectId).TemplateObjectId, Base.BaseVersion, OverrideSetId);
}

public sealed record PrefabInstances([property: JsonRequired] int Version, [property: JsonRequired] Guid ProjectId,
    [property: JsonRequired] string Scene, [property: JsonRequired] PrefabInstanceData[] Instances)
{
    public const int MaxInstances = 128, MaxBytes = 1024 * 1024;

    public byte[] Encode(PrefabPolicy policy)
    {
        var bytes = SceneJson.EncodeBounded(this, MaxBytes);
        _ = Decode(bytes, ProjectId, Scene, policy);
        return bytes;
    }

    public static PrefabInstances Decode(ReadOnlySpan<byte> bytes, Guid project, string scene, PrefabPolicy policy)
    {
        if (bytes.Length is 0 or > MaxBytes) throw new ArgumentException("Invalid Prefab instance byte budget.");
        using var json = JsonDocument.Parse(bytes.ToArray(), new() { MaxDepth = 32 });
        SceneJson.RejectDuplicateFields(json.RootElement);
        var value = json.RootElement.Deserialize<PrefabInstances>(SceneJson.Options);
        if (value is not { Version: 1, Instances.Length: <= MaxInstances } || value.ProjectId != project ||
            project == Guid.Empty || string.IsNullOrWhiteSpace(scene) || value.Scene != scene)
            throw new ArgumentException("Invalid Prefab instance scope.");
        var ids = new HashSet<Guid> { Guid.Empty, project };
        var bases = new Dictionary<(Guid, ulong), byte[]>();
        var templates = new HashSet<Guid>();
        foreach (var instance in value.Instances)
        {
            if (instance == null || !ids.Add(instance.InstanceId) || !ids.Add(instance.OverrideSetId) ||
                instance.Base == null || instance.Members is not { Length: >= 1 and <= PrefabDocumentCodec.MaxObjects } ||
                instance.Overrides is not { Length: <= PrefabDocumentCodec.MaxObjects })
                throw new ArgumentException("Invalid Prefab instance or override identity.");
            PrefabDocumentCodec.Point(instance.Placement);
            var source = instance.Base;
            var key = (source.AssetId, source.BaseVersion);
            var canonical = PrefabDocumentCodec.Encode(source, policy);
            if (bases.TryGetValue(key, out var previous) && !previous.AsSpan().SequenceEqual(canonical))
                throw new ArgumentException("Inconsistent Prefab bases.");
            bases[key] = canonical;
            templates.Add(source.AssetId);
            templates.UnionWith(source.Objects.Select(o => o.Id));
            templates.UnionWith(source.Objects.SelectMany(o => o.Behaviours).Select(b => b.Id));
            templates.UnionWith(source.Dependencies.Select(d => d.AssetId));
            var members = new HashSet<Guid>();
            foreach (var member in instance.Members)
                if (member == null || !ids.Add(member.ObjectId) || !members.Add(member.TemplateObjectId) ||
                    !source.Objects.Any(o => o.Id == member.TemplateObjectId))
                    throw new ArgumentException("Invalid Prefab member mapping.");
            var keys = new HashSet<(Guid, string, string)>();
            foreach (var field in instance.Overrides)
            {
                if (field == null || field.AssetId == Guid.Empty || !members.Contains(field.TemplateObjectId) ||
                    !keys.Add((field.TemplateObjectId, field.TypeId, field.FieldPath)))
                    throw new ArgumentException("Invalid Prefab override.");
                var component = source.Objects.Single(o => o.Id == field.TemplateObjectId).Components
                    .SingleOrDefault(c => c.TypeId == field.TypeId) ?? throw new ArgumentException("Unknown override component.");
                if (!policy.Rule(component).References.Any(r => r.Role == PrefabReferenceRole.Asset && r.FieldPath == field.FieldPath))
                    throw new ArgumentException("Unregistered override path.");
                templates.Add(field.AssetId);
            }
        }
        if (ids.Overlaps(templates)) throw new ArgumentException("Prefab and instance identity collision.");
        return value;
    }
}
