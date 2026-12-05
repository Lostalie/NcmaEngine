using System.Text.Json;

internal enum RenderingPartitionKind { Main, SceneUiHosts, Publication, Joint, ShadowJoint, Recovery, RecoveryOff, RecoveryLow, RecoveryMedium, RelocatedInteraction }

// Test-only explicit scopes. Null retains the original process and assertion bodies.
internal sealed class RenderingApphostPartition
{
    private readonly HashSet<string> _expected, _deferred = new(StringComparer.Ordinal);
    private readonly TextWriter _output;
    internal RenderingApphostPartition(RenderingPartitionKind kind, TextWriter? output = null)
    { Kind = kind; _expected = new(Expected(kind), StringComparer.Ordinal); _output = output ?? Console.Out; }
    internal RenderingPartitionKind Kind { get; }
    internal static string[] Expected(RenderingPartitionKind kind)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (kind == RenderingPartitionKind.Main) return ["host.Ncma.Editor.App", "host.Ncma.Player.App", "montage.player.headless", "montage.player.dx11",
            ..new[] { "editor-static-apphost", "player-static-apphost", "null-apphost", "ascii-editor-apphost", "ascii-player-apphost",
                "binary-editor-apphost", "binary-player-apphost", "bad-default-apphost", "bad-shader-apphost", "bad-ncp-apphost",
                "bad-identity-1", "bad-identity-2", "bad-identity-3", "healthy-after-negative" }.Select(id => "environment." + id)];
        if (kind == RenderingPartitionKind.SceneUiHosts) return ["ui-host.player", "ui-host.null", "ui-host.editor"];
        if (kind == RenderingPartitionKind.Publication) return ["products.publication.editor", "products.publication.player", "products.publication.null"];
        if (kind == RenderingPartitionKind.RelocatedInteraction) return ["interaction.editor", "interaction.player", "interaction.null"];
        string[] variants = kind is RenderingPartitionKind.Joint or RenderingPartitionKind.ShadowJoint ? ["editor", "player", "null"] : ["editor", "player", "nullPhysics", "null"];
        return new[] { "ascii", "binary" }.SelectMany(fixture => variants.Select(variant => "products." + fixture + "." + variant)).ToArray();
    }
    private void Defer(string id)
    {
        if (!_expected.Contains(id)) throw new ArgumentException("render_partition_unknown:" + id);
        if (!_deferred.Add(id)) throw new InvalidOperationException("render_partition_duplicate:" + id);
        _output.WriteLine("DEFERRED(user) Rendering apphost boundary / " + id);
    }
    internal static bool Actual(RenderingApphostPartition? partition, string id, Action original)
    {
        ArgumentNullException.ThrowIfNull(original);
        if (partition is null) { original(); return true; }
        partition.Defer(id); return false;
    }
    internal (string Id, string Status)[] Snapshot() => _expected.Order(StringComparer.Ordinal)
        .Select(id => (id, _deferred.Contains(id) ? "deferred(user)" : "not-reached")).ToArray();
    internal void RequireComplete()
    {
        if (_deferred.Count != _expected.Count) throw new InvalidOperationException("render_partition_incomplete:" +
            string.Join(',', Snapshot().Where(row => row.Status == "not-reached").Select(row => row.Id)));
    }
    // The child still performs the original isolated-assembly probe. Only its nested
    // apphost launch is deferred; a missing/foreign receipt is never treated as success.
    internal void AcceptChild(string kind, JsonElement result)
    {
        string id = "ui-host." + kind;
        if (Kind != RenderingPartitionKind.SceneUiHosts || !_expected.Contains(id) ||
            result.GetProperty("apphostBoundary").GetString() != id || result.GetProperty("apphostStatus").GetString() != "deferred(user)" ||
            !result.GetProperty("relocated").GetBoolean() || result.GetProperty("checks").GetInt32() <= 0)
            throw new InvalidOperationException("render_partition_child_receipt");
        Defer(id);
    }
    internal static bool ChildDeferral(JsonElement request)
    {
        if (!request.TryGetProperty("apphostPartition", out var selection) || selection.ValueKind == JsonValueKind.Null) return false;
        if (selection.ValueKind != JsonValueKind.String || selection.GetString() != "m87-scene-ui-hosts.v1" ||
            !request.GetProperty("relocated").GetBoolean() || request.GetProperty("probe").GetString() != "scene-ui" ||
            request.GetProperty("kind").GetString() is not ("editor" or "player" or "null"))
            throw new ArgumentException("render_partition_child_request");
        return true;
    }
}
