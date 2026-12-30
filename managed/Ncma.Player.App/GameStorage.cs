using System.Security.Cryptography;
using Ncma.Application;

namespace Ncma.Player.App;

// The package name, current working directory and save key never select a filesystem path.
internal sealed class GameStorage
{
    public const int MaxSave = 1024 * 1024;
    private readonly string root;
    public string Report { get; }

    internal GameStorage(GameIdentity id, string localData, bool preview = false)
    {
        root = GamePayload.DirectoryPath(localData);
        root = EnsureChild(root, "NcmaGames");
        if (preview) root = EnsureChild(root, "Previews");
        foreach (string leaf in new[] { id.ProjectId.ToString("N"), id.DataSlot })
            root = EnsureChild(root, leaf);
        Report = Path.Combine(EnsureChild(root, "Logs"), $"player-{Environment.ProcessId}-{Guid.NewGuid():N}.json");
    }

    internal static void RequireSlot(int slot)
    {
        if ((uint)slot >= 32) throw new ArgumentOutOfRangeException(nameof(slot));
    }

    private static string EnsureChild(string parent, string name)
    {
        GamePayload.RequireSegment(name);
        string path = Path.Combine(parent, name);
        GamePayload.DirectoryPath(path, true);
        Directory.CreateDirectory(path);
        return GamePayload.DirectoryPath(path);
    }

    // Startup reads settings before the renderer has negotiated its ABI. Only
    // a committed write may create Settings or Saves; missing is not an error.
    internal string CheckedPath(string directory, string name) => Path.Combine(EnsureChild(root, directory), name);
    internal string? Existing(string directory, string name)
    {
        string parent = GamePayload.DirectoryPath(Path.Combine(root, directory), allowMissingLeaf: true);
        string path = Path.Combine(parent, name);
        try { return Present(path) ? path : null; }
        catch (DirectoryNotFoundException)
        {
            // The leaf directory may be absent, but disappearing ancestors,
            // access errors and aliases must not be treated as new game data.
            GamePayload.DirectoryPath(root);
            return null;
        }
    }

    internal static bool Present(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
                throw new IOException("game_data_alias");
            return true;
        }
        catch (FileNotFoundException) { return false; }
    }

    public byte[]? Load(int slot)
    {
        RequireSlot(slot);
        if (Existing("Saves", $"slot-{slot:D2}.sav") is not { } path) return null;
        using var f = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (f.Length is < 32 or > MaxSave + 32) throw new IOException("game_save_size");
        Span<byte> hash = stackalloc byte[32];
        f.ReadExactly(hash);
        var bytes = new byte[(int)f.Length - 32];
        f.ReadExactly(bytes);
        if (!hash.SequenceEqual(SHA256.HashData(bytes))) throw new IOException("game_save_hash");
        return bytes;
    }

    public void Save(int slot, ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > MaxSave) throw new ArgumentOutOfRangeException(nameof(bytes));
        RequireSlot(slot);
        Persist(Path.Combine(EnsureChild(root, "Saves"), $"slot-{slot:D2}.sav"), bytes);
    }

    public bool Muted
    {
        get
        {
            if (Existing("Settings", "audio.bin") is not { } path) return false;
            using var f = File.OpenRead(path);
            return f.Length == 1 && f.ReadByte() == 1;
        }
        set => Persist(Path.Combine(EnsureChild(root, "Settings"), "audio.bin"), [value ? (byte)1 : (byte)0], false);
    }

    private static void Persist(string path, ReadOnlySpan<byte> bytes, bool withDigest = true)
    {
        string stage = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var f = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            if (withDigest) f.Write(SHA256.HashData(bytes));
            f.Write(bytes);
            f.Flush(true);
        }
        GamePayload.DirectoryPath(Path.GetDirectoryName(path)!);
        if (Present(path))
        {
            string previous = path + ".previous";
            _ = Present(previous);
            File.Replace(stage, path, previous);
        }
        else File.Move(stage, path);
    }
}
