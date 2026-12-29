using System.Security.Cryptography;

namespace Ncma.Editor.Services;

public sealed partial class PluginSettingsSession
{
    public PluginSelectionReview? SelectionReview { get; private set; }
    public PluginSelectionReceipt? LastSelection { get; private set; }
    public bool SelectionExpired => SelectionReview is { } p && SelectionTimedOut(p);

    private bool SelectionTimedOut(PluginSelectionReview p)
    {
        var elapsed = clock.GetElapsedTime(p.Created);
        return elapsed < TimeSpan.Zero || elapsed >= TimeSpan.FromSeconds(PluginSelectionReview.LifetimeSeconds);
    }

    public PluginSelectionReview ReviewSelection()
    {
        Verify();
        if (Stale || Compiling || CompilationReview is not null || ValidationReview is not null ||
            InstallationReview is not null || SelectionReview is not null || Installation is not { } installed)
            throw new InvalidOperationException("plugin_selection_install_required");
        VerifyInstallation(installed);
        using var pins = new WorkflowPhysicalPins();
        var current = new PluginProjectSnapshot(path, scan: true);
        string stamp = SelectionStamp(current, pins, out _);
        return SelectionReview = new(Guid.NewGuid(), clock.GetTimestamp(), path, current, installed, stamp);
    }

    public void CancelSelection()
    {
        VerifyOwner();
        SelectionReview = null;
    }

    // The settings directory may not exist on the first registration. Never
    // adopt an unreferenced file, alternate casing or a redirected ancestor.
    private string SelectionStamp(PluginProjectSnapshot current, WorkflowPhysicalPins pins, out bool createFolder)
    {
        string project = Path.GetDirectoryName(path)!;
        string folder = Path.Combine(project, "Settings");
        string settings = Path.Combine(folder, "Plugins.json");
        var exact = new EnumerationOptions {
            MatchCasing = MatchCasing.CaseInsensitive, MatchType = MatchType.Simple, AttributesToSkip = 0, IgnoreInaccessible = false
        };
        bool Exists(string file)
        {
            var paths = Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(file)!, Path.GetFileName(file), exact)
                .Take(2).ToArray();
            if (paths.Length == 0) return false;
            if (paths.Length != 1 || paths[0] != file) throw new IOException("plugin_selection_ambiguous");
            return true;
        }
        pins.Directory(project);
        createFolder = !Exists(folder);
        if (!createFolder) pins.Directory(folder);
        if ((!createFolder && Exists(settings)) != (current.SettingsBytes is not null))
            throw new IOException("plugin_selection_occupied");

        // Only the target itself must be releasable for File.Replace. Ancestor
        // handles stay in the caller's lease through publication and readback.
        using var observed = new WorkflowPhysicalPins();
        string Identity(string file, byte[] bytes)
        {
            if (observed.Observe(file, 65536).Sha256 != Convert.ToHexString(SHA256.HashData(bytes)))
                throw new IOException("plugin_selection_changed");
            return observed.ObservedIdentity(file);
        }
        return WorkflowEvidenceRules.Digest(new {
            directory = pins.ObservedIdentity(project), project = Identity(path, current.ProjectBytes),
            parent = createFolder ? null : pins.ObservedIdentity(folder),
            settings = current.SettingsBytes is null ? null : Identity(settings, current.SettingsBytes)
        });
    }

    public PluginSelectionReceipt ConfirmSelection(PluginSelectionReview approved)
    {
        Verify();
        if (approved is null || !ReferenceEquals(SelectionReview, approved))
            throw new InvalidOperationException("plugin_selection_not_current");
        SelectionReview = null;
        if (SelectionTimedOut(approved)) throw new InvalidOperationException("plugin_selection_expired");
        var installed = approved.Installation;
        VerifyInstallation(installed);
        using var pins = new WorkflowPhysicalPins(1024);
        var directory = new PluginInstallationOutput(pins, path, ReviewedSource!, installed.Plan.Validation, installed: true);
        directory.Verify(installed);
        var before = new PluginProjectSnapshot(path, scan: true);
        var stamp = SelectionStamp(before, pins, out bool createFolder);
        var check = new PluginSelectionReview(approved.Id, approved.Created, path, before, installed, stamp);
        if (check.Fingerprint != approved.Fingerprint)
            throw new InvalidOperationException("plugin_selection_changed");

        string root = Path.GetDirectoryName(path)!;
        string settings = Path.Combine(root, "Settings", "Plugins.json");
        string destination = check.FirstSelection ? path : settings;
        string token = check.Id.ToString("N");
        string temp = destination + "." + token + ".tmp";
        string backup = destination + "." + token + ".bak";
        byte[] oldBytes = check.FirstSelection ? before.ProjectBytes : before.SettingsBytes!;
        byte[] newBytes = check.FirstSelection ? check.ProjectBytes : check.SettingsBytes;
        static void WriteNew(string name, byte[] bytes)
        {
            using var stream = new FileStream(name, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
            stream.Write(bytes);
            stream.Flush(true);
        }
        if (SelectionTimedOut(approved)) throw new InvalidOperationException("plugin_selection_expired");
        Stale = true;
        RecoveryName = Path.GetRelativePath(root, backup).Replace('\\', '/');
        try
        {
            WriteNew(temp, newBytes);
            using var old = Pin(destination, oldBytes);
            using var candidate = Pin(temp, newBytes);
            WorkflowPhysicalPins.ValidateHandle(old.SafeFileHandle, false);
            WorkflowPhysicalPins.ValidateHandle(candidate.SafeFileHandle, false);
            if (SelectionStamp(before, pins, out _) != stamp ||
                new PluginProjectSnapshot(path, scan: true).Revision != before.Revision)
                throw new IOException("plugin_selection_changed");
            WriteNew(backup, oldBytes);
            pins.File(backup, Convert.ToHexString(SHA256.HashData(oldBytes)), oldBytes.Length);
            if (check.FirstSelection)
            {
                if (createFolder) pins.CreateStageChild(root, "Settings");
                WriteNew(settings, check.SettingsBytes);
                pins.File(settings, check.SettingsSha256, check.SettingsBytes.Length);
            }
            candidate.Dispose(); // ReplaceFile opens the replacement for writing on Windows.
            File.Replace(temp, destination, null);
            var published = new PluginProjectSnapshot(path, scan: true);
            if (!published.Saved.IsConsistent || published.Revision != check.ProposedRevision)
                throw new IOException("plugin_selection_publish");
            directory.Verify(installed);
            var result = new PluginSelectionReceipt(check.Id, published.Saved.ProjectId, installed.Plan.PluginId,
                installed.RelativeManifest, before.Revision, published.Revision, check.Fingerprint,
                installed.ReceiptSha256, RecoveryName);
            AdoptSelection(published);
            snapshot = published;
            Draft = Saved;
            prior = null;
            LastWrite = null;
            registered[installed.Plan.PluginId] = installed;
            LastSelection = result;
            RecoveryName = null;
            Stale = false;
            return result;
        }
        finally
        {
            Runtime = null;
            Build = null;
            InvalidateReview();
        }
    }

    private readonly Dictionary<string, PluginInstallationReceipt> registered = new(StringComparer.Ordinal);
}
