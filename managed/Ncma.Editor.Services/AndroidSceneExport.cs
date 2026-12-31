using System.Collections.Immutable;
using Ncma.Assets;
using Ncma.Export;
using Ncma.Scene;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.Services;

public sealed partial class GameExportWorkspace
{
    // Keep this in sync with the Android scene player. An unsupported feature must fail during review.
    private static bool AndroidSceneComponent(string type) => type is
        StaticMeshData.TypeId or SkinnedMeshData.TypeId or MaterialOverrideData.TypeId or
        "ncma.render.camera" or "ncma.render.directional_light" or "ncma.render.shadow" or
        "ncma.camera.follow" or "ncma.physics.box" or "ncma.character.capsule" or
        "ncma.action.definition" or "ncma.combat.health" or
        "ncma.animation.clip_playback" or "ncma.animation.root_motion";

    private static ImmutableArray<AndroidSceneSource> AndroidSceneSources(CookGraph graph, Dictionary<string,byte[]> inputs)
    {
        var selected=ImmutableArray.CreateBuilder<AndroidSceneSource>();
        foreach (var item in graph.Assets)
        {
            if (item.Kind is "Texture" or "Environment" or "AnimationGraph")
                throw new InvalidDataException($"android_scene_unavailable_asset:{item.File}");
            if (Path.GetExtension(item.File) is not (".fbx" or ".ncmeta" or ".ncmaterial" or ".ncmatset")) continue;
            var bytes=inputs[item.File];
            if (item.Kind=="Material" && MaterialCodec.Decode(bytes).Mode!=MaterialMode.Opaque)
                throw new InvalidDataException($"android_scene_material_mode:{item.File}");
            selected.Add(new(item.File,bytes.LongLength,item.Hash));
        }
        if (graph.Requests.Any(r=>r.ExpectedKind is AssetKind.Texture or AssetKind.Environment or AssetKind.AnimationGraph))
            throw new InvalidDataException("android_scene_unavailable_asset");
        return selected.ToImmutable();
    }

    private static void ValidateAndroidScene(RuntimeSceneSnapshot scene, string file)
    {
        var components = scene.Objects.SelectMany(o => o.Components).ToLookup(c => c.TypeId);
        if (components[CameraData.TypeId].Count()!=1 || components[DirectionalLightData.TypeId].Count()!=1)
            throw new InvalidDataException($"android_scene_view:{file}");
        var view = components[CameraData.TypeId].Single().Data;
        if (view.GetProperty("projection").GetInt32() != (int)CameraProjection.Perspective ||
            view.GetProperty("viewportX").GetSingle() != 0 || view.GetProperty("viewportY").GetSingle() != 0 ||
            view.GetProperty("viewportWidth").GetSingle() != 1 || view.GetProperty("viewportHeight").GetSingle() != 1 ||
            !components[DirectionalLightData.TypeId].Single().Data.GetProperty("isPrimary").GetBoolean() ||
            components["ncma.character.capsule"].Count() > 1 || components[SkinnedMeshData.TypeId].Count() > 1)
            throw new InvalidDataException($"android_scene_view:{file}");
        int count = 0;
        foreach (var obj in scene.Objects)
        {
            var meshes = obj.Components.Where(c => c.TypeId is StaticMeshData.TypeId or SkinnedMeshData.TypeId).ToArray();
            if (meshes.Length == 0) continue;
            if (meshes.Length != 1 || !obj.Components.Any(c => c.TypeId == MaterialOverrideData.TypeId &&
                    c.Data.GetProperty("materialId").GetGuid()!=Guid.Empty))
                throw new InvalidDataException($"android_scene_material:{file}:{obj.Id}");
            count++;
        }
        if (count is 0 or > 512) throw new InvalidDataException($"android_scene_mesh_budget:{file}");
    }
}
