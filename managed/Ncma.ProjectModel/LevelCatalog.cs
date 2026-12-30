using System.Collections.Immutable;
using Ncma.Scene;

namespace Ncma.Export;

public sealed record LevelCheckpoint(string Id, Guid ObjectId, ImmutableArray<string> Aliases);
public sealed record LevelDefinition(string Id, string Scene, ImmutableArray<LevelCheckpoint> Checkpoints,
    ImmutableArray<string> Aliases);

// Stable player-facing keys are independent of the path, order of baked images and their hashes.
// Only saved progress can use an alias. Author references always name the current key.
internal static class LevelCatalog
{
    internal static ImmutableArray<LevelDefinition> Read(Field field, ImmutableArray<string> selected,
        Func<string, SceneDocumentSnapshot> capture)
    {
        var scopes = new HashSet<string>(StringComparer.Ordinal);
        var scenes = new HashSet<string>(StringComparer.Ordinal);
        var rows = field.List(selected.Length, row =>
        {
            row.Object("id", "scene", "checkpoints", "aliases");
            string id = row.Need("id").Id();
            var path = row.Need("scene");
            string scene = path.Text(1024);
            if (!selected.Contains(scene)) throw path.Error("level_outside_profile");
            if (!scenes.Add(scene)) throw path.Error("duplicate_level_scene");
            var aliases = Keys(row, id, scopes);
            var objects = capture(scene).Objects.ToDictionary(o => o.Id);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            var points = row.Child("checkpoints").List(64, point =>
            {
                point.Object("id", "objectId", "aliases");
                string key = point.Need("id").Id();
                var at = point.Need("objectId");
                if (!Guid.TryParseExact(at.Text(), "D", out Guid uuid) || uuid == Guid.Empty ||
                    !objects.TryGetValue(uuid, out var anchor) || !anchor.Components.Any(c => c.TypeId == "ncma.transform"))
                    throw at.Error("checkpoint_anchor_missing");
                return new LevelCheckpoint(key, uuid, Keys(point, key, keys));
            }, entry => entry.Id);
            return new LevelDefinition(id, scene, [.. points.OrderBy(p => p.Id, StringComparer.Ordinal)], aliases);
        }, entry => entry.Id, selected.Length);
        var byPath = rows.ToDictionary(row => row.Scene, StringComparer.Ordinal);
        return [.. selected.Select(path => byPath[path])];
    }

    private static ImmutableArray<string> Keys(Field field, string key, HashSet<string> keys)
    {
        if (!keys.Add(key)) throw field.Child("id").Error("duplicate_level_key");
        var aliases = field.Child("aliases").Ids(8);
        foreach (string old in aliases)
            if (!keys.Add(old)) throw field.Child("aliases").Error("ambiguous_level_alias");
        return [.. aliases.Order(StringComparer.Ordinal)];
    }

    internal static bool Compatible(ImmutableArray<LevelDefinition> main, ImmutableArray<LevelDefinition> other)
    {
        if (main.Length != other.Length) return false;
        foreach (var a in main)
        {
            var b = other.FirstOrDefault(item => item.Id == a.Id);
            if (b == null || a.Scene != b.Scene || !a.Aliases.SequenceEqual(b.Aliases) ||
                a.Checkpoints.Length != b.Checkpoints.Length) return false;
            for (int i = 0; i < a.Checkpoints.Length; i++)
            {
                var x = a.Checkpoints[i];
                var y = b.Checkpoints[i];
                if (x.Id != y.Id || x.ObjectId != y.ObjectId || !x.Aliases.SequenceEqual(y.Aliases)) return false;
            }
        }
        return true;
    }
}
