using System.Text.Json;
using Ncma.Export;
using Ncma.Extensions;

internal static partial class PluginAnalysisTests
{
    private static readonly Guid ProjectId = Guid.Parse("27d3418f-585f-482e-8f9c-65d589e53c32");
    private static readonly Guid ObjectId = Guid.Parse("5cff1008-bef7-4a70-80e8-19a5e5a02b12");
    private static readonly ExtensionVersion Host = new(1, 1, 0);

    private sealed record Spec(string Id, string? Dependency = null, string? Requires = null,
        string? Provides = null, bool Enabled = true, string Scope = "Runtime", int? Abi = null,
        string Api = "1.0.0", string Version = "1.0.0", bool Optional = false, bool OwnsHealth = false);

    private sealed class Fixture
    {
        private readonly string dir;
        public string[] Roots = ["combat"];
        public string[] Exclude = [];
        public string? Provider;
        public bool Health;
        public bool External;
        public string? Source;
        public string Project => Path.Combine(dir, "Game.ncmaproject");
        public Fixture(string root)
        {
            dir = Path.Combine(root, "out/verification/m9-1b", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "Scripts"));
        }
        public void Write(string relative, object data)
        {
            string file = Path.Combine(dir, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, JsonSerializer.Serialize(data, new JsonSerializerOptions
            {
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            }));
        }

        public void Prepare(params Spec[] specs)
        {
            Write("Game.ncmaproject", new { schemaVersion = 2, projectId = ProjectId, name = "Arena",
                startupScene = "Arena.ncmascene", pluginSettings = "Settings/Plugins.json", assetRoots = new[] { "Assets" } });
            Write("Scripts/Main.cs", "fixture");
            Write("Assets/Hud.ui", "fixture");
            Write("Arena.ncmascene", new { version = 1, name = "Arena", objects = Health
                ? [new { id = ObjectId, name = "Hero", behaviours = Array.Empty<object>(), components =
                    new[] { new { typeId = "combat.health", version = 1, data = new { hp = 10 } } } }]
                : Array.Empty<object>() });

            Write("Settings/BuildProfiles/Game.ncexport", new { schemaVersion = 1, profileId = "game",
                plugins = Roots, excludePlugins = Exclude });
            Write("Settings/Plugins.json", new { schemaVersion = 2,
                plugins = specs.Select(s => new { id = s.Id, version = s.Version, enabled = s.Enabled,
                    manifest = External ? null : FileName(s.Id), source = Source }),
                providers = Provider is null ? null : new[] { new { capability = "physics", plugin = Provider } } });
            foreach (var s in specs)
            {
                var dep = s.Dependency is null ? null : new[] { new { id = s.Dependency, minimum = "1.0.0", maximum = "1.2.0" } };
                Write(FileName(s.Id), new { schemaVersion = s.Abi.HasValue ? 2 : 1, id = s.Id, displayName = s.Id, version = s.Version,
                    minimumHostApi = s.Api, platforms = new[] { "Windows" }, license = "Test",
                    modules = new[] { new { id = s.Id, scope = s.Scope, buildUnit = s.Id, nativeAbi = s.Abi,
                        contributions = s.OwnsHealth ? new[] { "combat.health" } : null } },
                    required = s.Optional ? null : dep, optional = s.Optional ? dep : null,
                    provides = s.Provides is null ? null : new[] { s.Provides },
                    requires = s.Requires is null ? null : new[] { s.Requires } });
            }
        }

