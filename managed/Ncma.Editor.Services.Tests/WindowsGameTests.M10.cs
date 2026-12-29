using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;

internal static partial class WindowsGameTests
{
    private sealed record Edition(string Evidence, GamePayload Payload, GameArchive Archive, string Slot,
        string User, string Installed, Guid Actor, Action<Ncma.Gameplay.PlaySession>? VerifyLoaded = null);

    private static bool DevelopmentOnly(string p) =>
        Path.GetExtension(p) is ".cs" or ".ps1" or ".py" or ".pdb" or ".nca" or ".ncmaanim" or ".ncmascene" or
            ".ncmeta" or ".ncprefab" or ".ncinstances" or ".ncmaproject" or ".ncplugin" or ".ncexport" or ".fbx" or ".nupkg" or ".pem" or ".key" ||
        new[] { "Ncma.Editor", "NcmaImport", "Ncma.CodeGen", "Ncma.Ai", "Ncma.Mcp", "Ncma.Game.Network",
            "game.network", "game.net.", "net.inspector", "net.transport", "net.session", "net.sync", "LoopbackPair" }
                .Any(s => p.Contains(s,StringComparison.OrdinalIgnoreCase));

    private static void M10Products(string dir, string mode, WindowsGameTools tools)
    {
        string project = ProjectCreation.Preview(dir,"灯塔 Beacon").Commit();
        string probe = Directory.CreateDirectory(Path.Combine(dir,"replay")).FullName;
        Edition full, demo;
        // The same two editions must also work without ever installing a network plugin.
        bool registered = mode == "SelfContained";
        using (var f = new M10WorkspaceTests.Fixture(project,dir))
        {
            Console.WriteLine($"M10 source {project} {f.Project.ProjectId}");
            if (registered)
            {
                M10WorkspaceTests.ApplyChange(f, ProjectChangeKind.RegisterNetwork);
                f.Compile();
                M10WorkspaceTests.ApplyChange(f, ProjectChangeKind.EnableLoopback);
            }
            Check(File.Exists(f.Project.Full(NetworkPackage.Manifest)) == registered, "unexpected plugin registration");
            Console.WriteLine($"M10 network registered={registered}, active in shipping=False");
            byte[] release = File.ReadAllBytes(f.Project.Full(StarterProject.Release));
            M10WorkspaceTests.ApplyChange(f, ProjectChangeKind.AddDemo);
            Check(File.ReadAllBytes(f.Project.Full(StarterProject.Release)).SequenceEqual(release),"Demo modified Release");
            full = Publish(f,dir,"release",mode,tools);
            f.Project.SelectProfile(f.Project.Stamp,"demo",f.Workspace);
            // Give Demo a distinct, saved object count. A copied manifest with the
            // wrong baked scene can no longer pass by sharing the same bindings.
            f.Workspace.CreateObject(f.Workspace.Stamp);
            f.Workspace.Save(f.Workspace.Stamp,null);
            demo = Publish(f,dir,"demo",mode,tools);
            Check(full.Payload.ProjectId == demo.Payload.ProjectId && full.Payload.Identity != demo.Payload.Identity &&
                full.Slot != demo.Slot && full.Payload.PlanHash != demo.Payload.PlanHash, "mixed editions");
            f.Project.SelectProfile(f.Project.Stamp,"release",f.Workspace);
            RecoverPublished(f,full,tools,mode);
        }

        // During all relocated launches there is no project at the authoring path.
        string held = project + ".unavailable";
        File.Move(project,held);
        try
        {
            var first = PlayEdition(full,probe,null);
            var other = PlayEdition(demo,probe,first);
            Check(first.X > .1f && other.X < -.1f && first.Session != other.Session, "wrong save slot or movement");
            var save = Path.Combine(probe,"NcmaGames",full.Payload.ProjectId.ToString("N"),"game","Saves","slot-00.sav");
            Check(File.ReadAllBytes(save) is { Length:36 } bytes && BitConverter.ToSingle(bytes,32) == first.X,
                "Demo changed Release save");
        }
        finally { File.Move(held,project); }
        using var reopened = new AuthoringSession(project);
        Check(reopened.ProjectId == full.Payload.ProjectId && reopened.Profiles.Length == (registered ? 3 : 2), "reopen after export");
    }

