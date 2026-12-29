using System.Text.Json;
using Ncma.Assets.Authoring.Storage;
using Ncma.Editor.Core;
using Ncma.Scene;
using Ncma.Scene.Prefabs;
using static Ncma.Assets.Authoring.Storage.AssetDiskTransaction;

namespace Ncma.Assets.Authoring;

// Captured by a trusted local window. No arbitrary destination or JSON path is accepted.
public sealed class PrefabFileReview
{
    internal PrefabFiles Store { get; }
    internal DiskImage[] Inputs { get; }
    internal ulong Revision { get; }
    public Guid Id { get; }
    public string Scene => Inputs[2].Path;
    public byte[]? Template => Inputs[0].Data?.ToArray();
    public PrefabInstances Instances => Store.DecodeInstances(Scene, Inputs[1].Data);
    internal PrefabFileReview(PrefabFiles store, Guid id, DiskImage[] inputs, ulong revision)
    { Store = store; Id = id; Inputs = inputs; Revision = revision; }
}

public sealed partial class PrefabFiles : ISavedProjectParticipant
{
    public const int MaxTemplates = 256;
    private readonly AssetProjectPaths paths;
    private readonly PrefabPolicy policy;
    private readonly AssetRevisionClock clock;
    private readonly Guid project;
    private readonly EditSession edit;
    private readonly Action verify;
    private readonly Func<bool> current;
    private readonly Func<SceneDocumentSnapshot, PrefabDocument?, PrefabInstances, IDisposable> validate;
    private IDisposable? assets;
    private readonly Action<string>? fault;
    private readonly Dictionary<string, string?> observed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, HashSet<Guid>> linked = new(StringComparer.Ordinal);
    private HashSet<Guid>? publishingMembers;
    private sealed record Pending(PrefabFileReview Review, byte[] Template, byte[]? Instances);
    private Pending? pending;
    private AssetDiskTransaction? transaction;

    internal PrefabFiles(AssetProjectPaths paths, Guid project, EditSession edit, PrefabPolicy policy,
        AssetRevisionClock clock, Action verify, Func<bool> current,
        Func<SceneDocumentSnapshot, PrefabDocument?, PrefabInstances, IDisposable> validate, Action<string>? fault)
    {
        this.paths = paths; this.project = project; this.edit = edit; this.policy = policy; this.clock = clock;
        this.verify = verify; this.current = current; this.validate = validate; this.fault = fault;
        if (paths.Sources.Name != "Assets" || !ReferenceEquals(edit.Document.Components, policy.Components))
            throw new ArgumentException("Prefab editing requires the v2 project asset root and edit registry.");
        if (edit.State.FilePath is { } path && Relative(path) is { } scene) _ = CheckedMembers(scene);
        edit.RegisterSavedProject(this);
    }

    public static string TemplateFileName(Guid id) => id != Guid.Empty ? $"{id:N}.ncprefab" :
        throw new ArgumentException("Missing Prefab identity.");
    public static string InstanceFileName(string scene) =>
        $"{Hash(System.Text.Encoding.UTF8.GetBytes(RequireScene(scene)))}.ncinstances";
    private static string TemplatePath(Guid id) => "assets/" + TemplateFileName(id);
    private static string InstancePath(string scene) => "assets/" + InstanceFileName(scene);
    internal static string RequireScene(string scene)
    {
        AssetPaths.Validate(scene, "Scenes");
        if (!scene.EndsWith(SceneDocumentFiles.Extension, StringComparison.Ordinal))
            throw new ArgumentException("Expected a saved v2 project scene.");
        return scene;
    }
    private string? Relative(string file)
    {
        string path = Path.GetRelativePath(paths.Root, file).Replace('\\', '/');
        return path.StartsWith("Scenes/", StringComparison.OrdinalIgnoreCase) ? RequireScene(path) : null;
    }
    private AssetProjectPaths ForScene(string scene) => new(paths.Root) { SceneTarget = RequireScene(scene) };
    private static byte[]? Read(AssetProjectPaths root, string relative, int maxBytes)
    {
        using var lease = new AssetDirectoryLease(root, [relative]);
        string full = root.Resolve(relative);
        if (Directory.Exists(full)) throw new EditCommandRejectedException("prefab_path_collision");
        if (!File.Exists(full)) return null;
        using var file = WindowsAssetFile.OpenReadLease(full);
        return file.Read(maxBytes);
    }
    internal PrefabInstances DecodeInstances(string scene, byte[]? bytes) =>
        bytes == null ? new(1, project, scene, []) : PrefabInstances.Decode(bytes, project, scene, policy);
    private DiskImage InstancesImage(string scene)
    {
        string path = InstancePath(scene);
        var image = Inline(path, Read(paths, path, PrefabInstances.MaxBytes));
        if (observed.TryGetValue(scene, out var hash) && hash != image.Hash)
            throw new EditCommandRejectedException("prefab_instances_changed");
        observed[scene] = image.Hash;
        return image;
    }
    private static HashSet<Guid> MemberIds(PrefabInstances state) =>
        state.Instances.SelectMany(i => i.Members.Select(m => m.ObjectId)).ToHashSet();

