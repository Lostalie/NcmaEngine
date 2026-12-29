using System.Collections.Immutable;
using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

public readonly record struct AuthoringStamp(Guid Window, ulong Generation, Guid ProjectId,
    string Identity, string ProfileId, string Scene);

/// <summary>One authoring window. Document revisions stay with the edit session.
/// A stamp identifies a selection. An input review additionally pins the saved bytes.</summary>
public sealed partial class AuthoringSession : IDisposable
{
    private readonly int owner = Environment.CurrentManagedThreadId;
    private readonly Guid window = Guid.NewGuid();
    private ulong generation = 1;
    private bool closed, experiment;
    private EditorWorkspace? boundEditor;
    internal void BindEditor(EditorWorkspace workspace)
    {
        Verify(Stamp);
        if (boundEditor != null && !ReferenceEquals(boundEditor,workspace))
            throw new InvalidOperationException("项目已绑定到其他场景工作区。");
        boundEditor = workspace;
    }

    internal void RequireSavedEntry(AuthoringStamp expected, PluginProjectSnapshot saved)
    {
        Verify(expected);
        if (boundEditor == null) return;
        var state = boundEditor.Owner.Edit!.State;
        string scene = saved.Analysis.Profiles[expected.ProfileId].StartupScene.Value;
        if (boundEditor.Owner.Play != null || state.Dirty || state.EditBusy || state.HistoryInvalidated ||
            boundEditor.HasDraft || scene != Profile.StartupScene.Value ||
            !string.Equals(state.FilePath,Full(scene),StringComparison.OrdinalIgnoreCase) ||
            !Scene.SceneDocumentCodec.Encode(saved.Analysis.Project.CaptureScene(scene))
                .AsSpan().SequenceEqual(boundEditor.Owner.Document.CaptureBytes()))
            throw new InvalidOperationException("请停止运行，打开当前配置入口并核对已保存的场景。");
    }
    internal void OpenExperiment(AuthoringStamp selection)
    {
        RequireCurrent(selection);
        RequireOffline();
        experiment = true;
    }
    internal void CloseExperiment() { Verify(Stamp); experiment = false; }
    internal void RequireOffline()
    {
        Verify(Stamp);
        if (experiment) throw new InvalidOperationException("请先停止本机回环。");
    }
    private string identity;
    private string rootIdentity;
    private PluginProjectSnapshot data;
    public string FilePath { get; }
    public string Root { get; }
    public Guid ProjectId => data.Saved.ProjectId;
    public string Name => data.Saved.Name;
    public AuthoringProject Project => data.Analysis.Project;
    public ImmutableArray<BuildProfile> Profiles => [.. data.Analysis.Profiles.Values];
    public BuildProfile Profile { get; private set; }
    public string ScenePath { get; private set; }
    public AuthoringStamp Stamp => new(window, generation, ProjectId, identity, Profile.ProfileId, ScenePath);
    public PluginDraft Selection => data.Saved;
    public string StartupFingerprint => WorkflowEvidenceRules.Digest(new { identity, data.Revision });

