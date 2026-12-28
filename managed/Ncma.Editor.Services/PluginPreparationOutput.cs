using System.Security.Cryptography;

namespace Ncma.Editor.Services;

// A fixed, per-project staging tree, never a project-supplied destination. The
// observed parent set must not change from review to confirmation. No cleanup
// on failure and no reuse of an older preparation.
internal sealed class PluginPreparationOutput
{
    private const string Receipt = "preparation.json";
    private static readonly EnumerationOptions Exact = new() {
        MatchCasing = MatchCasing.CaseInsensitive, MatchType = MatchType.Simple, AttributesToSkip = 0, IgnoreInaccessible = false
    };
    private readonly WorkflowPhysicalPins pins;
    private readonly string project;
    private readonly string? existingOut, existingParent;
    internal string ParentStamp { get; }
    internal string Root { get; }

    internal PluginPreparationOutput(WorkflowPhysicalPins pins, string projectFile, Guid id, bool prepared = false)
    {
        this.pins = pins;
        project = Path.GetDirectoryName(projectFile)!;
        pins.Directory(project);
        existingOut = Child(project, "out");
        existingParent = existingOut is null ? null : Child(existingOut, "plugin-preparation");
        ParentStamp = WorkflowEvidenceRules.Digest(new {
            project = pins.ObservedIdentity(project),
            output = existingOut is null ? null : pins.ObservedIdentity(existingOut),
            parent = existingParent is null ? null : pins.ObservedIdentity(existingParent)
        });
        string leaf = id.ToString("N");
        Root = Path.Combine(project, "out", "plugin-preparation", leaf);
        string? current = existingParent is null ? null : Child(existingParent, leaf);
        if (prepared ? current != Root : current is not null)
            throw new InvalidOperationException("plugin_output_collision");
    }

    private string? Child(string parent, string name)
    {
        var matches = Directory.EnumerateFileSystemEntries(parent, name, Exact).Take(2).ToArray();
        if (matches.Length == 0) return null;
        if (matches.Length != 1 || Path.GetFileName(matches[0]) != name)
            throw new InvalidOperationException("plugin_output_ambiguous");
        pins.Directory(matches[0]);
        return matches[0];
    }

    private string Full(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));

    private void Write(string relative, byte[] bytes)
    {
        using var stream = new FileStream(Full(relative), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
        stream.Write(bytes);
        stream.Flush(true);
    }

    private static string[] Directories(PluginPreparationReview plan)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal) { "source", "ref" };
        foreach (var file in plan.Inputs)
            names.Add(file.Path[..file.Path.LastIndexOf('/')]);
        return [.. names];
    }

    private void ExactSet(PluginPreparationReview plan, bool receipt)
    {
        var directories = Directories(plan);
        var names = directories.Concat(plan.Inputs.Select(x => x.Path)).ToHashSet(StringComparer.Ordinal);
        if (receipt) names.Add(Receipt);
        foreach (var folder in directories.Prepend(""))
        {
            string path = Full(folder);
            pins.Directory(path);
            foreach (var child in Directory.EnumerateFileSystemEntries(path))
            {
                string relative = Path.GetRelativePath(Root, child).Replace('\\', '/');
                if (!names.Remove(relative)) throw new InvalidOperationException("plugin_output_extra");
            }
        }
        if (names.Count != 0) throw new InvalidOperationException("plugin_output_missing");
    }

    private string VerifyFile(string relative, long length, string hash)
    {
        string path = Full(relative);
        var observed = pins.Observe(path, length);
        if (observed.Bytes != length || observed.Sha256 != hash) throw new InvalidOperationException("plugin_output_modified");
        return pins.ObservedIdentity(path);
    }

    private string Stamp(PluginPreparationReview plan)
    {
        var directories = Directories(plan).Prepend("").Select(d => pins.ObservedIdentity(Full(d))).ToArray();
        var files = plan.Inputs.Select(row => VerifyFile(row.Path, row.Bytes, row.Sha256)).ToArray();
        return WorkflowEvidenceRules.Digest(new { plan.Fingerprint, Root, directories, files });
    }

    private string CheckReceipt(byte[] bytes)
        => VerifyFile(Receipt, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)));

    internal PluginPreparationReceipt Publish(PluginPreparationReview plan, ReviewedPluginSource source, PluginOfflinePack pack)
    {
        string output = existingOut ?? pins.CreateStageChild(project, "out");
        string parent = existingParent ?? pins.CreateStageChild(output, "plugin-preparation");
        if (pins.CreateStageChild(parent, plan.Id.ToString("N")) != plan.OutputDirectory)
            throw new InvalidOperationException("plugin_output_changed");
        foreach (string folder in Directories(plan))
        {
            string path = Full(folder);
            pins.CreateStageChild(Path.GetDirectoryName(path)!, Path.GetFileName(path));
        }
        foreach (var input in plan.Inputs)
        {
            // Origin is checked for drift but NEVER used to supply the staged source.
            byte[] bytes = input.Path.StartsWith("source/", StringComparison.Ordinal)
                ? source.CopyFile(input.Path["source/".Length..]) : pack.Images[input.Path];
            Write(input.Path, bytes);
        }
        ExactSet(plan, false);
        string stamp = Stamp(plan);
        pins.VerifyObserved();
        byte[] receipt = plan.ReceiptBytes(stamp);
        Write(Receipt, receipt);
        string identity = CheckReceipt(receipt);
        ExactSet(plan, true);
        return new(plan, stamp, identity);
    }

    internal void Verify(PluginPreparationReceipt receipt)
    {
        var plan = receipt.Plan;
        ExactSet(plan, true);
        if (Stamp(plan) != receipt.OutputStamp || CheckReceipt(plan.ReceiptBytes(receipt.OutputStamp)) != receipt.ReceiptIdentity)
            throw new InvalidOperationException("plugin_preparation_stale");
        pins.VerifyObserved();
        ExactSet(plan, true);
    }
}
