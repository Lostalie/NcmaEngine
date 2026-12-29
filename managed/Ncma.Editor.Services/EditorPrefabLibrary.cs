using System.Collections.Immutable;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Assets.Authoring;
using Ncma.Assets.Runtime;
using Ncma.Editor.Core;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Prefabs;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.Services;

public sealed record PrefabReviewedObject(Guid Id, string Name, Guid? BeforeMesh, Guid? Mesh,
    Guid? BeforeMaterial, Guid? Material, bool? LocalOverride);
public sealed record PrefabRow(Guid Id, string Name, ulong Version, int Objects, int Instances);
public sealed record PrefabMember(Guid Id, string Name, PrefabMembershipData Membership, bool Overridden,
    PrefabPoint Placement);

internal sealed record PrefabSource(AuthoringStamp Project, EditorViewStamp Editor, Guid? Selection,
    PrefabFileReview Files, PrefabDocument? Template, PrefabInstances State, SceneDocumentSnapshot Scene);

public sealed class PrefabEditReview
{
    internal PrefabSource Source { get; }
    internal PrefabDocument Next { get; }
    internal PrefabInstances State { get; }
    internal OriginalEditCommand[] Commands { get; }
    internal string Assets { get; }
    internal ImmutableDictionary<PrefabConflictKey, PrefabResolution> Choices { get; }
    public string Label { get; }
    public Guid PrefabId => Next.AssetId;
    public ulong Version => Next.BaseVersion;
    public Guid? Selection { get; }
    public Guid? Delete { get; }
    public ImmutableArray<PrefabConflict> Conflicts { get; }
    public ImmutableArray<PrefabReviewedObject> Affected { get; }
    public bool CreatesTemplate => Source.Template == null;
    public string TemplateName => Next.Name;
    public PrefabReviewedObject? TemplateChange { get; }
    public PrefabPoint? Placement { get; }
    public PrefabPoint? PreviousPlacement { get; }
    public int Operations { get; }
    public bool WritesTemplate => Source.Template?.BaseVersion != Version;
    public string Scene => Source.Files.Scene;

    internal PrefabEditReview(PrefabSource source, PrefabDocument next, PrefabInstances state, string label,
        Guid? selection, Guid? delete, PrefabReviewedObject[] affected, PrefabPoint? placement,
        PrefabReviewedObject? templateChange,
        OriginalEditCommand[] commands, int operations,
        string assets, PrefabConflict[] conflicts, ImmutableDictionary<PrefabConflictKey, PrefabResolution> choices)
    {
        Source = source; Next = next; State = state; Label = label; Selection = selection; Delete = delete;
        Affected = [.. affected]; Placement = placement; Commands = commands; Operations = operations; Assets = assets;
        TemplateChange = templateChange;
        if (placement != null)
            PreviousPlacement = source.State.Instances.SingleOrDefault(i => i.Members.Any(m => m.ObjectId == selection))?.Placement;
        Conflicts = [.. conflicts]; Choices = choices;
    }
}

// Explicit authoring actions only. The renderer, runtime and remote gateway own no file grants.
public sealed partial class EditorPrefabLibrary
{
    private readonly AuthoringSession project;
    private readonly EditorWorkspace workspace;
    private readonly PrefabFiles files;
    private readonly PrefabPolicy policy;
    private readonly EditorPrefabWorkspace inspection;
    private EditSession Edit => workspace.Owner.Edit!;
    private AssetProjectAuthoring Assets => workspace.Owner.Assets!;
    private SceneDocument Document => workspace.Owner.Document;

    public EditorPrefabLibrary(AuthoringSession project, EditorWorkspace workspace)
    {
        this.project = project; this.workspace = workspace;
        if (workspace.Owner.Assets?.ProjectId != project.ProjectId || workspace.Owner.Edit == null)
            throw new ArgumentException("Prefab editing requires this window's asset project.");
        project.BindEditor(workspace);
        policy = RenderPrefabPolicy.Create(Document.Components);
        inspection = new(workspace, policy);
        files = Assets.EnablePrefabs(policy, Current, ValidatePublication);
    }

