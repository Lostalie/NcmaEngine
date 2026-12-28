using System.Diagnostics;
using Ncma.Editor.Services;

namespace Ncma.Export;

// No command fields originate in authoring files. Even scene and game names
// are emitted as data only; the executable, project names and switches are fixed.
internal sealed class GameSdkCommand
{
    internal string Executable { get; }
    internal string Work { get; }
    internal string Line { get; }
    internal string EnvironmentBlock { get; }
    internal string Name { get; }

    internal GameSdkCommand(string work, bool host, bool restore, bool selfContained, bool debug)
    {
        Executable = Path.Combine(PluginOfflinePack.InstalledRoot, "dotnet.exe");
        Work = WorkflowPhysicalPins.Absolute(work);
        string project = host ? "Player" : "Logic";
        string action = restore ? "restore" : host ? "publish" : "build";
        Name = project + "-" + action;
        string config = debug ? "Debug" : "Release";
        var args = new List<string> { Executable, action, project + "/" + project + ".csproj",
            "--verbosity", "quiet", "--disable-build-servers", "-p:Configuration=" + config,
            "-p:UseSharedCompilation=false", "-p:ImportDirectoryBuildProps=false", "-p:ImportDirectoryBuildTargets=false",
            "-p:ImportDirectoryPackagesProps=false", "-p:ImportUserLocationsByWildcardBeforeMicrosoftCommonProps=false",
            "-p:NuGetAudit=false", "-p:RestoreUseStaticGraphEvaluation=false", "-m:1", "-nr:false" };
        if (host)
        {
            args.Add("-p:RuntimeIdentifier=win-x64");
            args.Add("-p:SelfContained=" + (selfContained ? "true" : "false"));
        }
        if (restore)
        {
            args.AddRange(["--configfile", Path.Combine(Work, "NuGet.Config"), "--source", Path.Combine(Work, "feed"),
                "--packages", Path.Combine(Work, "packages"), "--disable-parallel"]);
        }
        else args.AddRange(["--no-restore", "--output", host ? "published" : "compiled"]);
        args.AddRange(["-noAutoResponse", "-fl", "-flp:logfile=logs/" + Name + ".log;verbosity=normal;encoding=UTF-8"]);
        Line = string.Join(" ", args.Select(WorkflowWindowsProcess.Quote));
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string home = Path.Combine(Work, "local");
        string dotnet = Path.GetDirectoryName(Executable)!;
        var env = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["SystemRoot"] = windows, ["WINDIR"] = windows, ["SystemDrive"] = Path.GetPathRoot(windows)![..2],
            ["TEMP"] = home, ["TMP"] = home, ["USERPROFILE"] = home, ["LOCALAPPDATA"] = home, ["APPDATA"] = home,
            // NuGet resolves machine-wide paths even with an explicit offline
            // config. Keep its mutable roots inside this one export.
            ["ProgramData"] = home, ["ALLUSERSPROFILE"] = home,
            ["ProgramFiles"] = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            ["ProgramFiles(x86)"] = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            ["ProgramW6432"] = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            ["NUGET_SCRATCH"] = Path.Combine(home, "scratch"),
            ["PATH"] = dotnet + ";" + Path.Combine(windows, "System32"),
            ["PATHEXT"] = ".EXE", ["DOTNET_ROOT"] = dotnet, ["DOTNET_CLI_HOME"] = home,
            ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["DOTNET_GENERATE_ASPNET_CERTIFICATE"] = "false",
            ["DOTNET_ADD_GLOBAL_TOOLS_TO_PATH"] = "false", ["DOTNET_MULTILEVEL_LOOKUP"] = "0",
            ["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"] = "true", ["DOTNET_NOLOGO"] = "1",
            ["NUGET_PACKAGES"] = Path.Combine(Work, "packages"), ["DOTNET_CLI_UI_LANGUAGE"] = "en-US",
            ["MSBUILDDISABLENODEREUSE"] = "1", ["MSBuildEnableWorkloadResolver"] = "false"
        };
        EnvironmentBlock = string.Join('\0', env.Select(p => p.Key + "=" + p.Value)) + "\0\0";
    }

    // The editor owns the background operation until every child has naturally
    // exited. A timeout or cancel stops subsequent work, not another SDK's processes.
    internal void Execute(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var job = new WorkflowWindowsProcess();
        long start = Stopwatch.GetTimestamp();
        bool timeout = false;
        int? code = null;
        try { job.StartExport(this); }
        finally
        {
            for (;;)
            {
                if (Stopwatch.GetElapsedTime(start) >= TimeSpan.FromMinutes(10)) timeout = true;
                (bool RootExited, uint ActiveProcesses, int? ExitCode) state;
                try { state = job.Observe(); }
                catch (IOException) { timeout = true; Thread.Sleep(200); continue; }
                if (state.RootExited && state.ActiveProcesses == 0)
                {
                    code = state.ExitCode;
                    job.CloseDrained();
                    break;
                }
                Thread.Sleep(40);
            }
        }
        token.ThrowIfCancellationRequested();
        if (timeout) throw new IOException("export_sdk_timeout");
        if (code != 0) throw new IOException("export_sdk_" + Name.Replace('-', '_') + "_failed");
        string file = Path.Combine(Work, "logs", Name + ".log");
        using var pins = new WorkflowPhysicalPins();
        _ = pins.Observe(file, 32 * 1024 * 1024);
    }
}
