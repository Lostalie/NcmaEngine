using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

public enum PluginPreparationConfiguration { Debug, Release }

// This is a proposal, not a permission. Only the exact owner session may consume
// its current proposal, once, before expiration. No serialized approval tokens.
public sealed class PluginPreparationReview
{
    public const string Recipe = "ncma.plugin.net8.offline.v1";
    public const int LifetimeSeconds = 60;
    internal long Created { get; }
    public Guid Id { get; }
    public Guid CaptureId { get; }
    public Guid ProjectId { get; }
    public string Revision { get; }
    public string PluginId { get; }
    public string CaptureDigest { get; }
    public string Sdk { get; }
    public string PackVersion { get; }
    public string ToolStamp { get; }
    public string PackStamp { get; }
    public string OutputDirectory { get; }
    public PluginPreparationConfiguration Configuration { get; }
    public ImmutableArray<WorkflowEvidenceFile> Inputs { get; }
    public ImmutableArray<WorkflowEvidenceFile> Tools { get; }
    public string Fingerprint { get; }
    public int ReferenceCount { get; }

    internal static void RequireStandalone(ReviewedPluginSource source)
    {
        var manifest = source.Review.Manifest ?? throw new InvalidOperationException("plugin_manifest_missing");
        PluginResolver.ValidateModules(manifest, [manifest.Id]);
        if (!manifest.Required.IsEmpty || !manifest.Optional.IsEmpty || !manifest.Requires.IsEmpty)
            throw new InvalidOperationException("plugin_external_dependencies_unsupported");
    }

    internal PluginPreparationReview(Guid id, ReviewedPluginSource source, PluginPreparationConfiguration configuration,
        PluginOfflinePack pack, PluginPreparationOutput output, long created)
    {
        Id = id;
        Created = created;
        Configuration = configuration;
        CaptureId = source.CaptureId;
        ProjectId = source.ProjectId;
        Revision = source.Revision;
        PluginId = source.PluginId;
        CaptureDigest = source.Digest;
        OutputDirectory = output.Root;
        Sdk = pack.Sdk;
        PackVersion = pack.Version;
        ToolStamp = pack.ToolStamp;
        PackStamp = pack.PackStamp;
        Tools = pack.Tools;
        ReferenceCount = pack.References.Length;
        var inputs = source.Files.Select(path => {
            byte[] bytes = source.CopyFile(path);
            return new WorkflowEvidenceFile("source/" + path, bytes.Length, Convert.ToHexString(SHA256.HashData(bytes)));
        }).Concat(pack.References);
        Inputs = [.. WorkflowEvidenceRules.Files(inputs)];
        Fingerprint = WorkflowEvidenceRules.Digest(new { Recipe, Id, CaptureId, ProjectId, Revision, PluginId, CaptureDigest,
            Configuration, Sdk, PackVersion, ToolStamp, PackStamp, OutputDirectory, output.ParentStamp, Inputs });
    }

    internal byte[] ReceiptBytes(string outputStamp)
        => JsonSerializer.SerializeToUtf8Bytes(new {
            schemaVersion = 1, kind = "ncma.plugin.offline-prepared", recipe = Recipe,
            preparationId = Id, projectId = ProjectId, pluginId = PluginId, revision = Revision,
            captureId = CaptureId, captureSha256 = CaptureDigest, configuration = Configuration.ToString(),
            sdk = Sdk, target = "net8.0", referencePack = PackVersion, tools = Tools, toolStamp = ToolStamp,
            packStamp = PackStamp, inputs = Inputs, planSha256 = Fingerprint, outputStamp,
            networkAuthorized = false, buildAuthorized = false, installAuthorized = false
        });
}

// Historical evidence, never an executable capability. Validate the live session,
// originating inputs and fixed output set again before a separate build request.
public sealed class PluginPreparationReceipt
{
    public PluginPreparationReview Plan { get; }
    public string OutputStamp { get; }
    public string ReceiptSha256 { get; }
    internal string ReceiptIdentity { get; }

    internal PluginPreparationReceipt(PluginPreparationReview plan, string outputStamp, string receiptIdentity)
    {
        Plan = plan;
        OutputStamp = outputStamp;
        ReceiptIdentity = receiptIdentity;
        ReceiptSha256 = Convert.ToHexString(SHA256.HashData(plan.ReceiptBytes(outputStamp)));
    }
}
