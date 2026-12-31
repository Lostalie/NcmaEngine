using System.Numerics;
using System.Runtime.InteropServices;
using Ncma.Assets;
using Ncma.Assets.Runtime;
using Ncma.Characters;
using Ncma.Gameplay;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene;
using Ncma.Scene.Rendering;

namespace Ncma.Mobile;
using Vector3 = System.Numerics.Vector3;

[StructLayout(LayoutKind.Sequential)]
internal readonly record struct SceneView(Matrix4x4 Camera, Matrix4x4 Sun, Vector4 Eye, Vector4 Direction, Vector4 Light);
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct SceneDraw(Matrix4x4 Model, Matrix4x4 Normal, Vector4 Base, Vector4 Emissive, uint Mesh, uint Flags);
internal sealed record SceneMesh(byte[] Vertices, uint[] Indices, int Bindings);

// One writer, one consumer. Copy only the latest committed packet while locked.
// Uploads, swapchain waits, Jolt and animation work never run inside the lock.
internal sealed class SceneFrame
{
    internal SceneMesh[] Meshes = [];
    internal SceneView View;
    internal readonly SceneDraw[] Draws = new SceneDraw[1024];
    internal readonly GpuSkinPalette[] Bones = new GpuSkinPalette[1024];
    internal int DrawCount, BoneCount;
    internal int? PlayGeneration;
    internal ulong Sequence;
    internal void CopyFrom(SceneFrame source)
    {
        Meshes=source.Meshes;
        View=source.View;
        DrawCount=source.DrawCount;
        BoneCount=source.BoneCount;
        PlayGeneration=source.PlayGeneration;
        source.Draws.AsSpan(0,DrawCount).CopyTo(Draws);
        source.Bones.AsSpan(0,BoneCount).CopyTo(Bones);
        Sequence=source.Sequence;
    }
}

internal sealed class SceneStream
{
    private readonly SceneFrame latest=new();
    internal void Publish(SceneFrame source)
    {
        lock (latest)
        {
            source.Sequence=latest.Sequence+1;
            latest.CopyFrom(source);
        }
    }
    internal bool Read(SceneFrame frame)
    {
        lock (latest)
        {
            if (latest.Sequence==frame.Sequence) return false;
            frame.CopyFrom(latest);
            return true;
        }
    }
}

internal sealed class ScenePresentation
{
    private readonly PlaySession session;
    private readonly RenderSceneExtractor extractor;
    private readonly PreparedSceneAssets metadata;
    private readonly SceneAnimationSession? animation;
    private readonly Dictionary<Guid,uint> slots=[];
    private readonly Dictionary<Guid,MaterialDefinition> materials=[];
    private readonly Guid camera;
    private readonly bool shadows;
    private readonly SceneFrame frame=new();
    private Vector3 position;
    internal string Status => FormattableString.Invariant(
        $"pos={position.X:F2},{position.Y:F2},{position.Z:F2} draws={frame.DrawCount} bones={frame.BoneCount} pose={animation?.Costs.PoseGeneration ?? 0}");

