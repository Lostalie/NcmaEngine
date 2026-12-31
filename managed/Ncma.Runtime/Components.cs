using System.Numerics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ncma.Runtime;

public interface IComponent { }

[GenerateComponent("ncma.transform", 1, DefinitionSchema, nameof(Validate), nameof(Identity))]
[ComponentField("position", "Position", "position", Flags = TransformData.FieldUsage)]
[ComponentField("position.x", "Position.X", "position.x", Flags = TransformData.FieldUsage)]
[ComponentField("position.y", "Position.Y", "position.y", Flags = TransformData.FieldUsage)]
[ComponentField("position.z", "Position.Z", "position.z", Flags = TransformData.FieldUsage)]
[ComponentField("rotation", "Rotation", "rotation", Flags = TransformData.FieldUsage)]
[ComponentField("rotation.x", "Rotation.X", "rotation.x", Flags = TransformData.FieldUsage)]
[ComponentField("rotation.y", "Rotation.Y", "rotation.y", Flags = TransformData.FieldUsage)]
[ComponentField("rotation.z", "Rotation.Z", "rotation.z", Flags = TransformData.FieldUsage)]
[ComponentField("rotation.w", "Rotation.W", "rotation.w", Flags = TransformData.FieldUsage)]
[ComponentField("scale", "Scale", "scale", Flags = TransformData.FieldUsage)]
[ComponentField("scale.x", "Scale.X", "scale.x", Flags = TransformData.FieldUsage)]
[ComponentField("scale.y", "Scale.Y", "scale.y", Flags = TransformData.FieldUsage)]
[ComponentField("scale.z", "Scale.Z", "scale.z", Flags = TransformData.FieldUsage)]
public readonly partial record struct TransformData(Vector3 Position, Quaternion Rotation, Vector3 Scale) : IComponent
{
    internal const ComponentFieldFlags FieldUsage = ComponentFieldFlags.Persistent | ComponentFieldFlags.Editable | ComponentFieldFlags.RuntimeRead | ComponentFieldFlags.RuntimeWrite;
    internal const string DefinitionSchema = """
        {"type":"object","additionalProperties":false,"required":["position","rotation","scale"],
         "properties":{"position":{"$ref":"#/$defs/vector"},"rotation":{"$ref":"#/$defs/quaternion"},
         "scale":{"$ref":"#/$defs/vector"}},"$defs":{
         "vector":{"type":"object","additionalProperties":false,"required":["x","y","z"],
           "properties":{"x":{"type":"number"},"y":{"type":"number"},"z":{"type":"number"}}},
         "quaternion":{"type":"object","additionalProperties":false,"required":["x","y","z","w"],
           "properties":{"x":{"type":"number"},"y":{"type":"number"},"z":{"type":"number"},"w":{"type":"number"}}}}}
        """;
    public static TransformData Identity => new(Vector3.Zero, Quaternion.Identity, Vector3.One);

    // The browser interpreter can corrupt the middle Quaternion when invoking the
    // Vector3 / Quaternion / Vector3 constructor via reflection. Decode only after
    // the normal shape checks. Validation and canonical re-encoding still apply.
    internal static TransformData DecodeBrowser(JsonElement data)
    {
        static Vector3 Vector(JsonElement v) => new(v.GetProperty("x").GetSingle(),
            v.GetProperty("y").GetSingle(), v.GetProperty("z").GetSingle());
        var rotation = data.GetProperty("rotation");
        return new(Vector(data.GetProperty("position")),
            new Quaternion(Vector(rotation), rotation.GetProperty("w").GetSingle()),
            Vector(data.GetProperty("scale")));
    }

    public static TransformData Validate(TransformData value)
    {
        static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
        float length = value.Rotation.LengthSquared();
        if (!Finite(value.Position) || !Finite(value.Scale) || !float.IsFinite(length) || length < 1e-6f)
            throw new ArgumentException("Transform values must be finite and rotation must be nonzero.");
        return MathF.Abs(length - 1) <= 1e-6f ? value : value with { Rotation = Quaternion.Normalize(value.Rotation) };
    }
}

