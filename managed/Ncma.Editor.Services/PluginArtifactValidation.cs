using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Ncma.Export;

namespace Ncma.Editor.Services;

// Inspect PE metadata only. No load context, type resolution, attribute
// instantiation or invocation, including for assemblies in the Test scope.
internal sealed class PluginArtifactValidation(WorkflowPhysicalPins pins)
{
    private readonly byte[] buffer = new byte[65536];
    private readonly HashSet<string> framework = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> runtime = new(StringComparer.Ordinal);
    private readonly HashSet<Guid> mvids = [];

    private PEReader Open(string directory, WorkflowEvidenceFile file)
    {
        using var bytes = new MemoryStream(checked((int)file.Bytes));
        string path = Path.Combine(directory, file.Path.Replace('/', Path.DirectorySeparatorChar));
        pins.CopyObserved(path, file.Sha256, file.Bytes, bytes, buffer);
        bytes.Position = 0;
        return new PEReader(bytes, PEStreamOptions.PrefetchEntireImage | PEStreamOptions.LeaveOpen);
    }

    private void ReadFramework(PluginPreparationReview input)
    {
        foreach (var file in input.Inputs.Where(f => f.Path.StartsWith("ref/", StringComparison.Ordinal)))
        {
            using var pe = Open(input.OutputDirectory, file);
            var name = pe.GetMetadataReader().GetAssemblyDefinition().GetAssemblyName();
            if (file.Path != "ref/" + name.Name + ".dll" || !framework.Add(name.FullName))
                throw new InvalidOperationException("plugin_validation_framework");
        }
        if (framework.Count == 0 || framework.Count != input.ReferenceCount)
            throw new InvalidOperationException("plugin_validation_framework");
    }

    internal ImmutableArray<PluginValidatedModule> Inspect(PluginCompilationReceipt compilation, PluginManifest manifest)
    {
        var plan = compilation.Plan;
        var input = plan.Preparation.Plan;
        if (!compilation.Succeeded || input.PluginId != manifest.Id || manifest.Modules.Length != plan.Modules.Length ||
            compilation.Modules.Length != plan.Modules.Length)
            throw new InvalidOperationException("plugin_validation_incomplete");

        ReadFramework(input);
        var results = ImmutableArray.CreateBuilder<PluginValidatedModule>(plan.Modules.Length);
        foreach (var module in manifest.Modules.OrderBy(m => m.Scope))
        {
            var unit = plan.Modules[results.Count];
            var output = compilation.Modules[results.Count];
            string file = $"Ncma.Plugin.{manifest.Id}.{module.Scope}.dll";
            if (unit.ModuleId != module.Id || unit.Scope != module.Scope || unit.BuildUnit != module.BuildUnit ||
                unit.Assembly != file || output.Id != module.Id || output.Status != "compiled" ||
                output.ExitCode != 0 || output.Diagnostic is not null || output.Report?.Path != module.Scope + ".sarif" ||
                output.Assembly is not { } image || image.Path != file)
                throw new InvalidOperationException("plugin_validation_incomplete");

            PluginValidatedModule Failure(string code) => new(module.Id, module.Scope, file, image.Sha256, null, [], code);
            try
            {
                using var pe = Open(plan.OutputDirectory, image);
                string? error = CheckImage(pe, file, out var reader);
                if (error is not null) { results.Add(Failure(error)); continue; }

                var definition = reader.GetModuleDefinition();
                var mvid = reader.GetGuid(definition.Mvid);
                if (mvid == Guid.Empty || !mvids.Add(mvid))
                {
                    results.Add(Failure("plugin_validation_mvid"));
                    continue;
                }

                var references = reader.AssemblyReferences.Select(handle =>
                    reader.GetAssemblyReference(handle).GetAssemblyName().FullName).ToImmutableArray();
                // csc may omit unused declared dependencies. The reverse is never allowed.
                bool Allowed(string name) => framework.Contains(name) ||
                    (module.Scope is ModuleScope.Editor or ModuleScope.Test &&
                     module.Dependencies.Any(id => runtime.TryGetValue(id, out var approved) && approved == name));
                if (!references.All(Allowed) || module.Dependencies.Any(id => !runtime.ContainsKey(id)))
                    error = "plugin_validation_reference";
                else if (module.Scope == ModuleScope.Runtime)
                    runtime.Add(module.Id, reader.GetAssemblyDefinition().GetAssemblyName().FullName);
                results.Add(new(module.Id, module.Scope, file, image.Sha256, mvid, references, error));
            }
            catch (BadImageFormatException) { results.Add(Failure("plugin_validation_metadata")); }
        }
        return results.MoveToImmutable();
    }

    internal static string? CheckImage(PEReader pe, string file, out MetadataReader reader)
    {
        reader = pe.GetMetadataReader(MetadataReaderOptions.None);
        if (!reader.IsAssembly || (pe.PEHeaders.CoffHeader.Characteristics & Characteristics.Dll) == 0 ||
            pe.PEHeaders.CorHeader is not { Flags: CorFlags.ILOnly, EntryPointTokenOrRelativeVirtualAddress: 0,
                ManagedNativeHeaderDirectory.Size: 0, VtableFixupsDirectory.Size: 0 })
            return "plugin_validation_not_il_library";

        var assembly = reader.GetAssemblyDefinition();
        if (reader.GetString(assembly.Name) + ".dll" != file || reader.GetString(reader.GetModuleDefinition().Name) != file ||
            !assembly.Culture.IsNil || !assembly.PublicKey.IsNil || assembly.Flags != 0)
            return "plugin_validation_identity";

        if (reader.GetTableRowCount(TableIndex.ImplMap) != 0 || reader.GetTableRowCount(TableIndex.ModuleRef) != 0 ||
            reader.AssemblyFiles.Count != 0 || reader.ExportedTypes.Count != 0)
            return "plugin_validation_interop_or_external";
        if (reader.AssemblyReferences.Count > 257)
            return "plugin_validation_reference";

        foreach (var handle in reader.MethodDefinitions)
        {
            var method = reader.GetMethodDefinition(handle);
            if ((method.Attributes & MethodAttributes.PinvokeImpl) != 0 ||
                (method.ImplAttributes & MethodImplAttributes.CodeTypeMask) == MethodImplAttributes.Native)
                return "plugin_validation_interop_or_external";
            if (reader.StringComparer.Equals(method.Name, ".cctor") &&
                reader.StringComparer.Equals(reader.GetTypeDefinition(method.GetDeclaringType()).Name, "<Module>"))
                return "plugin_validation_initializer";
        }
        return null;
    }
}
