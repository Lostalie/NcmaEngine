using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Ncma.Application;
using Ncma.Editor.Services;
using Ncma.Export;

internal static partial class WindowsGameTests
{
    // Local product QA only. The window must belong to this exact newly-created,
    // receipt-bound PID and executable. Never post to the foreground window or
    // use global keyboard/mouse emulation.
    [DllImport("user32.dll", ExactSpelling=true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int PostMessageW(nint window,uint message,nuint key,nint detail);
    [DllImport("user32.dll", ExactSpelling=true), DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint GetWindowThreadProcessId(nint window,out uint process);

    private enum TrialAction { New, OldCheckpoint, Upgrade, Reopen, WalkToLamp, WinAfterRestart }
    private static void EnterPublishedLevel(Process player, string executable, GameReady ready, string slot,
        TrialAction action = TrialAction.New)
    {
        string checkpoint = Path.Combine(slot,"Saves","checkpoint.sav");
        bool resume = action is TrialAction.Upgrade or TrialAction.Reopen or TrialAction.WinAfterRestart;
        Check(File.Exists(checkpoint) == resume && ready.Run.HasValue && ready.Run != Guid.Empty,"isolated launch data");
        void Key(int key,int scan,bool? down = null)
        {
            player.Refresh();
            nint hwnd = player.MainWindowHandle;
            Check(!player.HasExited && player.Id == ready.ProcessId &&
                string.Equals(player.MainModule?.FileName,executable,StringComparison.OrdinalIgnoreCase) &&
                player.StartTime.ToFileTimeUtc() == ready.StartFileTime &&
                hwnd != 0 && GetWindowThreadProcessId(hwnd,out uint owner) != 0 && owner == player.Id,"trial window identity");
            int detail = (scan << 16) | 1;
            if (down != false) Check(PostMessageW(hwnd,0x100,(nuint)key,detail) != 0,"trial press delivery");
            if (down != true) Check(PostMessageW(hwnd,0x101,(nuint)key,detail | unchecked((int)0xc0000000)) != 0,
                "trial release delivery");
        }
        void Execute(bool second)
        {
            Key(9,15);
            if (second) Key(9,15);
            Key(13,28);
        }
        void WaitForSave(Func<bool> saved)
        {
            var clock = Stopwatch.StartNew();
            while (!player.HasExited && clock.Elapsed < TimeSpan.FromSeconds(30))
            {
                if (saved()) return;
                Thread.Sleep(50);
            }
            throw new InvalidOperationException("checkpoint did not commit in product: " + action);
        }
        Execute(resume);
        if (!resume) WaitForSave(() => File.Exists(checkpoint));
        if (action == TrialAction.WalkToLamp)
        {
            // Allow the new owner to bind and release its first-frame input mask.
            Thread.Sleep(900);
            Key(87,17,true);
            try { WaitForSave(() => File.Exists(checkpoint+".previous")); }
            finally { if (!player.HasExited) Key(87,17,false); }
        }
        if (action == TrialAction.WinAfterRestart)
        {
            // The completion record drops the anchor and mission byte. Observe
            // only directory metadata during ReplaceFile, never hold a reader
            // against the live slot. GuardTrial verifies both exact records
            // and the revision after the process has released its files.
            long prior = new FileInfo(checkpoint).Length;
            Thread.Sleep(1500);
            Key(74,36); // attack once after the checkpoint spawn
            Thread.Sleep(1350);
            Key(69,18); // confirm completion after impact
            WaitForSave(() =>
            {
                var current = new FileInfo(checkpoint);
                var backup = new FileInfo(checkpoint + ".previous");
                return current.Exists && current.Length > 0 && current.Length < prior &&
                    backup.Exists && backup.Length == prior;
            });
        }
        if (action == TrialAction.OldCheckpoint)
        {
            Thread.Sleep(550);
            Execute(false); // first signal in the old game
            WaitForSave(() => File.Exists(checkpoint+".previous"));
        }
        if (action == TrialAction.Upgrade)
            WaitForSave(() => Directory.GetFiles(Path.GetDirectoryName(checkpoint)!,"checkpoint.sav.before-*").Length==1);
        Thread.Sleep(action==TrialAction.Reopen ? 1100 : 450);
    }

    private static ExportLaunch Trial(GameExportWorkspace workspace, ExportReceipt staged, string preview,
        TrialAction action = TrialAction.New, string? record = null)
    {
        var review = workspace.ReviewLevels(staged);
        Reject(() => workspace.PlayLevels(review with { },default),"copied preview");
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        string logs = Path.Combine(preview,"Logs");
        string[] previous = Directory.Exists(logs) ? Directory.GetFiles(logs,"ready-*.json") : [];
        string? report = null;
        var task = workspace.PlayLevels(review,cancel.Token);
        try
        {
            while (!task.IsCompleted)
            {
                if (Directory.Exists(logs) && Directory.GetFiles(logs,"ready-*.json").Except(previous).SingleOrDefault() is { } path)
                {
                    byte[] data;
                    try { data = File.ReadAllBytes(path); }
                    catch (IOException) { Thread.Sleep(50); continue; }
                    var ready = JsonSerializer.Deserialize<GameReady>(data)!;
                    Check(ready.PlanHash == staged.Target.Plan,"wrong preview plan");
                    using var process = Process.GetProcessById(ready.ProcessId);
                    GamePayload.RequireSegment(ready.Report);
                    report = Path.Combine(logs,ready.Report);
                    EnterPublishedLevel(process,Path.Combine(staged.Staging,"NcmaPlayer.exe"),ready,preview,action);
                    Check(process.CloseMainWindow(),"close isolated preview");
                    break;
                }
                Thread.Sleep(50);
            }
            var result = task.GetAwaiter().GetResult();
            Reject(() => workspace.PlayLevels(review,default),"preview replay");
            if (record != null)
            {
                Check(result.Passed && report!=null,"preview report " + action + " " + JsonSerializer.Serialize(result));
                byte[] raw = File.ReadAllBytes(report!);
                Check(CookGraph.Hash(raw)==result.ReportHash,"preview report changed");
                File.WriteAllBytes(record,raw);
            }
            return result;
        }
        finally
        {
            if (!task.IsCompleted) { cancel.Cancel(); _ = task.GetAwaiter().GetResult(); }
        }
    }

    // Author-only entry point. The developer supplies a trusted local engine SDK just as
    // for product tests. Every invocation creates new game identities and new folders.
    internal static IEnumerable<(string,Action)> SampleProjects(string repository,string output,string kit)
    {
        foreach (bool flat in new[]{true,false})
            yield return (flat ? "Flat2D" : "Scene3DWithHud", () =>
            {
                var example = new Example(repository,output,kit,flat,false,levels:true);
                CheckAuthorPages(example);
                var workspace = new GameExportWorkspace(example.Project);
                var plan = SamplePlan(workspace,example,"FrameworkDependent");
                Console.WriteLine($"  {example.Label} {example.Project} plan={plan.Hash}");
            });
    }

    // Open the authored, pinned package under Assets (v2), without granting any
    // executable editor routes or making a shipping root case-insensitive.
    private static void CheckAuthorPages(Example example)
    {
        var editor = Ncma.Editor.App.EditorProject.Read(example.Project);
        using var author = editor.Authoring ?? throw new InvalidDataException("missing author");
        var title = editor.StartupScenePath;
        var main = Path.Combine(editor.Root, "Main.ncmascene");
        var scene = Ncma.Scene.SceneDocumentCodec.Decode(File.ReadAllBytes(title));
        var selection = Ncma.Scene.Rendering.SceneUiState.Resolve(scene,null)!;
        using var package = editor.OpenUi(selection);
        Check(editor.HasLevels && package.ProjectId == example.ProjectId &&
              editor.CheckUi(package,null)!.RegisteredActions.Contains("flow.new." + example.Level),
              "authored menu action descriptions");
        try
        {
            using var wrongRoot = Ncma.Ui.Rendering.RuntimeUiPackage.Open(editor.Root,example.ProjectId,selection);
            throw new Exception("shipping loader accepted author Assets folder");
        }
        catch (ArgumentException error) when (error.Message.Contains("casing",StringComparison.Ordinal)) { }
        try
        {
            editor.CheckUi(package,new Ncma.Application.Runtime.SceneUiActions());
            throw new Exception("author menu extended explicit trusted routes");
        }
        catch (ArgumentException error) when (error.Message.Contains("trusted startup route",StringComparison.Ordinal)) { }
        try
        {
            Ncma.Ui.Rendering.SceneUiPresentation.Validate(package);
            throw new Exception("default host accepted interactive menu");
        }
        catch (Ncma.Ui.Rendering.SceneUiRoutesRequiredException) { }

        var definition = package.Capture();
        var ui = new Ncma.Ui.UiRuntime(new(definition));
        var pages = definition.Elements.Where(e => e.Name is "menu.title" or "menu.play")
            .ToDictionary(e=>e.Name,e=>e.Id);
        foreach (string file in new[] { title, main, title })
        {
            author.TrackScene(file);
            editor.ShowLevelPage(ui);
            Check(ui.Element(pages["menu.title"]).Visible == (file == title) &&
                  ui.Element(pages["menu.play"]).Visible == (file == main),"wrong author page");
        }
        Check(package.Capture().Elements.Single(e=>e.Name=="menu.title").Visible &&
            !package.Capture().Elements.Single(e=>e.Name=="menu.play").Visible,"editor mutated package");
    }

    private static ExportPlan SamplePlan(GameExportWorkspace workspace,Example project,string mode)
    {
        var low = workspace.Preflight(new("low-spec",Path.Combine(project.Base,"low"),RuntimeMode:mode));
        Check(low.CanBuild && low.Profile.DataSlot == "game" && low.Profile.Levels[0].Id == "title" &&
            low.Profile.Levels[1].Checkpoints.Single().ObjectId == project.Anchor,
            "low mapping " + string.Join(", ",low.Diagnostics));
        var invalid = workspace.Preflight(new("release",project.Target,StartupScene:low.Profile.Levels[1].Scene,
            RuntimeMode:mode));
        Check(!invalid.CanBuild && invalid.Diagnostics.Any(d=>d.Contains("game_unknown_menu_action:flow.new."+project.Level) &&
            d.Contains("Harbor.ncmaui")),"a start button may not target the title");
        var plan = workspace.Preflight(new("release",project.Target,DisplayName:project.Label,RuntimeMode:mode));
        Check(plan.CanBuild && plan.Profile.Levels[0].Id == project.Level &&
            plan.Profile.Levels[1].Scene == plan.Profile.StartupScene.Value &&
            plan.Profile.Levels[0].Checkpoints.Single().ObjectId == project.Anchor &&
            plan.LevelViews.All(l=>l.UiDocument!=null) &&
            (project.Flat ? plan.LevelViews.All(l=>l.Camera==null) :
                plan.LevelViews[0].Camera==project.Camera && plan.LevelViews[1].Camera==project.TitleCamera) &&
            workspace.SelectedAssets.All(a=>!a.File.EndsWith(".ncupak",StringComparison.Ordinal)),
            "release mapping " + string.Join(", ",plan.Diagnostics));
        return plan;
    }

    private static void M12Product(string repository,Example project,string mode,WindowsGameTools tools, bool profile = false)
    {
        var dir = project.Base;
        string source = Path.GetDirectoryName(project.Project)!;
        string[] Snapshot() => Directory.GetFiles(source,"*",SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(source,path) + "|" + CookGraph.Hash(File.ReadAllBytes(path)))
            .Order(StringComparer.Ordinal).ToArray();
        var before = Snapshot();
        CheckAuthorPages(project);
        var workspace = new GameExportWorkspace(project.Project);
        var plan = SamplePlan(workspace,project,mode);
        var staged = Build(workspace,plan,tools);
        var product = ExportTransaction.Candidate(staged,staged.Staging);
        var game = GameContent.Read(File.ReadAllBytes(Path.Combine(staged.Staging,GameContent.FileName)),staged.Artifact!.Manifest,product);
        Check(game.Schema == 2 && game.Entry == 1 && game.LevelIndex("title") == 1 &&
            game.LevelIndex(project.Level) == 0 && game.LevelIndex("relay") == -1 && game.LevelIndex("relay",true) == 0 &&
            game.Levels![0].Checkpoints.Single().ObjectId == project.Anchor && game.Scenes.Length == 2 &&
            game.Identity.ProjectId == project.ProjectId && game.Identity.RuntimeMode == mode &&
            game.Identity.DataSlot == "game" && game.Identity.PlanHash == plan.Hash &&
            game.Resources.Count(r => r.Kind == "Ui") == 1 && game.Scripts.SequenceEqual(["Relay.Session"]) &&
            product.Files.All(p => !DevelopmentOnly(p.Path)) && !product.Modules.Any(DevelopmentOnly) &&
            product.Files.Any(p => p.Path == "coreclr.dll") == (mode == "SelfContained"),"packaged level catalog");
        if (!project.Flat)
            Check(game.Display.Camera == project.TitleCamera && game.Levels![0].Camera == project.Camera &&
                project.Camera != project.TitleCamera && game.Levels[0].Skin && !game.Levels[1].Skin,"per-scene cameras");
        string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NcmaGames");
        string slot = Path.Combine(project.ProjectId.ToString("N"),"game");
        string user = Path.Combine(data,slot), preview = Path.Combine(data,"Previews",slot);
        var trial = !project.Flat ? GuardTrial(project,workspace,staged,preview)
            : mode=="FrameworkDependent" ? UpgradeTrial(repository,project,tools,workspace,staged,preview)
            : Trial(workspace,staged,preview,record:Path.Combine(dir,"preview.json"));
        Console.WriteLine("  preview " + JsonSerializer.Serialize(trial));
        Check(trial.Passed && !Directory.Exists(user) && before.SequenceEqual(Snapshot()),"isolated editor trial");
        var receipt = workspace.InstallAndVerify(workspace.ReviewInstall(staged),default).GetAwaiter().GetResult();
        Console.WriteLine("  candidate and verified destination " + JsonSerializer.Serialize(new
            { receipt.Step,receipt.Diagnostic,receipt.CandidateRun,receipt.InstalledRun }));
        Check(receipt.Step == ExportStep.Completed && receipt.CandidateRun?.Passed == true &&
            receipt.InstalledRun?.Passed == true && !File.Exists(Path.Combine(user,"Saves","checkpoint.sav")),"two title launches");
        var archive = workspace.Archive(receipt,default).GetAwaiter().GetResult();
        Check(archive.Bytes > 0 && GamePayload.Verify(archive.Extracted,project.ProjectId,"release").Identity == product.Identity,
            "zip identity");
        // The archive's internal verification copy may exceed MAX_PATH for
        // hostpolicy. Re-extract from the sealed ZIP into a fresh portable folder.
        string portable = Path.Combine(dir,"Portable");
        if (Directory.Exists(portable) || File.Exists(portable)) throw new IOException("fixture_exists");
        Directory.CreateDirectory(portable);
        using (var zip = File.OpenRead(archive.Zip))
        {
            Check(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(zip))==archive.Sha256,"zip changed");
            zip.Position = 0;
            GameArchiveWriter.Extract(zip,product,portable,default);
        }
        var record = new { mode, portable, project.Label, project.ProjectId, project.Project, project.Target,project.Flat, project.Hero,
            project.Goal,project.Camera,project.Anchor,project.Amber,project.Mint,project.Lantern,project.Warm,project.Cool,
            plan.InputHash,plan.Hash,plan.RecipeHash, SourceFiles=before,product.Identity,game,trial,receipt,archive };
        File.WriteAllBytes(Path.Combine(dir,"m12.json"),JsonSerializer.SerializeToUtf8Bytes(record));
        Console.WriteLine("  M12 source " + project.Project + "  ZIP " + archive.Zip);
        // Remove only our own fresh author fixture from the resolver's reach,
        // restore it even when the child, replay or graphics check fails.
        var held = Path.Combine(dir,"author-unavailable");
        if (!Path.GetFullPath(source).Equals(Path.Combine(Path.GetFullPath(dir),"Source"),StringComparison.Ordinal) ||
            (File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0 ||
            Directory.Exists(held) || File.Exists(held)) throw new IOException("invalid fixture path");
        Directory.Move(source,held);
        try
        {
            RunRelocated(dir,project.ProjectId,"release",product,portable,user,false,
                (report,_) =>
                {
                    CheckModules(report,dir);
                    var stages = report.GetProperty("route").GetProperty("segments");
                    Check(stages.GetArrayLength()==2 && stages[1].GetProperty("level").GetString()==project.Level &&
                        stages[1].GetProperty("ticks").GetUInt64()>0,"relocated playable level");
                    File.WriteAllBytes(Path.Combine(dir,"independent.json"),JsonSerializer.SerializeToUtf8Bytes(report));
                },root =>
                {
                    ReplayLevels(project,product,root);
                    if (profile) ProfileLevels(repository, project, product, root, tools);
                });
        }
        finally { Directory.Move(held,source); }
        Check(before.SequenceEqual(Snapshot()),"sample or author data changed");
    }
}
