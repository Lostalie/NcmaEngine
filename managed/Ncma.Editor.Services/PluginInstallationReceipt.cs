using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

// Only the owner session may issue and consume a live installation review.
// The directory belongs to the exact validated build, not a mutable plugin name.
public sealed class PluginInstallationReview
{
    public const string Recipe = "ncma.plugin.install.net8.v1";
    public const int LifetimeSeconds = 60;
    internal long Created { get; }
    public Guid Id { get; }
    public PluginValidationReceipt Validation { get; }
    public string PluginId { get; }
    public string Version { get; }
    public string Manifest { get; }
    public string OutputDirectory { get; }
    public string Fingerprint { get; }
    public ImmutableArray<WorkflowEvidenceFile> Files { get; }
    public ImmutableArray<string> Directories { get; }

    internal static string FormatVersion(PluginManifest m) =>
        FormattableString.Invariant($"{m.Version.Major}.{m.Version.Minor}.{m.Version.Patch}");

    internal PluginInstallationReview(Guid id, PluginValidationReceipt validation, PluginManifest manifest,
        PluginInstallationOutput output, long created)
    {
        Id = id;
        Created = created;
        Validation = validation;
        PluginId = manifest.Id;
        Version = FormatVersion(manifest);
        Manifest = manifest.File;
        OutputDirectory = output.Root;
        var compilation = validation.Plan.Compilation;
        var input = compilation.Plan.Preparation.Plan;
        if (!validation.Succeeded || input.PluginId != manifest.Id || manifest.File != Path.GetFileName(manifest.File))
            throw new InvalidOperationException("plugin_install_validation_required");

        var files = new List<WorkflowEvidenceFile>();
        var folders = new List<string>();
        if (!manifest.AssetRoots.IsEmpty) folders.Add("Assets");
        foreach (var source in input.Inputs)
        {
            if (!source.Path.StartsWith("source/", StringComparison.Ordinal)) continue;
            string name = source.Path["source/".Length..];
            if (name == Manifest || name == "LICENSE.txt" || name.StartsWith("Assets/", StringComparison.Ordinal))
                files.Add(source with { Path = name });
        }
        if (!files.Any(f => f.Path == Manifest && f.Sha256 == manifest.ManifestSha256) ||
            !files.Any(f => f.Path == "LICENSE.txt"))
            throw new InvalidOperationException("plugin_install_content");

        for (int i = 0; i < validation.Modules.Length; i++)
        {
            var module = validation.Modules[i];
            if (module.Scope == ModuleScope.Test) continue;
            if (module.Scope is not (ModuleScope.Runtime or ModuleScope.Editor) ||
                compilation.Modules[i].Assembly is not { } dll || module.Id != compilation.Modules[i].Id ||
                module.File != dll.Path || module.Sha256 != dll.Sha256 || module.Mvid is null)
                throw new InvalidOperationException("plugin_install_module");
            folders.Add(module.Scope.ToString());
            files.Add(dll with { Path = $"{module.Scope}/{dll.Path}" });
        }
        if (!folders.Contains("Runtime")) throw new InvalidOperationException("plugin_install_module");
        Files = [.. WorkflowEvidenceRules.Files(files)];
        Directories = [.. folders];
        foreach (var file in Files) _ = WorkflowPhysicalPins.Absolute(output.Full(file.Path));
        Fingerprint = WorkflowEvidenceRules.Digest(new {
            Recipe, Id, input.ProjectId, input.Revision, input.Configuration, PluginId, Version, Manifest,
            OutputDirectory, output.ParentStamp, Directories, Files, validation.ReceiptSha256, validation.Identity
        });
    }
}

public sealed class PluginInstallationReceipt
{
    public PluginInstallationReview Plan { get; }
    public string ReceiptSha256 { get; }
    public string RelativeManifest { get; }
    internal string OutputStamp { get; }
    internal string ReceiptIdentity { get; set; } = "";

    internal PluginInstallationReceipt(PluginInstallationReview plan, string stamp)
    {
        Plan = plan;
        OutputStamp = stamp;
        RelativeManifest = $"Plugins/{Path.GetFileName(plan.OutputDirectory)}/{plan.Manifest}";
        ReceiptSha256 = Convert.ToHexString(SHA256.HashData(Bytes()));
    }

    internal byte[] Bytes()
    {
        var validation = Plan.Validation;
        var compilation = validation.Plan.Compilation;
        var input = compilation.Plan.Preparation.Plan;
        return JsonSerializer.SerializeToUtf8Bytes(new {
            schemaVersion = 1, kind = "ncma.plugin.installation", recipe = PluginInstallationReview.Recipe,
            installationId = Plan.Id, plan = Plan.Fingerprint, projectId = input.ProjectId, revision = input.Revision,
            pluginId = input.PluginId, version = Plan.Version, manifest = RelativeManifest,
            configuration = input.Configuration.ToString(), capture = input.CaptureDigest,
            preparation = compilation.Plan.Preparation.ReceiptSha256, compilation = compilation.ReceiptSha256,
            validation = validation.ReceiptSha256, directories = Plan.Directories, files = Plan.Files,
            outputStamp = OutputStamp, selectionChanged = false, restartAuthorized = false, loadAuthorized = false
        });
    }
}