    private static Edition Publish(M10WorkspaceTests.Fixture f, string dir, string id, string mode, WindowsGameTools tools)
    {
        var session = f.Project.OpenExport(f.Project.Stamp);
        bool demo = id == "demo";
        string slot = demo ? "demo" : "game";
        string evidence = Directory.CreateDirectory(Path.Combine(dir,id)).FullName;
        string target = Path.Combine(evidence,"Game");
        var plan = session.Preflight(new(id,target,RuntimeMode:mode));
        var scene = demo ? "Scenes/Demo.ncmascene" : StarterProject.Main;
        bool registered = File.Exists(f.Project.Full(NetworkPackage.Manifest));
        Check(plan.CanBuild, "preflight rejected " + JsonSerializer.Serialize(plan.Diagnostics));
        Check(plan.Profile.StartupScene.Value == scene && plan.Profile.Scenes.Value.SequenceEqual([scene]) &&
            plan.Profile.DataSlot == slot && plan.Profile.Configuration.Value == "Release" &&
            plan.Profile.ExcludePlugins.Value.Contains(NetworkPackage.Id) == registered &&
            plan.Plugins.Select(p => p.Id).SequenceEqual([StarterProject.View]) &&
            plan.Modules.All(m => !DevelopmentOnly(m.Key)) &&
            session.SelectedAssets.Any(a => a.File == "Assets/edition.txt") == !demo, "edition closure");
        var objects = f.Owner.Document.GetObjectIds().Count();
        var staged = Build(session,plan,tools);
        var payload = ExportTransaction.Candidate(staged,staged.Staging);
        var content = GameContent.Read(File.ReadAllBytes(Path.Combine(staged.Staging,GameContent.FileName)),
            staged.Artifact!.Manifest, payload);
        Check(content.Identity.ProfileId == id && content.Identity.ProjectId == f.Project.ProjectId &&
            content.Identity.DataSlot == slot && content.Identity.RuntimeMode == mode &&
            content.Identity.PlanHash == plan.Hash && content.Entry == 0 &&
            content.Scenes is [var start] && start.ObjectCount == objects &&
            content.Scripts.SequenceEqual(["Game.Game"]) && content.Resources.Any(r => r.Key == "edition") == !demo &&
            !content.Modules.Any(DevelopmentOnly) && !payload.Modules.Any(DevelopmentOnly) &&
            payload.Files.All(p => !DevelopmentOnly(p.Path)) &&
            payload.Files.Any(p => p.Path == "coreclr.dll") == (mode == "SelfContained"), "sealed content");
        foreach (string name in new[] { "Scripts/Game.cs", registered ? NetworkPackage.Manifest : StarterProject.Manifest })
        {
            var path = f.Project.Full(name);
            var bytes = File.ReadAllBytes(path);
            var expired = session.ReviewInstall(staged);
            File.AppendAllText(path," ");
            try { Reject(() => session.InstallAndVerify(expired,default), "modified " + name); }
            finally { File.WriteAllBytes(path,bytes); }
            Check(!Directory.Exists(target),"changed input installed");
        }

        var approval = session.ReviewInstall(staged);
        var result = session.InstallAndVerify(approval,default).GetAwaiter().GetResult();
        Console.WriteLine(JsonSerializer.Serialize(new { id,result.Step,result.Diagnostic,result.CandidateRun,result.InstalledRun }));
        Check(result.Step == ExportStep.Completed && result.CandidateRun?.Passed == true &&
            result.InstalledRun?.Passed == true && result.CandidateRun.ReportHash != result.InstalledRun.ReportHash,
            "launch failure " + result.Diagnostic);
        var archive = session.Archive(result,default).GetAwaiter().GetResult();
        Check(archive.Bytes > 0 && archive.Files == payload.Files.Length+1 && archive.Payload == payload.Identity &&
            GamePayload.Verify(archive.Extracted, f.Project.ProjectId, id).Identity == payload.Identity,"archive inventory");
        string user = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NcmaGames",f.Project.ProjectId.ToString("N"),slot);
        File.WriteAllBytes(Path.Combine(evidence,"edition.json"),JsonSerializer.SerializeToUtf8Bytes(new
        {
            f.Project.ProjectId, scene, objects, plan.Hash, plan.InputHash, plan.RecipeHash, plan.Plugins, plan.Modules,
            plan.Inputs, session.Name, content, payload.Identity, result, archive
        }));
        Console.WriteLine($"M10 {id} {payload.Identity} {archive.Zip} {archive.Sha256}");
        return new(evidence,payload,archive,slot,user,target,f.Player);
    }

    private static void RecoverPublished(M10WorkspaceTests.Fixture f, Edition edition, WindowsGameTools tools, string mode)
    {
        var session = f.Project.OpenExport(f.Project.Stamp);
        var plan = session.Preflight(new("release",edition.Installed,DisplayName:"New edition",RuntimeMode:mode));
        Check(plan.Previous?.Identity == edition.Payload.Identity, "wrong backup selection");
        var candidate = Build(session,plan,tools);
        using var cancellation = new CancellationTokenSource();
        var failure = ExportTransaction.Install(candidate,ExportTransaction.ApproveInstall(candidate),GameHostCommand.Probe,
            cancellation.Token, step => { if (step == ExportStep.Installed) cancellation.Cancel(); });
        Check(failure.Step == ExportStep.Restored && failure.CandidateRun?.Passed == true &&
            Directory.Exists(candidate.Rejected) && GamePayload.Verify(edition.Installed).Identity == edition.Payload.Identity,
            "failed replacement did not restore prior game " + failure.Diagnostic);
        Console.WriteLine($"M10 restored {failure.Identity} {failure.Diagnostic} {failure.Folder}");
        var evidence = Directory.CreateDirectory(Path.Combine(edition.Evidence,"restored")).FullName;
        RunRelocated(evidence,edition.Payload.ProjectId,"release",edition.Payload,edition.Installed,
            edition.User,false,(game,_) => CheckModules(game,evidence),_ => {});
    }

    private static void CheckModules(JsonElement game, string evidence)
    {
        var managed = game.GetProperty("managed").Deserialize<string[]>()!;
        var native = game.GetProperty("native").Deserialize<string[]>()!;
        var types = game.GetProperty("types").Deserialize<string[]>()!;
        Check(managed.Contains("Game.Logic") && native.Length > 0 && types.Contains("ncma.transform") &&
            !managed.Concat(native).Concat(types).Any(DevelopmentOnly), "unexpected runtime module or component");
        File.WriteAllBytes(Path.Combine(evidence,"loaded.json"),JsonSerializer.SerializeToUtf8Bytes(new { managed,native,types }));
    }
}
