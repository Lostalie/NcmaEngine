namespace Ncma;

/// <summary>Immutable committed input observation; key codes 0..383, mouse buttons 384..391.</summary>
public sealed class InputState
{
    public const int WordCount = 8;
    private readonly ulong[] _held, _pressed, _released;
    internal InputState(ulong[] held, ulong[] pressed, ulong[] released, double x, double y, ulong sequence, bool focused)
    { _held = (ulong[])held.Clone(); _pressed = (ulong[])pressed.Clone(); _released = (ulong[])released.Clone();
      PointerX = x; PointerY = y; FrameSequence = sequence; Focused = focused; }
    public double PointerX { get; }
    public double PointerY { get; }
    public ulong FrameSequence { get; }
    public bool Focused { get; }
    private static bool Test(ulong[] words, int key)
    { if ((uint)key >= WordCount * 64) throw new ArgumentOutOfRangeException(nameof(key)); return (words[key / 64] & (1UL << (key % 64))) != 0; }
    public bool Held(int key) => Test(_held, key);
    public bool Pressed(int key) => Test(_pressed, key);
    public bool Released(int key) => Test(_released, key);
    internal static InputState Empty => new(new ulong[WordCount], new ulong[WordCount], new ulong[WordCount], 0, 0, 0, false);
}

public enum CuePriority { Ambient, Action, Critical }

/// <summary>Stable game-defined IDs, not native body handles. One namespace per running game.</summary>
public readonly record struct GameBox2D(ulong Id, System.Numerics.Vector2 Center, System.Numerics.Vector2 HalfSize,
    bool Dynamic, float Density = 1);
public readonly record struct GameVelocity2D(ulong Id, System.Numerics.Vector2 Value);
public readonly record struct GameBody2D(ulong Id, System.Numerics.Vector2 Center, System.Numerics.Vector2 Velocity,
    float Angle, ulong Tick);

/// <summary>Owner-thread, fixed-step plane. 4096 live bodies; velocities apply on the next committed step.
/// Create and remove are immediate. A failed session stops; there is no rollback of external simulation.</summary>
public interface IGamePhysics2D
{
    void Create(ReadOnlySpan<GameBox2D> boxes);
    void SetVelocities(ReadOnlySpan<GameVelocity2D> velocities);
    void Remove(ReadOnlySpan<ulong> ids);
    int Read(Span<GameBody2D> bodies, int offset = 0);
}

/// <summary>Owner-thread services for linked games. No file paths, device handles or plugin lookup.</summary>
public interface IGameServices
{
    IGameFlow? Flow => null;
    IGamePhysics2D? Physics2D { get; }
    bool Muted { get; set; }
    /// <summary>Session total of committed, unblocked hits that dealt damage, across all actors.</summary>
    ulong LandedHits { get; }
    bool PlayCue(string key, CuePriority priority = CuePriority.Action);
    ReadOnlyMemory<byte> TextAsset(string key);
    byte[]? Load(int slot);
    void Save(int slot, ReadOnlySpan<byte> payload);
    void RequestPause();
}

public interface IGameplayContext
{
    IGameServices? Services => null;
    Guid SessionId { get; }
    ulong Tick { get; }
    InputState Input { get; }
    /// <summary>Read-only semantic UI observations during fixed update only; empty in other phases.</summary>
    GameplayUiInput UiInput { get; }
    IRuntimeCommands Commands { get; }
}

public sealed record CleanupContext(Guid ObjectId, Guid BindingId, string TypeName);

public sealed partial class SceneWorld
{
    private IGameplayContext? _context;
    public IGameplayContext Context { get { Verify(); return _context ?? throw new InvalidOperationException("No Play context."); } }
    internal void SetContext(IGameplayContext? context) => _context = context;
}
