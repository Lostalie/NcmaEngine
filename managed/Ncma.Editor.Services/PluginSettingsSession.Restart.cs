using System.Collections.Immutable;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed class PluginRestartReview
{
    public const int LifetimeSeconds = 60;
    public Guid Id { get; }
    public string ProfileId { get; }
    public ImmutableArray<string> StartupOrder { get; }
    public ImmutableArray<RestartLibrary> Libraries { get; }
    public string Fingerprint { get; }
    internal long Created { get; }

    internal PluginRestartReview(Guid id, long created, string revision, PluginResolution plan,
        ImmutableArray<RestartLibrary> libraries, string[] installations)
    {
        Id = id;
        Created = created;
        ProfileId = plan.Profile.ProfileId;
        Libraries = libraries;
        StartupOrder = [.. plan.StartupOrder.Select(p => p.Manifest.Id)];
        Fingerprint = WorkflowEvidenceRules.Digest(new { recipe = "ncma.plugins.restart.v1", Id, ProfileId,
            revision, plan.Profile.ProjectId, StartupOrder, Libraries, installations });
    }
}

public sealed partial class PluginSettingsSession
{
    public PluginRestartReview? RestartReview { get; private set; }
    private PluginRestartRequest? restartRequest;
    private PluginActivationEvidence? activation;
    public bool RestartExpired => RestartReview is { } p && RestartTimedOut(p);

    private bool RestartTimedOut(PluginRestartReview p)
    {
        var elapsed = clock.GetElapsedTime(p.Created);
        return elapsed < TimeSpan.Zero || elapsed >= TimeSpan.FromSeconds(PluginRestartReview.LifetimeSeconds);
    }

    public void CancelRestart()
    {
        VerifyOwner();
        RestartReview = null;
        restartRequest?.Revoke();
        restartRequest = null;
    }

    public PluginRestartReview ReviewRestart(string profileId)
    {
        Verify();
        if (Stale || Draft.RestartRequired || Compiling || review is not null || LocalReview is not null ||
            ReviewedSource is not null || RestartReview is not null || !Saved.IsConsistent)
            throw new InvalidOperationException("plugin_restart_blocked");
        CancelRestart();
        using var pins = new WorkflowPhysicalPins(1024);
        return RestartReview = InspectRestart(profileId, Guid.NewGuid(), clock.GetTimestamp(), pins);
    }

    private PluginRestartReview InspectRestart(string profileId, Guid id, long created, WorkflowPhysicalPins pins)
    {
        var current = RequireCurrent("plugin_restart_stale");
        var plan = current.Saved.Profiles.SingleOrDefault(p => p.ProfileId == profileId)?.After
            ?? throw new InvalidOperationException("plugin_restart_profile");
        var libraries = ImmutableArray.CreateBuilder<RestartLibrary>();
        var receipts = new List<string>();
        var units = new HashSet<string>(StringComparer.Ordinal);
        foreach (var choice in plan.StartupOrder)
        {
            var m = choice.Manifest;
            if (!m.File.StartsWith("Plugins/installed-", StringComparison.OrdinalIgnoreCase)) continue;
            if (!registered.TryGetValue(m.Id, out var installed) || installed.RelativeManifest != m.File)
                throw new InvalidOperationException("plugin_restart_receipt_required");
            var validation = installed.Plan.Validation;
            new PluginInstallationOutput(pins, path, null, validation, installed: true).Verify(installed);
            if (plan.Profile.Configuration.Value != validation.Plan.Compilation.Plan.Preparation.Plan.Configuration.ToString())
                throw new InvalidOperationException("plugin_restart_configuration");
            receipts.Add(installed.ReceiptSha256);
            foreach (var module in m.Modules.Where(m => m.Scope == ModuleScope.Runtime))
            {
                var row = validation.Modules.SingleOrDefault(v => v.Id == module.Id && v.Scope == ModuleScope.Runtime);
                if (row?.Mvid is not Guid mvid || !units.Add(module.BuildUnit))
                    throw new InvalidOperationException("plugin_restart_library");
                libraries.Add(new(m.Id, module.BuildUnit, row.File, mvid, row.Sha256));
            }
        }
        return new(id, created, Revision, plan, libraries.ToImmutable(), [.. receipts]);
    }

    public PluginRestartRequest ConfirmRestart(PluginRestartReview approved)
    {
        Verify();
        if (approved is null || !ReferenceEquals(RestartReview, approved))
            throw new InvalidOperationException("plugin_restart_not_current");
        RestartReview = null;
        using var pins = CheckRestart(approved);
        return restartRequest = new(approved.Id, snapshot.Analysis, approved.ProfileId, Revision,
            approved.Fingerprint, approved.Libraries, () => CheckRestart(approved));
    }

    // Used twice: on approval and immediately before Start. No frame-path calls.
    private WorkflowPhysicalPins CheckRestart(PluginRestartReview approved)
    {
        Verify();
        if (RestartTimedOut(approved)) throw new InvalidOperationException("plugin_restart_expired");
        var pins = new WorkflowPhysicalPins(1024);
        try
        {
            if (Stale || Draft.RestartRequired ||
                InspectRestart(approved.ProfileId, approved.Id, approved.Created, pins).Fingerprint != approved.Fingerprint)
                throw new InvalidOperationException("plugin_restart_stale");
            if (RestartTimedOut(approved)) throw new InvalidOperationException("plugin_restart_expired");
            return pins;
        }
        catch { pins.Dispose(); throw; }
    }

    public void ObserveActivation(PluginActivationEvidence evidence)
    {
        Verify();
        ArgumentNullException.ThrowIfNull(evidence);
        if (!ReferenceEquals(evidence.Request, restartRequest) || !evidence.IsRunning)
            throw new InvalidOperationException("plugin_activation_not_current");
        var request = evidence.Request;
        ObserveRuntime(new(request.ProjectId, request.Revision, request.ProfileId, evidence.SessionId,
            [.. evidence.Rows.Select(r => new PluginRuntimeRow(r.Id, r.Active, r.TypesRegistered))]));
        activation = evidence;
        restartRequest = null;
    }
}
