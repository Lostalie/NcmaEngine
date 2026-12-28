using System.Collections.Immutable;
using Ncma.Extensions.Hosting;
using Ncma.Gameplay;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scripting;

namespace Ncma.Export;

// Implemented by the trusted optional presentation bridge. No untrusted factory in a profile.
internal interface IRuntimeViewBinding : IManagedExtension
{
    RuntimeBuildGraph Graph { get; }
    ExtensionRegistration Registration { get; }
    void InspectScene(string file, RuntimeSceneImage image);
    void Attach(PlaySession play, RuntimePluginSession session);
}

// Already bound trusted kernels, not tasks inferred from plugin names or startup order.
public sealed record RuntimeSystems(ScheduleTask[] Tasks, ScheduleResource[] Resources,
    ScheduleKernel[] Kernels, ScheduleComponent[] Channels,
    IReadOnlyDictionary<string, byte[]>? Inputs = null, int Workers = 0);

public sealed record RuntimeTarget(RuntimeCore Core, ImmutableArray<RuntimeUnitBinding> Units,
    ScriptCatalogService Scripts, RuntimeSystems Systems, ExtensionRegistration[] Extensions)
{
    internal IRuntimeViewBinding? Presentation { get; init; }
}

public sealed record SceneContract(string File, string ImageHash, string BindingHash);

public sealed partial class RuntimeBuildGraph
{
    // Produces an owned, stopped session or throws. No extension factory has run at this point.
    public RuntimePluginSession Prepare(RuntimeTarget target, ComponentRegistry editor, ScriptCatalogService editorScripts)
        => PrepareCore(target, editor, editorScripts, null);

