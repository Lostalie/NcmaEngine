using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Application;
using Ncma.Assets;
using Ncma.Editor.Services;

namespace Ncma.Export;

public sealed record CookCacheEntry(string Key, string File, string Sha256, long Bytes, bool Hit, int Isolated);

// Immutable slots: a torn or mismatched slot is retained as evidence, never
// overwritten, loaded or treated as a reason to accept an unverified generation.
internal sealed class CookCache(string directory)
{
    private readonly string root = GamePayload.DirectoryPath(directory);
    private readonly List<CookCacheEntry> entries = [];
    internal ImmutableArray<CookCacheEntry> Entries => [.. entries];

    internal byte[] Get(string file, object recipe, string expected, int limit, Func<byte[]> build, CancellationToken token)
    {
        string key = CookGraph.Hash(JsonSerializer.SerializeToUtf8Bytes(recipe));
        AssetRecordCodec.ValidateHash(expected);
        using var pins = new WorkflowPhysicalPins();
        pins.Directory(root);
        for (int slot = 0; slot < 16; ++slot)
        {
            token.ThrowIfCancellationRequested();
            string path = Path.Combine(root, $"{key}-{slot:D2}.blob");
            if (File.Exists(path))
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new IOException("cook_cache_link");
                if (new FileInfo(path).Length > limit) continue;
                var observed = pins.Observe(path, limit, allowEmpty: true);
                if (observed.Bytes > limit || observed.Sha256 != expected) continue;
                byte[] cached = File.ReadAllBytes(path);
                if (cached.Length != observed.Bytes || CookGraph.Hash(cached) != expected)
                    throw new InvalidDataException("cook_cache_race");
                entries.Add(new(key, file, expected, cached.Length, true, slot));
                return cached;
            }
            byte[] bytes = build();
            token.ThrowIfCancellationRequested();
            if (bytes.Length > limit || CookGraph.Hash(bytes) != expected)
                throw new InvalidDataException("cook_generation_mismatch:" + file);
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                output.Write(bytes);
                output.Flush(true);
            }
            pins.File(path, expected, bytes.Length);
            entries.Add(new(key, file, expected, bytes.Length, false, slot));
            return bytes;
        }
        throw new IOException("cook_cache_slot_budget");
    }
}

internal sealed class CookFiles : IDisposable
{
    private readonly WorkflowPhysicalPins pins = new(maximumDirectories: 4096);
    private readonly HashSet<string> directories = new(StringComparer.OrdinalIgnoreCase);
    private readonly string root;
    private long remaining;
    internal CookFiles(string folder, long limit)
    {
        root = GamePayload.DirectoryPath(folder);
        pins.Directory(root);
        directories.Add(root);
        remaining = limit;
    }
    private string Destination(string relative, byte[] bytes)
    {
        if (bytes.LongLength > remaining || relative.Length is 0 or > 1024) throw new IOException("cook_file_budget");
        string path = root;
        string[] parts = relative.Split('/');
        foreach (var part in parts) GamePayload.RequireSegment(part);
        for (int i = 0; i + 1 < parts.Length; ++i)
        {
            string child = Path.Combine(path, parts[i]);
            if (directories.Add(child))
            {
                if (Directory.Exists(child)) pins.Directory(child);
                else pins.CreateStageChild(path, parts[i]);
            }
            path = child;
        }
        return Path.Combine(path, parts[^1]);
    }
    internal void Put(string relative, byte[] bytes)
    {
        using var stream = new FileStream(Destination(relative, bytes), FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(true);
        remaining -= bytes.LongLength;
    }
    internal void PutReviewed(IEnumerable<KeyValuePair<string, byte[]>> inputs, Action<string, byte[]> verify, CancellationToken token)
    {
        string Reserve(string key, byte[] bytes)
        {
            string file = Destination(key, bytes);
            remaining -= bytes.LongLength;
            return file;
        }
        BuildInputWriter.Write(inputs, Reserve, verify, token);
    }
    public void Dispose() => pins.Dispose();
}
