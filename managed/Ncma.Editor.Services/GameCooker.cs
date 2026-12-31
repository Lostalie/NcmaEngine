using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ncma.Application;
using Ncma.Asset.Import;
using Ncma.Assets;
using Ncma.Assets.Authoring;
using Ncma.Assets.Runtime;
using Ncma.Editor.Services;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Ui.Rendering;

namespace Ncma.Export;

internal sealed record CookTools(ImportWorkerLaunch? Model, ImportToolFile? Image, string? SolverKey = null);
internal sealed record CookResult(int Entry, ImmutableArray<GameSceneFile> Scenes, ImmutableArray<GameResource> Resources,
    string PackageIndexHash, ImmutableArray<CookLink> Paths, ImmutableArray<CookCacheEntry> Cache);

// The scratch namespace is never the author's project. Only references from
// the approved graph enter this generation catalog, not every available asset.
internal sealed class GameCooker
{
    private readonly ExportPlan plan;
    private readonly Dictionary<string, byte[]> inputs;
    private readonly CookTools tools;
    private readonly CookGraph graph;
    internal ImmutableArray<CookAsset> SelectedAssets => graph.Assets;
    private readonly CancellationToken token;
    private readonly Guid project;

    internal GameCooker(ExportPlan plan, Dictionary<string, byte[]> capture, CookTools tools, CancellationToken token)
    {
        if (!plan.CanBuild || plan.Inputs.Length != capture.Count || plan.Inputs.Any(i =>
            !capture.TryGetValue(i.File, out var bytes) || bytes.LongLength != i.Length || CookGraph.Hash(bytes) != i.Sha256))
            throw new InvalidOperationException("cook_capture_changed");
        this.plan = plan;
        project = plan.Profile.ProjectId;
        inputs = capture;
        this.tools = tools;
        graph = new(plan, capture);
        this.token = token;
    }

    // Android ships a single bounded package. Reuse the same cold import and
    // generation closure as desktop, then validate the exact images the APK will open.
    internal byte[] CookScenePackage(string scratch, string cacheDirectory, IEnumerable<RuntimeSceneSnapshot> scenes)
    {
        token.ThrowIfCancellationRequested();
        var cache = new CookCache(cacheDirectory);
        using (var work = new CookFiles(scratch, 1024L * 1024 * 1024))
            Import(new AssetProjectPaths(scratch), work, cache);
        using var prepared = RuntimeAssetLoader.Prepare(scratch, project, graph.Requests, true, token);
        using var assets = prepared.AcquireLease();
        byte[] bytes = RuntimeAssetPackage.Encode(assets);
        using var reopened = RuntimeAssetPackage.PrepareMemory(bytes, project, CookGraph.Hash(bytes));
        using var verified = reopened.AcquireLease();
        if (verified.List().Any(a => a.Kind is AssetKind.Texture or AssetKind.Environment or AssetKind.AnimationGraph))
            throw new InvalidDataException("android_scene_unavailable_asset");
        if (verified.List().OfType<RuntimeMaterialAsset>().Any(m => m.Definition.Mode!=MaterialMode.Opaque))
            throw new InvalidDataException("android_scene_material_mode");
        foreach (var scene in scenes)
        {
            token.ThrowIfCancellationRequested();
            using var presentation = SceneAssetPreparation.FromLease(scene, verified);
        }
        return bytes;
    }

