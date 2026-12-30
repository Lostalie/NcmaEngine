using Ncma.Application;
using Ncma.Characters;
using Ncma.Gameplay;

namespace Ncma.Player.App;

internal sealed class GameServices : IGameServices, ICommittedCombatSink, IControlledHealthSink, IDisposable
{
    private readonly GameStorage storage;
    internal LevelContext? Level { get; init; }
    public IGameFlow? Flow { get { Require(); return Level; } }

    private GameServices(GameServices previous, LevelContext level)
    {
        Level = level;
        storage = previous.storage;
        mute = level.Run.Settings.Value.Muted;
        cues = previous.cues;
        texts = previous.texts;
    }

    internal GameServices ForLevel(LevelContext level) => new(this, level);

    // Start can read assets and initialize the isolated physics world. Side effects
    // requested by startup are discarded, including script pause and user settings.
    internal void Activate()
    {
        if (Level == null) return;
        nextMute = null;
        count = 0;
        saves.Clear();
        requested = scriptRequest = false;
        mute = Level.Run.Settings.Value.Muted;
    }
    private readonly GameAudio audio = new();
    private GameAudio? nextOutput;

    // Called only during the non-throwing exchange. Discarded candidates,
    // normal shutdown and mute never pass their ports to another activation.
    internal void RetireTo(GameServices next) =>
        nextOutput = suspended || mute || next.mute ? null : next.audio;
#if !NCMA_SHIPPING
    internal int ActiveVoices => audio.ActiveVoices;
    internal long CueBytes => cues.Values.Sum(c => (long)c.Samples.Length);
#endif
    private readonly Dictionary<string, GameWave> cues = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> texts = new(StringComparer.Ordinal);
    private readonly (GameWave Wave, CuePriority Priority, CueGroup Group)[] pending = new (GameWave, CuePriority, CueGroup)[32];
    private readonly Dictionary<int, byte[]> saves = [];
    private readonly int owner = Environment.CurrentManagedThreadId;
    private int count;
    private bool mute, paused, requested, disposed, scriptRequest;
    internal bool KeyPause { get; private set; }
    internal bool ScriptPause { get; private set; }
    private bool? nextMute;
    internal long CuesPlayed => audio.Played;
    internal long CuesDropped => audio.Dropped + queueDrops;
    internal long Unavailable => audio.Unavailable;
    internal long InterfacePlayed => audio.Interface;
    internal long EffectsPlayed => audio.Effects;
    internal ulong ImpactRequests { get; private set; }
    private long queueDrops;
    private bool suspended;
    private readonly HashSet<(Guid Actor, ulong Instance, Guid Target)> hitKeys = [];
    private ulong hitTick;
    private Guid hitWorld, hitSession;
    internal long SavesCommitted { get; private set; }
    internal GamePlane? Plane { get; set; }
    public IGamePhysics2D? Physics2D { get { Require(); return Plane; } }

    internal GameServices(GameStorage storage, GameResource[] resources, Func<GameResource, int, byte[]> read)
    {
        this.storage = storage;
        mute = storage.Muted;
        int total = 0, textTotal = 0;
        foreach (var resource in resources)
        {
            switch (resource.Kind)
            {
                case "Audio":
                    byte[] wav = read(resource, GameWave.MaxBytes);
                    if ((total += wav.Length) > GameWave.MaxTotal) throw new InvalidDataException("game_cue_budget");
                    cues.Add(resource.Key, GameWave.Decode(wav));
                    break;
                case "Text":
                    byte[] text = read(resource, 1024 * 1024);
                    if ((textTotal += text.Length) > 16 * 1024 * 1024) throw new InvalidDataException("game_text_budget");
                    texts.Add(resource.Key, text);
                    break;
            }
        }
    }

    private void Require()
    {
        if (disposed || Environment.CurrentManagedThreadId != owner)
            throw new InvalidOperationException("game_services_lifetime");
    }

    void IControlledHealthSink.PublishHealth(float health)
    {
        Require();
        if (Level != null) Level.Health = health;
    }

    float IControlledHealthSink.TakePendingDamage()
    {
        Require();
        if (Level == null) return 0;
        float pending = Level.PendingDamage;
        Level.PendingDamage = 0;
        return pending;
    }

    private ulong landed;
    public ulong LandedHits { get { Require(); return landed; } }
    void ICommittedCombatSink.ObserveCommitted(ReadOnlySpan<CombatEvent> events)
    {
        Require();
        foreach (ref readonly var item in events)
        {
            if (item.Kind != CombatEventKind.Hit || !float.IsFinite(item.Damage) || item.Damage <= 0 ||
                item.Tick < hitTick || Level != null && item.SessionId != Level.Session) continue;
            if (hitSession == Guid.Empty) { hitSession = item.SessionId; hitWorld = item.WorldId; }
            if (item.WorldId != hitWorld || item.SessionId != hitSession) continue;
            if (item.Tick != hitTick) { hitKeys.Clear(); hitTick = item.Tick; }
            if (!hitKeys.Add((item.Actor, item.Instance, item.Target))) continue;
            landed++;
            if (Level != null && cues.TryGetValue("impact", out var impact))
            {
                ImpactRequests++;
                Enqueue(impact, CuePriority.Critical, CueGroup.Effects);
            }
        }
    }

