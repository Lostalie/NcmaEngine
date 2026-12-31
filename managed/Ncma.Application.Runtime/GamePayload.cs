using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ncma.Application;

public sealed record PayloadFile(string Path, long Size, string Sha256);
public sealed record PayloadIndex(int Schema, Guid ProjectId, string ProfileId, string Rid, string PlanHash,
    string[] Modules, PayloadFile[] Files);

// The seal has no launch authority. All consumers verify actual directory membership,
// including unexpected files and directories, before accepting the recorded identity.
public sealed class GamePayload
{
    public const string IndexName = "game.index.json";
    public const int MaxFiles = 8192, MaxIndexBytes = 4 * 1024 * 1024;
    public const long MaxTotal = 4L * 1024 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.General) {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 8
    };
    public Guid ProjectId { get; }
    public string ProfileId { get; }
    public string PlanHash { get; }
    public string Identity { get; }
    public ImmutableArray<PayloadFile> Files { get; }
    public ImmutableArray<string> Modules { get; }
    public long Size { get; }

    private GamePayload(PayloadIndex index, byte[] bytes)
    {
        ProjectId = index.ProjectId;
        ProfileId = index.ProfileId;
        PlanHash = index.PlanHash;
        Modules = [.. index.Modules];
        Files = [.. index.Files];
        Identity = Convert.ToHexString(SHA256.HashData(bytes));
        Size = index.Files.Sum(f => f.Size) + bytes.Length;
    }

    // An explicitly isolated acceptance run may use only a pre-existing, project-specific
    // child of its private temporary directory. Normal startup never consults TEMP for saves.
    public static string IsolatedProbeDirectory(string scratch, Guid projectId)
    {
        if (projectId == Guid.Empty) throw new InvalidDataException("game_probe_identity");
        return DirectoryPath(Path.Combine(DirectoryPath(Path.TrimEndingDirectorySeparator(scratch)),
            "NcmaProbe-" + projectId.ToString("N")));
    }

    public static void RequireSegment(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 255 || name.Trim() != name ||
            name.EndsWith('.') || name.Any(c => char.IsControl(c) || "<>:\"/\\|?*".Contains(c)))
            throw new InvalidDataException("payload_name");
        var stem = name.Split('.')[0].Trim().ToUpperInvariant();
        if (stem is "NUL" or "PRN" or "CON" or "AUX" or "CONIN$" or "CONOUT$" ||
            stem.Length == 4 && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)) &&
            "0123456789¹²³".Contains(stem[3])) throw new InvalidDataException("payload_device");
    }

    public static string DirectoryPath(string path, bool allowMissingLeaf = false)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal) ||
            path.IndexOf('/', StringComparison.Ordinal) >= 0 || path.Length > 1024 ||
            Path.GetFullPath(path) != path || !char.IsAsciiLetter(path[0]) || path.Length < 4)
            throw new InvalidDataException("payload_directory");
        string current = path[..3];
        foreach (string part in path[3..].Split(Path.DirectorySeparatorChar))
        {
            RequireSegment(part);
            current = Path.Combine(current, part);
            FileAttributes attributes;
            try { attributes = File.GetAttributes(current); }
            catch (FileNotFoundException) when (allowMissingLeaf && current == path) { return path; }
            catch (DirectoryNotFoundException) when (allowMissingLeaf && current == path) { return path; }
            if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
                throw new InvalidDataException("payload_directory_alias");
        }
        return path;
    }

    private static FileStream ReadFile(string file)
    {
        if ((File.GetAttributes(file) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0)
            throw new InvalidDataException("payload_link");
        return new(file, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan);
    }

    private static PayloadFile[] Inventory(string directory, bool sealedDirectory, CancellationToken cancellation)
    {
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var files = new List<PayloadFile>();
        long size = 0;
        void Visit(string folder, string prefix, int depth)
        {
            if (depth > 24) throw new InvalidDataException("payload_depth");
            int count = files.Count;
            foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
            {
                cancellation.ThrowIfCancellationRequested();
                RequireSegment(entry.Name);
                string relative = prefix + entry.Name;
                if (relative.Length > 480 || (entry.Attributes & FileAttributes.ReparsePoint) != 0 ||
                    !paths.Add(relative) || paths.Count > MaxFiles * 2) throw new InvalidDataException("payload_entry");
                if (relative.Equals(IndexName, StringComparison.OrdinalIgnoreCase))
                {
                    if (relative == IndexName && sealedDirectory && entry is FileInfo) continue;
                    throw new InvalidDataException("payload_index_collision");
                }
                if (entry is DirectoryInfo)
                {
                    Visit(entry.FullName, relative + "/", depth + 1);
                    continue;
                }
                if (files.Count >= MaxFiles) throw new InvalidDataException("payload_file_budget");
                using var input = ReadFile(entry.FullName);
                long length = input.Length;
                if (length > MaxTotal - size) throw new InvalidDataException("payload_byte_budget");
                size += length;
                files.Add(new(relative, length, Convert.ToHexString(SHA256.HashData(input))));
                if (input.Length != length || input.Position != length) throw new IOException("payload_changed");
            }
            if (files.Count == count) throw new InvalidDataException("payload_empty");
        }
        Visit(directory, "", 0);
        return [.. files.OrderBy(f => f.Path, StringComparer.Ordinal)];
    }

    private static void Validate(PayloadIndex index)
    {
        static bool Key(string? key) => key is { Length: > 0 and <= 128 } &&
            key[0] is >= 'a' and <= 'z' && key.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '-');
        if (index.Schema != 1 || index.ProjectId == Guid.Empty || !Key(index.ProfileId) || index.Rid != "win-x64" ||
            index.PlanHash is not { Length: 64 } || !index.PlanHash.All(char.IsAsciiHexDigitUpper) ||
            index.Files is not { Length: > 0 and <= MaxFiles } ||
            index.Modules is not { Length: <= 4096 } || index.Modules.Any(m =>
                m?.Split(':') is not [var plugin, var module] || !Key(plugin) || !Key(module)) ||
            !index.Modules.SequenceEqual(index.Modules.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)))
            throw new InvalidDataException("payload_contract");
    }

    public static GamePayload Seal(string directory, Guid project, string profile, string planHash,
        IEnumerable<string> modules, CancellationToken cancellation = default)
    {
        string root = DirectoryPath(directory);
        var index = new PayloadIndex(1, project, profile, "win-x64", planHash,
            [.. modules.Order(StringComparer.Ordinal)], Inventory(root, false, cancellation));
        Validate(index);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(index, Json);
        if (bytes.Length > MaxIndexBytes) throw new InvalidDataException("payload_index_budget");
        cancellation.ThrowIfCancellationRequested();
        using (var output = new FileStream(Path.Combine(root, IndexName), FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            output.Write(bytes);
            output.Flush(true);
        }
        return Verify(root, project, profile, Convert.ToHexString(SHA256.HashData(bytes)), cancellation);
    }

    public static GamePayload Verify(string directory, Guid? project = null, string? profile = null,
        string? identity = null, CancellationToken cancellation = default)
    {
        string root = DirectoryPath(directory);
        using var input = ReadFile(Path.Combine(root, IndexName));
        if (input.Length is <= 0 or > MaxIndexBytes) throw new InvalidDataException("payload_index_budget");
        var bytes = new byte[(int)input.Length];
        input.ReadExactly(bytes);
        if (identity is not null && Convert.ToHexString(SHA256.HashData(bytes)) != identity)
            throw new InvalidDataException("payload_identity_changed");
        var index = JsonSerializer.Deserialize<PayloadIndex>(bytes, Json) ?? throw new InvalidDataException("payload_index");
        Validate(index);
        if (!bytes.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(index, Json)) ||
            project.HasValue && project.Value != index.ProjectId || profile is not null && profile != index.ProfileId)
            throw new InvalidDataException("payload_source_mismatch");
        if (!index.Files.SequenceEqual(Inventory(root, true, cancellation))) throw new InvalidDataException("payload_inventory_changed");
        return new(index, bytes);
    }
}