public sealed record ComponentDescriptor(string TypeId, int Version, JsonElement Schema)
{
    // Consumers must deliberately project metadata; do not silently enlarge existing wire schemas.
    [JsonIgnore] public ComponentMetadata? Metadata { get; internal init; }
}

// Explicit trusted registration, not arbitrary assembly/type loading from Agent input.
public sealed class ComponentRegistry
{
    public const int MaxPayloadBytes = 65536;
    private abstract class Registration(ComponentDescriptor descriptor, bool runtimeAttachable)
    {
        internal ComponentDescriptor Descriptor { get; } = descriptor;
        private readonly ComponentShape? _shape = ComponentShape.TryCreate(descriptor.Schema);
        internal void Check(JsonElement data)
        {
            if (_shape is not null) _shape.Check(data);
            else CheckShape(data, Descriptor.Schema, Descriptor.Schema);
        }
        internal bool RuntimeAttachable { get; } = runtimeAttachable;
        internal abstract object Decode(JsonElement data);
        internal abstract IComponentPool CreatePool();
        internal abstract bool Cacheable { get; }
    }
    private sealed class Registration<T>(ComponentDescriptor descriptor, Func<T, T> validate, bool runtimeAttachable)
        : Registration(descriptor, runtimeAttachable) where T : struct, IComponent
    {
        internal T Validate(T value) => validate(value);
        internal override object Decode(JsonElement data) => validate(
            OperatingSystem.IsBrowser() && typeof(T) == typeof(TransformData)
                ? (T)(object)TransformData.DecodeBrowser(data)
                : data.Deserialize<T>(SceneJson.Options));
        internal override IComponentPool CreatePool() => new ComponentPool<T>();
        internal override bool Cacheable { get; } = StableComponentEncoding.IsStable(typeof(T));
    }
    private readonly Dictionary<string, Registration> _byId = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, Registration> _byType = new();
    private bool _frozen;
    private bool _registering;
    internal ComponentModule? RegisteringModule { get; set; }
    private readonly Dictionary<string, ComponentModule> _sources = new(StringComparer.Ordinal);

    public ComponentModule? RegistrationSource(string typeId) => _sources.GetValueOrDefault(typeId);

