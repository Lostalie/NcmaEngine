using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.Json.Nodes;
using Ncma.Export;
using Ncma.Scene;

namespace Ncma.Editor.Services;

public enum ProjectChangeKind { AddDemo, RegisterNetwork, EnableLoopback, DisableLoopback, EditLevels }

public sealed record ProjectFileChange(string Path, string? Before, string After, string Summary);
public sealed record ProjectChangeReview(Guid Id, ProjectChangeKind Kind, AuthoringStamp Selection,
    EditorViewStamp Edit, string Before, string Candidate, string Fingerprint,
    ImmutableArray<ProjectFileChange> Files, long Created);

/// <summary>Explicit editor-owned changes. These are not general plugin permissions.</summary>
public sealed partial class ProjectChanges(AuthoringSession project, EditorWorkspace editor, BehaviourWorkspace scripts)
{
    internal const string DemoScene = "Scenes/Demo.ncmascene";
    internal const string DemoProfile = "Settings/BuildProfiles/Demo.ncexport";
    private const string Settings = PluginProjectSnapshot.Settings;
    private const string Network = NetworkPackage.Id;
    private readonly Dictionary<string, byte[]> proposed = new(StringComparer.Ordinal);
    private readonly List<ProjectFileChange> descriptions = [];
    private string ProjectFile => Path.GetFileName(project.FilePath);
    public ProjectChangeReview? Review { get; private set; }
    public string? RecoveryPath { get; private set; }

    public void Cancel()
    {
        Review = null;
        proposed.Clear();
        descriptions.Clear();
        Comparison = [];
    }

    private static JsonObject Parse(byte[] file) =>
        JsonNode.Parse(file)?.AsObject() ?? throw new InvalidDataException("项目配置不是对象。");

    private void Write(string relative, byte[] content, string description, byte[]? original = null)
    {
        if (original != null && content.AsSpan().SequenceEqual(original)) return;
        if (descriptions.Count == 16) throw new InvalidDataException("一次变更最多涉及 16 份文件。");
        proposed.Add(relative, content);
        descriptions.Add(new(relative, original == null ? null : CookGraph.Hash(original), CookGraph.Hash(content), description));
    }

    private void CheckIdle()
    {
        project.RequireOffline();
        if (editor.Owner.Play != null || editor.HasDraft || scripts.Building != null ||
            editor.Owner.Edit!.State is { Dirty:true } or { EditBusy:true } or { HistoryInvalidated:true })
            throw new InvalidOperationException("请先保存场景并停止运行或编译。");
    }

    public ProjectChangeReview Preview(ProjectChangeKind kind) => Preview(kind, null);

    public ProjectChangeReview PreviewLevels(LevelDraft draft) => Preview(ProjectChangeKind.EditLevels, draft);

    private ProjectChangeReview Preview(ProjectChangeKind kind, LevelDraft? draft)
    {
        CheckIdle();
        Cancel();
        var selection = project.Stamp;
        var inputs = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var saved = project.Snapshot(selection, true, (key, bytes) => inputs[key] = bytes);
        project.RequireSavedEntry(selection,saved);
        CheckDomains(saved, kind, inputs);
        switch (kind)
        {
            case ProjectChangeKind.EditLevels when draft != null:
                ReviewLevels(saved, inputs, draft);
                break;
            case ProjectChangeKind.AddDemo: Demo(saved); break;
            case ProjectChangeKind.RegisterNetwork:
            case ProjectChangeKind.EnableLoopback:
            case ProjectChangeKind.DisableLoopback: ConfigureNetwork(saved, inputs, kind); break;
            default: throw new ArgumentOutOfRangeException(nameof(kind));
        }
        var candidateFiles = new Dictionary<string,byte[]>(StringComparer.Ordinal);
        var next = new PluginProjectSnapshot(project.FilePath, scan:true, export:true, documents:proposed,
            capture:(key, bytes) => candidateFiles[key] = bytes);
        CheckDomains(next, kind, inputs);
        foreach (var profile in next.Analysis.Profiles.Values)
        {
            var resolved = next.Analysis.Resolve(profile.ProfileId);
            if (!resolved.StartupOrder.Any(p => p.Manifest.Id == Network)) continue;
            NetworkPackage.RequireExperiment(resolved);
        }
        string stamp = VerifyPaths();
        var id = Guid.NewGuid();
        string fingerprint = WorkflowEvidenceRules.Digest(new { id, selection, edit = editor.Stamp, kind, paths = stamp,
            saved.Revision, candidate = next.Revision, descriptions });
        if (kind == ProjectChangeKind.AddDemo) Comparison = Compare(next,candidateFiles);
        return Review = new(id, kind, selection, editor.Stamp, saved.Revision, next.Revision,
            fingerprint, [.. descriptions], Stopwatch.GetTimestamp());
    }

    private void CheckDomains(PluginProjectSnapshot snapshot, ProjectChangeKind kind, Dictionary<string, byte[]> inputs)
    {
        if (snapshot.Saved.ProjectId != project.ProjectId) throw new InvalidDataException("项目 ID 已变化。");
        foreach (var issue in snapshot.Issues)
            if (!GameExportWorkspace.NeedsCompiler(issue))
                throw new InvalidDataException($"{issue.File} · {issue.Code}");
        if (kind is ProjectChangeKind.EnableLoopback or ProjectChangeKind.DisableLoopback &&
            snapshot.Issues.Any(GameExportWorkspace.NeedsCompiler))
            scripts.RequireStandaloneSources(inputs);
    }

