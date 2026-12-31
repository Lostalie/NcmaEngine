using System.Collections.Immutable;
using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Rendering;
using Ncma.Rendering.Scene;
using Ncma.Scene;
using Ncma.Ui;
using Ncma.Ui.Rendering;

namespace Ncma.Export.Rendering;

public readonly record struct RenderPreviewStatus(bool UiReady, bool TextLoaded, bool SceneReady,
    bool PoseLoaded, SceneSubmissionOutcome Outcome, SceneRenderCosts Costs, ulong UiFrames);

// One stopped-session binding, then direct submission. The trusted host owns the dedicated
// DX11 device, window, Present, packages and shader files, and closes the session first.
public sealed class RenderPreview
{
    private readonly Binding binding;
    public RenderPreview(RuntimeBuildGraph graph, RendererSession renderer, string pluginRoot, UiViewport viewport,
        IReadOnlyDictionary<string, RenderInput> scenes, RuntimeShaderFileSet? files = null)
    {
        ArgumentNullException.ThrowIfNull(renderer);
        CheckViewport(viewport);
        binding = new(graph, renderer, Path.GetFullPath(pluginRoot), viewport, scenes, files);
    }

    public RuntimeTarget Bind(RuntimeTarget target)
    {
        if (target.Presentation is not null || target.Units.IsDefault)
            throw new InvalidOperationException("render_target_binding");
        return target with
        {
            Presentation = binding,
            Units = target.Units.Add(new(binding.Graph.Rendering.BuildUnit, null)),
            Extensions = [.. target.Extensions, binding.Registration]
        };
    }

    public ImmutableArray<RenderRequirements> Requirements => binding.Requirements;
    public RenderPreviewStatus Inspect() => binding.Inspect();
    public void Submit(ulong frame, UiViewport viewport) => binding.Submit(frame, viewport);

    private static void CheckViewport(UiViewport viewport)
    {
        viewport.Validate();
        if (viewport.Width != MathF.Truncate(viewport.Width) || viewport.Height != MathF.Truncate(viewport.Height))
            throw new ArgumentException("Framebuffer dimensions must be whole pixels.");
    }

    private sealed class Binding : IRuntimeViewBinding
    {
        private readonly RendererSession renderer;
        private readonly string root;
        private readonly UiViewport startup;
        private readonly RuntimeShaderFileSet? files;
        private readonly Dictionary<string, RenderInput> inputs;
        private readonly Dictionary<string, RenderRequirements> inspected = new(StringComparer.Ordinal);
        private RuntimePluginSession? session;
        private PlaySession? play;
        private SceneUiPresentation? ui;
        private SceneLayer? scene;
        private ulong uiFrames;

        public RuntimeBuildGraph Graph { get; }
        public ExtensionRegistration Registration { get; }
        internal ImmutableArray<RenderRequirements> Requirements { get; private set; } = [];

        internal Binding(RuntimeBuildGraph graph, RendererSession renderer, string root, UiViewport startup,
            IReadOnlyDictionary<string, RenderInput> scenes, RuntimeShaderFileSet? files)
        {
            Graph = graph;
            this.renderer = renderer;
            this.root = root;
            this.startup = startup;
            this.files = files;
            var profile = graph.Resolution.Profile;
            if (graph.Rendering.View == RuntimeView.None || scenes.Count != profile.Scenes.Value.Length)
                throw new PluginConflict("render_input_set", [profile.ProfileId]);
            if (renderer.Backend != graph.Rendering.Backend)
                throw new PluginConflict("render_backend_mismatch", [profile.ProfileId, graph.Rendering.BuildUnit]);
            if ((renderer.UiStats.PureUi != 0) != (graph.Rendering.View == RuntimeView.Flat2D))
                throw new PluginConflict("render_device_mode", [profile.ProfileId]);
            inputs = new(scenes, StringComparer.Ordinal);
            foreach (string file in profile.Scenes.Value)
                if (!inputs.TryGetValue(file, out var input) || input?.Ui is null)
                    throw new PluginConflict("render_input_set", [file]);
            var descriptor = graph.Resolution.Plan.StartupOrder.Single(d => d.Id == graph.Rendering.PluginId);
            Registration = new(descriptor, c => c.Attach(this));
        }

        public void InspectScene(string file, RuntimeSceneImage image)
        {
            if (session is not null) throw new InvalidOperationException("render_binding_consumed");
            inspected[file] = RenderRequirements.Inspect(Graph, file, image, inputs[file], files);
        }

        public void Attach(PlaySession play, RuntimePluginSession session)
        {
            if (this.session is not null) throw new InvalidOperationException("render_binding_consumed");
            var profile = Graph.Resolution.Profile;
            var selected = profile.Scenes.Value.Select(file => inspected[file]).ToImmutableArray();
            // Inspect already looked up each required key. Installation admits the whole set,
            // so reject surplus variants too, counting shared variants once across scenes.
            if (files is not null && files.Count != selected.SelectMany(s => s.Shaders).Distinct().Count())
                throw new PluginConflict("render_shader_set", [profile.ProfileId]);
            Requirements = selected;
            this.play = play;
            this.session = session;
        }

        public void Start(ExtensionAccess access)
        {
            var file = Graph.Resolution.Profile.StartupScene.Value;
            var input = inputs[file];
            var requirements = inspected[file];
            requirements.Assets?.RequireCurrent(input.Assets);
            files?.InstallSelection(renderer, () => play is not null);
            if (requirements.Pbr)
            {
                scene = new(renderer, play!);
                scene.Prepare(input, root, files);
            }
            ui = new();
            ui.Prepare(input.Ui, renderer, root, startup);
        }

        internal RenderPreviewStatus Inspect()
        {
            bool running = session?.State == RuntimeSessionState.Running;
            return new(running && ui is not null, ui?.TextLoaded ?? false, running && scene is { Ready: true }, scene?.PoseLoaded ?? false,
                scene?.Outcome ?? SceneSubmissionOutcome.None, scene?.Costs ?? default, uiFrames);
        }

        internal void Submit(ulong frame, UiViewport viewport)
        {
            var owner = session ?? throw new InvalidOperationException("render_binding_not_attached");
            owner.BeginPresentation();
            bool complete = false;
            try
            {
                CheckViewport(viewport);
                ui!.PrepareView(viewport);
                scene?.Submit(frame, checked((uint)viewport.Width), checked((uint)viewport.Height));
                ui.Submit(frame, overlay: scene is not null);
                uiFrames++;
                complete = true;
            }
            finally { owner.EndPresentation(complete); }
        }

        public void Dispose()
        {
            ui?.Dispose();
            ui = null;
            scene?.Dispose();
            scene = null;
            play = null;
        }
    }
}
