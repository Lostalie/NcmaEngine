using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text.Json;

namespace Ncma.Editor.Services;

// Add exactly one already installed plugin, initially disabled. Selection is
// not execution, and an installation receipt on disk is never an input token.
public sealed class PluginSelectionReview
{
    public const int LifetimeSeconds = 60;
    public Guid Id { get; }
    public PluginInstallationReceipt Installation { get; }
    public string Fingerprint { get; }
    public string ProjectSha256 { get; }
    public string SettingsSha256 { get; }
    public string ProposedRevision { get; }
    public bool FirstSelection { get; }
    public ImmutableArray<string> Profiles { get; }
    internal long Created { get; }
    internal byte[] ProjectBytes { get; }
    internal byte[] SettingsBytes { get; }
    internal string SourceRevision { get; }
    internal string TargetStamp { get; }

    internal PluginSelectionReview(Guid id, long created, string path, PluginProjectSnapshot current,
        PluginInstallationReceipt installation, string targetStamp)
    {
        Id = id;
        Created = created;
        Installation = installation;
        TargetStamp = targetStamp;
        SourceRevision = current.Revision;
        var plan = installation.Plan;
        if (current.Saved.Saved.Any(p => p.Manifest.Id == plan.PluginId))
            throw new InvalidOperationException("plugin_selection_duplicate");

        FirstSelection = current.SettingsBytes is null;
        ProjectBytes = FirstSelection ? Insert(current.ProjectBytes, true,
            ",\"pluginSettings\":\"Settings/Plugins.json\""u8.ToArray()) : current.ProjectBytes;
        byte[] item = JsonSerializer.SerializeToUtf8Bytes(new {
            id = plan.PluginId, manifest = installation.RelativeManifest, version = plan.Version, enabled = false
        });
        SettingsBytes = Insert(current.SettingsBytes ?? "{\"schemaVersion\":2,\"plugins\":[]}"u8.ToArray(), false, item);
        ProjectSha256 = Convert.ToHexString(SHA256.HashData(ProjectBytes));
        SettingsSha256 = Convert.ToHexString(SHA256.HashData(SettingsBytes));
        var candidate = new PluginProjectSnapshot(path, scan: true, selection: (ProjectBytes, SettingsBytes));
        if (!candidate.Saved.IsConsistent || candidate.Saved.ProjectId != current.Saved.ProjectId ||
            candidate.Saved.Saved.Length != current.Saved.Saved.Length + 1 || candidate.Saved.Enabled(plan.PluginId))
            throw new InvalidOperationException("plugin_selection_unverified");
        ProposedRevision = candidate.Revision;
        Profiles = [.. candidate.Saved.Profiles.Select(p => p.ProfileId)];
        Fingerprint = WorkflowEvidenceRules.Digest(new {
            recipe = "ncma.project.select.v1", Id, SourceRevision, ProposedRevision, TargetStamp,
            installation.ReceiptSha256, installation.ReceiptIdentity, ProjectSha256, SettingsSha256, FirstSelection
        });
    }

    // Preserve every byte of the original, including escaped keys, whitespace
    // and ordering. The strict readers validate both sides of this edit.
    private static byte[] Insert(byte[] original, bool project, byte[] addition)
    {
        var reader = new Utf8JsonReader(original);
        bool list = false, comma = false;
        while (reader.Read())
        {
            if (!project && reader.CurrentDepth == 1 && reader.TokenType == JsonTokenType.PropertyName &&
                reader.ValueTextEquals("plugins"u8))
            {
                if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray) break;
                list = true;
                continue;
            }
            if (list && reader.CurrentDepth == 2) comma = true;
            if (project ? reader.CurrentDepth != 0 || reader.TokenType != JsonTokenType.EndObject :
                !list || reader.CurrentDepth != 1 || reader.TokenType != JsonTokenType.EndArray) continue;
            int offset = checked((int)reader.TokenStartIndex);
            var result = new byte[checked(original.Length + addition.Length + (comma ? 1 : 0))];
            original.AsSpan(0, offset).CopyTo(result);
            int dest = offset;
            if (comma) result[dest++] = (byte)',';
            addition.CopyTo(result, dest);
            original.AsSpan(offset).CopyTo(result.AsSpan(dest + addition.Length));
            return result;
        }
        throw new InvalidOperationException("plugin_selection_shape");
    }
}

public sealed record PluginSelectionReceipt(Guid Id, Guid ProjectId, string PluginId, string RelativeManifest,
    string Before, string After, string PlanSha256, string InstallationSha256, string BackupFile);
