using System.Collections.Immutable;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed partial class ProjectChanges
{
    public ImmutableArray<string> Comparison { get; private set; } = [];

    // Model only. There is no output path or executable approval in this view.
    // Both closures use the same saved documents (or the proposed Demo overlay).
    public void CompareEditions()
    {
        CheckIdle();
        Cancel();
        var files = new Dictionary<string,byte[]>(StringComparer.Ordinal);
        var saved = project.Snapshot(project.Stamp,true,(path, bytes) => files[path] = bytes);
        CheckDomains(saved,ProjectChangeKind.AddDemo,files);
        Comparison = Compare(saved,files);
    }

    private ImmutableArray<string> Compare(PluginProjectSnapshot saved, Dictionary<string,byte[]> files)
    {
        IEnumerable<string> Describe(string id)
        {
            var diagnostics = new List<string>();
            ExportLibraries.Capture(saved,id,diagnostics);
            var levels = GameRenderInputs.Review(saved.Analysis,id,null,files,diagnostics,out var graphics);
            var plan = new ExportPlan(project.Root,saved.Revision,saved.Analysis,new(id,""),[],"",null,
                saved.Issues.Any(GameExportWorkspace.NeedsCompiler),diagnostics,levels,graphics);
            var p = plan.Profile;
            yield return $"入口    {p.StartupScene.Value}";
            yield return $"存档槽    {p.DataSlot}";
            yield return $"配置    {p.Configuration.Value}    /    {p.RuntimeMode.Value}    /    {p.Renderer.Value}";
            yield return $"名称    {p.Brand.Value.DisplayName}";
            foreach (var file in p.Scenes.Value) yield return "场景    " + file;
            foreach (var row in p.Levels)
            {
                yield return $"关卡    {row.Id}    →    {row.Scene}";
                foreach (var point in row.Checkpoints)
                    yield return $"检查点    {row.Id} / {point.Id}    →    {point.ObjectId:D}";
            }
            foreach (var path in p.DynamicAssets.Value) yield return "动态资源    " + path;
            foreach (var plugin in plan.Plugins) yield return $"插件    {plugin.Id} {plugin.Version}    ·    {plugin.Source} / {plugin.License}";
            foreach (var excluded in p.ExcludePlugins.Value) yield return "明确排除    " + excluded;
            foreach (var entry in plan.Closure.Providers) yield return $"提供者    {entry.Key}    ←    {entry.Value}";
            foreach (var unit in plan.Units) yield return "运行单元    " + unit.Id;
            foreach (var message in plan.Diagnostics) yield return "预检受阻    " + message;
            if (!plan.CanBuild) yield break;
            var graph = new CookGraph(plan, files);
            foreach (var item in graph.Assets) yield return $"资源    {item.Kind}    ·    {item.File}";
            foreach (var item in graph.Licenses) yield return $"许可    {item.Key}.license";
        }
        var release = Describe("release").ToHashSet(StringComparer.Ordinal);
        var demo = Describe("demo").ToHashSet(StringComparer.Ordinal);
        return [.. release.Except(demo).Select(x => "正式版    " + x),
            .. demo.Except(release).Select(x => "试玩版    " + x),
            .. release.Intersect(demo).Select(x => "共用       " + x)];
    }
}
