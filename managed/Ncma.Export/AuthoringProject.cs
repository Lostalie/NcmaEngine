using System.Collections.Immutable;
using Ncma.Extensions;

namespace Ncma.Export;

/// <summary>V2 authoring inputs only. V1 runtime projects keep using ProjectContext.Load.</summary>
public sealed class AuthoringProject
{
    private readonly ProjectFiles files;
    public string File => files.ProjectFile;
    public Guid ProjectId { get; }
    public string Name { get; }
    public string StartupScene { get; }
    public ImmutableArray<string> Scenes { get; }
    public ImmutableArray<string> AssetRoots { get; }
    public Setting<string> ScriptRoot { get; }
    public Setting<bool> PhysicsEnabled { get; }
    public PluginSelection Selection { get; }

    internal ImmutableArray<PluginUse> SceneUses { get; }
    internal Scene.SceneDocumentSnapshot CaptureScene(string relative) => files.CaptureScene(relative);

    public static AuthoringProject Load(string projectFile, params PluginCandidate[] candidates)
        => Load(new ProjectFiles(projectFile), candidates);

    internal static AuthoringProject Load(ProjectFiles files, params PluginCandidate[] candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        if (candidates.Length > ExtensionPlan.MaxExtensions || candidates.Any(c => c is null))
            throw new ArgumentException("Invalid local plugin catalog.");
        return files.Manifest(files.ProjectFile, f => new AuthoringProject(files, f, candidates));
    }

    private AuthoringProject(ProjectFiles files, Field project, PluginCandidate[] candidates)
    {
        this.files = files;
        project.Object("schemaVersion", "projectId", "name", "startupScene", "scenes",
            "assetRoots", "scriptRoot", "physicsEnabled", "pluginSettings");
        project.Schema(2);
        var id = project.Need("projectId");
        if (!Guid.TryParseExact(id.Text(), "D", out var guid) || guid == Guid.Empty)
            throw id.Error("invalid_project_id");
        ProjectId = guid;
        Name = project.Need("name").Text();
        var script = project.Child("scriptRoot");
        string root = script.Missing ? "Scripts" : script.Text(1024);
        if (root != "Scripts" && !root.StartsWith("Scripts/", StringComparison.Ordinal))
            throw script.Error("script_root");
        ScriptRoot = new(files.DirectoryName(root, script), script.Missing ? ValueOrigin.Default : ValueOrigin.Project);
        var physics = project.Child("physicsEnabled");
        PhysicsEnabled = physics.Missing ? new(false, ValueOrigin.Default) : new(physics.Boolean(), ValueOrigin.Project);

        var settings = project.Child("pluginSettings");
        Selection = settings.Missing ? new([], ImmutableDictionary<string, string>.Empty)
            : files.Manifest(settings.OneOf("Settings/Plugins.json"), f => PluginReader.Read(files, f, candidates), settings);
        var index = new ScenePluginIndex(Selection);
        string ReadScene(Field scene) => files.Scene(scene, index.Collect);
        var entry = project.Need("startupScene");
        StartupScene = entry.Text(1024);
        var scenes = project.Child("scenes");
        Scenes = scenes.Missing ? [ReadScene(entry)] : scenes.List(128, ReadScene, s => s, 1);
        SceneUses = index.Freeze();
        if (!Scenes.Contains(StartupScene)) throw entry.Error("entry_not_selected");
        AssetRoots = project.Child("assetRoots").List(64, f =>
        {
            string path = f.Text(1024);
            if (path != "Assets" && !path.StartsWith("Assets/", StringComparison.Ordinal))
                throw f.Error("asset_root");
            return files.DirectoryName(path, f);
        }, x => x);

    }

    internal IEnumerable<BuildProfile> Profiles()
    {
        var paths = files.ProfileFiles();
        if (paths.Length == 0 && files.UseDefaultRelease)
        {
            // An ephemeral preset only for the build dialog. Never materialize a settings file on preview.
            yield return ParseProfile(new("<default-release>", "$", System.Text.Json.JsonSerializer.SerializeToElement(
                new { schemaVersion = 2, purpose = "Release", profileId = "release" })));
        }
        foreach (var path in paths) yield return ReadProfile(path);
    }

    internal void VerifyUseFile(PluginUse use)
    {
        if (string.IsNullOrWhiteSpace(use.File)) throw new ArgumentException("Missing plugin reference path.");
        var at = new Field(use.File, use.Field, default);
        if (use.Kind == UseKind.Asset && Scenes.Contains(use.File)) return;
        IEnumerable<string> roots = use.Kind == UseKind.Script ? [ScriptRoot.Value] :
            AssetRoots.Concat(Selection.Plugins.Where(p => p.Source == PluginSource.Project).SelectMany(p => p.Manifest.AssetRoots));
        files.CheckAsset(use.File, at, roots);
    }

