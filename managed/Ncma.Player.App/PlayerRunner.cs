using System.Diagnostics;
using System.Security.Cryptography;
using Ncma.Application;
using Ncma.Application.Runtime;
using Ncma.Gameplay;
using Ncma.Interop;
using Ncma.Physics;
using Ncma.Rendering;
using Ncma.Scene;
using Ncma.Runtime;
namespace Ncma.Player.App;

public sealed partial class PlayerRunner
{
    // Trusted local host only. No EditorEndpoint, hidden EditSession or Agent execution channel.
    public PlayerReport Run(PlayerOptions options, Func<bool>? cancelled = null, string? pluginRoot = null,
        bool visible = true, Action<PlaySession, ulong>? trustedInput = null, Ncma.Rendering.Scene.PostProcessModules? postModules = null,
        Func<float,float,bool,RenderPipeline>? pipelineFactory = null, SceneUiActions? uiActions = null,
        Func<PlayerGraphicsRecoveryRequest,bool>? confirmGraphicsRecovery=null)
        =>RunCore(options,cancelled,pluginRoot,visible,trustedInput,null,postModules,pipelineFactory,uiActions,confirmGraphicsRecovery);
    // Internal bounded diagnostic hook, not a production/Agent screenshot or execution capability.
    internal PlayerReport RunForVerification(PlayerOptions options,string pluginRoot,Action<byte[],uint,uint> capture,
        Action<PlaySession,ulong>? trustedInput=null,Ncma.Rendering.Scene.PostProcessModules? postModules=null,
        Func<float,float,bool,RenderPipeline>? pipelineFactory=null, SceneUiActions? uiActions=null,
        Func<PlayerGraphicsRecoveryRequest,bool>? confirmGraphicsRecovery=null)=>RunCore(options,null,pluginRoot,false,trustedInput,capture,postModules,pipelineFactory,uiActions,confirmGraphicsRecovery);
#if !NCMA_SHIPPING
    // Test-host-only replay of the just-built fixture. Never a shipping command,
    // script API, game option or externally selectable input source.
    internal delegate bool ReplayInput(PlaySession play, PlayerPresentation player, Ncma.Platform.WindowState state);
    private ReplayInput? _replay;
    internal ReplayEvidence? ReplayProfile { get; set; }
    internal string? ProfileFile { get; set; }
    internal bool PlainReplay { get; set; }
    internal bool? ValidateReplay { get; set; }
    internal bool VerifyEndurance { get; set; }
    private PerformanceRecorder? recorder;
    internal PlayerReport VerifyGame(GameLaunch game, ReplayInput input, Action<byte[], uint, uint> capture,
        Func<PlayerGraphicsRecoveryRequest,bool>? confirm = null)
    {
        if (_runActive || _replay is not null) throw new InvalidOperationException("game_probe_busy");
        _replay = input;
        try
        {
            var budget = game.Flow == null ? game.Options with { Ticks=155,MaxRuntimeSeconds=30 } :
                game.Options with { Ticks=1800,MaxRuntimeSeconds=150,MemoryCheckpoints=true,PresentationCosts=true };
            if (VerifyEndurance) budget = budget with { Ticks=null, MaxRuntimeSeconds=3720 };
            if (PlainReplay) budget = budget with { PresentationCosts=false, MemoryCheckpoints=false };
            if (ProfileFile != null) budget = budget with { ProfileOutput=ProfileFile, SimulationCosts=true,
                LoopCosts=true, MemoryCheckpoints=true, PresentationCosts=true };
            return RunCore(budget, null,
                Path.Combine(game.Source.Root, "plugins"), false, null, capture, confirmGraphicsRecovery: confirm, game: game);
        }
        finally { _replay = null; }
    }
#endif

