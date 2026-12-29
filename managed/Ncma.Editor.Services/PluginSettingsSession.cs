using System.Collections.Immutable;
using System.Security.Cryptography;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed class PluginWriteReview
{
    internal PluginWriteReview(PluginDraft draft, bool undo, byte[] bytes)
    {
        Draft = draft;
        Undo = undo;
        ExpectedHash = Convert.ToHexString(SHA256.HashData(bytes));
    }

    public PluginDraft Draft { get; }
    public bool Undo { get; }
    public string ExpectedHash { get; }
}

public sealed record PluginSettingsReceipt(Guid ProjectId, bool Undo, string Before, string After, string BackupName);

// One trusted editor session. A write requires a new review on this exact project, not a
// serialized permission, a model response, or a command invoking the runtime extension host.
public sealed partial class PluginSettingsSession
{
    private readonly int owner = Environment.CurrentManagedThreadId;
    private readonly string path;
    private PluginProjectSnapshot snapshot;
    private PluginProjectSnapshot? prior;
    private PluginWriteReview? review;
    private readonly Dictionary<string, bool> pending = new(StringComparer.Ordinal);
    public PluginDraft Draft { get; private set; }
    public PluginDraft Saved => snapshot.Saved;
    public string Revision => snapshot.Revision;
    public ImmutableArray<PluginDomainStatus> Domains => snapshot.Domains;
    public ImmutableArray<PluginScanIssue> Issues => snapshot.Issues;
    public bool Stale { get; private set; }
    public bool CanApply => !Stale && Draft.RestartRequired && Draft.IsConsistent;
    public bool CanUndo => !Stale && !Draft.RestartRequired && prior is not null;
    public PluginSettingsReceipt? LastWrite { get; private set; }
    public string? RecoveryName { get; private set; }
    public bool PendingRestart(string id) => pending.ContainsKey(id);

    private readonly AuthoringSession? authoring;
    private AuthoringStamp authoringStamp;
    public bool IsSelectionCurrent => authoring == null || authoring.Stamp == authoringStamp;

    public PluginSettingsSession(string file) : this(file, null, default) { }

    internal PluginSettingsSession(string file, AuthoringSession? session, AuthoringStamp stamp)
    {
        authoring = session;
        authoringStamp = stamp;
        path = Path.GetFullPath(file);
        snapshot = new(path, scan: false);
        Draft = Saved;
    }

    private void VerifyOwner()
    {
        if (owner != Environment.CurrentManagedThreadId)
            throw new InvalidOperationException("plugin_owner_thread");
    }

    private void Verify()
    {
        VerifyOwner();
        authoring?.RequireCurrent(authoringStamp);
        authoring?.RequireOffline();
    }

    private void AdoptSelection(PluginProjectSnapshot published)
    {
        if (authoring == null) return;
        authoring.Adopt(authoringStamp, CookGraph.Hash(published.ProjectBytes));
        authoringStamp = authoring.Stamp;
    }

    public void Set(string id, bool enabled)
    {
        Verify();
        CancelReview();
        if (authoring != null && id == NetworkPackage.Id)
            throw new InvalidOperationException("请从项目配置与联网试验启停回环，以便同时复核发布配置和共享源码。");
        Draft = Draft.Set(id, enabled);
    }

    public void Reset()
    {
        CancelReview();
        Draft = Saved;
    }

    public void Scan()
    {
        Verify();
        CancelReview();
        if (Draft.RestartRequired) throw new InvalidOperationException("plugin_draft_present");
        Stale = true;
        var next = new PluginProjectSnapshot(path, scan: true);
        if (next.Saved.ProjectId != Saved.ProjectId) throw new InvalidOperationException("plugin_project_changed");
        if (next.Revision != Revision)
        {
            Build = null;
            Runtime = null;
            prior = null;
            if (!next.SettingsBytes.AsSpan().SequenceEqual(snapshot.SettingsBytes)) pending.Clear();
        }
        snapshot = next;
        Draft = Saved;
        Stale = false;
    }

    public void CancelReview()
    {
        VerifyOwner();
        if (Compiling) throw new InvalidOperationException("plugin_compiler_draining");
        InvalidateReview();
    }

    private void InvalidateReview()
    {
        CancelRestart();
        review = null;
        LocalReview = null;
        InvalidateValidation();
        CompilationReview = null;
        Compilation = null;
        CompilationFailure = null;
        PreparationReview = null;
        Prepared = null;
        ReviewedSource = null;
        ReviewedPages = 0;
    }

