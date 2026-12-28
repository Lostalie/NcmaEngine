using System.Collections.Immutable;
using Ncma.Extensions;

namespace Ncma.Export;

internal static class PluginReader
{
    internal static PluginSelection Read(ProjectFiles files, Field settings, PluginCandidate[] candidates)
    {
        settings.Object("schemaVersion", "plugins", "providers");
        int schema = settings.Schema(1, 2);
        int edges = 0;
        var plugins = settings.Need("plugins").List(ExtensionPlan.MaxExtensions, f =>
        {
            if (schema == 1) f.Object("id", "manifest", "version", "enabled");
            else f.Object("id", "manifest", "version", "enabled", "source");
            var id = f.Need("id").Id();
            var version = f.Need("version").Version();
            var enabled = f.Need("enabled").Boolean();
            var path = f.Child("manifest");
            var origin = f.Child("source");
            var source = PluginSource.Project;
            PluginManifest manifest;
            if (schema == 1 || !path.Missing)
            {
                if (!origin.Missing) origin.OneOf("Project");
                string relative = f.Need("manifest").Text(1024);
                if (!relative.StartsWith("Plugins/", StringComparison.Ordinal) || relative.Count(c => c == '/') != 2 ||
                    !relative.EndsWith(".ncplugin", StringComparison.Ordinal))
                    throw path.Error("plugin_path");
                manifest = ReadManifest(files, relative, path);
            }
            else
            {
                var selected = origin.Missing ? null : origin.OneOf("Engine", "Shared", "ThirdParty");
                var matches = candidates.Where(c => c.Manifest.Id == id &&
                    (selected is null || c.Source.ToString() == selected)).Take(2).ToArray();
                if (matches.Length != 1)
                    throw origin.Error(matches.Length == 0 ? "plugin_source_missing" : "plugin_source_ambiguous");
                source = matches[0].Source;
                manifest = matches[0].Manifest;
            }
            if (manifest.Id != id) throw f.Need("id").Error("plugin_id_mismatch");
            if (manifest.Version != version) throw f.Need("version").Error("plugin_version_mismatch");
            edges += manifest.Required.Length + manifest.Optional.Length;
            if (edges > ExtensionPlan.MaxEdges) throw path.Error("extension_edge_budget");
            return new PluginChoice(manifest, enabled, source);
        }, choice => choice.Manifest.Id);

        var providers = settings.Child("providers").List(ExtensionPlan.MaxExtensions, f =>
        {
            f.Object("capability", "plugin");
            var capability = f.Need("capability").Id();
            var plugin = f.Need("plugin").Id();
            if (!plugins.Any(p => p.Enabled && p.Manifest.Id == plugin && p.Manifest.Provides.Contains(capability)))
                throw f.Need("plugin").Error("invalid_provider");
            return (capability, plugin);
        }, binding => binding.capability);
        return new(plugins, providers.ToImmutableDictionary(p => p.capability, p => p.plugin, StringComparer.Ordinal));
    }

    internal static PluginManifest ReadManifest(ProjectFiles files, string relative, Field? at = null) =>
        files.Manifest(relative, (doc, bytes) => Parse(files, doc) with
        {
            ManifestSha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes))
        }, at);

    private static PluginManifest Parse(ProjectFiles files, Field doc)
    {
        doc.Object("schemaVersion", "id", "displayName", "version", "minimumHostApi", "modules",
            "required", "optional", "provides", "requires", "assetRoots", "platforms", "license");
        int schema = doc.Schema(1, 2);
        string id = doc.Need("id").Id();
        var fallbacks = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        var required = Dependencies(doc.Child("required"));
        var optional = Dependencies(doc.Child("optional"), schema == 2 ? fallbacks : null);
        if (required.Length + optional.Length > ExtensionDescriptor.MaxDependencies)
            throw doc.Child("optional").Error("extension_dependency_budget");
        if (required.Select(d => d.Id).Intersect(optional.Select(d => d.Id)).Any())
            throw doc.Child("optional").Error("extension_dependency_duplicate");

        string prefix = doc.File[..(doc.File.LastIndexOf('/') + 1)];
        var roots = doc.Child("assetRoots").List(64, f =>
        {
            string relative = f.Text(1024);
            if (relative != "Assets" && !relative.StartsWith("Assets/", StringComparison.Ordinal))
                throw f.Error("asset_root");
            return files.DirectoryName(prefix + relative, f);
        }, s => s);
        return new(doc.File, id, doc.Need("displayName").Text(), doc.Need("version").Version(),
            doc.Need("minimumHostApi").Version(), doc.Need("modules").List(128, f => Module(f, schema), m => m.Id, 1),
            required, optional, doc.Child("provides").Ids(), doc.Child("requires").Ids(), roots,
            doc.Need("platforms").List(1, f => f.OneOf("Windows"), s => s, 1), doc.Need("license").Text())
            { Fallbacks = fallbacks.ToImmutable() };
    }

    private static ImmutableArray<ExtensionDependency> Dependencies(Field list,
        ImmutableDictionary<string, string>.Builder? fallbacks = null) =>
        list.List(ExtensionDescriptor.MaxDependencies, f =>
        {
            if (fallbacks is null) f.Object("id", "minimum", "maximum");
            else
            {
                f.Object("id", "minimum", "maximum", "fallback");
                fallbacks[f.Need("id").Id()] = f.Need("fallback").Id();
            }
            try { return new ExtensionDependency(f.Need("id").Id(), f.Need("minimum").Version(), f.Need("maximum").Version()); }
            catch (ExtensionRejectedException ex) { throw f.Error(ex.Code); }
        }, d => d.Id);

    private static ModuleManifest Module(Field f, int schema)
    {
        if (schema == 1) f.Object("id", "scope", "buildUnit", "dependencies", "contributions");
        else f.Object("id", "scope", "buildUnit", "dependencies", "contributions", "nativeAbi", "behaviours");
        var scope = f.Need("scope");
        if (!Enum.TryParse<ModuleScope>(scope.Text(), out var value) ||
            !Enum.IsDefined(value) || value.ToString() != scope.Text())
            throw scope.Error("invalid_module_scope");
        var abi = f.Child("nativeAbi");
        return new(f.Need("id").Id(), value, f.Need("buildUnit").Id(),
            f.Child("dependencies").Ids(128), f.Child("contributions").Ids(128))
        {
            NativeAbi = abi.Missing ? null : abi.Integer(1, 65535),
            Behaviours = f.Child("behaviours").List(128, b => b.Text(512), s => s)
        };
    }
}
