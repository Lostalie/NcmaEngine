using System.Reflection;
using System.Text.Json;
using Ncma.Editor.Services;
using Ncma.Rendering;
using Ncma.Rendering.Scene;

// Test-only observation after the original condition is already false. No extra
// draw, Present, wait, retry, animation advance, private mutation or recovery.
internal static class PreviewFailureDiagnostics
{
    internal static bool Observe(bool condition, string scenario, int iteration, ulong frame,
        EditorAnimationGraphPreview preview, RendererSession renderer, bool? presenterSubmitted = null)
    {
        if (condition) return true;
        try {
            var field = typeof(EditorAnimationGraphPreview).GetField("_scene", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingFieldException(nameof(EditorAnimationGraphPreview), "_scene");
            var scene = (SceneRenderSession?)field.GetValue(preview); // read-only test observation
            var graph = preview.GraphDebug;
            var skin = renderer.SkinStats;
            var stats = renderer.Stats;
            Console.Error.WriteLine("M87-PREVIEW-FAILURE " + JsonSerializer.Serialize(new {
                scenario, iteration, requestedFrame = frame, presenterSubmitted,
                prepared = preview.Prepared, worldId = preview.WorldId, worldTick = preview.Tick,
                graphSnapshotValid = graph?.SnapshotValid, graphTick = graph?.Frame.Context.Tick,
                graphOutcome = graph?.Outcome.ToString(),
                scenePresent = scene is not null, extractedView = scene?.View is not null,
                cameraPresent = scene?.View?.Camera is not null,
                geometry = scene?.View?.Geometry.Count, shadowCasters = scene?.View?.ShadowCasters.Count,
                sceneCosts = scene?.Costs, skinBackpressureFrames = scene?.SkinBackpressureFrames,
                diagnosticCount = scene?.Diagnostics.Count,
                diagnostics = scene?.Diagnostics.Take(16).Select(d => new { d.Code, d.ObjectId, d.AssetId }).ToArray(),
                rendererFrame = renderer.ReadFrameState(),
                skin = new { skin.Generation, skin.Meshes, skin.Batches, skin.Captures, skin.Vertices },
                renderer = new { stats.SubmittedFrames, stats.Presents, stats.ValidationErrors, stats.ValidationWarnings },
                observationOnly = true, retryPerformed = false
            }));
        }
        catch (Exception error) when (error is not OutOfMemoryException) {
            // The original caller still fails its original assertion. A diagnostic
            // failure is visible and never turns that failure into a passing case.
            Console.Error.WriteLine("M87-PREVIEW-DIAGNOSTIC-ERROR " + error.GetType().Name);
        }
        return false;
    }
}
