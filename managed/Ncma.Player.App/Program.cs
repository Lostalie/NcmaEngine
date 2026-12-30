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
        if (_execution is not null) return 6;
        try
        {
            string root = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
            using var game = new GameLaunch(root, GameLink.Create(),
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                preview: Environment.GetEnvironmentVariable("NCMA_GAME_PREVIEW") == "1");
            _execution = new PlayerRunner();
            var result = _execution.RunShipping(game);
            if (_execution.Status.Phase == PlayerRunnerPhase.Idle) { _execution.Dispose(); _execution = null; }
            return result.ExitCode;
        }
        catch (Exception failure) when (failure is not OutOfMemoryException)
        {
            Console.Error.WriteLine("game_start_failed:" + failure.GetType().Name);
            return 3;
        }
#else
        PlayerOptions options;
        try { options = PlayerOptions.Parse(args); }
        catch (Exception e) when (e is ArgumentException or IOException or NotSupportedException)
        { Console.Error.WriteLine("invalid_arguments"); return 2; }
        if (options.Help) { Console.WriteLine("NcmaPlayer --project <file.ncmaproject> [--headless --ticks N] [--renderer d3d11|null|vulkan] [--fixed-delta h] [--max-runtime-seconds N] [--report file.json] [--presentation-costs] [--presentation-stages] [--simulation-costs] [--loop-costs] [--loop-stream new-file.ncloop (existing parent)] [--profile new-file.nctrace (development, existing parent)] [--memory-checkpoints (opt-in lifecycle reads, not peak/native/GPU acceptance)] [--max-fps 1..240 (graphical only)] [--window-width W --window-height H (both 1..8192; report contains actual framebuffer)] [--window-mode windowed|borderless-pixels (graphical only; default windowed, borderless is fixed pixels at primary origin, not exclusive fullscreen)]"); return 0; }
        if (options.Version) { Console.WriteLine("NcmaPlayer M2.7 / report v1 / scene JSON v1"); return 0; }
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
