using System.Text;
using System.Text.Json;
using Ncma.Application;
using Ncma.Export;
using Ncma.Mobile;
using Ncma.Runtime;
using Ncma.Scene;

namespace Ncma.Editor.Services;

public sealed partial class AndroidBuildTools
{
    // Only the engine's local toolchain supplies executable inputs. The project
    // supplies scenes, data and declared C# sources under the existing approval.
    private sealed record SceneToolchain(string Sdk, string Inventory, Dictionary<string,string> Files);

    internal string CookScene(string projectRoot, AndroidReview review, string stage, ExportPlan plan,
        Dictionary<string,byte[]> inputs, FlatContent content, CancellationToken stop)
    {
        using var pins = new WorkflowPhysicalPins();
        string path = Path.Combine(Scratch, "scene-tools.json");
        if (!File.Exists(path)) throw new InvalidDataException("请先运行 scripts/Build-AndroidSceneNative.ps1 准备 Vulkan、Jolt 与模型导入工具。");
        if (sceneToolHash==null || pins.Observe(path,16384).Sha256!=sceneToolHash)
            throw new InvalidOperationException("Android Vulkan 工具链已变更，请重新预检。");
        var tools = JsonSerializer.Deserialize<SceneToolchain>(File.ReadAllBytes(path), FlatContent.Json)
            ?? throw new InvalidDataException("android_scene_tools");
        var kit = WindowsGameSdk.Open(WorkflowPhysicalPins.Absolute(tools.Sdk), projectRoot, review.Destination);
        if (kit.Hash != tools.Inventory) throw new InvalidDataException("android_scene_sdk_changed");
        string dotnet = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"dotnet","dotnet.exe");
        var cooker = new GameCooker(plan, inputs, kit.Cook(kit.Root, dotnet), stop);
        var components = CompositionRegistry.Build(Ncma.Characters.Generated.ComponentModule.Module);
        var snapshots = content.Levels.Select(l => RuntimeSceneImage.Read(l.Image,l.Digest,components).CopySnapshot());
        pins.Directory(stage);
        string scratch = pins.CreateStageChild(stage, "scene-import");
        string cache = pins.CreateStageChild(stage, "scene-cache");
        byte[] package = cooker.CookScenePackage(scratch, cache, snapshots);
        string digest = FlatContent.Hash(package);
        using var output = new CookFiles(stage, 128L * 1024 * 1024);
        var files = new List<object>();
        void Put(string name, byte[] bytes)
        {
            stop.ThrowIfCancellationRequested();
            output.Put(name, bytes);
            files.Add(new { Path=name, Size=bytes.Length, Digest=FlatContent.Hash(bytes) });
        }
        Put("Assets/scene.ncpak", package);
        var required = new[] {
            "lib/arm64-v8a/libNcmaPhysics.so", "lib/x86_64/libNcmaPhysics.so",
            "lib/arm64-v8a/libNcmaAnimationKernel.so", "lib/x86_64/libNcmaAnimationKernel.so",
            "lib/arm64-v8a/libNcmaScene.so", "lib/x86_64/libNcmaScene.so",
            "Assets/jolt.license", "Assets/eigen.license", "Assets/ndk.license"
        };
        foreach (string name in required)
        {
            string source = Path.GetFullPath(Path.Combine(Scratch, "scene", name));
            if (!tools.Files.TryGetValue(name, out string? expected) || pins.Observe(source, 32 * 1024 * 1024).Sha256 != expected)
                throw new InvalidDataException($"android_native_input:{name}");
            byte[] bytes = File.ReadAllBytes(source);
            if (FlatContent.Hash(bytes) != expected) throw new IOException("android_native_input_changed");
            Put(name, bytes);
        }
        pins.VerifyObserved();
        string link = $$"""
            namespace Ncma.AndroidHost;
            internal static class SceneLink
            {
                internal const string Identity = "{{digest}}";
                internal static string PoseIdentity => System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture switch
                {
                    System.Runtime.InteropServices.Architecture.Arm64 => "{{tools.Files["lib/arm64-v8a/libNcmaAnimationKernel.so"]}}",
                    System.Runtime.InteropServices.Architecture.X64 => "{{tools.Files["lib/x86_64/libNcmaAnimationKernel.so"]}}",
                    _ => throw new System.PlatformNotSupportedException("Android 64-bit ABI required.")
                };
            }
            """;
        Put("SceneLink.cs", Encoding.UTF8.GetBytes(link));
        byte[] receipt = JsonSerializer.SerializeToUtf8Bytes(new {
            Plan=review.Hash, Package=digest, Sdk=kit.Hash, Files=files
        });
        output.Put("scene.json", receipt);
        return FlatContent.Hash(receipt);
    }
}
