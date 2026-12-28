using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Scene;

namespace Ncma.Export;

internal sealed record ExportLibrary(string Plugin, string File, string License, string Assembly);

internal static class ExportLibraries
{
    internal static IEnumerable<ExportLibrary> Selected(PluginResolution resolution)
    {
        foreach (var selection in resolution.StartupOrder)
        {
            var m = selection.Manifest;
            if (m.Id is RuntimeRenderPlan.FlatPlugin or RuntimeRenderPlan.ScenePlugin or
                RuntimePhysicsPlan.Box2DPlugin or RuntimePhysicsPlan.JoltPlugin) continue;
            if (!m.Modules.Any(module => module.Scope == ModuleScope.Runtime)) continue;
            string root = m.File[..(m.File.LastIndexOf('/') + 1)];
            string assembly = "Ncma.Plugin." + m.Id + ".Runtime.dll";
            yield return new(m.Id, root + "Runtime/" + assembly, root + "LICENSE.txt", assembly);
        }
    }

    // Only the reviewed runtime part of a selected, installed F plugin may become
    // an input. The receipt is checked as data, not as authority to load code.
    internal static void Capture(PluginProjectSnapshot project, string profile, List<string> issues)
    {
        var resolution = project.Analysis.Resolve(profile);
        foreach (var lib in Selected(resolution))
        {
            var m = resolution.StartupOrder.Single(p => p.Manifest.Id == lib.Plugin).Manifest;
            var runtime = m.Modules.Where(module => module.Scope == ModuleScope.Runtime).ToArray();
            var root = m.File[..(m.File.LastIndexOf('/') + 1)];
            if (runtime.Length != 1 || !runtime[0].Behaviours.IsEmpty || runtime[0].NativeAbi != null ||
                runtime[0].Contributions.Except(m.Provides).Any() || !runtime[0].Dependencies.IsEmpty ||
                !root.StartsWith("Plugins/installed-", StringComparison.Ordinal))
            {
                issues.Add("export_runtime_plugin_not_bound:" + m.Id);
                continue;
            }
            byte[] Read(string name, int maximum) => project.Files.Read(name, new(name, "$", default), maximum);
            try
            {
                var dll = Read(lib.File, 4 * 1024 * 1024);
                var license = Read(lib.License, 65536);
                using var proof = JsonDocument.Parse(Read(root + "installation.json", 262144));
                var json = proof.RootElement;
                bool Match(string path, string hash) => json.GetProperty("files").EnumerateArray()
                    .Count(f => f.GetProperty("Path").GetString() == path && f.GetProperty("Sha256").GetString() == hash) == 1;
                if (json.GetProperty("schemaVersion").GetInt32() != 1 ||
                    json.GetProperty("kind").GetString() != "ncma.plugin.installation" ||
                    json.GetProperty("projectId").GetGuid() != project.Saved.ProjectId ||
                    json.GetProperty("pluginId").GetString() != m.Id ||
                    json.GetProperty("version").GetString() != PluginInstallationReview.FormatVersion(m) ||
                    json.GetProperty("manifest").GetString() != m.File ||
                    json.GetProperty("configuration").GetString() != resolution.Profile.Configuration.Value ||
                    !Match(Path.GetFileName(m.File), m.ManifestSha256) || !Match("Runtime/" + lib.Assembly, CookGraph.Hash(dll)) ||
                    license.Length == 0 || !Match("LICENSE.txt", CookGraph.Hash(license)))
                    throw new InvalidDataException("export_plugin_evidence");
            }
            catch (Exception e) when (e is JsonException or ArgumentException or InvalidDataException or IOException or
                InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
            {
                issues.Add("export_installation_invalid:" + m.File);
            }
        }
    }

    internal static string Identity(byte[] raw)
    {
        using var pe = new PEReader(new MemoryStream(raw, false));
        return pe.GetMetadataReader().GetAssemblyDefinition().GetAssemblyName().FullName;
    }

    internal static MetadataReader Verify(PEReader pe, string file, HashSet<string> allowed)
    {
        if (PluginArtifactValidation.CheckImage(pe, file, out var metadata) is { } failure)
            throw new BadImageFormatException(failure);
        if (metadata.GetGuid(metadata.GetModuleDefinition().Mvid) == Guid.Empty ||
            metadata.AssemblyReferences.Any(r => !allowed.Contains(metadata.GetAssemblyReference(r).GetAssemblyName().FullName)))
            throw new BadImageFormatException("export_managed_reference");
        return metadata;
    }
}