    // For the inspector only. Edits still verify the file hash, even when the index is empty.
    public bool IsObservedMember(string file, Guid id) =>
        Relative(file) is { } scene && linked.TryGetValue(scene, out var members) && members.Contains(id);

    private HashSet<Guid> CheckedMembers(string scene)
    {
        var image = InstancesImage(scene);
        if (!linked.TryGetValue(scene, out var members))
            linked.Add(scene, members = MemberIds(DecodeInstances(scene, image.Data)));
        return members;
    }

    public PrefabInstances ReadInstances(string file)
    {
        verify();
        var scene = Relative(file) ?? throw new EditCommandRejectedException("prefab_scene_scope");
        var value = DecodeInstances(scene, InstancesImage(scene).Data);
        if (!linked.ContainsKey(scene)) linked.Add(scene, MemberIds(value));
        return value;
    }

    public Guid[] List()
    {
        verify();
        using var lease = new AssetDirectoryLease(paths, ["assets/.probe"]);
        var ids = new List<Guid>();
        int count = 0;
        foreach (string entry in Directory.EnumerateFileSystemEntries(paths.Sources.DirectoryPath))
        {
            if (++count > AssetCatalogScanner.MaxEntries) throw new ArgumentException("Asset directory budget exceeded.");
            if (!entry.EndsWith(".ncprefab", StringComparison.Ordinal)) continue;
            if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(entry), "N", out var id) &&
                id != Guid.Empty && paths.Sources.Logical(entry) == TemplatePath(id)) ids.Add(id);
        }
        if (ids.Count > MaxTemplates) throw new ArgumentException("Prefab library budget exceeded.");
        return ids.Order().ToArray();
    }

    public byte[]? ReadTemplate(Guid id)
    {
        verify();
        var bytes = Read(paths, TemplatePath(id), PrefabDocumentCodec.MaxBytes);
        if (bytes != null && PrefabDocumentCodec.Decode(bytes, policy).AssetId != id)
            throw new EditCommandRejectedException("prefab_identity_changed");
        return bytes;
    }

    public PrefabFileReview Capture(Guid id, string file)
    {
        verify();
        string scene = Relative(file) ?? throw new EditCommandRejectedException("prefab_scene_scope");
        var template = Inline(TemplatePath(id), ReadTemplate(id));
        var state = InstancesImage(scene);
        var flat = Inline(scene, Read(ForScene(scene), scene, SceneDocumentCodec.MaxBytes)
            ?? throw new EditCommandRejectedException("prefab_scene_missing"));
        return new(this, id, [template, state, flat], clock.Revision);
    }

    public CapabilityResult Commit(PrefabFileReview review, byte[] template, PrefabInstances instances,
        ulong expectedRevision, string label, OriginalEditCommand[] commands, Guid? selection,
        CapabilityPermissions permissions)
    {
        verify();
        if (pending != null || !ReferenceEquals(review.Store, this) || review.Revision != clock.Revision ||
            instances.ProjectId != project || instances.Scene != review.Scene)
            throw new EditCommandRejectedException("prefab_review_stale");
        if (PrefabDocumentCodec.Decode(template, policy).AssetId != review.Id)
            throw new EditCommandRejectedException("prefab_identity_changed");
        pending = new(review, template.ToArray(), instances.Instances.Length == 0 ? null : instances.Encode(policy));
        try { return edit.CommitSavedProject(this, expectedRevision, label, commands, selection, permissions); }
        finally { pending = null; }
    }

    void ISavedProjectParticipant.ObserveDocument(string file)
    {
        verify();
        if (Relative(file) is { } scene) _ = CheckedMembers(scene);
    }

    void ISavedProjectParticipant.RequireOrdinaryEdit(string file, IReadOnlyList<Guid> changedObjects)
    {
        verify();
        if (Relative(file) is not { } scene) return;
        if (CheckedMembers(scene).Overlaps(changedObjects))
            throw new EditCommandRejectedException("requires_project_transaction", true);
    }

    void ISavedProjectParticipant.RequireSave(string? currentFile, string destination, string? savedHash)
    {
        verify();
        bool Linked(string file) => Relative(file) is { } path && CheckedMembers(path).Count != 0;
        if (currentFile != destination)
        {
            if (currentFile != null && Linked(currentFile) || Linked(destination))
                throw new EditCommandRejectedException("prefab_save_as_requires_unpack", true);
            return;
        }
        if (Relative(destination) is not { } scene || CheckedMembers(scene).Count == 0) return;
        var prior = Read(ForScene(scene), scene, SceneDocumentCodec.MaxBytes);
        if (prior == null || Hash(SceneDocumentCodec.Encode(SceneDocumentCodec.Decode(prior))) != savedHash)
            throw new EditCommandRejectedException("prefab_scene_stale", true);
    }
}