    // Cold same-process comparison: an identical JSON shape may hide a different CLR layout.
    public bool MatchesContract(ComponentRegistry other, string typeId)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (!_byId.TryGetValue(typeId, out var left) || !other._byId.TryGetValue(typeId, out var right) ||
            left.GetType() != right.GetType() || left.RuntimeAttachable != right.RuntimeAttachable) return false;
        var a = left.Descriptor;
        var b = right.Descriptor;
        if (a.Version != b.Version || a.Schema.GetRawText() != b.Schema.GetRawText()) return false;
        if (a.Metadata is not { } x || b.Metadata is not { } y) return a.Metadata == b.Metadata;
        if (x.DefaultValue.GetRawText() != y.DefaultValue.GetRawText() || x.Fields.Count != y.Fields.Count) return false;
        for (int i = 0; i < x.Fields.Count; ++i)
        {
            var f = x.Fields[i];
            var g = y.Fields[i];
            if (f.FieldId != g.FieldId || f.MemberPath != g.MemberPath || f.JsonPath != g.JsonPath ||
                f.ValueKind != g.ValueKind || f.Flags != g.Flags ||
                f.DefaultValue.GetRawText() != g.DefaultValue.GetRawText()) return false;
        }
        return true;
    }

    public void Register<T>(string typeId, int version, string schema, Func<T, T> validate, bool runtimeAttachable = true,
        ComponentFieldDefinition[]? fields = null, Func<T>? defaultFactory = null) where T : struct, IComponent
    {
        if (_registering) throw new InvalidOperationException("Component registration callbacks cannot reenter registration.");
        if (_frozen) throw new InvalidOperationException("Register extensions before creating a World.");
        _registering = true;
        try {
        ArgumentNullException.ThrowIfNull(validate);
        if (string.IsNullOrWhiteSpace(typeId) || typeId.Length > 128 || version < 1)
            throw new ArgumentException("Component type identity/version is invalid.");
        if (_byId.ContainsKey(typeId) || _byType.ContainsKey(typeof(T)))
            throw new ArgumentException("Duplicate component registration.");
        VerifyValueType(typeof(T), new HashSet<Type>());
        if (System.Text.Encoding.UTF8.GetByteCount(schema) > MaxPayloadBytes)
            throw new ArgumentException("Component schema exceeds the size limit.");
        using var document = JsonDocument.Parse(schema, new JsonDocumentOptions { MaxDepth = 32 });
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Component schema must be an object.");
        var descriptor = new ComponentDescriptor(typeId, version, document.RootElement.Clone());
        var registration = new Registration<T>(descriptor, validate, runtimeAttachable);
        if ((fields is null) != (defaultFactory is null)) throw new ArgumentException("Field metadata and default factory must be supplied together.");
        if (fields is not null) {
            if (fields.Length > ComponentMetadata.MaxFields) throw new ArgumentException("Component field metadata budget exceeded.");
            // Copy before any caller callback; failed/reentrant defaults publish neither dictionary entry.
            var copied = (ComponentFieldDefinition[])fields.Clone();
            var metadata = ComponentMetadata.Prepare<T>(copied, descriptor.Schema);
            var defaults = JsonSerializer.SerializeToElement(validate(defaultFactory!()), SceneJson.Options);
            CheckPayload(defaults); registration.Check(defaults);
            descriptor = descriptor with { Metadata = metadata.Capture(defaults) };
            registration = new Registration<T>(descriptor, validate, runtimeAttachable);
        }
        _byId.Add(typeId, registration);
        _byType.Add(typeof(T), registration);
        if (RegisteringModule is { } source) _sources.Add(typeId, source);
        } finally { _registering = false; }
    }

    public IReadOnlyList<ComponentDescriptor> Describe() => _byId.Values.Select(r => r.Descriptor)
        .OrderBy(d => d.TypeId, StringComparer.Ordinal).ToArray();

    public ComponentDescriptor Describe(string typeId) => _byId.TryGetValue(typeId, out var registration) ? registration.Descriptor :
        throw new ArgumentException("Unknown component type: " + typeId);

    public bool TryDescribe(string typeId, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out ComponentDescriptor? descriptor)
    {
        if (_byId.TryGetValue(typeId, out var registration)) { descriptor = registration.Descriptor; return true; }
        descriptor = null; return false;
    }

    /// <summary>Cold serialized default from the registered metadata snapshot; applying it still requires original write validation/authority.</summary>
    public ComponentSnapshot DefaultSnapshot(string typeId, int version)
    {
        var descriptor = Describe(typeId);
        if (descriptor.Version != version) throw new ArgumentException("Component version does not match registered default.");
        var metadata = descriptor.Metadata ?? throw new InvalidOperationException("Component has no declared default metadata.");
        return new(descriptor.TypeId, descriptor.Version, metadata.DefaultValue);
    }

    /// <summary>Type registration only, not live membership or write permission.</summary>
    public bool IsRegistered<T>() where T : struct, IComponent => _byType.ContainsKey(typeof(T));

    public JsonElement Encode<T>(T value) where T : struct, IComponent => JsonSerializer.SerializeToElement(Validate(value), SceneJson.Options);
    public T Decode<T>(ComponentSnapshot component) where T : struct, IComponent
    {
        ArgumentNullException.ThrowIfNull(component);
        return Decode(component) is T value ? value :
            throw new ArgumentException("Component does not match the requested registered value type.");
    }

    internal void Freeze()
    {
        if (_registering) throw new InvalidOperationException("Cannot create a World during component registration.");
        _frozen = true;
    }
    internal ComponentDescriptor Describe(Type type) => Require(type).Descriptor;
    // Trusted registration policy, not serialized metadata or an Agent-controlled flag.
    internal void VerifyRuntimeAttachment(Type type)
    {
        if (!Require(type).RuntimeAttachable) throw new InvalidOperationException("This component requires authoring/startup composition; runtime attachment is not supported.");
    }
    internal IComponentPool CreatePool(Type type) => Require(type).CreatePool();
    // Eligibility concerns serialization only. Trusted value validation still runs on EVERY write.
    internal bool CanCacheEncoding(Type type) => Require(type).Cacheable;
    internal T Validate<T>(T value) where T : struct, IComponent => Validate(value, out _);
    internal T Validate<T>(T value, out JsonElement encoding) where T : struct, IComponent
    {
        T validated = ((Registration<T>)Require(typeof(T))).Validate(value);
        encoding = JsonSerializer.SerializeToElement(validated, SceneJson.Options);
        CheckPayload(encoding);
        return validated;
    }
    internal JsonElement EncodeObject(object value) => JsonSerializer.SerializeToElement(value, value.GetType(), SceneJson.Options);
    internal void ValidateEncoding(ComponentSnapshot component)
    {
        if (!_byId.TryGetValue(component.TypeId, out var registration) || component.Version != registration.Descriptor.Version)
            throw new ArgumentException("Unknown component type/version: " + component.TypeId);
        CheckPayload(component.Data);
        SceneJson.VerifySnapshotComponentDepth(component.Data);
        registration.Check(component.Data);
    }
    internal object Decode(ComponentSnapshot component)
    {
        if (!_byId.TryGetValue(component.TypeId, out var registration) || component.Version != registration.Descriptor.Version)
            throw new ArgumentException("Unknown component type/version: " + component.TypeId);
        CheckPayload(component.Data);
        registration.Check(component.Data);
        object decoded = registration.Decode(component.Data);
        JsonElement normalized = EncodeObject(decoded);
        CheckPayload(normalized);
        registration.Check(normalized);
        return decoded;
    }

    // This slice supports closed object schemas, numeric/string/boolean fields and local $defs.
    // Full JSON Schema evaluation is not claimed.
    private static void CheckShape(JsonElement data, JsonElement schema, JsonElement root, int depth = 0)
    {
        if (depth > 32) throw new ArgumentException("Component schema nesting/reference limit exceeded.");
        if (schema.TryGetProperty("$ref", out var reference))
        {
            string path = reference.GetString() ?? "";
            if (!path.StartsWith("#/$defs/", StringComparison.Ordinal)) throw new ArgumentException("Unsupported schema reference.");
            CheckShape(data, root.GetProperty("$defs").GetProperty(path[8..]), root, depth + 1);
            return;
        }
        string kind = schema.GetProperty("type").GetString() ?? "";
        bool valid = kind switch
        {
            "object" => data.ValueKind == JsonValueKind.Object,
            "number" => data.ValueKind == JsonValueKind.Number && data.TryGetDouble(out double n) && double.IsFinite(n),
            "integer" => data.ValueKind == JsonValueKind.Number && data.TryGetInt64(out _),
            "string" => data.ValueKind == JsonValueKind.String,
            "boolean" => data.ValueKind is JsonValueKind.True or JsonValueKind.False,
            _ => throw new ArgumentException("Unsupported component schema type: " + kind)
        };
        if (!valid) throw new ArgumentException("Component field does not match its schema.");
        if (kind != "object") return;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        JsonElement properties = schema.GetProperty("properties");
        foreach (var property in data.EnumerateObject())
        {
            if (!seen.Add(property.Name) || !properties.TryGetProperty(property.Name, out var field))
                throw new ArgumentException("Unknown or duplicate component field: " + property.Name);
            CheckShape(property.Value, field, root, depth + 1);
        }
        if (schema.TryGetProperty("required", out var required))
            foreach (var field in required.EnumerateArray())
                if (!seen.Contains(field.GetString()!)) throw new ArgumentException("Missing component field: " + field.GetString());
    }

    private Registration Require(Type type) => _byType.TryGetValue(type, out var value) ? value :
        throw new ArgumentException("Component type is not registered: " + type.Name);
    private static void CheckPayload(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object || System.Text.Encoding.UTF8.GetByteCount(data.GetRawText()) > MaxPayloadBytes)
            throw new ArgumentException("Component payload must be a bounded object.");
    }
    private static void VerifyValueType(Type type, HashSet<Type> visited)
    {
        if (type == typeof(Entity))
            throw new ArgumentException("Persistent components cannot retain runtime Entity identities, including nested fields.");
        if (type == typeof(IntPtr) || type == typeof(UIntPtr) || type.IsPointer || type.IsFunctionPointer)
            throw new ArgumentException("Components cannot retain native addresses.");
        if (type == typeof(string) || type.IsPrimitive || type.IsEnum || type == typeof(decimal) || type == typeof(Guid)) return;
        if (!type.IsValueType || type.IsPointer || type.IsByRefLike) throw new ArgumentException("Components cannot retain mutable reference objects or pointers.");
        if (!visited.Add(type)) return;
        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            VerifyValueType(field.FieldType, visited);
    }
}

