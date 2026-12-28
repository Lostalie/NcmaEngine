using Ncma.Export;

namespace Ncma.Editor.Services;

// The installation is an immutable sibling of the authoring source. Never discover
// executables here: the project still needs explicit selection and a startup plan.
internal sealed class PluginInstallationOutput
{
    private const string Receipt = "installation.json";
    private static readonly EnumerationOptions Exact = new() {
        MatchCasing = MatchCasing.CaseInsensitive, MatchType = MatchType.Simple, AttributesToSkip = 0, IgnoreInaccessible = false
    };
    private readonly WorkflowPhysicalPins pins;
    private readonly string projectFile, project, parent;
    private readonly bool createParent;
    internal string ParentStamp { get; }
    internal string Root { get; }

    internal PluginInstallationOutput(WorkflowPhysicalPins pins, string projectFile,
        ReviewedPluginSource? source, PluginValidationReceipt validation, bool installed = false)
    {
        this.pins = pins;
        this.projectFile = projectFile;
        project = Path.GetDirectoryName(projectFile)!;
        parent = Path.Combine(project, "Plugins");
        Root = Path.Combine(parent, "installed-" + validation.Plan.Id.ToString("N"));
        if (source is null && !installed || source is not null &&
            string.Equals(parent, Path.GetDirectoryName(source.Review.ManifestPath), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("plugin_install_source_overlap");
        pins.Directory(project);
        createParent = !Existing(parent);
        if (installed != (!createParent && Existing(Root)))
            throw new InvalidOperationException(installed ? "plugin_install_missing" : "plugin_install_exists");
        ParentStamp = WorkflowEvidenceRules.Digest(new {
            project = pins.ObservedIdentity(project), parent = createParent ? null : pins.ObservedIdentity(parent)
        });
    }

    private bool Existing(string path)
    {
        var entries = Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(path)!, Path.GetFileName(path), Exact)
            .Take(2).ToArray();
        if (entries.Length == 0) return false;
        if (entries.Length != 1 || entries[0] != path)
            throw new InvalidOperationException("plugin_install_ambiguous");
        pins.Directory(path);
        return true;
    }

    internal string Full(string name) => Path.Combine(Root, name.Replace('/', Path.DirectorySeparatorChar));

    private void ExactSet(PluginInstallationReview plan, bool receipt)
    {
        var expected = plan.Directories.Concat(plan.Files.Select(f => f.Path)).ToHashSet(StringComparer.Ordinal);
        if (receipt) expected.Add(Receipt);
        foreach (string path in plan.Directories.Prepend(""))
        {
            string directory = Full(path);
            pins.Directory(directory);
            foreach (string child in Directory.EnumerateFileSystemEntries(directory))
                if (!expected.Remove(Path.GetRelativePath(Root, child).Replace('\\', '/')))
                    throw new IOException("plugin_install_extra");
        }
        if (expected.Count != 0) throw new IOException("plugin_install_missing");
    }

    private string CheckFile(string name, long length, string hash)
    {
        string file = Full(name);
        var observed = pins.Observe(file, 4 * 1024 * 1024);
        if (observed.Bytes != length || observed.Sha256 != hash) throw new IOException("plugin_install_modified");
        return pins.ObservedIdentity(file);
    }

    private string Inspect(PluginInstallationReview plan, bool receipt)
    {
        if (plan.OutputDirectory != Root || !Existing(parent) || !Existing(Root))
            throw new IOException("plugin_install_modified");
        ExactSet(plan, receipt);
        var files = plan.Files.Select(f => CheckFile(f.Path, f.Bytes, f.Sha256)).ToArray();
        // Read back through the project reader, including its asset-root and path rules.
        var manifest = PluginReader.ReadManifest(new ProjectFiles(projectFile),
            $"Plugins/{Path.GetFileName(Root)}/{plan.Manifest}");
        if (manifest.Id != plan.PluginId || PluginInstallationReview.FormatVersion(manifest) != plan.Version ||
            manifest.ManifestSha256 != plan.Files.Single(f => f.Path == plan.Manifest).Sha256)
            throw new IOException("plugin_install_manifest");
        return WorkflowEvidenceRules.Digest(new {
            plan.Fingerprint, parent = pins.ObservedIdentity(parent), root = pins.ObservedIdentity(Root),
            folders = plan.Directories.Select(d => pins.ObservedIdentity(Full(d))).ToArray(), files
        });
    }

    internal PluginInstallationReceipt Publish(PluginInstallationReview plan, Action recheck)
    {
        if (createParent) pins.CreateStageChild(project, "Plugins");
        if (pins.CreateStageChild(parent, Path.GetFileName(Root)) != plan.OutputDirectory)
            throw new IOException("plugin_install_directory");
        foreach (var folder in plan.Directories) pins.CreateStageChild(Root, folder);
        var compilation = plan.Validation.Plan.Compilation.Plan;
        var buffer = new byte[65536];
        foreach (var file in plan.Files.OrderBy(f => f.Path == plan.Manifest))
        {
            bool library = file.Path.StartsWith("Runtime/", StringComparison.Ordinal) ||
                file.Path.StartsWith("Editor/", StringComparison.Ordinal);
            string input = library ? Path.Combine(compilation.OutputDirectory, Path.GetFileName(file.Path)) :
                Path.Combine(compilation.Preparation.Plan.OutputDirectory, "source", file.Path.Replace('/', Path.DirectorySeparatorChar));
            using var stream = new FileStream(Full(file.Path), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
            pins.CopyObserved(input, file.Sha256, file.Bytes, stream, buffer);
            stream.Flush(true);
        }

        string stamp = Inspect(plan, false);
        recheck();
        pins.VerifyObserved();
        ExactSet(plan, false);
        // Last file, never an executable permission. An incomplete directory
        // remains on disk for manual inspection and cannot be reused.
        var result = new PluginInstallationReceipt(plan, stamp);
        byte[] bytes = result.Bytes();
        using (var stream = new FileStream(Full(Receipt), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
            stream.Write(bytes);
            stream.Flush(true);
        }
        result.ReceiptIdentity = CheckFile(Receipt, bytes.Length, result.ReceiptSha256);
        ExactSet(plan, true);
        return result;
    }

    internal void Verify(PluginInstallationReceipt receipt)
    {
        if (Inspect(receipt.Plan, true) != receipt.OutputStamp ||
            CheckFile(Receipt, receipt.Bytes().Length, receipt.ReceiptSha256) != receipt.ReceiptIdentity)
            throw new IOException("plugin_install_modified");
        pins.VerifyObserved();
        ExactSet(receipt.Plan, true);
    }
}