    // Reject missing, ambiguous and unknown schema markers before either loader can run.
    public static int Schema(string path)
    {
        string file = WorkflowPhysicalPins.Absolute(Path.GetFullPath(path));
        if (!file.EndsWith(".ncmaproject", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("请选择 .ncmaproject 文件。");
        using var pins = new WorkflowPhysicalPins();
        pins.Observe(file, 65536);
        using var doc = JsonDocument.Parse(File.ReadAllBytes(file));
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object ||
            root.EnumerateObject().Count(p => p.NameEquals("schemaVersion")) != 1 ||
            root.GetProperty("schemaVersion") is not { ValueKind: JsonValueKind.Number } schema ||
            !schema.TryGetInt32(out int version) || version is not (1 or 2))
            throw new ArgumentException("无法识别项目版本 " + file);
        return version;
    }

    public AuthoringSession(string path)
    {
        FilePath = WorkflowPhysicalPins.Absolute(Path.GetFullPath(path));
        Root = Path.GetDirectoryName(FilePath)!;
        using var pins = new WorkflowPhysicalPins();
        identity = GameExportWorkspace.ProjectIdentity(FilePath, pins);
        rootIdentity = pins.ObservedIdentity(Root);
        data = new(FilePath, scan: false, export: true);
        Profile = Profiles.FirstOrDefault(p => p.Purpose == BuildPurpose.Release) ?? Profiles.First();
        ScenePath = Full(Profile.StartupScene.Value);
    }

    internal string Full(string relative) => WorkflowPhysicalPins.Absolute(
        Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar)));

    private void Verify(AuthoringStamp expected)
    {
        ObjectDisposedException.ThrowIf(closed, this);
        if (owner != Environment.CurrentManagedThreadId || expected != Stamp)
            throw new InvalidOperationException("项目窗口、场景或配置已变化，请重新操作。");
    }

    internal void Require(AuthoringStamp expected, WorkflowPhysicalPins pins)
    {
        Verify(expected);
        if (GameExportWorkspace.ProjectIdentity(FilePath, pins) != identity)
            throw new IOException("项目或所在目录已被替换，请在新窗口重新打开。");
    }

    public void RequireCurrent(AuthoringStamp expected)
    {
        using var pins = new WorkflowPhysicalPins();
        Require(expected, pins);
    }

    internal PluginProjectSnapshot Snapshot(AuthoringStamp expected, bool scan,
        Action<string, byte[]>? capture = null)
    {
        using var pins = new WorkflowPhysicalPins();
        Require(expected, pins);
        var next = new PluginProjectSnapshot(FilePath, scan, capture: capture, export: true);
        if (next.Saved.ProjectId != ProjectId || !next.Analysis.Profiles.ContainsKey(Profile.ProfileId))
            throw new InvalidOperationException("当前项目或配置不可用。");
        return next;
    }

    public PluginSettingsSession OpenPlugins(AuthoringStamp expected)
    {
        using var pins = new WorkflowPhysicalPins();
        Require(expected, pins);
        RequireOffline();
        return new(FilePath, this, expected);
    }

    public GameExportWorkspace OpenExport(AuthoringStamp expected)
    {
        using var pins = new WorkflowPhysicalPins();
        Require(expected, pins);
        RequireOffline();
        return new(FilePath, this, expected);
    }

    public void SelectProfile(AuthoringStamp expected, string id, EditorWorkspace workspace, bool discard = false)
    {
        RequireOffline();
        if (boundEditor != null && !ReferenceEquals(workspace,boundEditor))
            throw new InvalidOperationException("禁止使用其他窗口的工作区切换配置。");
        var next = Snapshot(expected, false);
        if (!next.Analysis.Profiles.TryGetValue(id, out var profile))
            throw new InvalidOperationException("未找到配置 " + id);
        string scene = Full(profile.StartupScene.Value);
        if (workspace.Owner.Play != null || workspace.HasDraft || workspace.Owner.Edit!.State.EditBusy)
            throw new InvalidOperationException("请先停止运行并完成当前编辑。");
        if (workspace.Owner.Edit.State.Dirty && !discard)
            throw new InvalidOperationException("请先保存场景，或返回场景工作区确认放弃更改。");
        if (discard || !string.Equals(workspace.Owner.Edit.State.FilePath, scene, StringComparison.OrdinalIgnoreCase))
        {
            workspace.Open(workspace.Stamp, scene, discard);
        }
        data = next;
        Profile = profile;
        ScenePath = scene;
        generation = checked(generation + 1);
    }

    public void TrackScene(string? path)
    {
        Verify(Stamp);
        string next = path is null ? "" : Path.GetFullPath(path);
        if (string.Equals(ScenePath, next, StringComparison.OrdinalIgnoreCase)) return;
        ScenePath = next;
        generation = checked(generation + 1);
    }

    // Only the editor's own successful project transaction can renew the file identity.
    internal void Adopt(AuthoringStamp expected, string approvedManifestHash)
    {
        Verify(expected);
        using var pins = new WorkflowPhysicalPins();
        var newIdentity = GameExportWorkspace.ProjectIdentity(FilePath, pins);
        if (pins.ObservedIdentity(Root) != rootIdentity) throw new IOException("项目目录已替换。");
        var next = new PluginProjectSnapshot(FilePath, false, export: true);
        if (next.Saved.ProjectId != ProjectId || CookGraph.Hash(next.ProjectBytes) != approvedManifestHash ||
            !next.Analysis.Profiles.TryGetValue(Profile.ProfileId, out var profile))
            throw new IOException("项目保存结果与预览不符。");
        data = next;
        Profile = profile;
        identity = newIdentity;
        generation = checked(generation + 1);
    }

    public void Dispose()
    {
        if (closed) return;
        Verify(Stamp);
        RequireOffline();
        closed = true;
    }
}
