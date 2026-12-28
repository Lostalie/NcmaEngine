using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Ncma.Scene;

namespace Ncma.Export;

// This step runs before installation approval. Never load a game assembly or
// instantiate a Behaviour to read its defaults in the editor/build process.
internal sealed class ExportScriptModel
{
    internal const string FileName = "Game.Logic.dll";
    private readonly Dictionary<string, Dictionary<string, uint>> types = new(StringComparer.Ordinal);
    internal string[] Names => types.Keys.Order(StringComparer.Ordinal).ToArray();

    internal ExportScriptModel(byte[] image, HashSet<string> approved)
    {
        using var pe = new PEReader(new MemoryStream(image, false));
        var reader = ExportLibraries.Verify(pe, FileName, approved);
        if (reader.TypeDefinitions.Count > 16384) throw new InvalidDataException("export_script_budget");
        bool NcmaType(EntityHandle handle, string name)
        {
            if (handle.Kind != HandleKind.TypeReference) return false;
            var reference = reader.GetTypeReference((TypeReferenceHandle)handle);
            return reader.StringComparer.Equals(reference.Namespace, "Ncma") &&
                reader.StringComparer.Equals(reference.Name, name) &&
                reference.ResolutionScope.Kind == HandleKind.AssemblyReference &&
                reader.GetAssemblyReference((AssemblyReferenceHandle)reference.ResolutionScope)
                    .GetAssemblyName().FullName == typeof(Behaviour).Assembly.FullName;
        }

        bool Exported(CustomAttributeHandleCollection attributes)
        {
            foreach (var key in attributes)
            {
                var ctor = reader.GetCustomAttribute(key).Constructor;
                if (ctor.Kind == HandleKind.MemberReference &&
                    NcmaType(reader.GetMemberReference((MemberReferenceHandle)ctor).Parent, "ExportAttribute")) return true;
            }
            return false;
        }

        static uint Value(ref BlobReader signature)
        {
            uint kind = signature.ReadSignatureTypeCode() switch
            {
                SignatureTypeCode.Single => 1u, SignatureTypeCode.Double => 2u,
                SignatureTypeCode.Int32 => 3u, SignatureTypeCode.Boolean => 4u,
                _ => throw new InvalidDataException("export_script_value_kind")
            };
            if (signature.RemainingBytes != 0) throw new InvalidDataException("export_script_signature");
            return kind;
        }

        bool Public(MethodDefinitionHandle handle) => !handle.IsNil &&
            (reader.GetMethodDefinition(handle).Attributes & (MethodAttributes.MemberAccessMask | MethodAttributes.Static)) == MethodAttributes.Public;
        foreach (var handle in reader.TypeDefinitions)
        {
            var type = reader.GetTypeDefinition(handle);
            if ((type.Attributes & TypeAttributes.Abstract) != 0 || type.GetGenericParameters().Count != 0) continue;
            var inheritance = new List<TypeDefinition> { type };
            var parent = type.BaseType;
            while (parent.Kind == HandleKind.TypeDefinition && !parent.IsNil)
            {
                if (inheritance.Count > 64) throw new InvalidDataException("export_inheritance_depth");
                var basis = reader.GetTypeDefinition((TypeDefinitionHandle)parent);
                inheritance.Add(basis);
                parent = basis.BaseType;
            }
            if (!NcmaType(parent, "Behaviour")) continue;
            string ns = reader.GetString(type.Namespace);
            string fullName = (ns.Length == 0 ? "" : ns + ".") + reader.GetString(type.Name);
            bool HasConstructor(MethodDefinitionHandle m)
            {
                var method = reader.GetMethodDefinition(m);
                if (!Public(m) || !reader.StringComparer.Equals(method.Name, ".ctor")) return false;
                var signature = reader.GetBlobReader(method.Signature);
                return signature.ReadSignatureHeader().IsInstance && signature.ReadCompressedInteger() == 0;
            }
            if (type.IsNested || !type.GetMethods().Any(HasConstructor) || types.Count >= 4096)
                throw new InvalidDataException("export_behaviour_constructor");
            var exports = new Dictionary<string, uint>(StringComparer.Ordinal);
            foreach (var basis in inheritance)
            {
                foreach (var key in basis.GetFields())
                {
                    var field = reader.GetFieldDefinition(key);
                    if (!Exported(field.GetCustomAttributes())) continue;
                    var signature = reader.GetBlobReader(field.Signature);
                    if ((field.Attributes & (FieldAttributes.FieldAccessMask | FieldAttributes.Static | FieldAttributes.InitOnly)) != FieldAttributes.Public ||
                        signature.ReadSignatureHeader().Kind != SignatureKind.Field)
                        throw new InvalidDataException("export_script_field");
                    exports.Add(reader.GetString(field.Name), Value(ref signature));
                }
                foreach (var key in basis.GetProperties())
                {
                    var p = reader.GetPropertyDefinition(key);
                    if (!Exported(p.GetCustomAttributes())) continue;
                    var signature = reader.GetBlobReader(p.Signature);
                    var methods = p.GetAccessors();
                    if (!Public(methods.Getter) || !Public(methods.Setter) ||
                        signature.ReadSignatureHeader().Kind != SignatureKind.Property || signature.ReadCompressedInteger() != 0)
                        throw new InvalidDataException("export_script_property");
                    exports.Add(reader.GetString(p.Name), Value(ref signature));
                }
            }
            types.Add(fullName, exports);
        }
    }

    internal void Validate(RuntimeSceneSnapshot scene)
    {
        foreach (var obj in scene.Objects)
            foreach (var binding in obj.Behaviours)
            {
                if (!types.TryGetValue(binding.TypeName, out var schema))
                    throw new InvalidDataException("export_missing_behaviour");
                foreach (var member in binding.Exports)
                    if (!schema.TryGetValue(member.Name, out uint kind) || kind != (uint)member.Kind)
                        throw new InvalidDataException("export_binding_contract");
            }
    }
}
