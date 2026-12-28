using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

namespace Ncma.Editor.Services;

public sealed record PluginModuleResult(string Id, int? ExitCode, string Status, string? Diagnostic,
    WorkflowEvidenceFile? Assembly, WorkflowEvidenceFile? Report);

// Evidence of compilation only. Does not represent activation, tests, shipping
// contents, or permission to load any assembly.
public sealed class PluginCompilationReceipt
{
    public PluginCompilationReview Plan { get; }
    public string Status { get; }
    public bool Succeeded => Status == "compiled";
    public ImmutableArray<PluginModuleResult> Modules { get; }
    public string ReceiptSha256 { get; }
    internal string Stamp { get; }
    internal string ReceiptIdentity { get; set; } = "";

    internal PluginCompilationReceipt(PluginCompilationReview plan, string status,
        ImmutableArray<PluginModuleResult> modules, string stamp)
    {
        Plan = plan;
        Status = status;
        Modules = modules;
        Stamp = stamp;
        ReceiptSha256 = Convert.ToHexString(SHA256.HashData(Bytes()));
    }

    internal byte[] Bytes()
    {
        var preparation = Plan.Preparation;
        var inputs = preparation.Plan;
        return JsonSerializer.SerializeToUtf8Bytes(new {
            schemaVersion = 1, kind = "ncma.plugin.compilation", recipe = PluginCompilationReview.Recipe,
            planId = Plan.Id, projectId = inputs.ProjectId, pluginId = inputs.PluginId, revision = inputs.Revision,
            captureId = inputs.CaptureId, captureDigest = inputs.CaptureDigest, preparation = preparation.ReceiptSha256,
            configuration = inputs.Configuration.ToString(), sdk = inputs.Sdk, compilerRuntime = Plan.CompilerRuntime,
            environment = Plan.EnvironmentStamp, plan = Plan.Fingerprint, units = Plan.Modules, outputs = Modules,
            outputStamp = Stamp, status = Status, testsRun = false, installAuthorized = false, loaded = false
        });
    }
}

internal sealed class PluginCompilerOutput(PluginCompilationReview plan, WorkflowPhysicalPins pins)
{
    private const string ReceiptName = "compilation.json";
    private readonly List<PluginModuleResult> results = [];
    private readonly Dictionary<string, string> identities = new(StringComparer.Ordinal);

    internal void Create()
    {
        string path = plan.OutputDirectory;
        if (pins.CreateStageChild(Path.GetDirectoryName(path)!, Path.GetFileName(path)) != path)
            throw new IOException("plugin_compilation_directory");
        CheckFiles();
    }

    internal void CheckFiles(bool includeReceipt = false)
    {
        var expected = new HashSet<string>(identities.Keys, StringComparer.Ordinal);
        if (includeReceipt) expected.Add(ReceiptName);
        foreach (string entry in Directory.EnumerateFileSystemEntries(plan.OutputDirectory))
            if (!expected.Remove(Path.GetFileName(entry))) throw new IOException("plugin_compilation_extra");
        if (expected.Count != 0) throw new IOException("plugin_compilation_missing");
    }

    private (WorkflowEvidenceFile Row, byte[] Bytes) Read(string name)
    {
        string path = Path.Combine(plan.OutputDirectory, name);
        const int limit = 4 * 1024 * 1024;
        var file = pins.Observe(path, limit);
        if (name != ReceiptName) identities.Add(name, pins.ObservedIdentity(path));
        return (new(name, file.Bytes, file.Sha256), pins.ReadFile(path, file.Sha256, file.Bytes, limit));
    }

