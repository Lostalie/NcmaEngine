using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;
using Ncma.Editor.Core;
using Ncma.Export;
using Ncma.Gameplay;
using Ncma.Scene;

namespace Ncma.Editor.Services;

public sealed record BehaviourSourceReview(Guid Id, AuthoringStamp Project, EditorViewStamp Edit,
    Guid Object, string Path, string Type, bool Create, string FolderId, string SourceHash);
public sealed record BehaviourPlayReview(Guid Id, AuthoringStamp Project, EditorViewStamp Edit,
    string SourceHash, string ImageHash, string Revision, ImmutableArray<string> Types, long Created);

/// <summary>Local editor control only. No automatic builds, code loading or execution on reopen.</summary>
public sealed partial class BehaviourWorkspace
{
    private readonly AuthoringSession project;
    private readonly EditorWorkspace editor;
    private readonly string scratch;
    private BehaviourImage? lastGood;
    private BehaviourInputs? compiled;
    private string? approvedTools;
    public BehaviourSourceReview? SourceReview { get; private set; }
    public BehaviourSourceReview? PendingBinding { get; private set; }
    public BehaviourPreparation? Preparation { get; private set; }
    public BehaviourPlayReview? Execution { get; private set; }
    public BehaviourBuild? Building { get; private set; }
    public ImmutableArray<BehaviourDiagnostic> Diagnostics { get; private set; } = [];
    public string? LastGoodHash => lastGood?.Hash;
    public bool Stale => compiled == null || compiled.Stamp != project.Stamp;
    public ImmutableArray<string> Types => lastGood == null || Stale ? [] : [.. lastGood.Metadata.Names];
    public ImmutableArray<string> BindingTypes => PendingBinding is { } selected && !Stale &&
        lastGood != null && lastGood.Definitions.TryGetValue(selected.Path, out var types) ? types : [];

