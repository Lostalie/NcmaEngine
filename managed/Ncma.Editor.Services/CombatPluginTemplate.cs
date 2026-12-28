using System.Text;

namespace Ncma.Editor.Services;

// The sample is part of the editor, not a directory discovered in the opened project.
// Build no project/targets here and leave Settings/Plugins.json untouched.
internal static class CombatPluginTemplate
{
    internal const string Id = "game.combat";
    internal const string Manifest = "Combat.ncplugin";
    internal static Dictionary<string, byte[]> Files() => new(StringComparer.Ordinal)
    {
        [Manifest] = Encoding.UTF8.GetBytes("""
            {
              "schemaVersion": 2,
              "id": "game.combat",
              "displayName": "Combat",
              "version": "1.0.0",
              "minimumHostApi": "1.0.0",
              "modules": [
                { "id": "combat.runtime", "scope": "Runtime", "buildUnit": "game.combat.runtime" },
                { "id": "combat.tests", "scope": "Test", "buildUnit": "game.combat.tests",
                  "dependencies": ["combat.runtime"] }
              ],
              "platforms": ["Windows"],
              "license": "Project"
            }
            """),
        ["Runtime/Damage.cs"] = Encoding.UTF8.GetBytes("""
            using System;
            namespace Game.Combat;

            public static class Damage
            {
                // Bind once at composition. The caller owns both buffers.
                public static void Apply(Span<int> health, ReadOnlySpan<int> hits)
                {
                    if (health.Length != hits.Length || hits.Overlaps(health))
                        throw new ArgumentException("Expected two disjoint buffers of equal length.");
                    for (int i = 0; i < health.Length; i++)
                        health[i] = Math.Max(0, Math.Max(0, health[i]) - Math.Max(0, hits[i]));
                }
            }
            """),
        ["Tests/DamageChecks.cs"] = Encoding.UTF8.GetBytes("""
            using System;
            namespace Game.Combat.Tests;

            public static class DamageChecks
            {
                public static void Verify()
                {
                    int[] health = { 20, 4, 7 };
                    Damage.Apply(health, new[] { 3, 8, -2 });
                    if (health[0] != 17 || health[1] != 0 || health[2] != 7)
                        throw new InvalidOperationException("Damage checks failed.");
                }
            }
            """),
        ["LICENSE.txt"] = "Project-local template. Set the project license before distribution."u8.ToArray()
    };
}