    private static string? Diagnostic(byte[] bytes)
    {
        // Keep the exact SARIF bytes in evidence; only the JSON reader skips an optional UTF-8 BOM.
        int start = bytes.AsSpan().StartsWith(System.Text.Encoding.UTF8.Preamble) ? 3 : 0;
        using var json = JsonDocument.Parse(bytes.AsMemory(start), new JsonDocumentOptions { MaxDepth = 40 });
        if (!json.RootElement.TryGetProperty("version", out var version) || version.GetString() != "2.1.0")
            throw new IOException("plugin_compiler_log_shape");
        var runs = json.RootElement.GetProperty("runs");
        if (runs.GetArrayLength() != 1) throw new IOException("plugin_compiler_log_shape");
        foreach (var row in runs[0].GetProperty("results").EnumerateArray())
        {
            if (!row.TryGetProperty("level", out var level) || level.GetString() is not ("warning" or "error")) continue;
            string? code = row.TryGetProperty("ruleId", out var rule) ? rule.GetString() : null;
            return code is { Length: >= 3 and <= 16 } && code.All(char.IsAsciiLetterOrDigit) ? code : "diagnostic";
        }
        return null;
    }

    private static void CheckAssembly(string file, byte[] bytes)
    {
        using var pe = new PEReader(new MemoryStream(bytes, writable: false));
        if (!pe.HasMetadata || pe.PEHeaders.CorHeader is not { EntryPointTokenOrRelativeVirtualAddress: 0 })
            throw new BadImageFormatException();
        var metadata = pe.GetMetadataReader();
        if (!metadata.IsAssembly || metadata.GetString(metadata.GetAssemblyDefinition().Name) != Path.GetFileNameWithoutExtension(file))
            throw new BadImageFormatException();
    }

    internal string Record(int index, int? exitCode, string? stopped)
    {
        var command = plan.Commands[index];
        var unit = command.Unit;
        string? diagnostic = null;
        WorkflowEvidenceFile? report = null, assembly = null;
        if (File.Exists(Path.Combine(plan.OutputDirectory, command.Log)))
        {
            var log = Read(command.Log);
            report = log.Row;
            diagnostic = Diagnostic(log.Bytes);
        }
        if (File.Exists(Path.Combine(plan.OutputDirectory, unit.Assembly)))
        {
            var dll = Read(unit.Assembly);
            assembly = dll.Row;
            if (exitCode == 0) CheckAssembly(unit.Assembly, dll.Bytes);
        }
        string status = stopped ?? (exitCode != 0 ? "compiler_failed" :
            report is null || assembly is null ? "missing_output" : diagnostic is not null ? "compiler_diagnostic" : "compiled");
        results.Add(new(unit.ModuleId, exitCode, status, diagnostic, assembly, report));
        CheckFiles();
        return status;
    }

    private string Stamp() => WorkflowEvidenceRules.Digest(new {
        root = pins.ObservedIdentity(plan.OutputDirectory), files = identities.OrderBy(p => p.Key, StringComparer.Ordinal).ToArray()
    });

    internal PluginCompilationReceipt Seal(string status)
    {
        CheckFiles();
        if (status == "compiled" && (results.Count != plan.Modules.Length || results.Any(r => r.Status != "compiled")))
            throw new IOException("plugin_compilation_incomplete");
        foreach (var module in plan.Modules.Skip(results.Count))
            results.Add(new(module.ModuleId, null, "not_run", null, null, null));
        var receipt = new PluginCompilationReceipt(plan, status, [.. results], Stamp());
        string file = Path.Combine(plan.OutputDirectory, ReceiptName);
        using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            WorkflowPhysicalPins.ValidateHandle(stream.SafeFileHandle, false);
            stream.Write(receipt.Bytes());
            stream.Flush(true);
        }
        if (Read(ReceiptName).Row.Sha256 != receipt.ReceiptSha256) throw new IOException("plugin_compilation_receipt");
        receipt.ReceiptIdentity = pins.ObservedIdentity(file);
        CheckFiles(true);
        return receipt;
    }

    internal void Verify(PluginCompilationReceipt receipt)
    {
        pins.Directory(plan.OutputDirectory);
        foreach (var module in receipt.Modules)
            foreach (var row in new[] { module.Report, module.Assembly })
                if (row is not null && Read(row.Path).Row != row) throw new IOException("plugin_compilation_modified");
        if (Stamp() != receipt.Stamp || Read(ReceiptName).Row.Sha256 != receipt.ReceiptSha256 ||
            pins.ObservedIdentity(Path.Combine(plan.OutputDirectory, ReceiptName)) != receipt.ReceiptIdentity)
            throw new IOException("plugin_compilation_modified");
        CheckFiles(true);
    }
}