    public BehaviourWorkspace(AuthoringSession project, EditorWorkspace editor, string outputParent)
    {
        this.project = project;
        this.editor = editor;
        scratch = WorkflowPhysicalPins.Absolute(outputParent);
        project.RequireCurrent(project.Stamp);
        if (!SameScene() || scratch.StartsWith(project.Full(project.Project.ScriptRoot.Value) + "\\", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("请选择本项目的启动场景和独立暂存目录。");
        project.BindEditor(editor);
        editor.Owner.RequireAuthoringApprovals();
    }

    private bool SameScene() => string.Equals(editor.Owner.Edit!.State.FilePath,
        project.ScenePath, StringComparison.OrdinalIgnoreCase);

    private void Idle()
    {
        project.RequireOffline();
        if (Building != null || editor.HasDraft || editor.Owner.Play != null || editor.Owner.Edit!.State.EditBusy)
            throw new InvalidOperationException("请先停止运行、结束编辑或等待编译结束。");
        project.RequireCurrent(project.Stamp);
    }

    private static byte[] Template(string name) => Encoding.UTF8.GetBytes($$"""
        namespace Game;

        public sealed class {{name}} : Ncma.Behaviour
        {
            protected override void OnFixedUpdate(double seconds)
            {
                var transform = GameObject.LocalTransform;
                var input = Context.Input;
                int direction = (input.Held('D') ? 1 : 0) - (input.Held('A') ? 1 : 0);
                transform.Position.X += (float)(direction * 3 * seconds);
                GameObject.LocalTransform = transform;
            }
        }
        """ + "\n");

    private string ScriptRoot => project.Full(project.Project.ScriptRoot.Value);

    public BehaviourSourceReview PreviewSource(Guid target, string nameOrPath, bool create)
    {
        Idle();
        SourceReview = null;
        if (target == Guid.Empty || editor.Owner.Edit!.State.Selection != target)
            throw new InvalidOperationException("请先在检查器选择对象。");
        using var pins = new WorkflowPhysicalPins();
        project.Require(project.Stamp, pins);
        pins.Directory(ScriptRoot);
        string name, path, hash;
        if (create)
        {
            name = ProjectCreation.Segment(nameOrPath);
            if (!(char.IsAsciiLetter(name[0]) || name[0] == '_') ||
                name.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
                throw new ArgumentException("请输入英文类型名，允许下划线和非首位数字。");
            path = Path.Combine(ScriptRoot, name + ".cs");
            if (File.Exists(path) || Directory.Exists(path)) throw new IOException("不会覆盖已有文件 " + path);
            hash = CookGraph.Hash(Template(name));
        }
        else
        {
            path = WorkflowPhysicalPins.Absolute(nameOrPath);
            if (!path.StartsWith(ScriptRoot + "\\", StringComparison.Ordinal) || !path.EndsWith(".cs", StringComparison.Ordinal))
                throw new ArgumentException("请选择当前项目脚本目录内的 .cs 文件。");
            name = Path.GetFileNameWithoutExtension(path);
            hash = pins.Observe(path, 4 * 1024 * 1024).Sha256;
        }
        return SourceReview = new(Guid.NewGuid(), project.Stamp, editor.Stamp, target,
            Path.GetRelativePath(project.Root, path).Replace('\\','/'), "Game." + name, create,
            pins.ObservedIdentity(ScriptRoot), hash);
    }

    public void ConfirmSource(BehaviourSourceReview review)
    {
        Idle();
        if (review == null || !ReferenceEquals(SourceReview, review)) throw new InvalidOperationException("脚本选择已过期。");
        SourceReview = null;
        RequireSelection(review);
        using var pins = new WorkflowPhysicalPins();
        project.Require(review.Project, pins);
        pins.Directory(ScriptRoot);
        if (pins.ObservedIdentity(ScriptRoot) != review.FolderId) throw new IOException("脚本目录已替换。");
        string file = project.Full(review.Path);
        if (review.Create)
        {
            byte[] bytes = Template(Path.GetFileNameWithoutExtension(file));
            if (CookGraph.Hash(bytes) != review.SourceHash) throw new IOException("脚本模板已变化。");
            using var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            stream.Write(bytes);
            stream.Flush(true);
        }
        pins.File(file, review.SourceHash);
        Invalidate();
        PendingBinding = review;
    }

    public void CancelBinding() { SourceReview = null; PendingBinding = null; }

    private void RequireSelection(BehaviourSourceReview review)
    {
        if (review.Project != project.Stamp || review.Edit != editor.Stamp ||
            editor.Owner.Edit!.State.Selection != review.Object || !editor.Owner.Document.GetObjectIds().Contains(review.Object))
            throw new InvalidOperationException("目标对象、文档或项目已变化，请重新选择。");
    }

    internal void RequireStandaloneSources(IReadOnlyDictionary<string, byte[]> inputs)
    {
        // Used only to prove that the shared scripts compile without a
        // reference to game.network. This proof cannot authorize Play.
        if (compiled == null || lastGood == null || project.ProjectId != compiled.Stamp.ProjectId ||
            project.Stamp.Window != compiled.Stamp.Window || new HashSet<string>(compiled.Files.Select(f => f.RelativePath),
                StringComparer.Ordinal).SetEquals(inputs.Keys.Where(k => k.StartsWith(project.Project.ScriptRoot.Value + "/",
                StringComparison.Ordinal) && k.EndsWith(".cs", StringComparison.Ordinal))) == false ||
            compiled.Files.Any(f => !inputs.TryGetValue(f.RelativePath, out var bytes) || CookGraph.Hash(bytes) != f.Sha256))
            throw new InvalidOperationException("请先在“C# 行为与试跑”中编译已保存脚本，确认不依赖联网模块。");
        using var tools = new BehaviourTools();
        if (tools.Hash != approvedTools) throw new InvalidOperationException("脚本引用已改变，请重新编译。");
    }

    private void Invalidate()
    {
        Preparation = null;
        Execution = null;
        compiled = null;
        approvedTools = null;
    }

    private BehaviourInputs Capture()
    {
        var stamp = project.Stamp;
        var state = editor.Owner.Edit!.State;
        if (state.Dirty || state.HistoryInvalidated || !SameScene() || !string.Equals(stamp.Scene,
            project.Full(project.Profile.StartupScene.Value), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("请先打开当前配置的入口场景并保存修改。");
        var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        var snap = project.Snapshot(stamp, true, (file, bytes) => files[file] = bytes);
        foreach (var problem in snap.Issues.Where(i => !GameExportWorkspace.NeedsCompiler(i)))
            throw new InvalidDataException(problem.File + " · " + problem.Code);
        var closure = snap.Analysis.Resolve(stamp.ProfileId);
        if (closure.Profile.StartupScene.Value != project.Profile.StartupScene.Value)
            throw new InvalidOperationException("入口已变化，请重新选择配置。");
        if (closure.Profile.ProfileId == NetworkPackage.ProfileId && closure.Profile.Plugins.Value.Contains(NetworkPackage.Id))
            NetworkPackage.RequireExperiment(closure);
        else if (ExportLibraries.Selected(closure).Any())
            throw new InvalidOperationException("该配置包含独立运行模块。请使用对应的受信试验宿主。");
        var saved = snap.Analysis.Project.CaptureScene(closure.Profile.StartupScene.Value);
        if (!SceneDocumentCodec.Encode(saved).AsSpan().SequenceEqual(editor.Owner.Document.CaptureBytes()))
            throw new IOException("场景已在外部变更，请重新打开后复核。");

        using var pins = new WorkflowPhysicalPins(1536);
        project.Require(stamp, pins);
        var sources = ImmutableArray.CreateBuilder<ProjectFilePreview>();
        var hashes = new List<object>();
        string scripts = snap.Analysis.Project.ScriptRoot.Value + "/";
        foreach (var (key, bytes) in files)
        {
            if (snap.Analysis.Project.Scenes.Contains(key)) continue; // A binding save doesn't change IL.
            string path = project.Full(key);
            var input = pins.Observe(path, 8 * 1024 * 1024, true);
            if (input.Sha256 != CookGraph.Hash(bytes)) throw new IOException("已保存输入在读取时变化 " + key);
            hashes.Add(new { key, input.Sha256, identity = pins.ObservedIdentity(path) });
            if (key.StartsWith(scripts, StringComparison.Ordinal) && key.EndsWith(".cs", StringComparison.Ordinal))
                sources.Add(new(key, bytes.Length, input.Sha256));
        }
        if (sources.Count is < 1 or > 768) throw new InvalidDataException("脚本文件数应在 1 到 768 之间。");
        string hash = WorkflowEvidenceRules.Digest(new { stamp, hashes });
        return new(stamp, editor.Stamp, hash, snap.Revision, closure.Profile.Configuration.Value == "Debug",
            sources.ToImmutable(), sources.Select(f => files[f.RelativePath]).ToArray());
    }
}
