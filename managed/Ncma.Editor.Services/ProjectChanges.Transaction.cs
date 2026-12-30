using System.Diagnostics;
using Ncma.Assets.Authoring.Storage;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed partial class ProjectChanges
{
    private readonly Dictionary<string,string> observed = new(StringComparer.Ordinal);

    private string VerifyPaths()
    {
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(project.Root);
        observed.Clear();
        var facts = new List<string>();
        foreach (var change in descriptions)
        {
            ProjectRecovery.ValidateName(ProjectFile, change.Path);
            string path = project.Full(change.Path);
            string parent = Path.GetDirectoryName(path)!;
            for (var dir = parent; dir != project.Root; dir = Path.GetDirectoryName(dir)!)
            {
                if (Directory.Exists(dir))
                {
                    pins.Directory(dir);
                    facts.Add(pins.ObservedIdentity(dir));
                }
                else
                {
                    if (File.Exists(dir)) throw new IOException("父目录名称已被占用 " + dir);
                    facts.Add("missing:" + dir);
                }
            }
            if (change.Before == null)
            {
                if (File.Exists(path) || Directory.Exists(path)) throw new IOException("不会覆盖已有文件 " + path);
                continue;
            }
            var info = pins.Observe(path, ProjectRecovery.MaximumBytes);
            if (info.Sha256 != change.Before) throw new IOException("文件已变化 " + path);
            string id = pins.ObservedIdentity(path);
            observed.Add(change.Path,id);
            facts.Add(id);
        }
        return WorkflowEvidenceRules.Digest(facts);
    }

    private string VerifyReview(ProjectChangeReview review)
    {
        CheckIdle();
        if (review == null || !ReferenceEquals(review, Review) || review.Selection != project.Stamp ||
            review.Edit != editor.Stamp || Stopwatch.GetElapsedTime(review.Created) >= TimeSpan.FromSeconds(60))
            throw new InvalidOperationException("项目变更预览已过期。");
        Review = null;
        var inputs = new Dictionary<string,byte[]>(StringComparer.Ordinal);
        var saved = project.Snapshot(review.Selection, true, (key, bytes) => inputs[key] = bytes);
        project.RequireSavedEntry(review.Selection,saved);
        CheckDomains(saved, review.Kind, inputs);
        string stamp = VerifyPaths();
        var candidate = new PluginProjectSnapshot(project.FilePath, scan:true, export:true, documents:proposed);
        if (saved.Revision != review.Before || candidate.Revision != review.Candidate ||
            review.Fingerprint != WorkflowEvidenceRules.Digest(new { id = review.Id, selection = review.Selection,
                edit = editor.Stamp, kind = review.Kind, paths = stamp, saved.Revision, candidate = candidate.Revision, descriptions }))
            throw new IOException("项目输入或目标在预览后已被更改。");
        return CookGraph.Hash(candidate.ProjectBytes);
    }

    public void Commit(ProjectChangeReview review) => Commit(review, null);

    internal void Commit(ProjectChangeReview review, Action<int>? afterSwitch, Action? beforeFinalize = null)
    {
        string manifestHash = VerifyReview(review);
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(project.Root);
        string Ensure(string root, string child)
        {
            string path = Path.Combine(root,child);
            if (Directory.Exists(path)) pins.Directory(path);
            else pins.CreateStageChild(root, child);
            return path;
        }
        string output = Ensure(project.Root, "out");
        string folder = pins.CreateStageChild(output, "ncma-change-" + review.Id.ToString("N"));
        string file = Path.Combine(folder, ProjectRecovery.FileName);
        RecoveryPath = file;
        var leases = new List<WindowsAssetFile>();
        WindowsAssetFile Open(string path, bool create = false)
        {
            var item = WindowsAssetFile.Open(path,create:create);
            leases.Add(item);
            return item;
        }
        var steps = new List<ProjectSwitch>();
        var moves = new List<(WindowsAssetFile? Old, WindowsAssetFile Next, string Target)>();
        ProjectJournal? journal = null;
        try
        {
            try
            {
                foreach (var change in descriptions)
                {
                    string target = project.Full(change.Path);
                    string parent = project.Root;
                    foreach (string part in change.Path.Split('/')[..^1]) parent = Ensure(parent,part);
                    var old = change.Before == null ? null : Open(target);
                    if (old != null && (!observed[change.Path].StartsWith(old.Identity + ":", StringComparison.Ordinal) ||
                        old.Hash(ProjectRecovery.MaximumBytes) != change.Before))
                        throw new IOException("写入前检测到外部变动 " + target);
                    var staged = Open(Path.Combine(folder, ProjectRecovery.After(steps.Count)),true);
                    staged.Write(proposed[change.Path]);
                    if (staged.Hash(ProjectRecovery.MaximumBytes) != change.After) throw new IOException("暂存文件不一致。");
                    moves.Add((old, staged, target));
                    steps.Add(new(change.Path, old?.Identity, change.Before, staged.Identity, change.After));
                }
                journal = new(1, review.Id, project.ProjectId, ProjectFile, pins.ObservedIdentity(project.Root),
                    review.Before, review.Candidate, [.. steps])
                {
                    LevelProfile = review.Kind==ProjectChangeKind.EditLevels ? review.Selection.ProfileId : null
                };
                Open(file,true).Write(StarterProject.Json(journal));
                // Rename only retained, verified handles. No pathname overwrite.
                for (int i = 0; i < moves.Count; i++)
                {
                    var move = moves[i];
                    move.Old?.Rename(Path.Combine(folder, ProjectRecovery.Before(i)));
                    move.Next.Rename(move.Target);
                    afterSwitch?.Invoke(i);
                }
            }
            finally { foreach (var item in leases) item.Dispose(); }
            beforeFinalize?.Invoke();
            var installed = new PluginProjectSnapshot(project.FilePath,scan:true,export:true);
            if (installed.Revision != review.Candidate || installed.Saved.ProjectId != project.ProjectId)
                throw new IOException("提交后的项目与审阅内容不一致。");
            ProjectRecovery.Mark(folder,"committed",review.Id);
        }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        {
            if (journal != null)
            {
                try { ProjectRecovery.RollBack(project.Root, folder, journal); }
                catch (Exception conflict)
                {
                    throw new IOException($"已保留恢复记录 {file}。{conflict.Message}", new AggregateException(error, conflict));
                }
            }
            throw new IOException($"变更未提交。已保留暂存记录 {folder}。{error.Message}",error);
        }
        project.Adopt(review.Selection, manifestHash);
        RecoveryPath = null;
        Cancel();
    }
}