    internal RuntimePluginSession PrepareCore(RuntimeTarget target, ComponentRegistry editor,
        ScriptCatalogService editorScripts, Action<PlaySession>? attachPhysics)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(editorScripts);
        if (!Resolution.UnverifiedDomains.IsEmpty)
            throw new PluginConflict("runtime_scan_incomplete", Resolution.UnverifiedDomains.Select(d => d.ToString()));
        if (Physics.Enabled != (attachPhysics is not null))
            throw new PluginConflict("physics_binding_required", [Resolution.Profile.ProfileId]);
        var view = target.Presentation;
        if ((Rendering.View != RuntimeView.None) != (view is not null) ||
            view is not null && (!ReferenceEquals(view.Graph, this) ||
                !target.Extensions.Any(r => ReferenceEquals(r, view.Registration))))
            throw new PluginConflict("render_binding_required", [Resolution.Profile.ProfileId]);
        var group = new ExtensionApplicationService(Resolution.Plan, target.Extensions);
        var registry = Compose(target.Core, target.Units, editor);
        var systems = target.Systems;
        // Merge only after matching the exact unit set. ScheduleGraph alone computes order.
        var jobs = new List<RuntimeJob>();
        foreach (var unit in target.Units)
        {
            if (unit.Jobs.IsDefault || unit.Jobs.Length > ScheduleGraph.MaxTasks - jobs.Count ||
                unit.Jobs.Any(j => j?.Task is null || j.Execute is null))
                throw new PluginConflict("runtime_job_binding", [unit.BuildUnit]);
            jobs.AddRange(unit.Jobs);
        }
        var graph = ScheduleGraph.Compile(registry, systems.Tasks.Concat(jobs.Select(j => j.Task)), systems.Resources);
        var kernels = systems.Kernels.Concat(jobs.Select(j => new ScheduleKernel(j.Task.Id, j.Execute)));
        var scenes = ImmutableArray.CreateBuilder<SceneContract>();
        RuntimeSceneImage? entry = null;
        ScriptBindingClosure? scripts = null;
        using var editorPin = editorScripts.AcquireLease();
        using var targetPin = target.Scripts.AcquireLease();
        var generation = target.Scripts.Snapshot;
        var authoring = editorScripts.Snapshot;
        CheckBehaviours(generation, authoring);
        foreach (var file in Resolution.Profile.Scenes.Value)
        {
            var snapshot = project.CaptureScene(file);
            // These belong to the character coordinator (ABI 1.2), not the standalone box solver.
            foreach (var obj in snapshot.Objects)
                foreach (var component in obj.Components)
                {
                    if (Rendering.View == RuntimeView.Flat2D &&
                        (component.TypeId.StartsWith("ncma.render.", StringComparison.Ordinal) ||
                         component.TypeId.StartsWith("ncma.animation.", StringComparison.Ordinal) ||
                         component.TypeId == "ncma.action.definition"))
                        throw new PluginConflict("flat2d_scene_dependency", [file, obj.Id.ToString("D"), component.TypeId]);
                    if (RuntimePhysicsPlan.RequiresCharacterDomain(component.TypeId))
                        throw new PluginConflict(Physics.Jolt ? "physics_character_adapter_required" : "physics_jolt_required",
                            [file, obj.Id.ToString("D"), component.TypeId]);
                }
            var preview = Bake(snapshot, editor);
            var image = Bake(snapshot, registry);
            if (preview.ContentHash != image.ContentHash)
                throw new PluginConflict("runtime_scene_contract", [file]);
            var bindings = target.Scripts.ResolveBindings(image);
            if (editorScripts.ResolveBindings(preview).ContentHash != bindings.ContentHash)
                throw new PluginConflict("runtime_script_contract", [file]);
            view?.InspectScene(file, image);
            scenes.Add(new(file, image.ContentHash, bindings.ContentHash));
            if (file == Resolution.Profile.StartupScene.Value)
            {
                entry = image;
                scripts = bindings;
            }
        }
        if (entry is null || scripts is null) throw new PluginConflict("runtime_entry_missing", [Resolution.Profile.ProfileId]);
        if (generation.Generation != target.Scripts.Snapshot.Generation || authoring.Generation != editorScripts.Snapshot.Generation)
            throw new PluginConflict("runtime_catalog_changed", [Resolution.Profile.ProfileId]);
        var instance = entry.Instantiate(registry);
        var executor = new ScheduleExecutor(instance.World, graph, kernels, systems.Channels, systems.Inputs, systems.Workers);
        PlaySession? play = null;
        try
        {
            play = new PlaySession(instance, FrameTimePolicy.Strict, advanceMode: PlayAdvanceMode.FixedSteps);
            play.ConfigureSchedule(executor);
            attachPhysics?.Invoke(play);
            var session = new RuntimePluginSession(group, play, executor, target.Scripts, scripts, scenes.ToImmutable(),
                restart, CheckRestartLibraries(target.Units), ActivationReader(group, registry));
            view?.Attach(play, session);
            return session;
        }
        catch
        {
            play?.Dispose();
            executor.Dispose();
            throw;
        }
    }

    private static RuntimeSceneImage Bake(SceneDocumentSnapshot scene, ComponentRegistry registry)
    {
        var document = new SceneDocument(components: registry);
        document.RestoreSnapshot(scene);
        return document.BakeRuntime(document.Revision).Image;
    }

    private void CheckBehaviours(ScriptCatalogSnapshot target, ScriptCatalogSnapshot editor)
    {
        var required = Units.SelectMany(u => u.Behaviours).ToHashSet(StringComparer.Ordinal);
        var known = project.Selection.Plugins.SelectMany(p => p.Manifest.Modules)
            .SelectMany(m => m.Behaviours).ToHashSet(StringComparer.Ordinal);
        var types = target.Types.ToDictionary(t => t.TypeName, StringComparer.Ordinal);
        var preview = editor.Types.ToDictionary(t => t.TypeName, StringComparer.Ordinal);
        foreach (var name in types.Keys)
            if (known.Contains(name) && !required.Contains(name))
                throw new PluginConflict("runtime_script_excluded", [name]);
        foreach (var name in required)
            if (!types.TryGetValue(name, out var actual) || !preview.TryGetValue(name, out var expected) ||
                !actual.Exports.SequenceEqual(expected.Exports))
                throw new PluginConflict("runtime_script_contract", [name]);
    }
}