    public PluginWriteReview Prepare(bool undo = false)
    {
        Verify();
        CancelReview();
        if (undo ? !CanUndo : !CanApply) throw new InvalidOperationException("plugin_write_blocked");
        var proposed = Draft;
        if (undo)
            foreach (var old in prior!.Saved.Saved) proposed = proposed.Set(old.Manifest.Id, old.Enabled);
        if (!proposed.IsConsistent || !proposed.RestartRequired) throw new InvalidOperationException("plugin_write_blocked");
        var bytes = undo ? prior!.SettingsBytes! : snapshot.Render(proposed);
        Validate(proposed, bytes);
        return review = new(proposed, undo, bytes);
    }

    // Recheck the bytes on disk even for evidence delivered to a previously opened
    // session. A missing or malformed input must invalidate the old observation too.
    private PluginProjectSnapshot RequireCurrent(string error, byte[]? proposal = null)
    {
        Stale = true;
        try
        {
            var candidate = new PluginProjectSnapshot(path, scan: proposal is not null || !Domains.IsEmpty, proposal: proposal);
            if (candidate.Revision != Revision) throw new InvalidOperationException(error);
            Stale = false;
            return candidate;
        }
        finally
        {
            if (Stale)
            {
                InvalidateReview();
                Build = null;
                Runtime = null;
            }
        }
    }

    private void Validate(PluginDraft proposed, byte[] bytes)
    {
        var candidate = RequireCurrent("plugin_inputs_changed", bytes);
        if (!candidate.Saved.IsConsistent || candidate.Saved.Saved.Length != proposed.Saved.Length ||
            candidate.Saved.Saved.Any(c => c.Enabled != proposed.Enabled(c.Manifest.Id)))
            throw new InvalidOperationException("plugin_candidate_rejected");
    }

    public PluginSettingsReceipt Commit(PluginWriteReview approved)
    {
        Verify();
        if (approved is null || !ReferenceEquals(review, approved) || Stale)
            throw new InvalidOperationException("plugin_review_expired");
        review = null;
        byte[] bytes = approved.Undo ? prior!.SettingsBytes! : snapshot.Render(approved.Draft);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != approved.ExpectedHash)
            throw new InvalidOperationException("plugin_review_changed");
        Validate(approved.Draft, bytes);
        var original = snapshot;
        string destination = original.SettingsPath();
        string token = Guid.NewGuid().ToString("N");
        string temporary = destination + "." + token + ".tmp";
        string backup = destination + "." + token + ".bak";
        // Keep both the old file and any failed temporary for recovery. Never retry with
        // delete/copy or overwrite a destination created after losing the approved input.
        Stale = true;
        RecoveryName = Path.GetFileName(backup);
        using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            file.Write(bytes);
            file.Flush(true);
        }
        using (var old = Pin(destination, original.SettingsBytes!))
        {
            using (Pin(temporary, bytes)) { }
            if (destination != original.SettingsPath()) throw new IOException("plugin_settings_path_changed");
            File.Replace(temporary, destination, backup);
        }
        using var retained = Pin(backup, original.SettingsBytes!);
        var published = new PluginProjectSnapshot(path, scan: true);
        if (published.InputStamp != original.InputStamp || !published.SettingsBytes.AsSpan().SequenceEqual(bytes) ||
            !published.Saved.IsConsistent)
            throw new IOException("plugin_publish_verification_failed");

        foreach (var change in approved.Draft.Changes)
        {
            if (pending.TryGetValue(change.Id, out bool previous) && change.After == previous) pending.Remove(change.Id);
            else pending.TryAdd(change.Id, change.Before);
        }
        prior = approved.Undo ? null : original;
        Build = null;
        Runtime = null;
        AdoptSelection(published);
        snapshot = published;
        Draft = Saved;
        RecoveryName = null;
        Stale = false;
        return LastWrite = new(Saved.ProjectId, approved.Undo, original.Revision, Revision, Path.GetFileName(backup));
    }

    private static FileStream Pin(string file, byte[] expected)
    {
        if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("plugin_file_redirected");
        var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        try
        {
            if (stream.Length != expected.Length) throw new IOException("plugin_settings_changed");
            var actual = new byte[expected.Length];
            stream.ReadExactly(actual);
            if (stream.ReadByte() != -1 || !actual.AsSpan().SequenceEqual(expected))
                throw new IOException("plugin_settings_changed");
            return stream;
        }
        catch { stream.Dispose(); throw; }
    }
}
