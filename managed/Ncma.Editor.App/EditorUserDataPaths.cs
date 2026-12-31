using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace Ncma.Editor.App;

// Executables, dependencies and package manifests are immutable inputs, never user storage.
// This is host composition only: no model/MCP setting, credential storage or new wire surface.
internal static class EditorUserDataPaths
{
    internal static string ForHost(string? projectRoot, bool transient, Guid run)
    {
        // Select the profile by process integrity before any storage access.
        // Never retry an IO error in a different location or relocate existing data.
        string? low = OperatingSystem.IsWindows() ? WindowsLowProfile() : null;
        return Resolve(AppContext.BaseDirectory, projectRoot,
            low ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify),
            low ?? Path.GetTempPath(), transient, run);
    }

    [SupportedOSPlatform("windows")]
    internal static unsafe string? WindowsLowProfile()
    {
        // GetCurrentProcessToken() returns a query-only pseudo-handle. The first
        // field of TOKEN_MANDATORY_LABEL points to the SID in this same buffer.
        const nint currentProcessToken = -4;
        const int tokenIntegrityLevel = 25;
        const int bufferSize = 128; // SID_AND_ATTRIBUTES plus SECURITY_MAX_SID_SIZE
        nint* label = stackalloc nint[bufferSize / sizeof(nint)];
        if (!GetTokenInformation(currentProcessToken, tokenIntegrityLevel, (nint)label, bufferSize, out _))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        if (!new SecurityIdentifier(label[0]).IsWellKnown(WellKnownSidType.WinLowLabelSid))
            return null;

        Guid localAppDataLow = new("A520A1A4-1780-4FF6-BD18-167343C5AF16");
        const uint dontVerify = 0x4000; // Resolve validates ancestors before the first write.
        int result = SHGetKnownFolderPath(in localAppDataLow, dontVerify, 0, out nint path);
        try
        {
            Marshal.ThrowExceptionForHR(result);
            return Marshal.PtrToStringUni(path) ?? throw new IOException("editor_low_profile_unavailable");
        }
        finally { Marshal.FreeCoTaskMem(path); }
    }

    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool GetTokenInformation(nint token, int informationClass, nint buffer, int size, out int length);

    [DllImport("shell32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int SHGetKnownFolderPath(in Guid folder, uint flags, nint token, out nint path);

    internal static string Resolve(string applicationRoot, string? projectRoot,
        string localDataRoot, string temporaryRoot, bool transient, Guid run)
    {
        string app = Absolute(applicationRoot);
        if (run == Guid.Empty) throw new ArgumentException("editor_user_data_run_required");
        string root = transient
            ? Path.Combine(Absolute(temporaryRoot), "NcmaEngine", "EditorRuns", run.ToString("N"))
            : projectRoot is null
                ? Path.Combine(Absolute(localDataRoot), "NcmaEngine", "Editor")
                : Path.Combine(Absolute(projectRoot), "out", "user");
        if (!transient && projectRoot is not null && (Contains(app, root) || Contains(root, app))) {
            // Bundled samples cannot store state next to their immutable project inputs.
            // Use the canonical project location (not a copied project UUID or this run's
            // UUID) so distinct installations stay isolated and subsequent runs reuse state.
            string project = Absolute(projectRoot);
            string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                OperatingSystem.IsWindows() ? project.ToUpperInvariant() : project)));
            root = Path.Combine(Absolute(localDataRoot), "NcmaEngine", "Projects", key, "Editor");
        }
        root = Path.GetFullPath(root);
        if (Contains(app, root) || Contains(root, app))
            throw new ArgumentException("editor_user_data_overlaps_application");
        // Do not let a user-data junction redirect writes back into the immutable package.
        for (string? part = root; part is not null; part = Path.GetDirectoryName(part))
            if (Path.Exists(part) && (File.GetAttributes(part) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("editor_user_data_link_not_supported");
        return root;
    }

    private static string Absolute(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path))
            throw new ArgumentException("editor_user_data_absolute_root_required");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }
    private static bool Contains(string parent, string child) =>
        string.Equals(parent, child, StringComparison.OrdinalIgnoreCase) ||
        child.StartsWith(Path.EndsInDirectorySeparator(parent) ? parent : parent + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase);
}
