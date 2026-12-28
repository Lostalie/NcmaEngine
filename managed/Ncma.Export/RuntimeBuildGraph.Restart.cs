using System.Collections.Immutable;
using System.Reflection;
using System.Security.Cryptography;
using Ncma.Extensions.Hosting;
using Ncma.Runtime;

namespace Ncma.Export;

public sealed partial class RuntimeBuildGraph
{
    // Bound host assemblies only. A descriptor or a successful build is not a
    // loaded module. Check the loaded MVID as well as its backing image.
    private Action? CheckRestartLibraries(ImmutableArray<RuntimeUnitBinding> bindings)
    {
        if (restart is null) return null;
        return () =>
        {
            foreach (var expected in restart.Libraries)
            {
                var unit = bindings.SingleOrDefault(b => b.BuildUnit == expected.BuildUnit);
                Assembly? assembly = unit?.Implementation;
                if (assembly is null || assembly.IsDynamic || string.IsNullOrEmpty(assembly.Location) ||
                    assembly.GetName().Name + ".dll" != expected.File ||
                    assembly.ManifestModule.ModuleVersionId != expected.Mvid ||
                    unit!.Module is { } module && !ReferenceEquals(module.RegistrationProvider?.Assembly, assembly))
                    throw new PluginConflict("restart_library_identity", [expected.PluginId, expected.BuildUnit]);
                using var stream = new FileStream(assembly.Location, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (stream.Length is < 1 or > 4 * 1024 * 1024 ||
                    Convert.ToHexString(SHA256.HashData(stream)) != expected.Sha256)
                    throw new PluginConflict("restart_library_content", [expected.PluginId, expected.BuildUnit]);
            }
        };
    }

    private Func<RuntimePluginSession, PluginActivationEvidence>? ActivationReader(
        ExtensionApplicationService group, ComponentRegistry registry)
    {
        if (restart is null) return null;
        var registered = registry.Describe().Select(d => d.TypeId).ToHashSet(StringComparer.Ordinal);
        var active = Resolution.StartupOrder.Select(p => p.Manifest.Id).ToHashSet(StringComparer.Ordinal);
        Guid sessionId = Guid.NewGuid();
        return session =>
        {
            bool Live() => session.State == RuntimeSessionState.Running && group.Status.State == ExtensionGroupState.Running;
            if (!Live()) throw new InvalidOperationException("plugin_activation_inactive");
            var rows = ImmutableArray.CreateBuilder<PluginActivationRow>();
            foreach (var choice in project.Selection.Plugins)
            {
                var m = choice.Manifest;
                bool started = active.Contains(m.Id);
                if (started) group.GetAccess(m.Id).RequireActive();
                bool types = m.Modules.Where(u => u.Scope == ModuleScope.Runtime)
                    .SelectMany(u => u.Contributions).Any(registered.Contains);
                rows.Add(new(m.Id, started, types));
            }
            return new(restart, sessionId, rows.ToImmutable(), Live);
        };
    }
}
