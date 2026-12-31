using System.Text.Json;
using Ncma.Application;
using Ncma.Export;
using Ncma.Rendering;
using Ncma.Runtime;

internal static partial class WindowsGameTests
{
    // Inputs are always the reviewed kits and the sealed products. Deliberate
    // corruption is confined to a new copy or a new in-memory value.
    private static void GraphicsRefusals(string sample,string sdk,string probes,string evidence)
    {
        string output=Path.Combine(sample,evidence);
        if (Directory.Exists(output)) throw new IOException("fresh graphics refusal directory required");
        Directory.CreateDirectory(output);
        var receipts=new List<object>();
        void Refuse(string test,Action operation,params string[] expected)
        {
            try { operation(); }
            catch (Exception error) when (error is InvalidDataException or DirectoryNotFoundException &&
                expected.Any(id=>error.Message.StartsWith(id,StringComparison.Ordinal)))
            {
                receipts.Add(new {test,diagnostic=error.Message});
                return;
            }
            throw new InvalidDataException("graphics test was accepted: "+test);
        }

        const string renderer="plugins/NcmaRenderer.dll";
        const string ui="assets/shaders/Flat2D-0-0.ncshader";
        var apis=Enum.GetValues<GraphicsBackend>();
        var kits=apis.ToDictionary(api=>api,api=>WindowsGameSdk.Open(sdk,Path.Combine(sample,"Source"),
            Path.Combine(sample,api.Key(),"Game"),api));
        foreach(var api in apis)
        {
            string dir=Path.Combine(sample,api.Key());
            var test=JsonSerializer.Deserialize<GraphicsCase>(File.ReadAllBytes(Path.Combine(dir,"case.json")))!;
            string root=Path.Combine(dir,"Portable");
            var product=GamePayload.Verify(root,test.Project,test.Profile,test.Identity);
            var inventory=product.Files.ToDictionary(p=>p.Path,StringComparer.Ordinal);
            byte[] bytes=File.ReadAllBytes(Path.Combine(root,GameContent.FileName));
            var content=GameContent.Read(bytes,inventory[GameContent.FileName].Sha256,product);
            var kit=kits[api];
            Check(content.Backend==api && test.Backend==api && content.Encode().AsSpan().SequenceEqual(bytes) &&
                inventory[renderer].Sha256==CookGraph.Hash(kit.Files[renderer]) &&
                inventory[ui].Sha256==CookGraph.Hash(kit.Files[ui]), "verified source and kit");

            Refuse($"{api} unbuilt",()=>WindowsGameSdk.Open(Path.Combine(output,"absent"),Path.Combine(sample,"Source"),dir,api),
                "export_sdk_backend_missing");
            Refuse($"{api} test DLL",()=>GameNativeImports.Verify("NcmaRenderer.dll",
                File.ReadAllBytes(Path.Combine(probes,api.ToString(),"NcmaRenderer.dll")),api),"export_sdk_test_renderer");
            foreach (var other in apis.Where(b=>b!=api))
            {
                Refuse($"{api} renderer from {other}",()=>GameNativeImports.Verify("NcmaRenderer.dll",
                    kits[other].Files[renderer],api),"export_sdk_native_dependency:","export_sdk_renderer_imports:");
                // Substitute the entire foreign shader set with valid internal hashes,
                // not just a broken file. Backend and profile must still match.
                Refuse($"{api} programs from {other}",()=>ShaderInventory.Check(api,kits[other].Files),
                    "shader_inventory_program:");
            }
            string variant=test.Scene.Flat ? ui : "assets/shadows/High-Scene3D-1.ncshader";
            var subset=kit.Files.Where(p=>p.Key!=variant).ToDictionary(p=>p.Key,p=>p.Value);
            Refuse($"{api} missing variant",()=>ShaderInventory.Check(api,subset),$"shader_inventory_file:{api}:{variant}");
            var extra=kit.Files.ToDictionary(p=>p.Key,p=>p.Value);
            extra.Add("assets/shaders/unselected.ncshader",kit.Files[ui]);
            Refuse($"{api} extra program",()=>ShaderInventory.Check(api,extra),"shader_inventory_closure:");
            if (content.Graphics is { } link)
            {
                void Mismatch(string reason,GameGraphicsLink? value) => Refuse($"{api} {reason}",
                    ()=>(content with { Graphics=value }).Encode(),"game_graphics_link");
                Mismatch("no backend",null);
                Mismatch("unknown",link with { Renderer="Unknown" });
                Mismatch("other API",link with { Renderer=api==GraphicsBackend.Vulkan ? "OpenGL" : "Vulkan" });
                Mismatch("foreign provider",link with { Provider="ncma.render.missing" });
                Mismatch("DX11 recipe",link with { Recipe=GraphicsBackend.Direct3D11.WindowsRecipe() });
                Mismatch("DX11 unit",link with { BuildUnit="ncma.render.dx11" });
                Mismatch("missing features",link with { Required=0 });
                Mismatch("changed programs",link with { Programs=new string('0',64) });
                Mismatch("loader identity",link with { RuntimeHash=new string('0',64) });
                Refuse($"{api} legacy schema",()=>(content with { Schema=2 }).Encode(),"game_graphics_link");
            }
            else Refuse($"{api} portable schema",()=>(content with { Schema=4 }).Encode(),"game_graphics_link");

            string damaged=Directory.CreateDirectory(Path.Combine(output,"copy-"+api.Key())).FullName;
            void Copy(string file)
            {
                string dest=Path.Combine(damaged,file);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(Path.Combine(root,file),dest);
            }
            void Changed(string issue) => Refuse($"{api} {issue}",()=>
                GamePayload.Verify(damaged,test.Project,test.Profile,test.Identity),"payload_inventory_changed");
            Copy(GamePayload.IndexName);
            foreach(var entry in product.Files)
                if (entry.Path!=variant && entry.Path!=GameGraphicsLink.Loader) Copy(entry.Path);
            Changed("removed variant");
            Copy(variant);
            if (api==GraphicsBackend.Vulkan)
            {
                Changed("removed loader");
                Copy(GameGraphicsLink.Loader);
            }
            Check(GamePayload.Verify(damaged,test.Project,test.Profile,test.Identity).Identity==product.Identity,"copy control");
            foreach (var path in new[] { ui,renderer,GameContent.FileName })
            {
                string file=Path.Combine(damaged,path);
                byte[] backup=File.ReadAllBytes(file);
                if (path==GameContent.FileName)
                {
                    byte[] bad=backup.ToArray();
                    bad[bad.Length/2]^=1;
                    File.WriteAllBytes(file,bad);
                }
                else File.WriteAllBytes(file,kits[apis.First(a=>a!=api)].Files[path]);
                Changed("replaced "+path);
                File.WriteAllBytes(file,backup);
            }
            _=GamePayload.Verify(damaged,test.Project,test.Profile,test.Identity);
            _=GamePayload.Verify(root,test.Project,test.Profile,test.Identity);
            _=GamePayload.Verify(Path.Combine(dir,"Game"),test.Project,test.Profile,test.Identity);
        }
        File.WriteAllBytes(Path.Combine(output,"refusals.json"),JsonSerializer.SerializeToUtf8Bytes(receipts));
        Console.WriteLine($"PASS graphics refusals {receipts.Count}, restored copies and installed games");
    }
}
