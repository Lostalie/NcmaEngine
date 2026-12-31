using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;
using Ncma.Export;

namespace Ncma.Editor.Services;

internal sealed class PluginProjectSnapshot
{
    internal const string Settings = "Settings/Plugins.json";
    internal PluginDraft Saved { get; }
    internal PluginAnalysis Analysis { get; }
    internal ProjectFiles Files { get; }
    internal byte[] ProjectBytes { get; }
    internal byte[]? SettingsBytes { get; }
    internal string InputStamp { get; }
    internal string Revision { get; }
    internal ImmutableArray<PluginDomainStatus> Domains { get; } = [];
    internal ImmutableArray<PluginScanIssue> Issues { get; } = [];

    internal PluginProjectSnapshot(string path, bool scan, byte[]? proposal = null,
        (byte[] Project, byte[] Settings)? selection = null, Action<string, byte[]>? capture = null,
        bool export = false, IReadOnlyDictionary<string, byte[]>? documents = null,
        IReadOnlySet<string>? absent = null)
    {
        var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        byte[]? settings = null;
        byte[]? projectBytes = null;
        long total = 0;
        Files = new(path)
        {
            DocumentPreview = documents,
            AbsentDocuments = absent,
            ProposedSettings = proposal,
            UseDefaultRelease = export,
            SelectionPreview = selection,
            OnRead = (file, bytes) =>
            {
                if (file == Path.GetFileName(path)) projectBytes = bytes;
                if ((total += bytes.Length) > 128L * 1024 * 1024)
                    throw new ManifestException(file, "$", "plugin_capture_budget");
                capture?.Invoke(file, bytes);
                if (file == Settings)
                {
                    settings = bytes;
                    return;
                }
                string hash = Convert.ToHexString(SHA256.HashData(bytes));
                if (!hashes.TryAdd(file, hash) && hashes[file] != hash)
                    throw new ManifestException(file, "$", "plugin_capture_changed");
            }
        };
        var project = AuthoringProject.Load(Files);
        DomainScan[] scans = [];
        if (scan)
        {
            var scanner = new PluginDomainScanner(project, Files);
            scans = scanner.Collect();
            Domains = scanner.Report;
            Issues = scanner.Issues;
        }
        var analysis = new PluginAnalysis(project, new(1, 0, 0),
            new Dictionary<string, int> { [RuntimePhysicsPlan.SharedUnit] = RuntimePhysicsPlan.AbiMajor,
                [RuntimeRenderPlan.SharedUnit] = 1, [RuntimeRenderPlan.NeutralUnit] = 1 }, scans);
        Analysis = analysis;
        Saved = new(analysis);
        SettingsBytes = settings;
        ProjectBytes = projectBytes ?? throw new InvalidOperationException("plugin_project_not_read");
        InputStamp = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { scan, hashes })));
        Revision = InputStamp + ":" + Convert.ToHexString(SHA256.HashData(settings ?? []));
    }

    // The closed schema has already rejected duplicate fields. Replace boolean tokens
    // only, even if IDs/keys are escaped, fields are reordered, or whitespace is unusual.
    internal byte[] Render(PluginDraft draft)
    {
        var source = SettingsBytes ?? throw new InvalidOperationException("plugin_settings_missing");
        var reader = new Utf8JsonReader(source);
        using var result = new MemoryStream();
        int index = 0, offset = 0;
        while (reader.Read())
        {
            if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 3 ||
                !reader.ValueTextEquals("enabled"u8)) continue;
            if (!reader.Read() || index >= Saved.Saved.Length) throw new InvalidDataException("plugin_settings_shape");
            var item = Saved.Saved[index++];
            if (item.Enabled != reader.GetBoolean()) throw new InvalidDataException("plugin_settings_shape");
            int token = checked((int)reader.TokenStartIndex);
            result.Write(source.AsSpan(offset, token - offset));
            result.Write(draft.Enabled(item.Manifest.Id) ? "true"u8 : "false"u8);
            offset = checked((int)reader.BytesConsumed);
        }
        if (index != Saved.Saved.Length) throw new InvalidDataException("plugin_settings_shape");
        result.Write(source.AsSpan(offset));
        return result.ToArray();
    }

    internal string SettingsPath() => Files.Resolve(Settings, new(Settings, "$", default), false);
}
