using Ncma.Gameplay;
using Ncma.Application.Runtime;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Application;
namespace Ncma.Player.App;

internal sealed partial class PlayerPresentation(string plugins, bool visible, Func<float,float,bool,RenderPipeline>? pipelineFactory = null, bool presentationCosts=false, Ncma.Application.LoopCostCapture? loopCosts=null,int? frameRateLimit=null,PresentationStageCapture? stages=null,PlayerWindowSize? windowSize=null,WindowMode windowMode=WindowMode.Windowed,RendererMemoryCapture? resourceMemory=null,string? gameName=null,string? gameIcon=null,bool flat=false) : IDisposable
{
    private readonly PluginLoader _loader = new();
    private PlatformWindow? _window;
    private PlatformPrecisionWait? _precisionWait;
    internal Ncma.Application.FramePacer? Pacer { get; private set; }
    private RendererSession? _renderer;
    internal bool? Dx11DebugLayerEnabled => _renderer?.Dx11DebugLayerEnabled;

    private RendererSession CreateRenderer(uint width, uint height)
    {
        // This is an export-time choice, not a retry after a failed device creation.
#if NCMA_SHIPPING && NCMA_DISTRIBUTABLE
        const bool validation = false;
#else
        const bool validation = true;
#endif
        return new(_loader.Modules.Single(m => m.Kind == ModuleKind.Renderer), _window!,
            width, height, validation: validation, pureUi: flat);
    }
    internal void ObserveResourceMemory(RendererMemoryCheckpoint checkpoint)=>resourceMemory?.Observe(checkpoint,_renderer);
    private RendererWindowSurface? _windowSurface;
    public RenderWindowStatus? SurfaceStatus=>_windowSurface?.Status;
    private RenderPipelineService? _pipeline;
    private RenderResourceCache? _cache;
    private Ncma.Rendering.Scene.SceneRenderSession? _scene;
    private Ncma.Rendering.Scene.SceneEnvironmentPreflight? _environmentPreflight;
    private Ncma.Rendering.Scene.PostProcessRuntime? _postRuntime;
    private Ncma.Rendering.Scene.ScenePipelineStartup? _pipelineStartup;
    private PreparedShadowLibrary? _highShadows;
    private Ncma.Scene.Rendering.PreparedSceneAssetLease? _assets;
    private Ncma.Animation.Native.PoseKernel? _poseKernel;
    private Ncma.Ui.Rendering.SceneUiPresentation? _ui;
    private SceneUiActions? _uiActions;
    private SceneUiInput? _uiInput;
    private readonly Ncma.Ui.Rendering.UiWindowInput _uiWindowInput = new();
    private Guid _camera;
    private Ncma.Runtime.World? _settingsWorld;
    private Ncma.Scene.Rendering.SceneComponentReader<RenderConfiguration>? _configurationReader;
    private Ncma.Scene.Rendering.SceneComponentReader<Ncma.Scene.Rendering.EnvironmentLightingData>? _environmentReader;
    private readonly WindowInputAccumulator _input = new();
    private WindowState _state;
    private readonly ulong[] _held = new ulong[8], _pressed = new ulong[8], _released = new ulong[8];
    private ulong _frame;
    private double _x, _y;
    private bool _focused, _disposed;
    public PlayerModule[] Modules => _loader.Modules.Concat(_ui?.Modules ?? []).Select(m => new PlayerModule(m.Id, m.AbiMajor, m.AbiMinor, m.Capabilities)).ToArray();
    public RendererStats Stats => _renderer!.Stats;
    private RendererSession? _costRenderer;
    private PresentationCostCapture? _costCapture;
    public PresentationCostReport? LastPresentationCosts => _costCapture?.Last;
    private PlayerOutputObservation? _output;
    internal PlayerOutputReport? CaptureOutput() { VerifyGraphicsAccess(); return _output?.Capture(); }
    public void Start(RuntimeShaderFileSet? shaderFiles = null, RuntimePostProcessLibrary? postLibrary = null, Ncma.Rendering.Scene.PostProcessModules? postModules = null,RuntimeShadowLibrary? shadowLibrary=null)
    {
        VerifyGraphicsAccess();_shaderFiles=shaderFiles;_postLibrary=postLibrary;_postModules=postModules;_shadowLibrary=shadowLibrary;
        var requested=windowSize ?? PlayerWindowSize.Default;requested.Validate();
        if(windowMode is not (WindowMode.Windowed or WindowMode.BorderlessPixels))throw new ArgumentOutOfRangeException(nameof(windowMode));
        _loader.Load(plugins, [
            new("ncma.platform", ModuleKind.Platform, "NcmaPlatform.dll", "NcmaPlatform.dll", 1, windowMode==WindowMode.BorderlessPixels?2u:frameRateLimit is null?0u:1u, []),
            new("ncma.renderer", ModuleKind.Renderer, "NcmaRenderer.dll", "NcmaRenderer.dll", 1, 2, ["ncma.platform"]) ]);
        if(frameRateLimit is int fps) {
            Ncma.Application.FramePacer.ValidateRate(fps);
            _precisionWait=new(_loader.Modules.Single(m=>m.Kind==ModuleKind.Platform));
            Pacer=new(fps,_precisionWait.WaitMicroseconds);
        }
        _window = new(_loader.Modules.Single(m => m.Kind == ModuleKind.Platform), gameName ?? "NcmaPlayer — DX11 scene", requested.Width, requested.Height, visible,windowMode);
        if (gameName is null || gameIcon is not null)
            _window.SetIcon(Path.Combine(AppContext.BaseDirectory, gameIcon ?? "NcmaEngine.ico"));
        _state = _window.State;
        var initial=new PlayerWindowSize(_state.FramebufferWidth,_state.FramebufferHeight);initial.Validate();
        _output=new(requested,initial,windowMode);
        _renderer = CreateRenderer(initial.Width, initial.Height);
        _windowSurface=new(_renderer);
        shaderFiles?.InstallSelection(_renderer,()=>!_disposed);
        if(shadowLibrary is not null)_highShadows=shadowLibrary.Prepare(_renderer,shaderFiles??throw new ArgumentException("High shadows require checked scene shader files."),()=>!_disposed);
        if(postLibrary is not null)_postRuntime=new(_renderer,shaderFiles??throw new ArgumentException("Checked scene shaders required."),postLibrary,postModules??Ncma.Rendering.Scene.PostProcessModules.Official(),()=>!_disposed);
        if (flat) return;
        _pipeline = new(_renderer);
        _cache = new(_renderer);
    }
    public void PrepareBeforeGameplay(Ncma.Scene.RuntimeSceneInstance document,Ncma.Scene.Rendering.PreparedSceneAssetLease assets,Ncma.Ui.Rendering.RuntimeUiPackage? uiPackage=null,SceneUiActions? uiActions=null)
    {
        VerifyGraphicsAccess();_uiPackage=uiPackage;
        if(_environmentPreflight is not null)throw new InvalidOperationException("Startup already prepared.");
        if (flat && uiPackage is null) throw new InvalidDataException("game_flat_ui_required");
        if (!flat)
        {
            _pipelineStartup??=new(_renderer!);
            _pipelineStartup.PreparePost(document.World,document.CaptureSnapshot(),_postRuntime);
            _pipelineStartup.Prepare(document.World,document.CaptureSnapshot(),pipelineFactory,_postRuntime,()=>!_disposed,_highShadows);
            _environmentPreflight=new(_renderer!,_cache!);
            _environmentPreflight.Prepare(document.World,assets,document.CaptureSnapshot(),()=>!_disposed);
        }
        if (uiPackage is not null) {
            uiActions?.Validate(uiPackage.Capture());
            var state=_window!.State;
            _ui = new(); _ui.Prepare(uiPackage, _renderer!, plugins, new(state.FramebufferWidth,state.FramebufferHeight,state.ScaleX,default), interactive:uiActions is not null); _uiActions=uiActions;
        }
    }
    public void BindScene(PlaySession play, Ncma.Scene.Rendering.PreparedSceneAssetLease assets, Guid? camera,Ncma.Animation.IRootMotionPresentation? rootMotion=null,Ncma.Scene.Rendering.SceneAnimatorRuntime? animators=null)
    {
        VerifyGraphicsAccess();_boundPlay=play;_rootMotion=rootMotion;_animators=animators;
        if (_scene is not null) throw new InvalidOperationException("Scene already bound.");
        if (flat)
        {
            _assets = assets;
            if (_uiActions != null) _uiInput = new(_ui!.Runtime, play, _uiActions);
            return;
        }
        var snapshot=play.Scene.CaptureSnapshot();
        if(snapshot.Objects.Any(o=>o.Components.Any(c=>c.TypeId==Ncma.Scene.Rendering.SkinnedMeshData.TypeId))) {
            string path=Path.Combine(plugins,"NcmaAnimationKernel.dll");
            _poseKernel=new(path,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))),blendSupport:true,layerSupport:true);
        }
        _scene = new(_renderer!, _cache!, play.Scene.World);_scene.Prepare(assets, snapshot,
            pipelineFactory:Ncma.Rendering.Scene.ScenePipelineStartup.Bind(_renderer!,play.Scene.World,pipelineFactory,()=>!_disposed),poseKernel:_poseKernel,play:play,
            interpolateTransforms:Ncma.Characters.CharacterComponents.HasPhysics(snapshot),rootMotion:rootMotion,animators:animators,
            environmentPreparationAllowed:()=>!_disposed,postProcessing:_postRuntime,highShadows:_highShadows); _camera = camera ?? Guid.Empty;_assets=assets;
        _environmentPreflight?.Dispose();_environmentPreflight=null;
        if (_ui is not null && _uiActions is not null) _uiInput = new(_ui.Runtime,play,_uiActions);
    }
    internal bool Unfocused => !_input.Focused;
    internal bool CannotPresent => !RendererWindowSurface.CanPresent(_state);
    internal bool Suspended => Unfocused || CannotPresent;
    internal bool PauseKey { get; private set; }
    internal bool MuteKey { get; private set; }
