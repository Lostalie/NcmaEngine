using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed partial class PluginSettingsSession
{
    public LocalPluginReview? LocalReview { get; private set; }
    public ReviewedPluginSource? ReviewedSource { get; private set; }
    public int ReviewedPages { get; private set; }
    public bool CanReviewLocal => !Stale && !Draft.RestartRequired && review is null && LocalReview is null;

    private string PinProject(WorkflowPhysicalPins pins)
    {
        var observed = pins.Observe(path, 64 * 1024);
        RequireCurrent("plugin_inputs_changed");
        return WorkflowEvidenceRules.Digest(new {
            project = pins.ObservedIdentity(path), parent = pins.ObservedIdentity(Path.GetDirectoryName(path)!),
            observed.Sha256
        });
    }

    public LocalPluginReview ReviewLocal(string file)
    {
        Verify();
        if (!CanReviewLocal) throw new InvalidOperationException("plugin_local_blocked");
        CancelReview();
        using var pins = new WorkflowPhysicalPins();
        var next = LocalPluginInputs.Read(file, Saved.ProjectId, Revision, PinProject(pins));
        var existing = Saved.Saved.FirstOrDefault(p => p.Manifest.Id == next.PluginId);
        if (existing is not null && (existing.Source != PluginSource.Project ||
            !string.Equals(next.ManifestPath, Path.Combine(Path.GetDirectoryName(path)!,
                existing.Manifest.File.Replace('/', Path.DirectorySeparatorChar)), StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("plugin_local_id_collision");
        return LocalReview = next;
    }

    public LocalPluginReview ReviewCombatTemplate()
    {
        Verify();
        if (!CanReviewLocal) throw new InvalidOperationException("plugin_local_blocked");
        CancelReview();
        using var pins = new WorkflowPhysicalPins();
        string identity = PinProject(pins);
        if (Saved.Saved.Any(p => p.Manifest.Id == CombatPluginTemplate.Id))
            throw new InvalidOperationException("plugin_local_id_collision");
        var (folder, parent) = TemplateDestination(pins);
        identity = TemplateIdentity(identity, parent, pins);
        return LocalReview = new(Saved.ProjectId, Revision, identity,
            Path.Combine(folder, CombatPluginTemplate.Manifest), CombatPluginTemplate.Id, CombatPluginTemplate.Files(), null);
    }

    public void MarkRead(LocalPluginReview expected, int page)
    {
        Verify();
        if (expected is null || !ReferenceEquals(LocalReview, expected) || page != ReviewedPages || page >= expected.Pages.Length)
            throw new InvalidOperationException("plugin_source_page");
        ReviewedPages++;
    }

    public void ConfirmLocal(LocalPluginReview expected)
    {
        Verify();
        if (expected is null || Stale || !ReferenceEquals(LocalReview, expected) || ReviewedPages != expected.Pages.Length)
            throw new InvalidOperationException("plugin_source_expired");
        CancelReview();
        using var pins = new WorkflowPhysicalPins();
        string identity = PinProject(pins);
        if (expected.IsTemplate)
        {
            CreateTemplate(pins, expected, identity);
            return;
        }
        Recheck(expected, identity);
        ReviewedSource = new(expected);
    }

    private void Recheck(LocalPluginReview expected, string identity)
    {
        var actual = LocalPluginInputs.Read(expected.ManifestPath, Saved.ProjectId, Revision, identity);
        if (actual.Digest != expected.Digest) throw new InvalidOperationException("plugin_source_changed");
    }

    private static string TemplateIdentity(string project, string? parent, WorkflowPhysicalPins pins)
        => WorkflowEvidenceRules.Digest(new { project, plugins = parent is null ? null : pins.ObservedIdentity(parent) });

    private (string Folder, string? Parent) TemplateDestination(WorkflowPhysicalPins pins)
    {
        string root = Path.GetDirectoryName(path)!;
        var options = new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive, AttributesToSkip = 0, IgnoreInaccessible = false };
        var matches = Directory.EnumerateFileSystemEntries(root, "Plugins", options).Take(2).ToArray();
        string plugins = Path.Combine(root, "Plugins");
        if (matches.Length != 0)
        {
            if (matches.Length != 1 || Path.GetFileName(matches[0]) != "Plugins")
                throw new InvalidOperationException("plugin_local_directory");
            pins.Directory(plugins);
            if (Directory.EnumerateFileSystemEntries(plugins, "Combat", options).Any())
                throw new InvalidOperationException("plugin_template_exists");
        }
        return (Path.Combine(plugins, "Combat"), matches.Length == 0 ? null : plugins);
    }

    // Exclusive directory creation and CreateNew only. Publish the manifest last.
    // Retain a partial directory on failure; never overwrite it on a later attempt.
    private void CreateTemplate(WorkflowPhysicalPins pins, LocalPluginReview expected, string identity)
    {
        var (target, parent) = TemplateDestination(pins);
        if (TemplateIdentity(identity, parent, pins) != expected.ProjectIdentity ||
            Path.Combine(target, CombatPluginTemplate.Manifest) != expected.ManifestPath)
            throw new InvalidOperationException("plugin_project_changed");
        parent ??= pins.CreateStageChild(Path.GetDirectoryName(path)!, "Plugins");
        string folder = pins.CreateStageChild(parent, "Combat");
        pins.CreateStageChild(folder, "Runtime");
        pins.CreateStageChild(folder, "Tests");
        string Destination(string relative, byte[] _) =>
            Path.Combine(folder, relative.Replace('/', Path.DirectorySeparatorChar));
        void Pin(string relative, byte[] bytes) =>
            pins.File(Destination(relative, bytes), Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), bytes.Length);
        const string manifest = CombatPluginTemplate.Manifest;
        var inputs = expected.Paths.Where(p => p != manifest)
            .Select(p => KeyValuePair.Create(p, expected.Copy(p)));
        BuildInputWriter.Write(inputs, Destination, Pin);
        BuildInputWriter.Write([KeyValuePair.Create(manifest, expected.Copy(manifest))], Destination, Pin);
        var check = LocalPluginInputs.Read(expected.ManifestPath, Saved.ProjectId, Revision, identity);
        if (!check.Paths.SequenceEqual(expected.Paths) || check.Paths.Any(p => !check.Copy(p).AsSpan().SequenceEqual(expected.Copy(p))))
            throw new IOException("plugin_template_verification");
    }
}
