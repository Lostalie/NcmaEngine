using System.IO.Compression;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using Ncma.Application;
using Ncma.Editor.Services;

namespace Ncma.Export;

// RuntimeList entries whose bytes were actually copied to this product.
internal sealed record RuntimePackMember(string Path, string Package, string Entry, long Bytes, string Sha256);

internal static class PublishedGame
{
    private static void RuntimePack(string feed, GameToolEvidence tools, Dictionary<string, string> files, CookFiles output,
        Dictionary<string, RuntimePackMember> members)
    {
        foreach (var approved in tools.Packages)
        {
            using var package = File.OpenRead(Path.Combine(feed, approved.Path));
            if (package.Length != approved.Bytes || Convert.ToHexString(SHA256.HashData(package)) != approved.Sha256)
                throw new InvalidDataException("export_runtime_pack_changed");
            package.Position = 0;
            using var archive = new ZipArchive(package, ZipArchiveMode.Read);
            var list = archive.GetEntry("data/RuntimeList.xml") ?? throw new InvalidDataException("export_runtime_list");
            if (list.Length > 4 * 1024 * 1024) throw new InvalidDataException("export_runtime_list_size");
            using var index = list.Open();
            var doc = XDocument.Load(index);
            long size = 0;
            foreach (var item in doc.Descendants("File"))
            {
                string key = ((string?)item.Attribute("Path") ?? "").Replace('\\', '/');
                if (!key.StartsWith("runtimes/win-x64/", StringComparison.Ordinal)) continue;
                string basename = Path.GetFileName(key);
                GamePayload.RequireSegment(basename);
                var entry = archive.GetEntry(key) ?? throw new InvalidDataException("export_runtime_file");
                if (entry.Length > 64 * 1024 * 1024 || (size += entry.Length) > GamePayload.MaxTotal)
                    throw new InvalidDataException("export_runtime_file_size");
                string? culture = item.Attribute("Culture")?.Value;
                if (culture != null) GamePayload.RequireSegment(culture);
                using var stream = entry.Open();
                string relative = culture == null ? basename : culture + "/" + basename;
                string digest = Convert.ToHexString(SHA256.HashData(stream));
                files.Add(relative, digest);
                members.Add(relative, new(relative, approved.Path, key, entry.Length, digest));
            }
            foreach (var entry in archive.Entries.Where(e => e.Name == e.FullName &&
                e.Name.ToUpperInvariant() is "LICENSE.TXT" or "THIRD-PARTY-NOTICES.TXT"))
            {
                if (entry.Length > 4194304) throw new InvalidDataException("export_license_size");
                using var source = entry.Open();
                var bytes = new byte[entry.Length];
                source.ReadExactly(bytes);
                string relative = "licenses/dotnet-" + entry.Name;
                output.Put(relative, bytes);
                members.Add(relative, new(relative, approved.Path, entry.Name, entry.Length, CookGraph.Hash(bytes)));
            }
        }
    }

