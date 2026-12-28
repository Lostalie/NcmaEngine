using System.Text.Json;
using Ncma.Editor.Core;
using Ncma.Editor.Protocol;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed record WorkflowPluginSource(Guid ProjectId, string Revision, string Identity, Guid Selection);
public sealed record PluginSuggestion(WorkflowPluginSource Source, Guid Connection, Guid WorkflowId,
    string PlanHash, Guid RequestId, string Operation, string Target);

public sealed partial class PluginSettingsSession
{
    internal string WorkflowIdentity()
    {
        Verify();
        if (!CanReviewLocal || Compiling || !Saved.IsConsistent || Domains.IsEmpty ||
            ReviewedSource is not null || RestartReview is not null || SelectionReview is not null)
            throw new InvalidOperationException("plugin_workflow_busy");
        using var pins = new WorkflowPhysicalPins();
        return PinProject(pins);
    }
}

public sealed partial class EditorWorkflows
{
    public const string PluginCapability = "ncma.plugin";
    private const int PluginPage = 16;
    private sealed record Binding(PluginSettingsSession Session, PluginDraft Snapshot, WorkflowPluginSource Source);
    private Binding? _pluginBinding;
    private Plan? _pluginInvocation;
    private PluginSuggestion? _suggestion;

    // A project chosen in the manager need not be the current editing project.
    // Pin the actual selection, and invalidate ALL old visibility reviews before changing it.
    public void SelectPluginProject(PluginSettingsSession? session)
    {
        Idle();
        if (_pluginBinding is null && session is null) return;
        Binding? next = session is null ? null : new(session, session.Saved,
            new(session.Saved.ProjectId, session.Revision, session.WorkflowIdentity(), Guid.NewGuid()));
        Revoke();
        _pluginBinding = next;
    }

    public WorkflowPluginSource? PluginSource => _pluginBinding is { } b && !b.Session.Stale &&
        ReferenceEquals(b.Session.Saved, b.Snapshot) && ReferenceEquals(b.Session.Draft, b.Snapshot) &&
        b.Session.CanReviewLocal && b.Session.RestartReview is null && !b.Session.Compiling ? b.Source : null;

    private static void ValidatePluginInput(JsonElement input, bool last)
    {
        string op = Text(input, "op", 32);
        if (op == "plugin.list") { Closed(input, "op", "page"); Page(input); return; }
        if (op == "plugin.impact") { Closed(input, "op", "id", "page"); Text(input, "id", 128); Page(input); return; }
        if (!last) throw new EditRejectedException("plugin_request_must_be_last");
        switch (op)
        {
            case "plugin.disable.propose":
                Closed(input, "op", "id"); Text(input, "id", 128); break;
            case "plugin.create.propose":
                Closed(input, "op", "id");
                if (Text(input, "id", 128) != CombatPluginTemplate.Id) throw new EditRejectedException("plugin_template_unknown");
                break;
            case "build.request":
                Closed(input, "op", "profile"); Text(input, "profile", 128); break;
            default: throw new EditRejectedException("plugin_operation_invalid");
        }
    }

    private static int Page(JsonElement input) => input.GetProperty("page").ValueKind == JsonValueKind.Number
        ? Integer(input, "page", 0, 65535) : throw new EditRejectedException("plugin_page_invalid");

