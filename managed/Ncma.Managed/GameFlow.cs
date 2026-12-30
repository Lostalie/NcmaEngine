namespace Ncma;

public enum GameAction
{
    Left, Right, Forward, Backward, Jump, Attack, Dodge, Interact, Confirm, Back, Pause, Mute
}

public enum CueGroup { Effects, Interface }

/// <summary>Immutable action map. Bind codes use the same keyboard and mouse space as InputState.</summary>
public sealed class GameBindings
{
    private readonly int[] keys;
    public static GameBindings Default { get; } = new([65, 68, 87, 83, 32, 74, 75, 69, 257, 256, 80, 77]);
    public int this[GameAction action] => keys[(int)action];
    public bool Pressed(InputState input, GameAction action) => input.Focused && input.Pressed(this[action]);
    public bool Held(InputState input, GameAction action) => input.Focused && input.Held(this[action]);
    public int[] CopyKeys() => (int[])keys.Clone();

    public GameBindings(ReadOnlySpan<int> codes)
    {
        keys = codes.ToArray();
        if (keys.Length != (int)GameAction.Mute + 1 || keys.Distinct().Count() != keys.Length ||
            !keys.All(Bindable)) throw new ArgumentException("game_binding");
    }

    // Left mouse, tab, arrows and editing keys remain available to the UI.
    public static bool Bindable(int code) => code is 32 or 39 or >= 44 and <= 57 or 59 or 61 or
        >= 65 and <= 93 or 96 or 256 or 257 or >= 290 and <= 301 or >= 320 and <= 336 or >= 385 and <= 391;

    public GameAction? Assigned(int code)
    {
        int index = Array.IndexOf(keys, code);
        return index < 0 ? null : (GameAction)index;
    }

    public GameBindings Rebind(GameAction action, int code, bool swap = false)
    {
        if (!Bindable(code)) throw new ArgumentException("game_binding_reserved");
        int[] result = CopyKeys();
        if (Assigned(code) is { } other && other != action)
        {
            if (!swap) throw new InvalidOperationException("game_binding_conflict");
            result[(int)other] = this[action];
        }
        result[(int)action] = code;
        return new(result);
    }
}

/// <summary>One activation of a packaged level. Requests are tentative until the host commits the frame.
/// Old activations cannot submit work. Only stable catalog IDs cross a load boundary.</summary>
public interface IGameFlow
{
    string LevelId { get; }
    string? CheckpointId { get; }
    string? SavedCheckpoint { get; }
    void Fail(string reason);
    Guid? SpawnObject { get; }
    ReadOnlyMemory<byte> Progress { get; }
    GameBindings Bindings { get; }
    string DisplayName { get; }
    /// <summary>Last committed health of the controlled character, when present.</summary>
    float? Health { get; }
    /// <summary>Queue hazard damage for the next character step. Does not generate an attack hit.</summary>
    bool TakeDamage(float amount);
    bool HasProgress { get; }
    bool CanContinue { get; }
    bool Completed { get; }
    bool CanRecover { get; }
    string Notice { get; }
    bool NewGame(string level, bool confirmed = false);
    bool Enter(string level);
    bool SaveCheckpoint(string checkpoint, ReadOnlySpan<byte> data);
    bool Retry();
    bool Continue();
    bool Recover(bool confirmed);
    bool ReturnToTitle();
    bool Complete();
    /// <summary>Updates a named, published text element after a successful frame.</summary>
    void Hud(string name, string text);
}