    private void Demo(PluginProjectSnapshot saved)
    {
        var p = saved.Analysis.Project;
        var release = saved.Analysis.Profiles.GetValueOrDefault("release");
        if (release?.Purpose != BuildPurpose.Release || release.Scenes.Origin != ValueOrigin.Profile ||
            project.Profile.ProfileId != release.ProfileId || p.Scenes.Contains(DemoScene) ||
            saved.Analysis.Profiles.ContainsKey("demo"))
            throw new InvalidOperationException("请选择显式限定场景的 release 配置，且项目中不能已有 Demo。");
        var scene = p.CaptureScene(release.StartupScene.Value) with { Name = "Demo" };
        Write(DemoScene, SceneDocumentCodec.Encode(scene), "复制 " + release.StartupScene.Value + " 为独立可编辑场景");
        var node = Parse(saved.ProjectBytes);
        node["scenes"] = new JsonArray(p.Scenes.Append(DemoScene).Select(s => (JsonNode?)JsonValue.Create(s)).ToArray());
        var demo = new JsonObject
        {
            ["schemaVersion"] = 2, ["profileId"] = "demo", ["purpose"] = "Demo",
            ["configuration"] = "Release", ["runtimeMode"] = release.RuntimeMode.Value,
            ["startupScene"] = DemoScene, ["scenes"] = new JsonArray(DemoScene),
            ["plugins"] = new JsonArray(release.Plugins.Value.Where(id => id != Network)
                .Select(id => (JsonNode?)JsonValue.Create(id)).ToArray()),
            ["brand"] = new JsonObject { ["displayName"] = p.Name + " Demo", ["version"] = "1.0.0" }
        };
        if (p.Selection.Plugins.Any(c => c.Manifest.Id == Network)) demo["excludePlugins"] = new JsonArray(Network);
        Write(ProjectFile, StarterProject.Json(node), "登记试玩场景，保留正式入口和项目 ID", saved.ProjectBytes);
        Write(DemoProfile, StarterProject.Json(demo), "仅含试玩入口，存档槽 demo，不继承正式版动态资源");
    }

    private void ConfigureNetwork(PluginProjectSnapshot saved, Dictionary<string, byte[]> inputs, ProjectChangeKind kind)
    {
        var existing = saved.Saved.Saved.SingleOrDefault(c => c.Manifest.Id == Network);
        bool install = kind == ProjectChangeKind.RegisterNetwork;
        bool enable = kind == ProjectChangeKind.EnableLoopback;
        if (install != (existing == null)) throw new InvalidOperationException("请先核对 game.network 的登记状态。");
        var settings = saved.SettingsBytes == null
            ? new JsonObject { ["schemaVersion"] = 2, ["plugins"] = new JsonArray() } : Parse(saved.SettingsBytes);
        var plugins = settings["plugins"]!.AsArray();
        if (install)
        {
            Write(NetworkPackage.Manifest, NetworkPackage.Read(), "登记受信示例的传输、会话、同步和编辑检查模块");
            plugins.Add(new JsonObject { ["id"] = Network, ["version"] = "1.0.0",
                ["manifest"] = NetworkPackage.Manifest, ["enabled"] = false });
            if (saved.SettingsBytes == null)
            {
                var node = Parse(saved.ProjectBytes);
                node["pluginSettings"] = Settings;
                Write(ProjectFile, StarterProject.Json(node), "引用插件选择文件", saved.ProjectBytes);
            }
            foreach (var profile in saved.Analysis.Profiles.Values)
            {
                if (!profile.Distributable) continue;
                if (!inputs.TryGetValue(profile.File, out var raw))
                    throw new InvalidOperationException("需先保存显式的发布配置。");
                var node = Parse(raw);
                node["excludePlugins"] ??= new JsonArray();
                node["excludePlugins"]!.AsArray().Add(Network);
                Write(profile.File, StarterProject.Json(node), "发布时排除 game.network", raw);
            }
        }
        else
        {
            NetworkPackage.Require(existing!);
            if (existing!.Enabled == enable) throw new InvalidOperationException("联网插件的启用状态未变化。");
            plugins.Single(n => n!["id"]!.GetValue<string>() == Network)!["enabled"] = enable;
            inputs.TryGetValue(NetworkPackage.Profile, out var old);
            if (old != null)
            {
                var previous = saved.Analysis.Profiles[NetworkPackage.ProfileId];
                if (previous.File != NetworkPackage.Profile || previous.Purpose != BuildPurpose.Development ||
                    previous.Plugins.Value.Any(id => id != Network)) throw new IOException("已有其他联网试验配置。");
            }
            var profile = old == null ? new JsonObject
            {
                ["schemaVersion"] = 2, ["profileId"] = NetworkPackage.ProfileId, ["purpose"] = "Development",
                ["configuration"] = "Debug", ["startupScene"] = saved.Analysis.Project.StartupScene,
                ["scenes"] = new JsonArray(saved.Analysis.Project.StartupScene)
            } : Parse(old);
            profile["plugins"] = enable ? new JsonArray(Network) : new JsonArray();
            profile["excludePlugins"] = enable ? new JsonArray() : new JsonArray(Network);
            Write(NetworkPackage.Profile, StarterProject.Json(profile), enable ? "只在开发宿主中开启本机回环" : "保留配置，移除联网选择", old);
        }
        Write(Settings, StarterProject.Json(settings), install ? "首次登记，默认关闭" : enable ? "启用联网试验" : "关闭联网", saved.SettingsBytes);
    }
}
