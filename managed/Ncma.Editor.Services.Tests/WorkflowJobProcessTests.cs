using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Testing;

// Real Windows Jobs, pipes and output pins. The SDK runs only a tiny local
// project with fixture Build/Restore targets or this assembly's fixed test
// inventory. Input preparation is synthetic.
internal static class WorkflowJobProcessTests
{
    private const int ErrorCancelled = 1223; // Windows ERROR_CANCELLED, never an SDK exit code.
    private static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    private static void Require(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); }
    private static void Wait(Func<bool> ready, int seconds, Func<string> diagnostic)
    {
        var elapsed = Stopwatch.StartNew();
        while (!ready()) {
            if (elapsed.Elapsed.TotalSeconds >= seconds) throw new TimeoutException(diagnostic());
            Thread.Sleep(15);
        }
    }

    private enum Case { Cancel, Timeout, AbandonRestore, BeforeConnect, Detached, Success, Preparing, AfterCloseAck }
    private sealed class Lease : IWorkflowBuildLease
    {
        public Guid LeaseId { get; } = Guid.NewGuid();
        public WorkflowVerificationTask Task { get; }
        public WorkflowBuildEnvironment Environment { get; }
        internal readonly WorkflowBuildOutput Output;
        internal readonly WorkflowJobProcess Worker;
        internal readonly WorkflowCaptureBridge Capture;
        private readonly WorkflowToolchain tools;

        private bool rejectStop;
        private readonly bool flood;
        internal Lease(string source, string root, string runner, Case test)
        {
            string tool = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.ProgramFiles), @"dotnet\dotnet.exe");
            string sdk = WorkflowToolchain.InspectInstalledVersion(tool);
            string h = Hash(tool);
            rejectStop = test == Case.AbandonRestore;
            flood = test == Case.Timeout;
            string recipe = test switch {
                Case.AbandonRestore => "editor-services-restore-offline-v1",
                Case.Detached => "workflow-contracts-v1",
                _ => "editor-services-build-v1" };
            string prefix = "compiled/" + Guid.NewGuid().ToString("N") + "/runtime/";
            var runtime = new[] { "Ncma.Editor.Services.Tests.dll", "Ncma.Editor.Services.Tests.runtimeconfig.json", "Ncma.Editor.Services.Tests.deps.json" }
                .Select(name => new FileInfo(Path.Combine(AppContext.BaseDirectory, name)))
                .Select(file => new WorkflowEvidenceFile(prefix + file.Name, file.Length, Hash(file.FullName)));
            int seconds = test is Case.Timeout or Case.Detached ? 6 : 25;
            Task = new(new(1, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), h, new(Guid.NewGuid(), 1, 1),
                Guid.NewGuid(), h, h, h, null, recipe, VerificationWorkspace.CompiledConfiguration, "default", sdk, h),
                test == Case.Detached ? runtime : [new("dotnet.exe", new FileInfo(tool).Length, h)],
                test == Case.Detached ? WorkflowTestInventory.Copy(recipe) : []);
            string scripts = Directory.CreateDirectory(Path.Combine(root, "scripts")).FullName;
            foreach (string file in WorkflowCaptureBridge.RequiredHelpers()) {
                string path = Path.Combine(root, file);
                if (test == Case.BeforeConnect && file == "scripts/WorkflowJobWorker.ps1" ||
                    test == Case.Preparing && file == "scripts/WorkflowCaptureWorker.ps1")
                    File.WriteAllText(path, "param([string]$PipeName)\n" + Hold);
                else if (test == Case.AfterCloseAck && file == "scripts/WorkflowCaptureWorker.ps1")
                    File.WriteAllText(path, File.ReadAllText(Path.Combine(source, file)) + "\n" + Hold);
                else if (test == Case.Detached && file == "scripts/WorkflowJobWorker.ps1") {
                    // Spawn before dotnet redirects its output. The child is a
                    // Job member but cannot keep an SDK pipe open accidentally.
                    File.Copy(Path.Combine(source, file), Path.Combine(scripts, "worker.ps1"));
                    File.WriteAllText(Path.Combine(scripts, "hold.ps1"), Hold);
                    File.WriteAllText(path, Detached);
                } else if (file is "scripts/WorkflowCaptureWorker.ps1" or "scripts/WorkflowJobWorker.ps1") File.Copy(Path.Combine(source, file), path);
                else File.WriteAllText(path, file == "scripts/WorkflowBuildInputs.ps1" ? Inputs : "# fixture");
            }
            Environment = new(root, tool, runner, Hash(runner), WorkflowCaptureBridge.RequiredHelpers().Select(file =>
                new WorkflowEvidenceFile(file, new FileInfo(Path.Combine(root, file)).Length, Hash(Path.Combine(root, file)))), TimeSpan.FromSeconds(seconds));
            Output = new(this); Worker = new(Task, Environment);
            var facts = WorkflowCaptureBridgeTests.Facts(Task, Environment);
            facts["outputRoot"] = Output.Command.OutputRoot;
            File.WriteAllText(Path.Combine(scripts, "facts.json"), JsonSerializer.Serialize(facts));
            if (test == Case.Detached) {
                string target = Directory.CreateDirectory(WorkflowTestLayout.RuntimeRoot(Task, root)).FullName;
                foreach (string file in Directory.EnumerateFiles(AppContext.BaseDirectory, "Ncma.*"))
                    if (Path.GetExtension(file) is ".dll" or ".json") File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
            } else {
                string project = Path.Combine(Output.Command.CaptureRoot, "source", Task.Recipe.Project);
                Directory.CreateDirectory(Path.GetDirectoryName(project)!);
                File.WriteAllText(project, Project.Replace("RUNNER", System.Security.SecurityElement.Escape(WorkflowBuildCommand.CommandPath(runner))));
            }
            tools = new(tool, h, sdk); Capture = new(Task, Environment);
            Capture.BeginPreparation();
            if (test == Case.Preparing) return;
            Wait(() => Capture.Snapshot().Ready || Capture.Snapshot().RootExited, 12, () => Capture.Snapshot().ToString());
            Require(Capture.Snapshot().Ready, Capture.Snapshot().ToString());
        }
        public void RequireCurrent() => _ = Capture.ReadPreparedFacts();
        public void Start(WorkflowBuildStartPermit permit)
        {
            Output.Reserve(permit);
            if (Task.Recipe.Kind == WorkflowVerificationKind.Tests)
                File.WriteAllBytes(Path.Combine(Output.Command.OutputRoot, "test-request.json"), WorkflowTestRequestCodec.Encode(Task));
            else File.WriteAllText(Path.Combine(Output.Command.ArtifactsRoot, "hold.ps1"), Hold);
            if (flood) File.WriteAllText(Path.Combine(Output.Command.ArtifactsRoot, "flood"), "");
            Worker.Begin(Output, tools, Capture);
        }
        public void RequestStop()
        {
            if (rejectStop) { rejectStop = false; throw new IOException("fixture failed first stop"); }
            Worker.RequestStop();
        }
        public WorkflowBuildObservation Observe() => Worker.Observe();
        public void Close()
        {
            Output.Close(); Worker.CloseDrained();
            Wait(Capture.TryClose, 10, () => Capture.Snapshot().ToString());
            tools.Dispose();
        }
    }

    private const string Inputs = """
        function Open-WorkflowBuildInputs {
            $pins = [pscustomobject]@{ Files = @(1..4 | ForEach-Object { [IO.File]::OpenRead("$PSScriptRoot\facts.json") }) }
            $pins | Add-Member ScriptMethod BorrowHandles { foreach ($f in $this.Files) { $f.SafeFileHandle.DangerousGetHandle().ToInt64() } }
            $pins | Add-Member ScriptMethod Dispose { foreach ($f in $this.Files) { $f.Dispose() } }
            @{ Capture = @{Pins = $pins}; FactsJson = [IO.File]::ReadAllText("$PSScriptRoot\facts.json") }
        }
        """;
    private const string Project = """
        <Project DefaultTargets="Build">
          <Target Name="Build">
            <Exec WorkingDirectory="$(ArtifactsPath)" StandardOutputImportance="High" Command="&quot;RUNNER&quot; -NoProfile -NonInteractive -File hold.ps1" />
          </Target>
          <Target Name="Restore" DependsOnTargets="Build" />
        </Project>
        """;
    private const string Detached = """
        param([string]$PipeName)
        $ErrorActionPreference = 'Stop'
        $info = [Diagnostics.ProcessStartInfo]::new((Get-Process -Id $PID).Path, '-NoProfile -NonInteractive -File hold.ps1')
        $info.WorkingDirectory = $PSScriptRoot
        $info.UseShellExecute = $false
        $info.CreateNoWindow = $true
        [Diagnostics.Process]::Start($info).Dispose()
        & "$PSScriptRoot\worker.ps1" -PipeName $PipeName
        exit $LASTEXITCODE
        """;
    // A failed assertion can release this fixture without touching other processes.
    private const string Hold = """
        $ErrorActionPreference = 'Stop'
        $lock = [IO.File]::Open("$PSScriptRoot\held", 'CreateNew', 'Write', 'None')
        try {
            [IO.File]::WriteAllText("$PSScriptRoot\pid.tmp", [string]$PID)
            [IO.File]::Move("$PSScriptRoot\pid.tmp", "$PSScriptRoot\pid")
            if (Test-Path -LiteralPath "$PSScriptRoot\flood") { 1..256 | ForEach-Object { 'x' * 4096 } }
            $limit = [Diagnostics.Stopwatch]::StartNew()
            while (!(Test-Path -LiteralPath "$PSScriptRoot\release") -and $limit.Elapsed.TotalSeconds -lt 30) { Start-Sleep -Milliseconds 25 }
        } finally { $lock.Dispose() }
        """;

    internal static IEnumerable<(string, Action)> Cases(string root, string runner)
    {
        foreach (Case test in Enum.GetValues<Case>())
            yield return ("Workflow process tree " + test, () => Run(root, runner, test));
        yield return ("Workflow owner exit closes only its own Job", () => CheckOwnerExit(root, runner));
    }

    // Exit without CloseDrained or a stop signal to exercise last-handle cleanup.
    internal static int OwnerExit(string runner)
    {
        string dir = Environment.CurrentDirectory;
        var worker = new WorkflowWindowsProcess();
        worker.Start(runner, Path.Combine(dir, "hold.ps1"), "fixture", dir);
        Wait(() => File.Exists("exit"), 15, () => "fixture owner deadline");
        GC.KeepAlive(worker);
        return 0;
    }

    private static void CheckOwnerExit(string root, string runner)
    {
        string dir = Directory.CreateDirectory(Path.Combine(root, "out", "verification", "owner-" + Guid.NewGuid().ToString("N"))).FullName;
        File.WriteAllText(Path.Combine(dir, "hold.ps1"), Hold);
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir };
        if (Path.GetFileName(start.FileName).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(typeof(WorkflowJobProcessTests).Assembly.Location);
        start.ArgumentList.Add("--workflow-job-owner-exit"); start.ArgumentList.Add(runner);
        using var owner = Process.Start(start)!;
        try {
            string pidFile = Path.Combine(dir, "pid"); int pid = 0;
            Wait(() => File.Exists(pidFile) && int.TryParse(File.ReadAllText(pidFile), out pid), 10, () => "no child of fixture owner");
            using var child = Process.GetProcessById(pid);
            _ = child.SafeHandle;
            Require(!child.HasExited && !owner.HasExited, "expected a live worker and its owner");
            File.WriteAllText(Path.Combine(dir, "exit"), "");
            Require(owner.WaitForExit(5000) && owner.ExitCode == 0, "fixture owner failed");
            Require(child.WaitForExit(3500), "worker survived its owner");
            using var held = File.Open(Path.Combine(dir, "held"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        } finally {
            File.WriteAllText(Path.Combine(dir, "release"), "");
            File.WriteAllText(Path.Combine(dir, "exit"), "");
            owner.WaitForExit(5000);
        }
    }

    private static void Run(string root, string runner, Case test)
    {
        var lease = new Lease(root, Path.Combine(root, "out", "verification", "job-" + Guid.NewGuid().ToString("N")), runner, test);
        if (test is Case.Preparing or Case.AfterCloseAck) {
            string scripts = Path.Combine(lease.Environment.WorkspaceRoot, "scripts");
            string Diagnostic() => lease.Capture.Snapshot().ToString();
            try {
                using var worker = Process.GetProcessById((int)lease.Capture.Snapshot().WorkerId);
                _ = worker.SafeHandle;
                var wait = Stopwatch.StartNew();
                if (test == Case.AfterCloseAck) lease.Capture.RequestClose();
                Wait(() => File.Exists(Path.Combine(scripts, "pid")), 4, Diagnostic);
                if (test == Case.Preparing) lease.Capture.RequestClose();
                if (!worker.WaitForExit(test == Case.Preparing ? 3000 : 7500)) throw new TimeoutException(Diagnostic());
                Require(worker.ExitCode == ErrorCancelled && (test != Case.AfterCloseAck || wait.Elapsed.TotalSeconds >= 4), Diagnostic());
                Wait(() => lease.Capture.Snapshot().ActiveProcesses == 0, 3, Diagnostic);
                Require(lease.Capture.Snapshot().RetainedCaptureHandles == (test == Case.Preparing ? 0 : 4), Diagnostic());
            } finally {
                File.WriteAllText(Path.Combine(scripts, "release"), "");
                lease.Close();
            }
            using var facts = File.Open(Path.Combine(scripts, "facts.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return;
        }
        var queue = new WorkflowBuildJobs(_ => true);
        var ticket = queue.Review(lease); queue.Approve(ticket, ticket.Fingerprint, true);
        Guid id = lease.Task.Binding.JobId;
        string dir = test is Case.BeforeConnect or Case.Detached ? Path.Combine(lease.Environment.WorkspaceRoot, "scripts") : lease.Output.Command.ArtifactsRoot;
        string held = Path.Combine(dir, "held"), release = Path.Combine(dir, "release");
        string Status() => queue.Poll(id) + " " + lease.Worker.DrainDiagnostic();
        bool Drained() => queue.Poll(id).ExecutionDrained;
        try {
            Require(queue.StartNext(), "queue did not launch");
            int pid = 0;
            Wait(() => {
                if (Drained()) throw new IOException("early exit " + Status());
                string file = Path.Combine(dir, "pid");
                return File.Exists(file) && int.TryParse(File.ReadAllText(file), out pid);
            }, 12, Status);
            using var child = Process.GetProcessById(pid);
            _ = child.SafeHandle; // Bind the observed process before signalling the Job.
            Require(!child.HasExited, "fixture exited early");
            try { using var unexpected = File.OpenRead(held); throw new InvalidOperationException("fixture lock missing"); }
            catch (IOException ex) when ((ex.HResult & 0xffff) == 32) { }
            switch (test) {
                case Case.Success: File.WriteAllText(release, ""); break;
                case Case.Cancel: queue.Cancel(id); break;
                case Case.BeforeConnect:
                    Require(!lease.Worker.SdkStarted, "unexpected client");
                    queue.Shutdown(); break;
                case Case.AbandonRestore:
                    queue.Cancel(id);
                    Require(queue.Poll(id).StopFailureType == nameof(IOException) && !child.HasExited, "expected retained stop failure");
                    queue.Abandon(id); break;
                case Case.Detached:
                    Wait(() => queue.Poll(id) is { ExitCode: 0, ExecutionDrained: false } &&
                        lease.Worker.DrainDiagnostic().Contains("rootExited=True"), 5, Status);
                    Require(!child.HasExited, "child did not outlive its worker");
                    Require(File.Exists(Path.Combine(lease.Output.Command.OutputRoot, "test-results.jsonl")), "missing test journal"); break;
            }
            // No Pump/Poll while the deadline expires or cancellation is delivered.
            if (!child.WaitForExit(test is Case.Timeout or Case.Detached ? 9500 : 3500))
                throw new TimeoutException("descendant still alive " + Status());
            Require(child.ExitCode == (test == Case.Success ? 0 : ErrorCancelled), "unexpected fixture exit " + child.ExitCode);
            Wait(Drained, 5, Status);
            var final = queue.Poll(id);
            Require(final.Outcome == (test switch {
                Case.Success => WorkflowBuildOutcome.ProcessExited,
                Case.Timeout or Case.Detached => WorkflowBuildOutcome.TimedOut,
                _ => WorkflowBuildOutcome.Cancelled }), final.ToString());
            Require(final.Abandoned == (test == Case.AbandonRestore), final.ToString());
            if (test == Case.Timeout) Require(lease.Output.StandardOutputBytes is > 4096 and < 1048576, "expected partial log");
            Require(test == Case.Success ? final.ExitCode == 0 && final.FailureType == "" : final.FailureType.Length > 0, final.ToString());
            Require(final.ExitCode == (test is Case.Detached or Case.Success ? 0 : null), "worker exit must not invent an SDK result");
            using var reopened = File.Open(held, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            // The same executable is also running in a different Job, holding
            // our preparation pins. It must survive until explicitly closed.
            Require(lease.Capture.Snapshot() is { Ready: true, RetainedCaptureHandles: 4 } && final.LeaseRetained, "lost unrelated preparation Job");
            Require(queue.Close(id) && lease.Output.Closed && lease.Capture.Snapshot().ExitCode == 0, "close failed");
            using var log = File.Open(Path.Combine(lease.Output.Command.OutputRoot, "logs", "stdout.log"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            using var pin = File.Open(Path.Combine(lease.Output.Command.OutputRoot, "global.json"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        } finally {
            if (Directory.Exists(dir)) File.WriteAllText(release, "");
            queue.Shutdown();
            Wait(Drained, 12, Status);
            queue.Close(id);
        }
    }
}
