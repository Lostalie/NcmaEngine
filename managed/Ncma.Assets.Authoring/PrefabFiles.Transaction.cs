using System.Text.Json;
using Ncma.Assets.Authoring.Storage;
using Ncma.Editor.Core;
using Ncma.Scene;
using Ncma.Scene.Prefabs;
using static Ncma.Assets.Authoring.Storage.AssetDiskTransaction;

namespace Ncma.Assets.Authoring;

public sealed partial class PrefabFiles
{
    ParticipantMemento IEditCommandParticipant.Prepare(JsonElement input) =>
        throw new EditCommandRejectedException("local_project_review_required", true);

    ParticipantMemento ISavedProjectParticipant.PrepareSaved(string file, ReadOnlySpan<byte> before, ReadOnlySpan<byte> after)
    {
        var request = pending ?? throw new EditCommandRejectedException("prefab_review_required");
        var review = request.Review;
        var old = review.Inputs;
        if (Relative(file) != review.Scene || review.Revision != clock.Revision ||
            !before.SequenceEqual(SceneDocumentCodec.Encode(SceneDocumentCodec.Decode(old[2].Data!))))
            throw new EditCommandRejectedException("prefab_scene_stale");
        var next = new[] { Inline(old[0].Path, request.Template), Inline(old[1].Path, request.Instances),
            before.SequenceEqual(after) ? old[2] : Inline(review.Scene, after.ToArray()) };
        return new(AssetDiskTransaction.Encode(old), AssetDiskTransaction.Encode(next));
    }

    private static string CheckScope(ParticipantMemento memento, Guid project, PrefabPolicy policy, string? journal = null)
    {
        var (before, after) = States(memento, true, true);
        if (before.Length != 3 || after[0].Data == null || !before[0].Path.EndsWith(".ncprefab", StringComparison.Ordinal))
            throw new ArgumentException("Invalid Prefab file set.");
        string scene = RequireScene(before[2].Path);
        if (before[1].Path != InstancePath(scene) || journal != null && before[0].Path + ".journal" != journal)
            throw new ArgumentException("Foreign Prefab file set.");
        foreach (var side in new[] { before, after })
        {
            if (side.Any(f => f.Blob != null) || side[2].Data == null)
                throw new ArgumentException("Prefab edits require inline images and an existing scene.");
            if (side[0].Data is { } template && TemplatePath(PrefabDocumentCodec.Decode(template, policy).AssetId) != side[0].Path)
                throw new ArgumentException("Foreign Prefab identity.");
            var snapshot = SceneDocumentCodec.Decode(side[2].Data!);
            if (side[1].Data is not { } state) continue;
            var instances = PrefabInstances.Decode(state, project, scene, policy);
            var ids = snapshot.Objects.Select(o => o.Id).ToHashSet();
            if (instances.Instances.SelectMany(i => i.Members).Any(m => !ids.Contains(m.ObjectId)))
                throw new ArgumentException("Prefab members are missing from the flat scene.");
        }
        return scene;
    }

    private void RequireCurrent()
    {
        verify();
        if (!current()) throw new EditCommandRejectedException("prefab_project_stale", true);
    }
    void IEditCommandParticipant.Authorize(ParticipantMemento memento) => RequireCurrent();

