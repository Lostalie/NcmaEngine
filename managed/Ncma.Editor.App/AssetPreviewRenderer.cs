using System.Collections.Immutable;
using System.Numerics;
using Ncma.Assets;
using Ncma.Editor.Services;
using Ncma.Rendering;
using V3 = System.Numerics.Vector3;

namespace Ncma.Editor.App;

// A single offscreen submission for the visible page. No runtime instance, secondary
// World or scene camera, no writes to shared material definitions.
internal sealed class AssetPreviewRenderer(RendererSession renderer) : IDisposable
{
    private static readonly Lazy<MeshUploadData> Sphere = new(CreateSphere);
    private readonly List<IDisposable> resources = [];
    private sealed record Model(GpuMesh Mesh, GpuMaterial Material, Matrix4x4 Fit, bool Sphere);
    private readonly List<Model> models = [];
    private ImmutableArray<AssetThumbnail> page;
    private GpuViewTarget? target;
    private ResourceDraw[] draws = [];
    internal GpuViewTarget Target => target ?? throw new InvalidOperationException("No active preview target.");

    internal static int Columns(int count, float aspect) => Math.Min(count, count <= 1 ? 1 : aspect >= 1.15f ? 3 : 2);

    private T Keep<T>(T value) where T : IDisposable { resources.Add(value); return value; }

    private void Upload(ImmutableArray<AssetThumbnail> items)
    {
        ClearModels();
        try
        {
            GpuMesh? sphere = null;
            foreach (var item in items)
            {
                var data = item.Mesh ?? Sphere.Value;
                var mesh = item.Mesh == null ? sphere ??= Keep(renderer.CreateStaticMesh(data)) :
                    Keep(renderer.CreateStaticMesh(data));
                var definition = item.Asset.Material ?? MaterialDefinition.Default(item.Asset.Id) with
                    { BaseColor = new(.22f,.56f,.69f,1), Metallic = .16f, Roughness = .48f };
                var textures = new GpuTexture?[6];
                for (int i = 0; i < textures.Length; i++)
                    if (item.Textures[i] is { } texture) textures[i] = Keep(renderer.CreateTexture(texture));
                var material = Keep(renderer.CreateMaterial(definition, textures, data.CanUseNormalMap));
                var size = data.Bounds.Max - data.Bounds.Min;
                float extent = Math.Max(size.X, Math.Max(size.Y,size.Z));
                float scale = item.Mesh == null ? .38f : .57f / Math.Max(extent,.0001f);
                var fit = Matrix4x4.CreateTranslation(-(data.Bounds.Min + size * .5f)) * Matrix4x4.CreateScale(scale);
                models.Add(new(mesh, material, fit, item.Mesh == null));
            }
            page = items;
            draws = new ResourceDraw[items.Length];
        }
        catch { ClearModels(); throw; }
    }

    internal GuiImageToken Submit(ulong frame, ImmutableArray<AssetThumbnail> items, uint width, uint height, float aspect, float angle)
    {
        if (items.IsDefaultOrEmpty || items.Length > EditorAssetShelf.PageSize) throw new ArgumentException("Invalid preview page.");
        if (items != page) Upload(items);
        if (target == null || width != target.Width || height != target.Height)
        {
            target?.Dispose(); target = null;
            target = renderer.CreateViewTarget(width, height);
        }
        int columns = Columns(models.Count, aspect), rows = (models.Count+columns-1)/columns;
        float unit = Math.Min(aspect/columns, 1f/rows);
        var eye = new V3(0,0,6);
        var vp = Matrix4x4.CreateLookAt(eye,V3.Zero,V3.UnitY) *
            Matrix4x4.CreateOrthographic(aspect/unit,1/unit,.01f,20f);
        for (int i = 0; i < models.Count; i++)
        {
            var model = models[i];
            float x = ((i%columns + .5f)/columns - .5f) * aspect/unit;
            float y = (.5f - (i/columns + .5f)/rows)/unit;
            var rotate = Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateRotationX(model.Sphere ? 0 : .28f);
            var transform = model.Fit * rotate * Matrix4x4.CreateTranslation(x,y,0);
            draws[i] = ResourceDraw.Create(model.Mesh,model.Material,new(0,0,model.Mesh.IndexCount),transform,vp);
        }
        renderer.SubmitResources(frame,draws,new(0,0,width,height),new(.012f,.022f,.038f,1),
            new(eye,V3.Normalize(new(-.43f,.7f,.68f)),new(3.2f,3.2f,3.2f,1),1,.24f),target);
        return target.ImageToken;
    }

    private void ClearModels()
    {
        page = default; models.Clear(); draws = [];
        while (resources.Count != 0) { resources[^1].Dispose(); resources.RemoveAt(resources.Count-1); }
    }
    public void Dispose()
    {
        target?.Dispose(); target = null;
        ClearModels();
    }

    private static MeshUploadData CreateSphere()
    {
        const int columns = 64, rows = 32;
        var vertices = new List<ImportVertex>();
        var tangents = new List<Vector4>();
        var indices = new List<uint>();
        for (int y = 0; y <= rows; y++)
        {
            float v = (float)y / rows, latitude = v * MathF.PI;
            for (int x = 0; x <= columns; x++)
            {
                float u = (float)x / columns, longitude = u * MathF.Tau;
                float sin = MathF.Sin(longitude), cos = MathF.Cos(longitude);
                var n = new V3(MathF.Sin(latitude) * cos, MathF.Cos(latitude), MathF.Sin(latitude) * sin);
                vertices.Add(new(n,n,new(u,v),default,Vector4.Zero));
                tangents.Add(new(-sin,0,cos,1));
                if (y == rows || x == columns) continue;
                uint a = (uint)(y*(columns+1)+x), b = a+columns+1;
                if (y != 0) indices.AddRange([a,a+1,b]);
                if (y != rows-1) indices.AddRange([a+1,b+1,b]);
            }
        }
        return MeshUploadData.PrepareStatic(new(false,0,[.. vertices],[.. tangents],[.. indices],
            new uint[indices.Count/3],[],1));
    }
}
