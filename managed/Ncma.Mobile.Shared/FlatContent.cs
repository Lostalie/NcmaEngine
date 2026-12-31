using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ncma.Mobile;

// Shared wire format only. Neither platform needs to load the exporter or authoring plugins.
internal sealed record MobilePoint(string Id, Guid Object, string[] Aliases);
internal sealed record MobileLevel(string Id, string[] Aliases, MobilePoint[] Points, byte[] Image, string Digest);
internal sealed record MobileItem(Guid Id, string Page, string Name, string Kind, string Action,
    string Text, float X, float Y, float Width, float Height, float Radius, float Size,
    float Left, float Top, uint Fill, uint Foreground);
internal sealed record MobileFile(string Name, string Digest, int Size);
internal sealed record FlatContent(int Schema, string Recipe, Guid Project, string Profile, string Slot,
    string InputHash, string ApplicationId, int Version, string Title, string Entry, int Width, int Height,
    MobileLevel[] Levels, MobileItem[] Items, MobileFile[] Files, int ProgressFormat)
{
    internal const string Format = "ncma.android.flat.canvas.v1";
    internal const string MiniGameFormat = "ncma.minigame.flat.canvas.v1";
    internal const string SceneFormat = "ncma.android.scene.vulkan.v1";
    internal const int MaxBytes = 16 * 1024 * 1024;
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    internal static readonly JsonSerializerOptions Json = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 16
    };
    internal byte[] Encode()
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(this, Json);
        if (bytes.Length > MaxBytes) throw new InvalidDataException("android_content_budget");
        return bytes;
    }
    internal static FlatContent Open(byte[] bytes, string expected, string applicationId, int version, string recipe = Format)
    {
        if (bytes.Length is 0 or > MaxBytes || Hash(bytes) != expected)
            throw new InvalidDataException("android_content_identity");
        var value = JsonSerializer.Deserialize<FlatContent>(bytes, Json)
            ?? throw new InvalidDataException("android_content_empty");
        if (value.Schema != 1 || recipe is not (Format or MiniGameFormat or SceneFormat) || value.Recipe != recipe || value.ApplicationId != applicationId ||
            value.Version != version || value.ProgressFormat is not (1 or 2) ||
            value.Project == Guid.Empty || value.Slot is not ("game" or "demo") ||
            value.Width is < 320 or > 4096 || value.Height is < 240 or > 4096 ||
            value.Levels.Length is < 2 or > 128 || value.Levels.Count(l => l.Id == value.Entry) != 1 ||
            value.Items.Length is 0 or > 4096 || (recipe != MiniGameFormat && !value.Files.Any(f => f.Name == "ui.ttf")))
            throw new InvalidDataException("android_content_contract");
        return value;
    }
}
