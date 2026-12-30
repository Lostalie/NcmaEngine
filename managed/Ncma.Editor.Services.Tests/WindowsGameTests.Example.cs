using Ncma.Animation;
using Ncma.Asset.Import;
using V3 = System.Numerics.Vector3;
using Q = System.Numerics.Quaternion;
using System.Security.Cryptography;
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
using Ncma.Ui;
using Ncma.Ui.Rendering;

internal static partial class WindowsGameTests
{
    private const string GameCode = """
        using Ncma;

        namespace Relay;
        public sealed class Session : Behaviour
        {
            private ulong hits, previousHits;
            private bool started, observed;
            private byte launches;
            private byte level;
            protected override void OnFixedUpdate(double seconds)
            {
                var service = Context.Services ?? throw new InvalidOperationException("game_services");
                var plane = service.Physics2D;
                if (!started && (plane is not null) != EXPECT_PLANE)
                    throw new InvalidDataException("plane_selection");
                if (plane is not null)
                {
                    if (!started)
                    {
                        plane.Create([new(1, new(0,-1), new(20, .5f), false), new(2, new(0,3), new(.3f, .3f), true)]);
                        plane.SetVelocities([new(2, new(1, 0))]);
                    }
                    else if (!observed)
                    {
                        Span<GameBody2D> bodies = stackalloc GameBody2D[2];
                        if (plane.Read(bodies) != 2 || bodies[1].Id != 2 || bodies[1].Tick != 1 ||
                            bodies[1].Center.Y >= 3f || bodies[1].Center.X <= 0) throw new InvalidDataException("plane_motion");
                        observed = true;
                    }
                }
                if (!started)
                {
                    if (!service.TextAsset("channel").Span.SequenceEqual("Relay"u8))
                        throw new InvalidDataException("content_missing");
                    var history = service.Load(0);
                    level = service.Load(1) switch
                    {
                        null => 0,
                        [var value] when value <= 100 => value,
                        _ => throw new InvalidDataException("checkpoint_level")
                    };
                    previousHits = service.Load(2) switch
                    {
                        null => 0,
                        { Length: 8 } saved => BitConverter.ToUInt64(saved),
                        _ => throw new InvalidDataException("checkpoint_hits")
                    };
                    launches = (byte)((history?[0] ?? 0) + 1);
                    service.Save(0, [launches]);
                    service.PlayCue("tap");
                    hits = service.LandedHits;
                    started = true;
                }
                for (int i = 0; i < Context.UiInput.Count; ++i)
                {
                    if (Context.UiInput[i].Kind == GameplayUiActionKind.ValueChanged)
                        level = (byte)Math.Clamp(Context.UiInput[i].Value * 100, 0, 100);
                    if (Context.UiInput[i].Kind != GameplayUiActionKind.Activate) continue;
                    service.Save(1, [level]);
                    service.PlayCue("tap");
                }
            }

            protected override void OnUpdate(double seconds)
            {
                var service = Context.Services!;
                ulong current = service.LandedHits;
                if (hits == current) return;
                hits = current;
                service.PlayCue("impact", CuePriority.Critical);
                service.Save(2, BitConverter.GetBytes(checked(previousHits + hits)));
            }
        }
        """;

    // Two dry one-shots. A short noise transient excites two decaying resonances.
    // No runtime generator, device access or external media in the project.
    internal static byte[] Cue(bool impact)
    {
        const int rate = 24000;
        int samples = impact ? 4400 : 2100;
        using var file = new MemoryStream();
        using var writer = new BinaryWriter(file);
        writer.Write("RIFF"u8);
        writer.Write(36 + samples * 2);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((ushort)1);
        writer.Write((ushort)1);
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write((ushort)2);
        writer.Write((ushort)16);
        writer.Write("data"u8);
        writer.Write(samples * 2);
        uint seed = 179;
        for (int i = 0; i < samples; ++i)
        {
            seed = unchecked(1664525 * seed + 1013904223);
            double t = (double)i / rate, wave = t * Math.Tau * (impact ? 146 : 790);
            double strike = (seed / (double)uint.MaxValue - .5) * Math.Exp(-500 * t);
            double ring = (.6 * Math.Sin(wave) + .21 * Math.Sin(wave * 2.31)) * Math.Exp((impact ? -34 : -70) * t);
            writer.Write((short)(9000 * (ring + strike) * Math.Min(1, (samples - 1 - i) / 80d)));
        }
        return file.ToArray();
    }

