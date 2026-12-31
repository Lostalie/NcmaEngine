using Android.Content;
using Android.Runtime;
using Android.Views;
using System.Runtime.InteropServices;

namespace Ncma.AndroidHost;

// The Android host owns the native window reference. The renderer borrows it on one
// worker only, from creation until Dispose. Game data stays outside the surface lifetime.
internal interface IWindowRenderer : IDisposable
{
    void Render(long activeNanos);
}

internal sealed class VulkanSurfaceView : SurfaceView, ISurfaceHolderCallback, Choreographer.IFrameCallback
{
    [DllImport("android")]
    private static extern nint ANativeWindow_fromSurface(nint env, nint surface);
    [DllImport("android")]
    private static extern void ANativeWindow_release(nint window);

    private sealed class Session
    {
        internal readonly AutoResetEvent Ready = new(false);
        internal volatile bool Stopping;
        internal long ActiveNanos;
        internal Thread Worker = null!;
    }

    private readonly Func<nint, IWindowRenderer> create;
    private readonly Action<string> failed;
    internal event Action<bool>? AvailabilityChanged;
    private readonly Choreographer clock = Choreographer.Instance!;
    private Session? session;
    private bool resumed, valid, closed;
    private long previous, activeNanos;

    internal VulkanSurfaceView(Context context, Func<nint, IWindowRenderer> create, Action<string> failed)
        : base(context)
    {
        this.create = create;
        this.failed = failed;
        Holder!.AddCallback(this);
    }

    public void SurfaceCreated(ISurfaceHolder holder)
    {
        // Wait for the first nonempty SurfaceChanged before binding a swapchain.
        valid = false;
        Stop();
    }

    public void SurfaceChanged(ISurfaceHolder holder, global::Android.Graphics.Format format, int width, int height)
    {
        valid = width > 0 && height > 0;
        // A resize may keep the same Surface object with different buffers.
        Stop();
        Start();
    }

    public void SurfaceDestroyed(ISurfaceHolder holder)
    {
        valid = false;
        Stop();
    }

    internal void SetResumed(bool value)
    {
        resumed = value;
        if (value) Start();
        else Stop();
    }

    private void Start()
    {
        if (!valid || !resumed || closed || session != null || Holder?.Surface is not { IsValid: true } surface)
            return;
        var current = new Session();
        nint window = ANativeWindow_fromSurface(JNIEnv.Handle, surface.Handle);
        GC.KeepAlive(surface);
        if (window == 0)
        {
            current.Ready.Dispose();
            failed("ANativeWindow_fromSurface");
            return;
        }
        try
        {
            current.Worker = new Thread(() => Run(current, window)) { IsBackground = true, Name = "Ncma Vulkan" };
            current.Worker.Start();
        }
        catch
        {
            ANativeWindow_release(window);
            current.Ready.Dispose();
            throw;
        }
        session = current;
        previous = 0;
        clock.PostFrameCallback(this);
    }

    public void DoFrame(long frameTimeNanos)
    {
        if (session is not { } current) return;
        if (previous != 0) activeNanos += Math.Clamp(frameTimeNanos - previous, 0, 100_000_000);
        previous = frameTimeNanos;
        Interlocked.Exchange(ref current.ActiveNanos, activeNanos);
        // Coalesce callbacks when the GPU is behind. No unbounded queue or catch-up burst.
        current.Ready.Set();
        clock.PostFrameCallback(this);
    }

    private void Run(Session current, nint window)
    {
        try
        {
            using var renderer = create(window);
            Post(() => { if (current==session && !current.Stopping) AvailabilityChanged?.Invoke(true); });
            while (!current.Stopping)
            {
                current.Ready.WaitOne();
                if (current.Stopping) break;
                renderer.Render(Interlocked.Read(ref current.ActiveNanos));
            }
        }
        catch (Exception ex)
        {
            string reason = ex.Message;
            Post(() =>
            {
                if (session != current) return;
                Stop();
                failed(reason);
            });
        }
        finally { ANativeWindow_release(window); }
    }

    private void Stop()
    {
        if (session is not { } current) return;
        session = null;
        AvailabilityChanged?.Invoke(false);
        clock.RemoveFrameCallback(this);
        current.Stopping = true;
        current.Ready.Set();
        // SurfaceDestroyed must return only after all access to the old surface has ended.
        current.Worker.Join();
        current.Ready.Dispose();
    }

    internal void Close()
    {
        if (closed) return;
        closed = true;
        Holder?.RemoveCallback(this);
        Stop();
    }
}
