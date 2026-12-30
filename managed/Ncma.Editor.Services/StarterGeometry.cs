using System.Numerics;
using System.Text;
using Ncma.Assets;
using Ncma.Assets.Authoring;

namespace Ncma.Editor.Services;

using V3 = System.Numerics.Vector3;

// Two original CC0 meshes. Generate FBX and the starter's checked offline generation
// from the same faces. Export cold-imports the FBX and checks the complete bundle.
internal static class StarterGeometry
{
    internal static ModelMeshReference Create(Guid project, Dictionary<string, byte[]> files)
    {
        var block = Add(project, files, "Block", [new(.5f, -.5f, .5f)]);
        Lantern(project, files);
        return block;
    }

    internal static ModelMeshReference Lantern(Guid project, Dictionary<string, byte[]> files)
        => Add(project, files, "Lantern", [
            new(.3125f, -.5f, -.4375f), new(.09375f, -.4375f, .125f),
            new(.375f, .125f, .1875f), new(.3125f, .1875f, .4375f), new(.5f, .4375f, .5f)]);

    private readonly record struct Section(float Radius, float Bottom, float Top);

    private static ModelMeshReference Add(Guid project, Dictionary<string, byte[]> files, string name, Section[] sections)
    {
        string file = name.ToLowerInvariant() + ".fbx";
        var model = Model(name, sections, out var geometry);
        byte[] source = Encoding.UTF8.GetBytes(geometry.ReplaceLineEndings("\n") + "\n");
        files.Add("Assets/" + file, source);
        files.Add("Assets/" + file + ".license", Encoding.UTF8.GetBytes("Ncma Relay original " + name + " - CC0-1.0"));
        var record = new AssetRecord(1, Guid.NewGuid(), AssetKind.StaticMesh, "assets/" + file,
            Export.CookGraph.Hash(source), "ncma.ufbx", 1, new(1, 30, true), [], [], null);
        var result = ModelImportPlanner.Build(model, record, project, true);
        files.Add("Assets/" + file + ".ncmeta", AssetRecordCodec.Encode(result.Record));
        files.Add(result.Record.Generation!.RelativePath, result.DerivedBytes);
        return ModelAssetManifestCodec.ValidateBundle(result.DerivedBytes, result.Record).Meshes.Single();
    }

    private static ImportedModel Model(string name, Section[] sections, out string geometry)
    {
        var vertices = new List<ImportVertex>();
        var indices = new List<uint>();
        var positions = new List<float>();
        var polygons = new List<int>();
        foreach (var (r, low, high) in sections)
        {
            V3[] corners = [new(-r,low,-r), new(r,low,-r), new(r,low,r), new(-r,low,r),
                            new(-r,high,-r), new(r,high,-r), new(r,high,r), new(-r,high,r)];
            int offset = positions.Count / 3;
            foreach (var p in corners) positions.AddRange([p.X, p.Y, p.Z]);
            void Face(V3 normal, int a, int b, int c, int d)
            {
                uint start = (uint)vertices.Count;
                polygons.AddRange([offset + a, offset + b, offset + c, -1 - offset - d]);
                // The import kernel changes FBX bottom-left V to top-left V once.
                vertices.Add(new(corners[a], normal, Vector2.UnitY, default, Vector4.UnitX));
                vertices.Add(new(corners[b], normal, Vector2.Zero, default, Vector4.UnitX));
                vertices.Add(new(corners[c], normal, Vector2.UnitX, default, Vector4.UnitX));
                vertices.Add(new(corners[d], normal, Vector2.One, default, Vector4.UnitX));
                indices.AddRange([start, start + 1, start + 2, start + 2, start + 3, start]);
            }
            Face(new(0,-1,0), 0,1,2,3);
            Face(new(0,1,0), 7,6,5,4);
            Face(new(0,0,-1), 0,4,5,1);
            Face(new(1,0,0), 1,5,6,2);
            Face(new(0,0,1), 2,6,7,3);
            Face(new(-1,0,0), 3,7,4,0);
        }
        geometry = Fbx(name, positions, polygons);
        ImportTransform identity = new(V3.Zero, Quaternion.Identity, V3.One);
        var mesh = new ImportMesh(name, [.. vertices], [.. indices], new uint[indices.Count / 3],
            [new(1, [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1])], ["Slate"]);
        return new(7400, false, 1, 30, [mesh], [new("FBXRoot", -1, identity), new(name, 0, identity)],
            [new("BindPose", 1, [])], []);
    }

    private static string Fbx(string name, List<float> positions, List<int> polygons) => $$"""
        ; FBX 7.4.0 project file
        ; Ncma Relay - {{name}} - CC0-1.0
        FBXHeaderExtension: {
         FBXHeaderVersion: 1003
         FBXVersion: 7400
         Creator: "Ncma"
        }
        GlobalSettings: {
         Version: 1000
         Properties70: {
          P: "UpAxis", "int", "Integer", "",1
          P: "UpAxisSign", "int", "Integer", "",1
          P: "FrontAxis", "int", "Integer", "",2
          P: "FrontAxisSign", "int", "Integer", "",1
          P: "CoordAxis", "int", "Integer", "",0
          P: "CoordAxisSign", "int", "Integer", "",1
          P: "UnitScaleFactor", "double", "Number", "",100
         }
        }
        Objects: {
         Geometry: 10, "Geometry::{{name}}", "Mesh" {
          Vertices: *{{positions.Count}} { a: {{string.Join(",", positions.Select(x => x.ToString(System.Globalization.CultureInfo.InvariantCulture)))}} }
          PolygonVertexIndex: *{{polygons.Count}} { a: {{string.Join(",", polygons)}} }
          LayerElementUV: 0 {
           Version: 101
           Name: "UVMap"
           MappingInformationType: "ByPolygonVertex"
           ReferenceInformationType: "IndexToDirect"
           UV: *8 { a: 0,0,0,1,1,1,1,0 }
           UVIndex: *{{polygons.Count}} { a: {{string.Join(",", Enumerable.Range(0, polygons.Count).Select(i => i % 4))}} }
          }
          LayerElementMaterial: 0 {
           Version: 101
           Name: ""
           MappingInformationType: "AllSame"
           ReferenceInformationType: "IndexToDirect"
           Materials: *1 { a: 0 }
          }
          Layer: 0 {
           Version: 100
           LayerElement: { Type: "LayerElementUV" TypedIndex: 0 }
           LayerElement: { Type: "LayerElementMaterial" TypedIndex: 0 }
          }
         }
         Model: 11, "Model::{{name}}", "Mesh" { Version: 232 }
         Material: 12, "Material::Slate", "" { Version: 102 ShadingModel: "phong" }
        }
        Connections: {
         C: "OO",10,11
         C: "OO",11,0
         C: "OO",12,11
        }
        """;
}