    private sealed partial class Example
    {
        internal readonly Guid ProjectId;
        internal readonly string Base;
        internal string Project => Path.Combine(Base, "Source", "Relay.ncmaproject");
        internal string Target => Path.Combine(Base, "游戏 Relay");
        internal bool Flat { get; }
        internal bool Box { get; }
        internal Example(string repository, string output, string kit, bool flat, bool box, bool levels = false,
            Guid? legacyProject = null)
        {
            ProjectId = legacyProject ?? Guid.NewGuid();
            Legacy = legacyProject.HasValue;
            if (Legacy && (!flat || !levels)) throw new ArgumentException("legacy fixture");
            Flat = flat;
            Box = box;
            Base = Path.Combine(output, Guid.NewGuid().ToString("N"));
            if (Directory.Exists(Base)) throw new IOException("fixture_exists");
            void Json(string file, object body) => Write(file, JsonSerializer.SerializeToUtf8Bytes(body));
            var list = new List<object>();
            void Plugin(string slug, string id, string unit, string capability)
            {
                string manifest = $"Plugins/{slug}/{slug}.ncplugin";
                list.Add(new { id, version = "1.0.0", manifest, enabled = true });
                Json(manifest, new
                {
                    schemaVersion = 2, id, displayName = slug, version = "1.0.0", minimumHostApi = "1.0.0",
                    platforms = new[] { "Windows" }, license = "Project", provides = new[] { capability },
                    modules = new[] { new { id, scope = "Runtime", buildUnit = unit, nativeAbi = 1,
                        contributions = new[] { capability } } }
                });
            }
            Plugin("View", flat ? RuntimeRenderPlan.FlatPlugin : RuntimeRenderPlan.ScenePlugin,
                RuntimeRenderPlan.SharedUnit, "render.view");
            if (box) Plugin("Box", RuntimePhysicsPlan.Box2DPlugin, RuntimePhysicsPlan.SharedUnit, "physics.2d");
            if (!flat) Plugin("Jolt", RuntimePhysicsPlan.JoltPlugin, RuntimePhysicsPlan.SharedUnit, "physics.3d");
            Json("Settings/Plugins.json", new { schemaVersion = 2, plugins = list });
            if (levels)
            {
                CreateLevels(repository,kit);
                return;
            }
            Json("Relay.ncmaproject", new { schemaVersion = 2, projectId = ProjectId, name = "Relay", startupScene = "Main.ncmascene",
                scriptRoot = "Scripts", pluginSettings = "Settings/Plugins.json", assetRoots = new[] { "Assets" },
                physicsEnabled = !flat || box });
            string[] dynamicAssets = flat ? ["Assets/channel.txt", "Assets/tap.wav"] :
                ["Assets/channel.txt", "Assets/tap.wav", "Assets/impact.wav"];
            Json("Settings/BuildProfiles/Release.ncexport", new { schemaVersion = 2, profileId = "release", purpose = "Release",
                dynamicAssets, window = new { width = 960, height = 540, fullscreen = false } });
            Write("Scripts/Session.cs", Encoding.UTF8.GetBytes(GameCode.Replace("EXPECT_PLANE", box ? "true" : "false", StringComparison.Ordinal)));
            Write("Assets/channel.txt", "Relay"u8);
            Write("Assets/not-selected.txt", "excluded"u8);
            Write("Assets/tap.wav", Cue(false));
            Write("Assets/tap.wav.license", "Ncma Relay original confirm SFX - CC0-1.0"u8);
            if (!flat)
            {
                Write("Assets/impact.wav", Cue(true));
                Write("Assets/impact.wav.license", "Ncma Relay original impact SFX - CC0-1.0"u8);
            }

            var doc = new SceneDocument(flat ? "Relay / 2D" : "Relay / motion",
                CompositionRegistry.Build(global::Ncma.Characters.Generated.ComponentModule.Module), CharacterComponents.RequireComposition);
            var session = doc.CreateObject("Session");
            doc.SetComponent(session, TransformData.Identity);
            doc.SetBindings(session, [new(Guid.NewGuid(), "Relay.Session", true, [])]);
            doc.SetComponent(session, SceneUiData.From(Panel(repository)));
            if (!flat) Arena(repository, kit, doc);
            doc.ValidateAuthoring();
            Write("Main.ncmascene", doc.CaptureBytes());
        }

