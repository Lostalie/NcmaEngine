using System.Collections.Immutable;
using Ncma.Assets;
using Ncma.Assets.Authoring;
using Ncma.Assets.Authoring.Storage;
using Ncma.Assets.Runtime;
using Ncma.Editor.Core;
using Ncma.Rendering;
using Ncma.Scene;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.Services;

public sealed record ShelfAsset(Guid Id, string Name, string Path, AssetKind Kind, string Content,
    MaterialDefinition? Material = null, string? Descriptor = null);
public sealed record AssetUse(Guid ObjectId, string Name, string Component);
public sealed record AssetThumbnail(ShelfAsset Asset, MeshUploadData? Mesh, ImmutableArray<TextureData?> Textures);

// A bounded local view of prepared static meshes and author materials, including the
// loose v2 starter materials which do not have .ncmeta records. No new asset identities.
public sealed class EditorAssetShelf
{
    public const int PageSize = 6;
    private readonly AuthoringSession project;
    private readonly EditorWorkspace workspace;
    private readonly AuthoringStamp projectStamp;
    private readonly EditorViewStamp stamp;
    private readonly ulong revision;

    public ImmutableArray<ShelfAsset> Items { get; }

    public EditorAssetShelf(AuthoringSession project, EditorWorkspace workspace)
    {
        this.project = project; this.workspace = workspace;
        projectStamp = project.Stamp; stamp = workspace.Stamp;
        var assets = workspace.Owner.Assets ?? throw new EditRejectedException("asset_project_required");
        if (assets.ProjectId != project.ProjectId) throw new EditRejectedException("asset_project_stale");
        revision = assets.Clock.Revision;
        RequireCurrent();
        var snapshot = assets.Snapshot;
        var items = new List<ShelfAsset>();
        for (int offset = 0; offset < snapshot.Catalog.Count; offset += 128)
            foreach (var root in snapshot.Catalog.List(offset, 128))
            {
                if (root.Kind != AssetKind.StaticMesh || root.Generation == null) continue;
                foreach (var part in root.Subassets.Where(s => !s.Tombstone && s.Kind == AssetKind.StaticMesh))
                {
                    if (snapshot.MetadataFiles == null || !snapshot.MetadataFiles.TryGetValue(root.AssetId, out string? descriptor))
                        throw new EditRejectedException("asset_descriptor_missing");
                    Add(new(part.AssetId, part.Name, root.SourcePath, part.Kind, root.Generation.ContentHash,
                        Descriptor: descriptor));
                }
            }

        var paths = new AssetProjectPaths(project.Root);
        long total = 0;
        foreach (string path in snapshot.Diagnostics.Where(d => d.Code == "source_orphan" &&
            d.Path.EndsWith(".ncmaterial", StringComparison.Ordinal)).Select(d => d.Path))
        {
            string file = paths.Resolve(path, true);
            using var lease = WindowsAssetFile.OpenReadLease(file);
            if ((total += lease.Length) > 16 * 1024 * 1024) throw new ArgumentException("Material library byte budget.");
            var bytes = lease.Read(AssetRecordCodec.MaxBytes);
            var material = MaterialCodec.Decode(bytes);
            Add(new(material.AssetId, Path.GetFileNameWithoutExtension(file), path, AssetKind.Material,
                Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(MaterialCodec.Encode(material))), material));
        }
        if (items.Select(i => i.Id).Distinct().Count() != items.Count) throw new ArgumentException("Duplicate preview identity.");
        Items = [.. items.OrderBy(i => i.Kind == AssetKind.Material).ThenBy(i => i.Path, StringComparer.Ordinal).ThenBy(i => i.Id)];

