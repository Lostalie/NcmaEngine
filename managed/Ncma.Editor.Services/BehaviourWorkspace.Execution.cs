using System.Diagnostics;
using Ncma.Editor.Core;
using Ncma.Gameplay;

namespace Ncma.Editor.Services;

public sealed partial class BehaviourWorkspace
{
    private static void Fresh(long created)
    {
        if (Stopwatch.GetElapsedTime(created) >= TimeSpan.FromSeconds(60))
            throw new InvalidOperationException("审阅已过期，请重新复核。");
    }

    public BehaviourPreparation ReviewInputs()
    {
        Idle();
        Invalidate();
        Diagnostics = [];
        var inputs = Capture();
        using var tools = new BehaviourTools();
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(scratch);
        var id = Guid.NewGuid();
        string output = Path.Combine(scratch, "behaviour-" + id.ToString("N"));
        return Preparation = new(id, inputs.Stamp, inputs.Edit, inputs.Hash, inputs.Revision, tools.Pack.Sdk,
            tools.Pack.Version, tools.Hash, inputs.Files, output, pins.ObservedIdentity(scratch), Stopwatch.GetTimestamp());
    }

    private BehaviourInputs VerifyPrepared(BehaviourPreparation plan)
    {
        var current = Capture();
        if (current.Hash != plan.SourceHash || current.Revision != plan.Revision || current.Edit != plan.Edit ||
            current.Stamp != plan.Selection) throw new InvalidOperationException("已保存输入已变化，请重新准备编译。");
        return current;
    }

    public BehaviourBuild Prepare(BehaviourPreparation reviewed)
    {
        Idle();
        if (reviewed == null || !ReferenceEquals(reviewed, Preparation)) throw new InvalidOperationException("准备请求已失效。");
        Preparation = null;
        Fresh(reviewed.Created);
        return Building = new(reviewed, VerifyPrepared(reviewed));
    }

    public void ApproveCompile(BehaviourCompilation reviewed)
    {
        var job = Building ?? throw new InvalidOperationException("没有待编译任务。");
        try
        {
            _ = VerifyPrepared(job.Review);
            job.Approve(reviewed);
        }
        catch { job.Cancel(); throw; }
    }

    // Called by the editor owner after the job has drained. Failure preserves
    // the last known image for diagnostics, but never restores its authority.
    public bool Pump()
    {
        if (Building is not { } job || !job.Completion.IsCompleted) return false;
        Building = null;
        Diagnostics = job.Diagnostics;
        job.Completion.GetAwaiter().GetResult();
        var verified = VerifyPrepared(job.Review);
        lastGood = job.Image ?? throw new InvalidDataException("编译产物缺失。");
        compiled = verified with { Sources = [] };
        approvedTools = job.Review.ToolHash;
        return true;
    }

    private BehaviourInputs VerifyCompiled()
    {
        Idle();
        try
        {
            var current = Capture();
            if (lastGood == null || compiled == null || current.Hash != compiled.Hash)
                throw new InvalidOperationException("脚本或项目输入已变化。请重新编译，旧产物不会运行。");
            return current;
        }
        catch { Invalidate(); throw; }
    }

    public void Bind(BehaviourSourceReview source, string type)
    {
        if (source == null || !ReferenceEquals(PendingBinding, source)) throw new InvalidOperationException("待绑定请求已失效。");
        RequireSelection(source);
        var current = VerifyCompiled();
        if (!current.Files.Any(f => f.RelativePath == source.Path) || !BindingTypes.Contains(type))
            throw new InvalidOperationException("所选源文件没有声明此行为，无法绑定。");
        var selected = editor.Capture().Selected!;
        if (selected.Behaviours.Any(b => b.TypeName == type)) throw new InvalidOperationException("此对象已绑定该行为。");
        // Supply just this metadata-checked name during the single local command.
        // No constructor, attribute instance or user default is evaluated here.
        var edit = editor.Owner.Edit!;
        try
        {
            edit.SetBehaviourCatalog(new(Guid.NewGuid(), [new(type, [])]));
            editor.Transaction(source.Edit, "绑定 " + type, [new
            {
                op = "add_binding", objectId = source.Object,
                binding = new { id = Guid.NewGuid(), typeName = type, enabled = true, exports = Array.Empty<object>() }
            }], source.Object);
        }
        finally { editor.Owner.RefreshCatalog(); }
        PendingBinding = null;
        Execution = null;
    }

    public BehaviourPlayReview ReviewPlay()
    {
        Execution = null;
        var current = VerifyCompiled();
        if (project.Profile.ProfileId == NetworkPackage.ProfileId)
            throw new InvalidOperationException("请在项目菜单中启动受信的本机回环试验。");
        if (PendingBinding != null) throw new InvalidOperationException("请先绑定所选脚本或取消绑定意图。");
        using var tools = new BehaviourTools();
        if (tools.Hash != approvedTools)
        {
            Invalidate();
            throw new InvalidOperationException("编译工具已替换，请重新编译。");
        }
        var snapshot = editor.Owner.Document.CaptureSnapshot();
        lastGood!.Metadata.Validate(snapshot);
        return Execution = new(Guid.NewGuid(), current.Stamp, current.Edit, current.Hash,
            lastGood.Hash, current.Revision, Types, Stopwatch.GetTimestamp());
    }

    public PlaySession StartTrusted(BehaviourPlayReview review)
    {
        if (review == null || !ReferenceEquals(review, Execution)) throw new InvalidOperationException("运行授权已失效。");
        Execution = null;
        Fresh(review.Created);
        using var tools = new BehaviourTools();
        var current = VerifyCompiled();
        if (current.Edit != review.Edit || current.Stamp != review.Project ||
            current.Revision != review.Revision || review.SourceHash != current.Hash ||
            review.ImageHash != lastGood!.Hash || approvedTools != tools.Hash)
            throw new InvalidOperationException("执行输入已变化，请重新审核。");
        editor.Owner.RefreshRenderAssets();
        Fresh(review.Created);
        return editor.Owner.StartReviewedGameplay(lastGood.Bytes);
    }

    public void Dismiss()
    {
        Execution = null;
        SourceReview = null;
        Preparation = null;
        Building?.Cancel();
    }
}
