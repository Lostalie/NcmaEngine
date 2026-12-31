using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Ncma.Editor.Services;

// Private, non-breakaway Job assigned at process creation. Workflow workers
// also die with their owner. Other launchers (including Player) keep their policy.
// https://learn.microsoft.com/en-us/windows/win32/api/processthreadsapi/nf-processthreadsapi-updateprocthreadattribute
internal sealed class WorkflowWindowsProcess
{
    private SafeKernelHandle? job, process;
    private bool attempted;
    internal uint ProcessId { get; private set; }
    internal bool Started => process is not null;
    internal static string Quote(string value)
    {
        if (value.Any(char.IsControl)) throw new IOException("workflow_argument_control");
        var result = new StringBuilder("\""); int slashes = 0;
        foreach (char c in value) {
            if (c == '\\') { slashes++; continue; }
            result.Append('\\', c == '"' ? slashes * 2 + 1 : slashes); result.Append(c); slashes = 0;
        }
        return result.Append('\\', slashes * 2).Append('"').ToString();
    }
    internal static string WorkerEnvironment(string runner, string scratch, bool gamePreview = false, bool gameProbe = false, bool isolated = false)
    {
        string windows = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Windows);
        // No ambient credentials, proxy variables, SDK hooks or executable search extensions.
        // Windows PowerShell 5.1 consults PATHEXT even for the pinned absolute Git executable.
        var env = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
            ["SystemRoot"] = windows, ["WINDIR"] = windows, ["SystemDrive"] = Path.GetPathRoot(windows)![..2],
            ["TEMP"] = scratch, ["TMP"] = scratch,
            ["PATH"] = Path.GetDirectoryName(runner) + ";" + Path.Combine(windows, "System32"),
            ["PATHEXT"] = ".EXE",
            ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["POWERSHELL_TELEMETRY_OPTOUT"] = "1", ["POWERSHELL_UPDATECHECK"] = "Off" };
        if (gameProbe) env.Add("NCMA_GAME_PROBE", isolated ? "isolated" : "1");
        if (gamePreview) env.Add("NCMA_GAME_PREVIEW", "1");
        return string.Join('\0', env.Select(p => p.Key + "=" + p.Value)) + "\0\0";
    }
    private AnonymousPipeServerStream? consoleInput;
    private SafeConsoleHandle? terminal;
    // CREATE_NO_WINDOW still creates a conhost in the worker Job. A capture
    // lease must have exactly one live Job member after compiler/Git exit.
    // Own the hidden console separately; never subtract a PID from accounting.
    private void AttachCaptureConsole(nint attributes)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) throw new PlatformNotSupportedException("workflow_capture_console_required");
        consoleInput = new AnonymousPipeServerStream(PipeDirection.Out);
        // No user input; keep the writer alive. Discard terminal output without
        // a bounded pipe that could block console shutdown. IPC stays separate.
        using var sink = CreateFileW(@"\\.\NUL", 0x40000000, 3, 0, 3, 0, 0);
        if (sink.IsInvalid || CreatePseudoConsole((25 << 16) | 80, consoleInput.ClientSafePipeHandle, sink, 0, out terminal) != 0)
            throw new IOException("workflow_capture_console_create");
        consoleInput.DisposeLocalCopyOfClientHandle();
        if (!UpdateProcThreadAttribute(attributes, 0, 0x00020016, terminal.DangerousGetHandle(), (nuint)nint.Size, 0, 0))
            throw new IOException("workflow_capture_console_attribute");
    }
    internal void Start(string runner, string worker, string pipe, string scratch, bool capture = false)
        => StartCore(runner, Quote(runner) + " -NoLogo -NoProfile -NonInteractive -File " + Quote(worker) + " -PipeName " + Quote(pipe),
            WorkerEnvironment(runner, scratch), scratch, capture, killOnClose: true);

    internal void StartExport(Ncma.Export.GameSdkCommand command)
        => StartCore(command.Executable, command.Line, command.EnvironmentBlock, command.Work, false);

    internal void StartBehaviour(BehaviourCompilerCommand compiler)
        => StartCore(compiler.Executable, compiler.CommandLine, compiler.EnvironmentBlock, compiler.OutputDirectory, false);

    internal void StartCompiler(PluginCompilerCommand compiler)
        => StartCore(compiler.Executable, compiler.CommandLine, compiler.EnvironmentBlock, compiler.OutputDirectory, false);

    // Only the publisher can mint this single-use, receipt-bound command after
    // the install review. No path, CLI flags or shell input from the caller.
    internal void StartVerifiedPlayer(Ncma.Export.GameHostCommand approved)
    {
        approved.ConsumeVerifiedLaunch();
        StartCore(approved.Executable, Quote(approved.Executable), approved.EnvironmentBlock,
            approved.WorkingDirectory, capture: false, playerWindow: true);
    }

    private void StartCore(string runner, string commandLine, string environmentBlock, string scratch, bool capture,
        bool playerWindow = false, bool killOnClose = false)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10) || !System.Environment.Is64BitProcess) throw new PlatformNotSupportedException("workflow_windows64_required");
        if (attempted) throw new IOException("workflow_process_single_use"); attempted = true;
        job = CreateJobObjectW(0, null);
        if (job.IsInvalid) throw new IOException("workflow_job_create_failed");
        // The unnamed Job handle is non-inheritable. Arm the last-handle
        // fallback before CreateProcessW, including the handshake window.
        if (killOnClose) {
            const int JobObjectExtendedLimitInformation = 9;
            const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;
            var limits = new ExtendedLimits { Basic = new() { LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE } };
            if (!SetInformationJobObject(job, JobObjectExtendedLimitInformation, in limits, (uint)Marshal.SizeOf<ExtendedLimits>()))
                throw new IOException("workflow_job_limit_failed", new System.ComponentModel.Win32Exception(Marshal.GetLastPInvokeError()));
        }
        // Atomic job assignment: unsupported/nested-job policy errors fail closed.
        int count = capture ? 2 : 1;
        nint bytes = 0; _ = InitializeProcThreadAttributeList(0, count, 0, ref bytes);
        if (bytes <= 0 || bytes > 65536) throw new IOException("workflow_attribute_size");
        nint attributes = Marshal.AllocHGlobal(bytes), handles = Marshal.AllocHGlobal(nint.Size), environment = 0;
        bool initialized = false;
        try {
            if (!InitializeProcThreadAttributeList(attributes, count, 0, ref bytes)) throw new IOException("workflow_attribute_init");
            initialized = true; Marshal.WriteIntPtr(handles, job.DangerousGetHandle());
            if (!UpdateProcThreadAttribute(attributes, 0, 0x0002000D, handles, (nuint)nint.Size, 0, 0)) throw new IOException("workflow_job_attribute");
            if (capture) AttachCaptureConsole(attributes);
            // Pinning the runner EXE does NOT establish its whole runtime closure.
            environment = Marshal.StringToHGlobalUni(environmentBlock);
            var startup = new StartupInfoEx { Info = new StartupInfo { Size = Marshal.SizeOf<StartupInfoEx>(), Flags = playerWindow ? 0u : 1u, ShowWindow = 0 }, Attributes = attributes };
            var command = new StringBuilder(commandLine);
            if (!CreateProcessW(runner, command, 0, 0, false, (capture ? 0u : 0x08000000u) | 0x00080000 | 0x00000400, environment, scratch, ref startup, out var info))
                throw new IOException("workflow_process_create_failed");
            process = new SafeKernelHandle(info.Process); ProcessId = info.ProcessId;
            using var thread = new SafeKernelHandle(info.Thread);
        } finally {
            if (environment != 0) Marshal.FreeHGlobal(environment);
            if (initialized) DeleteProcThreadAttributeList(attributes);
            Marshal.FreeHGlobal(handles); Marshal.FreeHGlobal(attributes);
        }
    }
    // The worker may have exited before its children. Keep the Job open
    // for accounting even after termination. Never infer ownership from a PID.
    internal void TerminateTree()
    {
        const uint ERROR_CANCELLED = 1223;
        if (!Started) return;
        if (job is null || job.IsClosed || job.IsInvalid) throw new IOException("workflow_job_handle_missing");
        if (!TerminateJobObject(job, ERROR_CANCELLED))
            throw new IOException("workflow_job_terminate_failed", new System.ComponentModel.Win32Exception(Marshal.GetLastPInvokeError()));
    }
    internal (bool RootExited, uint ActiveProcesses, int? ExitCode) Observe()
    {
        if (job is null || job.IsInvalid) return (!Started, 0, null);
        if (!QueryInformationJobObject(job, 1, out var accounting, (uint)Marshal.SizeOf<Accounting>(), 0)) throw new IOException("workflow_job_query_failed");
        if (process is null) return (true, accounting.ActiveProcesses, null);
        uint wait = WaitForSingleObject(process, 0);
        if (wait == 0x102) return (false, accounting.ActiveProcesses, null);
        if (wait != 0 || !GetExitCodeProcess(process, out uint code)) throw new IOException("workflow_process_query_failed");
        return (true, accounting.ActiveProcesses, unchecked((int)code));
    }
    // Timeout-only hint. Membership can change during sampling, so these
    // labels never participate in drain, cancellation or process ownership.
    internal string DescribeJobMembers()
    {
        if (job is null || job.IsInvalid || job.IsClosed) return "unavailable";
        const int limit = 16, header = 8;
        int size = header + limit * nint.Size;
        nint data = Marshal.AllocHGlobal(size);
        try {
            if (!QueryJobIds(job, 3, data, (uint)size, out uint used) || used < header) return "unavailable";
            int count = Marshal.ReadInt32(data, 4);
            if (count is < 0 or > limit || header + count * nint.Size > used) return "unavailable";
            var labels = new string[count];
            for (int i = 0; i < count; ++i) {
                int pid = checked((int)Marshal.ReadIntPtr(data, header + i * nint.Size));
                try {
                    using var member = System.Diagnostics.Process.GetProcessById(pid);
                    labels[i] = member.ProcessName.ToLowerInvariant() switch {
                        "powershell" or "pwsh" => "worker",
                        "conhost" => "console",
                        "mspdbsrv" => "pdb-server",
                        "vctip" => "vctip",
                        "dotnet" => "dotnet",
                        "cmake" or "ninja" or "cl" or "link" => "build-tool",
                        _ => "other"
                    };
                } catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception) {
                    labels[i] = "unavailable";
                }
            }
            return count == 0 ? "none" : string.Join(',', labels);
        } finally { Marshal.FreeHGlobal(data); }
    }
    internal SafeFileHandle DuplicateFile(long borrowed)
    {
        if (process is null || borrowed <= 0) throw new IOException("workflow_borrowed_handle");
        if (!DuplicateHandle(process, (nint)borrowed, GetCurrentProcess(), out var local, 0, false, 2)) throw new IOException("workflow_handle_duplicate_failed");
        try { WorkflowPhysicalPins.ValidateHandle(local); return local; } catch { local.Dispose(); throw; }
    }
    internal void CloseDrained()
    {
        var state = Observe();
        if (!state.RootExited || state.ActiveProcesses != 0) throw new IOException("workflow_process_not_drained");
        terminal?.Dispose(); consoleInput?.Dispose();
        process?.Dispose(); job?.Dispose(); process = null; job = null;
    }
    private sealed class SafeConsoleHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public SafeConsoleHandle() : base(true) { }
        protected override bool ReleaseHandle() { ClosePseudoConsole(handle); return true; }
    }
    private sealed class SafeKernelHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public SafeKernelHandle() : base(true) { }
        internal SafeKernelHandle(nint value) : base(true) => SetHandle(value);
        protected override bool ReleaseHandle() => CloseHandle(handle);
    }
    [StructLayout(LayoutKind.Sequential)] private struct StartupInfo { public int Size; public nint Reserved, Desktop, Title; public uint X, Y, XSize, YSize, XCount, YCount, Fill, Flags; public ushort ShowWindow, ReservedSize; public nint ReservedBytes, Input, Output, Error; }
    [StructLayout(LayoutKind.Sequential)] private struct StartupInfoEx { public StartupInfo Info; public nint Attributes; }
    [StructLayout(LayoutKind.Sequential)] private struct ProcessInfo { public nint Process, Thread; public uint ProcessId, ThreadId; }
    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long ProcessTime, JobTime;
        public uint LimitFlags;
        public nuint MinimumWorkingSet, MaximumWorkingSet;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass, SchedulingClass;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public ulong ReadOperations, WriteOperations, OtherOperations, ReadBytes, WriteBytes, OtherBytes;
        public nuint ProcessMemoryLimit, JobMemoryLimit, PeakProcessMemory, PeakJobMemory;
    }
    [StructLayout(LayoutKind.Sequential)] private struct Accounting { public long User, Kernel, PeriodUser, PeriodKernel; public uint PageFaults, TotalProcesses, ActiveProcesses, Terminated; }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint creation, uint flags, nint template);
    [DllImport("kernel32.dll")] private static extern int CreatePseudoConsole(int size, SafePipeHandle input, SafeFileHandle output, uint flags, out SafeConsoleHandle terminal);
    [DllImport("kernel32.dll")] private static extern void ClosePseudoConsole(nint terminal);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern SafeKernelHandle CreateJobObjectW(nint security, string? name);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool SetInformationJobObject(SafeKernelHandle job, int kind, in ExtendedLimits limits, uint size);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool TerminateJobObject(SafeKernelHandle job, uint exitCode);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool InitializeProcThreadAttributeList(nint list, int count, uint flags, ref nint bytes);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool UpdateProcThreadAttribute(nint list, uint flags, nuint attribute, nint value, nuint bytes, nint previous, nint returned);
    [DllImport("kernel32.dll")] private static extern void DeleteProcThreadAttributeList(nint list);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool CreateProcessW(string application, StringBuilder command, nint processSecurity, nint threadSecurity, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint flags, nint environment, string directory, ref StartupInfoEx startup, out ProcessInfo info);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool QueryInformationJobObject(SafeKernelHandle job, int kind, out Accounting result, uint size, nint returned);
    [DllImport("kernel32.dll", EntryPoint = "QueryInformationJobObject", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)] private static extern bool QueryJobIds(SafeKernelHandle job, int kind, nint result, uint size, out uint returned);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern uint WaitForSingleObject(SafeKernelHandle process, uint timeout);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetExitCodeProcess(SafeKernelHandle process, out uint code);
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool DuplicateHandle(SafeKernelHandle source, nint sourceHandle, nint target, out SafeFileHandle result, uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint options);
    [DllImport("kernel32.dll")] private static extern nint GetCurrentProcess();
    [DllImport("kernel32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool CloseHandle(nint handle);
}
