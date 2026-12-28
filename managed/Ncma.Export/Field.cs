using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using Ncma.Extensions;

namespace Ncma.Export;

// Short-lived cursor. Models never keep a JsonDocument or mutable deserialization arrays.
internal readonly record struct Field(string File, string Path, JsonElement Element)
{
    public ManifestException Error(string code) => new(File, Path, code);

    public void Object(params string[] allowed)
    {
        if (Element.ValueKind != JsonValueKind.Object) throw Error("object_required");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var p in Element.EnumerateObject())
        {
            if (!allowed.Contains(p.Name, StringComparer.Ordinal)) throw Child(p.Name).Error("unknown_field");
            if (!seen.Add(p.Name)) throw Child(p.Name).Error("duplicate_field");
        }
    }

    public Field Child(string name) => new(File, $"{Path}.{name}",
        Element.TryGetProperty(name, out var value) ? value : default);
    public Field Need(string name)
    {
        var child = Child(name);
        return child.Missing ? throw child.Error("required") : child;
    }
    public bool Missing => Element.ValueKind == JsonValueKind.Undefined;

    public int Schema(params int[] supported)
    {
        var schema = Need("schemaVersion");
        int version = schema.Integer(0, int.MaxValue);
        return supported.Contains(version) ? version : throw schema.Error("unsupported_schema");
    }

    public string Text(int limit = 256)
    {
        if (Element.ValueKind != JsonValueKind.String) throw Error("string_required");
        string s = Element.GetString()!;
        if (s.Length == 0 || s.Length > limit || s != s.Trim() || s.Any(char.IsControl))
            throw Error("invalid_text");
        return s;
    }

    public string OneOf(params string[] choices)
    {
        var s = Text();
        return choices.Contains(s, StringComparer.Ordinal) ? s : throw Error("unsupported_value");
    }

    public int Integer(int min, int max)
    {
        if (Element.ValueKind != JsonValueKind.Number || !Element.TryGetInt32(out int n) || n < min || n > max)
            throw Error("integer_out_of_range");
        return n;
    }

    public bool Boolean() => Element.ValueKind switch
    {
        JsonValueKind.True => true, JsonValueKind.False => false, _ => throw Error("boolean_required")
    };

    public string Id()
    {
        string id = Text(ExtensionDescriptor.MaxIdLength);
        try { ExtensionDescriptor.ValidateId(id); }
        catch (ExtensionRejectedException ex) { throw Error(ex.Code); }
        return id;
    }

    public ExtensionVersion Version()
    {
        var parts = Text(17).Split('.');
        if (parts.Length != 3 || parts[0] == "0") throw Error("invalid_version");
        return new(VersionPart(parts[0]), VersionPart(parts[1]), VersionPart(parts[2]));
    }

    private int VersionPart(string s) => ushort.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var n)
        && s == n.ToString(CultureInfo.InvariantCulture) ? n : throw Error("invalid_version");

    public ImmutableArray<T> List<T>(int max, Func<Field, T> parse, Func<T, string> key, int min = 0)
    {
        if (Missing && min == 0) return [];
        if (Element.ValueKind != JsonValueKind.Array) throw Error("array_required");
        int count = Element.GetArrayLength();
        if (count < min || count > max) throw Error("array_budget");
        var result = ImmutableArray.CreateBuilder<T>(count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in Element.EnumerateArray())
        {
            var child = new Field(File, $"{Path}[{result.Count}]", item);
            T value = parse(child);
            if (!seen.Add(key(value))) throw child.Error("duplicate_entry");
            result.Add(value);
        }
        return result.MoveToImmutable();
    }

    public ImmutableArray<string> Ids(int max = 64) => List(max, x => x.Id(), x => x);
}