    internal PlayerReport RunShipping(GameLaunch game, Func<PlayerGraphicsRecoveryRequest, bool>? confirm = null)
        => RunCore(game.Options, null, null, true, null, null, confirmGraphicsRecovery: confirm, game: game);
    private PlayerReport RunCore(PlayerOptions options,Func<bool>? cancelled,string? pluginRoot,bool visible,
        Action<PlaySession,ulong>? trustedInput,Action<byte[],uint,uint>? capture,Ncma.Rendering.Scene.PostProcessModules? postModules=null,
        Func<float,float,bool,RenderPipeline>? pipelineFactory=null, SceneUiActions? uiActions=null,Func<PlayerGraphicsRecoveryRequest,bool>? confirmGraphicsRecovery=null, GameLaunch? game=null)
    {
        ArgumentNullException.ThrowIfNull(options);BeginRun();
        try { return ExecuteCore(options,cancelled,pluginRoot,visible,trustedInput,capture,postModules,pipelineFactory,uiActions,confirmGraphicsRecovery,game); }
        finally
        {
            try
            {
#if !NCMA_SHIPPING
                recorder?.Dispose();
                recorder = null;
#endif
                if (_phase == PlayerRunnerPhase.Running) TryShutdown();
            }
            finally { _runActive=false; }
        }
    }
    private PlayerReport ExecuteCore(PlayerOptions options,Func<bool>? cancelled,string? pluginRoot,bool visible,
        Action<PlaySession,ulong>? trustedInput,Action<byte[],uint,uint>? capture,Ncma.Rendering.Scene.PostProcessModules? postModules,
        Func<float,float,bool,RenderPipeline>? pipelineFactory,SceneUiActions? uiActions,Func<PlayerGraphicsRecoveryRequest,bool>? confirmGraphicsRecovery, GameLaunch? game)
    {
        var clock=Stopwatch.StartNew();PlayerSource? project=null;PlayStatus? status=null;
        postModules??=Ncma.Rendering.Scene.PostProcessModules.Official();
        int exit = 0, count = 0; string reason = "completed", renderer = options.Headless ? "null" : "unknown";
        string? digest = null; string phase = "configuration"; var errors = new List<string>(); PlayerModule[] modules = [];
        string checkpoint = "startup";
        string? gameFailure = null, gameSite = null;
        bool? dx11DebugLayerEnabled = null;
        GraphicsBackend? requested = null;
        DeviceFeatures required = 0;
        string? graphicsFailure = null;
        PlayerGraphicsReport? graphics = null;
        bool? validation = null;
#if !NCMA_SHIPPING
        if (_replay != null) validation = ValidateReplay;
#endif
        PresentationCostReport? costs=null;
        Ncma.Characters.SceneSimulationCostReport? simulationCosts=null;
        LoopCostCapture? loopCosts=null;
        LoopCostStream? loopStream=null;
        LoopStreamReport? streamReport=null;
        PresentationStageCapture? stages=null;
        PlayerOutputReport? output=null;
        ProcessMemoryCapture? memory=null;
        RendererMemoryCapture? resourceMemory=null;
        ulong rendered = 0, validationErrors = 0, validationWarnings = 0; bool running = false;
        try
        {
            if (game is null) options.ValidateRun();
            PlayerReports.ValidateTarget(options.Report);
            if(options.MemoryCheckpoints) {memory=new();memory.Observe(MemoryCheckpoint.BeforeStartup);resourceMemory=new();resourceMemory.Observe(RendererMemoryCheckpoint.BeforeStartup,null);}
            if(options.LoopStream is not null)loopStream=LoopCostStream.Open(options.LoopStream,options.FrameRateLimit);
            if(options.LoopCosts)loopCosts=new(frameRateLimit:options.FrameRateLimit,stream:loopStream);
            if(options.PresentationStages)stages=new();
            FramePacer? pacer=null;
            var development = game is null
                ? ProjectContext.Load(options.Project ?? throw new ArgumentException("project_required")) : null;
            project = game?.Source ?? new PlayerSource(development!.Root, development.Configuration, development.GameplayAssemblyPath);
            renderer = game is null ? options.EffectiveRenderer(development!) : game.Content.Backend.PlayerKey();
            if (renderer != "null") requested = GraphicsBackends.FromPlayer(renderer);
            string plugins = Path.GetFullPath(pluginRoot ?? Path.Combine(AppContext.BaseDirectory, "plugins"));
            string deployment = AppContext.BaseDirectory;
            if (game == null && requested is GraphicsBackend.Vulkan or GraphicsBackend.OpenGL)
            {
                deployment = Path.Combine(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(plugins))!, "backends", requested.ToString()!);
                plugins = Path.Combine(deployment, "plugins");
                if (!File.Exists(Path.Combine(plugins, "NcmaRenderer.dll"))) graphicsFailure = "build";
            }
            if (graphicsFailure != null || !options.Headless && renderer == "null") { exit = 7; reason = "renderer_unimplemented"; }
            else
            {
                if (project.Configuration.Plugins.Length != 0) throw new NotSupportedException("project_plugin_overrides_unimplemented");
                var baked = game?.Baked ?? LoadRuntimeScene(development!);
                var startup = baked.Image.CopySnapshot();
                var assetPolicy = options.Headless ? Ncma.Scene.Rendering.SceneAssetPolicy.Simulation :
                    Ncma.Scene.Rendering.SceneAssetPolicy.PresentationAndSimulation;
                if (Ncma.Scene.Rendering.SceneUiState.Resolve(startup,project.Configuration.UiPackage) is { } uiSelection) {
                    phase = "dependencies";
                    checkpoint = "ui";
                    uiPackage = Ncma.Ui.Rendering.RuntimeUiPackage.Open(project.Root, project.Configuration.ProjectId, uiSelection);
                    if (game?.Content.Levels is { } levels && uiPackage.HasFonts != levels[game.Content.Entry].Fonts)
                        throw new InvalidDataException("game_ui_fonts");
                    if (game is not null) uiActions = GameLaunch.Actions(uiPackage.Capture());
                    Ncma.Ui.Rendering.SceneUiPresentation.Validate(uiPackage, uiActions is not null);
                    uiActions?.Validate(uiPackage.Capture());
                }
                Ncma.Rendering.Scene.ScenePostProcessPreflight.ValidateValues(startup,postModules);
                bool hasPhysics = Ncma.Characters.CharacterComponents.HasPhysics(startup);
                if(hasPhysics && !project.Configuration.PhysicsEnabled)throw new ArgumentException("physics_bindings_require_enabled_project");
                if (!options.Headless)
                {
                    phase = "dependencies";
#if !NCMA_SHIPPING
                    if (game == null && requested is GraphicsBackend.Vulkan or GraphicsBackend.OpenGL &&
                        File.Exists(Path.Combine(deployment, DeploymentManifest.FileName)))
                    {
                        checkpoint = "module_identity";
                        DeploymentManifest.Validate(deployment);
                    }
#endif
                    checkpoint = "shaders";
                    shaderFiles = RuntimeShaderFileSet.ForHost(deployment,project.Root,project.Configuration.ShaderPackages);
                    if (shaderFiles == null ? requested != GraphicsBackend.Direct3D11 : shaderFiles.Backend != requested)
                        throw new InvalidDataException("player_shader_backend");
                    if (project.Configuration.ShaderPackages is { } selection)
                        required = GameGraphicsLink.Requirements(selection);
                    if (uiPackage is not null && shaderFiles is not null) _ = shaderFiles.Get(ShaderProfile.Flat2D,false,false);
                    Ncma.Rendering.Scene.SceneEnvironmentPreflight.RequireShaderClosure(shaderFiles,startup);
                    if(game?.Content is { Levels: not null, Shadows: not null } ||
                       Ncma.Scene.Rendering.SceneShadowState.Read(startup)?.Quality==Ncma.Assets.SceneShadowQuality.High&&Ncma.Rendering.Scene.ScenePostProcessPreflight.HasGeometry(startup))
                        shadowLibrary=RuntimeShadowLibrary.ForHost(deployment,project.Root,project.Configuration.ShadowLibrary);
                    if(game?.Content is { Levels: not null, Post: not null } ||
                       Ncma.Rendering.Scene.ScenePostProcessPreflight.HasSettings(startup)&&Ncma.Rendering.Scene.ScenePostProcessPreflight.HasGeometry(startup)) {
                        postLibrary=RuntimePostProcessLibrary.ForHost(deployment,project.Root,project.Configuration.PostProcessLibrary);
                        if (Ncma.Rendering.Scene.ScenePostProcessPreflight.HasSettings(startup))
                            Ncma.Rendering.Scene.ScenePostProcessPreflight.ValidateFiles(startup,postLibrary);
                    }
                }
                phase = "dependencies";
                checkpoint = "assets";
                // Shipping always opens the cooked package index, even for empty scenes.
                // Only the development host can load a project asset database.
                if (game is not null) renderAssets = game.Prepare();
                else if (!options.Headless || Ncma.Scene.Rendering.SceneAssetPreparation.References(startup, assetPolicy).Length != 0)
                    renderAssets = Ncma.Scene.Rendering.SceneAssetPreparation.Prepare(project.Root,
                        project.Configuration.ProjectId, startup, true, project.Configuration.AssetPackage, assetPolicy);
                // Missing/corrupt resources are dependency failures even when a
                // camera is also missing. Preflight them before camera selection.
                checkpoint = "camera";
                bool requireCamera = !options.Headless && (game is not null
                    ? Ncma.Rendering.Scene.ScenePostProcessPreflight.HasGeometry(startup)
                    : Ncma.Scene.Rendering.SceneAssetPreparation.References(startup).Length != 0);
                if (requireCamera)
                {
                    phase = "configuration";
                    if (project.Configuration.SceneCamera is not { } camera ||
                        !startup.Objects.Any(o => o.Id == camera && o.Components.Any(c => c.TypeId == Ncma.Scene.Rendering.CameraData.TypeId)))
                        throw new ArgumentException("scene_camera_selection_required");
                }
                phase = "dependencies";
                checkpoint = "assets";
                var assetClosure = Ncma.Scene.Rendering.SceneAssetPreparation.ResolveDependencies(startup, renderAssets, assetPolicy);
                checkpoint = "scripts";
                owner = new();
                if (game is null) owner.LoadGameplay(project.GameplayAssemblyPath, startup);
                else game.Link(owner.Catalog);
                var scriptClosure = owner.Catalog.ResolveBindings(baked.Image);
                // No live ECS is constructed until the explicit cold scene dependencies resolve.
                checkpoint = "scene";
                var runtimeScene = baked.Image.Instantiate(baked.Components);
                checkpoint = "physics";
                physics = game is null ? new(plugins, project.Configuration.PhysicsEnabled, characterSupport:hasPhysics) :
                    new(plugins, (game.Content.Box2D ? PhysicsSolvers.Box2D : PhysicsSolvers.None) |
                        (game.Content.Jolt ? PhysicsSolvers.Jolt : PhysicsSolvers.None), characterSupport:hasPhysics || game.RequiresCharacterPhysics);
                if (physics.Inspect() is { Enabled: true } inspected) modules = [new("ncma.physics", inspected.AbiMajor, inspected.AbiMinor, (ulong)inspected.Capabilities)];
                if (!options.Headless)
                {
                    checkpoint = "renderer";
                    presentation = new(plugins, visible, pipelineFactory,options.PresentationCosts,loopCosts,options.FrameRateLimit,stages,options.WindowSize,options.WindowMode??Ncma.Platform.WindowMode.Windowed,resourceMemory,
                        game?.Content.Identity.DisplayName, game?.Content.Display.Icon, game?.Content.Display.View == "Flat2D",
                        requested!.Value, required, validation);
                    presentation.Start(shaderFiles,postLibrary,postModules,shadowLibrary);
                    pacer=presentation.Pacer;
                    checkpoint = "presentation";
                    presentation.PrepareBeforeGameplay(runtimeScene,renderAssets!,uiPackage,uiActions);
                    CheckRun();modules = modules.Concat(presentation.Modules).ToArray();
                }
                Ncma.Characters.ScenePlayRuntime? sceneRuntime=null;
                owner.Catalog.RequireCurrent(scriptClosure); assetClosure.RequireCurrent(renderAssets);
                checkpoint = "play";
                phase = "initialize"; var play = owner.StartPlay(runtimeScene, factory: d => new PlaySession(d,
                    options.Headless ? FrameTimePolicy.Strict : FrameTimePolicy.Interactive, options.FixedDelta,
                    advanceMode: options.Headless ? PlayAdvanceMode.FixedSteps : PlayAdvanceMode.Frames) { Services = game?.Services },
                    compose: p =>
                    {
#if !NCMA_SHIPPING
                        if (options.ProfileOutput != null) p.EnableStepTimeline();
#endif
                        if (uiPackage is not null) uiActions?.Install(p);
                        if (game?.Content.Box2D == true)
                        {
                            game.Services.Plane = new GamePlane(physics);
                            p.AddCommittedObserver(game.Services.Plane);
                        }
                        return sceneRuntime = Ncma.Characters.ScenePlayRuntime.Compose(p, physics, renderAssets, profile: options.SimulationCosts);
                    });
                if (game is not null)
                {
                    var solvers = physics.Inspect();
                    game.BinarySolvers = (uint)solvers.BinarySolvers;
                    if (game.Content.PhysicsLink is { } link && game.BinarySolvers != link.Solvers)
                        throw new InvalidDataException("game_solver_mismatch");
                    game.AllowedSolvers = (uint)solvers.AllowedSolvers;
                    game.ActiveSolvers = (uint)solvers.ActiveSolvers;
                }
                checkpoint = "bind";
                if (presentation is not null) presentation.BindScene(play, renderAssets!, project.Configuration.SceneCamera,sceneRuntime?.Characters,sceneRuntime?.Animators);
                game?.Flow?.Enable(play.SessionId);
                game?.Services.Activate();
                CheckRun();memory?.Observe(MemoryCheckpoint.RuntimeReady);
                if(presentation is not null)presentation.ObserveResourceMemory(RendererMemoryCheckpoint.RuntimeReady);else resourceMemory?.Observe(RendererMemoryCheckpoint.RuntimeReady,null);
#if !NCMA_SHIPPING
                if (options.ProfileOutput != null)
                    recorder = new(options, project, renderer, presentation, game, ReplayProfile, clock);
#endif
                checkpoint = "running";
                running = true; double previous = clock.Elapsed.TotalSeconds;
                while (options.Ticks is null || play.Tick < options.Ticks)
                {
#if !NCMA_SHIPPING
                    lastRelease = null;
                    recorder?.Begin(play, sceneRuntime, game);
                    bool profiledTransition = false;
#endif
                    loopCosts?.Begin();
                    var loopOutcome=LoopCostOutcome.Faulted;
                    try {
                    bool stop=cancelled?.Invoke()==true;CheckRun();
                    if (stop) { exit = 130; reason = "cancelled"; loopOutcome=LoopCostOutcome.Stopped; break; }
                    if (clock.Elapsed.TotalSeconds >= options.MaxRuntimeSeconds) { exit = 8; reason = "time_budget"; loopOutcome=LoopCostOutcome.Stopped; break; }
                    if(pacer is not null) {
                        loopCosts?.Phase(LoopCostPhase.Pacing);
                        bool admitted=pacer.Wait(cancelled);CheckRun();
                        if(!admitted){exit=130;reason="cancelled";loopOutcome=LoopCostOutcome.Stopped;break;}
                        loopCosts?.PacingAdmitted(pacer.LastAdmissionTimestamp!.Value);
                        if(clock.Elapsed.TotalSeconds>=options.MaxRuntimeSeconds){exit=8;reason="time_budget";loopOutcome=LoopCostOutcome.Stopped;break;}
                    }
                    loopCosts?.Phase(LoopCostPhase.Platform);
                    var frameCapture = capture;
#if !NCMA_SHIPPING
                    if (_replay is not null && presentation is not null)
                    {
                        var state = presentation.PollForVerification();
                        if (state.CloseRequested != 0) throw new InvalidOperationException("game_probe_closed");
                        if (!_replay(play, presentation, state)) frameCapture = null;
                        if (EndReplay) { EndReplay = false; loopOutcome=LoopCostOutcome.Stopped; break; }
                    }
                    else
#endif
                    if (presentation is not null && !presentation.Pump(play)) { reason = "window_closed"; loopOutcome=LoopCostOutcome.Stopped; break; }
                    if (game is not null)
                        game.Services.Control(play, presentation!.PauseKey,
                            presentation.Suspended || game.Flow?.Retiring == true, presentation.MuteKey);
                    loopCosts?.Phase(LoopCostPhase.Input);
                    trustedInput?.Invoke(play, play.Tick + 1);CheckRun();
                    loopCosts?.Phase(LoopCostPhase.Simulation);
                    if (options.Headless) {
                        status = play.AdvanceFixedStep();
                        if (options.SimulationCosts) simulationCosts=sceneRuntime?.ReadSimulationCosts();
#if !NCMA_SHIPPING
                        recorder?.Simulated(play, simulationCosts, sceneRuntime, game);
#endif
                    }
                    else
                    {
                        double now = clock.Elapsed.TotalSeconds;
                        double frameDelta = now - previous;
#if !NCMA_SHIPPING
                        if (_replay != null && game?.Flow != null) frameDelta = options.FixedDelta;
#endif
                        status = play.AdvanceFrame(frameDelta); previous = now;
                        if (options.SimulationCosts) simulationCosts=sceneRuntime?.ReadSimulationCosts();
#if !NCMA_SHIPPING
                        recorder?.Simulated(play, simulationCosts, sceneRuntime, game);
#endif
                        loopCosts?.Phase(LoopCostPhase.Presentation);
                        checkpoint = "present";
                        try{presentation!.Present(play,frameCapture);}
                        catch when(confirmGraphicsRecovery is not null&&play.State is PlayState.Running or PlayState.Paused){
                            checkpoint = "recovery";
                            game?.Flow?.CancelPendingPresentation();
                            loopCosts?.Phase(LoopCostPhase.Recovery);
                            // Only presentation failures enter this path. Never replay input or the
                            // already committed gameplay frame, and never recover a faulted script.
                            // Each stage can request at most one additional, fresh approval.
                            // Never retry a device creation, program or presentation failure.
                            string? retryStage = null;
                            for (int attempt = 0; ; attempt++) {
                                if (attempt >= 3 || clock.Elapsed.TotalSeconds >= options.MaxRuntimeSeconds) throw;
                                var review = presentation!.ReviewGraphicsRecovery(true);
                                bool approved = confirmGraphicsRecovery(new(review, retryStage != null,
                                    presentation.FirstGraphicsFailure, presentation.FirstNativeFailure) { RetryStage = retryStage });
                                CheckRun();
                                if (!approved) throw;
                                try { presentation.RebuildGraphics(review); }
                                catch (Exception e) when (retryStage == null && presentation.GraphicsStage == "retirement" &&
                                    e is RendererInUseException or PluginException { Result: PluginResult.Busy })
                                {
                                    CheckRun();
                                    retryStage = "retire";
                                    continue;
                                }
                                catch (InvalidOperationException) when (retryStage != "prepare" && presentation.MayReviewPreparationFailure)
                                {
                                    CheckRun();
                                    retryStage = "prepare";
                                    continue;
                                }
                                CheckRun();
                                presentation.Present(play);
                                CheckRun();previous=clock.Elapsed.TotalSeconds;break;
                            }
                            loopOutcome=LoopCostOutcome.Recovered;
                        }
                        checkpoint = "runtime";
                        CheckRun();
                    }
                    if (status.State == PlayState.Faulted) { exit = 5; reason = "gameplay_fault"; break; }
#if !NCMA_SHIPPING
                    if (recorder != null) loopCosts!.Phase(LoopCostPhase.Control);
#endif
                    game?.Services.Commit();
                    game?.ObserveFrame(status, presentation!);
#if !NCMA_SHIPPING
                    if (loopOutcome != LoopCostOutcome.Recovered) recorder?.Presented(presentation);
                    recorder?.Transition();
#endif
                    if (game?.Flow != null && AdvanceLevel(game, options, postModules, ref play, ref sceneRuntime))
                    {
#if !NCMA_SHIPPING
                        profiledTransition = true;
#endif
                        status = play.Status;
                        previous = clock.Elapsed.TotalSeconds;
                    }
                    if(loopOutcome!=LoopCostOutcome.Recovered)loopOutcome=LoopCostOutcome.Completed;
                    }
                    finally
                    {
                        loopCosts?.End(status?.FrameCount??0,loopOutcome);
#if !NCMA_SHIPPING
                        if (recorder != null && loopCosts?.Last is { } sample)
                            recorder.Publish(sample, presentation, game, profiledTransition, lastRelease);
#endif
                    }
                }
                game?.ObserveBeforeClose();
                status = play.Status; count = play.Scene.World.Count;
                digest = Convert.ToHexString(SHA256.HashData(play.Scene.CaptureCheckpoint().CopyBytes()));
                if (presentation is not null)
                {
                    rendered = presentation.TotalPresentedFrames;
                    validationErrors = presentation.TotalValidationErrors; validationWarnings = presentation.TotalValidationWarnings;
                    if (validationErrors != 0 || validationWarnings != 0) { exit = 5; reason = "graphics_validation_failed"; }
                }
            }
        }
        catch (Exception e)
        {
            // These fixed labels cannot expose paths, script messages or stack traces.
            if (game is not null)
            {
                gameFailure = checkpoint;
                gameSite = GameLaunch.FailureSite(e);
            }
            if (checkpoint is "renderer" or "shaders" or "presentation" or "present" or "recovery")
                graphicsFailure = checkpoint == "renderer" ? presentation?.GraphicsStage ?? checkpoint : checkpoint;
            Exception? diagnosticError=e;
            for(int diagnosticDepth=0;diagnosticError is not null&&diagnosticDepth<8;diagnosticDepth++,diagnosticError=diagnosticError.InnerException){
                if(diagnosticError is PluginException{NativeDiagnostic:{} diagnostic}){LastNativeFailureDiagnostic??=diagnostic;break;}
            }
            status = owner?.Play?.Status ?? owner?.LastStartFailure ?? status;
            exit = status?.State == PlayState.Faulted || running ? 5 : e switch
            { FileNotFoundException or BadImageFormatException or DllNotFoundException or PluginException => 3,
                NotSupportedException => 7, ArgumentException or IOException or System.Text.Json.JsonException when phase == "dependencies" => 3,
                ArgumentException or System.Text.Json.JsonException => 2, _ => 4 };
            reason = exit switch { 2 => "invalid_configuration", 3 => "dependency_failed", 5 => "gameplay_fault", 7 => "feature_unimplemented", _ => "initialize_failed" };
        }
        finally
        {
            try {
#if !NCMA_SHIPPING
            recorder?.Closing(presentation, game);
#endif
            game?.Flow?.Close();
            closingServices = game?.Services;
            dx11DebugLayerEnabled = presentation?.Dx11DebugLayerEnabled;
            costs=presentation?.LastPresentationCosts;
            output=presentation?.CaptureOutput();
            LastPresentationFailure=presentation?.FirstGraphicsFailure??presentation?.SurfaceStatus?.Failure;
            // A failure while rebuilding must not replace the failure that prompted recovery.
            LastNativeFailureDiagnostic = presentation?.FirstNativeFailure ?? LastNativeFailureDiagnostic;
            if (requested is { } backend)
            {
                GraphicsFrameTotals? frames = null;
                try
                {
                    frames = presentation?.FrameTotals();
                    if (frames is { } totals) rendered = totals.Presented;
                }
                catch (Exception e) when (e is PluginException or InvalidOperationException or NotSupportedException)
                {
                    // Closing the owners still takes priority if the diagnostic API itself fails.
                    graphicsFailure ??= "frame_status";
                    if (exit == 0) { exit = 5; reason = "graphics_status_failed"; }
                }
                graphics = PlayerGraphicsReport.Capture(backend, presentation?.Compiled, presentation?.Identity, required,
                    graphicsFailure, LastNativeFailureDiagnostic, presentation?.Recoveries ?? 0) with { Frames = frames };
            }
            memory?.Observe(MemoryCheckpoint.BeforeShutdown);
            if(presentation is not null)presentation.ObserveResourceMemory(RendererMemoryCheckpoint.BeforeShutdown);else resourceMemory?.Observe(RendererMemoryCheckpoint.BeforeShutdown,null);
            if (!TryShutdown())
            {
                errors.Add(_failedService!);
                if (_failedService == "presentation_shutdown_failed" && graphics != null)
                {
                    LastNativeFailureDiagnostic ??= (_shutdownFailure as PluginException)?.NativeDiagnostic;
                    graphics = graphics with { FirstFault = LastNativeFailureDiagnostic,
                        FailedStage = graphics.FailedStage ?? "shutdown",
                        Guidance = graphics.Guidance ?? "图形资源尚未释放，请关闭游戏后重试并保留诊断报告。" };
                }
            }
            else {memory?.Observe(MemoryCheckpoint.AfterShutdown);resourceMemory?.Observe(RendererMemoryCheckpoint.AfterShutdown,null);}
            } finally { streamReport=loopStream?.Complete(); }
        }
        if(_runRejected){if(exit==0)exit=running?5:4;if(errors.Count==0)reason="host_callback_reentry";}
        if (exit == 0 && errors.Count != 0) { exit = 6; reason = "shutdown_failed"; }
        if(exit==0 && streamReport is {CompleteRawCoverage:false}) {exit=9;reason="loop_stream_incomplete";}
        var fault = status?.Fault is { } f ? f with { Message = "Gameplay callback failed." } : null;
        // Report v2 hashes the explicit ncma.runtime-scene v1 state, not an authoring document.
        var report = new PlayerReport(2, options.Headless ? "headless" : "graphical", renderer, project?.Configuration.ProjectId ?? Guid.Empty,
            status?.SessionId ?? Guid.Empty, status?.WorldId ?? Guid.Empty, options.Ticks, status?.Tick ?? 0, options.FixedDelta,
            status?.State ?? PlayState.Stopped, exit, reason, fault, errors.ToArray(), null, digest, count,
            clock.Elapsed.TotalSeconds, modules, rendered, validationErrors, validationWarnings) { Graphics=graphics, PresentationCosts=costs, SimulationCosts=simulationCosts, LoopCosts=loopCosts?.Capture(), FrameRateLimit=options.FrameRateLimit, PresentationStages=stages?.Capture(), Output=output, MemoryCheckpoints=memory?.Capture(), ResourceMemory=resourceMemory?.Capture() };
        var route = game?.Route(status, rendered);
        if (game is not null) report = report with { Tick = report.Tick + game.PriorTicks, Game = new(game.Content.Identity.PlanHash,
            game.PriorCues + game.Services.CuesPlayed, game.PriorDrops + game.Services.CuesDropped, game.PriorSaves + game.Services.SavesCommitted,
            game.Modules, game.Native, game.Types, game.AllowedSolvers, game.ActiveSolvers, game.PriorSteps + (game.Services.Plane?.Steps ?? 0),
            game.Services.Plane?.Bodies ?? 0, game.PriorHits + game.Services.LandedHits, game.Cadence(), gameFailure, gameSite)
        {
            Route = route,
            BinarySolvers = game.BinarySolvers, Payload = game.PayloadIdentity,
            ClosingNative = game.ClosingNative, ClosingManaged = game.ClosingManaged,
            ImpactRequests = game.PriorImpacts + game.Services.ImpactRequests,
            AudioUnavailable = game.PriorUnavailable + game.Services.Unavailable,
            EffectsPlayed = game.PriorEffects + game.Services.EffectsPlayed,
            InterfacePlayed = game.PriorInterface + game.Services.InterfacePlayed,
            Dx11DebugLayerEnabled = dx11DebugLayerEnabled,
            NativeFailureCode = LastNativeFailureDiagnostic?.NativeCode is int code ? $"0x{unchecked((uint)code):X8}" : null
        } };
#if !NCMA_SHIPPING
        if (recorder != null)
        {
            try
            {
                var end = recorder.Finish(report.ExitCode, report.Tick, rendered, digest, errors.Count == 0);
                if (end.Produced != end.Written && report.ExitCode == 0)
                    report = report with { ExitCode = 9, Reason = "profile_incomplete" };
            }
            catch (Exception e) when (e is not OutOfMemoryException)
            {
                report = report with { ExitCode = report.ExitCode == 0 ? 9 : report.ExitCode,
                    Reason = report.ExitCode == 0 ? "profile_write_failed" : report.Reason, ReportError = "profile_write_failed" };
            }
        }
#endif
        try { PlayerReports.Write(options.Report, report); }
        catch { report = report with { ReportError = "report_write_failed", ExitCode = exit == 0 ? 9 : exit,
            Reason = exit == 0 ? "report_write_failed" : reason }; }
        LastReport=report;return report;
    }
}
