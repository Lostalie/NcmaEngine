using System.Collections.Immutable;
using Ncma.Application;
using Ncma.Assets;
using Ncma.Characters;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Ui.Rendering;

namespace Ncma.Export;

internal sealed class GameRenderInputs(ExportPlan plan, string product)
{
    private readonly HashSet<(string Profile, bool Skin)> shaders = [];
    private bool fonts, skin, shadows, post;
    private int scene;
    private Guid? camera;
    private readonly List<GameLevel> levels = [];
    private readonly List<Guid?> levelUis = [];

    // Reuse the same scene rules for the review and for the baked images.
    // Include the selected camera and UI UUIDs in the immutable approval digest.
    internal static ImmutableArray<ExportLevelView> Review(PluginAnalysis analysis, string profileId, string? entry,
        Dictionary<string,byte[]> inputs, List<string> issues)
    {
        var closure = analysis.Resolve(profileId);
        var rows = closure.Profile.Levels;
        if (rows.IsEmpty) return [];
        var physics = new RuntimePhysicsPlan(analysis.Project, closure);
        var render = new RuntimeRenderPlan(closure, physics);
        var result = ImmutableArray.CreateBuilder<ExportLevelView>(rows.Length);
        foreach (var row in rows)
        {
            var scene = analysis.Project.CaptureScene(row.Scene);
            try
            {
                var selected = SelectCamera(scene, render.View, physics.Jolt);
                result.Add(new(row.Id, selected, SceneUiState.Read(scene)?.Package?.DocumentId));
            }
            catch (Exception e) when (e is InvalidDataException or ArgumentException)
            {
                issues.Add($"关卡 {row.Id} [{row.Scene}] {e.Message}");
                result.Add(new(row.Id, null, null));
            }
        }
        var title = rows.FirstOrDefault(row => row.Scene == (entry ?? closure.Profile.StartupScene.Value));
        if (title != null)
        {
            foreach (var pair in inputs)
            {
                if (!pair.Key.EndsWith(".ncmaui", StringComparison.Ordinal)) continue;
                try
                {
                    var ui = Ncma.Ui.UiCodec.Decode(pair.Value);
                    var consumers = result.Where(item => item.UiDocument==ui.AssetId).Select(item => item.Id).ToArray();
                    if (consumers.Length==0 && !closure.Profile.DynamicAssets.Value.Contains(pair.Key)) continue;
                    try { Ncma.Application.Runtime.LevelUiRoutes.Validate(ui, rows.Select(r => r.Id), title.Id); }
                    catch (InvalidDataException e)
                    {
                        issues.Add($"关卡 {string.Join(", ",consumers)} [{pair.Key}] {e.Message}");
                    }
                }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or System.Text.Json.JsonException)
                {
                    issues.Add($"Ui:{pair.Key}:invalid_content");
                }
            }
        }
        return result.MoveToImmutable();
    }

    private void RecordLevel(RuntimeSceneSnapshot snapshot, Guid? sceneCamera)
    {
        if (plan.Profile.Levels.IsEmpty) return;
        var item = plan.Profile.Levels[scene - 1];
        foreach (var point in item.Checkpoints)
            if (!snapshot.Objects.Any(o => o.Id == point.ObjectId && o.Components.Any(c => c.TypeId == "ncma.transform")))
                throw new InvalidDataException("export_anchor_missing");
        var selection = plan.LevelViews[scene - 1];
        Guid? ui = SceneUiState.Read(snapshot)?.Package?.DocumentId;
        if (selection.Camera != sceneCamera || selection.UiDocument != ui)
            throw new InvalidDataException($"export_level_changed: {item.Id} [{item.Scene}]");
        levelUis.Add(ui);
        levels.Add(new(item.Id, sceneCamera, [.. item.Checkpoints.Select(p =>
            new GameAnchor(p.Id, p.ObjectId, [.. p.Aliases]))], [.. item.Aliases],
            snapshot.Objects.Any(o => o.Components.Any(c => c.TypeId == SkinnedMeshData.TypeId))));
    }
    private static Guid? SelectCamera(ISceneContent snapshot, RuntimeView mode, bool jolt)
    {
        if (!jolt && CharacterComponents.HasPhysics(snapshot))
            throw new InvalidDataException("export_scene_needs_jolt");
        if (mode == RuntimeView.Flat2D)
        {
            if (SceneUiState.Read(snapshot)?.Package == null ||
                SceneAssetPreparation.References(snapshot).Length != 0 ||
                snapshot.Objects.SelectMany(o => o.Components).Any(c =>
                    c.TypeId.StartsWith("ncma.render.", StringComparison.Ordinal) ||
                    c.TypeId.StartsWith("ncma.animation.", StringComparison.Ordinal) ||
                    c.TypeId == "ncma.action.definition"))
                throw new InvalidDataException("export_flat_scene");
            return null;
        }

        if (!ScenePostProcessPreflight.HasGeometry(snapshot)) throw new InvalidDataException("export_geometry_required");
        var cameras = snapshot.Objects.Where(o => o.Components.Any(c => c.TypeId == CameraData.TypeId)).ToArray();
        if (cameras.Length != 1) throw new InvalidDataException("export_camera_selection");
        return cameras[0].Id;
    }

    internal void Observe(RuntimeSceneSnapshot snapshot)
    {
        CharacterComponents.RequireComposition(snapshot);
        bool entry = plan.Profile.Scenes.Value[scene++] == plan.Profile.StartupScene.Value;
        var selected = SelectCamera(snapshot, plan.Render.View, plan.Physics.Jolt);
        if (entry) camera = selected;
        RecordLevel(snapshot, selected);
        if (selected == null) return;
        bool skinned = snapshot.Objects.Any(o => o.Components.Any(c => c.TypeId == SkinnedMeshData.TypeId));
        skin |= skinned;
        shadows |= SceneShadowState.Read(snapshot)?.Quality == SceneShadowQuality.High;
        post |= ScenePostProcessPreflight.HasSettings(snapshot);
        ScenePostProcessPreflight.ValidateValues(snapshot, PostProcessModules.Official());
        shaders.Add((SceneAssetPreparation.HasEnabledEnvironment(snapshot) ? "SceneEnvironment" : "Scene3D", skinned));
    }

    internal GameContent Write(CookFiles output, GameKit kit, CookResult cooked, ExportScriptModel model,
        Dictionary<string, byte[]> inputs, SolverSelection solvers)
    {
        var p = plan.Profile;
        foreach (var row in cooked.Resources.Where(r => r.Kind == "Ui"))
        {
            var asset = Guid.Parse(row.Key);
            // A UI package may also be a dynamic root. Selection is only inferred
            // when there is no distinct authoring generation.
            var selection = p.Scenes.Value.Select(file => SceneUiState.Read(SceneDocumentCodec.Decode(inputs[file]))?.Package)
                .FirstOrDefault(s => s?.DocumentId == asset) ?? new UiPackageReference(1, asset, 1, row.File, row.Sha256);
            using var ui = RuntimeUiPackage.Open(product, p.ProjectId, selection);
            SceneUiPresentation.Validate(ui, true);
            if (!p.Levels.IsEmpty)
                Ncma.Application.Runtime.LevelUiRoutes.Validate(ui.Capture(), levels.Select(l => l.Id),
                    levels[cooked.Entry].Id);
            fonts |= ui.HasFonts;
            for (int i = 0; i < levelUis.Count; i++)
                if (levelUis[i] == asset) levels[i] = levels[i] with { Fonts = ui.HasFonts };
        }

        void Copy(string key) => output.Put(key, kit.Files[key]);
        string Index(string path) => CookGraph.Hash(kit.Files[path]);
        var packages = ShaderPackageSelection.Decode(kit.Files["assets/shaders/defaults.json"]);
        // High PCF and the post library validate all precompiled variants at admission.
        var selected = packages with { Packages = [.. packages.Packages.Where(package =>
            package.Profile == "Flat2D" || shadows || post || shaders.Contains((package.Profile, package.Skinning)))] };
        foreach (var file in selected.Packages) Copy(file.Path);
        using var checkedShaders = RuntimeShaderFileSet.Load(product, selected);
        _ = checkedShaders.Get(ShaderProfile.Flat2D, false, false);
        foreach (var key in shaders)
        {
            var profile = Enum.Parse<ShaderProfile>(key.Profile);
            _ = checkedShaders.Get(profile, false, key.Skin);
            _ = checkedShaders.Get(profile, true, key.Skin);
        }
        ShadowLibraryReference? shadowIndex = null;
        PostProcessLibraryReference? postIndex = null;
        if (shadows)
        {
            foreach (string key in kit.Files.Keys.Where(k => k.StartsWith("assets/shadows/", StringComparison.Ordinal))) Copy(key);
            shadowIndex = new(1, Index(ShadowLibrarySelection.IndexPath));
            using var verified = RuntimeShadowLibrary.Load(product, shadowIndex.IndexHash);
        }
        if (post)
        {
            foreach (string key in kit.Files.Keys.Where(k => k.StartsWith("assets/postprocess/", StringComparison.Ordinal))) Copy(key);
            postIndex = new(1, Index(PostProcessLibrarySelection.IndexPath));
            using var verified = RuntimePostProcessLibrary.Load(product, postIndex.IndexHash);
        }
        Copy("plugins/glfw3.dll");
        Copy("plugins/NcmaRenderer.dll");
        Copy("plugins/NcmaPlatform.dll");
        if (fonts) Copy("plugins/NcmaText.dll");
        if (skin) Copy("plugins/NcmaAnimationKernel.dll");
        if (plan.Physics.Mask != solvers.Requested || plan.Physics.Enabled != (solvers.Source != null))
            throw new InvalidDataException("export_solver_plan");
        if (solvers.Source != null)
        {
            byte[] data = kit.Files[solvers.Source];
            if (CookGraph.Hash(data) != solvers.Sha256 || SolverPackagingRules.BinaryMarker(data) != solvers.Binary)
                throw new InvalidDataException("export_solver_identity");
            output.Put(SolverPackagingRules.Library, data);
        }
        foreach (string key in kit.Files.Keys.Where(k => k.StartsWith("licenses/", StringComparison.Ordinal)))
            if (key is not (SolverPackagingRules.BoxLicense or SolverPackagingRules.JoltLicense) ||
                solvers.Licenses.Contains(key, StringComparer.Ordinal)) Copy(key);
        foreach (var library in ExportLibraries.Selected(plan.Closure))
            output.Put($"licenses/notice-{library.Plugin}.txt", inputs[library.License]);

        string? icon = p.Icon == null ? null : cooked.Resources.Single(r => r.Kind == "Icon" &&
            r.Sha256 == CookGraph.Hash(inputs[p.Icon])).File;
        var brand = p.Brand.Value;
        var v = brand.Version;
        string version = FormattableString.Invariant($"{v.Major}.{v.Minor}.{v.Patch}");
        var window = p.Window.Value;
        return new(p.Levels.IsEmpty ? 1 : 2, new(p.ProjectId, p.ProfileId, plan.Hash, brand.DisplayName, version, p.DataSlot,
            p.Purpose.ToString(), p.RuntimeMode.Value),
            new(window.Width, window.Height, window.Fullscreen, p.Quality.Value, plan.Render.View.ToString(),
                camera, icon, p.Quality.Value == "Low" ? 30 : 60),
            cooked.Entry, [.. cooked.Scenes], [.. cooked.Resources], cooked.PackageIndexHash, selected,
            shadowIndex, postIndex, plan.Physics.Box2D, plan.Physics.Jolt,
            [.. plan.Modules.Select(m => m.Key).Order(StringComparer.Ordinal)], model.Names)
        {
            Levels = p.Levels.IsEmpty ? null : [.. levels],
            PhysicsLink = solvers.Proof == null ? null : new(solvers.Binary, solvers.Sha256!, solvers.Key)
        };
    }
}
