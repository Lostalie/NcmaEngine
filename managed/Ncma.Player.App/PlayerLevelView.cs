using Ncma.Animation;
using Ncma.Application.Runtime;
using Ncma.Gameplay;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene.Rendering;
using Ncma.Ui.Rendering;

namespace Ncma.Player.App;

internal sealed partial class PlayerPresentation
{
    // The window, device, shader libraries, frame counter and pacer belong to the run.
    // Everything with a world, document, input ticket or asset reference moves together.
    private LevelView _view = new();
    internal sealed class LevelView : IDisposable
    {
        internal RenderResourceCache? Cache;
        internal Ncma.Rendering.Scene.SceneRenderSession? Scene;
        internal Ncma.Rendering.Scene.SceneEnvironmentPreflight? EnvironmentPreflight;
        internal Ncma.Rendering.Scene.ScenePipelineStartup? PipelineStartup;
        internal Ncma.Scene.Rendering.PreparedSceneAssetLease? Assets;
        internal Ncma.Animation.Native.PoseKernel? PoseKernel;
        internal Ncma.Ui.Rendering.SceneUiPresentation? Ui;
        internal SceneUiActions? UiActions;
        internal SceneUiInput? UiInput;
        internal readonly Ncma.Ui.Rendering.UiWindowInput UiWindowInput = new();
        internal Guid Camera;
        internal Ncma.Runtime.World? SettingsWorld;
        internal Ncma.Scene.Rendering.SceneComponentReader<RenderConfiguration>? ConfigurationReader;
        internal Ncma.Scene.Rendering.SceneComponentReader<Ncma.Scene.Rendering.EnvironmentLightingData>? EnvironmentReader;
        internal PlaySession? BoundPlay;
        internal IRootMotionPresentation? RootMotion;
        internal SceneAnimatorRuntime? Animators;
        internal RuntimeUiPackage? UiPackage;
        internal SceneAnimationSession? RetainedAnimation;
        internal LevelMenu? Menu;

        public void Dispose()
        {
            Menu?.Dispose(); Menu = null;
            UiInput?.Dispose(); UiInput = null;
            Ui?.Dispose(); Ui = null;
            Scene?.Dispose(); Scene = null;
            EnvironmentPreflight?.Dispose(); EnvironmentPreflight = null;
            RetainedAnimation?.Dispose(); RetainedAnimation = null;
            PipelineStartup?.Dispose(); PipelineStartup = null;
            Cache?.Dispose(); Cache = null;
            PoseKernel?.Dispose(); PoseKernel = null;
            Assets = null;
            BoundPlay = null;
            UiPackage = null;
        }
    }

    internal void PrepareLevel(LevelView next, Ncma.Scene.RuntimeSceneInstance scene,
        PreparedSceneAssetLease assets, RuntimeUiPackage? package, SceneUiActions? actions)
    {
        RequireGraphicsReady();
        LevelView current = _view;
        try
        {
            _view = next;
            if (!flat) next.Cache = new(_renderer!);
            PrepareBeforeGameplay(scene, assets, package, actions);
        }
        finally { _view = current; }
    }

    internal void BindLevel(LevelView next, PlaySession play, PreparedSceneAssetLease assets,
        Guid? camera, Ncma.Characters.ScenePlayRuntime? runtime)
    {
        RequireGraphicsReady();
        LevelView current = _view;
        try
        {
            _view = next;
            BindScene(play, assets, camera, runtime?.Characters, runtime?.Animators);
        }
        finally { _view = current; }
    }

    internal LevelView PublishLevel(LevelView next)
    {
        var retired = _view;
        _view = next;
        _graphicsReview = null;
        _focused = PauseKey = MuteKey = false;
        blockFirstInput = true;
        Array.Clear(_held);
        Array.Clear(_pressed);
        Array.Clear(_released);
        return retired;
    }
}
