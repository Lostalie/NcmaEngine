using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scene;

namespace Ncma.Mobile;

/// <summary>Single-threaded gameplay owner. The platform host owns the clock and surface.</summary>
public sealed partial class MobileGame : IDisposable
{
    private readonly FlatContent content;
    private readonly MobileStorage storage;
    private readonly Func<string, Behaviour> factory;
    private readonly Action<string,float> audio;
    private readonly Dictionary<string, RuntimeSceneImage> images;
    private readonly ComponentRegistry components;
    private Preferences prefs;
    private Active active = null!;
    private ProgressData? saved;
    private bool unreadable, newerProgress, settingsBlocked, hidden, detached, disposed;
    private string? confirm;
    private string fromOptions = "";
    private ulong sequence;
    private readonly Dictionary<int, MobileItem> touches = [];
    private MobileItem? pending;
    private int generation;
    private bool Playing => !hidden && !detached && Page == "menu.play";
    public string Page { get; private set; } = "";
    public string Notice { get; private set; } = "";
    public string Level => active.LevelId;
    public ulong Tick => active.Session.Status.Tick;
    public string? SavedCheckpoint => saved?.Checkpoint;
    public bool Completed => saved?.Completed == true;
    public string DisplayName => prefs.Name;
    public bool Paused => !Playing;
    public int Width => content.Width;
    public int Height => content.Height;
    public Guid ProjectId => content.Project;
    public string DataSlot => content.Slot;
    public long Revision { get; private set; }
    public event Action<string>? EditName;
    internal IReadOnlyList<MobileItem> Items => content.Items;
    private static FlatContent ReadPackage(Func<string,byte[]> asset, string identity, string applicationId, int version,
        string recipe)
    {
        var package = FlatContent.Open(asset("content.ncma"),identity,applicationId,version,recipe);
        foreach (var f in package.Files)
        {
            var bytes = asset(f.Name);
            if (bytes.Length != f.Size || FlatContent.Hash(bytes) != f.Digest)
                throw new InvalidDataException("android_resource:" + f.Name);
        }
        return package;
    }

#if !NCMA_MOBILE_SCENE
    public static MobileGame Open(Func<string,byte[]> asset, string identity, string applicationId, int version,
        string storageRoot, Func<string,Behaviour> create, Action<string,float> audio) =>
        new(ReadPackage(asset,identity,applicationId,version,FlatContent.Format),storageRoot,create,audio);
#endif

    private static Dictionary<string, RuntimeSceneImage> ReadLevels(FlatContent package, ComponentRegistry components)
    {
        var images=new Dictionary<string, RuntimeSceneImage>(StringComparer.Ordinal);
        foreach (var level in package.Levels)
        {
            var image=RuntimeSceneImage.Read(level.Image,level.Digest,components);
            var ids=image.CopyObjectIds();
            if (level.Points.Any(p=>!ids.Contains(p.Object))) throw new InvalidDataException("missing_anchor");
            images.Add(level.Id,image);
        }
        return images;
    }

    private MobileGame(FlatContent package,string root,Func<string,Behaviour> create,Action<string,float> play
#if NCMA_MOBILE_SCENE
        , SceneDevice device,ComponentRegistry registry,Dictionary<string, RuntimeSceneImage> levels
#endif
        )
    {
        content=package;
        audio=play;
        factory=create;
#if NCMA_MOBILE_SCENE
        sceneDevice=device;
        components=registry;
        images=levels;
        device.Launch?.Invoke("scenes");
#else
        components=CompositionRegistry.Build();
        images=ReadLevels(package,components);
#endif
        storage=new(content,root);
        try { prefs=storage.Settings(); }
        catch (Exception e) when(StorageFailure(e))
        {
            prefs=Preferences.Default;
            settingsBlocked=true;
            Notice="设置文件无法读取，已保留原件";
        }
        if (storage.HasSave)
        {
            try { saved=storage.Load(false).Data; }
            catch (NewerSaveException)
            {
                newerProgress=unreadable=true;
                Notice="请使用新版游戏读取此进度，已保留原件";
            }
            catch (Exception e) when(StorageFailure(e))
            {
                unreadable=true;
                Notice="进度无法读取，原件已保留，请选择从备份恢复";
            }
        }
        Switch(null,false);
    }

    private static bool StorageFailure(Exception e) =>
        e is IOException or InvalidDataException or UnauthorizedAccessException or System.Text.Json.JsonException;

