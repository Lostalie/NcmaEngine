using Ncma.Animation.Native;
using Ncma.Gameplay;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene.Rendering;

namespace Ncma.Export.Rendering;

// Never constructed on the flat path. Store each owner before the next fallible operation;
// a failed close retains the remaining dependencies for RuntimePluginSession.RetryClose.
internal sealed class SceneLayer(RendererSession renderer, PlaySession play) : IDisposable
{
    private PreparedSceneAssetLease? assets;
    private PoseKernel? pose;
    private PostProcessRuntime? post;
    private RenderResourceCache? cache;
    private RenderPipelineService? clear;
    private ScenePipelineStartup? startup;
    private SceneEnvironmentPreflight? environment;
    private SceneAnimatorRuntime? animators;
    private SceneRenderSession? scene;
    private SceneComponentReader<RenderConfiguration>? configuration;
    private Guid camera;
    private bool closing;
    private bool Allowed() => !closing;

    internal bool Ready { get; private set; }
    internal bool PoseLoaded => pose is not null;
    internal SceneRenderCosts Costs => scene?.Costs ?? default;
    internal SceneSubmissionOutcome Outcome => scene?.SubmissionOutcome ?? SceneSubmissionOutcome.None;

    internal void Prepare(RenderInput input, string root, RuntimeShaderFileSet? files)
    {
        var world = play.Scene.World;
        var snapshot = play.Scene.CaptureSnapshot();
        assets = input.Assets!.AcquireLease();
        camera = input.Camera!.Value;
        configuration = new(world);
        clear = new(renderer);
        cache = new(renderer);
        var high = input.Shadows?.Prepare(renderer, files!, Allowed);
        if (input.Post is not null)
            post = new(renderer, files!, input.Post, PostProcessModules.Official(), Allowed);
        startup = new(renderer);
        startup.PreparePost(world, snapshot, post);
        startup.Prepare(world, snapshot, null, post, Allowed, high);
        environment = new(renderer, cache);
        environment.Prepare(world, assets, snapshot, Allowed);
        if (input.PoseKernelSha256 is { } hash)
            pose = new(Path.Combine(root, "NcmaAnimationKernel.dll"), hash, blendSupport: true, layerSupport: true);
        animators = SceneAnimatorRuntime.Compose(play, assets);
        scene = new(renderer, cache, world);
        scene.Prepare(assets, snapshot, pipelineFactory: ScenePipelineStartup.Bind(renderer, world, null, Allowed),
            poseKernel: pose, play: play, animators: animators, environmentPreparationAllowed: Allowed,
            postProcessing: post, highShadows: high);
        environment.Dispose();
        environment = null;
        Ready = true;
    }

    internal void Submit(ulong frame, uint width, uint height)
    {
        int count = configuration!.ReadSingle(play.Scene.World.Identity, out var config);
        if (count > 1) throw new InvalidOperationException("ambiguous_render_configuration");
        if (count == 0) config = RenderConfiguration.Default(play.SessionId);
        scene!.PrepareEnvironmentView(width, height, camera, exposure: config.Exposure, ambient: config.Ambient);
        if (scene.Submit(frame, width, height, camera, exposure: config.Exposure, ambient: config.Ambient)) return;
        clear!.Configure(RenderConfiguration.Default(play.SessionId) with { PipelineType = "ncma.clear.v1" }, width, height);
        clear.Submit(frame);
    }

    public void Dispose()
    {
        closing = true;
        Ready = false;
        scene?.Dispose();
        scene = null;
        animators?.Dispose();
        animators = null;
        pose?.Dispose();
        pose = null;
        environment?.Dispose();
        environment = null;
        startup?.Dispose();
        startup = null;
        post?.Dispose();
        post = null;
        cache?.Dispose();
        cache = null;
        clear?.Dispose();
        clear = null;
        assets?.Dispose();
        assets = null;
    }
}
