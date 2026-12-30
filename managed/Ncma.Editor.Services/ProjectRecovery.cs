using System.Text.Json;
using System.Text.Json.Serialization;
using Ncma.Assets.Authoring.Storage;
using Ncma.Export;

namespace Ncma.Editor.Services;

internal sealed record ProjectSwitch(string Path, string? OldId, string? OldHash, string NewId, string NewHash);
internal sealed record ProjectJournal(int Version, Guid Id, Guid ProjectId, string Project, string RootId,
    string Before, string After, ProjectSwitch[] Steps)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LevelProfile { get; init; }
}

// Recovery is explicit. An untrusted on-disk journal cannot supply absolute
// paths, change a different tree, or turn an unknown file into a removal.
public sealed partial class ProjectRecovery
{
    internal const int MaximumBytes = 64 * 1024 * 1024;
    internal const string FileName = "change.ncrecovery";
    internal static string Before(int i) => $"before-{i:D2}.bak";
    internal static string After(int i) => $"after-{i:D2}.tmp";
    private readonly string journalPath;
    private readonly string fingerprint;
    private readonly ProjectJournal changes;
    public string Root { get; }
    public string Project => changes.Project;
    public IReadOnlyList<string> Targets => changes.Steps.Select(s => s.Path).ToArray();

    internal static void ValidateName(string project, string path)
    {
        if (path == project || LevelCopyPath(path) || path is "Scenes/Demo.ncmascene" or PluginProjectSnapshot.Settings or NetworkPackage.Manifest)
            return;
        const string root = "Settings/BuildProfiles/";
        if (!path.StartsWith(root, StringComparison.Ordinal) || !path.EndsWith(".ncexport", StringComparison.Ordinal) ||
            ProjectCreation.Segment(path[root.Length..], 255) != path[root.Length..]) throw new IOException("非法的配置文件路径。");
    }

    private ProjectRecovery(string path, string root, string hash, ProjectJournal data)
    { journalPath = path; Root = root; fingerprint = hash; changes = data; }

    public static ProjectRecovery Preview(string path)
    {
        path = WorkflowPhysicalPins.Absolute(path);
        string folder = Path.GetDirectoryName(path)!;
        string output = Path.GetDirectoryName(folder) ?? throw new IOException("恢复记录位置无效。");
        string root = Path.GetDirectoryName(output) ?? throw new IOException("恢复记录位置无效。");
        using var pins = new WorkflowPhysicalPins();
        var file = pins.Observe(path,65536);
        var data = JsonSerializer.Deserialize<ProjectJournal>(pins.ReadFile(path,file.Sha256,file.Bytes,65536),
            new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 8 })
            ?? throw new IOException("恢复记录为空。");
        if (Path.GetFileName(path) != FileName || Path.GetFileName(output) != "out" || data.Version != 1 ||
            data.Id == Guid.Empty || data.ProjectId == Guid.Empty || data.RootId != pins.ObservedIdentity(root) ||
            Path.GetFileName(folder) != "ncma-change-" + data.Id.ToString("N") ||
            !ProjectCreation.Segment(data.Project, 255).EndsWith(".ncmaproject",StringComparison.Ordinal) ||
            data.Steps is not { Length: > 0 and <= 16 } ||
            data.Steps.Any(s => s == null || string.IsNullOrEmpty(s.Path) || string.IsNullOrEmpty(s.NewId)) ||
            data.Steps.Select(s => s.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() != data.Steps.Length ||
            File.Exists(Path.Combine(folder,"committed")) || File.Exists(Path.Combine(folder,"restored")))
            throw new IOException("恢复记录不属于此项目，或事务已经结束。");
        foreach (var step in data.Steps)
        {
            ValidateName(data.Project,step.Path);
            WorkflowEvidenceRules.Hash(step.NewHash);
            if (step.OldHash != null) WorkflowEvidenceRules.Hash(step.OldHash);
            if ((step.OldId == null) != (step.OldHash == null)) throw new IOException("恢复记录不完整。");
        }
        ValidateChange(data);
        return new(path, root, WorkflowEvidenceRules.Digest(new { file.Sha256, identity = pins.ObservedIdentity(path) }), data);
    }

    public void Restore()
    {
        var current = Preview(journalPath);
        if (fingerprint != current.fingerprint) throw new IOException("恢复记录已替换。");
        RollBack(Root, Path.GetDirectoryName(journalPath)!, changes, verifySnapshots:true);
    }

    internal static void Mark(string folder, string name, Guid id)
    {
        using var file = WindowsAssetFile.Open(Path.Combine(folder, name), create:true);
        file.Write(id.ToByteArray());
    }

    internal static void RollBack(string root, string folder, ProjectJournal journal, bool verifySnapshots = false)
    {
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(folder);
        if (pins.ObservedIdentity(root) != journal.RootId) throw new IOException("恢复目标目录已变化。");
        var handles = new List<WindowsAssetFile>();
        var moves = new List<(WindowsAssetFile Source,string Target)>();
        var documents = new Dictionary<string,(WindowsAssetFile? Old,WindowsAssetFile Next)>(StringComparer.Ordinal);
        WindowsAssetFile Match(string path, string id, string hash)
        {
            var file = WindowsAssetFile.Open(path);
            handles.Add(file);
            if (file.Identity != id || file.Hash(MaximumBytes) != hash)
                throw new IOException("外部文件发生冲突，保留现场 " + path);
            return file;
        }
        try
        {
            // Verify all steps before moving anything, including a crash between
            // the old-file rename and publication of its replacement.
            for (int i = journal.Steps.Length-1; i >= 0; --i)
            {
                var step = journal.Steps[i];
                ValidateName(journal.Project, step.Path);
                string path = Path.GetFullPath(Path.Combine(root,step.Path));
                pins.Directory(Path.GetDirectoryName(path)!);
                string backup = Path.Combine(folder, Before(i));
                string staged = Path.Combine(folder, After(i));
                bool pending = File.Exists(staged);
                var next = Match(pending ? staged : path, step.NewId, step.NewHash);
                if (!pending) moves.Add((next, staged));
                WindowsAssetFile? old = null;
                if (step.OldId != null)
                {
                    if (File.Exists(backup))
                    {
                        if (pending && (File.Exists(path) || Directory.Exists(path))) throw new IOException("目标已被占用 " + path);
                        old = Match(backup,step.OldId,step.OldHash!);
                        moves.Add((old,path));
                    }
                    else if (pending) old = Match(path,step.OldId,step.OldHash!);
                    else throw new IOException("缺少已核实备份 " + backup);
                }
                else if (verifySnapshots && pending && (File.Exists(path) || Directory.Exists(path)))
                    throw new IOException("目标已被外部文件占用 " + path);
                documents.Add(step.Path,(old,next));
            }
            if (verifySnapshots) CheckSnapshots(root,journal,documents);
            foreach (var move in moves) move.Source.Rename(move.Target);
        }
        finally { foreach (var item in handles) item.Dispose(); }
        var restored = new PluginProjectSnapshot(Path.Combine(root,journal.Project),scan:true,export:true);
        if (restored.Saved.ProjectId != journal.ProjectId || restored.Revision != journal.Before)
            throw new IOException("原文件已归位，另有项目输入变化，请重新复核。");
        Mark(folder,"restored",journal.Id);
    }
}
