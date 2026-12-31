using Ncma.Application;

namespace Ncma.Player.App;

internal enum FlowOperation { NewGame, Continue, Retry, Enter, Title, Complete, Checkpoint, Recover }

internal sealed record LevelRequest(Guid Session, ulong Generation, ulong Sequence, FlowOperation Operation,
    int Target, GameProgress? Data);

internal sealed class GameFlowRun
{
    private readonly int thread = Environment.CurrentManagedThreadId;
    private ulong sequence;
    private LevelRequest? pending;
    private bool busy;
    internal bool Closed { get; private set; }

    internal void CancelPendingPresentation()
    {
        CheckThread();
        // Play has already committed this step. Its checkpoint is consumed once at
        // the ordinary post-presentation boundary. Only uncommitted scene switches are cancelled.
        if (pending == null || busy || pending.Operation == FlowOperation.Checkpoint) return;
        pending = null;
        Rejected++;
        Message = "图形恢复已取消尚未提交的关卡操作，请重新选择";
    }

    internal void Close()
    {
        CheckThread();
        Closed = true;
        pending = null;
        busy = false;
    }
    internal readonly Guid RunId = Guid.NewGuid();
    internal readonly GameContent Content;
    internal readonly CheckpointStore Store;
    internal readonly GamePreferences Settings;
    internal LevelContext Active { get; private set; }
    internal bool Retiring { get; set; }
    internal string Message { get; set; }
    internal ulong Rejected { get; private set; }
    internal ulong Failures { get; private set; }
    internal ulong SaveFailures { get; private set; }
    internal ulong CloseFailures { get; private set; }
    internal string? LastFailure { get; private set; }
    internal string? LastSaveFailure { get; private set; }

    internal GameFlowRun(GameContent content, GameStorage storage)
    {
        Content = content;
        Store = new(storage, content.Identity, content.Levels!, content.Entry);
        Store.Open();
        Settings = new(storage, content.Identity);
        Message = Store.Blocked ? Store.Issue : Settings.Issue;
        Active = new(this, content.Entry, 1, null);
    }

    internal void CheckThread()
    {
        if (thread != Environment.CurrentManagedThreadId) throw new InvalidOperationException("game_flow_thread");
    }

    internal void Enable(Guid session) => Active.Bind(session);

    internal bool Request(LevelContext source, FlowOperation kind, int index, GameProgress? data = null, bool confirmed = false)
    {
        CheckThread();
        if (Closed || source != Active || source.Session == Guid.Empty || busy || pending != null || Retiring)
        {
            Rejected++;
            return false;
        }
        if (index < 0 || index >= Content.Levels!.Length)
            return Refuse("当前版本不含此关卡");
        bool title = source.IsTitle;
        if (kind is FlowOperation.NewGame or FlowOperation.Continue or FlowOperation.Recover)
        {
            if (!title || index == Content.Entry) return Refuse("请先返回标题");
        }
        else if (title) return Refuse("请先开始游戏");
        else if (source.Failure != null && kind is not (FlowOperation.Retry or FlowOperation.Title))
            return Refuse("本关已失败，请重试或返回标题");
        if (kind is FlowOperation.NewGame or FlowOperation.Enter or FlowOperation.Checkpoint or FlowOperation.Complete or FlowOperation.Continue)
        {
            if (Store.Blocked) return Refuse(Store.Issue);
            if (kind == FlowOperation.NewGame && Store.Current != null && !confirmed)
                return Refuse("已有进度，请确认开始新游戏");
        }
        if (kind == FlowOperation.Recover && !confirmed) return Refuse("请确认从备份恢复");
        if (kind == FlowOperation.Enter && index == Content.Entry) return Refuse("返回标题请使用标题操作");
        pending = new(source.Session, source.Generation, ++sequence, kind, index, data);
        return true;
    }

    internal bool Refuse(string reason)
    {
        Message = reason;
        Rejected++;
        return false;
    }

    // Called once after Play has committed. A checkpoint is not a scene change.
    internal LevelRequest? Take()
    {
        if (pending is not { } item || busy || Retiring) return null;
        pending = null;
        if (item.Session != Active.Session || item.Generation != Active.Generation || item.Sequence != sequence)
        {
            Rejected++;
            return null;
        }
        if (item.Operation == FlowOperation.Checkpoint)
        {
            try
            {
                Store.Write(item.Data!);
                Message = "已保存 · " + item.Data!.Checkpoint;
            }
            catch (Exception error) when (GameRecord.Recoverable(error)) { SaveFailed(error); }
            return null;
        }
        busy = true;
        return item;
    }

    internal LevelContext Candidate(LevelRequest item)
    {
        if (!busy || Active.Session != item.Session || item.Sequence != sequence)
            throw new InvalidOperationException("game_flow_stale");
        return new(this, item.Target, checked(Active.Generation + 1),
            item.Target == Content.Entry ? null : item.Data);
    }

    // Last fallible step before a non-throwing exchange of live owners. No creation,
    // binding, validation or callbacks may run between this and publication.
    internal bool CommitProgress(LevelRequest request)
    {
        try
        {
            switch (request.Operation)
            {
                case FlowOperation.Recover:
                    Store.Write(request.Data!, recover: true);
                    break;
                case FlowOperation.Continue when !Store.Migrating:
                    Store.File.Recheck();
                    break;
                case FlowOperation.Continue:
                case FlowOperation.NewGame:
                case FlowOperation.Enter:
                case FlowOperation.Complete:
                    Store.Write(request.Data!);
                    break;
            }
            return true;
        }
        catch (Exception error) when (GameRecord.Recoverable(error)) { SaveFailed(error); return false; }
    }

