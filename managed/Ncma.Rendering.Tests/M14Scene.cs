using System.Numerics;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Rendering.Scene.Examples;
using Ncma.Runtime;

internal static unsafe partial class Program
{
    private static int VerifyScenePrograms(PluginModule module, PlatformWindow window, GraphicsBackend api, string path, string folder)
    {
        using var renderer = new RendererSession(module, window, 256, 256, validation:true, backend:api.Wire());
        Console.WriteLine(JsonSerializer.Serialize(renderer.Device));
        try
        {
            ulong frame = 1;
            Ncma.Application.DeploymentManifest.Validate(path);
            using var presets = EnvironmentPresetLibrary.LoadDeployment(path);
            using var files = RuntimeShaderFileSet.ForHost(path, null, null)
                ?? throw new InvalidDataException("missing deployment shaders");
            files.InstallSelection(renderer, () => true);
            renderer.PrepareDefaultUiShaders();
            var scenes = EnvironmentShaderPreparation.Prepare(renderer, files.Get(ShaderProfile.SceneEnvironment,true,true), () => true);
            using var cache = new RenderResourceCache(renderer);
            using var high = RuntimeShadowLibrary.ForHost(path, null, null);
            using var post = RuntimePostProcessLibrary.ForHost(path, null, null);
            var shadows = high.Prepare(renderer,files,()=>true);
            var programs = post.Prepare(renderer,files,()=>true);
            var bloom = programs.Program(renderer, PostProcessLibrarySelection.BloomModule);
            var bloomPackage = post.Program(PostProcessLibrarySelection.BloomModule);
            using var cook = new EnvironmentCookService(module,()=>true);
            const int ew=32, eh=16;
            float[] values = new float[ew*eh*4];
            for (int y=0;y<eh;y++) for (int x=0;x<ew;x++)
            {
                float dz=MathF.Sin(2*MathF.PI*((x+.5f)/ew-.5f))*MathF.Sin(MathF.PI*(y+.5f)/eh);
                int i=(y*ew+x)*4;
                values[i]=1.1f+.9f*dz; values[i+1]=.8f+.6f*dz; values[i+2]=.5f+.3f*dz; values[i+3]=1;
            }
            var env=cook.Cook(Guid.NewGuid(),1,HdrEnvironmentSource.Prepare(Guid.NewGuid(),ew,eh,values),new(16,8,32,1024));
            using var environment=renderer.CreateEnvironment(env,()=>true);
            var config=new EnvironmentLightingConfiguration(env.AssetId,1,env.ContentHash,.5f,.5f,true);
            using var white=renderer.CreateUiImage(1,1,[255,255,255,255]);
            var builder=new UiDisplayListBuilder(renderer);
            builder.Quad(new(Guid.NewGuid(),new(0,0,80,50),Matrix3x2.Identity,new(8,5,66,40),1,true,-1),white,new(.2f,.4f,.8f,1));
            using var ui=builder.Build();
            var evidence=new List<object>();
            int group=0;
            void Observe(SceneGpuDraw[] geometry, SceneGpuDraw[] casters, ResourceLighting lighting, Matrix4x4 lightVp,
                SceneShadowSettings _, GpuSkinRequest[] requests, GpuSkinPalette[] palettes, string label, ref ulong next)
            {
                int index=group++;
                foreach (var quality in Enum.GetValues<SceneShadowQuality>())
                {
                    var preset=SceneShadowPresets.Get(quality);
                    bool skin=requests.Length>0;
                    var variant=programs.EnvironmentTone(renderer,PostProcessLibrarySelection.AcesModule,preset.Enabled,skin);
                    var stages=preset.RequiresHighShader ? shadows.Resolve(variant.Package).Environment! : variant.Scene;
                    byte[]? original=null;
                    foreach (int mode in new[] { 0,2 })
                    {
                        using var scene=new ScenePipelineSession(renderer,CostJointPipeline(preset,mode,1),256,256,environmentShaders:stages);
                        scene.ConfigureEnvironment(environment,config,()=>true);
                        var plan=BloomFeature.Build(256,256,new BloomSettings(Levels:3,Threshold:.04f,SoftKnee:.5f,Intensity:.8f,Scatter:.65f),bloomPackage)!;
                        scene.ConfigurePostProcess(plan,bloom,()=>true);
                        byte[] Draw(ulong f, bool overlay)
                        {
                            if (skin) { renderer.WaitIdle(); renderer.UpdateSkins(f,requests,palettes); }
                            scene.Submit(f,geometry,preset.Enabled ? casters : [],lighting,lightVp,preset.Settings);
                            if (overlay) renderer.SubmitUi(ui,f,Vector4.Zero,overlay:true);
                            var bytes = new byte[256*256*4];
                            renderer.Capture(bytes);
                            renderer.Present();
                            return bytes;
                        }
                        var pixels=Draw(next++,false);
                        var hud=Draw(next++,true);
                        var again=Draw(next++,false);
                        Check(again.SequenceEqual(pixels),"HUD must not leak clip, depth or blend state");
                        Check(ChangedPixels(hud,pixels)>2400,"HUD actually drawn");
                        const int anchor = (20*256+20)*4;
                        Check(hud[anchor]==51 && hud[anchor+1]==102 && hud[anchor+2]==204,"HUD origin and display encoding");
                        scene.ConfigurePostProcess(null,null,()=>true);
                        int changed=ChangedPixels(pixels,Draw(next++,false));
                        Check(changed>100,"Bloom must change pixels");
                        if (original == null)
                        {
                            original=pixels;
                            string prefix=Path.Combine(folder,$"joint-{index}-{quality}");
                            File.WriteAllBytes(prefix+".rgba",hud);
                            File.WriteAllBytes(prefix+".png",Png(256,256,hud));
                        }
                        else Check(pixels.SequenceEqual(original),"custom pipeline and official output");
                        evidence.Add(new { index,label,quality=quality.ToString(),mode,skin,changed });
                    }
                }
            }
            int checks=EnvironmentJointImages(path,folder,renderer,cache,scenes.Skin!,environment,config,ref frame,Observe,scenes);
            renderer.WaitIdle();
            Check(group>=3 && renderer.PostStats.Bindings==0 && renderer.PipelineStats.Pipelines==0 && renderer.SkinStats.Meshes==0,
                "scene closure");
            var stats=renderer.Stats;
            Check(stats is { ValidationErrors:0,ValidationWarnings:0 },"joint API validation");
            File.WriteAllBytes(Path.Combine(folder,"scene.json"),JsonSerializer.SerializeToUtf8Bytes(
                new { renderer.Device, checks, group, evidence, stats }, new JsonSerializerOptions{IncludeFields=true}));
            Console.WriteLine($"PASS {api} {checks} joint checks, {evidence.Count} scene cases, {stats.Presents} presents.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            Console.Error.WriteLine(module.ReadDiagnostics());
            Console.Error.WriteLine(JsonSerializer.Serialize(renderer.ReadFirstFailure()));
            if (renderer.ReadFrameState() is { Active:true, Failed:false } f) renderer.AbandonFrameForShutdown(f.Frame);
            throw;
        }
    }
}