    internal CookResult Run(string scratch, string cacheDirectory, string destination, ComponentRegistry components,
        Action<RuntimeSceneSnapshot> validateScripts)
    {
        ArgumentNullException.ThrowIfNull(validateScripts);
        token.ThrowIfCancellationRequested();
        var cache = new CookCache(cacheDirectory);
        var profile = plan.Profile;
        using var output = new CookFiles(destination, GamePayload.MaxTotal);
        var paths = new AssetProjectPaths(scratch);
        using (var work = new CookFiles(scratch, 1024L * 1024 * 1024))
            Import(paths, work, cache);
        var scenes = ImmutableArray.CreateBuilder<GameSceneFile>();
        var resources = ImmutableArray.CreateBuilder<GameResource>();
        using var prepared = RuntimeAssetLoader.Prepare(scratch, project, graph.Requests, true, token);
        using var assets = prepared.AcquireLease();
        foreach (string path in profile.Scenes.Value)
        {
            token.ThrowIfCancellationRequested();
            var document = new SceneDocument(components: components);
            document.RestoreBytes(inputs[path]);
            ApplyQuality(document);
            var image = document.BakeRuntime(document.Revision).Image;
            byte[] data = image.CopyBytes();
            var result = RuntimeSceneImage.Read(data, image.ContentHash, components).CopySnapshot();
            validateScripts(result);
            using var presentation = SceneAssetPreparation.FromLease(result, assets);
            string file = $"scenes/scene-{scenes.Count:D3}.ncruntime";
            scenes.Add(new(file, image.ContentHash, image.ObjectCount));
            output.Put(file, data);
        }
        CookOverlays(assets, output, resources, cache);
        CookMedia(output, resources);
        var packages = RuntimePackageSet.Encode(assets);
        foreach (var package in packages) { token.ThrowIfCancellationRequested(); output.Put(package.Name, package.Bytes); }
        string indexHash = CookGraph.Hash(packages[^1].Bytes);
        using var reopened = RuntimePackageSet.Prepare(destination, project, graph.Requests, indexHash, token);
        using var verified = reopened.AcquireLease();
        if (!assets.List().Select(a => (a.Id, a.Kind)).SequenceEqual(verified.List().Select(a => (a.Id, a.Kind))))
            throw new InvalidDataException("cook_reopen_set");
        return new(profile.Scenes.Value.IndexOf(profile.StartupScene.Value), scenes.ToImmutable(),
            resources.ToImmutable(), indexHash, graph.Trace, cache.Entries);
    }

    private void ApplyQuality(SceneDocument document)
    {
        var snapshot = document.CaptureSnapshot();
        if (!Ncma.Rendering.Scene.ScenePostProcessPreflight.HasGeometry(snapshot)) return;
        var current = SceneShadowState.Read(snapshot)?.Quality ?? SceneShadowQuality.Medium;
        var maximum = Enum.Parse<SceneShadowQuality>(plan.Profile.Quality.Value);
        if (current <= maximum) return;
        var owner = snapshot.Objects.SingleOrDefault(o => o.Components.Any(c => c.TypeId == SceneShadowData.TypeId))
            ?? snapshot.Objects.First(o => o.Components.Any(c => c.TypeId is StaticMeshData.TypeId or SkinnedMeshData.TypeId));
        document.SetComponent(owner.Id, new SceneShadowData(1, maximum));
    }