    private void Switch(ProgressData? data,bool write,bool preserve=false)
    {
        var id=data?.Level ?? content.Entry;
        var next=new Active(this,content.Levels.Single(l=>l.Id==id),data,images[id].Instantiate(components));
        try
        {
            next.Start(factory);
            if (write && data!=null) storage.Save(data,preserve);
        }
        catch { next.Dispose(); throw; }
        var previous=active;
        active=next;
        if (write) { saved=data; unreadable=false; }
        previous?.Dispose();
        next.CommitHud();
        SetPage(data==null ? "menu.title" : "menu.play");
    }

    private void SetPage(string page)
    {
        Page=page;
        confirm=null;
        ResetInput();
    }

    private void ResetInput()
    {
        CancelAll();
        generation++;
        if (active.Session.State==PlayState.Running) active.Session.Pause();
        if (Playing)
        {
            active.Session.Resume();
            active.Session.BindUiInput(content.Project,(ulong)generation);
            FocusControls();
        }
    }
    partial void FocusControls();
    partial void SubmitControls();

    public void Visibility(bool foreground)
    {
        if (hidden==!foreground) return;
        hidden=!foreground;
        ResetInput();
    }

    public void Surface(bool available)
    {
        if (detached==!available) return;
        detached=!available;
        ResetInput();
    }

    public void Frame(double elapsed)
    {
        ObjectDisposedException.ThrowIf(disposed,this);
        if (!Playing) return;
        var owner=active;
        SubmitControls();
        if (pending is { } item)
        {
            owner.Session.SubmitUiActions(owner.Session.CurrentUiInputStamp,
                [new(++sequence,item.Id,item.Action,GameplayUiActionKind.Activate)]);
            pending=null;
        }
        var status=owner.Session.AdvanceFrame(Math.Clamp(elapsed,0,1.0/15));
        if (status.Fault!=null) throw new InvalidOperationException(status.Fault.Message);
        owner.CommitHud();
        try { owner.FlushServices(); }
        catch (Exception e) when(StorageFailure(e)) { Notice="写入失败，已保留上次有效数据"; Revision++; }
        if (owner.Request is not { } request) return;
        owner.Request=null;
        try
        {
            switch(request.Kind)
            {
                case "save":
                    storage.Save(request.Data!);
                    saved=request.Data;
                    Notice="进度已保存";
                    break;
                case "fail": owner.Failed=true; SetPage("menu.pause"); Notice=request.Detail!; break;
                case "complete":
                    var finished=new ProgressData(owner.LevelId,null,[],true);
                    storage.Save(finished);
                    saved=finished;
                    Switch(null,false);
                    Notice="已通关";
                    break;
                case "pause": SetPage("menu.pause"); break;
                case "title": Switch(null,false); break;
                case "retry": Retry(); break;
                case "continue": Continue(false); break;
                case "recover": Continue(true); break;
                case "enter": Switch(request.Data,true); break;
            }
        }
        catch (Exception e) when(StorageFailure(e)) { Notice="操作失败，已保留上次有效进度"; }
        Revision++;
    }

    private void Play(string key,bool ui)
    {
        float volume=prefs.Muted ? 0 : prefs.Master*(ui ? prefs.Interface : prefs.Effects);
        if (volume>0 && !hidden && !detached && content.Files.Any(f=>f.Name==key+".wav")) audio(key,volume);
    }
    private void Retry() => Switch(saved is {Completed:false} && saved.Level==Level
        ? saved : new ProgressData(Level,null,[]),false);

    public void Dispose()
    {
        if (disposed) return;
        disposed=true;
        active.Dispose();
        CloseDevice();
        touches.Clear();
    }
    partial void CloseDevice();

    private sealed record Change(string Kind,ProgressData? Data=null,string? Detail=null);

