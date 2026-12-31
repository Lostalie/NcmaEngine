using System.Numerics;
using System.Text;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Characters;
using Ncma.Export;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.Services;

using V3 = System.Numerics.Vector3;

internal static class StarterProject
{
    internal const string Main = "Scenes/Main.ncmascene";
    internal const string Release = "Settings/BuildProfiles/Release.ncexport";
    internal const string View = RuntimeRenderPlan.ScenePlugin;
    internal const string Manifest = "Plugins/View/View.ncplugin";
    internal static byte[] Json(object body) =>
        JsonSerializer.SerializeToUtf8Bytes(body, new JsonSerializerOptions { WriteIndented = true });

    internal static Dictionary<string, byte[]> Create(string name, Guid projectId)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        files[Manifest] = Json(new
        {
            schemaVersion = 2, id = View, displayName = "Scene + HUD", version = "1.1.0",
            minimumHostApi = "1.0.0", platforms = new[] { "Windows" }, license = "Project",
            provides = new[] { "render.view" },
            modules = new[] { new { id = View, scope = "Runtime", buildUnit = RuntimeRenderPlan.NeutralUnit,
                nativeAbi = 1, contributions = new[] { "render.view" } } }
        });
        files[PluginProjectSnapshot.Settings] = Json(new
        {
            schemaVersion = 2, plugins = new[] { new { id = View, version = "1.1.0", manifest = Manifest, enabled = true } }
        });
        files["Scripts/Game.cs"] = Encoding.UTF8.GetBytes(Movement + "\n");
        files["Assets/edition.txt"] = Encoding.UTF8.GetBytes(name + " / Release");
        files[Release] = Json(new
        {
            schemaVersion = 2, profileId = "release", purpose = "Release", configuration = "Release",
            startupScene = Main, scenes = new[] { Main }, plugins = new[] { View },
            dynamicAssets = new[] { "Assets/edition.txt" }
        });
        files[Main] = Scene(files, projectId);
        files[name + ".ncmaproject"] = Json(new
        {
            schemaVersion = 2, projectId, name, startupScene = Main, scenes = new[] { Main },
            assetRoots = new[] { "Assets" }, scriptRoot = "Scripts", pluginSettings = PluginProjectSnapshot.Settings
        });
        return files;
    }

    private static byte[] Scene(Dictionary<string, byte[]> files, Guid project)
    {
        var doc = new SceneDocument("Main", CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module),
            CharacterComponents.RequireComposition);
        var mesh = StarterGeometry.Create(project, files);
        Guid Paint(string label, LinearColor color)
        {
            var material = MaterialDefinition.Default(Guid.NewGuid()) with { BaseColor = color };
            files.Add($"Assets/{label}.ncmaterial", MaterialCodec.Encode(material));
            return material.AssetId;
        }
        var baseCoat = Paint("Midnight", new(.008f, .019f, .045f, 1));
        var dark = Paint("Graphite", new(.045f, .083f, .155f, 1));
        var slate = Paint("Slate", new(.15f, .24f, .36f, 1));
        var mint = Paint("Mint", new(.13f, .93f, .73f, 1));
        var amber = Paint("Amber", new(1, .38f, .065f, 1));
        Guid Place(string name, V3 position, V3 scale, Quaternion? rotation = null)
        {
            var id = doc.CreateObject(name);
            doc.SetComponent(id, TransformData.Identity with { Position = position, Scale = scale,
                Rotation = rotation ?? Quaternion.Identity });
            return id;
        }
        Guid Block(string name, V3 position, V3 scale, Guid material)
        {
            var id = Place(name, position, scale);
            doc.SetComponent(id, new StaticMeshData(mesh.Mesh, mesh.Materials, true, true, uint.MaxValue));
            doc.SetComponent(id, new MaterialOverrideData(material, true, .12f, .58f));
            return id;
        }
        var player = Block("Player  ·  A / D", new(0, .45f, 0), new(.86f, .9f, .86f), mint);
        doc.SetBindings(player, [new(Guid.NewGuid(), "Game.Game", true, [])]);
        Block("Ground", new(0,-1.2f,0), new(64,.4f,64), baseCoat);
        Block("Plinth", new(0,-.8f,0), new(11.55f,.4f,3.25f), dark);
        Block("Trim", new(0,-.56f,0), new(11.96f,.08f,3.6f), mint);
        Block("Platform", new(0,-.26f,0), new(12,.52f,3.6f), dark);
        Block("Back rail", new(0,.08f,-1.55f), new(11.6f,.16f,.14f), slate);
        Block("Back light", new(0,.16f,-1.55f), new(4,.04f,.15f), mint);
        Block("Track", new(0,.005f,0), new(10.4f,.01f,1.35f), slate);
        for (int i = 0; i < 11; i++)
            Block("Mark " + i, new(i-5,.012f,1.2f), new(.07f,.024f,i % 5 == 0 ? .58f : .28f), i % 5 == 0 ? mint : slate);
        foreach (int sign in new[] { -1, 1 })
        {
            Block(sign < 0 ? "West" : "East", new(5.45f*sign,.44f,0), new(.35f,.88f,1.65f), amber);
            Block(sign < 0 ? "West light" : "East light", new(5.45f*sign,.92f,0), new(.35f,.08f,1.65f), mint);
        }
        var camera = Place("Camera", new(2.15f, 7.35f, 9.77f), V3.One, Quaternion.CreateFromYawPitchRoll(.216f, -.61f, 0));
        doc.SetComponent(camera, CameraData.Default with { Projection = CameraProjection.Orthographic, OrthographicHeight = 8.4f });
        var light = Place("Sun", new(0,5,0), V3.One, Quaternion.CreateFromYawPitchRoll(-.48f,-.9f,0));
        doc.SetComponent(light, DirectionalLightData.Default with { CastShadow = false });
        doc.ValidateAuthoring();
        return doc.CaptureBytes();
    }

    private const string Movement = """
        using Ncma;

        namespace Game;

        // A / D to move. Space saves a checkpoint in this edition of the exported game.
        public sealed class Game : Behaviour
        {
            private bool started;
            protected override void OnFixedUpdate(double seconds)
            {
                var transform = GameObject.LocalTransform;
                var input = Context.Input;
                if (!started)
                {
                    started = true;
                    if (Context.Services?.Load(0) is { Length: 4 } data)
                    {
                        float x = System.BitConverter.ToSingle(data);
                        if (float.IsFinite(x)) transform.Position.X = x;
                    }
                }
                int direction = (input.Held('D') ? 1 : 0) - (input.Held('A') ? 1 : 0);
                transform.Position.X = System.Math.Clamp(transform.Position.X + (float)(direction * 4 * seconds), -4.8f, 4.8f);
                GameObject.LocalTransform = transform;
                if (input.Pressed(32))
                    Context.Services?.Save(0, System.BitConverter.GetBytes(transform.Position.X));
            }
        }
        """;
}
