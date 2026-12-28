using Ncma.Extensions;

namespace Ncma.Export;

// No renderer, graphics device or shader code in the profile resolver.
public enum RuntimeView { None, Flat2D, Scene3DWithHud }

public sealed class RuntimeRenderPlan
{
    public const string FlatPlugin = "ncma.render.flat2d";
    public const string ScenePlugin = "ncma.render.scene-hud";
    public const string SharedUnit = "ncma.render.dx11";
    public RuntimeView View { get; }
    public string? PluginId { get; }

    internal RuntimeRenderPlan(PluginResolution resolution, RuntimePhysicsPlan physics)
    {
        foreach (var choice in resolution.StartupOrder)
        {
            var m = choice.Manifest;
            var modules = m.Modules.Where(x => x.Scope == ModuleScope.Runtime).ToArray();
            if (m.Id is not (FlatPlugin or ScenePlugin))
            {
                if (modules.Any(x => x.BuildUnit == SharedUnit) || m.Provides.Contains("render.view"))
                    throw new PluginConflict("render_provider_not_bound", [m.Id, SharedUnit]);
                continue;
            }
            if (PluginId is not null) throw new PluginConflict("render_view_conflict", [PluginId, m.Id]);
            if (m.Version != new ExtensionVersion(1, 0, 0) || modules.Length != 1 ||
                modules[0].Id != m.Id || modules[0].BuildUnit != SharedUnit || modules[0].NativeAbi != 1 ||
                !modules[0].Behaviours.IsEmpty || !modules[0].Contributions.SequenceEqual(["render.view"]) ||
                !m.Provides.SequenceEqual(["render.view"]))
                throw new PluginConflict("render_module_contract", [m.File, m.Id]);
            PluginId = m.Id;
            View = m.Id == FlatPlugin ? RuntimeView.Flat2D : RuntimeView.Scene3DWithHud;
        }
        if (View == RuntimeView.Flat2D && physics.Jolt)
            throw new PluginConflict("flat2d_jolt_conflict", [resolution.Profile.File, FlatPlugin, RuntimePhysicsPlan.JoltPlugin]);
    }
}