    private bool Current()
    {
        project.RequireCurrent(project.Stamp);
        project.RequireOffline();
        return workspace.Owner.Play == null && Edit.State.FilePath == project.ScenePath &&
            project.Project.Scenes.Contains(Path.GetRelativePath(project.Root, project.ScenePath).Replace('\\', '/'));
    }

    private void Writable(EditorViewStamp expected)
    {
        var state = Edit.State;
        if (expected != workspace.Stamp || state.EditBusy || state.HistoryInvalidated ||
            state.Frozen || workspace.HasDraft || !Current()) throw new EditRejectedException("prefab_requires_current_idle_edit");
        if (state.Dirty) throw new EditRejectedException("project_requires_saved_scene");
    }

    private PrefabSource Capture(EditorViewStamp expected, Guid id, bool create = false)
    {
        Writable(expected);
        var review = files.Capture(id, project.ScenePath);
        var template = review.Template is { } bytes ? PrefabDocumentCodec.Decode(bytes, policy) : null;
        if (create != (template == null)) throw new EditRejectedException(create ? "prefab_exists" : "prefab_missing");
        var source = new PrefabSource(project.Stamp, expected, Edit.State.Selection, review, template,
            review.Instances, Document.CaptureSnapshot());
        CheckInstances(source.State, source.Scene);
        return source;
    }

    private void CheckInstances(PrefabInstances state, SceneDocumentSnapshot scene) => CheckInstances(state, scene, policy);

    internal static void CheckInstances(PrefabInstances state, SceneDocumentSnapshot scene, PrefabPolicy policy)
    {
        var objects = scene.Objects.ToDictionary(o => o.Id);
        foreach (var instance in state.Instances)
        {
            if (instance.Overrides.Any(f => f.TypeId != MaterialOverrideData.TypeId || f.FieldPath != "/materialId"))
                throw new EditRejectedException("prefab_override_unsupported");
            foreach (var expected in PrefabSynchronization.Expand(instance, policy))
            {
                if (!objects.TryGetValue(expected.Id, out var saved)) throw new EditRejectedException("prefab_member_missing");
                if (!Same(expected, saved)) throw new EditRejectedException("prefab_member_diverged");
            }
        }
    }

