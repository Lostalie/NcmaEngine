using Ncma.Application;
using Ncma.Assets;
using Ncma.Editor.Services;

namespace Ncma.Editor.App;

// An editor window can display an authoring project without manufacturing a
// v1 project, discovering DLLs in Scripts or granting code execution.
internal sealed class EditorProject
{
    private readonly ProjectContext? runtime;
    internal AuthoringSession? Authoring { get; }
    internal string Root => Authoring?.Root ?? runtime!.Root;
    internal string StartupScenePath => Authoring?.ScenePath ?? runtime!.StartupScenePath;
    internal string? GameplayAssemblyPath => runtime?.GameplayAssemblyPath;
    internal EditorStartupSettings Configuration { get; }

    private EditorProject(ProjectContext context)
    {
        runtime = context;
        var c = context.Configuration;
        Configuration = new(c.ProjectId, c.Name, c.Renderer, c.PhysicsEnabled, c.Plugins.Length,
            c.SceneCamera, c.AssetPackage, c.ShaderPackages, c.PostProcessLibrary, c.UiPackage, c.ShadowLibrary);
    }

    private EditorProject(AuthoringSession authoring)
    {
        Authoring = authoring;
        Configuration = new(authoring.ProjectId, authoring.Name, authoring.Profile.Renderer.Value,
            authoring.Project.PhysicsEnabled.Value, 0);
    }

    public static implicit operator EditorProject(ProjectContext project) => new(project);

    internal static EditorProject Read(string path, string? expected = null)
    {
        int version = AuthoringSession.Schema(path);
        if (version == 1)
        {
            if (expected != null) throw new InvalidDataException("项目版本已变化，已拒绝加载程序集。");
            return new(ProjectContext.Load(path));
        }
        Ncma.Assets.Authoring.PrefabFiles.RecoverPending(path, () =>
            Ncma.Scene.Rendering.RenderPrefabPolicy.Create(Ncma.Runtime.CompositionRegistry.Build(
                global::Ncma.Characters.Generated.ComponentModule.Module)));
        var source = new AuthoringSession(path);
        if (expected != null && expected != source.StartupFingerprint)
        {
            source.Dispose();
            throw new InvalidDataException("打开前项目内容已变化，请重新选择。");
        }
        return new(source);
    }
}

internal sealed record EditorStartupSettings(Guid ProjectId, string Name, string Renderer, bool PhysicsEnabled,
    int PluginOverrides, Guid? SceneCamera = null, string? AssetPackage = null, ShaderPackageSelection? ShaderPackages = null,
    PostProcessLibraryReference? PostProcessLibrary = null, UiPackageReference? UiPackage = null,
    ShadowLibraryReference? ShadowLibrary = null);