    void IEditCommandParticipant.Validate(ParticipantMemento memento, bool forward)
    {
        RequireCurrent();
        string scene = CheckScope(memento, project, policy);
        if (edit.State.FilePath is not { } file || Relative(file) != scene ||
            (pending != null && pending.Review.Revision != clock.Revision))
            throw new EditCommandRejectedException("prefab_scene_stale");
        using var disk = new AssetDiskTransaction(ForScene(scene));
        disk.Validate(memento, forward);
    }
    void IEditCommandParticipant.Publish(ParticipantMemento memento, bool forward)
    {
        RequireCurrent();
        var images = AssetDiskTransaction.Decode(memento.Before, true);
        if (transaction != null) throw new InvalidOperationException("Prefab publication already pending.");
        var (_, target) = States(memento, forward, true);
        var state = DecodeInstances(target[2].Path, target[1].Data);
        publishingMembers = MemberIds(state);
        assets = validate(SceneDocumentCodec.Decode(target[2].Data!),
            target[0].Data is { } source ? PrefabDocumentCodec.Decode(source, policy) : null, state);
        transaction = new(ForScene(images[2].Path), fault);
        transaction.Publish(memento, forward, images[0].Path + ".journal");
    }
    void IEditCommandParticipant.Complete(ParticipantMemento memento, bool forward)
    {
        var (_, installed) = States(memento, forward, true);
        transaction!.Complete();
        assets?.Dispose(); assets = null;
        transaction = null;
        observed[installed[2].Path] = installed[1].Hash;
        linked[installed[2].Path] = publishingMembers!;
        publishingMembers = null;
        clock.Advance();
    }
    void IEditCommandParticipant.Compensate(ParticipantMemento memento, bool forward)
    {
        try
        {
            var images = AssetDiskTransaction.Decode(memento.Before, true);
            transaction?.Compensate(memento, forward, images[0].Path + ".journal");
        }
        finally { publishingMembers = null; transaction?.Dispose(); transaction = null; assets?.Dispose(); assets = null; }
    }

    // Only the explicit editor open path calls this. An interrupted rename can leave the
    // startup scene temporarily absent, so it must run before the scene reader.
    public static bool RecoverPending(string projectFile, Func<PrefabPolicy> createPolicy)
    {
        var full = Path.GetFullPath(projectFile);
        var paths = new AssetProjectPaths(Path.GetDirectoryName(full)!);
        if (paths.Sources.Name != "Assets" || !Directory.Exists(paths.Sources.DirectoryPath)) return false;
        using var parents = new AssetDirectoryLease(paths, ["assets/.probe"]);
        var journals = Directory.EnumerateFileSystemEntries(paths.Sources.DirectoryPath, "*.ncprefab.journal")
            .Take(2).ToArray();
        if (journals.Length == 0) return false;
        if (journals.Length != 1 || !full.EndsWith(".ncmaproject", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Ambiguous Prefab recovery.");
        const string projectLock = "out/asset-authoring/project.lock";
        using var locks = new AssetDirectoryLease(paths, [projectLock]);
        using var owner = WindowsAssetFile.Open(paths.ResolveCache(projectLock, true));
        using var manifest = WindowsAssetFile.OpenReadLease(full);
        var bytes = manifest.Read(65536);
        AssetDiskTransaction.RejectDuplicates(bytes);
        using var doc = JsonDocument.Parse(bytes);
        var root = doc.RootElement;
        if (root.GetProperty("schemaVersion").GetInt32() != 2 || root.GetProperty("projectId").GetGuid() == Guid.Empty)
            throw new InvalidDataException("Invalid Prefab project.");
        string journal = paths.Sources.Logical(journals[0]);
        var data = Read(paths, journal, MaxJournalBytes) ?? throw new InvalidDataException("Missing Prefab journal.");
        AssetDiskTransaction.RejectDuplicates(data);
        using var candidate = JsonDocument.Parse(data);
        var memento = candidate.RootElement.GetProperty("Memento").Deserialize<ParticipantMemento>(AssetDiskTransaction.Json)
            ?? throw new InvalidDataException("Missing Prefab memento.");
        string scene = CheckScope(memento, root.GetProperty("projectId").GetGuid(), createPolicy(), journal);
        if (!root.GetProperty("scenes").EnumerateArray().Any(e => e.GetString() == scene))
            throw new InvalidDataException("Undeclared recovery scene.");
        using var disk = new AssetDiskTransaction(new(paths.Root) { SceneTarget = scene });
        disk.Recover(journal, actual =>
        {
            if (!actual.Before.AsSpan().SequenceEqual(memento.Before) || !actual.After.AsSpan().SequenceEqual(memento.After))
                throw new InvalidDataException("Prefab recovery inputs changed.");
        });
        return true;
    }
}
