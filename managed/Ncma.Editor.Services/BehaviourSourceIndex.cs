using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using Ncma.Export;

namespace Ncma.Editor.Services;

// Index declarations in the portable symbols produced by this invocation of
// csc. Never guess a type from a filename or load the project assembly to find it.
internal static class BehaviourSourceIndex
{
    // Portable PDB TypeDefinitionDocuments covers declarations without sequence
    // points (e.g. empty behaviours and parts of a partial class).
    private static readonly Guid DefinitionDocuments = new("932e74bc-dba9-4478-8d46-0f32a7bab3d3");

    internal static ImmutableDictionary<string,ImmutableArray<string>> Read(
        byte[] image, byte[] symbols, BehaviourInputs inputs, ExportScriptModel model)
    {
        using var pe = new PEReader(new MemoryStream(image,false));
        using var provider = MetadataReaderProvider.FromPortablePdbStream(new MemoryStream(symbols,false));
        var metadata = pe.GetMetadataReader();
        var pdb = provider.GetMetadataReader();
        var header = pdb.DebugMetadataHeader ?? throw new InvalidDataException("缺少代码符号标识。");
        var id = new BlobContentId(header.Id);
        var codeView = pe.ReadDebugDirectory().Single(d => d.Type == DebugDirectoryEntryType.CodeView);
        if (codeView.Stamp != id.Stamp || pe.ReadCodeViewDebugDirectoryData(codeView).Guid != id.Guid)
            throw new InvalidDataException("代码符号与编译产物不一致。");

        var files = new Dictionary<DocumentHandle,string>();
        var results = new Dictionary<string,SortedSet<string>>(StringComparer.Ordinal);
        var paths = inputs.Files.Select((file,i) => (name:$"s{i:D4}.cs",file))
            .ToDictionary(p => p.name,p => p.file,StringComparer.Ordinal);
        foreach (var handle in pdb.Documents)
        {
            var doc = pdb.GetDocument(handle);
            string name = Path.GetFileName(pdb.GetString(doc.Name));
            if (!paths.TryGetValue(name,out var source) ||
                Convert.ToHexString(pdb.GetBlobBytes(doc.Hash)) != source.Sha256) continue;
            files.Add(handle,source.RelativePath);
            results.TryAdd(source.RelativePath,new(StringComparer.Ordinal));
        }
        var types = model.Names.ToHashSet(StringComparer.Ordinal);
        foreach (var handle in metadata.TypeDefinitions)
        {
            var definition = metadata.GetTypeDefinition(handle);
            if (definition.IsNested) continue;
            string ns = metadata.GetString(definition.Namespace);
            string name = (ns.Length == 0 ? "" : ns + ".") + metadata.GetString(definition.Name);
            if (!types.Contains(name)) continue;
            void Add(DocumentHandle document)
            {
                if (files.TryGetValue(document,out var path)) results[path].Add(name);
            }
            foreach (var method in definition.GetMethods())
            {
                var debug = pdb.GetMethodDebugInformation(method);
                Add(debug.Document);
                if (debug.Document.IsNil)
                    foreach (var point in debug.GetSequencePoints()) Add(point.Document);
            }
            foreach (var item in pdb.GetCustomDebugInformation(handle))
            {
                var info = pdb.GetCustomDebugInformation(item);
                if (pdb.GetGuid(info.Kind) != DefinitionDocuments) continue;
                var blob = pdb.GetBlobReader(info.Value);
                while (blob.RemainingBytes != 0) Add(MetadataTokens.DocumentHandle(blob.ReadCompressedInteger()));
            }
        }
        return results.ToImmutableDictionary(p => p.Key,p => p.Value.ToImmutableArray(),StringComparer.Ordinal);
    }
}