    private static bool Same<T>(T a, T b) => JsonSerializer.SerializeToUtf8Bytes(a, SceneJson.Options)
        .AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(b, SceneJson.Options));

    public bool IsMember(string? scene, Guid id) =>
        scene == project.ScenePath && files.IsObservedMember(project.ScenePath, id);

    public PrefabRow[] List()
    {
        var instances = files.ReadInstances(project.ScenePath).Instances;
        return files.List().Select(id =>
        {
            var template = PrefabDocumentCodec.Decode(files.ReadTemplate(id)!, policy);
            return new PrefabRow(id, template.Name, template.BaseVersion, template.Objects.Length,
                instances.Count(i => i.Base.AssetId == id));
        }).OrderBy(r => r.Name, StringComparer.Ordinal).ThenBy(r => r.Id).ToArray();
    }

    public PrefabMember[] Members()
    {
        var state = files.ReadInstances(project.ScenePath);
        return state.Instances.SelectMany(i => i.Members.Select(m => new PrefabMember(m.ObjectId,
            i.Base.Objects.Single(o => o.Id == m.TemplateObjectId).Name, i.Membership(m.ObjectId),
            i.Overrides.Any(f => f.TemplateObjectId == m.TemplateObjectId), i.Placement))).ToArray();
    }

    public PrefabEditReview ReviewSave(EditorViewStamp stamp, Guid[] objects, string name, PrefabPoint pivot)
    {
        var source = Capture(stamp, Guid.NewGuid(), true);
        if (files.List().Length >= PrefabFiles.MaxTemplates)
            throw new EditRejectedException("prefab_template_limit");
        if (source.State.Instances.SelectMany(i => i.Members).Any(m => objects.Contains(m.ObjectId)))
            throw new EditRejectedException("prefab_nested_unsupported");
        var template = inspection.Extract(stamp, objects, source.Files.Id, name, pivot);
        return Plan(source, template, source.State, "保存预制体", source.Selection, [], null, sources: objects);
    }

    public PrefabEditReview ReviewPlace(EditorViewStamp stamp, Guid id, PrefabPoint position)
    {
        var source = Capture(stamp, id);
        var template = source.Template!;
        using var prepared = PrepareAssets(source.Scene, template);
        var check = inspection.InspectPlacement(stamp, source.Files.Template!, template.BaseVersion, position,
            d => prepared.Metadata.TryFind(d.AssetId, out var info) && info!.Kind.ToString() == d.Kind);
        var placed = check.Preview;
        var instance = new PrefabInstanceData(placed.InstanceId, Guid.NewGuid(), position, placed.Mappings, template, []);
        var next = source.State with { Instances = [.. source.State.Instances, instance] };
        return Plan(source, template, next, "放置预制体", placed.Objects[0].Id, [instance], null, placement: position);
    }

    private (PrefabSource Source, PrefabInstanceData Instance, Guid Member) Target(EditorViewStamp stamp, Guid id)
    {
        Writable(stamp);
        var target = Members().SingleOrDefault(m => m.Id == id) ?? throw new EditRejectedException("prefab_not_member");
        var source = Capture(stamp, target.Membership.PrefabId);
        var instance = source.State.Instances.Single(i => i.InstanceId == target.Membership.InstanceId);
        return (source, instance, target.Membership.TemplateObjectId);
    }

    private static PrefabFieldOverride Material(Guid member, Guid id) =>
        new(member, MaterialOverrideData.TypeId, "/materialId", id);

    public PrefabEditReview ReviewMaterial(EditorViewStamp stamp, Guid id, Guid? material)
    {
        var (source, old, member) = Target(stamp, id);
        var key = Material(member, material ?? Guid.Empty);
        Guid original = PrefabSynchronization.Read(old.Base, policy, key);
        var fields = old.Overrides.Where(f => f.TemplateObjectId != member).ToList();
        if (material == Guid.Empty) throw new ArgumentException("Missing material.");
        if (material != null && material != original) fields.Add(key);
        var instance = old with { Overrides = [.. fields] };
        return Replace(source, old, instance, material.HasValue ? "更改实例材质" : "还原实例材质", id);
    }

    public PrefabEditReview ReviewMove(EditorViewStamp stamp, Guid id, PrefabPoint placement)
    {
        var (source, old, _) = Target(stamp, id);
        return Replace(source, old, old with { Placement = placement }, "调整整份实例的位置", id, placement: placement);
    }

    public PrefabEditReview ReviewUnpack(EditorViewStamp stamp, Guid id)
    {
        var (source, old, _) = Target(stamp, id);
        return Replace(source, old, null, "解除实例关联", id);
    }

    public PrefabEditReview ReviewDeleteMember(EditorViewStamp stamp, Guid id)
    {
        var (source, old, member) = Target(stamp, id);
        var kept = old with { Members = old.Members.Where(m => m.ObjectId != id).ToArray(),
            Overrides = old.Overrides.Where(f => f.TemplateObjectId != member).ToArray() };
        return Replace(source, old, kept.Members.Length == 0 ? null : kept, "删除实例成员", null, id);
    }

    private PrefabEditReview Replace(PrefabSource source, PrefabInstanceData old, PrefabInstanceData? next,
        string label, Guid? selection, Guid? delete = null, PrefabPoint? placement = null)
    {
        var state = source.State with { Instances = source.State.Instances.Where(i => i != old || next != null)
            .Select(i => i == old ? next! : i).ToArray() };
        return Plan(source, source.Template!, state, label, selection, next == null ? [] : [next], delete,
            detached: next == null ? old : null, placement: placement);
    }
}
