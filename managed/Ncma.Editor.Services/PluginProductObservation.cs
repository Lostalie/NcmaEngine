using System.Collections.Immutable;

namespace Ncma.Editor.Services;

public enum PluginCompilation { Unknown, NotCompiled, Precompiled, Compiled }
public sealed record PluginProductRow(string Id, PluginCompilation Compilation, bool? Packaged, string? Reason);
public sealed record PluginBuildReceipt(Guid ProjectId, string Revision, string ProfileId, Guid BuildId,
    ImmutableArray<PluginProductRow> Rows);
public sealed record PluginRuntimeRow(string Id, bool Active, bool TypesRegistered);
public sealed record PluginRuntimeObservation(Guid ProjectId, string Revision, string ProfileId, Guid SessionId,
    ImmutableArray<PluginRuntimeRow> Rows);

public sealed partial class PluginSettingsSession
{
    // Only already-verified receipts from a trusted host. No project-supplied JSON decoder,
    // no unverified paths. A build is not activation, and activation is not a package audit.
    public PluginBuildReceipt? Build { get; private set; }
    private PluginRuntimeObservation? runtime;
    public PluginRuntimeObservation? Runtime
    {
        get => activation is null || activation.IsRunning ? runtime : null;
        private set { activation = null; runtime = value; }
    }

    private void RequireSource(Guid project, string revision, string profile, Guid identity, int count)
    {
        Verify();
        if (Stale || project != Saved.ProjectId || identity == Guid.Empty || revision != Revision ||
            !Saved.IsConsistent || !Saved.Profiles.Any(p => p.ProfileId == profile && p.After is not null) ||
            count != Saved.Saved.Length)
            throw new InvalidOperationException("plugin_observation_stale");
        RequireCurrent("plugin_observation_stale");
    }

    public void ObserveBuild(PluginBuildReceipt receipt)
    {
        ArgumentNullException.ThrowIfNull(receipt);
        RequireSource(receipt.ProjectId, receipt.Revision, receipt.ProfileId, receipt.BuildId,
            receipt.Rows.IsDefault ? -1 : receipt.Rows.Length);
        AcceptBuildRows(receipt);
    }

    private void AcceptBuildRows(PluginBuildReceipt receipt)
    {
        if (receipt.Rows.IsDefault || receipt.Rows.Length != Saved.Saved.Length || receipt.BuildId == Guid.Empty)
            throw new ArgumentException("plugin_payload_invalid");
        var ids = Saved.Saved.Select(p => p.Manifest.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var item in receipt.Rows)
        {
            if (item is null || !ids.Remove(item.Id) || !Enum.IsDefined(item.Compilation) ||
                item.Reason is { Length: > 256 } || item.Reason?.Any(char.IsControl) == true ||
                item.Packaged is not null && string.IsNullOrWhiteSpace(item.Reason))
                throw new ArgumentException("plugin_payload_invalid");
        }
        Build = receipt;
    }

    internal void ObserveRuntime(PluginRuntimeObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);
        RequireSource(observation.ProjectId, observation.Revision, observation.ProfileId, observation.SessionId,
            observation.Rows.IsDefault ? -1 : observation.Rows.Length);
        var ids = Saved.Saved.Select(p => p.Manifest.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var item in observation.Rows)
            if (item is null || !ids.Remove(item.Id)) throw new ArgumentException("plugin_runtime_invalid");
        Runtime = observation;
        foreach (var item in observation.Rows)
            if (item.Active == Saved.Enabled(item.Id)) pending.Remove(item.Id);
    }
}
