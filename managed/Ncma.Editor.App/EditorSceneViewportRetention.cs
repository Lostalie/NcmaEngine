using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene.Rendering;

namespace Ncma.Editor.App;

internal sealed unsafe partial class CandidatePresentation
{
    // Only the offscreen scene image is retained. GUI/HUD/input still use this frame.
    private readonly record struct ViewportSource(SceneRenderSession Scene, RendererSession Renderer,
        GpuViewTarget Target, uint Width, uint Height, Guid Document, ulong Revision, Guid Play,
        Guid Camera, CompiledRenderGraph? Plan, RenderConfiguration Configuration,
        EnvironmentLightingData Environment, PostProcessData Post, SceneShadowData? Shadows);
    private ViewportSource? _retainedViewport;
    private ulong _retainedViewportFrame;

    private void SubmitSceneViewport(Ncma.Application.FrameContext frame, SceneRenderSession? scene,
        uint width, uint height, uint x, uint y, Guid camera, SceneCameraView? browser)
    {
        bool submitted=scene?.Submit(frame.FrameId,width,height,camera,browser,_configuration.Exposure,
            _configuration.Ambient,target:_viewportTarget,origin:new(x,y))==true;
        ViewportSource? source=scene is not null&&_viewportTarget is not null
            ?new(scene,_renderer!,_viewportTarget,width,height,_editor!.Document.SessionId,
                _editor.Document.Revision,_editor.Play?.SessionId??Guid.Empty,camera,scene.Plan,
                _configuration,scene.PreparedEnvironment,scene.PreparedPostProcess,scene.PreparedShadowSelection):null;
        if(submitted) { _retainedViewport=source;_retainedViewportFrame=frame.FrameId;return; }
        if(source is {} current&&_retainedViewport==current&&
            scene!.SubmissionFrame==frame.FrameId&&scene.SubmissionOutcome==SceneSubmissionOutcome.Backpressure) {
            // Begin the normal GUI frame on the backbuffer, without touching its sampled scene target.
            _renderer!.SubmitResources(frame.FrameId,[],new(0,0,_state.FramebufferWidth,_state.FramebufferHeight),
                new(.015f,.02f,.03f,1),new(System.Numerics.Vector3.Zero,System.Numerics.Vector3.UnitY,System.Numerics.Vector4.One));
            _renderer.RetainTargetForFrame(current.Target,_retainedViewportFrame,frame.FrameId);
            return;
        }
        _retainedViewport=null; // No first image, mismatched owner, empty/invalid source, or new target.
        if(_viewportTarget is not null)_renderer!.SubmitResources(frame.FrameId,[],new(0,0,width,height),
            new(.015f,.02f,.03f,1),new(System.Numerics.Vector3.Zero,System.Numerics.Vector3.UnitY,System.Numerics.Vector4.One),_viewportTarget);
        else {_renderService!.Configure(ClearConfiguration(_configuration),width,height);_renderService.Submit(frame.FrameId,x,y);}
    }
}

