using System.Text.Json.Serialization;

namespace Ncma.Application;

public sealed record GameAnchor(string Id, Guid ObjectId, string[] Aliases);
public sealed record GameLevel(string Id, Guid? Camera, GameAnchor[] Checkpoints, string[] Aliases, bool Skin = false, bool Fonts = false);

public sealed partial record GameContent
{
    // Schema 1 is byte-for-byte unchanged. A schema 2 catalog is parallel to Scenes.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GameLevel[]? Levels { get; init; }

    public int LevelIndex(string id, bool migrating = false)
        => Levels is null ? -1 : Array.FindIndex(Levels, row => row.Id == id || migrating && row.Aliases.Contains(id));

    private void ValidateLevels()
    {
        if (Schema is 1 or 3 && Levels is null) return;
        if (Schema is not (2 or 4) || Levels == null || Levels.Length != Scenes.Length)
            throw new InvalidDataException("game_level_count");
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in Levels)
        {
            if (row == null || row.Checkpoints is not { Length: <= 64 } ||
                row.Camera == Guid.Empty || row.Skin && !row.Camera.HasValue || row.Camera.HasValue != (Display.View == "Scene3DWithHud"))
                throw new InvalidDataException("game_level_metadata");
            Accept(keys, row.Id, row.Aliases);
            var local = new HashSet<string>(StringComparer.Ordinal);
            foreach (var checkpoint in row.Checkpoints)
            {
                if (checkpoint == null || checkpoint.ObjectId == Guid.Empty)
                    throw new InvalidDataException("game_anchor_missing");
                Accept(local, checkpoint.Id, checkpoint.Aliases);
            }
        }
        if (Levels[Entry].Camera != Display.Camera) throw new InvalidDataException("game_entry_camera");

        static void Accept(HashSet<string> names, string key, string[] aliases)
        {
            if (aliases is not { Length: <= 8 }) throw new InvalidDataException("game_alias_budget");
            foreach (string name in aliases.Prepend(key))
            {
                if (name is not { Length: > 0 and <= 96 } || name[0] is < 'a' or > 'z' ||
                    name[^1] is '.' or '-' || name.Contains("..", StringComparison.Ordinal) ||
                    name.Any(c => c is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '-')) ||
                    !names.Add(name)) throw new InvalidDataException("game_level_key");
            }
        }
    }
}