    private PluginSettingsSession CurrentProject(WorkflowPluginSource? expected)
    {
        if (_pluginBinding is not { } b || expected is null || expected != PluginSource)
            throw new EditRejectedException("plugin_source_stale");
        try
        {
            if (b.Session.WorkflowIdentity() == expected.Identity) return b.Session;
        }
        catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException or
            UnauthorizedAccessException or InvalidDataException or JsonException) { }
        _pluginBinding = null;
        _suggestion = null;
        throw new EditRejectedException("plugin_source_stale");
    }

    private sealed record PluginRow(string Kind, string Id, string Detail);
    private object InvokePlugin(JsonElement input)
    {
        Verify();
        var plan = _pluginInvocation;
        _pluginInvocation = null;
        if (plan?.Ticket is not { } ticket || ticket.Input.GetRawText() != input.GetRawText())
            throw new EditRejectedException("plugin_ticket_required");
        var saved = CurrentProject(plan.Plugins).Saved;
        string op = Text(input, "op", 32);
        bool proposal = op is not ("plugin.list" or "plugin.impact");
        if (proposal && PendingPluginSuggestion() is not null) throw new EditRejectedException("plugin_suggestion_pending");
        int page = proposal ? 0 : Page(input);
        var rows = Describe(saved, op, input).Skip(page * PluginPage).Take(PluginPage + 1).ToArray();
        if (page != 0 && rows.Length == 0) throw new EditRejectedException("plugin_page_invalid");
        return new { source = plan.Plugins, planHash = plan.Hash, op, page, more = rows.Length > PluginPage,
            reviewOnly = proposal, rows = rows.Take(PluginPage).ToArray() };
    }

    // Never include user paths, display names, text, raw diagnostics or arbitrary manifest fields.
    private static IEnumerable<PluginRow> Describe(PluginDraft saved, string op, JsonElement input)
    {
        if (op == "plugin.list")
        {
            foreach (var p in saved.Saved.OrderBy(p => p.Manifest.Id, StringComparer.Ordinal))
                yield return new("plugin", p.Manifest.Id, p.Enabled ? "enabled" : "disabled");
            foreach (var profile in saved.Profiles) yield return new("profile", profile.ProfileId, "available");
            yield break;
        }
        if (op == "build.request")
        {
            string profile = Text(input, "profile", 128);
            var preview = saved.Profiles.SingleOrDefault(p => p.ProfileId == profile);
            if (preview?.After is not { } plan) throw new EditRejectedException("plugin_profile_unknown");
            yield return new("request", profile, "preflight_only");
            foreach (var p in plan.StartupOrder) yield return new("include", p.Manifest.Id, profile);
            yield break;
        }
        string id = Text(input, "id", 128);
        var choice = saved.Saved.SingleOrDefault(p => p.Manifest.Id == id);
        if (op == "plugin.create.propose")
        {
            if (choice is not null) throw new EditRejectedException("plugin_already_selected");
            yield return new("template", CombatPluginTemplate.Id, "preview_only");
            yield break;
        }
        if (choice is null) throw new EditRejectedException("plugin_unknown");
        if (!choice.Enabled && op == "plugin.disable.propose") throw new EditRejectedException("plugin_not_enabled");
        var change = saved.Set(id, false);
        if (op == "plugin.disable.propose" && !change.IsConsistent) throw new EditRejectedException("plugin_disable_conflict");
        yield return new("disable", id, !choice.Enabled ? "already_disabled" : change.IsConsistent ? "allowed" : "blocked");
        var impact = saved.Inspect(id);
        foreach (var dependent in impact.AffectedPlugins) yield return new("affected", dependent, id);
        foreach (var group in impact.References.GroupBy(r => (r.PluginId, r.Kind, r.Strong)))
            yield return new("reference", group.Key.PluginId, $"{group.Key.Kind}:{(group.Key.Strong ? "strong" : "weak")}:{group.Count()}");
        var affected = impact.AffectedPlugins.Append(id).ToHashSet(StringComparer.Ordinal);
        foreach (var profile in change.Profiles)
        {
            if (profile.Problem is { } problem) yield return new("conflict", profile.ProfileId, problem.Code);
            foreach (var removed in profile.Removed) yield return new("remove", removed, profile.ProfileId);
            foreach (var added in profile.Added) yield return new("add", added, profile.ProfileId);
            if (profile.Before is not { } previous) continue;
            foreach (var edge in previous.Edges.Where(e => affected.Contains(e.Dependency)))
                yield return new("requires", edge.Consumer, edge.Dependency);
        }
    }

    private void RecordPluginSuggestion(Plan p, CapabilityRequest request)
    {
        var input = request.Input;
        string op = Text(input, "op", 32);
        if (op is "plugin.list" or "plugin.impact" || p.Status != "completed") return;
        _suggestion = new(p.Plugins!, p.Connection, p.Id, p.Hash, request.RequestId, op,
            Text(input, op == "build.request" ? "profile" : "id", 128));
    }

    public PluginSuggestion? PendingPluginSuggestion()
    {
        Verify();
        if (_suggestion is not { } request) return null;
        var p = Find(request.WorkflowId);
        if (p.Status == "completed" && p.Hash == request.PlanHash && p.Stamp == Stamp &&
            p.Plugins == PluginSource && p.Scope is not null && _visibility?.Fingerprint == p.Scope.Fingerprint &&
            Fresh(p.Started, p.Deadline) && Fresh(p.Approved, 60) && Fresh(_visibleAt, 60) && ScopeCurrent(p.Scope))
            return request;
        _suggestion = null;
        return null;
    }

    // Human-only handoff, not registered on the endpoint. A build request selects a profile,
    // never an output location, publication approval, restore or process.
    public void ReviewPluginSuggestion(PluginSuggestion expected, PluginSettingsSession session, bool accept)
    {
        Idle();
        if (expected is null || !ReferenceEquals(expected, PendingPluginSuggestion()) ||
            !ReferenceEquals(session, _pluginBinding?.Session)) throw new EditRejectedException("plugin_suggestion_stale");
        _suggestion = null;
        if (!accept) return;
        Visible(expected.Connection);
        CurrentProject(expected.Source);
        switch (expected.Operation)
        {
            case "plugin.create.propose": session.ReviewCombatTemplate(); break;
            case "plugin.disable.propose": session.Set(expected.Target, false); break;
            case "build.request": break;
            default: throw new EditRejectedException("plugin_operation_invalid");
        }
        _pluginBinding = null;
    }
}
