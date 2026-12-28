using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml;
using System.Xml.Linq;

namespace Ncma.Editor.Services;

// Standalone, BCL-only recipe. Read the installed targeting pack as data. No SDK
// evaluation, restore, analyzer loading, child process, user feed or PATH search.
internal sealed class PluginOfflinePack
{
    internal string Sdk { get; }
    internal string Version { get; }
    internal string ToolStamp { get; }
    internal string PackStamp { get; }
    internal ImmutableArray<WorkflowEvidenceFile> Tools { get; }
    internal ImmutableArray<WorkflowEvidenceFile> References { get; }
    internal Dictionary<string, byte[]> Images { get; } = new(StringComparer.Ordinal);

    internal static string InstalledRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet");

    internal static string SelectPack(string packs)
    {
        System.Version? best = null;
        int count = 0;
        foreach (string directory in Directory.EnumerateDirectories(packs))
        {
            if (++count > 32) throw new InvalidOperationException("plugin_pack_inventory_budget");
            string name = Path.GetFileName(directory);
            if (System.Version.TryParse(name, out var version) && version is { Major: 8, Minor: 0, Build: >= 0, Revision: -1 } &&
                version.ToString() == name && (best is null || version > best)) best = version;
        }
        return best?.ToString() ?? throw new InvalidOperationException("plugin_net8_pack_missing");
    }

    internal PluginOfflinePack(WorkflowPhysicalPins pins, string root)
    {
        root = WorkflowPhysicalPins.Absolute(root);
        string tool = Path.Combine(root, "dotnet.exe");
        pins.Directory(Path.Combine(root, "sdk"));
        Sdk = WorkflowToolchain.InspectInstalledVersion(tool);
        if (!System.Version.TryParse(Sdk, out var sdk) || sdk.Major < 8)
            throw new InvalidOperationException("plugin_sdk_unsupported");
        var tools = ImmutableArray.CreateBuilder<WorkflowEvidenceFile>();
        var identities = new List<string>();
        long total = 0;
        string compiler = $"sdk/{Sdk}/Roslyn/bincore/";
        foreach (string relative in new[] { "dotnet.exe", compiler + "csc.dll", compiler + "csc.deps.json",
            compiler + "csc.runtimeconfig.json", compiler + "Microsoft.CodeAnalysis.dll", compiler + "Microsoft.CodeAnalysis.CSharp.dll" })
        {
            string full = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
            var observed = pins.Observe(full, WorkflowToolchain.MaximumComponentBytes);
            if ((total += observed.Bytes) > 128 * 1024 * 1024) throw new InvalidOperationException("plugin_tools_budget");
            tools.Add(new(relative, observed.Bytes, observed.Sha256));
            identities.Add(pins.ObservedIdentity(full));
        }
        Tools = tools.ToImmutable();
        ToolStamp = WorkflowEvidenceRules.Digest(new { root, Sdk, Tools, identities });

        string packs = Path.Combine(root, "packs", "Microsoft.NETCore.App.Ref");
        pins.Directory(packs);
        Version = SelectPack(packs);
        string pack = Path.Combine(packs, Version);
        string referenceRoot = Path.Combine(pack, "ref", "net8.0");
        pins.Directory(referenceRoot);
        string index = Path.Combine(pack, "data", "FrameworkList.xml");
        var list = pins.Observe(index, 512 * 1024);
        byte[] bytes = pins.ReadFile(index, list.Sha256, list.Bytes, 512 * 1024);

        var entries = ReferenceList(bytes);
        void RequireInventory()
        {
            var disk = Directory.EnumerateFiles(referenceRoot, "*.dll").Take(257)
                .Select(Path.GetFileName).Order(StringComparer.Ordinal);
            if (!entries.Keys.SequenceEqual(disk)) throw new InvalidOperationException("plugin_pack_inventory_changed");
        }
        RequireInventory();
        var references = ImmutableArray.CreateBuilder<WorkflowEvidenceFile>();
        identities.Clear();
        identities.Add(pins.ObservedIdentity(index));
        var buffer = new byte[65536];
        total = 0;
        foreach (var (name, version) in entries)
        {
            string file = Path.Combine(referenceRoot, name);
            var observed = pins.Observe(file, 8 * 1024 * 1024);
            if ((total += observed.Bytes) > 32 * 1024 * 1024) throw new InvalidOperationException("plugin_pack_budget");
            using var image = new MemoryStream((int)observed.Bytes);
            pins.CopyObserved(file, observed.Sha256, observed.Bytes, image, buffer);
            image.Position = 0;
            using var pe = new PEReader(image, PEStreamOptions.LeaveOpen);
            ValidateReference(pe, name, version);
            Images.Add("ref/" + name, image.ToArray());
            references.Add(new("ref/" + name, observed.Bytes, observed.Sha256));
            identities.Add(pins.ObservedIdentity(file));
        }
        RequireInventory();
        if (Version != SelectPack(packs) || Sdk != WorkflowToolchain.InspectInstalledVersion(tool))
            throw new InvalidOperationException("plugin_tools_changed");
        References = references.ToImmutable();
        PackStamp = WorkflowEvidenceRules.Digest(new { Version, list.Sha256, References, identities });
    }

    private static void ValidateReference(PEReader pe, string name, System.Version version)
    {
        if (!pe.HasMetadata) throw new BadImageFormatException();
        var metadata = pe.GetMetadataReader();
        if (!metadata.IsAssembly) throw new BadImageFormatException();
        var assembly = metadata.GetAssemblyDefinition();
        if (metadata.GetString(assembly.Name) + ".dll" != name || assembly.Version != version)
            throw new InvalidOperationException("plugin_pack_metadata_mismatch");
    }

    internal static SortedDictionary<string, System.Version> ReferenceList(byte[] bytes)
    {
        using var reader = XmlReader.Create(new MemoryStream(bytes, writable: false), new XmlReaderSettings {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 512 * 1024
        });
        var root = XElement.Load(reader);
        if (root.Name != "FileList" || (string?)root.Attribute("TargetFrameworkIdentifier") != ".NETCoreApp" ||
            (string?)root.Attribute("TargetFrameworkVersion") != "8.0" || (string?)root.Attribute("FrameworkName") != "Microsoft.NETCore.App")
            throw new InvalidOperationException("plugin_pack_framework");
        var result = new SortedDictionary<string, System.Version>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in root.Elements("File").Where(f => (string?)f.Attribute("Type") == "Managed"))
        {
            string? name = (string?)item.Attribute("AssemblyName");
            if (name is not { Length: > 0 and <= 160 } || !WorkflowEvidenceRules.ValidSegment(name, false) ||
                name.StartsWith('.') || name.EndsWith('.') || (string?)item.Attribute("Path") != "ref/net8.0/" + name + ".dll" ||
                !System.Version.TryParse((string?)item.Attribute("AssemblyVersion"), out var version) ||
                result.Count == 256 || !names.Add(name)) throw new InvalidOperationException("plugin_pack_entry");
            result.Add(name + ".dll", version);
        }
        if (!names.IsSupersetOf(["System.Runtime", "System.Memory", "mscorlib", "netstandard"]))
            throw new InvalidOperationException("plugin_pack_incomplete");
        return result;
    }
}
