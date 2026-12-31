using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Widget;
using Ncma.AndroidHost;
using System.Runtime.InteropServices;

namespace Ncma.WindowTest;

[Activity(Name="org.ncma.m15.window.WindowActivity", MainLauncher=true, Exported=true,
    ScreenOrientation=ScreenOrientation.SensorLandscape,
    ConfigurationChanges=ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden)]
public sealed class WindowActivity : Activity
{
    private readonly OrbitCamera camera = new();
    private VulkanSurfaceView? view;

    protected override void OnCreate(Bundle? state)
    {
        base.OnCreate(state);
        if (state != null) camera.Restore(state.GetFloat("yaw"),state.GetFloat("distance",14));
        view = new VulkanSurfaceView(this, window => new Renderer(window,camera), reason =>
        {
            Log.Error("NcmaWindow","FAIL " + reason);
            SetContentView(new TextView(this) { Text = "Vulkan 初始化或呈现失败\n" + reason, Gravity = GravityFlags.Center });
        });
        SetContentView(view);
    }

    protected override void OnSaveInstanceState(Bundle state)
    {
        state.PutFloat("yaw",camera.Yaw);
        state.PutFloat("distance",camera.Distance);
        base.OnSaveInstanceState(state);
    }

    public override bool OnTouchEvent(MotionEvent? e)
    {
        if (view == null || e == null || view.Width <= 0) return false;
        camera.Touch(e,view.Width);
        return true;
    }

    protected override void OnResume()
    {
        base.OnResume();
        view?.SetResumed(true);
    }

    protected override void OnPause()
    {
        camera.Cancel();
        view?.SetResumed(false);
        base.OnPause();
    }

    protected override void OnDestroy()
    {
        view?.Close();
        view = null;
        base.OnDestroy();
    }
}

internal sealed class OrbitCamera
{
    internal volatile float Yaw = -.38f;
    internal volatile float Distance = 14;
    private int pointer = -1;
    private float origin,angle,span,zoom;

    internal void Restore(float yaw,float distance)
    {
        Yaw = float.IsFinite(yaw) ? yaw % MathF.Tau : 0;
        Distance = float.IsFinite(distance) ? Math.Clamp(distance,12.5f,18f) : 14;
    }

    internal void Cancel() { pointer = -1; span = 0; }

    internal void Touch(MotionEvent e,int width)
    {
        float Separation() => MathF.Sqrt(MathF.Pow(e.GetX(0)-e.GetX(1),2)+MathF.Pow(e.GetY(0)-e.GetY(1),2));
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down:
                pointer = e.GetPointerId(0);
                origin = e.GetX();
                angle = Yaw;
                break;
            case MotionEventActions.PointerDown:
                Cancel();
                if (e.PointerCount == 2) { span = Separation(); zoom = Distance; }
                break;
            case MotionEventActions.Move:
                if (span > 1 && e.PointerCount == 2)
                    Distance = Math.Clamp(zoom*span/MathF.Max(1,Separation()),12.5f,18f);
                else if (pointer >= 0)
                {
                    int i=e.FindPointerIndex(pointer);
                    if (i>=0) Yaw = (angle+(e.GetX(i)-origin)/width*MathF.Tau) % MathF.Tau;
                }
                break;
            case MotionEventActions.PointerUp:
            case MotionEventActions.Up:
                Log.Info("NcmaWindow",FormattableString.Invariant($"CAMERA yaw={Yaw:F3} distance={Distance:F2}"));
                Cancel();
                break;
            case MotionEventActions.Cancel:
                Cancel();
                break;
        }
    }
}

internal sealed class Renderer : IWindowRenderer
{
    [DllImport("ncmawindow")]
    private static extern nint ncma_scene_create_v1(nint window,nint mesh,int count,nint pixels,int pixelCount);
    [DllImport("ncmawindow")]
    private static extern int ncma_scene_render_v1(nint scene,float yaw,float distance,float time);
    [DllImport("ncmawindow")]
    private static extern void ncma_scene_destroy_v1(nint scene);

    private static readonly Lazy<Vertex[]> Mesh = new(() => new Island().Create());
    private static readonly Lazy<int[]> Overlay = new(CreateHud);
    private readonly OrbitCamera camera;
    private nint scene;
    private int stale;

    internal Renderer(nint window,OrbitCamera camera)
    {
        this.camera = camera;
        if (Marshal.SizeOf<Vertex>() != 48) throw new InvalidOperationException("Mesh vertex ABI");
        var vertices = Mesh.Value;
        var hud = Overlay.Value;
        using var mesh = vertices.AsMemory().Pin();
        using var pixels = hud.AsMemory().Pin();
        scene = ncma_scene_create_v1(window,Marshal.UnsafeAddrOfPinnedArrayElement(vertices,0),vertices.Length,
            Marshal.UnsafeAddrOfPinnedArrayElement(hud,0),hud.Length);
        if (scene == 0) throw new InvalidOperationException("请查看 NcmaWindow 设备日志");
    }

    public void Render(long activeNanos)
    {
        int status = ncma_scene_render_v1(scene,camera.Yaw,camera.Distance,activeNanos/1_000_000_000f);
        if (status>0) stale=0;
        else if (status<0 || ++stale>=30) throw new InvalidOperationException("Vulkan present");
    }

    public void Dispose()
    {
        if (scene != 0) ncma_scene_destroy_v1(scene);
        scene = 0;
    }

    private static int[] CreateHud()
    {
        const int w=1280,h=720;
        using var bitmap=Bitmap.CreateBitmap(w,h,Bitmap.Config.Argb8888!)!;
        using var canvas=new Canvas(bitmap);
        using var paint=new Paint(PaintFlags.AntiAlias);
        var amber=Color.Rgb(255,207,117);
        var ivory=Color.Rgb(255,245,223);
        paint.Color=amber;
        canvas.DrawCircle(54,54,9,paint);
        paint.SetStyle(Paint.Style.Stroke!);
        paint.StrokeWidth=1.5f;
        canvas.DrawCircle(54,54,16,paint);
        paint.SetStyle(Paint.Style.Fill!);
        paint.SetTypeface(Typeface.DefaultBold);
        paint.LetterSpacing=.14f;
        paint.TextSize=17;
        paint.Color=ivory;
        canvas.DrawText("NCMA  /  M15",86,60,paint);
        paint.TextAlign=Paint.Align.Right!;
        canvas.DrawText("VULKAN    3D",1238,60,paint);
        paint.TextAlign=Paint.Align.Left!;
        paint.LetterSpacing=.05f;
        paint.TextSize=44;
        canvas.DrawText("落日灯塔",41,620,paint);
        paint.Color=amber;
        paint.TextSize=15;
        paint.LetterSpacing=.25f;
        canvas.DrawText("DUSK  BEACON",44,657,paint);
        paint.Color=ivory;
        paint.TextSize=20;
        paint.LetterSpacing=.05f;
        paint.TextAlign=Paint.Align.Right!;
        paint.SetTypeface(Typeface.Default);
        canvas.DrawText("拖动旋转    /    双指缩放",1238,656,paint);
        int[] rgba=new int[w*h];
        bitmap.GetPixels(rgba,0,w,0,0,w,h);
        for (int i=0;i<rgba.Length;i++)
        {
            int argb=rgba[i];
            rgba[i]=(argb & unchecked((int)0xff00ff00)) | ((argb>>16)&255) | ((argb&255)<<16);
        }
        return rgba;
    }
}
