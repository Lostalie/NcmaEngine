using System.Collections.Immutable;

namespace Ncma.Export;

public sealed record RestartLibrary(string PluginId, string BuildUnit, string File, Guid Mvid, string Sha256);

// The editor and runtime meet at a single-use handoff, not through project JSON.
// A prepared graph cannot start after the editor cancels or changes the review.
public sealed class PluginRestartRequest
{
    internal PluginAnalysis Analysis { get; }
    public string ProfileId { get; }
    public Guid Id { get; }
    public Guid ProjectId => Analysis.Project.ProjectId;
    public string Revision { get; }
    public string PlanSha256 { get; }
    public ImmutableArray<RestartLibrary> Libraries { get; }
    private Func<IDisposable>? guard;

    internal PluginRestartRequest(Guid id, PluginAnalysis analysis, string profileId, string revision,
        string digest, ImmutableArray<RestartLibrary> libraries, Func<IDisposable> guard)
    {
        Id = id;
        Analysis = analysis;
        ProfileId = profileId;
        Revision = revision;
        PlanSha256 = digest;
        Libraries = libraries;
        this.guard = guard;
    }

    internal void Revoke() => Interlocked.Exchange(ref guard, null);
    internal IDisposable Begin() => (Interlocked.Exchange(ref guard, null) ??
        throw new InvalidOperationException("plugin_restart_consumed"))();
}

public sealed record PluginActivationRow(string Id, bool Active, bool TypesRegistered);

// Created only by a live runtime owner. The receipt remains historical when
// closed, but a stopped session can no longer be presented as a live one.
public sealed class PluginActivationEvidence
{
    public PluginRestartRequest Request { get; }
    public Guid SessionId { get; }
    public ImmutableArray<PluginActivationRow> Rows { get; }
    private readonly Func<bool> running;
    public bool IsRunning => running();

    internal PluginActivationEvidence(PluginRestartRequest request, Guid sessionId,
        ImmutableArray<PluginActivationRow> rows, Func<bool> running)
        => (Request, SessionId, Rows, this.running) = (request, sessionId, rows, running);
}