    internal ScenePresentation(PlaySession play,PreparedSceneAssetLease lease,RuntimeSceneSnapshot scene,SceneAnimationSession? animation)
    {
        session=play;
        metadata=lease.Metadata;
        extractor=new(play.Scene.World);
        camera=scene.Objects.Single(o=>o.Components.Any(c=>c.TypeId==CameraData.TypeId)).Id;
        shadows=SceneShadowState.Read(scene)?.Quality!=SceneShadowQuality.Off;
        var meshes=new List<SceneMesh>();
        var world=play.Scene.World;
        foreach (var obj in scene.Objects)
        {
            var entity=world.FindEntity(obj.Id);
            bool skin=world.Has<SkinnedMeshData>(entity);
            if (!skin && !world.Has<StaticMeshData>(entity)) continue;
            Guid id=skin ? world.Get<SkinnedMeshData>(entity).MeshId : world.Get<StaticMeshData>(entity).MeshId;
            if (!slots.TryAdd(id,(uint)meshes.Count)) continue;
            var mesh=lease.Assets.RequireMesh(id,skin ? AssetKind.SkinnedMesh : AssetKind.StaticMesh).CopyPayload();
            if (skin)
            {
                var upload=SkinUploadData.Prepare(mesh);
                meshes.Add(new(upload.Vertices.ToArray(),upload.Indices.ToArray(),upload.BindingCount));
            }
            else
            {
                var upload=MeshUploadData.PrepareStatic(mesh);
                meshes.Add(new(upload.Vertices.ToArray(),upload.Indices.ToArray(),0));
            }
        }
        frame.Meshes=meshes.ToArray();
        if (frame.Meshes.Any(m=>m.Bindings>0))
            this.animation=animation ?? throw new InvalidDataException("android_missing_animation");
        foreach (var m in lease.Assets.List().OfType<RuntimeMaterialAsset>()) materials.Add(m.Id,m.Definition);
    }

    internal void Publish(SceneStream stream,uint width,uint height,float yaw,int generation)
    {
        bool paused=session.State!=PlayState.Running;
        frame.PlayGeneration=paused ? null : generation;
        float alpha=Math.Clamp((float)session.Status.InterpolationAlpha,0,1);
        if (session.State==PlayState.Faulted) throw new InvalidOperationException("android_scene_fault");
        var follow=CharacterPlayRuntime.FollowView(session,camera,width,height,yaw,out var committed);
        var interpolated=follow.HasValue ? committed!.Objects.ToDictionary(o=>o.ObjectId,o=>o.Transform) : null;
        var scene=extractor.Extract(metadata,follow.HasValue ? Guid.Empty : camera,width,height,follow,true,interpolated);
        if (scene.Camera is not { } view || scene.PrimaryLight is not { } sun || scene.Diagnostics.Count>0)
            throw new InvalidOperationException("android_scene_extract:" + scene.Diagnostics.FirstOrDefault());
        Vector3 light=-sun.Direction;
        bool cast=shadows && sun.Data.CastShadow;
        frame.View=new(view.ViewProjection,ShadowVolume.Create(view,light,12),new(view.Position,cast ? 1 : 0),
            new(light,sun.Data.Intensity),new(sun.Data.Red,sun.Data.Green,sun.Data.Blue,1));
        frame.DrawCount=0;
        if (cast) Add(scene.ShadowCasters,2,sun.Data.LayerMask);
        Add(scene.Geometry,1,sun.Data.LayerMask);
        if (animation!=null)
        {
            animation.Evaluate(alpha,paused);
            frame.BoneCount=animation.CopyPalette(frame.Bones);
        }
        stream.Publish(frame);
    }

    private void Add(IReadOnlyList<SceneDrawItem> draws,uint flags,uint lightMask)
    {
        for(int i=0;i<draws.Count;i++)
        {
            var d=draws[i];
            if (!Matrix4x4.Invert(d.Model,out var inverse) || d.MaterialOverride is not { } over ||
                !materials.TryGetValue(over.MaterialId,out var material)) throw new InvalidDataException("android_draw_material");
            var color=material.BaseColor;
            var emission=material.Emissive;
            float rough=over.OverrideScalars ? over.Roughness : material.Roughness;
            float metal=over.OverrideScalars ? over.Metallic : material.Metallic;
            if (d.Mesh.Kind==AssetKind.SkinnedMesh) position=d.Model.Translation;
            frame.Draws[frame.DrawCount++]=new(d.Model,Matrix4x4.Transpose(inverse),
                new(color.R,color.G,color.B,rough),new(emission.R,emission.G,emission.B,metal),
                slots[d.Mesh.Id],flags|((d.LayerMask&lightMask)!=0 ? 4u : 0u));
        }
    }
}