    private void Import(AssetProjectPaths paths, CookFiles work, CookCache cache)
    {
        using var store = new DerivedGenerationStore(paths, project);
        var stagedSources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var selected = graph.Assets;
        var dependencies = graph.Trace.ToLookup(x => x.Consumer, x => x.Dependency, StringComparer.Ordinal);
        foreach (var asset in selected)
        {
            token.ThrowIfCancellationRequested();
            string file = asset.File;
            if (graph.Records.TryGetValue(file, out var record))
            {
                string source = CookGraph.Source(file, record);
                if (stagedSources.TryGetValue(record.SourcePath, out var hash) && hash != record.SourceHash)
                    throw new InvalidDataException("cook_namespace_collision");
                if (stagedSources.TryAdd(record.SourcePath, record.SourceHash))
                    work.Put(record.SourcePath, inputs[source]);
                var generation = record.Generation!;
                bool model = record.Kind is AssetKind.Character or AssetKind.StaticMesh;
                var tool = model ? tools.Model?.WorkerHash : tools.Image?.Hash;
                if (tool is null) throw new InvalidDataException("cook_tool_unavailable:" + record.Importer);
                var reachable = new SortedSet<string>(StringComparer.Ordinal);
                void Collect(string path)
                {
                    foreach (string dep in dependencies[path])
                        if (reachable.Add(dep)) Collect(dep);
                }
                Collect(file);
                var key = new
                {
                    version = 2, project, tools.SolverKey, Recipe = plan.TargetRecipe, plan.Profile.Rid, plan.Profile.Renderer, plan.Profile.Quality.Value,
                    asset.Hash, record.Settings, tool, kernel = model ? tools.Model!.KernelHash : null,
                    dependencies = reachable.Select(d => new { file = d, hash = CookGraph.Hash(inputs[d]) }).ToArray(),
                    toolInputs = model ? tools.Model!.Dependencies?.Select(t => t.Hash).Order(StringComparer.Ordinal).ToArray() : null
                };
                byte[] payload = cache.Get(file, key, generation.ContentHash, RuntimeAssetLoader.MaxGenerationBytes,
                    () => model ? ColdModelImport.Rebuild(paths, project, record, tools.Model!, token)
                                : Texture(record, inputs[source]), token);
                if (model) { store.Prepare(record, payload, token); store.RequirePinned(record); }
                else
                {
                    if (record.Subassets.Length != 0) throw new InvalidDataException("cook_texture_children");
                    var block = DerivedAssetCodec.Decode(payload).Single();
                    if (block.AssetId != record.AssetId || block.Kind != AssetKind.Texture)
                        throw new InvalidDataException("cook_texture_identity");
                    var texture = TextureData.Decode(block.Data);
                    if ((texture.Semantic, texture.NormalYDown) != Semantic(record))
                        throw new InvalidDataException("cook_texture_semantic");
                    work.Put(generation.RelativePath, payload);
                }
                work.Put($"assets/{record.AssetId:N}.ncmeta", inputs[file]);
            }
            else if (graph.Environments.TryGetValue(file, out var env))
            {
                byte[] data = inputs[file[..^".ncenv".Length] + ".nce"];
                var package = EnvironmentPackage.Decode(data, env.ContentHash);
                if (package.AssetId != env.AssetId || package.Generation != env.Generation)
                    throw new InvalidDataException("cook_environment_identity");
                work.Put(env.Path, data);
                work.Put($"assets/{env.AssetId:N}.ncenv", inputs[file]);
            }
            else if (asset.Kind is "Material" or "MaterialSet" or "AnimationGraph")
                work.Put($"assets/{asset.Id:N}" + Path.GetExtension(file), inputs[file]);
        }
    }

    private static (TextureSemantic, bool) Semantic(AssetRecord record) => record.Importer switch {
        "ncma.image.color" => (TextureSemantic.Color, false),
        "ncma.image.data" => (TextureSemantic.Data, false),
        "ncma.image.normal" => (TextureSemantic.Normal, false),
        "ncma.image.normal-y-down" => (TextureSemantic.Normal, true),
        _ => throw new InvalidDataException("cook_texture_importer")
    };

    private byte[] Texture(AssetRecord record, byte[] source)
    {
        var tool = tools.Image!;
        using var decoder = new ImageDecoder(tool.Path, tool.Hash);
        var (semantic, down) = Semantic(record);
        var texture = decoder.Decode(source, semantic, down, token);
        return DerivedAssetCodec.Encode([new DerivedAssetBlock(record.AssetId, AssetKind.Texture, texture.Encode())]);
    }

