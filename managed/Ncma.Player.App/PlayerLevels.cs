using Ncma.Application.Runtime;
using Ncma.Characters;
using Ncma.Gameplay;
using Ncma.Physics;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene.Rendering;
using Ncma.Ui.Rendering;

namespace Ncma.Player.App;

public sealed partial class PlayerRunner
{
    // The same object owns a candidate and, after exchange, the retired dependencies.
    // Failed close retains the unclosed suffix and never replays a successful commit.
    private sealed class LevelLease : IDisposable
    {
        internal PlayerPresentation.LevelView? View = new();
        internal RuntimeSessionOwner? Owner;
        internal GameServices? Services;
        internal PreparedSceneAssetLease? Assets;
        internal RuntimeUiPackage? Ui;
#if !NCMA_SHIPPING
        internal LeaseWatch? Watch;
#endif

        public void Dispose()
        {
            View?.Dispose(); View = null;
            Owner?.Dispose(); Owner = null;
            Services?.Dispose(); Services = null;
            Assets?.Dispose(); Assets = null;
            Ui?.Dispose(); Ui = null;
        }
    }

    private LevelLease? retiring;
#if !NCMA_SHIPPING
    internal Action<string>? VerifyTransition { get; set; }
    internal bool EndReplay { get; set; }
#endif

    private void DrainLevel(GameFlowRun flow)
    {
        if (retiring == null) return;
#if !NCMA_SHIPPING
        var lease = retiring;
        lease.Watch?.BeforeClose(lease);
#endif
        try
        {
#if !NCMA_SHIPPING
            VerifyTransition?.Invoke("retire");
#endif
            retiring.Dispose();
            retiring = null;
            if (flow.Retiring) flow.Message = "资源已释放";
            flow.Retiring = false;
        }
        catch (Exception) { flow.CloseFailed(); }
#if !NCMA_SHIPPING
        finally { lastRelease = lease.Watch?.Closed(lease); }
#endif
    }

