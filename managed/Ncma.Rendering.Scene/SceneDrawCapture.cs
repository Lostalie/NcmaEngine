namespace Ncma.Rendering.Scene;

/// <summary>Source identities for submitted draw ranges. No native handles or retained leases.</summary>
public readonly record struct DrawBinding(Guid Object, Guid Mesh, ulong Revision, string Hash, Guid Set,
    uint Slot, Guid Material, ulong MaterialEntry, bool Skinned, bool Shadow);

public sealed record SubmittedScene(ulong Frame, SceneRenderCosts Cpu, AnimationSceneCosts? Animation,
    double? SkinSubmissionMilliseconds, DrawBinding[] Draws, int Omitted);

internal sealed class SceneDrawCapture
{
    internal const int Limit = 160;
    private readonly DrawBinding[] items = new DrawBinding[Limit];
    private int count, omitted;

    internal void Reset() => count = omitted = 0;
    internal void Record(in Ncma.Scene.Rendering.SceneDrawItem item, uint slot, GpuMaterial material, bool skin, bool shadow)
    {
        if (count == items.Length) { ++omitted; return; }
        items[count++] = new(item.ObjectId, item.Mesh.Id, item.Mesh.Generation, item.Mesh.ContentHash, item.MaterialSetId,
            slot, material.Source, material.CacheEntry, skin, shadow);
    }

    internal SubmittedScene Copy(ulong frame, SceneRenderCosts cpu, AnimationSceneCosts? animation, double? skin,
        SubmittedScene? previous)
    {
        var current = items.AsSpan(0, count);
        var bindings = previous is { Draws.Length: > 0 } && frame > 0 && previous.Frame == frame - 1 &&
            previous.Omitted == omitted && current.SequenceEqual(previous.Draws) ? previous.Draws : current.ToArray();
        return new(frame, cpu, animation, skin, bindings, omitted);
    }
}

public sealed partial class SceneRenderSession
{
    public const int MaxCapturedDraws = SceneDrawCapture.Limit;

    public void EnableDrawCapture()
    {
        Verify();
        _resources.DrawCapture ??= new();
    }

    public SubmittedScene? CopySubmittedScene(ulong frame) => CopySubmittedScene(frame, null);

    /// <summary>Optionally share a caller's unmodified previous draw array when all bindings
    /// still match. Treat the shared array as immutable. No renderer-owned array escapes.</summary>
    public SubmittedScene? CopySubmittedScene(ulong frame, SubmittedScene? previous)
    {
        Verify();
        if (SubmissionFrame != frame || SubmissionOutcome != SceneSubmissionOutcome.Submitted) return null;
        return _resources.DrawCapture?.Copy(frame, Costs, _animation?.Costs,
            _animation == null ? null : SkinAbiMilliseconds, previous);
    }
}
