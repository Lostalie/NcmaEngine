using System.Collections.Immutable;
using System.Text.Json.Nodes;
using Ncma.Export;
using Ncma.Scene;

namespace Ncma.Editor.Services;

public sealed record LevelObject(Guid Id, string Name);
public sealed record LevelSource(string Scene, ImmutableArray<LevelObject> Anchors);

// This draft has no write capability. The ProjectChanges transaction checks saved bytes twice.
public sealed class LevelDraft
{
    internal string Revision { get; }
    internal AuthoringStamp Selection { get; }
    private readonly ImmutableArray<LevelDefinition> original;
    private readonly Dictionary<string,string> copies = new(StringComparer.Ordinal);
    internal IReadOnlyDictionary<string,string> Copies => copies;
    public ImmutableArray<LevelSource> Sources { get; private set; }
    public ImmutableArray<LevelDefinition> Levels { get; private set; }
    public string Entry { get; private set; }

    internal LevelDraft(PluginProjectSnapshot saved, AuthoringStamp stamp)
    {
        Revision = saved.Revision;
        Selection = stamp;
        var model = saved.Analysis.Project;
        var profile = saved.Analysis.Profiles[stamp.ProfileId];
        original = profile.Levels;
        Entry = profile.StartupScene.Value;
        Sources = [.. model.Scenes.Select(path => new LevelSource(path,
            [.. model.CaptureScene(path).Objects.Where(o => o.Components.Any(c => c.TypeId == "ncma.transform"))
                .Select(o => new LevelObject(o.Id, o.Name))]))];
        Levels = profile.Levels.IsEmpty
            ? [.. profile.Scenes.Value.Select((path,i) => new LevelDefinition("level-" + (i+1), path, [], []))]
            : profile.Levels;
    }

    public LevelDefinition? Find(string path) => Levels.FirstOrDefault(level => level.Scene == path);

    public void Set(string scene, string id, bool entry = false)
    {
        if (!Sources.Any(s => s.Scene == scene)) throw new ArgumentException("请选择项目内场景。");
        var old = Find(scene);
        if (old == null) Levels = Levels.Add(new(id, scene, [], []));
        else if (old.Id != id)
        {
            var previous = original.FirstOrDefault(l => l.Scene == scene);
            var aliases = previous == null ? [] : Rename(previous.Aliases,previous.Id,id);
            Levels = Levels.Replace(old,old with { Id=id, Aliases=aliases });
        }
        if (entry) Entry = scene;
    }

    private static ImmutableArray<string> Rename(ImmutableArray<string> aliases, string old, string next) =>
        old == next ? aliases : aliases.Remove(next).Add(old);

    public string Duplicate(string scene)
    {
        var source = Find(scene) ?? throw new ArgumentException("请先加入关卡。");
        var token = Guid.NewGuid().ToString("N");
        string path = $"Scenes/Level-{token}.ncmascene";
        string id = "level-" + token[..12];
        var added = new LevelDefinition(id,path,[.. source.Checkpoints.Select(p => p with { Aliases=[] })],[]);
        copies.Add(path,copies.GetValueOrDefault(scene,scene));
        Sources = Sources.Add(new(path,Sources.Single(s => s.Scene==scene).Anchors));
        Levels = Levels.Insert(Levels.IndexOf(source)+1,added);
        return path;
    }

    public void Move(string scene,int index)
    {
        if ((uint)index >= Levels.Length) throw new ArgumentOutOfRangeException(nameof(index));
        var level = Find(scene) ?? throw new ArgumentException("关卡不在当前配置。");
        Levels = Levels.Remove(level).Insert(index,level);
    }

    public void Remove(string scene)
    {
        if (scene == Entry) throw new InvalidOperationException("请先设置其他启动关卡。");
        Levels = Levels.Remove(Find(scene) ?? throw new ArgumentException("场景不在当前配置。"));
        if (copies.Remove(scene)) Sources = Sources.Remove(Sources.Single(s => s.Scene==scene));
    }

