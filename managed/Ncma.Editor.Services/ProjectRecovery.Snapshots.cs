using Ncma.Assets.Authoring.Storage;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed partial class ProjectRecovery
{
    // Accept only the operations the editor can actually prepare. A filename
    // allow-list alone would let a forged journal claim an existing profile
    // as a newly created file.
    private static void ValidateChange(ProjectJournal journal)
    {
        var steps = journal.Steps;
        if (journal.LevelProfile != null)
        {
            ValidateLevelSteps(journal);
            return;
        }
        if (steps is [
            { Path: ProjectChanges.DemoScene, OldHash: null }, { OldHash: not null },
            { Path: ProjectChanges.DemoProfile, OldHash: null }] && steps[1].Path == journal.Project) return;
        if (steps[^1].Path == PluginProjectSnapshot.Settings)
        {
            if (steps[0] is { Path: NetworkPackage.Manifest, OldHash: null } &&
                steps[0].NewHash == CookGraph.Hash(NetworkPackage.Read()))
            {
                int index = 1;
                if (steps[^1].OldHash == null)
                {
                    if (steps.Length < 3 || steps[1].Path != journal.Project || steps[1].OldHash == null)
                        throw new IOException("恢复记录缺少原项目清单。");
                    index++;
                }
                if (steps[index..^1].All(s => s.OldHash != null && s.Path.StartsWith(
                    "Settings/BuildProfiles/",StringComparison.Ordinal))) return;
            }
            else if (steps[^1].OldHash != null && (steps.Length == 1 ||
                steps.Length == 2 && steps[0].Path == NetworkPackage.Profile)) return;
        }
        throw new IOException("恢复记录中的路径或操作顺序与项目变更不符。");
    }

    // The automatic in-process rollback already owns the reviewed journal.
    // On restart, reconstruct both views from pinned handles before the first
    // rename. Nothing in the journal grants permission to execute a project.
    private static void CheckSnapshots(string root, ProjectJournal journal,
        Dictionary<string,(WindowsAssetFile? Old, WindowsAssetFile Next)> documents)
    {
        var before = new Dictionary<string,byte[]>(StringComparer.Ordinal);
        var after = new Dictionary<string,byte[]>(StringComparer.Ordinal);
        var absent = new HashSet<string>(StringComparer.Ordinal);
        long budget = 128L * 1024 * 1024;
        byte[] Read(WindowsAssetFile file)
        {
            if (file.Length > budget) throw new IOException("恢复记录超出读取上限。");
            budget -= file.Length;
            return file.Read(MaximumBytes);
        }
        foreach (var (name, files) in documents)
        {
            after.Add(name,Read(files.Next));
            if (files.Old == null) absent.Add(name);
            else before.Add(name,Read(files.Old));
        }
        var path = Path.Combine(root,journal.Project);
        var original = new PluginProjectSnapshot(path,scan:true,export:true,documents:before,absent:absent);
        var proposed = new PluginProjectSnapshot(path,scan:true,export:true,documents:after);
        if (original.Revision != journal.Before || proposed.Revision != journal.After ||
            original.Saved.ProjectId != journal.ProjectId || proposed.Saved.ProjectId != journal.ProjectId)
            throw new IOException("恢复记录与原项目或候选版本不符，未移动任何文件。");
        if (journal.LevelProfile is { } profile)
            VerifyLevelChange(profile,journal,original,proposed,before,after);
    }
}