    private void SaveFailed(Exception error)
    {
        SaveFailures++;
        LastSaveFailure = error.Message == "game_record_changed" ? "changed" : "write";
        Message = LastSaveFailure == "changed" ? "进度已被其他进程修改，请重开游戏" : "保存失败，保留上次进度，请重试";
    }

    internal void Publish(LevelRequest request, LevelContext next)
    {
        Active = next;
        busy = false;
        Message = request.Operation switch
        {
            FlowOperation.Recover => "已从备份恢复",
            FlowOperation.Complete => "已通关 · 再玩一次",
            FlowOperation.Continue => "已继续",
            FlowOperation.Retry => "已重试",
            FlowOperation.Title => Store.Issue,
            _ => "已保存 · 入口"
        };
    }

    internal void Abort(LevelRequest request, string? site)
    {
        Failures++;
        LastFailure = site ?? "save";
        busy = false;
        if (site != null) Message = $"无法进入 {Content.Levels![request.Target].Id}，请重试";
    }

    internal void CloseFailed()
    {
        CloseFailures++;
        Retiring = true;
        Message = "正在重试释放上一关资源";
    }
}

internal sealed class LevelContext : IGameFlow
{
    internal readonly GameFlowRun Run;
    internal readonly int Index;
    internal readonly ulong Generation;
    internal Guid Session { get; private set; }
    internal bool IsTitle => Index == Run.Content.Entry;
    private readonly GameLevel level;
    private readonly Dictionary<string,string> pendingText = new(StringComparer.Ordinal);
    public string LevelId => level.Id;
    public string? CheckpointId { get; }
    public string? SavedCheckpoint => Run.Store.Current is { Completed:false } p && p.Level == LevelId ? p.Checkpoint : null;
    internal string? Failure { get; private set; }
    public void Fail(string reason)
    {
        Run.CheckThread();
        if (Run.Closed || reason is not { Length: > 0 and <= 128 } || IsTitle || Run.Active != this || Session == Guid.Empty)
            throw new InvalidOperationException("game_failure_state");
        Failure ??= reason;
    }
    public Guid? SpawnObject { get; }
    public ReadOnlyMemory<byte> Progress { get; }
    public GameBindings Bindings => Run.Settings.Value.Bindings;
    public string DisplayName => Run.Settings.Value.Name;
    public float? Health { get; internal set; }
    internal float PendingDamage;
    public bool TakeDamage(float amount)
    {
        Run.CheckThread();
        if (Run.Closed || Run.Active != this || Session == Guid.Empty || Health is not > 0 || IsTitle ||
            amount <= 0 || !float.IsFinite(amount)) return false;
        PendingDamage = Math.Min(Health.Value,PendingDamage + amount);
        return true;
    }
    public bool HasProgress => Run.Store.Current != null;
    public bool CanContinue => !Run.Store.Blocked && Run.Store.Current is { Completed:false };
    public bool Completed => Run.Store.Current is { Completed:true };
    public bool CanRecover => Run.Store.Recovery != null;
    public string Notice => Run.Message;

    internal LevelContext(GameFlowRun run, int index, ulong generation, GameProgress? data)
    {
        Run = run;
        Index = index;
        Generation = generation;
        level = run.Content.Levels![index];
        if (data == null) return;
        if (data.Level != level.Id) throw new InvalidDataException("game_spawn_level");
        CheckpointId = data.Checkpoint;
        if (CheckpointId != null) SpawnObject = level.Checkpoints.Single(c => c.Id == CheckpointId).ObjectId;
        Progress = (byte[])data.Payload.Clone();
    }

    internal void Bind(Guid session)
    {
        if (session == Guid.Empty || Session != Guid.Empty) throw new InvalidOperationException("game_level_bind");
        Session = session;
    }

    public bool NewGame(string level, bool confirmed = false) =>
        Run.Request(this, FlowOperation.NewGame, Run.Content.LevelIndex(level), new(level, null, [], 0), confirmed);
    public bool Enter(string level) => Run.Request(this, FlowOperation.Enter,
        Run.Content.LevelIndex(level), new(level, null, [], 0));
    public bool Continue() => Run.Store.Current is { Completed:false } p &&
        Run.Request(this, FlowOperation.Continue, Run.Content.LevelIndex(p.Level), p);
    public bool Recover(bool confirmed) => Run.Store.Recovery is { } p &&
        Run.Request(this, FlowOperation.Recover, Run.Content.LevelIndex(p.Level), p, confirmed);
    public bool ReturnToTitle() => Run.Request(this, FlowOperation.Title, Run.Content.Entry);
    public bool Retry() => Run.Request(this, FlowOperation.Retry, Index,
        Run.Store.Current is { Completed:false } p && p.Level == LevelId ? p : null);
    public bool Complete() => Run.Request(this, FlowOperation.Complete, Run.Content.Entry,
        new(LevelId, null, [], 0, true));

    public bool SaveCheckpoint(string checkpoint, ReadOnlySpan<byte> data)
    {
        if (data.Length > CheckpointStore.MaxPayload || !level.Checkpoints.Any(c => c.Id == checkpoint))
            return false;
        return Run.Request(this, FlowOperation.Checkpoint, Index, new(LevelId, checkpoint, data.ToArray(), 0));
    }

    public void Hud(string name, string text)
    {
        Run.CheckThread();
        if (Run.Closed || Session != Guid.Empty && Run.Active != this) throw new InvalidOperationException("game_hud_stale");
        if (name is not { Length: > 0 and <= 96 } || text is not { Length: <= 256 } ||
            pendingText.Count >= 64 && !pendingText.ContainsKey(name)) throw new ArgumentException("game_hud_budget");
        pendingText[name] = text;
    }

    internal void DrainHud(Action<string,string> apply)
    {
        foreach (var pair in pendingText) apply(pair.Key, pair.Value);
        pendingText.Clear();
    }
}
