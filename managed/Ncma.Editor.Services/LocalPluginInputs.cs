using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

// Closed, small C# source package, not an SDK project. Inventory twice because holding a
// directory handle prevents replacement but does not prevent children from being added.
internal static class LocalPluginInputs
{
    internal static LocalPluginReview Read(string manifestPath, Guid projectId, string revision, string projectIdentity)
    {
        string file = WorkflowPhysicalPins.Absolute(manifestPath);
        string root = Path.GetDirectoryName(file)!;
        string name = Path.GetFileName(file);
        if (root == Path.GetPathRoot(root) || !name.EndsWith(".ncplugin", StringComparison.Ordinal))
            throw new InvalidOperationException("plugin_local_manifest");
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(root);
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var buffer = new byte[65536];
        int total = 0;
        void Capture(string relative)
        {
            string path = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            var observed = pins.Observe(path, LocalPluginReview.MaxFile);
            total += (int)observed.Bytes;
            if (total > LocalPluginReview.MaxTotal) throw new InvalidOperationException("plugin_source_budget");
            using var copy = new MemoryStream((int)observed.Bytes);
            pins.CopyObserved(path, observed.Sha256, observed.Bytes, copy, buffer);
            files.Add(relative, copy.ToArray());
        }

        Capture(name);
        var manifest = PluginReader.ReadManifest(new ProjectFiles(file, ".ncplugin"), name);
        using var doc = JsonDocument.Parse(files[name]);
        if (doc.RootElement.GetProperty("schemaVersion").GetInt32() != 2 ||
            manifest.MinimumHostApi != new Ncma.Extensions.ExtensionVersion(1, 0, 0))
            throw new InvalidOperationException("plugin_local_version");
        var folders = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in manifest.Modules)
        {
            string folder = module.Scope switch {
                ModuleScope.Runtime => "Runtime", ModuleScope.Editor => "Editor", ModuleScope.Test => "Tests",
                _ => throw new InvalidOperationException("plugin_local_scope")
            };
            if (module.NativeAbi is not null || !folders.Add(folder))
                throw new InvalidOperationException("plugin_local_module_shape");
        }
        if (!folders.Contains("Runtime") || manifest.Modules.Select(m => m.BuildUnit).Distinct().Count() != folders.Count)
            throw new InvalidOperationException("plugin_local_runtime_required");
        if (!manifest.AssetRoots.IsEmpty)
        {
            if (manifest.AssetRoots is not ["Assets"]) throw new InvalidOperationException("plugin_local_asset_root");
            folders.Add("Assets");
        }

        string[] Inventory()
        {
            var entries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var paths = new List<string>();
            void Visit(string directory, string? folder)
            {
                pins.Directory(directory);
                int count = 0;
                foreach (string entry in Directory.EnumerateFileSystemEntries(directory))
                {
                    string leaf = Path.GetFileName(entry);
                    string relative = folder is null ? leaf : folder + "/" + leaf;
                    if (!entries.Add(relative) || relative.Length > 240 || leaf.StartsWith('.') ||
                        leaf.EndsWith('.') || !WorkflowEvidenceRules.ValidSegment(leaf, false))
                        throw new InvalidOperationException("plugin_local_path");
                    var attrs = File.GetAttributes(entry);
                    if ((attrs & (FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint)) != 0)
                        throw new InvalidOperationException("plugin_local_link_or_hidden");
                    if ((attrs & FileAttributes.Directory) != 0)
                    {
                        if (folder is not null || !folders.Contains(leaf)) throw new InvalidOperationException("plugin_local_directory");
                        Visit(entry, leaf);
                        continue;
                    }
                    bool known = folder switch {
                        null => leaf == name || leaf == "LICENSE.txt",
                        "Assets" => Path.GetExtension(leaf) is ".ncmaui" or ".ncmaanim" or ".ncmatset" or ".ncmaterial" or ".ncmeta",
                        _ => leaf.EndsWith(".cs", StringComparison.Ordinal)
                    };
                    if (!known) throw new InvalidOperationException("plugin_local_unexpected_file");
                    if (paths.Count >= LocalPluginReview.MaxFiles) throw new InvalidOperationException("plugin_source_budget");
                    paths.Add(relative);
                    count++;
                }
                if (folder is not null and not "Assets" && count == 0)
                    throw new InvalidOperationException("plugin_local_source_missing");
            }
            Visit(root, null);
            if (!paths.Contains(name) || !paths.Contains("LICENSE.txt") || !folders.IsSubsetOf(entries))
                throw new InvalidOperationException("plugin_local_incomplete");
            return [.. paths.Order(StringComparer.Ordinal)];
        }

        var paths = Inventory();
        foreach (var relative in paths)
            if (relative != name) Capture(relative);
        pins.VerifyObserved();
        if (!paths.SequenceEqual(Inventory())) throw new InvalidOperationException("plugin_source_changed");
        string Identity(string relative) => pins.ObservedIdentity(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        string origin = WorkflowEvidenceRules.Digest(new {
            root = pins.ObservedIdentity(root), directories = folders.Order(StringComparer.Ordinal).Select(Identity).ToArray(),
            files = paths.Select(Identity).ToArray()
        });
        return new(projectId, revision, projectIdentity, file, manifest.Id, files, origin, manifest);
    }
}
