using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Export;
using Ncma.Export.Physics;
using Ncma.Export.Rendering;
using Ncma.Extensions;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Scripting;
using Ncma.Ui;
using Ncma.Ui.Rendering;

internal static unsafe partial class Program
{
    private const string FlatFile = "Scenes/Flat.ncmascene", HudFile = "Scenes/Hud.ncmascene";

    private static PluginAnalysis ViewProject(SceneGpuFixture fixture, SceneDocument scene, bool costFixture = false)
    {
        string root = fixture.Root;
        Directory.CreateDirectory(Path.Combine(root, "Scripts"));
        Directory.CreateDirectory(Path.Combine(root, "Scenes"));
        File.WriteAllBytes(Path.Combine(root, FlatFile), new SceneDocument("Flat").CaptureBytes());
        File.WriteAllBytes(Path.Combine(root, HudFile), scene.CaptureBytes());
        void Write(string name, object value)
        {
            string path = Path.Combine(root, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, JsonSerializer.SerializeToUtf8Bytes(value));
        }
        const string flat = RuntimeRenderPlan.FlatPlugin, hud = RuntimeRenderPlan.ScenePlugin;
        const string jolt = RuntimePhysicsPlan.JoltPlugin;
        var plugins = new List<object>();
        const string box = RuntimePhysicsPlan.Box2DPlugin;
        foreach (var id in costFixture ? new[] { flat, hud, jolt, box } : new[] { flat, hud, jolt })
        {
            string manifest = $"Plugins/{id}/Module.ncplugin";
            string[] provides = [id == jolt ? "physics.3d" : id == box ? "physics.2d" : "render.view"];
            string buildUnit = id is jolt or box ? RuntimePhysicsPlan.SharedUnit : RuntimeRenderPlan.SharedUnit;
            var module = new { id, scope = "Runtime", buildUnit, nativeAbi = 1, contributions = provides };
            Write(manifest, new { schemaVersion = 2, id, displayName = id, version = "1.0.0",
                minimumHostApi = "1.0.0", modules = new[] { module }, provides, platforms = new[] { "Windows" }, license = "MIT" });
            plugins.Add(new { id, manifest, version = "1.0.0", enabled = true });
        }
        if (costFixture)
        {
            const string id = "game.relay", manifest = "Plugins/game.relay/Module.ncplugin";
            var module = new { id, scope = "Runtime", buildUnit = id };
            Write(manifest, new { schemaVersion = 2, id, displayName = id, version = "1.0.0",
                minimumHostApi = "1.0.0", modules = new[] { module }, platforms = new[] { "Windows" }, license = "MIT" });
            plugins.Add(new { id, manifest, version = "1.0.0", enabled = true });
        }
        Write("Settings/Plugins.json", new { schemaVersion = 2, plugins });
        Write("Views.ncmaproject", new { schemaVersion = 2, projectId = fixture.Project, name = "Views",
            startupScene = FlatFile, scenes = new[] { FlatFile, HudFile }, pluginSettings = "Settings/Plugins.json", physicsEnabled = true });
        void Profile(string profileId, string[] scenes, params string[] selected) =>
            Write($"Settings/BuildProfiles/{profileId}.ncexport", new { schemaVersion = 1, profileId,
                startupScene = scenes[0], scenes, plugins = selected });
        Profile("flat", [FlatFile], flat);
        Profile("hud", [HudFile], hud);
        Profile("both", [FlatFile], flat, hud);
        Profile("jolt", [FlatFile], flat, jolt);
        Profile("mixed", [FlatFile, HudFile], flat);
        if (costFixture) Profile("cost", [FlatFile], "game.relay");
        if (costFixture) Profile("bodies", [FlatFile], box);
        var project = AuthoringProject.Load(Path.Combine(root, "Views.ncmaproject"));
        // These generated scenes have no plugin references in scripts, assets, UI or animations.
        return new(project, new ExtensionVersion(1, 0, 0),
            new Dictionary<string, int> { [RuntimeRenderPlan.SharedUnit] = 1, [RuntimePhysicsPlan.SharedUnit] = 1 },
            new DomainScan(project, UseKind.Script, true, []), new DomainScan(project, UseKind.Asset, true, []),
            new DomainScan(project, UseKind.Ui, true, []), new DomainScan(project, UseKind.Animation, true, []));
    }

    private static void ViewConflict(string code, Action run)
    {
        try { run(); }
        catch (PluginConflict conflict) when (conflict.Code == code) { return; }
        throw new Exception("Expected " + code);
    }