    // Each scene owns its services. No callback from a prior level can apply a second transition.
    private sealed partial class Active : IGameServices, IGameFlow, IDisposable
    {
        private readonly MobileGame host;
        private readonly MobileLevel level;
        private readonly ProgressData? start;
        internal readonly PlaySession Session;
        internal readonly Dictionary<string,string> HudValues=[];
        private readonly Dictionary<string,string> writes=[];
        internal readonly List<string> Cues=[];
        private readonly Dictionary<int,byte[]> slots=[];
        private bool? muted;
        internal Change? Request;
        internal bool Failed;
        internal Active(MobileGame owner, MobileLevel definition,ProgressData? progress,RuntimeSceneInstance scene)
        {
            host=owner;
            level=definition;
            start=progress;
            Session=new PlaySession(scene) { Services=this };
        }
        internal void Start(Func<string,Behaviour> create)
        {
            foreach(var action in host.content.Items.Where(i=>i.Kind=="Button" && i.Action.Length>0 &&
                !i.Action.StartsWith("flow.",StringComparison.Ordinal)).Select(i=>i.Action).Distinct())
                Session.RegisterUiAction(action,GameplayUiActionKind.Activate);
            PrepareScene();
            Session.Start(binding=>create(binding.TypeName));
            BindPresentation();
        }
        partial void PrepareScene();
        partial void BindPresentation();
        partial void ClosePresentation();
        partial void CloseScene();
        internal void CommitHud()
        {
            foreach (var pair in writes)
                if (HudValues.GetValueOrDefault(pair.Key)!=pair.Value)
                {
                    HudValues[pair.Key]=pair.Value;
                    host.Revision++;
                }
            writes.Clear();
        }
        public void Hud(string name,string text)
        {
            if (text.Length>512 || !host.content.Items.Any(e=>e.Name==name && e.Kind=="Text"))
                throw new ArgumentException("android_hud_target:" + name);
            writes[name]=text;
        }
        private bool Ask(Change change)
        {
            if (!ReferenceEquals(host.active,this) || Request!=null || !host.Playing) return false;
            Request=change;
            return true;
        }
        public bool SaveCheckpoint(string checkpoint,ReadOnlySpan<byte> data) =>
            data.Length<=65536 && level.Points.Any(c=>c.Id==checkpoint) &&
            Ask(new("save",new(LevelId,checkpoint,data.ToArray())));
        public bool Enter(string id) => id!=host.content.Entry && host.images.ContainsKey(id) &&
            Ask(new("enter",new(id,null,[])));
        public bool NewGame(string level,bool confirmed=false) => (!HasProgress || confirmed) && Enter(level);
        public bool Continue() => CanContinue && Ask(new("continue"));
        public bool Recover(bool confirmed) => confirmed && CanRecover && Ask(new("recover"));
        public void Fail(string reason) => Ask(new("fail",Detail:reason));
        public bool Retry() => Ask(new("retry"));
        public bool ReturnToTitle() => Ask(new("title"));
        public bool Complete() => Ask(new("complete"));
        public string LevelId => level.Id;
        public string? CheckpointId => start?.Checkpoint;
        public string? SavedCheckpoint => host.saved?.Level==LevelId ? host.saved.Checkpoint : null;
        public Guid? SpawnObject => level.Points.SingleOrDefault(c=>c.Id==CheckpointId)?.Object;
        public ReadOnlyMemory<byte> Progress => start?.Value ?? [];
        public GameBindings Bindings => GameBindings.Default;
        public string DisplayName => host.DisplayName;
#if !NCMA_MOBILE_SCENE
        public float? Health => null;
        public bool TakeDamage(float amount) => false;
        public ulong LandedHits => 0;
#endif
        public bool HasProgress => host.storage.HasSave;
        public bool CanContinue => host.saved is { Completed:false };
        public bool Completed => host.Completed;
        public bool CanRecover => !host.newerProgress && host.storage.HasBackup;
        public string Notice => host.Notice;
        public IGameFlow Flow => this;
        public IGamePhysics2D? Physics2D => null;
        public bool Muted
        {
            get=>muted ?? host.prefs.Muted;
            set { if (host.active==this && host.Playing) muted=value; }
        }
        public bool PlayCue(string key,CuePriority priority=CuePriority.Action)
        {
            if (Cues.Count>=8 || !host.content.Files.Any(f=>f.Name==key+".wav")) return false;
            Cues.Add(key);
            return true;
        }
        public void RequestPause() => Ask(new("pause"));
        public ReadOnlyMemory<byte> TextAsset(string key) => throw new NotSupportedException("android_text_asset");
        public byte[]? Load(int slot) => slots.TryGetValue(slot,out var value) ? value.ToArray() : host.storage.Load(slot);
        public void Save(int slot,ReadOnlySpan<byte> data)
        {
            if (host.active!=this || !host.Playing || slot is <0 or >=32 || data.Length>1048576)
                throw new InvalidOperationException("android_slot");
            slots[slot]=data.ToArray();
        }
        internal void FlushServices()
        {
            try
            {
                if (muted.HasValue) host.ChangeSettings(host.prefs with { Muted=muted.Value });
                foreach (var cue in Cues) host.Play(cue,false);
                foreach (var pair in slots) host.storage.Save(pair.Key,pair.Value);
            }
            finally { muted=null; Cues.Clear(); slots.Clear(); }
        }
        public void Dispose()
        {
            ClosePresentation();
            CloseScene();
            Session.Dispose();
        }
    }
}
