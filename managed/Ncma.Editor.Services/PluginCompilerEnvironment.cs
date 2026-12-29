using System.Text.Json;

namespace Ncma.Editor.Services;

// The offline receipt pins dotnet and the compiler's main files. For execution
// also bind the SDK compiler directory, host resolver and exact managed runtime.
// No search of PATH, project-local tools, .runtimeconfig.dev or NuGet stores.
internal sealed class PluginCompilerEnvironment : IDisposable
{
    private readonly List<WorkflowPinnedTree> trees = [];
    private readonly WorkflowPhysicalPins parents = new();
    private readonly string resolverRoot;
    private readonly string resolver;
    internal string Runtime { get; }
    internal string Compiler { get; }
    internal string Stamp { get; }

    internal PluginCompilerEnvironment(PluginPreparationReview preparation)
        : this(preparation.Sdk, preparation.ToolStamp) { }

    internal PluginCompilerEnvironment(string sdk, string toolStamp)
    {
        string root = PluginOfflinePack.InstalledRoot;
        string bin = Path.Combine(root, "sdk", sdk, "Roslyn", "bincore");
        Compiler = Path.Combine(bin, "csc.dll");
        resolverRoot = Path.Combine(root, "host", "fxr");
        try
        {
            var roslyn = Hold(bin);
            if (roslyn.CopyFiles().Any(f => string.Equals(f.Path, "csc.runtimeconfig.dev.json", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("plugin_compiler_dev_config");
            using var config = JsonDocument.Parse(roslyn.Read("csc.runtimeconfig.json", 65536));
            var framework = config.RootElement.GetProperty("runtimeOptions").GetProperty("framework");
            Runtime = framework.GetProperty("version").GetString() ?? "";
            if (framework.GetProperty("name").GetString() != "Microsoft.NETCore.App" ||
                !Version.TryParse(Runtime, out var version) || version.Major < 8 || version.Build < 0 ||
                version.Revision != -1 || version.ToString() != Runtime)
                throw new InvalidOperationException("plugin_compiler_runtime");
            var runtime = Hold(Path.Combine(root, "shared", "Microsoft.NETCore.App", Runtime));
            var files = runtime.CopyFiles().Select(f => f.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!files.IsSupersetOf(["hostpolicy.dll", "coreclr.dll", "System.Private.CoreLib.dll", "Microsoft.NETCore.App.deps.json"]))
                throw new InvalidOperationException("plugin_compiler_runtime_missing");
            parents.Directory(resolverRoot);
            resolver = LatestResolver();
            var host = Hold(Path.Combine(resolverRoot, resolver));
            if (!host.CopyFiles().Any(f => f.Path == "hostfxr.dll"))
                throw new InvalidOperationException("plugin_compiler_resolver_missing");
            Stamp = WorkflowEvidenceRules.Digest(new { ToolStamp = toolStamp, Compiler, Runtime, resolver,
                compilerTree = roslyn.PhysicalStamp(), runtimeTree = runtime.PhysicalStamp(), hostTree = host.PhysicalStamp() });
            RequireCurrent();
        }
        catch { Dispose(); throw; }
    }

    private WorkflowPinnedTree Hold(string path)
    {
        var tree = new WorkflowPinnedTree(path);
        trees.Add(tree);
        tree.Prepare();
        return tree;
    }

    private string LatestResolver()
    {
        Version? best = null;
        int count = 0;
        foreach (string item in Directory.EnumerateDirectories(resolverRoot))
        {
            string name = Path.GetFileName(item);
            if (++count > 32 || !Version.TryParse(name, out var version) || version.ToString() != name ||
                version.Build < 0 || version.Revision != -1)
                throw new InvalidOperationException("plugin_compiler_resolver");
            if (best is null || version > best) best = version;
        }
        return best?.ToString() ?? throw new InvalidOperationException("plugin_compiler_resolver_missing");
    }

    internal void RequireCurrent()
    {
        if (LatestResolver() != resolver) throw new InvalidOperationException("plugin_compiler_resolver_changed");
        foreach (var tree in trees) tree.RequireCurrent();
    }

    public void Dispose()
    {
        foreach (var tree in trees) tree.Dispose();
        trees.Clear();
        parents.Dispose();
    }
}
