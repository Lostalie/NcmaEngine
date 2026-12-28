using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed class PluginValidationReview
{
    public const string Recipe = "ncma.plugin.static.net8.v1";
    public const int LifetimeSeconds = 60;
    internal long Created { get; }
    public Guid Id { get; }
    public PluginCompilationReceipt Compilation { get; }
    public string OutputDirectory { get; }
    public string Fingerprint { get; }

    internal PluginValidationReview(Guid id, PluginCompilationReceipt compilation, long created)
    {
        Id = id;
        Created = created;
        Compilation = compilation;
        OutputDirectory = Path.Combine(Path.GetDirectoryName(compilation.Plan.OutputDirectory)!, "validate-" + id.ToString("N"));
        Fingerprint = WorkflowEvidenceRules.Digest(new { Recipe, Id, OutputDirectory, compilation.Plan.Fingerprint,
            compilation.ReceiptSha256, compilation.ReceiptIdentity,
            preparationIdentity = compilation.Plan.Preparation.ReceiptIdentity });
    }
}

public sealed record PluginValidatedModule(string Id, ModuleScope Scope, string File, string Sha256,
    Guid? Mvid, ImmutableArray<string> References, string? Diagnostic);

// This is evidence of a static check, including its failures. It is not a
// transferable permission and is never reconstructed from a project file.
public sealed class PluginValidationReceipt
{
    public PluginValidationReview Plan { get; }
    public ImmutableArray<PluginValidatedModule> Modules { get; }
    public bool Succeeded => !Modules.IsEmpty && Modules.Length == Plan.Compilation.Plan.Modules.Length &&
        Modules.All(m => m.Diagnostic is null);
    public string ReceiptSha256 { get; }
    internal string Identity { get; }

    private const string FileName = "validation.json";
    private string FilePath => Path.Combine(Plan.OutputDirectory, FileName);

    internal PluginValidationReceipt(PluginValidationReview plan, ImmutableArray<PluginValidatedModule> modules,
        WorkflowPhysicalPins pins)
    {
        Plan = plan;
        Modules = modules;
        string root = plan.OutputDirectory;
        if (pins.CreateStageChild(Path.GetDirectoryName(root)!, Path.GetFileName(root)) != root)
            throw new IOException("plugin_validation_directory");
        byte[] bytes = Bytes();
        ReceiptSha256 = Convert.ToHexString(SHA256.HashData(bytes));
        using (var stream = new FileStream(FilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
            stream.Write(bytes);
            stream.Flush(true);
        }
        Identity = Inspect(pins);
    }

    internal byte[] Bytes()
    {
        var compilation = Plan.Compilation;
        var input = compilation.Plan.Preparation.Plan;
        return JsonSerializer.SerializeToUtf8Bytes(new {
            schemaVersion = 1, kind = "ncma.plugin.static-validation", recipe = PluginValidationReview.Recipe,
            validationId = Plan.Id, plan = Plan.Fingerprint, projectId = input.ProjectId, pluginId = input.PluginId,
            revision = input.Revision, captureId = input.CaptureId, captureDigest = input.CaptureDigest,
            configuration = input.Configuration.ToString(), pack = input.PackStamp, environment = compilation.Plan.EnvironmentStamp,
            preparation = compilation.Plan.Preparation.ReceiptSha256, compilation = compilation.ReceiptSha256,
            modules = Modules, status = Succeeded ? "validated" : "rejected",
            testsRun = false, loaded = false, installAuthorized = false
        });
    }

    private string Inspect(WorkflowPhysicalPins pins)
    {
        string root = Plan.OutputDirectory;
        pins.Directory(root);
        if (pins.Observe(FilePath, 1024 * 1024).Sha256 != ReceiptSha256 ||
            !Directory.EnumerateFileSystemEntries(root).Take(2).SequenceEqual([FilePath], StringComparer.Ordinal))
            throw new IOException("plugin_validation_modified");
        return WorkflowEvidenceRules.Digest(new { directory = pins.ObservedIdentity(root), file = pins.ObservedIdentity(FilePath) });
    }

    internal void Verify(WorkflowPhysicalPins pins)
    {
        if (Identity != Inspect(pins)) throw new IOException("plugin_validation_modified");
    }
}