    private void CookOverlays(RuntimeAssetLease assets, CookFiles output, ImmutableArray<GameResource>.Builder resources, CookCache cache)
    {
        foreach (var item in graph.Assets.Where(a => a.Kind == "Ui"))
        {
            token.ThrowIfCancellationRequested();
            var doc = graph.Documents[item.Id];
            var fonts = new List<UiPackageFont>();
            var images = new List<UiPackageImage>();
            foreach (var id in doc.Elements.Select(e => e.Font).Where(id => id != Guid.Empty).Distinct().Order())
            {
                var font = graph.Fonts[id];
                fonts.Add(new(id, inputs[font.File], graph.Licenses[font.File], true));
            }
            foreach (var id in doc.Elements.Select(e => e.Image).Where(id => id != Guid.Empty).Distinct().Order())
            {
                var texture = ((RuntimeTextureAsset)assets.Require(id, AssetKind.Texture)).Data;
                if (!texture.Srgb) throw new InvalidDataException("cook_ui_image_color");
                images.Add(new(id, texture.Width, texture.Height, texture.Pixels[..checked((int)(texture.Width * texture.Height * 4))].ToArray()));
            }
            var expected = graph.Overlays.GetValueOrDefault(doc.AssetId);
            ulong generation = expected?.Generation ?? 1;
            byte[] Encode() => RuntimeUiPackage.Encode(project, generation, doc, fonts, images);
            // Only author-selected generations have an independent expected hash.
            // Dynamic roots without one are always encoded afresh.
            var bytes = expected == null ? Encode() : cache.Get(item.File, new
            {
                kind = "ui-v2", project, tools.SolverKey, generation, item.Id, item.Hash, targetHash = expected.Hash, Recipe = plan.TargetRecipe,
                plan.Profile.Rid, plan.Profile.Renderer, quality = plan.Profile.Quality.Value,
                fonts = fonts.Select(f => new { f.Id, data = CookGraph.Hash(f.Bytes),
                    notice = CookGraph.Hash(Encoding.UTF8.GetBytes(f.License)), f.Redistributable }).ToArray(),
                images = images.Select(i => new { i.Id, i.Width, i.Height, rgba = CookGraph.Hash(i.Rgba) }).ToArray()
            }, expected.Hash, RuntimeUiPackage.MaxBytes, Encode, token);
            string hash = CookGraph.Hash(bytes);
            var target = UiPackageGenerationStore.Reference(project, doc.AssetId, generation, hash);
            if (expected is not null && target != expected) throw new InvalidDataException("cook_ui_selection_changed");
            output.Put(target.Path, bytes);
            resources.Add(new(doc.AssetId.ToString("D"), "Ui", target.Path, hash));
        }
    }

    private void CookMedia(CookFiles output, ImmutableArray<GameResource>.Builder resources)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int audioBytes = 0;
        foreach (var item in graph.Assets.Where(a => a.Kind is "Text" or "Audio" or "Icon" or "Font"))
        {
            token.ThrowIfCancellationRequested();
            string input = item.Kind == "Font" ? graph.Fonts[item.Id].File : item.File;
            if (item.Kind == "Font" && !plan.Profile.DynamicAssets.Value.Contains(input) &&
                !plan.Profile.DynamicAssets.Value.Contains(item.File)) continue;
            var data = inputs[input];
            if (item.Kind == "Audio")
            {
                if ((audioBytes = checked(audioBytes + data.Length)) > GameWave.MaxTotal)
                    throw new InvalidDataException("cook_cue_budget");
                _ = GameWave.Decode(data);
            }
            string name = item.Kind == "Font" ? item.Id.ToString("D") : Path.GetFileNameWithoutExtension(input);
            if (!names.Add(name)) throw new InvalidDataException("cook_dynamic_key_collision");
            string path = $"assets/media-{resources.Count:D4}" + Path.GetExtension(input);
            output.Put(path, data);
            resources.Add(new(name, item.Kind, path, CookGraph.Hash(data)));
        }
        foreach (var pair in graph.Licenses)
            output.Put("licenses/" + CookGraph.Hash(Encoding.UTF8.GetBytes(pair.Key)) + ".txt", Encoding.UTF8.GetBytes(pair.Value));
        foreach (var p in plan.Plugins)
            output.Put($"licenses/plugin-{p.Id}.txt", Encoding.UTF8.GetBytes(p.License));
    }
}
