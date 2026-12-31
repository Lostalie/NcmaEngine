using System.Diagnostics;
using Ncma.Animation;
using Ncma.Gameplay;
using Ncma.Interop;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Runtime;
using Ncma.Scene.Rendering;
using Ncma.Ui.Rendering;

namespace Ncma.Player.App;

public readonly record struct PlayerGraphicsReview(Guid Token,PlayStatus Play,ulong SceneRevision,
    Guid Assets,ulong RendererGeneration,ulong Frame,bool AbandonActiveFrame);
public sealed record PlayerGraphicsRecoveryRequest(PlayerGraphicsReview Review,bool Retry,RenderWindowFault? Failure,NativeFailureDiagnostic? NativeDiagnostic=null)
{
    public string? RetryStage { get; init; }
    public string Message=>(RetryStage switch
        {
            "retire" => "旧设备仍有借用。请先释放借用，再确认是否重试关闭。\n",
            "prepare" => "新设备上的画面准备失败。可以再确认一次重建，失败后退出。\n",
            _ => ""
        }) + $"图形呈现失败。当前游戏状态 {Review.Play.State}，已提交 tick {Review.Play.Tick}。\n"+
        (NativeDiagnostic is {} d?$"首个图形故障发生在操作 {d.Operation}，{d.NativeDomain} {(d.NativeCode is int code?$"0x{unchecked((uint)code):X8}":"无")}，观察帧 {d.Frame}。\n":"")+
        "是否丢弃未完成图形帧并重建 GPU？保留当前游戏状态，不重启脚本。\n选择“否”将退出，不会自动保存。";
}