#if !NCMA_SHIPPING
    internal WindowState PollForVerification() { RequireGraphicsReady(); return _window!.Poll(); }
#endif
    public bool Pump(PlaySession play)
    {
        RequireGraphicsReady();
        _state = _window!.Poll(); if (_state.CloseRequested != 0) return false;
        ProcessInput(play, _state, _window.Events); return true;
    }
    // Same input boundary as Pump; internal access only for bounded actual-host regression probes.
    internal void ProcessInput(PlaySession play, WindowState state, ReadOnlySpan<InputEvent> events)
    {
        RequireGraphicsReady();
        _state=state; _input.Update(_state, events);
        bool suspended=!RendererWindowSurface.CanPresent(state);
        bool captureKeyboard=suspended,captureMouse=suspended;
        if (_uiInput is not null) {
            var previous=_ui!.Runtime.PreparedViewport;
            bool resized=previous.Width!=_state.FramebufferWidth||previous.Height!=_state.FramebufferHeight||previous.Scale!=_state.ScaleX;
            if (_state.Minimized!=0 || _state.FramebufferWidth==0 || _state.FramebufferHeight==0 || resized || !_uiInput.Observe()) {
                _uiInput.Cancel(); captureKeyboard=captureMouse=true;
            } else {
                var view=new Ncma.Ui.UiViewport(_state.FramebufferWidth,_state.FramebufferHeight,_state.ScaleX,default);
                _ui!.PrepareView(view);
                var capture=_uiWindowInput.Pump(_ui.Runtime,_state,events,System.Numerics.Vector2.Zero);
                captureKeyboard=capture.CaptureKeyboard;captureMouse=capture.CapturePointer;
                if(capture.Cancelled)_uiInput.Cancel();
                else {
                    // Dynamic text/layout must prepare successfully before its proposals reach simulation.
                    try { _ui.PrepareView(view); _uiInput.Submit(_uiWindowInput.Drain(_ui.Runtime)); }
                    catch { _uiInput.Cancel(); throw; }
                }
            }
        }
        // A paused UI cancels its route and captures all gameplay input. Keep
        // only host pause/mute edges available so the same key can resume.
        bool hostOnly = play.State == PlayState.Paused && !suspended && !_input.CancelInteraction;
        _input.CopyGameplayBits(captureKeyboard && !hostOnly, captureMouse, _held, _pressed, _released);
        PauseKey = (_pressed[1] & (1UL << ('P' - 64))) != 0;
        MuteKey = (_pressed[1] & (1UL << ('M' - 64))) != 0;
        if (hostOnly && captureKeyboard)
            _input.CopyGameplayBits(true, captureMouse, _held, _pressed, _released);
        bool focused=_input.Focused&&!captureMouse&&!suspended;
        double dx = _focused && focused ? _input.PointerX - _x : 0, dy = _focused && focused ? _input.PointerY - _y : 0;
        _x = _input.PointerX; _y = _input.PointerY; _focused = focused;
        play.SubmitInput(new(play.SessionId, _input.Sequence, _input.Focused&&!suspended, _held, _pressed, _released, dx, dy));
    }
    public void Present(PlaySession play,Action<byte[],uint,uint>? verificationCapture=null)
    {
        RequireGraphicsReady();
        stages?.Begin(checked(_frame+1),PresentationCall.Present,verificationCapture is not null);
        bool completed=false;
        PresentationCostCapture? costs=null;
        try{
            stages?.Phase(PresentationStage.Observer);
            if(presentationCosts&&_renderer is not null&&RendererWindowSurface.CanPresent(_state)){
                if(!ReferenceEquals(_costRenderer,_renderer)){_costCapture=new(_renderer);_costRenderer=_renderer;}
                costs=_costCapture;costs!.Begin(checked(_frame+1),verificationCapture is not null);
            }
            PresentCore(play,verificationCapture);stages?.Phase(PresentationStage.Observer);costs?.End();completed=true;
        }
        catch(Exception error){costs?.Abort();_windowSurface?.RecordFailure(error);_firstGraphicsFailure??=_windowSurface?.Status.Failure;RememberNativeFailure(error);_graphicsFailed=true;throw;}
        finally{stages?.End(completed);}
    }
    private void CaptureFrame(RendererSession renderer, Action<byte[], uint, uint>? capture)
    {
        if (capture == null) return;
        var pixels = new byte[checked((int)(_state.FramebufferWidth * _state.FramebufferHeight * 4))];
        renderer.Capture(pixels);
        capture(pixels, _state.FramebufferWidth, _state.FramebufferHeight);
    }
    private void PresentCore(PlaySession play,Action<byte[],uint,uint>? verificationCapture)
    {
        stages?.Phase(PresentationStage.Surface);
        var renderer=_renderer??throw new InvalidOperationException("Player presentation is not started.");
        if (!_windowSurface!.Prepare(_state)) { _window!.Wait(.01); return; }
        stages?.Phase(PresentationStage.ViewPreparation);
        if (flat)
        {
            _ui!.PrepareView(new(_state.FramebufferWidth, _state.FramebufferHeight, _state.ScaleX, default));
            _ui.Submit(++_frame, overlay: false);
            CaptureFrame(renderer, verificationCapture);
            renderer.Present();
            loopCosts?.PresentReturned();
            _output!.Presented(_state.FramebufferWidth, _state.FramebufferHeight);
            return;
        }
        var world = play.Scene.World;
        if (!ReferenceEquals(_settingsWorld, world)) {
            _configurationReader = new(world); _environmentReader = new(world); _settingsWorld = world;
        }
        int configurations = _configurationReader!.ReadSingle(world.Identity, out var selectedConfig);
        if (configurations > 1) throw new ArgumentException("ambiguous_render_configuration");
        var config = configurations == 1 ? selectedConfig : RenderConfiguration.Default(play.SessionId);
        ulong frame = ++_frame;
        var follow=Ncma.Characters.CharacterPlayRuntime.FollowView(play,_camera,_state.FramebufferWidth,_state.FramebufferHeight);
        int environments=_environmentReader!.ReadSingle(world.Identity,out var selectedEnvironment);
        if(environments>1)throw new ArgumentException("ambiguous_environment_configuration");
        var environment=environments==1?selectedEnvironment:Ncma.Scene.Rendering.EnvironmentLightingData.Off;
        try {
            _ui?.PrepareView(new(_state.FramebufferWidth,_state.FramebufferHeight,_state.ScaleX,default));
            if(_scene!.PreparedEnvironment!=environment)_scene.RefreshEnvironment(_assets!,()=>!_disposed);
            _scene.PrepareEnvironmentView(_state.FramebufferWidth,_state.FramebufferHeight,_camera,follow,config.Exposure,config.Ambient);
        } catch(Exception preparationFailure) {
            // Keep the installed scene intact for orderly disposal, but never present its stale
            // output as the requested settings. The runner records a fault and closes the host.
            try {
                stages?.Phase(PresentationStage.SceneSubmission);
                _pipeline!.Configure(RenderConfiguration.Default(play.SessionId) with {PipelineType="ncma.clear.v1"},_state.FramebufferWidth,_state.FramebufferHeight);
                _pipeline.Submit(frame);
                stages?.Phase(PresentationStage.DiagnosticCapture);
                CaptureFrame(renderer, verificationCapture);
                stages?.Phase(PresentationStage.NativePresent);
                renderer.Present();loopCosts?.PresentReturned();_output!.Presented(_state.FramebufferWidth,_state.FramebufferHeight);
            } catch(Exception clearFailure) {throw new AggregateException("Scene preparation and fail-closed clear failed.",preparationFailure,clearFailure);}
            throw;
        }
        stages?.Phase(PresentationStage.SceneSubmission);
        if (!_scene!.Submit(frame, _state.FramebufferWidth, _state.FramebufferHeight, _camera,follow, exposure: config.Exposure, ambient: config.Ambient)) {
            // Empty, culled or missing-camera views clear; never substitute a reference cube.
            _pipeline!.Configure(config with {PipelineType="ncma.clear.v1",ToneExposureOverride=0,FeatureExposure=0,ReplaceToneStage=false},_state.FramebufferWidth,_state.FramebufferHeight);
            _pipeline.Submit(frame);
        }
        stages?.Phase(PresentationStage.GuiGpu);_ui?.Submit(frame);
        stages?.Phase(PresentationStage.DiagnosticCapture);
        CaptureFrame(renderer, verificationCapture);
        stages?.Phase(PresentationStage.NativePresent);renderer.Present();loopCosts?.PresentReturned();_output!.Presented(_state.FramebufferWidth,_state.FramebufferHeight);
    }
    public void Dispose()
    {
        VerifyGraphicsAccess();_terminalClose=true;_graphicsReview=null;
        if (_disposed) return;
        _windowSurface?.BeginShutdown();
        // Stop at the first failed release: never unload dependencies while a live native lease remains.
        _uiInput?.Dispose(); _uiInput=null;
        _ui?.Dispose(); _ui = null;
        _scene?.Dispose(); _scene = null;_environmentPreflight?.Dispose();_environmentPreflight=null;
        _retainedAnimation?.Dispose();_retainedAnimation=null;
        _pipelineStartup?.Dispose();_pipelineStartup=null;_assets=null; _cache?.Dispose(); _cache = null;
        _postRuntime?.Dispose();_postRuntime=null;
        _poseKernel?.Dispose(); _poseKernel=null;
        _pipeline?.Dispose(); _pipeline = null; ObserveResourceMemory(RendererMemoryCheckpoint.BeforeRendererClose);_renderer?.Dispose(); _windowSurface?.CompleteShutdown(); _renderer = null;
        _precisionWait?.Dispose();_precisionWait=null;Pacer=null;
        _window?.Dispose(); _window = null; _loader.Dispose(); _disposed = true;
    }
    internal void AbandonFrameForShutdown()
    {
        VerifyGraphicsAccess();_terminalClose=true;_graphicsReview=null;
        ObjectDisposedException.ThrowIf(_disposed,this);
        var renderer=_renderer??throw new InvalidOperationException("No retained Player renderer.");
        var frame=renderer.ReadFrameState();
        if(!frame.Active||frame.Failed)throw new InvalidOperationException("No healthy active frame to abandon; use ordinary shutdown retry for a stopped renderer.");
        renderer.AbandonFrameForShutdown(frame.Frame);
        RememberNativeFailure();
    }
}