    public BuildProfile ReadProfile(string relativeFile)
    {
        if (string.IsNullOrWhiteSpace(relativeFile) ||
            !relativeFile.StartsWith("Settings/BuildProfiles/", StringComparison.Ordinal) ||
            relativeFile.Count(c => c == '/') != 2 ||
            !relativeFile.EndsWith(".ncexport", StringComparison.Ordinal))
            throw new ManifestException(relativeFile, "$", "profile_path");
        return files.Manifest(relativeFile, ParseProfile);
    }

    private BuildProfile ParseProfile(Field profile)
    {
        int schema = profile.Schema(1, 2, 3);
        string[] fields = ["schemaVersion", "profileId", "platform", "rid", "renderer", "configuration", "runtimeMode", "quality",
            "startupScene", "scenes", "assetRoots", "dynamicAssets", "plugins", "excludePlugins", "window", "brand"];
        if (schema >= 2) fields = [.. fields, "purpose", "referenceProfile", "icon"];
        profile.Object(schema == 3 ? [.. fields, "levels"] : fields);
        var profileId = profile.Need("profileId").Id();
        var purpose = ProfilePolicy.Purpose(profile, schema, profileId);
        Setting<T> Get<T>(string key, T fallback, Func<Field, T> parse, ValueOrigin from = ValueOrigin.Default)
        {
            var field = profile.Child(key);
            return field.Missing ? new(fallback, from) : new(parse(field), ValueOrigin.Profile);
        }
        Setting<ImmutableArray<string>> Subset(string key, ImmutableArray<string> allowed, int min = 0) =>
            Get(key, allowed, list => list.List(allowed.Length, x =>
            {
                string item = x.Text(1024);
                return allowed.Contains(item) ? item : throw x.Error("outside_project");
            }, x => x, min), ValueOrigin.Project);

        var scenes = Subset("scenes", Scenes, 1);
        var entry = Get("startupScene", StartupScene, f => f.Text(1024), ValueOrigin.Project);
        if (!scenes.Value.Contains(entry.Value))
            throw profile.Child("startupScene").Error("entry_not_selected");
        var roots = Subset("assetRoots", AssetRoots);
        var assets = Get("dynamicAssets", ImmutableArray<string>.Empty,
            list => list.List(256, f => files.Asset(f, roots.Value), s => s));
        var enabled = Selection.Plugins.Where(c => c.Enabled).Select(c => c.Manifest.Id).ToImmutableArray();
        var excluded = Get("excludePlugins", ImmutableArray<string>.Empty, list =>
            list.List(ExtensionPlan.MaxExtensions, f =>
            {
                var id = f.Id();
                return Selection.Plugins.Any(p => p.Manifest.Id == id) ? id : throw f.Error("unknown_plugin");
            }, s => s));
        var plugins = Get("plugins", enabled.Where(id => !excluded.Value.Contains(id)).ToImmutableArray(),
            list => list.List(ExtensionPlan.MaxExtensions, f =>
            {
                var id = f.Id();
                if (!enabled.Contains(id)) throw f.Error("plugin_not_enabled");
                if (excluded.Value.Contains(id)) throw f.Error("plugin_excluded");
                return id;
            }, s => s), ValueOrigin.Project);

        string? icon = null;
        if (!profile.Child("icon").Missing)
        {
            icon = files.Asset(profile.Child("icon"), roots.Value);
            if (!icon.EndsWith(".ico", StringComparison.Ordinal)) throw profile.Child("icon").Error("icon_format");
        }
        var result = new BuildProfile(profile.File, ProjectId, profileId,
            Get("platform", "Windows", f => f.OneOf("Windows")),
            Get("rid", "win-x64", f => f.OneOf("win-x64")),
            Get("renderer", "Direct3D11", f => f.OneOf("Direct3D11", "Vulkan", "OpenGL")),
            Get("configuration", "Release", f => f.OneOf("Release", "Debug")),
            Get("runtimeMode", purpose == BuildPurpose.Development ? "FrameworkDependent" : "SelfContained",
                f => f.OneOf("FrameworkDependent", "SelfContained")),
            Get("quality", purpose == BuildPurpose.LowSpec ? "Low" : "High", f => f.OneOf("High", "Medium", "Low")),
            entry, scenes, roots, assets, plugins, excluded,
            Get("window", new WindowSettings(1280, 720, false), f =>
            {
                f.Object("width", "height", "fullscreen");
                return new(f.Need("width").Integer(1, 16384), f.Need("height").Integer(1, 16384),
                    f.Need("fullscreen").Boolean());
            }),
            Get("brand", new GameBrand(Name, new(1, 0, 0)), f =>
            {
                f.Object("displayName", "version");
                return new(f.Need("displayName").Text(), f.Need("version").Version());
            })) {
                Purpose = purpose, Icon = icon,
                Levels = schema == 3 ? LevelCatalog.Read(profile.Need("levels"), scenes.Value, CaptureScene) : [],
                ReferenceProfile = !profile.Child("referenceProfile").Missing ? profile.Child("referenceProfile").Id() :
                    purpose == BuildPurpose.LowSpec ? "release" : null
            };
        if (schema >= 2) ProfilePolicy.Validate(profile, result, StartupScene);
        return result;
    }
}
