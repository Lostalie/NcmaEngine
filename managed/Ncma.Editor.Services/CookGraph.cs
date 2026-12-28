using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ncma.Animation;
using Ncma.Assets;
using Ncma.Assets.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Ui;

namespace Ncma.Export;

public sealed record CookLink(string Consumer, string Dependency, string Reason);
public sealed record CookAsset(string File, Guid Id, string Kind, ulong Generation, string Hash);
internal sealed record CookFont(Guid Id, string File, string Hash);

// File names come exclusively from the captured, declared roots. Script strings are not references.
internal sealed class CookGraph
{
    private readonly Dictionary<Guid, (string File, string Kind)> ids = [];
    private readonly Dictionary<string, List<(Guid Id, string Kind)>> links = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> recordsBySource = new(StringComparer.Ordinal);
    private readonly HashSet<string> selected = new(StringComparer.Ordinal);
    private readonly HashSet<AssetRef> requests = [];
    private readonly List<CookLink> trace = [];
    private readonly Dictionary<string, byte[]> inputs;
    private readonly Guid projectId;
    private readonly Dictionary<string, List<string>> files = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, UiDefinition> documents = [];
    private readonly Dictionary<Guid, CookFont> fonts = [];
    private readonly Dictionary<Guid, UiPackageReference> overlays = [];
    private readonly Dictionary<string, CookAsset> types = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, AssetRecord> Records = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, EnvironmentAssetDescriptor> Environments = new(StringComparer.Ordinal);
    internal readonly SortedDictionary<string, string> Licenses = new(StringComparer.Ordinal);
    internal IReadOnlyDictionary<Guid, UiPackageReference> Overlays => overlays;
    internal IReadOnlyDictionary<Guid, UiDefinition> Documents => documents;
    internal IReadOnlyDictionary<Guid, CookFont> Fonts => fonts;
    internal ImmutableArray<CookLink> Trace => [.. trace];
    internal ImmutableArray<CookAsset> Assets => [.. selected.Order(StringComparer.Ordinal).Select(file => types[file])];
    internal AssetRef[] Requests => [.. requests.OrderBy(r => r.Id.Value).ThenBy(r => r.ExpectedKind)];
    internal bool Selected(string file) => selected.Contains(file);
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    // A font sidecar binds a local sibling and the exact redistribution notice.
    internal static CookFont ReadFont(string file, byte[] bytes)
    {
        using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 4 });
        var f = new Field(file, "$", doc.RootElement);
        f.Object("schemaVersion", "id", "sha256", "redistributable");
        f.Schema(1);
        if (!f.Need("redistributable").Boolean()) throw new InvalidDataException("cook_font_not_redistributable");
        if (!Guid.TryParseExact(f.Need("id").Text(36), "D", out Guid id) || id == Guid.Empty)
            throw new InvalidDataException("cook_font_id");
        string source = file[..^".ncfont".Length];
        if (!(source.EndsWith(".ttf", StringComparison.Ordinal) || source.EndsWith(".otf", StringComparison.Ordinal)))
            throw new InvalidDataException("cook_font_path");
        string hash = f.Need("sha256").Text(64);
        AssetRecordCodec.ValidateHash(hash);
        return new(id, source, hash);
    }

    internal CookGraph(ExportPlan plan, Dictionary<string, byte[]> inputs)
    {
        this.inputs = inputs;
        projectId = plan.Profile.ProjectId;
        var profile = plan.Profile;
        var roots = profile.AssetRoots.Value.Concat(plan.Closure.StartupOrder.SelectMany(p => p.Manifest.AssetRoots)).ToArray();
        foreach (var (file, bytes) in inputs.OrderBy(e => e.Key, StringComparer.Ordinal))
            if (roots.Any(r => file.StartsWith(r + "/", StringComparison.Ordinal))) Register(file, bytes, plan);
        foreach (var scene in profile.Scenes.Value)
        {
            var snapshot = SceneDocumentCodec.Decode(inputs[scene]);
            foreach (var asset in SceneAssetPreparation.References(snapshot))
                VisitId(scene, asset.Id.Value, asset.ExpectedKind.ToString());
            if (SceneUiState.Read(snapshot)?.Package is { } ui)
            {
                if (!overlays.TryAdd(ui.DocumentId, ui) && overlays[ui.DocumentId] != ui)
                    throw new InvalidDataException("cook_ui_generation_conflict");
                VisitId(scene, ui.DocumentId, "Ui");
            }
        }
        foreach (string file in profile.DynamicAssets.Value)
        {
            string root = recordsBySource.GetValueOrDefault(file, file);
            if (!types.TryGetValue(root, out var asset)) throw new InvalidDataException("cook_dynamic_root:" + file);
            if (asset.Id != Guid.Empty) VisitId(profile.ProfileId, asset.Id, asset.Kind);
            else Visit(profile.ProfileId, root, "dynamic");
        }
        if (profile.Icon is { } icon) Visit(profile.ProfileId, icon, "icon");
        if (requests.Count > RuntimeAssetLoader.MaxRequired) throw new InvalidDataException("cook_reference_budget");
    }

    private void Link(string file, Guid id, AssetKind kind)
    {
        if (id == Guid.Empty) return;
        links[file].Add((id, kind.ToString()));
    }

    private void Register(string file, byte[] bytes, ExportPlan plan)
    {
        var hash = Hash(bytes);
        links.Add(file, []);
        files.Add(file, []);
        void Declare(Guid id, string kind, ulong generation = 0)
        {
            if (id != Guid.Empty && !ids.TryAdd(id, (file, kind))) throw new InvalidDataException("cook_duplicate_uuid:" + id);
            types.Add(file, new(file, id, kind, generation, hash));
        }
        switch (Path.GetExtension(file))
        {
            case ".ncmeta":
                var record = AssetRecordCodec.Decode(bytes);
                Declare(record.AssetId, record.Kind.ToString(), record.Generation?.Number ?? 0);
                Records.Add(file, record);
                foreach (var child in record.Subassets.Where(s => !s.Tombstone))
                    if (!ids.TryAdd(child.AssetId, (file, child.Kind.ToString())))
                        throw new InvalidDataException("cook_duplicate_uuid:" + child.AssetId);
                foreach (var dep in record.Dependencies) Link(file, dep.AssetId, dep.ExpectedKind);
                string source = Source(file, record);
                if (!recordsBySource.TryAdd(source, file)) throw new InvalidDataException("cook_source_ambiguous");
                files[file].Add(source);
                break;
            case ".ncmaterial":
                var material = MaterialCodec.Decode(bytes);
                Declare(material.AssetId, "Material");
                foreach (var texture in material.TextureIds) Link(file, texture, AssetKind.Texture);
                break;
            case ".ncmatset":
                var set = MaterialCodec.DecodeSet(bytes);
                Declare(set.AssetId, "MaterialSet");
                foreach (var item in set.Materials) Link(file, item, AssetKind.Material);
                break;
            case ".ncmaanim":
                var graph = AnimationGraphCodec.Decode(bytes);
                Declare(graph.AssetId, "AnimationGraph");
                foreach (var dep in AnimationGraphValidation.Dependencies(graph))
                    Link(file, dep.Id, dep.IsSkeleton ? AssetKind.Skeleton : AssetKind.Clip);
                break;
            case ".ncmaui":
                var ui = UiCodec.Decode(bytes);
                Declare(ui.AssetId, "Ui");
                documents.Add(ui.AssetId, ui);
                foreach (var element in ui.Elements)
                {
                    if (element.Font != Guid.Empty) links[file].Add((element.Font, "Font"));
                    Link(file, element.Image, AssetKind.Texture);
                }
                break;
            case ".ncfont":
                var font = ReadFont(file, bytes);
                Declare(font.Id, "Font");
                files[file].Add(font.File);
                fonts.Add(font.Id, font);
                if (!recordsBySource.TryAdd(font.File, file)) throw new InvalidDataException("cook_font_ambiguous");
                break;
            case ".ncenv":
                var env = EnvironmentAssetDescriptor.Decode(bytes);
                if (env.ProjectId != plan.Profile.ProjectId) throw new InvalidDataException("cook_environment_project");
                Declare(env.AssetId, "Environment", env.Generation);
                Environments.Add(file, env);
                files[file].Add(file[..^".ncenv".Length] + ".nce");
                break;
            case ".wav": Declare(Guid.Empty, "Audio"); break;
            case ".txt": Declare(Guid.Empty, "Text"); break;
            case ".ico": Declare(Guid.Empty, "Icon"); break;
            case ".ttf" or ".otf" or ".fbx" or ".png" or ".jpg" or ".jpeg" or ".nce":
                Declare(Guid.Empty, "Source");
                break;
        }
    }

    internal static string Source(string metadata, AssetRecord record)
    {
        // The generation format uses a canonical lower-case assets/ namespace. Resolve
        // exactly within the corresponding declared project/plugin owner, never by file name.
        int folder = metadata.IndexOf("Assets/", StringComparison.Ordinal);
        if (folder != 0 && (folder < 1 || metadata[folder - 1] != '/')) throw new InvalidDataException("cook_asset_owner");
        return metadata[..folder] + "Assets/" + record.SourcePath["assets/".Length..];
    }

    private readonly HashSet<string> visiting = new(StringComparer.Ordinal);
    private void VisitId(string from, Guid id, string kind)
    {
        if (!ids.TryGetValue(id, out var entry) || entry.Kind != kind)
            throw new InvalidDataException($"cook_missing_or_wrong_kind:{from}:{kind}:{id:D}");
        if (kind is not ("Ui" or "Font")) requests.Add(new(new(id), Enum.Parse<AssetKind>(kind)));
        Visit(from, entry.File, kind + ":" + id.ToString("D"));
    }

    private void Visit(string from, string file, string reason)
    {
        if (trace.Count >= 65536 || visiting.Count >= 128) throw new InvalidDataException("cook_graph_budget");
        trace.Add(new(from, file, reason));
        if (!visiting.Add(file)) throw new InvalidDataException("cook_dependency_cycle:" + file);
        if (selected.Add(file))
        {
            if (!types.TryGetValue(file, out var item)) throw new InvalidDataException("cook_source_missing:" + file);
            if (item.Kind == "Source" && reason != "source") throw new InvalidDataException("cook_metadata_required:" + file);
            if (item.Kind is "Source" or "Audio" or "Icon")
            {
                if (!inputs.TryGetValue(file + ".license", out var notice) || notice.Length is 0 or > 16384)
                    throw new InvalidDataException("cook_license_missing:" + file);
                var license = new UTF8Encoding(false, true).GetString(notice).Trim();
                if (license.Length == 0 || license.Contains('\0')) throw new InvalidDataException("cook_license_invalid:" + file);
                Licenses.Add(file, license);
            }
            foreach (var dependency in links[file].Distinct()) VisitId(file, dependency.Id, dependency.Kind);
            foreach (var source in files[file])
            {
                Visit(file, source, "source");
                if (Records.TryGetValue(file, out var record))
                {
                    if (record.Generation is not { } generation || record.SourceHash != types[source].Hash ||
                        generation.RelativePath != $"out/assets/{projectId:N}/{record.AssetId:N}/{generation.Number}-{generation.ContentHash}.nca")
                        throw new InvalidDataException("cook_generation_or_source:" + file);
                    if (record.ImporterVersion != 1 || record.Kind switch
                        {
                            AssetKind.Character or AssetKind.StaticMesh => record.Importer != "ncma.ufbx",
                            AssetKind.Texture => record.Importer is not ("ncma.image.color" or "ncma.image.normal" or "ncma.image.normal-y-down" or "ncma.image.data"),
                            _ => true
                        }) throw new InvalidDataException("cook_missing_recipe:" + file);
                }
                if (item.Kind == "Font" && types[source].Hash != fonts[item.Id].Hash)
                    throw new InvalidDataException("cook_font_changed:" + file);
                if (item.Kind == "Environment" && types[source].Hash != Environments[file].ContentHash)
                    throw new InvalidDataException("cook_environment_changed:" + file);
            }
        }
        visiting.Remove(file);
    }
}