    public bool Muted
    {
        get { Require(); return nextMute ?? mute; }
        set { Require(); nextMute = value; }
    }

    public bool PlayCue(string key, CuePriority priority)
    {
        Require();
        if (!Enum.IsDefined(priority)) throw new ArgumentOutOfRangeException(nameof(priority));
        if (!cues.TryGetValue(key, out var wave)) throw new KeyNotFoundException("undeclared_game_cue");
        if (Level != null && key == "impact") return false; // Reserved for committed damage.
        return Enqueue(wave, priority, CueGroup.Effects);
    }

    internal bool InterfaceCue()
    {
        Require();
        return cues.TryGetValue("tap", out var tap) && Enqueue(tap, CuePriority.Action, CueGroup.Interface);
    }

    private bool Enqueue(GameWave wave, CuePriority priority, CueGroup group)
    {
        if (Muted || suspended || paused && group == CueGroup.Effects) return false;
        if (count == pending.Length)
        {
            int replace = -1;
            for (int i = 0; i < count; ++i)
                if (pending[i].Priority < priority && (replace == -1 || pending[i].Priority < pending[replace].Priority)) replace = i;
            queueDrops++;
            if (replace == -1) return false;
            pending[replace] = (wave, priority, group);
        }
        else pending[count++] = (wave, priority, group);
        return true;
    }

    public ReadOnlyMemory<byte> TextAsset(string key)
    {
        Require();
        return texts[key];
    }

    public byte[]? Load(int slot)
    {
        Require();
        return saves.TryGetValue(slot, out var value) ? (byte[])value.Clone() : storage.Load(slot);
    }

    public void Save(int slot, ReadOnlySpan<byte> payload)
    {
        Require();
        GameStorage.RequireSlot(slot);
        if (payload.Length > GameStorage.MaxSave || saves.Count >= 4 && !saves.ContainsKey(slot))
            throw new ArgumentException("game_save_frame_budget");
        saves[slot] = payload.ToArray();
    }

    public void RequestPause() { Require(); requested = true; scriptRequest = true; }

    internal void Control(PlaySession play, bool toggle, bool suspended, bool toggleMute)
    {
        Require();
        if (toggleMute) Muted = !Muted;
        if (toggle && !suspended) { requested = !requested; scriptRequest = false; }
        if (Level?.Failure != null) { requested = true; scriptRequest = true; }
        // Snapshot what the controller actually applied, not a queued request
        // made by a script in the simulation that follows this call.
        KeyPause = requested && !scriptRequest;
        ScriptPause = requested && scriptRequest;
        bool pause = requested || suspended;
        if (pause == paused && suspended == this.suspended) return;
        if (pause != paused)
        {
            if (pause) play.Pause(); else play.Resume();
        }
        audio.Pause(pause, suspended);
        paused = pause;
        this.suspended = suspended;
    }

    internal void Commit()
    {
        Require();
        if (nextMute is { } next && next != mute)
        {
            if (Level is { } level)
            {
                var preferences = level.Run.Settings;
                if (!preferences.Apply(preferences.Value with { Muted = next })) level.Run.Message = "设置未保存，请重试";
                else mute = next;
            }
            else { storage.Muted = next; mute = next; }
            if (mute) audio.Dispose();
        }
        nextMute = null;
        foreach (var pair in saves) { storage.Save(pair.Key, pair.Value); SavesCommitted++; }
        saves.Clear();
        audio.Reclaim();
        if (!mute && !suspended)
            for (int i = 0; i < count; ++i)
            {
                var cue = pending[i];
                if (paused && cue.Group == CueGroup.Effects) continue;
                audio.Play(cue.Wave, cue.Priority, cue.Group, Level?.Run.Settings.Value.Gain(cue.Group) ?? 10000);
            }
        count = 0;
    }

    private bool runtimeReleased;
    // Finish the last activation before releasing its shared physics host. The
    // report and legacy read-only save verification still use counters/storage.
    internal void ReleaseRuntime()
    {
        if (runtimeReleased) return;
        Require();
        audio.Release(nextOutput);
        nextOutput = null;
        Plane?.Dispose();
        runtimeReleased = true;
    }

    public void Dispose()
    {
        if (disposed) return;
        ReleaseRuntime();
        disposed = true;
        saves.Clear();
    }
}