    private bool AdvanceLevel(GameLaunch game, PlayerOptions options, PostProcessModules postModules,
        ref PlaySession play, ref ScenePlayRuntime? runtime)
    {
        var flow = game.Flow!;
        if (retiring != null) { DrainLevel(flow); return false; }
        if (!game.Ready || flow.Take() is not { } item) return false;
        // Freeze at the committed frame boundary. Do not advance, run input or
        // present the candidate on the live surface while it is being validated.
        var lease = new LevelLease();
#if !NCMA_SHIPPING
        if (options.ProfileOutput != null)
            lease.Watch = new(item.Sequence, game.Content.Levels![item.Target].Id, flow.Active);
#endif
        bool published = false;
        try
        {
            var level = flow.Candidate(item);
            var selected = game.Select(item.Target);
            var startup = selected.Image.CopySnapshot();
            var project = game.Source;
            var content = game.Content;
            var camera = content.Levels![item.Target].Camera;
            play.CancelPresentationInput();
            SceneUiActions? actions = null;
            if (SceneUiState.Resolve(startup, null) is { } selection)
            {
                lease.Ui = RuntimeUiPackage.Open(project.Root, content.Identity.ProjectId, selection);
                if (lease.Ui.HasFonts != content.Levels[item.Target].Fonts) throw new InvalidDataException("game_ui_fonts");
                actions = GameLaunch.Actions(lease.Ui.Capture());
                SceneUiPresentation.Validate(lease.Ui, true);
                actions.Validate(lease.Ui.Capture());
                if (shaderFiles != null) _ = shaderFiles.Get(ShaderProfile.Flat2D, false, false);
            }
            ScenePostProcessPreflight.ValidateValues(startup, postModules);
            SceneEnvironmentPreflight.RequireShaderClosure(shaderFiles, startup);
            if (ScenePostProcessPreflight.HasSettings(startup) && ScenePostProcessPreflight.HasGeometry(startup))
                ScenePostProcessPreflight.ValidateFiles(startup, postLibrary ?? throw new InvalidDataException("game_level_post"));
            lease.Assets = game.Prepare(item.Target);
            var assets = SceneAssetPreparation.ResolveDependencies(startup, lease.Assets, SceneAssetPolicy.PresentationAndSimulation);
            lease.Owner = new();
            game.Link(lease.Owner.Catalog);
            var scripts = lease.Owner.Catalog.ResolveBindings(selected.Image);
            var scene = selected.Image.Instantiate(selected.Components);
            if (level.SpawnObject is Guid anchor)
            {
                var world = scene.World;
                var point = world.Get<Ncma.Runtime.TransformData>(world.FindEntity(anchor));
                foreach (var obj in startup.Objects)
                {
                    var entity = world.FindEntity(obj.Id);
                    if (!world.Has<CharacterData>(entity) || !world.Get<CharacterData>(entity).Controlled) continue;
                    var body = world.Get<Ncma.Runtime.TransformData>(entity);
                    world.Set(entity, body with { Position = point.Position, Rotation = point.Rotation });
                }
            }
            // The native physics module is process-wide. Its service supports
            // independently owned simulation worlds for active and staged scenes.
            var solversHost = physics ?? throw new InvalidOperationException("game_level_physics");
            lease.Services = game.Services.ForLevel(level);
#if !NCMA_SHIPPING
            lease.Watch?.Loaded();
#endif
            presentation!.PrepareLevel(lease.View!, scene, lease.Assets, lease.Ui, actions);
#if !NCMA_SHIPPING
            lease.Watch?.Prepared();
            VerifyTransition?.Invoke("resources");
#endif
            lease.Owner.Catalog.RequireCurrent(scripts);
            assets.RequireCurrent(lease.Assets);
            ScenePlayRuntime? nextRuntime = null;
            var next = lease.Owner.StartPlay(scene, d => new PlaySession(d, FrameTimePolicy.Interactive, options.FixedDelta,
                advanceMode: PlayAdvanceMode.Frames) { Services = lease.Services },
                p =>
                {
#if !NCMA_SHIPPING
                    if (options.ProfileOutput != null) p.EnableStepTimeline();
#endif
                    actions?.Install(p);
                    if (content.Box2D)
                    {
                        lease.Services.Plane = new GamePlane(solversHost);
                        p.AddCommittedObserver(lease.Services.Plane);
                    }
                    return nextRuntime = ScenePlayRuntime.Compose(p, solversHost, lease.Assets, profile: options.SimulationCosts);
                });
            if (next.State != PlayState.Running) throw new InvalidOperationException("game_candidate_not_running");
            presentation.BindLevel(lease.View!, next, lease.Assets, camera, nextRuntime);
            var solvers = solversHost.Inspect();
            level.Bind(next.SessionId);
            lease.Services.Activate();
            var segment = game.EndLevel(play.Status, presentation.TotalPresentedFrames);
#if !NCMA_SHIPPING
            lease.Watch?.Started();
            VerifyTransition?.Invoke("started");
#endif
            CheckRun();
            if (!flow.CommitProgress(item))
            {
                flow.Abort(item, null);
                return true;
            }
            lease.View = presentation.PublishLevel(lease.View!);
            (owner, lease.Owner) = (lease.Owner, owner);
            (renderAssets, lease.Assets) = (lease.Assets, renderAssets);
            (uiPackage, lease.Ui) = (lease.Ui, uiPackage);
            var old = game.Services;
            game.ChangeServices(lease.Services, segment, item);
            lease.Services = old;
            play = next;
            runtime = nextRuntime;
            game.ActiveSolvers |= (uint)solvers.ActiveSolvers;
            flow.Publish(item, level);
            published = true;
        }
        catch (Exception error) when (!published && error is not OutOfMemoryException)
        {
            flow.Abort(item, GameLaunch.FailureSite(error));
        }
        finally
        {
#if !NCMA_SHIPPING
            lease.Watch?.Switched(published);
#endif
            retiring = lease;
            DrainLevel(flow);
        }
        if (published) game.ObserveTransition();
        return true;
    }
}