    public void SetCheckpoint(string scene, string key, Guid anchor, string? previous = null)
    {
        var level = Find(scene) ?? throw new ArgumentException("请先加入关卡。");
        if (!Sources.Single(s => s.Scene == scene).Anchors.Any(a => a.Id == anchor))
            throw new ArgumentException("请选择关卡内带变换的对象。");
        var points = level.Checkpoints;
        if (previous == null) points = points.Add(new(key, anchor, []));
        else
        {
            var old = points.Single(p => p.Id == previous);
            points = points.Replace(old, new(key, anchor,
                previous == key ? old.Aliases : Rename(old.Aliases, previous, key)));
        }
        Levels = Levels.Replace(level, level with { Checkpoints = points });
    }

    public void RemoveCheckpoint(string scene, string key)
    {
        var level = Find(scene) ?? throw new ArgumentException("请先加入关卡。");
        Levels = Levels.Replace(level, level with { Checkpoints = level.Checkpoints.Remove(
            level.Checkpoints.Single(p => p.Id == key)) });
    }
}

public sealed partial class ProjectChanges
{
    public LevelDraft OpenLevels()
    {
        CheckIdle();
        Cancel();
        var stamp = project.Stamp;
        var saved = project.Snapshot(stamp, true);
        project.RequireSavedEntry(stamp, saved);
        if (saved.Analysis.Profiles[stamp.ProfileId].Purpose == BuildPurpose.LowSpec)
            throw new InvalidOperationException("请在对应的正式版配置中编辑关卡。");
        return new(saved, stamp);
    }

    private void ReviewLevels(PluginProjectSnapshot saved, Dictionary<string,byte[]> inputs, LevelDraft draft)
    {
        if (draft.Selection != project.Stamp || draft.Revision != saved.Revision)
            throw new InvalidOperationException("项目已变化，请重新打开关卡目录。");
        var profile = saved.Analysis.Profiles[project.Profile.ProfileId];
        if (draft.Copies.Count != 0)
        {
            var authoring = saved.Analysis.Project;
            foreach (var (target,source) in draft.Copies)
            {
                var copy = draft.Find(target) ?? throw new InvalidDataException("副本不在目录中。");
                var scene = authoring.CaptureScene(source) with { Name = copy.Id };
                Write(target,SceneDocumentCodec.Encode(scene),$"复制 {source} 到 {copy.Id}，保留展开对象，不继承模板链接");
            }
            var manifest = Parse(saved.ProjectBytes);
            manifest["scenes"] = new JsonArray(authoring.Scenes.Concat(draft.Copies.Keys)
                .Select(path => (JsonNode?)JsonValue.Create(path)).ToArray());
            Write(ProjectFile,StarterProject.Json(manifest),"登记场景副本，保留项目 ID",saved.ProjectBytes);
        }
        foreach (var p in saved.Analysis.Profiles.Values.Where(item => item.ProfileId == profile.ProfileId ||
            item.Purpose == BuildPurpose.LowSpec && item.ReferenceProfile == profile.ProfileId))
        {
            if (!inputs.TryGetValue(p.File, out var raw))
                throw new InvalidOperationException("请先保存显式发布配置。");
            var node = Parse(raw);
            if (node["schemaVersion"]!.GetValue<int>() < 2)
                throw new InvalidOperationException("关卡目录需要第 2 版或更新的发布配置。");
            node["schemaVersion"] = 3;
            node["startupScene"] = draft.Entry;
            node["scenes"] = new JsonArray(draft.Levels.Select(l => (JsonNode?)JsonValue.Create(l.Scene)).ToArray());
            node["levels"] = JsonNode.Parse(StarterProject.Json(draft.Levels.Select(l => new {
                id = l.Id, scene = l.Scene, aliases = l.Aliases, checkpoints = l.Checkpoints.Select(point =>
                    new { id = point.Id, objectId = point.ObjectId, aliases = point.Aliases })
            })));
            Write(p.File, StarterProject.Json(node), $"关卡 {draft.Levels.Length} 份 · 入口 {draft.Entry}", raw);
        }
        if (descriptions.Count == 0) throw new InvalidOperationException("关卡目录没有变化。");
        Comparison = [.. draft.Levels.SelectMany(level => new[] {
            $"{(level.Scene == draft.Entry ? "入口" : "关卡")}   {level.Id}   →   {level.Scene}"
        }.Concat(level.Checkpoints.Select(point => $"    {point.Id}   →   {point.ObjectId:D}")))];
    }
}
