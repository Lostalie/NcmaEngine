using System.Diagnostics;
using System.Text.Json.Nodes;
using Ncma.Application;
using Ncma.Export;
using Ncma.Extensions;

internal static class ExportManifestTests
{
    private const string Project = "Island.ncmaproject";
    private const string Plugin = "Plugins/Combat/Combat.ncplugin";
    private const string Settings = "Settings/Plugins.json";
    private const string Release = "Settings/BuildProfiles/Release.ncexport";
    private const string Demo = "Settings/BuildProfiles/Demo.ncexport";

    internal static void Register(CaseHarness harness, string root, string assembly)
    {
        string examples = Path.Combine(root, "engine/assets/examples");
        string island = Path.Combine(examples, "export/Island");
        string staging = Path.Combine(root, "out/verification/m9-1a", Guid.NewGuid().ToString("N"));

        harness.Case("M9 v1 keeps identity, physics and mandatory DLL", () =>
        {
            string dir = Directory.CreateDirectory(Path.Combine(staging, "v1")).FullName;
            string file = Path.Combine(dir, "sample.ncmaproject");
            File.Copy(Path.Combine(examples, "player/sample.ncmaproject"), file);
            File.Copy(Path.Combine(examples, "player/start.ncmascene"), Path.Combine(dir, "start.ncmascene"));
            byte[] before = File.ReadAllBytes(file);
            try { ProjectContext.Load(file); throw new Exception("Missing DLL was accepted."); }
            catch (FileNotFoundException) { }
            File.Copy(assembly, Path.Combine(dir, "Ncma.Gameplay.Sample.dll"));
            var v1 = ProjectContext.Load(file).Configuration;
            Check(v1.ProjectId == Guid.Parse("0ad83c60-879d-4fbd-8a47-d7f79ea3f001") &&
                v1.StartupScene == "start.ncmascene" && v1.Plugins.Length == 0 && !v1.PhysicsEnabled);
            Check(File.ReadAllBytes(file).SequenceEqual(before));
        });

        harness.Case("M9 authoring without plugins or a compiled DLL", () =>
        {
            string file = Path.Combine(examples, "export/Minimal/Minimal.ncmaproject");
            var project = AuthoringProject.Load(file);
            Check(project.Selection.Plugins.IsEmpty && project.ScriptRoot == new Setting<string>("Scripts", ValueOrigin.Default));
            Check(!project.PhysicsEnabled.Value && project.Scenes.SequenceEqual(["Scenes/Main.ncmascene"]));
        });

        harness.Case("M9 rejects redirected Scripts before reading a scene", () =>
        {
            // Both sides belong to this fresh fixture. Never point a link at the checkout or a user project.
            var dir = Directory.CreateDirectory(Path.Combine(staging, "redirect")).FullName;
            Directory.CreateDirectory(Path.Combine(dir, "target"));
            if (OperatingSystem.IsWindows())
            {
                var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
                {
                    WorkingDirectory = dir, UseShellExecute = false, CreateNoWindow = true,
                    ArgumentList = { "/d", "/c", "mklink", "/J", "Scripts", "target" }
                };
                using var process = Process.Start(start) ?? throw new InvalidOperationException("No junction fixture.");
                Check(process.WaitForExit(5000) && process.ExitCode == 0);
            }
            else Directory.CreateSymbolicLink(Path.Combine(dir, "Scripts"), "target");
            var file = Path.Combine(dir, "Minimal.ncmaproject");
            File.Copy(Path.Combine(examples, "export/Minimal/Minimal.ncmaproject"), file);
            try { AuthoringProject.Load(file); throw new Exception("Redirect not rejected."); }
            catch (ManifestException e) when (e.File == "Minimal.ncmaproject" &&
                e.Field == "$.scriptRoot" && e.Code == "path_redirected") { }
        });

        harness.Case("M9 one game, two profiles, no side effects", () =>
        {
            var before = Snapshot(island);
            var project = AuthoringProject.Load(Path.Combine(island, Project));
            var choice = project.Selection.Plugins.Single();
            Check(choice.Enabled && choice.Manifest.Id == "game.combat" &&
                choice.Manifest.Optional.Single().Maximum == new ExtensionVersion(1, 3, 0));
            Check(choice.Manifest.Modules.Select(m => m.Scope).SequenceEqual([ModuleScope.Runtime, ModuleScope.Editor]));
            Check(project.Selection.Providers["combat.damage"] == "game.combat");
            var release = project.ReadProfile(Release);
            var demo = project.ReadProfile(Demo);
            Check(release.ProjectId == project.ProjectId && demo.ProjectId == project.ProjectId);
            Check(release.StartupScene == new Setting<string>("Scenes/Main.ncmascene", ValueOrigin.Project));
            Check(demo.StartupScene == new Setting<string>("Scenes/Demo.ncmascene", ValueOrigin.Profile));
            Check(release.RuntimeMode == new Setting<string>("SelfContained", ValueOrigin.Default));
            Check(demo.AssetRoots.Value.SequenceEqual(["Assets/Common"]) && demo.Plugins.Value.IsEmpty);
            Check(demo.DynamicAssets.Value.Length == 1 && release.DynamicAssets.Value.Length == 2);
            Check(release.AssetRoots.Value.Length == 2 && release.Plugins.Value.Single() == "game.combat");
            Check(project.ReadProfile(Release).StartupScene == release.StartupScene);
            Check(before.SequenceEqual(Snapshot(island)));
        });

        harness.Case("M9 six product purposes, isolated probes and content-preserving LowSpec", () =>
        {
            var project = AuthoringProject.Load(Path.Combine(island, Project));
            var graph = new PluginAnalysis(project, new(1, 0, 0));
            Check(graph.Profiles.Values.Select(p => p.Purpose).Distinct().Count() == 6);
            var ship = graph.Resolve("release");
            var low = graph.Resolve("low-spec");
            var delta = ProfileDelta.Compare(ship, low);
            Check(delta.QualityChanged && !delta.StartupChanged && delta.RemovedPlugins.IsEmpty &&
                delta.AddedAssets.IsEmpty && low.Profile.DataSlot == ship.Profile.DataSlot);
            Check(low.Profile.Quality.Value == "Low" && graph.Resolve("demo").Profile.DataSlot != ship.Profile.DataSlot);
            Check(graph.Resolve("development").Profile.RuntimeMode.Value == "FrameworkDependent");
            foreach (var id in new[] { "benchmark", "combat-test" })
            {
                var test = graph.Resolve(id).Profile;
                Check(test.Probes && !test.Distributable && !ship.Profile.Scenes.Value.Contains(test.StartupScene.Value));
            }
        });

        harness.Case("M14 legacy and explicit renderer names preserve the project and data slot", () =>
        {
            var baseline = AuthoringProject.Load(Path.Combine(island,Project)).ReadProfile(Demo);
            Check(baseline.Renderer == new Setting<string>("Direct3D11",ValueOrigin.Default));
            foreach (string api in new[] { "Direct3D11", "Vulkan", "OpenGL" })
            {
                string copy = Path.Combine(staging,"backend-" + api);
                foreach (string source in Directory.EnumerateFiles(island,"*",SearchOption.AllDirectories))
                {
                    string path = Path.Combine(copy,Path.GetRelativePath(island,source));
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.Copy(source,path);
                }
                string file = Path.Combine(copy,Demo);
                File.WriteAllText(file,Edit(n => n["renderer"] = api)(File.ReadAllText(file)));
                var before = Snapshot(copy);
                var selected = AuthoringProject.Load(Path.Combine(copy,Project)).ReadProfile(Demo);
                Check(selected.Renderer == new Setting<string>(api,ValueOrigin.Profile) &&
                    selected.ProjectId == baseline.ProjectId && selected.StartupScene == baseline.StartupScene &&
                    selected.DataSlot == baseline.DataSlot && before.SequenceEqual(Snapshot(copy)));
            }
        });

        void Reject(string name, string input, string field, string code, Func<string, string> alter)
        {
            harness.Case("M9 reject " + name, () =>
            {
                string copy = Path.Combine(staging, name);
                foreach (var source in Directory.EnumerateFiles(island, "*", SearchOption.AllDirectories))
                {
                    string target = Path.Combine(copy, Path.GetRelativePath(island, source));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(source, target);
                }
                string file = Path.Combine(copy, input);
                File.WriteAllText(file, alter(File.ReadAllText(file)));
                var before = Snapshot(copy);
                try
                {
                    var project = AuthoringProject.Load(Path.Combine(copy, Project));
                    project.ReadProfile(Demo);
                    throw new Exception("Invalid manifest accepted: " + name);
                }
                catch (ManifestException e) when (e.File == input && e.Field == field && e.Code == code)
                {
                    Check(before.SequenceEqual(Snapshot(copy)));
                }
            });
        }

        static Func<string, string> Edit(Action<JsonNode> change) => text =>
        {
            var node = JsonNode.Parse(text)!;
            change(node);
            return node.ToJsonString();
        };

        Reject("schema", Project, "$.schemaVersion", "unsupported_schema", Edit(n => n["schemaVersion"] = 3));
        Reject("size", Project, "$", "file_budget", t => t + new string(' ', 65536));
        Reject("duplicate", Project, "$.name", "duplicate_field", t => "{\"name\":\"test\"," + t[1..]);
        Reject("escape", Project, "$.scenes[0]", "invalid_relative_path", Edit(n => n["scenes"]![0] = "../Main.ncmascene"));
        Reject("case", Project, "$.scenes[0]", "path_case_conflict", Edit(n => n["scenes"]![0] = "scenes/Main.ncmascene"));
        Reject("id", Plugin, "$.id", "extension_id_invalid", Edit(n => n["id"] = "Game_Combat"));
        Reject("version", Plugin, "$.version", "invalid_version", Edit(n => n["version"] = "1.01.0"));
        Reject("pin", Settings, "$.plugins[0].version", "plugin_version_mismatch", Edit(n => n["plugins"]![0]!["version"] = "1.1.0"));
        Reject("module", Plugin, "$.modules[1]", "duplicate_entry", Edit(n => n["modules"]![1]!["id"] = "combat.runtime"));
        Reject("range", Plugin, "$.optional[0]", "extension_dependency_range_invalid",
            Edit(n => n["optional"]![0]!["maximum"] = "2.0.0"));
        Reject("dependency-budget", Plugin, "$.optional", "array_budget", Edit(n =>
        {
            var list = n["optional"]!.AsArray();
            while (list.Count <= ExtensionDescriptor.MaxDependencies) list.Add(list[0]!.DeepClone());
        }));
        Reject("debug-shipping", Demo, "$.configuration", "shipping_requires_release", Edit(n => n["configuration"] = "Debug"));
        Reject("misleading-low", Demo, "$.quality", "low_spec_quality", Edit(n => n["purpose"] = "LowSpec"));
        Reject("invalid-icon", Demo, "$.icon", "icon_format", Edit(n => n["icon"] = "Assets/Common/Title.txt"));
        Reject("profile-schema", Demo, "$.purpose", "unknown_field", Edit(n => n["schemaVersion"] = 1));
        Reject("identity", Demo, "$.projectId", "unknown_field", Edit(n => n["projectId"] = Guid.NewGuid().ToString()));
        Reject("secret", Demo, "$.apiKey", "unknown_field", Edit(n => n["apiKey"] = "fixture"));
        Reject("backend", Demo, "$.renderer", "unsupported_value", Edit(n => n["renderer"] = "VulkanMobile"));
        Reject("backend-case", Demo, "$.renderer", "unsupported_value", Edit(n => n["renderer"] = "opengl"));
        Reject("backend-null", Demo, "$.renderer", "string_required", Edit(n => n["renderer"] = null));
        Reject("unknown-window-field", Demo, "$.window.width", "duplicate_field",
            t => t.Replace("\"width\": 1280", "\"width\": 1280, \"width\": 720", StringComparison.Ordinal));
        Reject("command", Demo, "$.window.command", "unknown_field", Edit(n => n["window"]!["command"] = "fixture"));
        Reject("plugin-conflict", Demo, "$.plugins[0]", "plugin_excluded", Edit(n => n["plugins"] = new JsonArray("game.combat")));
        Reject("unselected", Demo, "$.plugins[0]", "plugin_not_enabled", Edit(n => n["plugins"] = new JsonArray("other.plugin")));
        Reject("scope", Demo, "$.assetRoots[0]", "outside_project", Edit(n => n["assetRoots"]![0] = "Assets"));
        Reject("dynamic-root", Demo, "$.dynamicAssets[0]", "asset_outside_roots",
            Edit(n => n["dynamicAssets"]![0] = "Assets/Full/Epilogue.txt"));
    }

    private static string[] Snapshot(string root) =>
        Directory.EnumerateFileSystemEntries(root, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(p => p + ":" + (Directory.Exists(p) ? "/" : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(p)))))
            .ToArray();

    private static void Check(bool condition)
    {
        if (!condition) throw new InvalidOperationException("M9 manifest invariant failed.");
    }
}
