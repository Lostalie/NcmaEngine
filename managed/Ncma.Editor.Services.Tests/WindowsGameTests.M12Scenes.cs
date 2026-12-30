using System.Numerics;
using System.Text;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Assets.Authoring;
using Ncma.Characters;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;

internal static partial class WindowsGameTests
{
    private sealed partial class Example
    {
        internal bool WithLevels;
        internal Guid Hero, Goal, Camera, TitleCamera, Anchor, Amber, Mint, Lantern, Warm, Cool;
        internal readonly bool Legacy;
        internal string Level => Legacy ? "relay" : Flat ? "console" : "yard";
        internal string Label => Flat ? "灯塔控制台" : "路灯守卫";
        private void CreateLevels(string repository, string kit)
        {
            WithLevels = true;
            void Json(string file,object data) => Write(file, JsonSerializer.SerializeToUtf8Bytes(data));
            const string main = "Main.ncmascene", start = "Title.ncmascene";
            string[] scenes = [main,start];
            Json("Relay.ncmaproject", new { schemaVersion = 2, projectId = ProjectId, name = Label,
                startupScene = start, scenes, scriptRoot = "Scripts", pluginSettings = "Settings/Plugins.json",
                assetRoots = new[] { "Assets" }, physicsEnabled = !Flat || Box });
            var source = File.ReadAllText(Path.Combine(repository,"tests","M12",Flat ? "Console.cs" : "Guard.cs"));
            if (Legacy) source = source.Replace("\"console\"","\"relay\"").Replace("\"amber\"","\"signal\"");
            Write("Scripts/Session.cs",Encoding.UTF8.GetBytes(source));
            Write("Assets/tap.wav",Cue(false));
            Write("Assets/tap.wav.license","Ncma Relay original confirm SFX - CC0-1.0"u8);
            if (!Flat)
            {
                Write("Assets/impact.wav",Cue(true));
                Write("Assets/impact.wav.license","Ncma Relay original impact SFX - CC0-1.0"u8);
            }
            SceneDocument Scene(string name) => new(name,
                CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module),CharacterComponents.RequireComposition);
            var title = Scene("Title");
            var play = Scene(Label);
            var ui = Menus(repository);
            Guid Place(SceneDocument scene,string label,Vector3 xyz,Vector3? size = null,Quaternion? rotation = null)
            {
                var id = scene.CreateObject(label);
                scene.SetComponent(id,TransformData.Identity with
                    { Position=xyz,Scale=size ?? Vector3.One,Rotation=rotation ?? Quaternion.Identity });
                return id;
            }
            title.SetComponent(Place(title,"Menu",Vector3.Zero),SceneUiData.From(ui));
            Anchor = Place(play,"Checkpoint - Amber",new(0,.05f,0));
            var hub = Place(play,"HUD",Vector3.Zero);
            play.SetComponent(hub,SceneUiData.From(ui));
            if (Flat)
            {
                Hero = hub;
                play.SetBindings(hub,[new(Guid.NewGuid(),"Relay.Session",true,[])]);
            }
            else
            {
                Arena(repository,kit,play,title);
                var sources = new Dictionary<string,byte[]>();
                var mesh = StarterGeometry.Lantern(ProjectId,sources);
                Lantern = mesh.Mesh;
                foreach (var pair in sources) Write(pair.Key,pair.Value);
                Guid Paint(string name,LinearColor color)
                {
                    var material = MaterialDefinition.Default(Guid.NewGuid()) with { BaseColor=color };
                    Write("Assets/" + name + ".ncmaterial",MaterialCodec.Encode(material));
                    return material.AssetId;
                }
                Warm = Paint("Amber",new(1,.38f,.065f,1));
                Cool = Paint("Mint",new(.13f,.93f,.73f,1));
                Guid Lamp(SceneDocument scene,string label,Vector3 xyz,Guid color)
                {
                    var id = Place(scene,label,xyz,new(.94f,2.7f,.94f));
                    scene.SetComponent(id,new StaticMeshData(mesh.Mesh,mesh.Materials,true,true,uint.MaxValue));
                    scene.SetComponent(id,new MaterialOverrideData(color,true,.12f,.58f));
                    return id;
                }
                Amber = Lamp(play,"Amber",YardAmber,Warm);
                Mint = Lamp(play,"Mint",YardMint,Cool);
                Lamp(title,"Amber",DockAmber,Warm);
                Lamp(title,"Mint",DockMint,Cool);
                TitleCamera = Place(title,"Station camera",new(.96f,2.56f,5.55f),
                    rotation:Quaternion.CreateFromYawPitchRoll(.37f,-.18f,0));
                title.SetComponent(TitleCamera,CameraData.Default);
                var sun = Place(title,"Sun",new(0,4,0),rotation:Quaternion.CreateFromYawPitchRoll(-.48f,-.9f,0));
                title.SetComponent(sun,DirectionalLightData.Default with { CastShadow=false });
            }
            title.ValidateAuthoring();
            play.ValidateAuthoring();
            Write(main,play.CaptureBytes());
            Write(start,title.CaptureBytes());
            string[] dynamicAssets = Flat ? ["Assets/tap.wav"] : ["Assets/tap.wav","Assets/impact.wav"];
            object[] levels = [new { id=Level,scene=main,aliases=Legacy ? Array.Empty<string>() : ["relay"], checkpoints = new[]
                { new { id=Legacy ? "signal" : "amber",objectId=Anchor,aliases=Legacy ? Array.Empty<string>() : ["signal"] } } },
                new { id="title",scene=start }];
            var window = new { width=960,height=540,fullscreen=false };
            Json("Settings/BuildProfiles/Release.ncexport",new { schemaVersion=3,profileId="release",
                purpose="Release", startupScene=start,scenes,levels,dynamicAssets,window });
            Json("Settings/BuildProfiles/LowSpec.ncexport",new { schemaVersion=3,profileId="low-spec",
                purpose="LowSpec",referenceProfile="release",quality="Low",startupScene=start,
                scenes=new[]{start,main},levels,dynamicAssets,window });
        }
    }
}
