using Ncma.Application;
using Ncma.Characters;
using Ncma.Gameplay;

namespace Ncma.Player.App;

internal sealed class GameServices : IGameServices, ICommittedCombatSink, IDisposable
{
    private readonly GameStorage storage;
    private readonly GameAudio audio = new();
    private readonly Dictionary<string, GameWave> cues = new(StringComparer.Ordinal);
    private readonly Dictionary<string, byte[]> texts = new(StringComparer.Ordinal);
    private readonly (GameWave Wave, CuePriority Priority)[] pending = new (GameWave, CuePriority)[32];
    private readonly Dictionary<int, byte[]> saves = [];
    private readonly int owner = Environment.CurrentManagedThreadId;
    private int count;
    private bool mute, paused, requested, disposed, scriptRequest;
    internal bool KeyPause { get; private set; }
    internal bool ScriptPause { get; private set; }
    private bool? nextMute;
    internal long CuesPlayed => audio.Played;
    internal long CuesDropped => audio.Dropped;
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

    private ulong landed;
    public ulong LandedHits { get { Require(); return landed; } }
    void ICommittedCombatSink.ObserveCommitted(ReadOnlySpan<CombatEvent> events)
    {
        Require();
        foreach (ref readonly var item in events)
            if (item.Kind == CombatEventKind.Hit && item.Damage > 0) landed++;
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
        if (Muted || paused) return false;
        if (count == pending.Length)
        {
            int replace = -1;
            for (int i = 0; i < count; ++i)
                if (pending[i].Priority < priority && (replace == -1 || pending[i].Priority < pending[replace].Priority)) replace = i;
            if (replace == -1) return false;
            pending[replace] = (wave, priority);
        }
        else pending[count++] = (wave, priority);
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
        // Snapshot what the controller actually applied, not a queued request
        // made by a script in the simulation that follows this call.
        KeyPause = requested && !scriptRequest;
        ScriptPause = requested && scriptRequest;
        bool pause = requested || suspended;
        if (pause == paused) return;
        if (pause) play.Pause(); else play.Resume();
        audio.Pause(pause);
        paused = pause;
    }

    internal void Commit()
    {
        Require();
        if (nextMute is { } next && next != mute)
        {
            storage.Muted = next;
            mute = next;
            if (mute) audio.Dispose();
        }
        nextMute = null;
        foreach (var pair in saves) { storage.Save(pair.Key, pair.Value); SavesCommitted++; }
        saves.Clear();
        audio.Reclaim();
        if (!mute && !paused)
            for (int i = 0; i < count; ++i) audio.Play(pending[i].Wave, pending[i].Priority);
        count = 0;
    }

    public void Dispose()
    {
        if (disposed) return;
        Require();
        audio.Dispose();
        disposed = true;
        saves.Clear();
    }
}