        void Add(ShelfAsset item)
        {
            if (items.Count >= 512) throw new ArgumentException("Asset shelf item budget.");
            items.Add(item);
        }
    }

    public bool IsCurrent => project.Stamp == projectStamp && workspace.Stamp == stamp &&
        workspace.Owner.Assets?.Clock.Revision == revision && workspace.Owner.Play == null;

    private void RequireCurrent()
    {
        if (!IsCurrent) throw new EditRejectedException("asset_preview_stale");
        project.RequireCurrent(projectStamp);
    }

    public AssetUse[] Uses(Guid id)
    {
        RequireCurrent();
        if (!Items.Any(item => item.Id == id)) throw new ArgumentException("Unknown preview identity.");
        var scene = workspace.Owner.Document.CaptureSnapshot();
        var results = new List<AssetUse>();
        foreach (var obj in scene.Objects)
        {
            foreach (var c in obj.Components)
            {
                if (c.TypeId is not (StaticMeshData.TypeId or MaterialOverrideData.TypeId)) continue;
                var source = new SceneDocumentSnapshot(1, scene.Name, [obj with { Components = [c] }]);
                if (SceneAssetPreparation.References(source).Any(reference => reference.Id.Value == id))
                    results.Add(new(obj.Id, obj.Name, c.TypeId));
            }
        }
        return results.ToArray();
    }

    public void Locate(Guid asset, Guid id)
    {
        if (!Uses(asset).Any(u => u.ObjectId == id)) throw new EditRejectedException("asset_reference_changed");
        workspace.Select(stamp, id);
    }

    public Task<ImmutableArray<AssetThumbnail>> PrepareAsync(Guid[] ids, CancellationToken cancellation)
    {
        RequireCurrent();
        if (ids.Length is < 1 or > PageSize || ids.Distinct().Count() != ids.Length)
            throw new ArgumentException("Asset preview page budget.");
        var rows = ids.Select(id => Items.Single(i => i.Id == id)).ToArray();
        string root = project.Root;
        Guid projectId = project.ProjectId;
        return Task.Run(() =>
        {
            // The catalog hash covers a complete model generation. RuntimeMeshAsset hashes
            // just its own block. Pin the reviewed descriptor through preparation.
            var pins = new List<WindowsAssetFile>();
            try
            {
                var paths = new AssetProjectPaths(root);
                foreach (var item in rows.Where(i => i.Descriptor != null).DistinctBy(i => i.Descriptor))
                {
                    cancellation.ThrowIfCancellationRequested();
                    var pin = WindowsAssetFile.OpenReadLease(paths.Resolve(item.Descriptor!, true));
                    pins.Add(pin);
                    var latest = AssetRecordCodec.Decode(pin.Read(AssetRecordCodec.MaxBytes));
                    if (latest.Generation?.ContentHash != item.Content || latest.SourcePath != item.Path)
                        throw new EditRejectedException("asset_mesh_changed");
                }
                return PreparePage();
            }
            finally { foreach (var pin in pins) pin.Dispose(); }
        }, cancellation);

        ImmutableArray<AssetThumbnail> PreparePage()
        {
            using var data = RuntimeAssetLoader.Prepare(root, projectId,
                rows.Select(i => new AssetRef(new(i.Id), i.Kind)), true, cancellation);
            using var lease = data.AcquireLease();
            var result = ImmutableArray.CreateBuilder<AssetThumbnail>(rows.Length);
            long retained = 0;
            foreach (var item in rows)
            {
                cancellation.ThrowIfCancellationRequested();
                MeshUploadData? mesh = null;
                var textures = new TextureData?[6];
                if (item.Material is { } material)
                {
                    var asset = lease.Require(item.Id, item.Kind);
                    if (asset.ContentHash != item.Content) throw new EditRejectedException("asset_material_changed");
                    var slots = material.TextureIds;
                    for (int i = 0; i < slots.Length; i++)
                        if (slots[i] != Guid.Empty)
                            textures[i] = ((RuntimeTextureAsset)lease.Require(slots[i], AssetKind.Texture)).Data;
                }
                else
                {
                    mesh = MeshUploadData.PrepareStatic(lease.RequireMesh(item.Id, item.Kind).CopyPayload(), cancellation);
                    if ((retained += mesh.UploadBytes) > 64L * 1024 * 1024)
                        throw new ArgumentException("Mesh preview memory budget.");
                }
                result.Add(new(item, mesh, [.. textures]));
            }
            return result.MoveToImmutable();
        }
    }
}
