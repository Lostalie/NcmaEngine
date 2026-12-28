using System.Security.AccessControl;
using System.Security.Principal;

namespace Ncma.Scene;

// The only scene asset format. No legacy sniffing, conversion or fallback reader.
public static class SceneDocumentFiles
{
    public const string Extension = ".ncmascene";

    public static string ResolvePath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string full = Path.GetFullPath(path);
        if (!string.Equals(Path.GetExtension(full), Extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Scene assets must use the .ncmascene extension.");
        return full;
    }

    // A reader owns a snapshot of one file, not a lease on its directory entry.
    // Permit atomic replacement while still denying in-place writers.
    internal static FileStream OpenSnapshot(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    private static byte[] Read(string path)
    {
        using var file = OpenSnapshot(path);
        if (file.Length is <= 0 or > SceneDocumentCodec.MaxBytes)
            throw new ArgumentException("Scene asset exceeds the document size limit or is empty.");
        var bytes = new byte[(int)file.Length];
        file.ReadExactly(bytes);
        if (file.ReadByte() != -1) throw new ArgumentException("Scene asset changed while reading.");
        return bytes;
    }

    // Read a bounded, strictly versioned candidate without installing it into any live document.
    public static byte[] ReadBytes(string path)
    {
        byte[] bytes = Read(ResolvePath(path));
        _ = SceneDocumentCodec.Decode(bytes);
        return bytes;
    }

    public static void Load(SceneDocument document, string path)
    {
        ArgumentNullException.ThrowIfNull(document);
        _ = document.CaptureSnapshot(); // Check owner thread and committed boundary before IO.
        document.RestoreBytes(Read(ResolvePath(path))); // Validation and installation are atomic.
    }

    public static void Save(SceneDocument document, string path)
    {
        ArgumentNullException.ThrowIfNull(document);
        document.ValidateAuthoring(); // Shared composition policy, before creating or replacing a file.
        byte[] bytes = document.CaptureBytes(); // Validate the complete payload before touching disk.
        string full = ResolvePath(path);
        string directory = Path.GetDirectoryName(full)!;
        string temporary = Path.Combine(directory, "." + Path.GetFileName(full) + "." + Guid.NewGuid().ToString("N") + ".tmp");
        bool ownsTemporary = false;
        string stage = "validate";
        try
        {
            bool replace = File.Exists(full);
            if (replace) _ = SceneDocumentCodec.Decode(Read(full));
            stage = "prepare";
            Directory.CreateDirectory(directory);
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                ownsTemporary = true;
                stage = "write";
                file.Write(bytes);
                file.Flush(true);
            }
            // Do not switch a create into an unvalidated overwrite if another file appeared.
            stage = replace ? "replace" : "create";
            if (replace) File.Replace(temporary, full, null);
            else File.Move(temporary, full);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Never retry, delete the destination or overwrite it non-atomically.
            // ReplaceFile may fail after removing the old name: preserve recovery bytes.
            bool targetVisible = File.Exists(full);
            string cleanup = "not-created";
            if (ownsTemporary)
            {
                if (stage == "replace" && (!targetVisible || error.HResult is unchecked((int)0x80070498) or unchecked((int)0x80070499)))
                    cleanup = "recovery-required";
                else
                {
                    try { File.Delete(temporary); cleanup = "removed"; }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                    { cleanup = $"failed:0x{e.HResult:X8}"; }
                }
            }
            string message = $"Atomic scene save failed: path={full}; stage={stage}; native=0x{error.HResult:X8}; " +
                $"targetVisible={targetVisible}; temp={temporary}; cleanup={cleanup}; parent_DELETE_CHILD_deny_ace={ParentDenyEvidence(directory)}; {error.Message}";
            if (error is UnauthorizedAccessException) throw new UnauthorizedAccessException(message, error);
            throw new IOException(message, error);
        }
    }

    // Diagnostic only: a matching ACE on the directory is not an effective-access check.
    private static string ParentDenyEvidence(string directory)
    {
        if (!OperatingSystem.IsWindows()) return "not-applicable";
        try
        {
            var acl = new DirectoryInfo(directory).GetAccessControl(AccessControlSections.Access);
            foreach (FileSystemAccessRule rule in acl.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                if (rule.AccessControlType == AccessControlType.Deny &&
                    (rule.PropagationFlags & PropagationFlags.InheritOnly) == 0 &&
                    (rule.FileSystemRights & FileSystemRights.DeleteSubdirectoriesAndFiles) != 0)
                    return "present";
            return "absent";
        }
        catch (Exception e) when (e is not OutOfMemoryException) { return "unknown"; }
    }
}
