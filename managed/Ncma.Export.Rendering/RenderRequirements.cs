using System.Collections.Immutable;
using Ncma.Assets;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Ui.Rendering;

namespace Ncma.Export.Rendering;

// Trusted, borrowed package inputs; no path lookup from plugin metadata.
public sealed record RenderInput(RuntimeUiPackage Ui, PreparedSceneAssetLease? Assets = null,
    Guid? Camera = null, string? PoseKernelSha256 = null, RuntimeShadowLibrary? Shadows = null,
    RuntimePostProcessLibrary? Post = null);

public readonly record struct ShaderRequirement(ShaderProfile Profile, bool Shadows, bool Skin);
public sealed record RenderRequirements(string File, RuntimeView View, string UiHash, bool Text,
    SceneAssetDependencyClosure? Assets, SceneShadowQuality? ShadowQuality, bool PostProcessing,
    bool Skinning, bool Jolt, ImmutableArray<ShaderRequirement> Shaders, ImmutableArray<string> NativeFiles)
{
    public bool Pbr => View == RuntimeView.Scene3DWithHud;
    public bool Environment => Shaders.Any(s => s.Profile == ShaderProfile.SceneEnvironment);

    internal static RenderRequirements Inspect(RuntimeBuildGraph graph, string file, RuntimeSceneImage image,
        RenderInput input, RuntimeShaderFileSet? files)
    {
        var snapshot = image.CopySnapshot();
        var ui = input.Ui;
        var project = graph.Resolution.Profile.ProjectId;
        if (ui.ProjectId != project || SceneUiState.Read(snapshot) is { } selection &&
            (!selection.Enabled || selection.DocumentId != ui.DocumentId ||
             selection.Generation != ui.Generation || selection.Hash != ui.Hash))
            throw new PluginConflict("render_ui_selection", [file]);
        SceneUiPresentation.Validate(ui);
        var native = ImmutableArray.CreateBuilder<string>();
        native.Add("NcmaPlatform.dll");
        native.Add("NcmaRenderer.dll");
        if (ui.HasFonts) native.Add("NcmaText.dll");
        native.AddRange(graph.Physics.NativeFiles);
        var flat = new ShaderRequirement(ShaderProfile.Flat2D, false, false);
        _ = files?.Get(flat.Profile, false, false);
        if (graph.Rendering.View == RuntimeView.Flat2D)
        {
            if (input.Assets is not null || input.Camera is not null || input.PoseKernelSha256 is not null ||
                input.Shadows is not null || input.Post is not null)
                throw new PluginConflict("flat2d_extra_input", [file]);
            return new(file, graph.Rendering.View, ui.Hash, ui.HasFonts, null, null, false, false,
                false, [flat], native.ToImmutable());
        }

        if (!ScenePostProcessPreflight.HasGeometry(snapshot) || input.Camera is not { } camera ||
            !snapshot.Objects.Any(o => o.Id == camera && o.Components.Any(c => c.TypeId == CameraData.TypeId)))
            throw new PluginConflict("render_geometry_camera_required", [file]);
        if (input.Assets is null) throw new PluginConflict("render_assets_required", [file]);
        var closure = SceneAssetPreparation.ResolveDependencies(snapshot, input.Assets);
        if (closure.ProjectId != project) throw new PluginConflict("render_asset_project", [file]);
        var profile = SceneEnvironmentState.Read(snapshot).Enabled ? ShaderProfile.SceneEnvironment : ShaderProfile.Scene3D;
        bool skin = snapshot.Objects.Any(o => o.Components.Any(c => c.TypeId == SkinnedMeshData.TypeId));
        if (skin != (input.PoseKernelSha256 is not null) ||
            input.PoseKernelSha256 is { } hash && (hash.Length != 64 || !hash.All(char.IsAsciiHexDigit)))
            throw new PluginConflict("render_pose_kernel", [file]);
        if (skin) native.Add("NcmaAnimationKernel.dll");

        SceneEnvironmentPreflight.RequireShaderClosure(files, snapshot);
        var quality = SceneShadowState.Read(snapshot)?.Quality ?? SceneShadowQuality.Medium;
        bool high = quality == SceneShadowQuality.High;
        if (high != (input.Shadows is not null) || high && files is null)
            throw new PluginConflict("render_shadow_library", [file]);
        _ = input.Shadows?.Get(profile, skin);
        ScenePostProcessPreflight.ValidateValues(snapshot, PostProcessModules.Official());
        bool post = ScenePostProcessState.Read(snapshot).Enabled;
        if (post != (input.Post is not null) || post && files is null)
            throw new PluginConflict("render_post_library", [file]);
        if (input.Post is not null) ScenePostProcessPreflight.ValidateFiles(snapshot, input.Post);

        // The existing 3D shader contract retains both variants even with shadows Off.
        // This is NOT a count of passes submitted to the GPU.
        return new(file, graph.Rendering.View, ui.Hash, ui.HasFonts, closure, quality, post, skin,
            graph.Physics.Jolt, [flat, new(profile, false, skin), new(profile, true, skin)], native.ToImmutable());
    }
}
