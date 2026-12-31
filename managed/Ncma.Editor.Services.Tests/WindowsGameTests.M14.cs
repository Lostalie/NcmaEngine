using System.Diagnostics;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;
using Ncma.Player.App;
using Ncma.Runtime;

internal static partial class WindowsGameTests
{
    private sealed record GraphicsCase(ReplayScene Scene, Guid Project, string Profile, GraphicsBackend Backend,
        string Identity, string Source, string Toolchain);

    internal static int GraphicsMatrix(string[] args)
    {
        if (args.Length < 2) return 2;
        string repo = Directory.GetCurrentDirectory();
        string dir = Path.GetFullPath(args[1]);
        if (!dir.StartsWith(Path.Combine(repo,"out") + Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) return 2;
        try
        {
            if (args is ["--m14-export",_,var sdk,var feed,"Console" or "Guard",var mode] &&
                mode is "FrameworkDependent" or "SelfContained")
            {
                if (Directory.Exists(dir)) throw new IOException("fresh_m14_directory");
                Directory.CreateDirectory(dir);
                ExportGraphicsCases(repo,dir,args[4]=="Console",mode,new(Path.GetFullPath(sdk),Path.GetFullPath(feed)));
                return 0;
            }
            if (args is ["--m14-refuse",_,var kits,var probes,var evidence])
            {
                GamePayload.RequireSegment(evidence);
                GraphicsRefusals(dir,Path.GetFullPath(kits),Path.GetFullPath(probes),evidence);
                return 0;
            }
            if (args.Length != 3) return 2;
            var test = JsonSerializer.Deserialize<GraphicsCase>(File.ReadAllBytes(Path.Combine(dir,"case.json")))!;
            Check(test.Scene.Base == dir, "test case moved");
            string root = Path.Combine(dir,"Portable");
            var product = GamePayload.Verify(root,test.Project,test.Profile,test.Identity);
            if (args[0] == "--m14-soak")
            {
                GamePayload.RequireSegment(args[2]);
                RunRelocated(Path.Combine(dir,args[2]),test.Project,test.Profile,product,root,Slot(test.Project,false,dir),
                    true,(_,_)=>{},_=>{},resume:true,probeScratch:dir);
                return 0;
            }
            if (args[0] != "--m14-replay") return 2;
            var script = product.Files.Single(f => f.Path=="Game.Logic.dll");
            var bytes = File.ReadAllBytes(Path.Combine(root,script.Path));
            Check(CookGraph.Hash(bytes)==script.Sha256,"replay script changed");
            using var source = new MemoryStream(bytes,writable:false);
            var linked = AssemblyLoadContext.Default.LoadFromStream(source);
            var link = new ShippingLink(product.Files.Single(f=>f.Path==GameContent.FileName).Sha256,
                [linked],[global::NcmaPlayer.Generated.ComponentModule.Module]);
            ReplayGraphics(test,product,root,link,args[2]);
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    private static string Slot(Guid project, bool preview, string? scratch = null) => Path.Combine(
        scratch == null ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) :
            GamePayload.IsolatedProbeDirectory(scratch,project),"NcmaGames",
        preview ? "Previews" : "",project.ToString("N"),"game");

    private static void ExportGraphicsCases(string repo, string output, bool flat, string mode, WindowsGameTools tools)
    {
        var project = new Example(repo,output,tools.Kit,flat,false,levels:true);
        string author = Path.GetDirectoryName(project.Project)!;
        string settings = Path.Combine(author,"Settings","BuildProfiles");
        string Snapshot() => CookGraph.Hash(JsonSerializer.SerializeToUtf8Bytes(
            Directory.GetFiles(author,"*",SearchOption.AllDirectories).Order(StringComparer.Ordinal)
                .Select(f => new { file=Path.GetRelativePath(author,f), sha256=CookGraph.Hash(File.ReadAllBytes(f)) })));
        var workspace = new GameExportWorkspace(project.Project);
        var original = SamplePlan(workspace,project,mode);
        Check(original.Render.Backend==GraphicsBackend.Direct3D11 && original.TargetRecipe==ExportPlan.Recipe &&
            original.Render.BuildUnit==RuntimeRenderPlan.SharedUnit && !original.Render.RequiresMigration,"implicit DX11");
        string old = Snapshot();
        foreach (var api in new[] { GraphicsBackend.Vulkan, GraphicsBackend.OpenGL })
        {
            var options=original.Options with { Renderer=api.ToString() };
            var preview=workspace.Preflight(options);
            Check(!preview.CanBuild && preview.Render.RequiresMigration &&
                preview.Diagnostics.Any(s => s.StartsWith("render_provider_migration_required:",StringComparison.Ordinal)), "migration review");
            var adapted=workspace.Preflight(options with { UseNeutralView=true });
            Check(adapted.CanBuild && adapted.Render.Backend==api && adapted.InputHash==original.InputHash &&
                adapted.RecipeHash!=original.RecipeHash && adapted.Hash!=preview.Hash && !Directory.Exists(project.Target),
                "read-only migration and API identity");
        }
        Check(Snapshot()==old,"authoring data changed by migration preview");

        // Only the newly generated test fixture is upgraded. No real project is rewritten by export.
        void Edit(string relative, Action<JsonNode> change)
        {
            string file=Path.Combine(author,relative);
            var data=JsonNode.Parse(File.ReadAllBytes(file))!;
            change(data);
            File.WriteAllText(file,data.ToJsonString());
        }
        Edit("Plugins/View/View.ncplugin", n => {
            n["version"]="1.1.0"; n["modules"]![0]!["buildUnit"]=RuntimeRenderPlan.NeutralUnit;
        });
        Edit("Settings/Plugins.json", n => n["plugins"]![0]!["version"]="1.1.0");
        foreach (var api in new[] { GraphicsBackend.Vulkan, GraphicsBackend.OpenGL })
        {
            var data=JsonNode.Parse(File.ReadAllBytes(Path.Combine(settings,"Release.ncexport")))!;
            data["profileId"]="release-"+api.Key();
            data["renderer"]=api.ToString();
            File.WriteAllText(Path.Combine(settings,$"Release{api}.ncexport"),data.ToJsonString());
        }
        string before=Snapshot();
        void NoUserData() => Check(!Directory.Exists(Slot(project.ProjectId,false)) &&
            !Directory.Exists(Slot(project.ProjectId,true)), "external save identity changed");
        NoUserData();
        string? input=null, sceneContent=null;
        var recipes=new HashSet<string>();
        foreach (var api in Enum.GetValues<GraphicsBackend>())
        {
            bool dx=api==GraphicsBackend.Direct3D11;
            string profile=dx ? "release" : "release-"+api.Key();
            string dir=Directory.CreateDirectory(Path.Combine(output,api.Key())).FullName;
            string target=Path.Combine(dir,"Game");
            Directory.CreateDirectory(Path.Combine(dir,"NcmaProbe-" + project.ProjectId.ToString("N")));
            string user=Slot(project.ProjectId,false,dir), progress=Slot(project.ProjectId,true,dir);
            Check(!Directory.Exists(user) && !Directory.Exists(progress),"fresh save identity");
            var session=new GameExportWorkspace(project.Project) { ProbeScratch=dir };
            var plan=session.Preflight(new(profile,target,DisplayName:project.Label,RuntimeMode:mode));
            Check(plan.CanBuild && !plan.Render.RequiresMigration && plan.Render.Backend==api &&
                plan.TargetRecipe==api.WindowsRecipe() && plan.Render.BuildUnit=="ncma.render."+api.Key() &&
                plan.Units.Count(u => u.Id==plan.Render.BuildUnit)==1 && recipes.Add(plan.RecipeHash) &&
                (input??=plan.InputHash)==plan.InputHash &&
                plan.Graphics.Length==2 && plan.Graphics.Any(g=>g.Skinning)!=flat && !Directory.Exists(target),
                "profile identity " + string.Join(", ",plan.Diagnostics));
            var review=session.ReviewOffline(tools);
            var selected=review.Graphics.Files.Where(f=>f.Path.EndsWith(".ncshader",StringComparison.Ordinal)).Select(f=>f.Path).ToHashSet();
            var expected=new HashSet<string> { "assets/shaders/Flat2D-0-0.ncshader" };
            if (!flat)
            {
                // Guard uses the High shadow library. Its signed index links both profiles,
                // both skin layouts and both ordinary shadow choices.
                Check(plan.Graphics.Any(g=>g.HighShadows),"guard shadow library");
                foreach (var variant in new[] { "Scene3D", "SceneEnvironment" })
                    foreach (int skin in new[] { 0,1 })
                    {
                        expected.Add($"assets/shadows/High-{variant}-{skin}.ncshader");
                        foreach (int shadow in new[] { 0,1 })
                            expected.Add($"assets/shaders/{variant}-{shadow}-{skin}.ncshader");
                    }
            }
            Check(!Directory.Exists(target) && selected.SetEquals(expected),"graphics preflight " +
                string.Join(",",selected) + " required " + string.Join(",",expected));
            Console.WriteLine($"M14 {api} {project.Label} plan={plan.Hash} directory={dir}");
            var staged=Build(session,plan,tools);
            var product=ExportTransaction.Candidate(staged,staged.Staging);
            var game=GameContent.Read(File.ReadAllBytes(Path.Combine(staged.Staging,GameContent.FileName)),staged.Artifact!.Manifest,product);
            Check(game.Schema==(dx?2:4) && game.Backend==api && game.Identity.ProjectId==project.ProjectId &&
                game.Identity.PlanHash==plan.Hash && game.Identity.DataSlot=="game" && game.Levels?.Length==2 &&
                (dx ? game.Graphics==null : game.Graphics?.Programs==review.Graphics.Programs) &&
                product.Files.All(p=>!DevelopmentOnly(p.Path)) && !product.Modules.Any(DevelopmentOnly) &&
                product.Files.Any(p=>p.Path=="coreclr.dll")==(mode=="SelfContained"),"package scope");
            var packaged=product.Files.ToDictionary(f=>f.Path,StringComparer.Ordinal);
            Check(review.Graphics.Files.All(item=>packaged.TryGetValue(item.Path,out var f) && f.Sha256==item.Sha256) &&
                packaged.ContainsKey(GameGraphicsLink.Loader)==(api==GraphicsBackend.Vulkan) &&
                packaged.ContainsKey(GameGraphicsLink.Notice)==(api==GraphicsBackend.Vulkan) &&
                !packaged.Keys.Any(k=>k.Contains("backends/",StringComparison.OrdinalIgnoreCase) ||
                    Path.GetFileName(k) is "NcmaGui.dll" or "dxcompiler.dll" or "VkLayer_khronos_validation.dll") &&
                packaged.ContainsKey("plugins/NcmaAnimationKernel.dll")!=flat &&
                (!flat || game.Shaders.Packages is [{ Profile:"Flat2D" }]),"single backend and view");
            string identity=CookGraph.Hash(JsonSerializer.SerializeToUtf8Bytes(new
                {game.Scenes,game.Resources,game.PackagesHash,game.Levels,game.Scripts,game.Entry,game.Display}));
            Check((sceneContent??=identity)==identity,"same playable content");
            var trial=Trial(session,staged,progress,TrialAction.New,
                Path.Combine(dir,"trial.json"));
            Check(trial.Passed && trial.Graphics?.Actual==api.ToString() && !Directory.Exists(user),
                "isolated trial " + JsonSerializer.Serialize(trial));
            var receipt=session.InstallAndVerify(session.ReviewInstall(staged),default).GetAwaiter().GetResult();
            Console.WriteLine(JsonSerializer.Serialize(new { receipt.Step,receipt.Diagnostic,receipt.CandidateRun,receipt.InstalledRun }));
            Check(receipt.Step==ExportStep.Completed && receipt.CandidateRun?.Passed==true &&
                receipt.InstalledRun?.Passed==true && receipt.InstalledRun.Graphics?.Actual==api.ToString(),"two-location startup");
            try
            {
                session.Archive(receipt,new CancellationToken(true)).GetAwaiter().GetResult();
                throw new InvalidDataException("cancelled archive was accepted");
            }
            catch (OperationCanceledException) { }
            Check(GamePayload.Verify(target,project.ProjectId,profile).Identity==product.Identity,
                "cancelled ZIP changed installed game");
            var zip=session.Archive(receipt,default).GetAwaiter().GetResult();
            string portable=Directory.CreateDirectory(Path.Combine(dir,"Portable")).FullName;
            using (var source=File.OpenRead(zip.Zip))
            {
                Check(Convert.ToHexString(SHA256.HashData(source))==zip.Sha256,"ZIP changed");
                source.Position=0;
                GameArchiveWriter.Extract(source,product,portable,default);
            }
            Check(GamePayload.Verify(portable,project.ProjectId,profile).Identity==product.Identity,"ZIP identity");
            var snapshot=new GraphicsCase(ReplayScene.From(project) with { Base=dir },project.ProjectId,profile,api,
                product.Identity,before,review.Tools.Fingerprint);
            File.WriteAllBytes(Path.Combine(dir,"case.json"),JsonSerializer.SerializeToUtf8Bytes(snapshot));
            File.WriteAllBytes(Path.Combine(dir,"export.json"),JsonSerializer.SerializeToUtf8Bytes(new {
                input,sceneContent,plan.Hash,plan.TargetRecipe,plan.RecipeHash,plan.Graphics,plan.Modules,plan.Units,
                sdk=review.Tools,selection=review.Graphics,game,receipt,zip,trial
            }));
            // Keep only the owned, generated source away from the standalone probe, then restore it.
            string held=Path.Combine(project.Base,"author-unavailable");
            if (Path.GetFullPath(author)!=Path.Combine(project.Base,"Source") ||
                (File.GetAttributes(author)&FileAttributes.ReparsePoint)!=0 || Directory.Exists(held) || File.Exists(held))
                throw new IOException("unexpected generated source");
            Directory.Move(author,held);
            try
            {
                RunRelocated(dir,project.ProjectId,profile,product,portable,user,false,(report,_) =>
                {
                    CheckModules(report,dir);
                    var segments=report.GetProperty("route").GetProperty("segments");
                    Check(segments.GetArrayLength()==2 && segments[1].GetProperty("level").GetString()==project.Level &&
                        segments[1].GetProperty("ticks").GetUInt64()>0,"independent gameplay");
                },_=>{},probeScratch:dir);
            }
            finally { Directory.Move(held,author); }
            NoUserData();
            Check(before==Snapshot(),"publication changed source");
            Console.WriteLine($"PASS {profile} {zip.Bytes} bytes, {product.Identity}, {zip.Zip}");
        }
    }

    private static void ReplayGraphics(GraphicsCase test, GamePayload product, string root, ShippingLink link, string kind)
    {
        if (kind.Split('-') is ["plain" or "profile" or "validation" or "debugprofile", var run, "0" or "1"] &&
            run.Length is > 0 and <= 5 && run.All(char.IsAsciiDigit))
        {
            MeasureGraphics(test,product,root,link,kind);
            return;
        }
        string trial=kind;
        if (kind.Split('-') is ["transition" or "short" or "endurance", var attempt] &&
            attempt.Length is > 0 and <= 4 && attempt.All(char.IsAsciiDigit)) kind=kind.Split('-')[0];
        if (kind is not ("capture" or "repeat" or "cycles" or "cycleprofile" or "rebuild" or
            "transition" or "short" or "endurance")) throw new ArgumentException("replay mode");
        bool capture=kind=="capture";
        string directory=Path.Combine(test.Scene.Base,capture ? "route-0" : trial);
        if (Directory.Exists(directory)) throw new IOException("repeat requires a fresh directory");
        Directory.CreateDirectory(directory);
        if (kind is "transition" or "short" or "endurance")
        {
            GraphicsContinuity(test,root,directory,link,kind);
        }
        else if (kind=="rebuild")
        {
            for (int phase=0;phase<2;++phase)
            {
                var experiment=new ReplayCase(test.Scene,test.Project,test.Identity,phase,kind,false,test.Source,test.Toolchain);
                string digest=Walk(test.Scene,product,root,directory,link,phase,false,experiment,recoverPresentation:true);
                var prefix=phase==0 ? "retry" : "continue";
                Check(digest==File.ReadAllText(Path.Combine(test.Scene.Base,"route-0",prefix+"-events.sha256")),
                    "recovered session duplicated an event or checkpoint");
            }
        }
        else if (kind is "cycles" or "cycleprofile")
        {
            bool profile = kind=="cycleprofile";
            var experiment=new ReplayCase(test.Scene,test.Project,test.Identity,0,kind,profile,test.Source,test.Toolchain,20,ReuseBuffer:true);
            string events = Walk(test.Scene,product,root,directory,link,0,false,experiment,
                validate:!profile,cycleFolder:"cycles");
            if (profile) Check(events==File.ReadAllText(Path.Combine(test.Scene.Base,"cycles","retry-events.sha256")),
                "cycle trace changed gameplay");
            CheckGraphicsTrace(test,Path.Combine(directory,"retry"),profile,!profile,true);
        }
        else
        {
            for (int phase=0;phase<4;phase++) Walk(test.Scene,product,root,directory,link,phase,capture);
            if (!capture)
                foreach (var file in Directory.GetFiles(directory,"*-events.sha256"))
                    Check(File.ReadAllText(file)==File.ReadAllText(Path.Combine(test.Scene.Base,"route-0",Path.GetFileName(file))),
                        "different step or event sequence on repeat");
        }
        Console.WriteLine($"PASS {test.Profile} {kind} {test.Scene.Level}");
    }
}