    private static RuntimeUiPackage PreviewHud(string plugins, Guid project, bool text)
    {
        var ui = UiDefinition.Create(Guid.NewGuid(), "Export HUD");
        var rect = UiElement.Create(Guid.NewGuid(), "Panel", UiKind.Rectangle, ui.Root) with
        {
            Layout = UiLayout.Fixed(8, 8, 48, 24), Style = UiStyle.Default with { Fill = new(.2f, .4f, .8f, 1) }
        };
        ui = ui with { Elements = [ui.Elements[0], rect] };
        UiPackageFont[] fonts = [];
        if (text)
        {
            var repo = new DirectoryInfo(Path.GetFullPath(plugins));
            while (!File.Exists(Path.Combine(repo.FullName, "Build.bat")))
                repo = repo.Parent ?? throw new DirectoryNotFoundException("SDK font fixture");
            Guid id = Guid.NewGuid();
            byte[] font = File.ReadAllBytes(Path.Combine(repo.FullName, "engine/sdk/imgui/misc/fonts/ProggyClean.ttf"));
            fonts = [new(id, font, "ProggyClean by Tristan Grimmer; MIT. SDK imgui docs/FONTS.md.", true)];
            var label = UiElement.Create(Guid.NewGuid(), "Label", UiKind.Text, ui.Root) with
            {
                Order = 1, Font = id, Text = "HUD 100", FontSize = 26, Layout = UiLayout.Fixed(8, 40, 240, 40)
            };
            ui = ui with { Elements = [.. ui.Elements, label] };
        }
        byte[] bytes = RuntimeUiPackage.Encode(project, 1, ui, fonts, []);
        return RuntimeUiPackage.Decode(bytes, project, ui.AssetId, 1, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    private static int ExportRenderTests(string plugins, string output, string mode)
    {
        var fixture = new SceneGpuFixture(Path.GetFullPath(output));
        var (scene, camera, _, _) = fixture.Scene();
        var analysis = ViewProject(fixture, scene);
        var tests = new CaseHarness("Render export " + mode);
        using var scripts = new ScriptCatalogService();
        RuntimeTarget target = new(RuntimeCore.Minimal, [], scripts, new([], [], [], []), []);
        if (mode == "Contracts")
        {
            tests.Case("mutually exclusive", () => ViewConflict("render_view_conflict", () => new RuntimeBuildGraph(analysis, "both")));
            tests.Case("flat cannot start Jolt", () => ViewConflict("flat2d_jolt_conflict", () => new RuntimeBuildGraph(analysis, "jolt")));
            tests.Case("no silent fallback", () => ViewConflict("render_binding_required", () =>
                new RuntimeBuildGraph(analysis, "flat").Prepare(target, CompositionRegistry.Build(), scripts).Dispose()));
            return tests.Finish();
        }
        bool flat = mode switch { "Flat2D" => true, "SceneHud" => false, _ => throw new ArgumentException(mode) };
        var graph = new RuntimeBuildGraph(analysis, flat ? "flat" : "hud");
        var root = global::Ncma.Scene.Rendering.Generated.ComponentModule.Module;
        var editor = flat ? CompositionRegistry.Build() : CompositionRegistry.Build(root);
        if (!flat)
        {
            var core = new RuntimeCore(root, [.. CompositionRegistry.Inspect(root).Where(m => m != root)],
                [.. editor.Describe().Select(d => d.TypeId)]) { Contracts = [typeof(AssetKind).Assembly] };
            target = target with { Core = core };
        }
        using var loader = new PluginLoader();
        loader.Load(plugins, [new("platform", ModuleKind.Platform, "NcmaPlatform.dll", "NcmaPlatform.dll", 1, 0, []),
            new("renderer", ModuleKind.Renderer, "NcmaRenderer.dll", "NcmaRenderer.dll", 1, 2, ["platform"])]);
        using var window = new PlatformWindow(loader.Modules.Single(m => m.Kind == ModuleKind.Platform), mode, 256, 256, false);
        using var renderer = new RendererSession(loader.Modules.Single(m => m.Kind == ModuleKind.Renderer), window, 256, 256, pureUi: flat);
        var view = new UiViewport(256, 256, 1, default);
        using var hud = PreviewHud(plugins, fixture.Project, flat);
        using var assets = flat ? null : SceneAssetPreparation.Prepare(fixture.Root, fixture.Project, scene.CaptureSnapshot(), true);
        var input = new RenderInput(hud, assets, flat ? null : camera);
        string file = flat ? FlatFile : HudFile;
        RenderPreview Preview(RenderInput value) => new(graph, renderer, plugins, view, new Dictionary<string, RenderInput> { [file] = value });

        tests.Case("device must match", () => ViewConflict("render_device_mode", () =>
            new RenderPreview(new RuntimeBuildGraph(analysis, flat ? "hud" : "flat"), renderer, plugins, view,
                new Dictionary<string, RenderInput> { [flat ? HudFile : FlatFile] = input })));
        if (flat)
        {
            tests.Case("reject 3D input", () => ViewConflict("flat2d_extra_input", () =>
                graph.Prepare(Preview(input with { Camera = camera }).Bind(target), editor, scripts).Dispose()));
            tests.Case("check secondary scenes", () => ViewConflict("flat2d_scene_dependency", () =>
            {
                var mixed = new RuntimeBuildGraph(analysis, "mixed");
                var preview = new RenderPreview(mixed, renderer, plugins, view,
                    new Dictionary<string, RenderInput> { [FlatFile] = input, [HudFile] = input });
                mixed.Prepare(preview.Bind(target), editor, scripts).Dispose();
            }));
        }
        else
        {
            tests.Case("missing camera", () => ViewConflict("render_geometry_camera_required", () =>
                graph.Prepare(Preview(input with { Camera = null }).Bind(target), editor, scripts).Dispose()));
            tests.Case("missing assets", () => ViewConflict("render_assets_required", () =>
                graph.Prepare(Preview(input with { Assets = null }).Bind(target), editor, scripts).Dispose()));
            tests.Case("unused kernel", () => ViewConflict("render_pose_kernel", () =>
                graph.Prepare(Preview(input with { PoseKernelSha256 = new('0', 64) }).Bind(target), editor, scripts).Dispose()));
        }

        tests.Case("native startup, image and shutdown", () =>
        {
            var preview = Preview(input);
            using var host = PhysicsPreview.Prepare(graph, preview.Bind(target), editor, scripts, plugins);
            var session = host.Session;
            var plan = preview.Requirements.Single();
            Check(plan.Text == flat && plan.Pbr != flat && !plan.Jolt && !plan.Environment && !plan.Skinning &&
                !plan.PostProcessing && (plan.Assets is null) == flat && plan.Shaders.Length == (flat ? 1 : 3),
                "Cold view requirements");
            Check(!preview.Inspect().UiReady, "No GPU startup during Prepare");
            session.Start();
            session.AdvanceFixedStep();
            preview.Submit(1, view);
            var status = preview.Inspect();
            Check(status.UiFrames == 1 && status.TextLoaded == flat && !status.PoseLoaded &&
                status.SceneReady != flat && host.Inspect().Service is null, "L1 activation");
            Check(flat ? status.Outcome == SceneSubmissionOutcome.None && status.Costs == default :
                status.Outcome == SceneSubmissionOutcome.Submitted && status.Costs is { GeometryDraws: 1, ShadowDraws: 2, GpuSubmitted: true },
                "Submitted geometry and shadow costs");

            using var process = Process.GetCurrentProcess();
            var modules = process.Modules.Cast<ProcessModule>().Select(m => m.ModuleName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Check(plan.NativeFiles.All(modules.Contains) && !modules.Contains("NcmaAnimationKernel.dll") &&
                !modules.Contains("NcmaPhysics.dll") && modules.Contains("NcmaText.dll") == flat, "Actual native load set");
            byte[] pixels = new byte[256 * 256 * 4];
            renderer.Capture(pixels);
            renderer.Present();
            var ledger = renderer.CaptureResourceLedger();
            Check(ledger.PureUi == flat && !ledger.Failed && ledger.Domains.Any(d =>
                d.Domain == RendererResourceDomain.UiImagesLists && d.LiveResources > 0), "Active UI resources");
            Check(flat ? ledger.Domains.Where(d => d.Domain is not (RendererResourceDomain.UiImagesLists or RendererResourceDomain.UiTargets))
                    .All(d => d.LogicalBytes == 0 && d.LiveResources == 0) :
                ledger.Domains.Any(d => d.Domain == RendererResourceDomain.Meshes && d.LiveResources > 0),
                "Scene resources only on the 3D path");
            int Pixel(int x, int y, int c) => pixels[(y * 256 + x) * 4 + c];
            Check(Math.Abs(Pixel(20, 20, 0) - 51) <= 1 && Math.Abs(Pixel(20, 20, 1) - 102) <= 1 &&
                Math.Abs(Pixel(20, 20, 2) - 204) <= 1, "UI visible over output");
            if (flat) Check(Enumerable.Range(40, 40).Sum(y => Enumerable.Range(8, 240).Count(x => Pixel(x, y, 0) > 180)) > 50,
                "Font glyph pixels");
            host.Dispose();
            Check(session.State == RuntimeSessionState.Closed && !preview.Inspect().UiReady &&
                !preview.Inspect().SceneReady && renderer.UiStats.ResidentBytes == 0 &&
                renderer.Stats.ValidationErrors == 0 && renderer.Stats.ValidationWarnings == 0, "Orderly shutdown");
        });
        return tests.Finish();
    }
}