// Host-local exact approval, not a World command, Agent grant or serializable recovery script.
internal sealed partial class PlayerPresentation
{
    private readonly int _graphicsThread=Environment.CurrentManagedThreadId;
    private bool _graphicsBusy,_graphicsRejected,_graphicsFailed,_terminalClose;
    private PlayerGraphicsReview? _graphicsReview;
    private long _graphicsReviewTime;
    private RuntimeShaderFileSet? _shaderFiles;
    private RuntimePostProcessLibrary? _postLibrary;
    private PostProcessModules? _postModules;
    private RuntimeShadowLibrary? _shadowLibrary;
    private RenderWindowFault? _firstGraphicsFailure;
    private NativeFailureDiagnostic? _firstNativeFailure;
    private ulong _retiredSubmitted, _retiredPresented, _retiredAbandoned, _retiredErrors, _retiredWarnings;
    internal ulong TotalPresentedFrames => checked(_retiredPresented + Stats.Presents);
    internal GraphicsFrameTotals? FrameTotals()
    {
        if (_renderer == null && _retiredSubmitted == 0) return null;
        var stats = _renderer?.Stats ?? default;
        var state = _renderer?.ReadFrameState() ?? default;
        return new(checked(_retiredSubmitted + stats.SubmittedFrames), checked(_retiredPresented + stats.Presents),
            checked(_retiredAbandoned + state.AbandonedFrames), state.Active);
    }
    internal ulong TotalValidationErrors=>checked(_retiredErrors+Stats.ValidationErrors);
    internal ulong TotalValidationWarnings=>checked(_retiredWarnings+Stats.ValidationWarnings);
    internal bool MayReviewPreparationFailure => GraphicsStage == "preparation" &&
        !_graphicsRejected && !_terminalClose && !_disposed && _renderer != null;
    internal RenderWindowFault? FirstGraphicsFailure=>_firstGraphicsFailure;
    internal NativeFailureDiagnostic? FirstNativeFailure=>_firstNativeFailure;
    private void RememberNativeFailure(Exception? error=null)
    {
        if(_firstNativeFailure is not null)return;
        for(int depth=0;error is not null&&depth<8;depth++,error=error.InnerException)
            if(error is PluginException{NativeDiagnostic:{} diagnostic}){_firstNativeFailure=diagnostic;return;}
        try{_firstNativeFailure=_renderer?.ReadFirstFailure();}catch{ /* Original failure stays authoritative. */ }
    }
    private void VerifyGraphicsAccess()
    {
        if(Environment.CurrentManagedThreadId!=_graphicsThread)throw new InvalidOperationException("Player graphics require owner thread.");
        if(_graphicsBusy){_graphicsRejected=true;throw new InvalidOperationException("Player graphics recovery cannot be reentered.");}
    }
    private void RequireGraphicsReady()
    {
        VerifyGraphicsAccess();ObjectDisposedException.ThrowIf(_disposed,this);
        if(_terminalClose||_graphicsFailed)throw new InvalidOperationException("Player graphics require explicit recovery or shutdown.");
    }
    private PlayerGraphicsReview GraphicsStamp(Guid token,bool abandon)
    {
        var play=_view.BoundPlay??throw new InvalidOperationException("No bound Player session.");
        if(play.State is not (PlayState.Running or PlayState.Paused)||_view.Assets is null)throw new InvalidOperationException("Only healthy bound gameplay permits graphics recovery.");
        var frame=_renderer?.ReadFrameState()??default;
        return new(token,play.Status,play.Scene.Revision,_view.Assets.Assets.Identity,frame.Generation,frame.Frame,abandon);
    }
    internal PlayerGraphicsReview ReviewGraphicsRecovery(bool abandonActiveFrame=false)
    {
        VerifyGraphicsAccess();ObjectDisposedException.ThrowIf(_disposed,this);
        RememberNativeFailure();
        if(_terminalClose)throw new InvalidOperationException("Terminal Player shutdown cannot resume graphics.");
        var frame=_renderer?.ReadFrameState()??default;
        if(frame.Active&&!abandonActiveFrame)throw new InvalidOperationException("Incomplete frame requires explicit abandonment approval.");
        var review=GraphicsStamp(Guid.NewGuid(),abandonActiveFrame);_graphicsReview=review;_graphicsReviewTime=Stopwatch.GetTimestamp();return review;
    }
    internal void RebuildGraphics(PlayerGraphicsReview review)
    {
        VerifyGraphicsAccess();ObjectDisposedException.ThrowIf(_disposed,this);
        if(_terminalClose||_graphicsReview!=review||Stopwatch.GetElapsedTime(_graphicsReviewTime)>TimeSpan.FromSeconds(60)||GraphicsStamp(review.Token,review.AbandonActiveFrame)!=review)
            throw new InvalidOperationException("Stale or unapproved Player graphics recovery.");
        _graphicsReview=null;_graphicsBusy=true;_graphicsRejected=false;_graphicsFailed=true;
        GraphicsStage = "retirement";
        var play=_view.BoundPlay!;
        try {
            ObserveResourceMemory(RendererMemoryCheckpoint.BeforeGraphicsRetirement);
            _view.UiInput?.Cancel();play.CancelPresentationInput();_focused=false;Array.Clear(_held);Array.Clear(_pressed);Array.Clear(_released);
            _windowSurface?.BeginShutdown();
            if(_renderer is {} old){var frame=old.ReadFrameState();if(frame.Active&&!frame.Failed){
                if(!review.AbandonActiveFrame)throw new InvalidOperationException("Unapproved incomplete frame.");
                old.AbandonFrameForShutdown(frame.Frame);
            }}
            RememberNativeFailure();
            if(_view.RetainedAnimation is null&&_view.Scene is {PreparationPhase:ScenePreparationPhase.Ready})_view.RetainedAnimation=_view.Scene.RetainAnimationForRecovery();
            _view.Scene?.Dispose();_view.Scene=null;
            _view.EnvironmentPreflight?.Dispose();_view.EnvironmentPreflight=null;_view.PipelineStartup?.Dispose();_view.PipelineStartup=null;
            _view.Ui?.RetireGraphics();_view.Cache?.Dispose();_view.Cache=null;
            _postRuntime?.Dispose();_postRuntime=null;_highShadows=null;
            _pipeline?.Dispose();_pipeline=null;
            if (_renderer is { } retiring)
            {
                var stats = retiring.Stats;
                var state = retiring.ReadFrameState();
                ObserveResourceMemory(RendererMemoryCheckpoint.BeforeRendererClose);
                retiring.Dispose();
                _retiredSubmitted = checked(_retiredSubmitted + stats.SubmittedFrames);
                _retiredPresented = checked(_retiredPresented + stats.Presents);
                _retiredAbandoned = checked(_retiredAbandoned + state.AbandonedFrames);
                _retiredErrors = checked(_retiredErrors + stats.ValidationErrors);
                _retiredWarnings = checked(_retiredWarnings + stats.ValidationWarnings);
                _windowSurface?.CompleteShutdown();
                _renderer = null;
            }
            using(var scope=play.BeginPresentationRecovery()){
                if (backend == GraphicsBackend.OpenGL)
                {
                    // GLFW owns the GL context. A reset cannot be repaired by reloading entry points.
                    var previous = _window!.State;
                    if (previous.CloseRequested != 0) throw new OperationCanceledException("window_closed");
                    PlayerWindowSize size = previous is { Width: >0, Height: >0 }
                        ? new(previous.Width, previous.Height) : windowSize ?? PlayerWindowSize.Default;
                    _window.Dispose();
                    _window = null;
                    _input.WindowRecreated();
                    CreateWindow(size);
                }
                _state = _window!.State;
                if (_state.CloseRequested != 0 || !RendererWindowSurface.CanPresent(_state))
                    throw new InvalidOperationException("graphics_recovery_surface_unavailable");
                blockFirstInput = true;
                inputView = null;
                uint width=_state.FramebufferWidth, height=_state.FramebufferHeight;
                _renderer=CreateRenderer(width,height);_windowSurface=new(_renderer);
                bool Approved()=>!_disposed&&!_terminalClose&&!_graphicsRejected;
                _shaderFiles?.InstallSelection(_renderer,Approved);
                if(_shadowLibrary is not null)_highShadows=_shadowLibrary.Prepare(_renderer,_shaderFiles!,Approved);
                if(_postLibrary is not null)_postRuntime=new(_renderer,_shaderFiles!,_postLibrary,_postModules??PostProcessModules.Official(),Approved);
                GraphicsStage = "preparation";
                if (_view.Ui != null)
                    _view.Ui.Prepare(_view.UiPackage!, _renderer, plugins, InterfaceView(_state), interactive:_view.UiActions != null);
                if (!flat)
                {
                _pipeline=new(_renderer);_view.Cache=new(_renderer);
                var snapshot=play.Scene.CaptureSnapshot();
                _view.PipelineStartup=new(_renderer);_view.PipelineStartup.PreparePost(play.Scene.World,snapshot,_postRuntime);
                _view.PipelineStartup.Prepare(play.Scene.World,snapshot,pipelineFactory,_postRuntime,Approved,_highShadows);
                _view.EnvironmentPreflight=new(_renderer,_view.Cache);_view.EnvironmentPreflight.Prepare(play.Scene.World,_view.Assets!,snapshot,Approved);
                _view.Scene=new(_renderer,_view.Cache,play.Scene.World);
                _view.Scene.Prepare(_view.Assets!,snapshot,pipelineFactory:ScenePipelineStartup.Bind(_renderer,play.Scene.World,pipelineFactory,Approved),
                    poseKernel:_view.PoseKernel,play:play,interpolateTransforms:Ncma.Characters.CharacterComponents.HasPhysics(snapshot),
                    rootMotion:_view.RootMotion,animators:_view.Animators,environmentPreparationAllowed:Approved,postProcessing:_postRuntime,
                    highShadows:_highShadows,retainedAnimation:_view.RetainedAnimation,deferPlayObserver:true);
                _view.EnvironmentPreflight.Dispose();_view.EnvironmentPreflight=null;_view.PipelineStartup.Dispose();_view.PipelineStartup=null;
                }
                GraphicsStage = "validation";
                scope.Validate();
            }
            if(_graphicsRejected||!ReferenceEquals(play,_view.BoundPlay)||play.Status!=review.Play||play.Scene.Revision!=review.SceneRevision||_view.Assets!.Assets.Identity!=review.Assets)
                throw new InvalidOperationException("Player recovery state changed during preparation.");
            _view.Scene?.CompleteDeferredAnimationBinding();_view.UiInput?.Observe();_graphicsFailed=false;
            GraphicsStage = "ready";
            Recoveries++;
            ObserveResourceMemory(RendererMemoryCheckpoint.AfterGraphicsRebuild);
        }catch(Exception error){RememberNativeFailure(error);throw;}finally{_graphicsBusy=false;}
    }
}
