using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Assets;
using Ncma.Assets.Runtime;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Runtime;
using Ncma.Scene;
using Ncma.Scene.Rendering;
using Ncma.Assets.Authoring;
using Ncma.Ui;
using Ncma.Ui.Rendering;

internal static class ColdCookTests
{
    internal sealed class Fixture
    {
        internal readonly string Root;
        internal string Project => Path.Combine(Root, "Project/Game.ncmaproject");
        internal string Target => Path.Combine(Root, "输出 游戏");
        internal string Cache => Path.Combine(Root, "cache");
        internal readonly Guid Id = Guid.NewGuid(), Material = Guid.NewGuid();
        internal Fixture(string output)
        {
            Root = Path.Combine(output, "cold", Guid.NewGuid().ToString("N"));
            foreach (string dir in new[] { "Project/Scripts", "Project/Settings/BuildProfiles", "Project/Plugins/Flat", "Project/Assets", "cache" })
                Directory.CreateDirectory(Path.Combine(Root, dir));
            void Write(string file, object data) => File.WriteAllBytes(Path.Combine(Root, "Project", file),
                JsonSerializer.SerializeToUtf8Bytes(data));
            Write("Game.ncmaproject", new { schemaVersion = 2, projectId = Id, name = "演示", startupScene = "Main.ncmascene",
                pluginSettings = "Settings/Plugins.json", assetRoots = new[] { "Assets" } });
            string renderer = RuntimeRenderPlan.FlatPlugin;
            Write("Settings/Plugins.json", new { schemaVersion = 2, plugins = new[] {
                new { id = renderer, manifest = "Plugins/Flat/Flat.ncplugin", version = "1.0.0", enabled = true } } });
            Write("Plugins/Flat/Flat.ncplugin", new { schemaVersion = 2, id = renderer, displayName = "Flat", version = "1.0.0",
                minimumHostApi = "1.0.0", platforms = new[] { "Windows" }, license = "Project",
                provides = new[] { "render.view" }, modules = new[] { new { id = renderer, scope = "Runtime",
                    buildUnit = RuntimeRenderPlan.SharedUnit, nativeAbi = 1, contributions = new[] { "render.view" } } } });
            Write("Settings/BuildProfiles/Release.ncexport", new { schemaVersion = 2, profileId = "release", purpose = "Release",
                dynamicAssets = new[] { "Assets/Base.ncmaterial" } });
            // A material-only cook fixture still needs a valid view for Flat2D preflight.
            var doc = new SceneDocument("Cold cook", Registry(), SceneRenderValidation.RequireComposition);
            var obj = doc.CreateObject("测试");
            doc.SetComponent(obj, TransformData.Identity);
            var ui = UiDefinition.Create(Guid.NewGuid(),"Cold view");
            File.WriteAllBytes(Path.Combine(Root,"Project/Assets/Cold.ncmaui"),UiCodec.Encode(ui));
            var package = RuntimeUiPackage.Encode(Id,1,ui,[],[]);
            doc.SetComponent(obj,SceneUiData.From(UiPackageGenerationStore.Reference(Id,ui.AssetId,1,CookGraph.Hash(package))));
            File.WriteAllBytes(Path.Combine(Root, "Project/Main.ncmascene"), doc.CaptureBytes());
            File.WriteAllBytes(Path.Combine(Root, "Project/Assets/Base.ncmaterial"), MaterialCodec.Encode(MaterialDefinition.Default(Material)));
            File.WriteAllText(Path.Combine(Root, "Project/Assets/NotSelected.txt"), "excluded");
        }

        internal string Fresh() => Directory.CreateDirectory(Path.Combine(Root, Guid.NewGuid().ToString("N"))).FullName;
    }

    private static ComponentRegistry Registry() =>
        CompositionRegistry.Build(global::Ncma.Scene.Rendering.Generated.ComponentModule.Module);

    private static void Check(bool ok)
    {
        if (!ok) throw new Exception("Cook invariant failed.");
    }

    internal static IEnumerable<(string, Action)> Cases(string output)
    {
        yield return ("strict source-free cook uses selected roots, reopens and reproduces bytes", () =>
        {
            var f = new Fixture(output);
            var host = new GameExportWorkspace(f.Project);
            var options = new ExportOptions("release", f.Target);
            string[] Cook()
            {
                var plan = host.Preflight(options);
                Check(plan.CanBuild && host.SelectedAssets.Length == 2 && host.SelectedAssets.Single(a=>a.Kind!="Ui").Id == f.Material);
                var inputs = host.Consume(plan, plan.Hash);
                var product = f.Fresh();
                var result = new GameCooker(plan, inputs, new(null, null), default)
                    .Run(f.Fresh(), f.Cache, product, Registry(), s => Check(s.Objects.Length == 1));
                var scene = result.Scenes.Single();
                Check(RuntimeSceneImage.Read(File.ReadAllBytes(Path.Combine(product, scene.File)), scene.Sha256,
                    Registry()).ObjectCount == 1);
                using var packs = RuntimePackageSet.Prepare(product, f.Id, [new(new(f.Material), AssetKind.Material)],
                    result.PackageIndexHash);
                using var lease = packs.AcquireLease();
                Check(lease.List().Single().Id == f.Material && !Directory.Exists(f.Target) && result.Resources is [{ Kind: "Ui" }]);
                return Directory.EnumerateFiles(product, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
                    .Select(p => Path.GetRelativePath(product, p) + ":" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p)))).ToArray();
            }
            Check(Cook().SequenceEqual(Cook()) && !Directory.Exists(Path.Combine(f.Root, "Project/out")));
        });
        yield return ("cache hit verifies reviewed digest; damaged object is retained and superseded", () =>
        {
            var f = new Fixture(output);
            byte[] original = [7, 8, 9];
            int builds = 0;
            string hash = CookGraph.Hash(original);
            CookCacheEntry Read(int quality)
            {
                var cache = new CookCache(f.Cache);
                byte[] bytes = cache.Get("Hero.fbx", new { source = hash, quality }, hash, 1024,
                    () => { builds++; return original; }, default);
                Check(bytes.SequenceEqual(original));
                return cache.Entries.Single();
            }
            Check(!Read(0).Hit && Read(0).Hit && builds == 1);
            string bad = Directory.EnumerateFiles(f.Cache).Single();
            File.WriteAllBytes(bad, [9, 8, 7]);
            Check(Read(0) is { Hit: false, Isolated: 1 } && Read(0) is { Hit: true, Isolated: 1 });
            Check(File.ReadAllBytes(bad)[0] == 9 && !Read(1).Hit && builds == 3);
        });
        yield return ("stale disk and forged plan hashes never yield an executable capture", () =>
        {
            var f = new Fixture(output);
            var host = new GameExportWorkspace(f.Project);
            var plan = host.Preflight(new("release", f.Target));
            try { host.Consume(plan, new string('F', 64)); throw new Exception("forged approval"); }
            catch (InvalidOperationException e) when (e.Message == "export_review_invalid") { }
            File.AppendAllText(Path.Combine(f.Root, "Project/Assets/NotSelected.txt"), "changed");
            try { host.Consume(plan, plan.Hash); throw new Exception("stale approval"); }
            catch (InvalidOperationException e) when (e.Message == "export_inputs_changed") { }
            Check(host.Plan is null && !Directory.Exists(f.Target));
        });
    }
}
