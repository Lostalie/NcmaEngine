namespace Ncma.Player.App;
internal static class Program
{
    // The standalone process retains a failed shutdown until process exit. Embedded
    // hosts own their own PlayerRunner and may explicitly retry; never force unload.
    private static PlayerRunner? _execution;
    public static int Main(string[] args)
    {
#if NCMA_SHIPPING
        if (args.Length != 0) return 2;
        string? kind = Environment.GetEnvironmentVariable("NCMA_GAME_PROBE");
        bool probe = kind is "1" or "isolated";
        var confirmation = new Ncma.Platform.WindowsConfirmation();
        if (_execution is not null) return 6;
        try
        {
            string root = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
            using var game = new GameLaunch(root, GameLink.Create(),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                preview: Environment.GetEnvironmentVariable("NCMA_GAME_PREVIEW") == "1", isolated: kind == "isolated");
            _execution = new PlayerRunner();
            var result = _execution.RunShipping(game, probe ? null :
                request => confirmation.Confirm(request.Message, $"{game.Content.Backend} 图形恢复"));
            if (probe && result.ExitCode != 0)
                Console.Error.WriteLine($"game_probe_failed:{result.ExitCode}:{result.Reason}:{result.Game?.FailureStage}:{result.Game?.FailureSite}:{result.ReportError}");
            if (result.Graphics is { FailedStage: not null } graphics)
            {
                if (probe) game.SignalFailure(result);
                else confirmation.ShowError($"请求 {graphics.Requested}，实际 {graphics.Actual ?? "未创建设备"}。\n" +
                    $"失败阶段 {graphics.FailedStage}，需要 {graphics.Requirement}。\n{graphics.Guidance}",
                    "NcmaPlayer 图形故障");
            }
            if (_execution.Status.Phase == PlayerRunnerPhase.Idle) { _execution.Dispose(); _execution = null; }
            return result.ExitCode;
        }
        catch (Exception failure) when (failure is not OutOfMemoryException)
        {
            string site = GameLaunch.FailureSite(failure);
            bool storage = failure is UnauthorizedAccessException && site.Contains(":GameStorage.", StringComparison.Ordinal);
            if (!probe) confirmation.ShowError(storage
                ? @"无法写入 %LOCALAPPDATA%\NcmaGames 下的游戏存档目录。请检查当前用户的写入权限。"
                : "无法校验或打开游戏。请检查游戏目录是否完整，并重新取得已验证的版本。", "NcmaPlayer 启动失败");
            Console.Error.WriteLine("game_start_failed:" + failure.GetType().Name + (storage ? ":" + site : ""));
            return 3;
        }
#else
        PlayerOptions options;
        try { options = PlayerOptions.Parse(args); }
        catch (Exception e) when (e is ArgumentException or IOException or NotSupportedException)
        { Console.Error.WriteLine("invalid_arguments"); return 2; }
        if (options.Help) { Console.WriteLine("NcmaPlayer --project <file.ncmaproject> [--headless --ticks N] [--renderer d3d11|null|vulkan|opengl] [--fixed-delta h] [--max-runtime-seconds N] [--report file.json] [--presentation-costs] [--presentation-stages] [--simulation-costs] [--loop-costs] [--loop-stream new-file.ncloop (existing parent)] [--profile new-file.nctrace (development, existing parent)] [--memory-checkpoints (opt-in lifecycle reads, not peak/native/GPU acceptance)] [--max-fps 1..240 (graphical only)] [--window-width W --window-height H (both 1..8192; report contains actual framebuffer)] [--window-mode windowed|borderless-pixels (graphical only; default windowed, borderless is fixed pixels at primary origin, not exclusive fullscreen)]"); return 0; }
        if (options.Version) { Console.WriteLine("NcmaPlayer M14 / report v2 / scene JSON v1"); return 0; }
        int cancelled = 0;
        ConsoleCancelEventHandler cancel = (_, e) => { e.Cancel = true; Interlocked.Exchange(ref cancelled, 1); };
        Console.CancelKeyPress += cancel;
        try
        {
            string manifest = Path.Combine(AppContext.BaseDirectory, Ncma.Application.DeploymentManifest.FileName);
            if (File.Exists(manifest))
            {
                try { Ncma.Application.DeploymentManifest.Validate(AppContext.BaseDirectory); }
                catch { Console.Error.WriteLine("deployment_manifest_failed"); return 3; }
            }
            if(_execution is not null){Console.Error.WriteLine("player_shutdown_retained");return 6;}
            _execution=new PlayerRunner();
            // Bounded/headless runs never prompt. Interactive standalone Player uses the
            // same default-No, renderer-independent local confirmation as the Editor.
            var confirmation=new Ncma.Platform.WindowsConfirmation();
            var result = _execution.Run(options, () => Volatile.Read(ref cancelled) != 0,
                confirmGraphicsRecovery:options.Headless||options.Ticks is not null?null:
                    request=>Volatile.Read(ref cancelled)==0&&confirmation.Confirm(request.Message,"NcmaPlayer 图形恢复"));
            Console.WriteLine($"player_result exit={result.ExitCode} tick={result.Tick} state={result.State} reason={result.Reason}");
            if (result.ExitCode != 0) Console.Error.WriteLine(result.Reason);
            if(_execution.Status.Phase==PlayerRunnerPhase.Idle){_execution.Dispose();_execution=null;}
            return result.ExitCode;
        }
        finally { Console.CancelKeyPress -= cancel; }
#endif
    }
}