        private static string FileName(string id) => $"Plugins/{id}/{id}.ncplugin";
        public PluginCandidate Candidate(PluginSource source) =>
            PluginCandidate.Read(source, Path.Combine(dir, FileName("combat")));
        public PluginAnalysis Analyze(params Spec[] specs)
        {
            Prepare(specs);
            return new(AuthoringProject.Load(Project), Host);
        }
    }

    public static void Register(CaseHarness harness, string root)
    {
        void Case(string title, Action<Fixture> action) =>
            harness.Case("M9 analysis " + title, () => action(new(root)));

        static PluginConflict Reject(PluginAnalysis analysis, string code)
        {
            try { analysis.Resolve("game"); }
            catch (PluginConflict ex) when (ex.Code == code && ex.Chain.Length > 0) { return ex; }
            throw new Exception("Expected rejection: " + code);
        }

        var combat = new Spec("combat", Dependency: "character");
        var character = new Spec("character", Requires: "physics");
        var jolt = new Spec("jolt", Provides: "physics");
        var alt = new Spec("other", Provides: "physics");
        Case("draft explicit profile stays pinned and does not mutate the project", f =>
        {
            var source = f.Analyze(combat, character, jolt);
            var saved = new PluginDraft(source);
            var next = saved.Set("combat", false);
            Check(next.RestartRequired && next.Unverified.Length == 4 && !next.IsConsistent);
            Check(next.Conflicts.Any(p => p.Code == "plugin_enable_required"));
            Check(next.Inspect("combat").References.Any(u => u.Strong && u.Kind == UseKind.Profile));
            Check(!next.Profiles.Single().Comparable && next.Profiles.Single().Removed.IsEmpty);
            Check(saved.Enabled("combat") && saved.Changes.IsEmpty && source.Resolve("game").StartupOrder.Length == 3);
            Check(!next.Set("combat", true).RestartRequired);
            Conflict("plugin_missing", () => saved.Set("not-installed", true));
        });
        Case("draft inherited roots and transitive dependency impact", f =>
        {
            f.Prepare(combat, character, jolt);
            f.Write("Settings/BuildProfiles/Game.ncexport", new { schemaVersion = 1, profileId = "game" });
            var project = AuthoringProject.Load(f.Project);
            var draft = new PluginDraft(new PluginAnalysis(project, Host, null,
                new(project, UseKind.Script, true, []), new(project, UseKind.Animation, true, []),
                new(project, UseKind.Asset, true, []), new(project, UseKind.Ui, true, [])));
            Check(!draft.Set("character", false).IsConsistent);
            var next = draft.Set("combat", false).Set("character", false);
            Check(next.IsConsistent && next.Profiles.Single().Removed.SequenceEqual(["character", "combat"]));
            Check(next.Profiles.Single().After!.StartupOrder.Single().Manifest.Id == "jolt");
            Check(draft.Profiles.Single().After!.StartupOrder.Length == 3);
        });
        Case("transitive closure and pin", f =>
        {
            f.Provider = "jolt";
            var a = f.Analyze(alt, character, jolt, combat);
            var result = a.Resolve("game");
            Check(result.StartupOrder.Select(s => s.Manifest.Id).SequenceEqual(["jolt", "character", "combat"]));
            Check(result.Plan.DependencyCount == 2 && result.Providers["physics"] == "jolt");
            var impact = a.InspectDisable("jolt");
            Check(!impact.CanDisable && impact.AffectedPlugins.SequenceEqual(["character", "combat"]));
            var b = f.Analyze(combat, jolt, character, alt).Resolve("game");
            Check(b.Edges.SequenceEqual(result.Edges));
        });
        Case("provider ambiguity", f => Check(Reject(f.Analyze(combat, character, alt, jolt),
            "plugin_provider_ambiguous").Candidates.SequenceEqual(["jolt", "other"])));
        Case("missing provider", f => Reject(f.Analyze(combat, character), "plugin_provider_missing"));
        Case("disabled", f => Reject(f.Analyze(combat, character with { Enabled = false }), "plugin_enable_required"));
        Case("cycle", f => Reject(f.Analyze(combat, new Spec("character", "combat")), "plugin_dependency_cycle"));
        Case("host", f => Reject(f.Analyze(new Spec("combat", Api: "2.0.0")), "plugin_host_api"));
        Case("abi", f => Reject(f.Analyze(new Spec("combat", Abi: 3)), "plugin_native_abi"));

        Case("scope", f => Reject(f.Analyze(new Spec("combat", Scope: "Editor")), "plugin_runtime_missing"));
        Case("version", f => Reject(f.Analyze(combat, character with { Version = "1.3.0" }), "plugin_version"));
        Case("optional with no fallback", f => Reject(f.Analyze(combat with { Optional = true }), "plugin_fallback_required"));
        Case("excluded pin", f =>
        {
            f.Exclude = ["jolt"];
            f.Provider = "jolt";
            var conflict = Reject(f.Analyze(combat, character, alt, jolt), "plugin_required_excluded");
            Check(conflict.Chain.Contains("character") && conflict.Chain.Last() == "jolt");
        });
        Case("scene root and UUID", f =>
        {
            f.Health = true;
            f.Roots = [];
            var a = f.Analyze(new Spec("combat", OwnsHealth: true));
            Check(a.Resolve("game").Roots.Single().ObjectId == ObjectId);
            var use = a.InspectDisable("combat").References.Single();
            Check(use.File == "Arena.ncmascene" && use.Field == "$.objects[0].components[0].typeId");
            f.Exclude = ["combat"];
            Reject(f.Analyze(new Spec("combat", OwnsHealth: true)), "plugin_required_excluded");
        });
        Case("source ambiguity and explicit selection", f =>
        {
            f.External = true;
            f.Prepare(new Spec("combat"));
            var shared = f.Candidate(PluginSource.Shared);
            var engine = f.Candidate(PluginSource.Engine);
            try { AuthoringProject.Load(f.Project, shared, engine); throw new Exception("Source shadowing."); }
            catch (ManifestException ex) when (ex.Code == "plugin_source_ambiguous") { }
            f.Source = "Shared";
            f.Prepare(new Spec("combat"));
            var project = AuthoringProject.Load(f.Project, engine, shared);
            Check(new PluginAnalysis(project, Host).Resolve("game").StartupOrder.Single().Source == PluginSource.Shared);
        });
        Case("fail closed and domain coverage", f =>
        {
            f.Roots = [];
            var a = f.Analyze(new Spec("combat"));
            Check(!a.InspectDisable("combat").CanDisable);
            var p = AuthoringProject.Load(f.Project);
            DomainScan[] scans = [.. new[] { UseKind.Script, UseKind.Ui, UseKind.Animation, UseKind.Asset }
                .Select(k => new DomainScan(p, k, true, []))];
            var reopened = AuthoringProject.Load(f.Project);
            try { _ = new PluginAnalysis(reopened, Host, null, scans); throw new Exception("Stale scans accepted."); }
            catch (ArgumentException) { }
            Check(new PluginAnalysis(p, Host, null, scans).InspectDisable("combat").CanDisable);
            scans[1] = scans[1] with { References = [new("combat", UseKind.Ui, "Assets/Hud.ui", "health", ObjectId)] };
            var b = new PluginAnalysis(p, Host, null, scans);
            Check(!b.InspectDisable("combat").CanDisable && b.Resolve("game").Roots.Single().Kind == UseKind.Ui);
        });
        foreach (string type in new[] { "ncma.character.capsule", "ncma.physics.box" })
            Case("Jolt dependency for " + type, f =>
            {
                f.Roots = [];
                f.Exclude = [RuntimePhysicsPlan.JoltPlugin];
                f.Prepare(new Spec(RuntimePhysicsPlan.JoltPlugin));
                f.Write("Arena.ncmascene", new { version = 1, name = "Arena", objects = new[]
                {
                    new { id = ObjectId, name = "Body", behaviours = Array.Empty<object>(),
                        components = new[] { new { typeId = type, version = 1, data = new { } } } }
                } });
                var analysis = new PluginAnalysis(AuthoringProject.Load(f.Project), Host);
                var usage = analysis.InspectDisable(RuntimePhysicsPlan.JoltPlugin).References.Single();
                Check(usage.Strong && usage.Kind == UseKind.Component && usage.File == "Arena.ncmascene" &&
                    usage.ObjectId == ObjectId && usage.Field == "$.objects[0].components[0].typeId");
                Check(Reject(analysis, "plugin_required_excluded").Chain.Contains(usage.Field));
            });
        harness.Case("M9 Island fallback does not enable effects", () =>
        {
            var p = AuthoringProject.Load(Path.Combine(root, "engine/assets/examples/export/Island/Island.ncmaproject"));
            var a = new PluginAnalysis(p, Host);
            Check(a.Resolve("release").Fallbacks.Single().Module == "combat.runtime");
            Check(a.Resolve("demo").Plan.StartupOrder.Count == 0);
        });
    }

    private static void Check(bool ok)
    {
        if (!ok) throw new InvalidOperationException("Plugin analysis invariant failed.");
    }
}