    private static void ValidateHost(string name, byte[] data, bool selfContained)
    {
        if (name is "NcmaPlayer.exe" or "NcmaPlayer.dll")
        {
            using var pe = new PEReader(new MemoryStream(data, false));
            if (name.EndsWith(".exe", StringComparison.Ordinal) ?
                pe.PEHeaders.CoffHeader.Machine != Machine.Amd64 || pe.HasMetadata :
                !pe.HasMetadata || pe.PEHeaders.CorHeader?.EntryPointTokenOrRelativeVirtualAddress is 0 or null)
                throw new InvalidDataException("export_host_architecture");
            return;
        }
        using var json = JsonDocument.Parse(data);
        var root = json.RootElement;
        if (name == "NcmaPlayer.runtimeconfig.json")
        {
            var runtime = root.GetProperty("runtimeOptions");
            if (runtime.GetProperty("tfm").GetString() != "net8.0" ||
                runtime.TryGetProperty("includedFrameworks", out _) != selfContained ||
                runtime.TryGetProperty("framework", out _) == selfContained ||
                runtime.TryGetProperty("additionalProbingPaths", out _))
                throw new InvalidDataException("export_runtime_config");
        }
        else
        {
            if (root.GetProperty("runtimeTarget").GetProperty("name").GetString() != ".NETCoreApp,Version=v8.0/win-x64")
                throw new InvalidDataException("export_runtime_target");
            foreach (var entry in root.GetProperty("libraries").EnumerateObject())
            {
                string id = entry.Name.Split('/')[0];
                if (id.StartsWith("Ncma.Editor", StringComparison.OrdinalIgnoreCase) ||
                    id.StartsWith("Ncma.CodeGen", StringComparison.OrdinalIgnoreCase) ||
                    id.StartsWith("Microsoft.CodeAnalysis", StringComparison.OrdinalIgnoreCase) ||
                    id.Contains(".Tests", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("export_unapproved_dependency");
            }
        }
    }

    internal static (WorkflowEvidenceFile[] Symbols, RuntimePackMember[] RuntimeFiles) Copy(ExportPlan plan, ExportFolders folders, GameBuildInputs build,
        GameToolchain tools, Dictionary<string, byte[]> inputs, CookFiles product, CancellationToken token)
    {
        using var pins = new WorkflowPhysicalPins(2048);
        pins.Directory(build.Published);
        bool self = plan.Profile.RuntimeMode.Value == "SelfContained";
        var known = WindowsGameSdk.Libraries.ToDictionary(file => file,
            file => CookGraph.Hash(tools.Kit.Files["lib/" + file]), StringComparer.Ordinal);
        known.Add(ExportScriptModel.FileName, build.ScriptHash!);
        foreach (var lib in ExportLibraries.Selected(plan.Closure)) known.Add(lib.Assembly, CookGraph.Hash(inputs[lib.File]));
        var required = new HashSet<string>(known.Keys, StringComparer.Ordinal);
        var host = new HashSet<string>(["NcmaPlayer.exe", "NcmaPlayer.dll", "NcmaPlayer.deps.json",
            "NcmaPlayer.runtimeconfig.json"], StringComparer.Ordinal);
        required.UnionWith(host);
        var members = new Dictionary<string, RuntimePackMember>(StringComparer.Ordinal);
        if (self)
        {
            RuntimePack(Path.Combine(folders.Work, "feed"), tools.Evidence, known, product, members);
            required.UnionWith(["coreclr.dll", "hostpolicy.dll", "hostfxr.dll", "System.Private.CoreLib.dll"]);
        }
        var symbols = new List<WorkflowEvidenceFile>();
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void CopyFile(string file)
        {
            token.ThrowIfCancellationRequested();
            string key = Path.GetRelativePath(build.Published, file).Replace('\\', '/');
            if (!found.Add(key)) throw new InvalidDataException("export_duplicate_publish_file");
            var bytes = WindowsGameSdk.Read(pins, file, 64 * 1024 * 1024);
            string hash = CookGraph.Hash(bytes);
            if (key is "NcmaPlayer.pdb" or "Game.Logic.pdb")
            {
                symbols.Add(new("published/" + key, bytes.Length, hash));
                return;
            }
            if (host.Contains(key)) ValidateHost(key, bytes, self);
            else if (!known.TryGetValue(key, out var expected) || expected != hash)
                throw new InvalidDataException("export_publish_file_mismatch:" + key);
            product.Put(key, bytes);
        }
        foreach (string path in Directory.EnumerateFileSystemEntries(build.Published).Order(StringComparer.Ordinal))
        {
            if (File.Exists(path)) CopyFile(path);
            else
            {
                pins.Directory(path);
                foreach (var f in Directory.EnumerateFileSystemEntries(path).Order(StringComparer.Ordinal)) CopyFile(f);
            }
        }
        required.ExceptWith(found);
        if (required.Count > 0) throw new InvalidDataException("export_publish_file_missing:" + string.Join(",", required));
        if (self && !Directory.EnumerateFiles(Path.Combine(folders.Payload, "licenses"), "dotnet-LICENSE*").Any())
            throw new InvalidDataException("export_runtime_license_missing");
        return (symbols.ToArray(), members.Values.Where(m => found.Contains(m.Path) ||
            m.Path.StartsWith("licenses/dotnet-", StringComparison.Ordinal)).OrderBy(m => m.Path, StringComparer.Ordinal).ToArray());
    }
}