        private void Write(string relative, ReadOnlySpan<byte> bytes)
        {
            string path = Path.Combine(Path.GetDirectoryName(Project)!, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using var output = File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            output.Write(bytes);
        }

        private UiPackageReference Panel(string repository)
        {
            Guid font = Guid.NewGuid();
            string imgui = Path.Combine(repository, "engine/sdk/imgui");
            byte[] data = File.ReadAllBytes(Path.Combine(imgui, "misc/fonts/ProggyClean.ttf"));
            string terms = File.ReadAllText(Path.Combine(imgui, "LICENSE.txt"));
            int begin = terms.IndexOf("Permission is hereby granted", StringComparison.Ordinal);
            Check(begin > 0, "MIT notice missing");
            string notice = "ProggyClean.ttf - Copyright (c) 2004, 2005 Tristan Grimmer - MIT License\n" + terms[begin..].Trim();
            Write("Assets/Terminal.ttf", data);
            Write("Assets/Terminal.ttf.license", Encoding.UTF8.GetBytes(notice));
            Write("Assets/Terminal.ttf.ncfont", JsonSerializer.SerializeToUtf8Bytes(new
            {
                schemaVersion = 1, id = font, sha256 = CookGraph.Hash(data), redistributable = true
            }));
            var ui = UiDefinition.Create(Guid.NewGuid(), "Relay HUD");
            var paper = UiColor.White;
            var ink = new UiColor(.035f, .069f, .11f, .95f);
            var teal = new UiColor(.22f, .94f, .75f, 1);
            var muted = new UiColor(.62f, .76f, .83f, 1);
            var elements = new List<UiElement> { ui.Elements[0] };
            void Box(string name, int x, int y, int w, int h, UiColor fill) =>
                elements.Add(UiElement.Create(Guid.NewGuid(), name, UiKind.Rectangle, ui.Root) with
                {
                    Order = elements.Count, Layout = UiLayout.Fixed(x, y, w, h), Style = UiStyle.Default with { Fill = fill }
                });
            void Label(string name, string message, int x, int y, int w, int size, UiColor color) =>
                elements.Add(UiElement.Create(Guid.NewGuid(), name, UiKind.Text, ui.Root) with
                {
                    Order = elements.Count, Text = message, Font = font, FontSize = size, Layout = UiLayout.Fixed(x, y, w, size + 9),
                    Style = UiStyle.Default with { Foreground = color }
                });
            if (Flat)
            {
                Box("Console", 0, 0, 960, 540, ink);
                Box("Rail", 48, 65, 860, 2, muted);
                Label("Name", "RELAY     /     SIGNAL TEST", 48, 26, 460, 22, teal);
                Label("Profile", this.Box ? "BOX2D   /   DX11" : "2D   /   DX11", 684, 30, 230, 19, muted);
                Label("Message", "Channel open", 48, 105, 600, 48, paper);
                Label("Hint", "Move the fader, then save a checkpoint.", 50, 173, 720, 23, muted);
                for (int i = 0; i < 32; ++i)
                {
                    int h = 10 + (int)(94 * Math.Pow(Math.Sin(.21 * i), 2) * (.35 + .65 * Math.Abs(Math.Sin(i * 1.38))));
                    Box("Signal " + i, 52 + i * 26, 334 - h, 15, h, i < 20 ? teal : muted);
                }
                elements.Add(UiElement.Create(Guid.NewGuid(), "Channel", UiKind.Slider, ui.Root) with
                {
                    Action = "relay.level", Order = elements.Count, Layout = UiLayout.Fixed(52, 352, 820, 28),
                    Style = UiStyle.Default with { Fill = muted, Foreground = teal }
                });
            }
            else
            {
                Box("Overlay", 14, 14, 407, 79, ink);
                Box("Signal", 14, 14, 4, 79, teal);
                Label("Name", "RELAY   /   TRAINING", 30, 21, 320, 20, teal);
                Label("Controls", "WASD Move   J Strike   K Dodge", 30, 54, 377, 18, paper);
            }

            Guid checkpoint = Guid.NewGuid();
            elements.Add(UiElement.Create(checkpoint, "Checkpoint", UiKind.Button, ui.Root) with
            {
                Action = "relay.checkpoint", Order = elements.Count,
                Layout = UiLayout.Fixed(Flat ? 52 : 20, Flat ? 432 : 470, 212, 42),
                Style = UiStyle.Default with { Fill = teal, Foreground = ink, CornerRadius = 4 }
            });
            elements.Add(UiElement.Create(Guid.NewGuid(), "Caption", UiKind.Text, checkpoint) with
            {
                Order = 0, Text = "SAVE CHECKPOINT", Font = font, FontSize = 18,
                Layout = UiLayout.Fixed(46, 12, 140, 20),
                Style = UiStyle.Default with { Fill = UiColor.Transparent, Foreground = ink }
            });
            if (!Flat) Box("Keyplate", 625, 435, 260, 44, ink);
            Label("Settings", "P  Pause    M  Mute", 648, 449, 260, 18, paper);
            ui = ui with { Elements = [.. elements] };
            Write("Assets/Relay.ncmaui", UiCodec.Encode(ui));
            var reference = RuntimeUiPackage.Encode(ProjectId, 1, ui, [new(font, data, notice, true)], []);
            return UiPackageGenerationStore.Reference(ProjectId, ui.AssetId, 1, CookGraph.Hash(reference));
        }

        private void Arena(string repository, string kitPath, SceneDocument doc, SceneDocument? harbor = null)
        {
            var kit = WindowsGameSdk.Open(kitPath, Path.GetDirectoryName(Project)!, Target);
            const string kernelFile = "import/NcmaImportKernel.dll";
            (ImportedModel Source, ModelAssetManifest Model) Import(string file, bool onlyStatic)
            {
                using var kernel = new ImportKernel(Path.GetFullPath(Path.Combine(kit.Root, kernelFile)), CookGraph.Hash(kit.Files[kernelFile]));
                string path = Path.GetFullPath(Path.Combine(repository, "tests/assets/m9", file));
                byte[] bytes = File.ReadAllBytes(path);
                var imported = kernel.LoadAndCopy(path, 30, staticOnly: onlyStatic);
                var record = new AssetRecord(1, Guid.NewGuid(), onlyStatic ? AssetKind.StaticMesh : AssetKind.Character,
                    "assets/" + file, CookGraph.Hash(bytes), "ncma.ufbx", 1, new(1, 30, true), [], [], null);
                var generation = ModelImportPlanner.Build(imported, record, ProjectId, onlyStatic);
                Write("Assets/" + file, bytes);
                Write("Assets/" + file + ".license", "Ncma Relay original geometry and movement - CC0-1.0"u8);
                Write("Assets/" + file + ".ncmeta", AssetRecordCodec.Encode(generation.Record));
                if (WithLevels) Write(generation.Record.Generation!.RelativePath, generation.DerivedBytes);
                // Ordinary shipping fixtures never provide an editor cache.
                return (imported, ModelAssetManifestCodec.ValidateBundle(generation.DerivedBytes, generation.Record));
            }
            var (raw, rig) = Import("relay.fbx", false);
            var (_, block) = Import("block.fbx", true);
            int root = VerifyRig(repository, raw);
            Guid Clip(string name) => rig.Clips[Array.FindIndex(raw.Clips, clip => clip.Name == name)];
            Guid skeleton = rig.Skeleton!.Value;

            Guid Material(string name, LinearColor tint)
            {
                var def = MaterialDefinition.Default(Guid.NewGuid()) with { BaseColor = tint };
                Write("Assets/" + name + ".ncmaterial", MaterialCodec.Encode(def));
                return def.AssetId;
            }
            var blue = Material("Ceramic", new(.06f, .58f, .72f, 1));
            var floor = Material("Slate", WithLevels ? new(.053f,.089f,.138f,1) : new(.18f, .25f, .36f, 1));
            var orange = Material("Target", WithLevels ? new(.93f,.093f,.042f,1) : new(.95f, .23f, .045f, 1));
            Guid Place(string label, V3 xyz, V3? scale = null, Q? rotation = null)
            {
                var id = doc.CreateObject(label);
                doc.SetComponent(id, TransformData.Identity with { Position = xyz, Scale = scale ?? V3.One,
                    Rotation = rotation ?? Q.Identity });
                return id;
            }
            void Block(string name, V3 center, V3 size, Guid material)
            {
                var obj = Place(name, center, size);
                doc.SetComponent(obj, new StaticMeshData(block.Meshes[0].Mesh, block.Meshes[0].Materials, true, true, uint.MaxValue));
                doc.SetComponent(obj, new MaterialOverrideData(material, true, .16f, .62f));
            }
            var hero = Place("Relay", new(0, .05f, WithLevels ? 3.5f : 0));
            Hero = hero;
            if (WithLevels)
            {
                doc.SetBindings(hero,[new(Guid.NewGuid(),"Relay.Session",true,[])]);
                Block("West hazard",new(-2,.012f,0),new(.115f,.02f,10),orange);
                Block("East hazard",new(2,.012f,0),new(.115f,.02f,10),orange);
                for (int i=0;i<5;i++) Block($"Guide {i}",new(0,.007f,.44f+i*.66f),new(.08f,.009f,.39f),blue);
            }
            var skin = new SkinnedMeshData(rig.Root, rig.Meshes[0].Mesh, skeleton, rig.Meshes[0].Materials, true, true, uint.MaxValue);
            doc.SetComponent(hero, skin);
            doc.SetComponent(hero, new MaterialOverrideData(blue, true, .48f, .32f));
            doc.SetComponent(hero, CharacterData.Default);
            doc.SetComponent(hero, new ClipPlaybackData(Clip("Idle"), true, true, 1, 0));
            doc.SetComponent(hero, new RootMotionData(root));
            doc.SetComponent(hero, new HealthData(100, 100));
            doc.SetComponent(hero, new ActionDefinitionData(Guid.NewGuid(), Clip("Idle"), Clip("Run"),
                Clip("Attack"), Clip("Dodge"), .4f, .55f, .45f, .75f, .6f, .9f, .1f, .8f, 25, 1.8f, 2, 6));
            var target = Place("Target collider", new(0, .9f, -1.42f));
            doc.SetComponent(target, new BoxColliderData(.26f, .9f, .26f, 1000, 2, false));
            Goal = target;
            doc.SetComponent(target, WithLevels ? new HealthData(25,25) : new HealthData(1000, 1000));
            Block("Training post", new(0, .9f, -1.42f), new(.52f, 1.8f, .52f), orange);
            var ground = Place("Ground collider", new(0, -.25f, 0));
            doc.SetComponent(ground, new BoxColliderData(12, .25f, 12, 1000, 1, false));
            Block("Floor", new(0, -.25f, 0), new(24, .5f, 24), floor);
            for (int i = -4; i <= 4; i++)
                Block("Marker " + (i + 4), new(i * 1.25f, .005f, -3), new(.75f, .01f, .085f), blue);
            // Keep the target silhouette distinct from the back wall and
            // give the follow camera fixed distance and lateral movement cues.
            var graphite = Material("Graphite", new(.034f, .062f, .10f, 1));
            Block("Rear baffle", new(0, 2.6f, -8), new(24, 5.2f, .35f), graphite);
            Block("West baffle", new(-10, 2.6f, 0), new(.35f, 5.2f, 16), graphite);
            Block("Datum", new(0, .17f, -7.79f), new(24, .12f, .08f), blue);
            for (int i = -4; i <= 4; ++i)
            {
                Block("Bay " + (i + 4), new(2.5f * i, 1.5f, -7.72f), new(.16f, 3, .34f), floor);
                Block("Beacon " + (i + 4), new(2.5f * i, 3, -7.72f), new(.16f, .55f, .34f), blue);
            }
            for (int side = -1; side <= 1; side += 2)
                Block(side < 0 ? "Left lane" : "Right lane", new(1.7f * side, .004f, .5f), new(.055f, .008f, 6.8f), blue);
            var offset = WithLevels ? new V3(1.35f,2.85f,4.9f) : new V3(1.4f,2.5f,3.8f);
            var camera = Place("Follow camera",offset);
            Camera = camera;
            doc.SetComponent(camera, CameraData.Default);
            doc.SetComponent(camera, new FollowCameraData(hero, offset.X,offset.Y,offset.Z, WithLevels ? 1.16f : .95f));
            var sun = Place("Sun", new(0, 4, 0), rotation: Q.CreateFromYawPitchRoll(-.48f, -.9f, 0));
            doc.SetComponent(sun, DirectionalLightData.Default);
            doc.SetComponent(sun, new SceneShadowData(1, SceneShadowQuality.High));

            if (harbor != null)
            {
                Quay(harbor,doc,block.Meshes[0].Mesh,block.Meshes[0].Materials,floor,graphite,blue,orange,Material);
                return;
            }
            var clip = AnimationGraphNode.Create(Guid.NewGuid(), "Idle", AnimationNodeKind.Clip) with
                { ClipId = Clip("Idle"), Loop = true, Speed = 1 };
            var pose = AnimationGraphNode.Create(Guid.NewGuid(), "Pose", AnimationNodeKind.Output);
            var graph = new AnimationGraphDefinition(AnimationGraphCodec.CurrentVersion, Guid.NewGuid(), "Watch", skeleton,
                Guid.Empty, [], [clip, pose], [new(Guid.NewGuid(), clip.Id, "pose", pose.Id, "pose")], [], []);
            Write("Assets/Watch.ncmaanim", AnimationGraphCodec.Encode(graph));
            var coach = Place("Graph actor", new(-2.3f, 0, -2.1f), rotation: Q.CreateFromAxisAngle(V3.UnitY, -2.35f));
            doc.SetComponent(coach, skin);
            doc.SetComponent(coach, new AnimatorData(graph.AssetId, skeleton));
        }

        private static int VerifyRig(string repository, ImportedModel raw)
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(repository, "tests/assets/m9/relay.manifest.json")));
            var contract = doc.RootElement;
            var limits = contract.GetProperty("budget");
            var mesh = raw.Meshes.Single();
            Check(mesh.Indices.Length / 3 <= limits.GetProperty("runtimeTriangles").GetInt32() &&
                raw.Bones.Length <= limits.GetProperty("bones").GetInt32() && mesh.Materials.Length == 1 &&
                mesh.Vertices.All(v => v.Weights == System.Numerics.Vector4.UnitX), "rig budget or skin weights");
            foreach (var socket in contract.GetProperty("rig").GetProperty("sockets").EnumerateArray())
                Check(raw.Bones.Count(b => b.Name == socket.GetProperty("name").GetString()) == 1, "bone: " + socket);
            int root = Array.FindIndex(raw.Bones, b => b.Name == "Root");
            Check(root > 0 && raw.Bones[root].Parent == 0 && raw.Bones[0].Name == "FBXRoot", "armature hierarchy");

