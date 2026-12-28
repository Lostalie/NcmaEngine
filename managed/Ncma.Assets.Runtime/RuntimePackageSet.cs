using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ncma.Animation;
using Item = Ncma.Assets.Runtime.RuntimeAssetPackage.Item;

namespace Ncma.Assets.Runtime;

public sealed record PackageFile(string Name, byte[] Bytes);
public sealed record PackageShard(string Name, string Sha256, int Length, int Count);
public sealed record PackageDirectory(int Version, Guid Project, PackageShard[] Shards);

// Each NCP1 remains independently closed. The directory authenticates membership
// against a supplied game seal; it does not replace any NCP1 checks or import assets.
public static class RuntimePackageSet
{
    public const string DirectoryFile = "assets/packages.index";
    public const int MaxPackages = 32, MaxEntries = 16384, MaxBytes = 512 * 1024 * 1024;
    private const int IndexLimit = 64 * 1024;
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 6 };

    private static string FileName(int ordinal) => $"assets/pack-{ordinal:D3}.ncpak";
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public static PackageFile[] Encode(RuntimeAssetLease source, int desiredCount = RuntimeAssetPackage.MaxAssets)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.IsAuthoringPreview || desiredCount is < 1 or > RuntimeAssetPackage.MaxAssets)
            throw new ArgumentException("Invalid package source/target.");
        var rows = source.List();
        var items = RuntimeAssetPackage.Items(rows, MaxEntries, MaxBytes);
        var parents = rows.ToDictionary(a => a.Id, a => a.Id);
        Guid Root(Guid id)
        {
            if (!parents.ContainsKey(id)) throw new ArgumentException("Unresolved package dependency.");
            while (id != parents[id]) { parents[id] = parents[parents[id]]; id = parents[id]; }
            return id;
        }
        void Group(Guid id, Guid dependency)
        {
            if (dependency == Guid.Empty) return;
            Guid a = Root(id), b = Root(dependency);
            if (a.CompareTo(b) < 0) parents[b] = a; else parents[a] = b;
        }
        foreach (var row in rows)
        {
            switch (row)
            {
                case RuntimeDataAsset data:
                    Group(data.Id, data.ModelId);
                    if (data.Kind is AssetKind.StaticMesh or AssetKind.Character)
                    {
                        var model = ModelAssetManifestCodec.Decode(data.CopyData());
                        foreach (var mesh in model.Meshes) { Group(data.Id, mesh.Mesh); Group(data.Id, mesh.Materials); }
                        foreach (var clip in model.Clips) Group(data.Id, clip);
                        Group(data.Id, model.Skeleton ?? Guid.Empty);
                    }
                    break;
                case RuntimeMeshAsset mesh: Group(mesh.Id, mesh.ModelId); break;
                case RuntimeMaterialAsset material:
                    foreach (var texture in material.Definition.TextureIds) Group(material.Id, texture);
                    break;
                case RuntimeMaterialSetAsset { ImportedSlotsOnly: false } set:
                    for (int i = 0; i < set.SlotCount; ++i) Group(set.Id, set.MaterialAt(i));
                    break;
                case RuntimeAnimationGraphAsset graph:
                    var definition = graph.CopyDefinition();
                    Group(graph.Id, definition.SkeletonId);
                    foreach (var clip in AnimationGraphValidation.ClipIds(definition)) Group(graph.Id, clip);
                    foreach (var marker in definition.Events) Group(graph.Id, marker.ClipId);
                    break;
            }
        }

        var packs = new List<PackageFile>();
        var shards = new List<PackageShard>();
        var current = new List<Item>();
        int total = 0, payload = 0, index = 128;
        void Flush()
        {
            if (current.Count == 0) return;
            byte[] bytes = RuntimeAssetPackage.Combine(source.ProjectId, current);
            if (packs.Count >= MaxPackages || bytes.Length > MaxBytes - total)
                throw new ArgumentException("Runtime package aggregate budget.");
            total += bytes.Length;
            string name = FileName(packs.Count);
            packs.Add(new(name, bytes));
            shards.Add(new(name, Hash(bytes), bytes.Length, current.Count));
            current.Clear();
            payload = 0; index = 128;
        }
        foreach (var group in items.GroupBy(i => Root(i.Entry.AssetId)).OrderBy(g => g.Key))
        {
            int bytes = group.Sum(i => i.Payload.Length);
            int table = group.Sum(RuntimeAssetPackage.MaxEntryBytes);
            if (current.Count + group.Count() > desiredCount || index + table > RuntimeAssetPackage.MaxIndexBytes ||
                16L + table + index + payload + bytes > RuntimeAssetPackage.MaxBytes) Flush();
            // A group is indivisible. Use the actual table for borderline groups;
            // Combine enforces the original byte, index and asset limits.
            current.AddRange(group);
            payload += bytes; index += table;
        }
        Flush();
        var directory = JsonSerializer.SerializeToUtf8Bytes(new PackageDirectory(1, source.ProjectId, [.. shards]), Json);
        if (directory.Length > IndexLimit) throw new ArgumentException("Runtime package directory budget.");
        packs.Add(new(DirectoryFile, directory));
        return packs.ToArray();
    }

    public static RuntimeAssetSnapshot Prepare(string root, Guid project, IEnumerable<AssetRef> required,
        string expectedDirectoryHash, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(required);
        if (project == Guid.Empty || expectedDirectoryHash is not { Length: 64 })
            throw new ArgumentException("Missing runtime package identity.");
        var references = required.Take(MaxEntries + 1).ToArray();
        if (references.Length > MaxEntries) throw new ArgumentException("Runtime dependency budget.");
        var pins = new List<RuntimeReadPin>();
        var assets = new Dictionary<Guid, RuntimeAsset>();
        var diagnostics = new List<RuntimeAssetDiagnostic>();
        var directory = RuntimeReadPin.Root(root);
        byte[] Pin(string file, int budget, string expected)
        {
            cancellation.ThrowIfCancellationRequested();
            var pin = new RuntimeReadPin(directory, file);
            pins.Add(pin);
            byte[] bytes = pin.Read(budget, cancellation);
            if (Hash(bytes) != expected) throw new InvalidDataException("Runtime package digest mismatch.");
            return bytes;
        }
        try
        {
            byte[] bytes = Pin(DirectoryFile, IndexLimit, expectedDirectoryHash);
            var index = JsonSerializer.Deserialize<PackageDirectory>(bytes, Json);
            if (index is not { Version: 1, Shards.Length: <= MaxPackages } || index.Project != project ||
                !bytes.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(index, Json)))
                throw new InvalidDataException("Invalid runtime package directory.");
            int total = 0, count = 0;
            for (int i = 0; i < index.Shards.Length; ++i)
            {
                var entry = index.Shards[i];
                if (entry is null || entry.Name != FileName(i) || entry.Length is < 18 or > RuntimeAssetPackage.MaxBytes ||
                    entry.Length > MaxBytes - total || entry.Count is <= 0 or > RuntimeAssetPackage.MaxAssets ||
                    entry.Count > MaxEntries - count || entry.Sha256 is not { Length: 64 })
                    throw new InvalidDataException("Invalid package directory entry.");
                total += entry.Length;
                count += entry.Count;
                var raw = Pin(entry.Name, entry.Length, entry.Sha256);
                if (raw.Length != entry.Length) throw new InvalidDataException("Runtime package size changed.");
                var decoded = RuntimeAssetPackage.Decode(raw, project);
                if (decoded.Assets.Count != entry.Count) throw new InvalidDataException("Runtime package count changed.");
                foreach (var pair in decoded.Assets)
                    if (!assets.TryAdd(pair.Key, pair.Value)) throw new InvalidDataException("Duplicate asset across packages.");
                diagnostics.AddRange(decoded.Diagnostics);
            }
            foreach (var requested in references)
                if (!assets.TryGetValue(requested.Id.Value, out var asset) || asset.Kind != requested.ExpectedKind)
                    throw new InvalidDataException("Required runtime asset missing or wrong kind.");
            cancellation.ThrowIfCancellationRequested();
            return new(new(assets, pins, diagnostics, project));
        }
        catch
        {
            foreach (var pin in pins) pin.Dispose();
            throw;
        }
    }
}