internal static class SceneJson
{
    internal static void VerifySnapshotComponentDepth(JsonElement value)
    {
        // World and SceneDocument both add five containers before the Data root:
        // document / objects[] / object / components[] / component. Per-item length counting
        // must retain the FULL serializer's depth limit, independently of schema validation.
        Visit(value, Options.MaxDepth - 5);
        static void Visit(JsonElement node, int remaining)
        {
            if (node.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array)) return;
            if (remaining <= 0) throw new ArgumentException("Snapshot component nesting limit exceeded.");
            if (node.ValueKind == JsonValueKind.Object)
                foreach (var property in node.EnumerateObject()) Visit(property.Value, remaining - 1);
            else foreach (var item in node.EnumerateArray()) Visit(item, remaining - 1);
        }
    }
    internal static int MeasureBounded<T>(T value, int maximum)
    {
        using var output = new CountingOutput(maximum);
        JsonSerializer.Serialize(output, value, Options);
        return checked((int)output.Length);
    }
    private sealed class CountingOutput(int maximum) : Stream
    {
        private int _length;
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => _length;
        public override long Position { get => _length; set => throw new NotSupportedException(); }
        private void Count(int count)
        {
            if (count < 0 || count > maximum - _length) throw new ArgumentException("Snapshot size limit exceeded.");
            _length += count;
        }
        public override void Write(byte[] buffer, int offset, int count) => Count(buffer.AsSpan(offset, count).Length);
        public override void Write(ReadOnlySpan<byte> buffer) => Count(buffer.Length);
        public override void WriteByte(byte value) => Count(1);
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
    internal static byte[] EncodeBounded<T>(T value, int maximum)
    {
        using var output = new BoundedBuffer(maximum);
        JsonSerializer.Serialize(output, value, Options);
        return output.ToArray();
    }
    private sealed class BoundedBuffer(int maximum) : MemoryStream
    {
        private void CheckSize(int count)
        {
            if (count > maximum - Position) throw new ArgumentException("Snapshot size limit exceeded.");
        }
        public override void Write(byte[] buffer, int offset, int count) { CheckSize(count); base.Write(buffer, offset, count); }
        public override void Write(ReadOnlySpan<byte> buffer) { CheckSize(buffer.Length); base.Write(buffer); }
        public override void WriteByte(byte value) { CheckSize(1); base.WriteByte(value); }
    }
    internal static void RejectDuplicateFields(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new ArgumentException("Duplicate JSON field: " + property.Name);
                RejectDuplicateFields(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) RejectDuplicateFields(item);
    }
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        IncludeFields = true,
        IgnoreReadOnlyProperties = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        MaxDepth = 32
    };
}
