using Ncma.Gameplay;
using Ncma.Application.Runtime;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Application;
using Ncma.Runtime;
namespace Ncma.Player.App;

internal sealed partial class PlayerPresentation(string plugins, bool visible, Func<float,float,bool,RenderPipeline>? pipelineFactory = null, bool presentationCosts=false, Ncma.Application.LoopCostCapture? loopCosts=null,int? frameRateLimit=null,PresentationStageCapture? stages=null,PlayerWindowSize? windowSize=null,WindowMode windowMode=WindowMode.Windowed,RendererMemoryCapture? resourceMemory=null,string? gameName=null,string? gameIcon=null,bool flat=false, GraphicsBackend backend=GraphicsBackend.Direct3D11,
    DeviceFeatures required=0, bool? enableValidation=null) : IDisposable
{
    private readonly PluginLoader _loader = new();
    private readonly Ncma.Ui.Rendering.UiTextResources textResources = new();
    private PlatformWindow? _window;
    private PlatformPrecisionWait? _precisionWait;
    internal Ncma.Application.FramePacer? Pacer { get; private set; }
    private RendererSession? _renderer;
    private ulong _devicePresents;
    internal bool? Dx11DebugLayerEnabled => backend==GraphicsBackend.Direct3D11 ? _renderer?.Dx11DebugLayerEnabled : null;
    internal RendererDevice? Identity { get; private set; }
    internal GraphicsBackend? Compiled { get; private set; }
    internal int Recoveries { get; private set; }
    internal string GraphicsStage { get; private set; } = "modules";
#if NCMA_SHIPPING && NCMA_DISTRIBUTABLE
    // The linked distributable host has no runtime switch for validation.
    private readonly bool Validation = enableValidation is null or false ? false : throw new InvalidOperationException("shipping_validation");
#else
    private readonly bool Validation = enableValidation ?? true;
#endif
    private RendererSession CreateRenderer(uint width, uint height)
    {
        GraphicsStage = "device";
        RendererSession renderer;
        try
        {
            renderer = new RendererSession(_loader.Modules.Single(m => m.Kind == ModuleKind.Renderer), _window!,
                width, height, validation: Validation, backend: backend.Wire(), pureUi: flat);
        }
        catch (PluginException e) when (e.Phase=="create_renderer" && e.Result==PluginResult.UnsupportedFeature)
        {
            GraphicsStage=GraphicsBackends.DeviceFailureStage(e.Message);
            throw;
        }
        try
        {
            _devicePresents = 0;
            Identity = renderer.Device;
            GraphicsStage = "capabilities";
            if (Identity == null && backend != GraphicsBackend.Direct3D11)
                throw new NotSupportedException("renderer_identity_required");
            Identity?.Require(required);
            GraphicsStage = "programs";
            return renderer;
        }
        catch { renderer.Dispose(); throw; }
    }

    private void CreateWindow(PlayerWindowSize requested)
    {
        GraphicsStage = "window";
        var context = backend == GraphicsBackend.OpenGL
            ? (Validation ? GraphicsContext.OpenGl46Debug : GraphicsContext.OpenGl46) : GraphicsContext.None;
        _window = new(_loader.Modules.Single(m => m.Kind == ModuleKind.Platform),
            gameName ?? $"NcmaPlayer — {backend.Key()} scene", requested.Width, requested.Height, visible, windowMode, context);
        if (gameName is null || gameIcon is not null)
            _window.SetIcon(Path.Combine(AppContext.BaseDirectory, gameIcon ?? "NcmaEngine.ico"));
        _state = _window.State;
    }
    internal void ObserveResourceMemory(RendererMemoryCheckpoint checkpoint)=>resourceMemory?.Observe(checkpoint,_renderer);
    private RendererWindowSurface? _windowSurface;
    public RenderWindowStatus? SurfaceStatus=>_windowSurface?.Status;
    private RenderPipelineService? _pipeline;
    private Ncma.Rendering.Scene.PostProcessRuntime? _postRuntime;
    private PreparedShadowLibrary? _highShadows;
    private readonly WindowInputAccumulator _input = new();
    private WindowState _state;
    private readonly ulong[] _held = new ulong[8], _pressed = new ulong[8], _released = new ulong[8];
    private ulong _frame;
    private double _x, _y;
    private bool _focused, _disposed;
    public PlayerModule[] Modules => _loader.Modules.Concat(_view.Ui?.Modules ?? []).Select(m => new PlayerModule(m.Id, m.AbiMajor, m.AbiMinor, m.Capabilities)).ToArray();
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
        if (shaderFiles == null ? backend != GraphicsBackend.Direct3D11 : shaderFiles.Backend != backend)
            throw new InvalidDataException("player_shader_backend");
        if (backend == GraphicsBackend.Vulkan && !File.Exists(Path.Combine(plugins, "vulkan-1.dll")))
        {
            GraphicsStage = "loader";
            throw new DllNotFoundException("vulkan-1.dll");
        }
        _loader.Load(plugins, [
            new("ncma.platform", ModuleKind.Platform, "NcmaPlatform.dll", "NcmaPlatform.dll", 1, backend==GraphicsBackend.OpenGL?5u:windowMode==WindowMode.BorderlessPixels?2u:frameRateLimit is null?0u:1u, []),
            new("ncma.renderer", ModuleKind.Renderer, "NcmaRenderer.dll", "NcmaRenderer.dll", 1, 2, ["ncma.platform"]) ]);
        GraphicsStage = "module_identity";
        Compiled = RendererSession.CompiledBackend(_loader.Modules.Single(m => m.Kind == ModuleKind.Renderer));
        if (Compiled != backend) throw new InvalidDataException("player_renderer_backend");
        if(frameRateLimit is int fps) {
            Ncma.Application.FramePacer.ValidateRate(fps);
            _precisionWait=new(_loader.Modules.Single(m=>m.Kind==ModuleKind.Platform));
            Pacer=new(fps,_precisionWait.WaitMicroseconds);
        }
        CreateWindow(requested);
        var initial=new PlayerWindowSize(_state.FramebufferWidth,_state.FramebufferHeight);initial.Validate();
        _output=new(requested,initial,windowMode);
        _renderer = CreateRenderer(initial.Width, initial.Height);
        _windowSurface=new(_renderer);
        shaderFiles?.InstallSelection(_renderer,()=>!_disposed);
        if(shadowLibrary is not null)_highShadows=shadowLibrary.Prepare(_renderer,shaderFiles??throw new ArgumentException("High shadows require checked scene shader files."),()=>!_disposed);
        if(postLibrary is not null)_postRuntime=new(_renderer,shaderFiles??throw new ArgumentException("Checked scene shaders required."),postLibrary,postModules??Ncma.Rendering.Scene.PostProcessModules.Official(),()=>!_disposed);
        GraphicsStage = "ready";
        if (flat) return;
        _pipeline = new(_renderer);
        _view.Cache = new(_renderer);
    }
    public void PrepareBeforeGameplay(Ncma.Scene.RuntimeSceneInstance document,Ncma.Scene.Rendering.PreparedSceneAssetLease assets,Ncma.Ui.Rendering.RuntimeUiPackage? uiPackage=null,SceneUiActions? uiActions=null)
    {
        VerifyGraphicsAccess();_view.UiPackage=uiPackage;
        if(_view.EnvironmentPreflight is not null)throw new InvalidOperationException("Startup already prepared.");
        if (flat && uiPackage is null) throw new InvalidDataException("game_flat_ui_required");
        if (!flat)
        {
            _view.PipelineStartup??=new(_renderer!);
            _view.PipelineStartup.PreparePost(document.World,document.CaptureSnapshot(),_postRuntime);
            _view.PipelineStartup.Prepare(document.World,document.CaptureSnapshot(),pipelineFactory,_postRuntime,()=>!_disposed,_highShadows);
            _view.EnvironmentPreflight=new(_renderer!,_view.Cache!);
            _view.EnvironmentPreflight.Prepare(document.World,assets,document.CaptureSnapshot(),()=>!_disposed);
        }
        if (uiPackage is not null) {
            uiActions?.Validate(uiPackage.Capture());
            var state=_window!.State;
            _view.Ui = new(textResources); _view.Ui.Prepare(uiPackage, _renderer!, plugins, new(state.FramebufferWidth,state.FramebufferHeight,state.ScaleX,default), interactive:uiActions is not null); _view.UiActions=uiActions;
        }
    }
    public void BindScene(PlaySession play, Ncma.Scene.Rendering.PreparedSceneAssetLease assets, Guid? camera,Ncma.Animation.IRootMotionPresentation? rootMotion=null,Ncma.Scene.Rendering.SceneAnimatorRuntime? animators=null)
    {
        VerifyGraphicsAccess();_view.BoundPlay=play;_view.RootMotion=rootMotion;_view.Animators=animators;
        if (_view.Scene is not null) throw new InvalidOperationException("Scene already bound.");
        if (play.Services is GameServices { Level: { } level } services && _view.Ui != null)
        {
            _view.Menu = new LevelMenu(services, level, _view.Ui.Runtime, _view.UiActions!);
            // Shape the actual menu, saved name and startup HUD while a candidate
            // can still fail without publishing its save or replacing the live view.
            _view.Ui.PrepareView(InterfaceView(_window!.State));
        }
        if (flat)
        {
            _view.Assets = assets;
            if (_view.UiActions != null) _view.UiInput = new(_view.Ui!.Runtime, play, _view.UiActions);
            return;
        }
        var snapshot=play.Scene.CaptureSnapshot();
        if(snapshot.Objects.Any(o=>o.Components.Any(c=>c.TypeId==Ncma.Scene.Rendering.SkinnedMeshData.TypeId))) {
            string path=Path.Combine(plugins,"NcmaAnimationKernel.dll");
            _view.PoseKernel=new(path,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(path))),blendSupport:true,layerSupport:true);
        }
        _view.Scene = new(_renderer!, _view.Cache!, play.Scene.World);_view.Scene.Prepare(assets, snapshot,
            pipelineFactory:Ncma.Rendering.Scene.ScenePipelineStartup.Bind(_renderer!,play.Scene.World,pipelineFactory,()=>!_disposed),poseKernel:_view.PoseKernel,play:play,
            interpolateTransforms:Ncma.Characters.CharacterComponents.HasPhysics(snapshot),rootMotion:rootMotion,animators:animators,
            environmentPreparationAllowed:()=>!_disposed,postProcessing:_postRuntime,highShadows:_highShadows); _view.Camera = camera ?? Guid.Empty;_view.Assets=assets;
        _view.EnvironmentPreflight?.Dispose();_view.EnvironmentPreflight=null;
        if (_view.Ui is not null && _view.UiActions is not null) _view.UiInput = new(_view.Ui.Runtime,play,_view.UiActions);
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
        if (play.Services is GameServices { Level: { } level })
        {
            ProcessLevelInput(play, level, state, events);
            return;
        }
        bool suspended=!RendererWindowSurface.CanPresent(state);
        bool captureKeyboard=suspended,captureMouse=suspended;
        if (_view.UiInput is not null) {
            var previous=_view.Ui!.Runtime.PreparedViewport;
            bool resized=previous.Width!=_state.FramebufferWidth||previous.Height!=_state.FramebufferHeight||previous.Scale!=_state.ScaleX;
            if (_state.Minimized!=0 || _state.FramebufferWidth==0 || _state.FramebufferHeight==0 || resized || !_view.UiInput.Observe()) {
                _view.UiInput.Cancel(); captureKeyboard=captureMouse=true;
            } else {
                var view=new Ncma.Ui.UiViewport(_state.FramebufferWidth,_state.FramebufferHeight,_state.ScaleX,default);
                _view.Ui!.PrepareView(view);
                var capture=_view.UiWindowInput.Pump(_view.Ui.Runtime,_state,events,System.Numerics.Vector2.Zero);
                captureKeyboard=capture.CaptureKeyboard;captureMouse=capture.CapturePointer;
                if(capture.Cancelled)_view.UiInput.Cancel();
                else {
                    // Dynamic text/layout must prepare successfully before its proposals reach simulation.
                    try { _view.Ui.PrepareView(view); _view.UiInput.Submit(_view.UiWindowInput.Drain(_view.Ui.Runtime)); }
                    catch { _view.UiInput.Cancel(); throw; }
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
            if (play.State is PlayState.Running or PlayState.Paused) _view.Menu?.Refresh();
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
    private void PresentWindow(RendererSession renderer)
    {
        renderer.Present();
        loopCosts?.PresentReturned();
        if (backend != GraphicsBackend.Direct3D11)
        {
            // A race with minimize or swapchain replacement can retire an image
            // without ever presenting it. Only successful presents count as output.
            ulong count = renderer.Stats.Presents;
            if (count == _devicePresents) return;
            _devicePresents = count;
        }
        _output!.Presented(_state.FramebufferWidth, _state.FramebufferHeight);
    }
    private void PresentCore(PlaySession play,Action<byte[],uint,uint>? verificationCapture)
    {
        stages?.Phase(PresentationStage.Surface);
        var renderer=_renderer??throw new InvalidOperationException("Player presentation is not started.");
        if (!_windowSurface!.Prepare(_state)) { _window!.Wait(.01); return; }
#if !NCMA_SHIPPING
        if (ProfileEnabled)
        {
            _view.Scene?.EnableDrawCapture();
            renderer.BeginFrameTiming(checked(_frame + 1));
        }
#endif
        stages?.Phase(PresentationStage.ViewPreparation);
        if (flat)
        {
            _view.Ui!.PrepareView(InterfaceView(_state));
            _view.Ui.Submit(++_frame, overlay: false);
            CaptureFrame(renderer, verificationCapture);
            PresentWindow(renderer);
            return;
        }
        var world = play.Scene.World;
        if (!ReferenceEquals(_view.SettingsWorld, world)) {
            _view.ConfigurationReader = new(world); _view.EnvironmentReader = new(world); _view.SettingsWorld = world;
        }
        int configurations = _view.ConfigurationReader!.ReadSingle(world.Identity, out var selectedConfig);
        if (configurations > 1) throw new ArgumentException("ambiguous_render_configuration");
        var config = configurations == 1 ? selectedConfig : RenderConfiguration.Default(play.SessionId);
        ulong frame = ++_frame;
        var follow=Ncma.Characters.CharacterPlayRuntime.FollowView(play,_view.Camera,_state.FramebufferWidth,_state.FramebufferHeight);
        int environments=_view.EnvironmentReader!.ReadSingle(world.Identity,out var selectedEnvironment);
        if(environments>1)throw new ArgumentException("ambiguous_environment_configuration");
        var environment=environments==1?selectedEnvironment:Ncma.Scene.Rendering.EnvironmentLightingData.Off;
        try {
            _view.Ui?.PrepareView(InterfaceView(_state));
            if(_view.Scene!.PreparedEnvironment!=environment)_view.Scene.RefreshEnvironment(_view.Assets!,()=>!_disposed);
            _view.Scene.PrepareEnvironmentView(_state.FramebufferWidth,_state.FramebufferHeight,_view.Camera,follow,config.Exposure,config.Ambient);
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
                PresentWindow(renderer);
            } catch(Exception clearFailure) {throw new AggregateException("Scene preparation and fail-closed clear failed.",preparationFailure,clearFailure);}
            throw;
        }
        stages?.Phase(PresentationStage.SceneSubmission);
        if (!_view.Scene!.Submit(frame, _state.FramebufferWidth, _state.FramebufferHeight, _view.Camera,follow, exposure: config.Exposure, ambient: config.Ambient)) {
            // Empty, culled or missing-camera views clear; never substitute a reference cube.
            _pipeline!.Configure(config with {PipelineType="ncma.clear.v1",ToneExposureOverride=0,FeatureExposure=0,ReplaceToneStage=false},_state.FramebufferWidth,_state.FramebufferHeight);
            _pipeline.Submit(frame);
        }
        stages?.Phase(PresentationStage.GuiGpu);_view.Ui?.Submit(frame);
        stages?.Phase(PresentationStage.DiagnosticCapture);
        CaptureFrame(renderer, verificationCapture);
        stages?.Phase(PresentationStage.NativePresent);PresentWindow(renderer);
    }
    public void Dispose()
    {
        VerifyGraphicsAccess();_terminalClose=true;_graphicsReview=null;
        if (_disposed) return;
        _windowSurface?.BeginShutdown();
        // Stop at the first failed release: never unload dependencies while a live native lease remains.
        _view.Dispose();
        textResources.Dispose();
        _postRuntime?.Dispose();_postRuntime=null;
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
