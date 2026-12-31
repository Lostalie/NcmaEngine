using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Mobile;

try
{
    Run(args);
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 1;
}

static void Run(string[] args)
{
    if (args.Length != 1) throw new ArgumentException("Run at the repo root with the M12 examples directory.");
    string examples = Path.GetFullPath(args[0]);
    string work = Directory.CreateDirectory(Path.Combine("out", "m15-tests", Guid.NewGuid().ToString("N"))).FullName;
    string Project(string name) => Path.Combine(examples, name, "Relay.ncmaproject");
    var workspace = new GameExportWorkspace(Project("Console"));
    var a = AndroidTarget.Read("tests/M15/Console-A.ncexport");
    var b = AndroidTarget.Read("tests/M15/Console-B.ncexport");
    int checks = 0;
    void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine("PASS " + name);
        checks++;
    }
    void Reject(Action action, string name)
    {
        try { action(); }
        catch (Exception e) when (e is InvalidDataException or InvalidOperationException or IOException or UnauthorizedAccessException or Ncma.Export.PluginConflict)
        {
            Check(true, name);
            return;
        }
        throw new Exception("Expected rejection " + name);
    }
    var win = workspace.Preflight(new("release", Path.Combine(work, "win")));
    Check(win.CanBuild && win.Profile.ProjectId == workspace.ProjectId, "Windows plan");
    var pathA = Path.Combine(work, "A");
    var pathB = Path.Combine(work, "B");
    Reject(() => workspace.ReviewAndroid(a with { ApplicationId = "../invalid" }, pathA), "invalid application id");
    Reject(() => workspace.ReviewAndroid(a with { ProgressFormat = 3 }, pathA), "unsupported save format");
    Reject(() => new GameExportWorkspace(Project("Guard")).ReviewAndroid(a, pathA), "3D blocked");
    var first = workspace.ReviewAndroid(a, pathA);
    Check(!Directory.Exists(pathA) && first.Entry == "title" && first.Scripts == 1 && first.Scenes == 2, "read-only preview");
    Reject(() => workspace.StageAndroid(first, b.ApplicationId), "wrong approval");
    var second = workspace.ReviewAndroid(b, pathB);
    Reject(() => workspace.StageAndroid(first, first.Hash), "superseded approval");
    workspace.StageAndroid(second, second.Hash);
    Reject(() => workspace.StageAndroid(second, second.Hash), "consumed approval");
    Reject(() => workspace.ReviewAndroid(b, pathB), "existing output");
    first = workspace.ReviewAndroid(a, pathA);
    workspace.StageAndroid(first, first.Hash);
    Check(FlatContent.Hash(File.ReadAllBytes(Path.Combine(pathA, "review.json"))) == first.Hash &&
        File.ReadAllBytes(Path.Combine(pathA, "Scripts", "Game0000.cs")).SequenceEqual(File.ReadAllBytes("tests/M12/Console.cs")),
        "approved script is original M12 gameplay");
    Check(workspace.Preflight(win.Options).Hash == win.Hash, "Windows plan unchanged");
    string CopyProject(string name)
    {
        string root = Path.GetDirectoryName(Project("Console"))!;
        string dest = Path.Combine(work, name);
        foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(root, file);
            if (relative.StartsWith("out" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) continue;
            var copy = Path.Combine(dest, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            File.Copy(file, copy);
        }
        return Path.Combine(dest, "Relay.ncmaproject");
    }
    var copy = CopyProject("stale");
    var stale = new GameExportWorkspace(copy);
    var approval = stale.ReviewAndroid(a, Path.Combine(work, "stale-result"));
    File.AppendAllText(Path.Combine(work, "stale", "Scripts", "Session.cs"), "\n// newer source");
    Reject(() => stale.StageAndroid(approval, approval.Hash), "changed source after review");
    Check(!Directory.Exists(approval.Destination), "no partial stale export");
    var legacy = CopyProject("legacy");
    string plugin = Path.Combine(work, "legacy", "Plugins", "View", "View.ncplugin");
    File.WriteAllText(plugin, File.ReadAllText(plugin).Replace("ncma.render.view.v1", "ncma.render.windows.v1"));
    Reject(() => new GameExportWorkspace(legacy).ReviewAndroid(a, approval.Destination), "desktop plugin rejected");

    byte[] Asset(AndroidReview plan, string key) => File.ReadAllBytes(Path.Combine(plan.Destination, "Assets", key));
    FlatContent Content(AndroidReview plan) => FlatContent.Open(Asset(plan, "content.ncma"), plan.ContentHash,
        plan.Target.ApplicationId, plan.Target.Version);
    string storage = Path.Combine(work, "player");
    int cues = 0;
    MobileGame Open(AndroidReview plan, string? root = null, Func<string, byte[]>? read = null) =>
        MobileGame.Open(read ?? (file => Asset(plan, file)), plan.ContentHash, plan.Target.ApplicationId, plan.Target.Version,
            root ?? storage, type => type == "Relay.Session" ? new Relay.Session() : throw new InvalidDataException(type),
            (key, volume) => { if (key == "tap" && volume > 0) cues++; });
    Reject(() => Open(first, read: key => key == "ui.ttf" ? [] : Asset(first, key)).Dispose(), "asset tamper");
    Reject(() => Open(second, read: key => Asset(first, key)).Dispose(), "mismatched build");
    var view = MobileViewport.Fit(720, 1280, 960, 540);
    Check(view.Y > 0 && view.X == 0 && view.Scale == .75f, "portrait letterboxing");
    var wide = MobileViewport.Fit(2200, 1140, 960, 540, 180, 24, 100, 36);
    Check(wide == new MobileViewport(180, 24, 2), "asymmetric safe area");
    Check(wide.ToLogical(440, 644) == (130, 310) && wide.ToLogical(140, 644).X < 0, "inverse touch including bars");
    Check(MobileViewport.Fit(480, 240, 960, 540, 300, 0, 200, 0).Scale == 0,
        "collapsed safe area suspends input");
    void Tap(MobileGame game, string action)
    {
        var item = game.Items.Single(x => x.Action == action && game.Visible(x));
        float x = item.X + item.Width / 2, y = item.Y + item.Height / 2;
        game.Down(1, x, y);
        game.Up(1, x, y);
        game.Frame(.02);
    }
    string dragRoot = Path.Combine(work, "drag");
    using (var game = Open(first, dragRoot))
    {
        Tap(game, "flow.options");
        var slider = game.Items.Single(x => x.Action == "flow.master");
        var y = slider.Y + slider.Height / 2;
        game.Down(4, slider.X + 1, y);
        game.Move(4, slider.X + slider.Width / 4, y);
        Check(game.Value(slider) == .25f && !Directory.GetFiles(dragRoot, "options.dat", SearchOption.AllDirectories).Any(),
            "drag preview stays in memory");
        game.Cancel(4);
        Check(game.Value(slider) == 1, "cancel rolls back slider preview");
        game.Down(5, slider.X + 1, y);
        game.Visibility(false);
        game.SetName("重入");
        game.Visibility(true);
        game.Up(5, slider.X, y);
        Check(game.Value(slider) == 1 && game.DisplayName == "访客", "hidden dialog and drag cannot commit");
        game.Down(1, slider.X + 1, y);
        game.Move(1, slider.X + slider.Width, y);
        game.Up(1, slider.X + slider.Width / 4, y);
    }
    using (var game = Open(first, dragRoot))
    {
        Tap(game, "flow.options");
        Check(game.Value(game.Items.Single(x => x.Action == "flow.master")) == .25f, "volume survives restart");
        Tap(game, "flow.back");
        Tap(game, "flow.new.console");
        game.Down(1, 130, 310);
        game.Move(1, 400, 310);
        game.Up(1, 130, 310);
        game.Frame(.02);
        Check(game.SavedCheckpoint == null, "dragging out cancels the button capture");
        long revision = game.Revision;
        var tick = game.Tick;
        for (int i = 0; i < 600; i++) game.Frame(1.0 / 60);
        Check(game.Tick >= tick + 599 && game.Revision == revision, "static HUD can skip drawing without stopping simulation");
    }
    using (var game = Open(first))
    {
        Tap(game, "flow.options");
        game.SetName("灯塔值班员");
        Tap(game, "flow.master");
        Tap(game, "flow.back");
        Tap(game, "flow.new.console");
        cues = 0;
        game.Down(1, 130, 310);
        game.Down(2, 130, 310);
        game.Up(2, 130, 310);
        game.Cancel(1);
        game.Up(1, 130, 310);
        game.Frame(.02);
        Check(game.SavedCheckpoint == null && cues == 0, "two pointers and cancel");
        game.Down(1, 130, 310);
        game.Up(1, 130, 310);
        game.Visibility(false);
        var tick = game.Tick;
        game.Frame(300);
        game.Surface(false);
        game.Visibility(true);
        game.Frame(300);
        Check(game.Tick == tick, "no background ticks without surface");
        game.Surface(true);
        game.Frame(.02);
        Check(game.SavedCheckpoint == null && game.Tick <= tick + 2, "no stale input or catch-up");
        Tap(game, "relay.amber");
        Check(game.SavedCheckpoint == "amber" && game.Hud("progress") == "1  /  3" && cues == 1, "one tap one committed checkpoint and cue");
        for (int i = 0; i < 20; i++)
        {
            game.Down(1, 400, 310);
            game.Visibility(false);
            game.Visibility(true);
            game.Up(1, 400, 310);
            game.Frame(.02);
        }
        Check(game.Hud("progress") == "1  /  3" && cues == 1, "twenty interruptions without repeated action");
        game.Back();
        Check(game.Paused, "back pauses");
        game.Back();
        Tap(game, "relay.blue");
        Check(game.Page == "menu.pause", "wrong order");
        Tap(game, "flow.retry");
        Check(game.Hud("amber-state") == "已点亮" && game.Page == "menu.play", "checkpoint retry");
    }
    string dir = Path.Combine(storage, first.Project.ToString("N"), "game");
    string save = Path.Combine(dir, "checkpoint.dat");
    var old = File.ReadAllBytes(save);
    using (var game = Open(first))
    {
        Tap(game, "flow.continue");
        Check(game.DisplayName == "灯塔值班员" && game.SavedCheckpoint == "amber" && game.Hud("progress") == "1  /  3",
            "cold resume with Chinese name");
    }
    File.WriteAllBytes(save + ".interrupted", [1, 2]);
    using (var game = Open(second))
    {
        Check(old.SequenceEqual(File.ReadAllBytes(save)), "no migration before continue");
        Tap(game, "flow.continue");
        Check(game.Notice == "旧进度已迁移" && game.Hud("progress") == "1  /  3" && game.DisplayName == "灯塔值班员",
            "A to B migration after gameplay validation");
        Check(JsonDocument.Parse(File.ReadAllBytes(save)).RootElement.GetProperty("Format").GetInt32() == 2 &&
            Directory.GetFiles(dir, "checkpoint.dat.before-*").Any(f => old.SequenceEqual(File.ReadAllBytes(f))), "new schema and byte-exact backup");
    }
    using (var game = Open(second))
    {
        Tap(game, "flow.continue");
        Check(game.Notice == "已读取进度", "B migration is idempotent");
        Tap(game, "relay.mint");
        Tap(game, "relay.blue");
        Check(game.Hud("progress") == "3  /  3", "all lights");
        Tap(game, "relay.send");
        Check(game.Completed && game.Page == "menu.title", "complete and title");
    }
    var valid = File.ReadAllBytes(save);
    File.WriteAllBytes(save, [0, 1, 2]);
    using (var game = Open(second))
    {
        Tap(game, "flow.continue");
        Check(game.Page == "menu.title" && File.ReadAllBytes(save).Length == 3, "corruption retained");
        Tap(game, "flow.recover");
        Tap(game, "flow.accept");
        Check(game.Notice == "备份已恢复" && game.Hud("progress") == "1  /  3" &&
            Directory.GetFiles(dir, "checkpoint.dat.before-*").Any(f => new FileInfo(f).Length == 3), "explicit backup recovery");
    }
    File.WriteAllText(save, System.Text.Encoding.UTF8.GetString(valid).Replace("\"Format\":2", "\"Format\":9"));
    var unknown = File.ReadAllBytes(save);
    using (var game = Open(second))
    {
        Tap(game, "flow.continue");
        Check(game.Page == "menu.title" && unknown.SequenceEqual(File.ReadAllBytes(save)), "unknown format not replaced");
        foreach (var action in new[]{"flow.new.console","flow.recover"})
        {
            Tap(game,action);
            if (game.Page=="menu.confirm") Tap(game,"flow.accept");
            Check(game.Page=="menu.title" && unknown.SequenceEqual(File.ReadAllBytes(save)) &&
                game.Notice.Contains("新版",StringComparison.Ordinal),"newer format blocks " + action);
        }
    }
    var c = Content(second);
    var store = new MobileStorage(c, storage);
    var newerRoot = Path.Combine(work,"newer");
    var newerStore = new MobileStorage(c with { Version=c.Version+1 },newerRoot);
    newerStore.Save(new ProgressData("console","amber",[1]));
    newerStore.Save(new Preferences("新用户",.25f,1,1,false));
    newerStore.Save(2,[4,5,6]);
    var olderStore = new MobileStorage(c,newerRoot);
    Reject(()=>olderStore.Save(new ProgressData("console",null,[])),"version guard protects progress");
    Reject(()=>olderStore.Save(Preferences.Default),"version guard protects settings");
    Reject(()=>olderStore.Save(2,[0]),"version guard protects script slots");
    using (var game = Open(second,newerRoot))
    {
        Tap(game,"flow.new.console");
        if (game.Page=="menu.confirm") Tap(game,"flow.accept");
        Check(game.Page=="menu.title" && game.Notice.Contains("新版",StringComparison.Ordinal),
            "newer version disables a destructive new game");
    }
    Check(newerStore.Load(false).Data.Checkpoint=="amber" && newerStore.Settings().Name=="新用户" &&
        newerStore.Load(2) is [4,5,6],"newer files still readable by their writer");
    var newerPath = Path.Combine(newerRoot,c.Project.ToString("N"),c.Slot,"checkpoint.dat");
    var later = File.ReadAllText(newerPath);
    File.WriteAllText(newerPath,"{\"FutureField\":true,"+later[1..]);
    Reject(()=>olderStore.Save(new ProgressData("console",null,[])),"new envelope fields retain version protection");
    File.WriteAllText(newerPath,later);
    File.Move(newerPath,newerPath+".previous");
    olderStore.Save(new ProgressData("console",null,[]));
    olderStore.Save(new ProgressData("console","amber",[1]));
    Check(File.ReadAllText(newerPath+".previous")==later,"rotation retains a future backup");
    File.WriteAllBytes(save,valid); // End the forward-version fixture before testing writable aliases.
    Check(!new MobileStorage(c with { Slot = "demo" }, storage).HasSave, "Demo isolated");
    store.Save(new ProgressData("relay", "signal", [1]));
    Check(store.Load(false).Data is { Level: "console", Checkpoint: "amber" }, "level and checkpoint aliases");
    store.Save(new ProgressData("console", "amber", [9]));
    var invalid = File.ReadAllBytes(save);
    using (var game = Open(second))
    {
        Tap(game, "flow.continue");
        Check(game.Page == "menu.title" && invalid.SequenceEqual(File.ReadAllBytes(save)), "script rejects unknown payload");
    }
    using (var locked = File.Open(save, FileMode.Open, FileAccess.Read, FileShare.Read))
        Reject(() => store.Save(new ProgressData("console", "amber", [1])), "blocked atomic replacement");
    Check(invalid.SequenceEqual(File.ReadAllBytes(save)), "failed write leaves previous bytes");
    // Accelerated fixed-step workload. This is deliberately separate from real device soak time.
    using (var game = Open(second, Path.Combine(work, "simulation")))
    {
        Tap(game, "flow.new.console");
        Tap(game, "relay.amber");
        int beforeCues = cues;
        ulong startTick = game.Tick;
        long beforeBytes = GC.GetTotalMemory(true);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int minute = 0; minute < 30; minute++)
        {
            for (int frame = 0; frame < 3600; frame++) game.Frame(1.0 / 60);
            game.Down(42, 400, 310);
            game.Visibility(false);
            game.Surface(false);
            game.Frame(120);
            game.Surface(true);
            game.Visibility(true);
            game.Up(42, 400, 310);
        }
        watch.Stop();
        long liveDelta = GC.GetTotalMemory(true) - beforeBytes;
        var ticks = game.Tick - startTick;
        Check(ticks is >= 107999 and <= 108001 && game.SavedCheckpoint == "amber" &&
              game.Hud("progress") == "1  /  3" && cues == beforeCues, "accelerated simulation, 30 input interruptions");
        Console.WriteLine($"simulationTicks={ticks} elapsedMs={watch.ElapsedMilliseconds} managedLiveDelta={liveDelta}");
        Tap(game, "relay.mint");
        Tap(game, "relay.blue");
        Tap(game, "relay.send");
        Check(game.Completed && game.Page == "menu.title", "input and completion after simulation");
    }
    Console.WriteLine($"M15 PASS {checks}  {work}");
}
