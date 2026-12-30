using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ncma.Animation;
using Ncma.Assets;
using Ncma.Assets.Authoring;
using Ncma.Editor.Core;
using Ncma.Runtime;
using Ncma.Scene.Prefabs;
using Ncma.Export;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Ui;

namespace Ncma.Editor.Services;

public sealed record PluginScanIssue(UseKind Domain, string File, string Code);
public sealed record PluginDomainStatus(UseKind Domain, int Files, int References, bool Complete);

// Per request, never per frame. Read only declared roots, never follow junctions or load code.
internal sealed class PluginDomainScanner(AuthoringProject project, ProjectFiles files)
{
    private const int FileBudget = 4096, ReferenceBudget = 65536;
    private static readonly UseKind[] Domains = [UseKind.Script, UseKind.Animation, UseKind.Ui, UseKind.Asset];
    private readonly Dictionary<string, string?> paths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Guid, string?> owners = [];
    private readonly List<(Guid Asset, string? Owner, UseKind Kind, string File, string Field, Guid? Object)> pending = [];
    private readonly HashSet<PluginUse> uses = [];
    private readonly Dictionary<UseKind, int> counts = Domains.ToDictionary(x => x, _ => 0);
    private readonly List<PluginScanIssue> issues = [];
    private PrefabPolicy? prefabPolicy;
    private PrefabPolicy PrefabPolicy => prefabPolicy ??= RenderPrefabPolicy.Create(
        CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module));
    private int entries;
    internal ImmutableArray<PluginScanIssue> Issues => [.. issues];
    internal ImmutableArray<PluginDomainStatus> Report =>
        [.. Domains.Select(d => new PluginDomainStatus(d, counts[d], uses.Count(u => u.Kind == d), issues.All(i => i.Domain != d)))];

    internal DomainScan[] Collect()
    {
        Walk(project.ScriptRoot.Value, null, 0);
        foreach (var root in project.AssetRoots) Walk(root, null, 0);
        foreach (var choice in project.Selection.Plugins)
            foreach (var root in choice.Manifest.AssetRoots)
                Walk(root, choice.Manifest.Id, 0);

        foreach (var (file, owner) in paths.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            bool script = file.StartsWith(project.ScriptRoot.Value + "/", StringComparison.Ordinal);
            string extension = Path.GetExtension(file);
            var kind = script ? UseKind.Script : extension switch
            {
                AnimationGraphCodec.Extension => UseKind.Animation,
                ".ncmaui" => UseKind.Ui,
                _ => UseKind.Asset
            };
            counts[kind]++;
            var bytes = files.Read(file, new(file, "$", default), 8 * 1024 * 1024);
            try
            {
                if (script) Script(file, bytes);
                else Asset(file, extension, bytes, owner);
            }
            catch (EditRejectedException error) when (extension == ".ncinstances")
            {
                issues.Add(new(kind, file, error.Code));
            }
            catch (Exception error) when (error is ArgumentException or JsonException or InvalidDataException or FormatException or OverflowException)
            {
                issues.Add(new(kind, file, "invalid_content"));
            }
        }
        foreach (var file in project.Scenes)
        {
            var snapshot = project.CaptureScene(file);
            counts[UseKind.Asset]++;
            try
            {
                foreach (var obj in snapshot.Objects)
                {
                    var single = snapshot with { Objects = [obj] };
                    foreach (var asset in SceneAssetPreparation.References(single))
                        Reference(asset.Id.Value, null, UseKind.Asset, file, "scene.asset", obj.Id);
                    if (SceneUiState.Read(single) is { Enabled: true } ui)
                        Reference(ui.DocumentId, null, UseKind.Asset, file, "scene.ui", obj.Id);
                }
            }
            catch (Exception e) when (e is ArgumentException or JsonException or InvalidDataException)
            { issues.Add(new(UseKind.Asset, file, "invalid_scene_reference")); }
        }
        var missing = new HashSet<(UseKind, string)>();
        foreach (var item in pending)
        {
            if (!owners.TryGetValue(item.Asset, out string? provider))
            {
                if (missing.Add((item.Kind, item.File)))
                    issues.Add(new(item.Kind, item.File, "unresolved_asset:" + item.Asset.ToString("D")));
            }
            else if (provider is not null && provider != item.Owner)
                Add(new(provider, item.Kind, item.File, item.Field, item.Object));
        }
        return [.. Report.Select(r => new DomainScan(project, r.Domain, r.Complete, [.. uses.Where(u => u.Kind == r.Domain)]))];
    }

    private void Walk(string relative, string? owner, int depth)
    {
        var at = new Field(relative, "$", default);
        if (depth > 32) throw at.Error("scan_depth");
        string directory = files.Resolve(relative, at, true);
        foreach (var entry in new DirectoryInfo(directory).EnumerateFileSystemInfos())
        {
            if (++entries > FileBudget) throw at.Error("scan_file_budget");
            string child = relative + "/" + entry.Name;
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new ManifestException(child, "$", "path_redirected");
            if (entry is DirectoryInfo) Walk(child, owner, depth + 1);
            else if (!paths.TryAdd(child, owner) && paths[child] != owner) throw at.Error("ambiguous_asset_root");
        }
    }

    private void Add(PluginUse use)
    {
        if (uses.Count >= ReferenceBudget - project.SceneUses.Length)
            throw new InvalidOperationException("plugin_reference_budget");
        uses.Add(use);
    }

    // The default product cannot ship Roslyn. Recognize only a complete inert compilation
    // unit or a single empty behaviour with a fully qualified base. No grep-based negatives.
    private static readonly Regex Shell = new(
        @"\A\s*(?:namespace\s+[a-zA-Z_]\w*(?:\.[a-zA-Z_]\w*)*\s*;\s*)?public\s+(?:sealed\s+)?class\s+[a-zA-Z_]\w*\s*:\s*(?:global::)?(?<base>[a-zA-Z_]\w*(?:\.[a-zA-Z_]\w*)+)\s*\{\s*\}\s*\z",
        RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);

    private void Script(string file, byte[] bytes)
    {
        if (file.EndsWith(".cs", StringComparison.Ordinal))
        {
            string source = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(source)) return;
            var match = Shell.Match(source);
            if (match.Success)
            {
                string type = match.Groups["base"].Value;
                if (type == "Ncma.Behaviour") return;
                var provider = project.Selection.Plugins.SingleOrDefault(p => p.Manifest.Modules.Any(m =>
                    m.Scope == ModuleScope.Runtime && m.Behaviours.Contains(type)));
                if (provider is not null)
                {
                    Add(new(provider.Manifest.Id, UseKind.Script, file, "base:" + type));
                    return;
                }
            }
        }
        issues.Add(new(UseKind.Script, file, "semantic_scan_required"));
    }

    private void Reference(Guid asset, string? owner, UseKind kind, string file, string field, Guid? obj = null)
    {
        if (asset == Guid.Empty) return;
        if (pending.Count >= ReferenceBudget) throw new InvalidOperationException("plugin_asset_reference_budget");
        pending.Add((asset, owner, kind, file, field, obj));
    }

    private void Asset(string file, string extension, byte[] bytes, string? owner)
    {
        void Declare(Guid id)
        {
            if (!owners.TryAdd(id, owner) && owners[id] != owner)
                throw new ArgumentException("ambiguous_asset_owner");
        }

        switch (extension)
        {
            case ".ncmaui":
                var ui = UiCodec.Decode(bytes);
                Declare(ui.AssetId);
                foreach (var element in ui.Elements)
                {
                    Reference(element.Font, owner, UseKind.Ui, file, "element.font", element.Id);
                    Reference(element.Image, owner, UseKind.Ui, file, "element.image", element.Id);
                    if (element.Action.Length != 0) Capability(element.Action, "element.action", element.Id, UseKind.Ui);
                }
                break;
            case AnimationGraphCodec.Extension:
                var graph = AnimationGraphCodec.Decode(bytes);
                Declare(graph.AssetId);
                Reference(graph.SkeletonId, owner, UseKind.Animation, file, "skeletonId", graph.AssetId);
                foreach (var clip in AnimationGraphValidation.ClipIds(graph))
                    Reference(clip, owner, UseKind.Animation, file, "clip:" + clip, graph.AssetId);
                foreach (var marker in graph.Events)
                    Reference(marker.ClipId, owner, UseKind.Animation, file, "event.clip", marker.Id);
                break;
            case ".ncmeta":
                var meta = AssetRecordCodec.Decode(bytes);
                Declare(meta.AssetId);
                foreach (var sub in meta.Subassets) Declare(sub.AssetId);
                foreach (var dep in meta.Dependencies)
                    Reference(dep.AssetId, owner, UseKind.Asset, file, "dependency:" + dep.AssetId, meta.AssetId);
                Capability(meta.Importer, "importer", meta.AssetId, UseKind.Asset);
                break;

            case ".ncprefab":
                var template = PrefabDocumentCodec.Decode(bytes, PrefabPolicy);
                if (owner != null || file != "Assets/" + PrefabFiles.TemplateFileName(template.AssetId))
                    throw new ArgumentException("Invalid Prefab identity.");
                Declare(template.AssetId);
                foreach (var dep in template.Dependencies)
                    Reference(dep.AssetId, null, UseKind.Asset, file, "prefab.dependency:" + dep.Kind, template.AssetId);
                break;
            case ".ncinstances":
                // Scan author-only dependencies for plugin removal and stale scenes. Only the
                // flattened scene is a cook root, never this document or its embedded bases.
                var scene = project.Scenes.SingleOrDefault(s => s.StartsWith("Scenes/", StringComparison.Ordinal) &&
                    file == "Assets/" + PrefabFiles.InstanceFileName(s));
                if (owner != null || scene == null) throw new ArgumentException("Unknown Prefab scene.");
                var state = PrefabInstances.Decode(bytes, project.ProjectId, scene, PrefabPolicy);
                EditorPrefabLibrary.CheckInstances(state, project.CaptureScene(scene), PrefabPolicy);
                foreach (var instance in state.Instances)
                {
                    if (!paths.ContainsKey("Assets/" + PrefabFiles.TemplateFileName(instance.Base.AssetId)))
                        throw new ArgumentException("Missing Prefab template.");
                    Reference(instance.Base.AssetId, null, UseKind.Asset, file, "instance.template", instance.InstanceId);
                    foreach (var dep in instance.Base.Dependencies)
                        Reference(dep.AssetId, null, UseKind.Asset, file, "instance.base:" + dep.Kind, instance.InstanceId);
                    foreach (var field in instance.Overrides)
                        Reference(field.AssetId, null, UseKind.Asset, file, field.TypeId + field.FieldPath, instance.InstanceId);
                }
                break;
            case ".ncupak":
                // A reviewed editor UI generation can live beside the source. Only
                // the canonical project-owned file is inert. CookGraph follows the
                // .ncmaui and its dependencies, never the generated payload.
                string[] fields = Path.GetFileNameWithoutExtension(file).Split('-');
                if (owner != null || fields.Length != 5 || !Guid.TryParseExact(fields[2],"N",out var document) ||
                    !ulong.TryParse(fields[3],System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture,out var generation))
                    throw new InvalidDataException("ui_generation_identity");
                var reference = UiPackageGenerationStore.Reference(project.ProjectId,document,generation,CookGraph.Hash(bytes));
                if (file != "Assets/" + reference.Path["assets/".Length..])
                    throw new InvalidDataException("ui_generation_path");
                using (Ncma.Ui.Rendering.RuntimeUiPackage.Decode(bytes,project.ProjectId,document,generation,reference.Hash)) { }
                break;
            case ".ncmaterial":
                var material = MaterialCodec.Decode(bytes);
                Declare(material.AssetId);
                foreach (var texture in material.TextureIds)
                    Reference(texture, owner, UseKind.Asset, file, "texture:" + texture, material.AssetId);
                break;
            case ".ncmatset":
                var set = MaterialCodec.DecodeSet(bytes);
                Declare(set.AssetId);
                foreach (var id in set.Materials)
                    Reference(id, owner, UseKind.Asset, file, "material:" + id, set.AssetId);
                break;
            case ".ncfont":
                Declare(CookGraph.ReadFont(file, bytes).Id);
                break;
            case ".ncenv":
                Declare(EnvironmentAssetDescriptor.Decode(bytes).AssetId);
                break;
            case ".nce" or ".license":
            case ".png" or ".jpg" or ".jpeg" or ".ttf" or ".otf" or ".fbx" or ".txt" or ".wav" or ".ico":
                // Raw data only. Importer and UUID links belong to the .ncmeta record.
                break;
            default:
                issues.Add(new(UseKind.Asset, file, "unknown_asset_format"));
                break;
        }

        void Capability(string key, string field, Guid obj, UseKind kind)
        {
            // Only exact advertised capabilities, never marker names or free-form text.
            foreach (var plugin in project.Selection.Plugins.Where(p => p.Manifest.Provides.Contains(key)))
                if (plugin.Manifest.Id != owner &&
                    (!project.Selection.Providers.TryGetValue(key, out var pinned) || pinned == plugin.Manifest.Id))
                    Add(new(plugin.Manifest.Id, kind, file, field + ":" + key, obj));
        }
    }
}
