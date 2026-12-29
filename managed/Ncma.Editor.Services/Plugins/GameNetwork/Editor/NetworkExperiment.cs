using System.Diagnostics;
using Ncma.Export;
using Ncma.Game.Network;
using Ncma.Runtime;

namespace Ncma.Editor.Services;

public sealed record NetworkReview(Guid Id, AuthoringStamp Project, EditorViewStamp Edit, string Revision,
    string Manifest, Guid Actor, float InitialPosition, long Created);
public sealed record NetworkObservation(Guid Authority, Guid Observer, ulong Generation, ulong Tick,
    float Committed, float Replicated, long Applied, long Snapshots, int Peak, long Rejected, long Duplicates,
    long OldGeneration, long Backpressure, long Dropped, long CopiedBytes, int Endpoints, int Mappings, bool Closed);

// The lab is owned by this window. Its sessions are separate from ordinary
// editor Play, so no packet, mapping or replica can enter a scene transaction.
public sealed class NetworkExperiment(AuthoringSession project, EditorWorkspace workspace, BehaviourWorkspace scripts)
    : IDisposable
{
    private LoopbackPair? running;
    private NetworkReview? active;
    private WirePacket previous;
    public NetworkReview? Review { get; private set; }
    public NetworkObservation? Last { get; private set; }
    public bool Running => running != null;
    public bool Connected => running?.Connected == true;
    public string? CloseFailure { get; private set; }
    internal LoopbackPair Pair => running ?? throw new InvalidOperationException("回环尚未运行。");

    private NetworkReview Inspect()
    {
        if (workspace.Owner.Play != null || workspace.HasDraft || workspace.Owner.Edit!.State.Dirty ||
            scripts.Building != null || project.Profile.ProfileId != NetworkPackage.ProfileId)
            throw new InvalidOperationException("请先保存场景、停止试跑并选择 loopback 配置。");
        var selection = project.Stamp;
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var snap = project.Snapshot(selection, true, (relative, bytes) => files[relative] = bytes);
        if (snap.Issues.Any(i => !GameExportWorkspace.NeedsCompiler(i)))
            throw new InvalidDataException("项目存在未解析的资源引用。");
        if (snap.Issues.Any(GameExportWorkspace.NeedsCompiler)) scripts.RequireStandaloneSources(files);
        var plan = snap.Analysis.Resolve(selection.ProfileId);
        NetworkPackage.RequireExperiment(plan);
        if (!string.Equals(project.Full(plan.Profile.StartupScene.Value), workspace.Owner.Edit.State.FilePath,
            StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("需要打开联网试验的入口场景。");
        var source = snap.Analysis.Project.CaptureScene(plan.Profile.StartupScene.Value);
        if (!Scene.SceneDocumentCodec.Encode(source).AsSpan().SequenceEqual(workspace.Owner.Document.CaptureBytes()))
            throw new IOException("场景在外部发生更改。");
        var actors = source.Objects.Where(o => o.Components.Any(c => c.TypeId == "ncma.transform")).ToArray();
        var actor = actors.FirstOrDefault(o => o.Behaviours.Any(b => b.TypeName == "Game.Game")) ?? actors.FirstOrDefault()
            ?? throw new InvalidOperationException("需要带 Transform 的演示对象。");
        float x = workspace.Owner.Document.GetComponent<TransformData>(actor.Id).Position.X;
        return new(Guid.NewGuid(), selection, workspace.Stamp, snap.Revision,
            plan.StartupOrder[0].Manifest.ManifestSha256, actor.Id, Math.Clamp(x, -4.8f, 4.8f), Stopwatch.GetTimestamp());
    }

    public NetworkReview Preview()
    {
        if (Running) throw new InvalidOperationException("请先停止当前回环。");
        Review = null;
        return Review = Inspect();
    }

    private void VerifySource(NetworkReview expected)
    {
        var current = Inspect();
        if (current with { Id = expected.Id, Created = expected.Created } != expected)
            throw new InvalidOperationException("联网试验的项目、配置或清单已变化。");
    }

    public void Start(NetworkReview approved)
    {
        if (Running || approved == null || !ReferenceEquals(approved,Review) ||
            Stopwatch.GetElapsedTime(approved.Created) >= TimeSpan.FromSeconds(60))
            throw new InvalidOperationException("联网试验确认已过期。");
        Review = null;
        VerifySource(approved);
        project.OpenExperiment(approved.Project);
        try
        {
            running = new LoopbackPair(approved.InitialPosition);
            active = approved;
            previous = default;
            Last = Observe();
        }
        catch { if (running == null) project.CloseExperiment(); throw; }
    }

    public NetworkObservation Move(int axis, bool repeat = false)
    {
        if (active == null || active.Project != project.Stamp || active.Edit != workspace.Stamp)
            throw new InvalidOperationException("项目状态已变化，请停止试验。");
        Pair.Move(axis, repeat);
        return Last = Observe();
    }

    public void Disconnect()
    {
        previous = Pair.Input(1, Pair.Frame.Tick + 1);
        Pair.Disconnect();
        Last = Observe();
    }

    public NetworkObservation Reconnect()
    {
        VerifySource(active ?? throw new InvalidOperationException());
        Pair.Connect();
        if (Pair.Submit(previous) != Delivery.Queued) throw new IOException("重连检查未送达。");
        Pair.Step();
        return Last = Observe();
    }

    private NetworkObservation Observe()
    {
        var pair = Pair;
        var f = pair.Frame;
        var sent = pair.Commands;
        var received = pair.Snapshots;
        return new(pair.AuthorityWorld,pair.ObserverWorld,pair.Epoch,f.Tick,f.Authority,f.Observer,f.Applied,f.Snapshots,
            Math.Max(sent.Peak,received.Peak),pair.Server.RejectedCount + pair.Client.RejectedCount,
            pair.Server.Rejected(Rejection.Sequence),pair.Server.Rejected(Rejection.Connection),
            sent.Full+received.Full,sent.Lost+received.Lost,sent.BytesCopied+received.BytesCopied,
            pair.Endpoints,pair.Mappings,pair.Closed);
    }

    public void Dispose()
    {
        Review = null;
        if (running == null) return;
        try
        {
            running.Dispose();
            Last = Observe();
            project.CloseExperiment();
            running = null;
            active = null;
            CloseFailure = null;
        }
        catch (Exception error) { CloseFailure = error.Message; throw; }
    }
}