            foreach (var action in contract.GetProperty("actions").EnumerateArray())
            {
                string take = action.GetProperty("take").GetString()!;
                var clip = raw.Clips.Single(c => c.Name == take);
                Check(Math.Abs(clip.Duration - action.GetProperty("durationSeconds").GetDouble()) < 1e-6 &&
                    clip.Tracks.Length == raw.Bones.Length, "clip contract: " + take);
                var motion = new RootMotionTrack(new(raw.Bones), new(raw.Bones.Length, clip), root);
                V3 delta = motion.Extract(new(0, clip.Duration), false).Translation;
                V3 expected = take switch { "Attack" => new(0, 0, -.48f), "Dodge" => new(1.15f, 0, 0), _ => V3.Zero };
                Check(V3.DistanceSquared(delta, expected) < .00001f, $"root delta: {take} {delta}");
                if (take != "Attack") continue;
                int joint = Array.FindIndex(raw.Bones, b => b.Name == "RightElbow");
                foreach (var frame in clip.Tracks.Single(t => t.Bone == joint).Keys)
                {
                    double flex = 360 * Math.Acos(Math.Clamp(Math.Abs(frame.Value.Rotation.W), 0, 1)) / Math.PI;
                    Check(flex is >= 20 and <= 140, $"forearm at {frame.Time}");
                }
            }
            return root;
        }
    }
}
