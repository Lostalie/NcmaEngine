using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Rendering;
using Ncma.Runtime;
using Ncma.Assets.Authoring;
using Ncma.Editor.Services;

namespace Ncma.Export;

// Offline, trusted host inputs. A project never selects the SDK, MSBuild files,
// code generators, an import process or any file under the editor's user data.
public static class WindowsGameSdk
{
    internal const string Index = "ncma-game-sdk.json";
    internal static readonly string[] Libraries = ("Animation Animation.Native Application Application.Runtime Assets " +
        "Assets.Runtime Characters Gameplay Interop Managed Movement Physics Platform Rendering Rendering.Scene Runtime " +
        "Scene Scene.Rendering Scripting Text Ui Ui.Rendering").Split(' ').Select(s => $"Ncma.{s}.dll").ToArray();
    private static readonly string[] Analyzers = ("Ncma.CodeGen Microsoft.Bcl.AsyncInterfaces System.Buffers System.Memory " +
        "System.Numerics.Vectors System.Runtime.CompilerServices.Unsafe System.Text.Encoding.CodePages " +
        "System.Text.Encodings.Web System.Text.Json System.Threading.Tasks.Extensions").Split(' ');
    private static readonly string[] Native = ["glfw3", "NcmaPlatform", "NcmaRenderer", "NcmaText", "NcmaAnimationKernel", "NcmaPhysics"];
    private static readonly string[] Worker = ["Ncma.Asset.ImportWorker.dll", "Ncma.Asset.ImportWorker.deps.json",
        "Ncma.Asset.ImportWorker.runtimeconfig.json", "Ncma.Asset.Import.dll", "Ncma.Assets.dll", "NcmaImportKernel.dll"];
    private static readonly string[] Licenses = ["glfw-LICENSE.md.txt", "box2d-LICENSE.txt", "JoltPhysics-LICENSE.txt",
        "eigen-COPYING.APACHE.txt", "eigen-COPYING.BSD.txt", "eigen-COPYING.GPL.txt", "eigen-COPYING.LGPL.txt",
        "eigen-COPYING.MINPACK.txt", "eigen-COPYING.MPL2.txt", "eigen-COPYING.README.txt"];
    private static readonly string[] Host = ("GameAudio GameLaunch GamePlane GameServices GameStorage GameRecords GamePreferences GameFlowRun GameRoute LevelMenu PlayerGraphicsRecovery PlayerOptions " +
        "PlayerPresentation PlayerLevelView PlayerLevelInput PlayerLevels PlayerReport PlayerReportJsonContext PlayerRunner PlayerRunnerLifetime PlayerSceneLoading " +
        "PlayerWindowSize Program").Split(' ');

    public static string TargetFolder(string root, GraphicsBackend backend) =>
        backend == GraphicsBackend.Direct3D11 ? root : Path.Combine(root, "backends", GraphicsBackends.Parse(backend.ToString()).ToString());

    internal static IEnumerable<string> Required(GraphicsBackend backend = GraphicsBackend.Direct3D11)
    {
        if (backend == GraphicsBackend.Vulkan)
        {
            yield return GameGraphicsLink.Loader;
            yield return GameGraphicsLink.Notice;
        }
        foreach (string name in Libraries) yield return "lib/" + name;
        foreach (string name in Host) yield return $"host/{name}.cs";
        foreach (string name in Analyzers) yield return $"analyzers/{name}.dll";
        foreach (string name in Worker) yield return "import/" + name;
        foreach (string name in Native) yield return $"plugins/{name}.dll";
        foreach (string name in Licenses) yield return "licenses/" + name;
        foreach (string area in new[] { "shaders", "shadows", "postprocess" }) yield return $"assets/{area}/defaults.json";
    }

    private static void VerifyNative(Dictionary<string, byte[]> payload, GraphicsBackend backend)
    {
        SolverPackagingRules.Validate(payload);
        foreach (string name in Native)
        {
            string file = name + ".dll";
            GameNativeImports.Verify(file, payload["plugins/" + file], backend);
        }
        if (backend == GraphicsBackend.Vulkan)
        {
            GameNativeImports.Verify("vulkan-1.dll", payload[GameGraphicsLink.Loader], backend);
            if (CookGraph.Hash(payload[GameGraphicsLink.Loader]) != GameGraphicsLink.LoaderHash ||
                CookGraph.Hash(payload[GameGraphicsLink.Notice]) != GameGraphicsLink.NoticeHash)
                throw new InvalidDataException("export_sdk_vulkan_runtime");
        }
        string marker = ShaderInventory.Check(backend, payload);
        if (backend != GraphicsBackend.Direct3D11 &&
            payload["plugins/NcmaRenderer.dll"].AsSpan().IndexOf(System.Text.Encoding.ASCII.GetBytes(marker + "\0")) < 0)
            throw new InvalidDataException($"export_sdk_program_identity:{backend}");
    }

    private static bool Asset(string name) =>
        name.Split('/') is ["assets", "shaders" or "shadows" or "postprocess", var file] &&
        (file == "defaults.json" || Path.GetExtension(file) is ".ncshader" or ".nph");

    internal static byte[] Read(WorkflowPhysicalPins pins, string path, int limit = 32 * 1024 * 1024)
    {
        var file = pins.Observe(path, limit);
        using var data = new MemoryStream((int)file.Bytes);
        pins.CopyObserved(path, file.Sha256, file.Bytes, data, new byte[65536]);
        return data.ToArray();
    }

