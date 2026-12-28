using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record PluginReviewPage(string File, string Role, int Bytes, string Sha256, string Text);

// A local, owner-session preview. No public constructor, execution token or serialized trust.
public sealed class LocalPluginReview
{
    internal const int MaxFile = 64 * 1024, MaxTotal = 256 * 1024, MaxFiles = 18;
    private readonly Dictionary<string, byte[]> content;
    internal string ProjectIdentity { get; }
    internal string ManifestPath { get; }
    internal PluginManifest? Manifest { get; }
    public string SourceLabel { get; }
    public string PluginId { get; }
    public string Revision { get; }
    public Guid ProjectId { get; }
    public string Digest { get; }
    public bool IsTemplate { get; }
    public ImmutableArray<PluginReviewPage> Pages { get; }
    public ImmutableArray<string> Paths { get; }
    internal byte[] Copy(string file) => (byte[])content[file].Clone();

    internal LocalPluginReview(Guid projectId, string revision, string projectIdentity, string manifestPath,
        string id, Dictionary<string, byte[]> files, string? origin, PluginManifest? manifest = null)
    {
        (ProjectId, Revision, ProjectIdentity, ManifestPath, PluginId, IsTemplate) =
            (projectId, revision, projectIdentity, manifestPath, id, origin is null);
        SourceLabel = JsonSerializer.Serialize(manifestPath).Replace("#", "\\u0023", StringComparison.Ordinal);
        content = files;
        Manifest = manifest;
        Paths = [.. files.Keys.Order(StringComparer.Ordinal)];
        var pages = ImmutableArray.CreateBuilder<PluginReviewPage>();
        var inventory = new List<WorkflowEvidenceFile>();
        var utf8 = new UTF8Encoding(false, true);
        foreach (var file in Paths)
        {
            byte[] bytes = files[file];
            string hash = Convert.ToHexString(SHA256.HashData(bytes));
            inventory.Add(new(file, bytes.Length, hash));
            string text = utf8.GetString(bytes);
            if (text.Contains('\0') || string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("plugin_source_text");
            string role = file.Split('/')[0] switch {
                "Runtime" => "运行模块", "Editor" => "编辑器模块", "Tests" => "测试模块", "Assets" => "资源",
                "LICENSE.txt" => "许可说明", _ => "插件清单"
            };
            // Split only ASCII JSON escapes. The view can wrap without hiding Unicode controls.
            string encoded = JsonSerializer.Serialize(text).Replace("#", "\\u0023", StringComparison.Ordinal);
            const int pageLength = 640;
            for (int i = 0; i < encoded.Length; i += pageLength)
                pages.Add(new(file, role, bytes.Length, hash, encoded.Substring(i, Math.Min(pageLength, encoded.Length - i))));
        }
        Pages = pages.ToImmutable();
        Digest = WorkflowEvidenceRules.Digest(new { format = 1, projectId, revision, projectIdentity, manifestPath, id, origin, inventory });
    }
}

// Reviewed bytes only. Future build steps must obtain separate authority and use CopyFile,
// never pass a live working directory to MSBuild.
public sealed class ReviewedPluginSource
{
    private readonly LocalPluginReview source;
    internal LocalPluginReview Review => source;
    public Guid CaptureId { get; } = Guid.NewGuid();
    public string PluginId => source.PluginId;
    public Guid ProjectId => source.ProjectId;
    public string Revision => source.Revision;
    public string Digest => source.Digest;
    public ImmutableArray<string> Files => source.Paths;
    internal ReviewedPluginSource(LocalPluginReview review) => source = review;
    internal byte[] CopyFile(string file) => source.Copy(file);
}
