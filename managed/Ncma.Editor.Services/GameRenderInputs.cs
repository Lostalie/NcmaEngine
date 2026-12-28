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
    internal void Observe(RuntimeSceneSnapshot snapshot)
    {
        CharacterComponents.RequireComposition(snapshot);
        bool entry = plan.Profile.Scenes.Value[scene++] == plan.Profile.StartupScene.Value;
        if (!plan.Physics.Jolt && CharacterComponents.HasPhysics(snapshot))
            throw new InvalidDataException("export_scene_needs_jolt");
        if (plan.Render.View == RuntimeView.Flat2D)
        {
            if (SceneUiState.Read(snapshot)?.Package == null ||
                SceneAssetPreparation.References(snapshot).Length != 0 ||
                snapshot.Objects.SelectMany(o => o.Components).Any(c =>
                    c.TypeId.StartsWith("ncma.render.", StringComparison.Ordinal) ||
                    c.TypeId.StartsWith("ncma.animation.", StringComparison.Ordinal) ||
                    c.TypeId == "ncma.action.definition"))
                throw new InvalidDataException("export_flat_scene");
            return;
        }

        if (!ScenePostProcessPreflight.HasGeometry(snapshot)) throw new InvalidDataException("export_geometry_required");
        var cameras = snapshot.Objects.Where(o => o.Components.Any(c => c.TypeId == CameraData.TypeId)).ToArray();
        if (cameras.Length != 1) throw new InvalidDataException("export_camera_selection");
        if (entry) camera = cameras[0].Id;
        bool skinned = snapshot.Objects.Any(o => o.Components.Any(c => c.TypeId == SkinnedMeshData.TypeId));
        skin |= skinned;
        shadows |= SceneShadowState.Read(snapshot)?.Quality == SceneShadowQuality.High;
        post |= ScenePostProcessPreflight.HasSettings(snapshot);
        ScenePostProcessPreflight.ValidateValues(snapshot, PostProcessModules.Official());
        shaders.Add((SceneAssetPreparation.HasEnabledEnvironment(snapshot) ? "SceneEnvironment" : "Scene3D", skinned));
    }

    internal GameContent Write(CookFiles output, GameKit kit, CookResult cooked, ExportScriptModel model,
        Dictionary<string, byte[]> inputs)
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
            fonts |= ui.HasFonts;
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
        if (plan.Physics.Enabled) Copy("plugins/NcmaPhysics.dll");
        foreach (string key in kit.Files.Keys.Where(k => k.StartsWith("licenses/", StringComparison.Ordinal)))
            if (plan.Physics.Enabled || !(key.StartsWith("licenses/box2d-", StringComparison.Ordinal) ||
                key.StartsWith("licenses/JoltPhysics-", StringComparison.Ordinal))) Copy(key);
        foreach (var library in ExportLibraries.Selected(plan.Closure))
            output.Put($"licenses/notice-{library.Plugin}.txt", inputs[library.License]);

        string? icon = p.Icon == null ? null : cooked.Resources.Single(r => r.Kind == "Icon" &&
            r.Sha256 == CookGraph.Hash(inputs[p.Icon])).File;
        var brand = p.Brand.Value;
        var v = brand.Version;
        string version = FormattableString.Invariant($"{v.Major}.{v.Minor}.{v.Patch}");
        var window = p.Window.Value;
        return new(1, new(p.ProjectId, p.ProfileId, plan.Hash, brand.DisplayName, version, p.DataSlot,
            p.Purpose.ToString(), p.RuntimeMode.Value),
            new(window.Width, window.Height, window.Fullscreen, p.Quality.Value, plan.Render.View.ToString(),
                camera, icon, p.Quality.Value == "Low" ? 30 : 60),
            cooked.Entry, [.. cooked.Scenes], [.. cooked.Resources], cooked.PackageIndexHash, selected,
            shadowIndex, postIndex, plan.Physics.Box2D, plan.Physics.Jolt,
            [.. plan.Modules.Select(m => m.Key).Order(StringComparer.Ordinal)], model.Names);
    }
}