    // Invoked by the trusted SDK creation tool, never by an authoring project.
    public static string Create(string playerSources, string libraries, string generators, string deployment, string output,
        GraphicsBackend backend = GraphicsBackend.Direct3D11)
    {
        using var pins = new WorkflowPhysicalPins(1024);
        foreach (string input in new[] { playerSources, libraries, generators, deployment }) pins.Directory(input);
        var names = new SortedSet<string>(Required(backend), StringComparer.Ordinal);
        foreach (string solver in SolverPackagingRules.Options)
        {
            string folder = Path.Combine(deployment, "solvers", solver);
            if (!Directory.Exists(folder)) continue;
            pins.Directory(Path.Combine(deployment, "solvers"));
            pins.Directory(folder);
            names.Add(SolverPackagingRules.Binary(solver));
            names.Add(SolverPackagingRules.Proof(solver));
        }
        foreach (string group in new[] { "shaders", "shadows", "postprocess" })
        {
            string folder = Path.Combine(deployment, "assets", group);
            pins.Directory(folder);
            foreach (string entry in Directory.EnumerateFiles(folder))
            {
                string key = $"assets/{group}/{Path.GetFileName(entry)}";
                if (Asset(key)) names.Add(key);
                if (names.Count > 512) throw new IOException("export_sdk_count");
            }
        }
        var payload = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (string name in names)
        {
            string source = name.Split('/')[0] switch
            {
                "lib" => Path.Combine(libraries, Path.GetFileName(name)),
                "host" => Path.Combine(playerSources, Path.GetFileName(name)),
                "analyzers" => Path.Combine(generators, Path.GetFileName(name)),
                "import" => Path.Combine(deployment, "tools", "import-worker", Path.GetFileName(name)),
                _ => Path.Combine(deployment, name)
            };
            payload.Add(name, Read(pins, Path.GetFullPath(source)));
            if (payload.Values.Sum(row => row.LongLength) > GameKit.Budget) throw new IOException("export_sdk_size");
        }
        VerifyNative(payload, backend);
        pins.VerifyObserved();
        string parent = Path.GetDirectoryName(GamePayload.DirectoryPath(output, true))!;
        pins.Directory(parent);
        pins.CreateStageChild(parent, Path.GetFileName(output));
        using var writer = new CookFiles(output, GameKit.Budget + 1024 * 1024);
        foreach (var file in payload) writer.Put(file.Key, file.Value);
        var index = GameKit.Inventory(payload);
        writer.Put(Index, index);
        return CookGraph.Hash(index);
    }

    internal static GameKit Open(string folder, string projectRoot, string target, GraphicsBackend backend = GraphicsBackend.Direct3D11)
    {
        string requested = TargetFolder(folder, backend);
        if (!Directory.Exists(requested)) throw new DirectoryNotFoundException($"export_sdk_backend_missing:{backend}:{requested}");
        string root = GamePayload.DirectoryPath(requested);
        static bool Within(string a, string b) => (a + "\\").StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase);
        if (Within(root, projectRoot) || Within(projectRoot, root) || Within(root, target) || Within(target, root))
            throw new IOException("export_sdk_location");
        using var pins = new WorkflowPhysicalPins(1024);
        pins.Directory(root);
        var index = Read(pins, Path.Combine(root, Index), 1024 * 1024);
        var entries = JsonSerializer.Deserialize<WorkflowEvidenceFile[]>(index) ?? throw new InvalidDataException("export_sdk_index");
        if (entries.Length > 512) throw new IOException("export_sdk_count");
        var payload = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var required = Required(backend).ToHashSet(StringComparer.Ordinal);
        long size = 0;
        var ids = new List<string> { pins.ObservedIdentity(root) };
        foreach (var item in entries)
        {
            if (item.Path.Length > 200 || item.Path.Contains('\\') || !required.Remove(item.Path) && !Asset(item.Path) && !SolverPackagingRules.Optional(item.Path))
                throw new InvalidDataException("export_sdk_unknown_file");
            foreach (var part in item.Path.Split('/')) GamePayload.RequireSegment(part);
            string path = Path.GetFullPath(Path.Combine(root, item.Path));
            var bytes = Read(pins, path);
            if ((size += bytes.Length) > GameKit.Budget) throw new IOException("export_sdk_size");
            payload.Add(item.Path, bytes);
            ids.Add(pins.ObservedIdentity(path));
        }
        if (required.Count != 0 || !index.AsSpan().SequenceEqual(GameKit.Inventory(payload)))
            throw new InvalidDataException("export_sdk_inventory");
        VerifyNative(payload, backend);
        pins.VerifyObserved();
        return new(root, payload, CookGraph.Hash(index), WorkflowEvidenceRules.Digest(ids));
    }
}

internal sealed class GameKit(string folder, Dictionary<string, byte[]> files, string hash, string physical)
{
    internal const long Budget = 256 * 1024 * 1024;
    internal string Root => folder;
    internal string Hash => hash;
    internal string Physical => physical;
    internal IReadOnlyDictionary<string, byte[]> Files => files;
    internal static byte[] Inventory(Dictionary<string, byte[]> data)
        => JsonSerializer.SerializeToUtf8Bytes(data.OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => new WorkflowEvidenceFile(p.Key, p.Value.Length, CookGraph.Hash(p.Value))).ToArray());

    internal CookTools Cook(string workspace, string dotnet)
    {
        ImportToolFile Tool(string file) => new(Path.GetFullPath(Path.Combine(workspace, file)), CookGraph.Hash(files[file]));
        var worker = Tool("import/Ncma.Asset.ImportWorker.dll");
        var kernel = Tool("import/NcmaImportKernel.dll");
        var dependencies = files.Keys.Where(k => k.StartsWith("import/", StringComparison.Ordinal))
            .Select(Tool).Where(t => t != kernel && t != worker).ToArray();
        return new(new(dotnet, worker.Path, worker.Hash, kernel.Path, kernel.Hash, dependencies), kernel);
    }
}
