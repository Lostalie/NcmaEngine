using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Scene;

namespace Ncma.Export;

// Read-only authoring preflight. A later build must capture and revalidate its inputs.
internal sealed class ProjectFiles
{
    private const int ManifestLimit = 64 * 1024;
    private static readonly EnumerationOptions ExactMatch = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive, MatchType = MatchType.Simple,
        AttributesToSkip = 0, IgnoreInaccessible = false
    };
    private readonly string root;
    private readonly Dictionary<string, byte[]> sceneHashes = new(StringComparer.Ordinal);
    internal string ProjectFile { get; }

    internal ProjectFiles(string path, string extension = ".ncmaproject")
    {
        string full = Path.GetFullPath(path);
        ProjectFile = Path.GetFileName(full);
        var input = new Field(ProjectFile, "$", default);
        if (!ProjectFile.EndsWith(extension, StringComparison.Ordinal)) throw input.Error("project_extension");
        root = Path.GetDirectoryName(full)!;
    }

    private static void RejectLink(string path, Field at)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw at.Error("path_redirected");
    }

    internal string Resolve(string relative, Field at, bool directory)
    {
        if (relative.Length is 0 or > 1024 || relative.Contains('\\') || Path.IsPathRooted(relative))
            throw at.Error("invalid_relative_path");
        var current = root;
        try
        {
            // A profile can be selected long after the project was opened.
            for (var parent = new DirectoryInfo(root); parent is not null; parent = parent.Parent)
                RejectLink(parent.FullName, at);
            foreach (var part in relative.Split('/'))
            {
                if (part.Length is 0 or > 255 || part != part.Trim() || part.EndsWith('.') ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.IndexOfAny([':', '*', '?']) >= 0)
                    throw at.Error("invalid_relative_path");
                var matches = Directory.EnumerateFileSystemEntries(current, part, ExactMatch).Take(2).ToArray();
                if (matches.Length == 0) throw at.Error("path_missing");
                if (matches.Length > 1 || Path.GetFileName(matches[0]) != part)
                    throw at.Error("path_case_conflict");
                current = matches[0];
                RejectLink(current, at);
            }
            if ((File.GetAttributes(current) & FileAttributes.Directory) != (directory ? FileAttributes.Directory : 0))
                throw at.Error("path_kind");
            return current;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { throw at.Error("path_unavailable"); }
    }

    internal Action<string, byte[]>? OnRead { get; init; }
    internal bool UseDefaultRelease { get; init; }
    internal byte[]? ProposedSettings { get; init; }
    // For the two-document first-registration preview only. Real source bytes
    // are independently checked before approving and again before writing.
    internal (byte[] Project, byte[] Settings)? SelectionPreview { get; init; }
    // Editor-owned, in-memory candidate documents only. No permissions,
    // executable paths or replacement rights derive from a preview.
    internal IReadOnlyDictionary<string, byte[]>? DocumentPreview { get; init; }
    // An interrupted editor transaction can already have published a new
    // profile. Exclude it while reading the pre-transaction snapshot.
    internal IReadOnlySet<string>? AbsentDocuments { get; init; }
    internal byte[] Read(string relative, Field at, int limit)
    {
        if (AbsentDocuments?.Contains(relative) == true) throw at.Error("path_missing");
        if (DocumentPreview != null && DocumentPreview.TryGetValue(relative, out var candidate))
        {
            if (candidate.Length > limit) throw at.Error("file_budget");
            OnRead?.Invoke(relative, candidate);
            return candidate;
        }
        if (SelectionPreview is { } preview && (relative == ProjectFile || relative == "Settings/Plugins.json"))
        {
            byte[] proposed = relative == ProjectFile ? preview.Project : preview.Settings;
            if (proposed.Length > limit) throw at.Error("file_budget");
            OnRead?.Invoke(relative, proposed);
            return proposed;
        }
        string path = Resolve(relative, at, false);
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            long length = stream.Length;
            if (length > limit) throw at.Error("file_budget");
            byte[] bytes = new byte[(int)length];
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1) throw at.Error("file_changed");
            OnRead?.Invoke(relative, bytes);
            return bytes;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { throw at.Error("file_unavailable"); }
    }

    internal T Manifest<T>(string file, Func<Field, T> parse, Field? reference = null)
        => Manifest(file, (field, _) => parse(field), reference);

    internal T Manifest<T>(string file, Func<Field, byte[], T> parse, Field? reference = null)
    {
        byte[] data = Read(file, reference ?? new Field(file, "$", default), ManifestLimit);
        if (file == "Settings/Plugins.json" && ProposedSettings is { } proposal)
        {
            if (proposal.Length > ManifestLimit) throw new ManifestException(file, "$", "file_budget");
            data = proposal;
        }
        try
        {
            using var doc = JsonDocument.Parse(data, new JsonDocumentOptions { MaxDepth = 16 });
            return parse(new Field(file, "$", doc.RootElement), data);
        }
        catch (JsonException e) { throw new ManifestException(file, e.Path ?? "$", "invalid_json"); }
        catch (InvalidOperationException) { throw new ManifestException(file, "$", "invalid_json_value"); }
    }

    internal string[] ProfileFiles()
    {
        const string folder = "Settings/BuildProfiles";
        var field = new Field(folder, "$", default);
        try
        {
            string directory;
            try { directory = Resolve(folder, field, true); }
            catch (ManifestException e) when (e.Code == "path_missing") { return []; }
            var paths = new List<string>();
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
            {
                if (paths.Count == 128) throw field.Error("profile_budget");
                RejectLink(entry, field);
                if (!entry.EndsWith(".ncexport", StringComparison.Ordinal) || Directory.Exists(entry))
                    throw field.Error("unexpected_profile_entry");
                string name = folder + "/" + Path.GetFileName(entry);
                if (AbsentDocuments?.Contains(name) != true) paths.Add(name);
            }
            if (DocumentPreview != null)
                foreach (string name in DocumentPreview.Keys.Where(n => n.StartsWith(folder + "/", StringComparison.Ordinal)))
                {
                    if (!paths.Contains(name, StringComparer.Ordinal)) paths.Add(name);
                    if (paths.Count > 128) throw field.Error("profile_budget");
                }
            return paths.Order(StringComparer.Ordinal).ToArray();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { throw field.Error("profile_inventory_unavailable"); }
    }

    internal string DirectoryName(string relative, Field at)
    {
        Resolve(relative, at, true);
        return relative;
    }

    internal string Asset(Field input, IEnumerable<string> roots)
        => CheckAsset(input.Text(1024), input, roots);

    internal string CheckAsset(string relative, Field input, IEnumerable<string> roots)
    {
        if (!roots.Any(r => relative.StartsWith(r + "/", StringComparison.Ordinal)))
            throw input.Error("asset_outside_roots");
        Resolve(relative, input, false);
        return relative;
    }

    internal string Scene(Field input, Action<string, SceneDocumentSnapshot> collect)
    {
        string relative = input.Text(1024);
        if (!relative.EndsWith(".ncmascene", StringComparison.Ordinal)) throw input.Error("scene_extension");
        byte[] bytes = Read(relative, input, SceneDocumentCodec.MaxBytes);
        SceneDocumentSnapshot scene;
        try { scene = SceneDocumentCodec.Decode(bytes); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or JsonException or InvalidDataException)
        { throw input.Error("invalid_scene"); }
        collect(relative, scene);
        sceneHashes[relative] = SHA256.HashData(bytes);
        return relative;
    }

    internal SceneDocumentSnapshot CaptureScene(string relative)
    {
        var at = new Field(relative, "$", default);
        if (!sceneHashes.TryGetValue(relative, out var expected)) throw at.Error("scene_not_analyzed");
        byte[] bytes = Read(relative, at, SceneDocumentCodec.MaxBytes);
        if (!SHA256.HashData(bytes).AsSpan().SequenceEqual(expected)) throw at.Error("scene_analysis_stale");
        return SceneDocumentCodec.Decode(bytes);
    }
}
