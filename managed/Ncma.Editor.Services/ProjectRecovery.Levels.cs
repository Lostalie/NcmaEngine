using System.Text.Json.Nodes;
using Ncma.Export;
using Ncma.Scene;

namespace Ncma.Editor.Services;

public sealed partial class ProjectRecovery
{
    // Copied scenes are always created under a generated name. A level review
    // may never overwrite an existing scene or create/remove an export profile.
    private static bool LevelCopyPath(string value)
    {
        const string prefix = "Scenes/Level-", suffix = ".ncmascene";
        return value.Length == prefix.Length + 32 + suffix.Length &&
            value.StartsWith(prefix,StringComparison.Ordinal) && value.EndsWith(suffix,StringComparison.Ordinal) &&
            Guid.TryParseExact(value.AsSpan(prefix.Length,32),"N",out var guid) && guid != Guid.Empty &&
            value == $"{prefix}{guid:N}{suffix}";
    }

    private static void ValidateLevelSteps(ProjectJournal journal)
    {
        var steps = journal.Steps;
        int copies = steps.TakeWhile(s => LevelCopyPath(s.Path) && s.OldHash==null).Count();
        int first = copies;
        if (copies > 0)
        {
            if (copies >= steps.Length || steps[copies].Path != journal.Project || steps[copies].OldHash==null)
                throw new IOException("关卡副本缺少项目清单。");
            first++;
        }
        if (journal.LevelProfile is not { Length: >0 and <=96 } || first >= steps.Length ||
            !steps[first..].All(s => s.OldHash!=null && s.Path.StartsWith("Settings/BuildProfiles/",StringComparison.Ordinal)))
            throw new IOException("关卡变更只允许更新已有的发布配置。");
    }

    private static void VerifyLevelChange(string profile,ProjectJournal journal,PluginProjectSnapshot original,
        PluginProjectSnapshot proposed,Dictionary<string,byte[]> before,Dictionary<string,byte[]> after)
    {
        if (!original.Analysis.Profiles.TryGetValue(profile,out var main) || main.Purpose==BuildPurpose.LowSpec ||
            !proposed.Analysis.Profiles.TryGetValue(profile,out var target) || target.Levels.IsEmpty)
            throw new IOException("恢复记录中的关卡配置无效。");
        var family = original.Analysis.Profiles.Values.Where(p => p.ProfileId==profile ||
            p.Purpose==BuildPurpose.LowSpec && p.ReferenceProfile==profile).ToDictionary(p => p.File,StringComparer.Ordinal);
        var copies = journal.Steps.TakeWhile(s => LevelCopyPath(s.Path)).Select(s => s.Path).ToArray();
        if (copies.Length!=0)
        {
            var project = original.Analysis.Project;
            var manifest = JsonNode.Parse(before[journal.Project])!.AsObject();
            manifest["scenes"] = new JsonArray(project.Scenes.Concat(copies)
                .Select(path => (JsonNode?)JsonValue.Create(path)).ToArray());
            if (!JsonNode.DeepEquals(manifest,JsonNode.Parse(after[journal.Project])))
                throw new IOException("关卡副本以外的项目字段发生了变化。");
            foreach (string path in copies)
            {
                var copy = target.Levels.SingleOrDefault(level => level.Scene==path);
                if (copy == null || project.Scenes.Contains(path) ||
                    !project.Scenes.Any(p => SceneDocumentCodec.Encode(project.CaptureScene(p) with { Name=copy.Id })
                        .AsSpan().SequenceEqual(after[path])))
                    throw new IOException("候选关卡不是已登记场景的副本。");
            }
        }
        foreach (var (file,bytes) in before)
        {
            if (file==journal.Project) continue;
            if (!family.TryGetValue(file,out var previous))
                throw new IOException("关卡恢复涉及无关配置。");
            var changed = proposed.Analysis.Resolve(previous.ProfileId).Profile;
            if (changed.File!=file || changed.Levels.IsEmpty || changed.StartupScene.Value!=target.StartupScene.Value ||
                !changed.Scenes.Value.SequenceEqual(target.Scenes.Value)) throw new IOException("关卡目录不一致。");
            var a = JsonNode.Parse(bytes)!.AsObject();
            var b = JsonNode.Parse(after[file])!.AsObject();
            if (a["schemaVersion"]!.GetValue<int>() is not (2 or 3) || b["schemaVersion"]!.GetValue<int>()!=3)
                throw new IOException("关卡配置版本无效。");
            foreach (var field in new[]{"schemaVersion","scenes","startupScene","levels"})
            {
                a.Remove(field);
                b.Remove(field);
            }
            if (!JsonNode.DeepEquals(a,b)) throw new IOException("关卡以外的配置字段已变化。");
        }
    }
}
