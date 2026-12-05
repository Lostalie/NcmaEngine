using Ncma.Rendering;

// Approved 2026-11-27: image correctness, not asynchronous throughput measurement.
// Only four original image cases call this. Native wait_idle retains its 2-second
// deadline and propagates failures. No draw/retry/tick or production-path change.
internal static class PreviewImageTestV2
{
    internal static void WaitBeforeFrame(RendererSession renderer, string scenario, int iteration)
    {
        if (iteration == 0)
            Console.WriteLine("M87-IMAGE-CORRECTNESS-V2 " + scenario + " wait=existing_wait_idle bound_seconds=2 retry=false");
        renderer.WaitIdle();
    }
}
