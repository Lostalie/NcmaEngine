using System.Numerics;
using System.Text;
using Ncma.Assets;
using Ncma.Assets.Authoring;

namespace Ncma.Editor.Services;

using V3 = System.Numerics.Vector3;

// The original CC0 Relay unit block, distributed with the template. Keep the
// six faces here in FBX order so preview needs neither a scratch file nor a
// native importer in the editor. Export cold-imports the FBX and checks the
// complete regenerated bundle against this generation, just like any model.
internal static class StarterGeometry
{
    internal static ModelMeshReference Create(Guid project, Dictionary<string, byte[]> files)
    {
        byte[] source = Encoding.UTF8.GetBytes(Block.ReplaceLineEndings("\n") + "\n");
        files.Add("Assets/block.fbx", source);
        files.Add("Assets/block.fbx.license", "Ncma Relay original unit platform - CC0-1.0"u8.ToArray());
        var record = new AssetRecord(1, Guid.NewGuid(), AssetKind.StaticMesh, "assets/block.fbx",
            Export.CookGraph.Hash(source), "ncma.ufbx", 1, new(1, 30, true), [], [], null);
        var result = ModelImportPlanner.Build(Model(), record, project, true);
        files.Add("Assets/block.fbx.ncmeta", AssetRecordCodec.Encode(result.Record));
        files.Add(result.Record.Generation!.RelativePath, result.DerivedBytes);
        return ModelAssetManifestCodec.ValidateBundle(result.DerivedBytes, result.Record).Meshes.Single();
    }

    private static ImportedModel Model()
    {
        var vertices = new List<ImportVertex>();
        var indices = new List<uint>();
        V3[] corners = [new(-1,-1,-1), new(1,-1,-1), new(1,-1,1), new(-1,-1,1),
                        new(-1,1,-1), new(1,1,-1), new(1,1,1), new(-1,1,1)];
        void Face(V3 normal, params int[] points)
        {
            uint start = (uint)vertices.Count;
            foreach (int i in points)
                vertices.Add(new(corners[i] * .5f, normal, Vector2.UnitY, default, Vector4.UnitX));
            indices.AddRange([start, start + 1, start + 2, start + 2, start + 3, start]);
        }
        Face(new(0,-1,0), 0,1,2,3);
        Face(new(0,1,0), 7,6,5,4);
        Face(new(0,0,-1), 0,4,5,1);
        Face(new(1,0,0), 1,5,6,2);
        Face(new(0,0,1), 2,6,7,3);
        Face(new(-1,0,0), 3,7,4,0);
        ImportTransform identity = new(V3.Zero, Quaternion.Identity, V3.One);
        var mesh = new ImportMesh("Block", [.. vertices], [.. indices], new uint[12],
            [new(1, [1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1])], ["Slate"]);
        return new(7400, false, 1, 30, [mesh], [new("FBXRoot", -1, identity), new("Block", 0, identity)],
            [new("BindPose", 1, [])], []);
    }

    private const string Block = """
        ; FBX 7.4.0 project file
        ; Ncma Relay - unit platform - CC0-1.0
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
         Geometry: 10, "Geometry::Block", "Mesh" {
          Vertices: *24 { a: -0.5,-0.5,-0.5,0.5,-0.5,-0.5,0.5,-0.5,0.5,-0.5,-0.5,0.5,-0.5,0.5,-0.5,0.5,0.5,-0.5,0.5,0.5,0.5,-0.5,0.5,0.5 }
          PolygonVertexIndex: *24 { a: 0,1,2,-4,7,6,5,-5,0,4,5,-2,1,5,6,-3,2,6,7,-4,3,7,4,-1 }
          LayerElementMaterial: 0 {
           Version: 101
           Name: ""
           MappingInformationType: "AllSame"
           ReferenceInformationType: "IndexToDirect"
           Materials: *1 { a: 0 }
          }
         }
         Model: 11, "Model::Block", "Mesh" { Version: 232 }
         Material: 12, "Material::Slate", "" { Version: 102 ShadingModel: "phong" }
        }
        Connections: {
         C: "OO",10,11
         C: "OO",11,0
         C: "OO",12,11
        }
        """;
}
