using System.Collections.Immutable;

namespace Ncma.Export;

// Logical requirements. The SDK binding selects either a shared library or
// a verified single-solver library before the offline build is approved.
// This describes requirements, not evidence of a file being packaged or loaded.
public sealed class RuntimePhysicsPlan
{
    public const string Box2DPlugin = "ncma.physics.box2d";
    public const string JoltPlugin = "ncma.physics.jolt";
    public const string SharedUnit = "ncma.physics";
    public const int AbiMajor = 1;
    public const int AbiMinor = 1;
    public bool Box2D { get; }
    public bool Jolt { get; }
    public bool Enabled => Box2D || Jolt;
    public uint Mask => (Box2D ? 1u : 0u) | (Jolt ? 2u : 0u);
    // The L1 fallback still requires both notices. Physical coverage lives on SolverSelection.
    public ImmutableArray<string> NativeFiles => Enabled ? ["NcmaPhysics.dll"] : [];
    public ImmutableArray<string> LicenseGroups => Enabled ? ["box2d", "JoltPhysics"] : [];
    public string? RetentionReason => Enabled ? "shared_box2d_jolt_binary" : null;

    internal static bool RequiresCharacterDomain(string typeId) =>
        typeId is "ncma.character.capsule" or "ncma.physics.box";

    internal RuntimePhysicsPlan(AuthoringProject project, PluginResolution resolution)
    {
        foreach (var selected in resolution.StartupOrder)
        {
            var manifest = selected.Manifest;
            string? capability = manifest.Id switch
            {
                Box2DPlugin => "physics.2d",
                JoltPlugin => "physics.3d",
                _ => null
            };
            var runtime = manifest.Modules.Where(m => m.Scope == ModuleScope.Runtime).ToArray();
            if (capability is null)
            {
                if (runtime.Any(m => m.BuildUnit == SharedUnit) ||
                    manifest.Provides.Any(c => c is "physics.2d" or "physics.3d"))
                    throw new PluginConflict("physics_provider_not_bound", [manifest.Id, SharedUnit]);
                continue;
            }
            if (!project.PhysicsEnabled.Value)
                throw new PluginConflict("physics_project_disabled", [project.File, "$.physicsEnabled", manifest.Id]);
            if (manifest.Version != new Extensions.ExtensionVersion(1, 0, 0) ||
                runtime.Length != 1 || runtime[0].Id != manifest.Id || runtime[0].BuildUnit != SharedUnit ||
                runtime[0].NativeAbi != AbiMajor || !runtime[0].Behaviours.IsEmpty ||
                !runtime[0].Contributions.SequenceEqual([capability]) || !manifest.Provides.SequenceEqual([capability]))
                throw new PluginConflict("physics_module_contract", [manifest.File, manifest.Id, SharedUnit]);
            if (manifest.Id == Box2DPlugin) Box2D = true;
            else Jolt = true;
        }
    }
}
