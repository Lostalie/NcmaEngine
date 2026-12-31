using Android.Graphics;
using Android.Views;
using Ncma.Mobile;

namespace Ncma.AndroidHost;

internal sealed partial class GameView : View, Choreographer.IFrameCallback
{
    internal readonly MobileGame Game;
    private readonly Paint paint=new(PaintFlags.AntiAlias);
    private readonly Typeface font;
    private MobileViewport viewport;
    private readonly Choreographer clock=Choreographer.Instance!;
    private readonly int[] position=new int[2];
    private bool queued;
    private long drawnRevision=-1, draws, frames;
    private bool foreground, attached, closed;
    private long last;
    private string? shown;
    private string? saved;
    private bool completed;
    private bool firstTouch=true, firstPlay=true;

    internal GameView(MainActivity context, MobileGame game) : base(context)
    {
        Game=game;
        font=Typeface.CreateFromAsset(context.Assets,"ui.ttf")!;
        paint.SetTypeface(font);
#if NCMA_MOBILE_SCENE
        SetBackgroundColor(Color.Transparent);
#else
        SetBackgroundColor(Color.Rgb(6,15,24));
#endif
        Game.Visibility(false);
        Game.Surface(false);
        FocusableInTouchMode=true;
    }
    internal void SetForegroundState(bool value)
    {
        if (closed || foreground==value) return;
        foreground=value;
        Game.Visibility(value);
        StopClock();
        MainActivity.Log($"foreground={value} tick={Game.Tick} page={Game.Page}");
        if(value) Invalidate();
    }
    protected override void OnAttachedToWindow()
    {
        base.OnAttachedToWindow();
        attached=true;
#if !NCMA_MOBILE_SCENE
        if (!closed) Game.Surface(true);
#endif
        RequestApplyInsets();
        last=0;
    }
    protected override void OnDetachedFromWindow()
    {
        attached=false;
        StopClock();
        if(!closed) Game.Surface(false);
        base.OnDetachedFromWindow();
    }
    protected override void OnSizeChanged(int w,int h,int oldw,int oldh)
    {
        base.OnSizeChanged(w,h,oldw,oldh);
        FitSurface(w,h);
    }
    public override WindowInsets? OnApplyWindowInsets(WindowInsets? insets)
    {
        var result=base.OnApplyWindowInsets(insets);
        FitSurface(Width,Height);
        return result;
    }
    private void FitSurface(int w,int h)
    {
        if (closed) return;
        if(w<=0 || h<=0)
        {
            viewport=default;
            StopClock();
            Game.CancelAll();
            return;
        }
        // Root insets are in window coordinates. Subtract the space the decor already excluded.
        int left=0,top=0,right=0,bottom=0;
        if(RootWindowInsets is { } insets)
        {
            if(OperatingSystem.IsAndroidVersionAtLeast(30))
            {
                using var safe=insets.GetInsets(WindowInsets.Type.SystemBars() | WindowInsets.Type.DisplayCutout());
                left=safe.Left; top=safe.Top; right=safe.Right; bottom=safe.Bottom;
            }
            else if(OperatingSystem.IsAndroidVersionAtLeast(28) && insets.DisplayCutout is { } cutout)
            {
                left=cutout.SafeInsetLeft; top=cutout.SafeInsetTop;
                right=cutout.SafeInsetRight; bottom=cutout.SafeInsetBottom;
            }
        }
        GetLocationInWindow(position);
        var root=RootView!;
        var next=MobileViewport.Fit(w,h,Game.Width,Game.Height,
            Math.Max(0,left-position[0]),Math.Max(0,top-position[1]),
            Math.Max(0,right-Math.Max(0,root.Width-position[0]-w)),
            Math.Max(0,bottom-Math.Max(0,root.Height-position[1]-h)));
        if (next==viewport) return;
        Game.CancelAll();
        viewport=next;
        StopClock();
        MainActivity.Log($"surface={w}x{h} logical={Game.Width}x{Game.Height} viewport={viewport}");
        Invalidate();
    }
    public override bool OnTouchEvent(MotionEvent? e)
    {
        if(e==null || !attached || !foreground || closed || viewport.Scale<=0) return false;
        if (firstTouch && e.ActionMasked==MotionEventActions.Down)
        {
            firstTouch=false;
            MainActivity.MarkLaunch("input");
        }
        int i=e.ActionIndex;
        if(e.ActionMasked==MotionEventActions.Cancel) Game.CancelAll();
        else if(e.ActionMasked==MotionEventActions.Move)
        {
            for(int pointer=0;pointer<e.PointerCount;++pointer)
            {
                var point=viewport.ToLogical(e.GetX(pointer),e.GetY(pointer));
                Game.Move(e.GetPointerId(pointer),point.X,point.Y);
            }
        }
        else if(i<e.PointerCount)
        {
            var (x,y)=viewport.ToLogical(e.GetX(i),e.GetY(i));
            int id=e.GetPointerId(i);
            switch(e.ActionMasked)
            {
                case MotionEventActions.Down:
                case MotionEventActions.PointerDown: Game.Down(id,x,y); break;
                case MotionEventActions.Up:
                case MotionEventActions.PointerUp: Game.Up(id,x,y); break;
            }
#if NCMA_MOBILE_SCENE
            if (e.ActionMasked==MotionEventActions.PointerDown && Game.SteeringAndLooking)
                MainActivity.Log("touch=stick+camera");
#endif
        }
        if (Game.Paused) StopClock();
        if (Game.Revision!=drawnRevision) Invalidate();
        return true;
    }
    private bool CanTick => attached && foreground && !closed && viewport.Scale>0 && !Game.Paused;
    private void Schedule()
    {
        if (queued || !CanTick) return;
        queued=true;
        clock.PostFrameCallback(this);
    }
    private void StopClock()
    {
        if (queued) clock.RemoveFrameCallback(this);
        queued=false;
        last=0;
    }
    // Keep fixed-step simulation independent from drawing. Android retains the last display list.
    public void DoFrame(long frameTimeNanos)
    {
        queued=false;
        if (!CanTick) { last=0; return; }
        Game.Frame(last==0 ? 0 : (frameTimeNanos-last)*1e-9);
#if NCMA_MOBILE_SCENE
        PublishScene(false);
#endif
        last=Game.Paused ? 0 : frameTimeNanos;
        if (drawnRevision!=Game.Revision) Invalidate();
        if (++frames%600==0) MainActivity.Log($"frames={frames} draws={draws} tick={Game.Tick}");
        Schedule();
    }
    protected override void OnDraw(Canvas canvas)
    {
        if(!attached || !foreground || closed || viewport.Scale==0) return;
        draws++;
        if (draws==1) MainActivity.MarkLaunch("hud");
#if NCMA_MOBILE_SCENE
        if (Game.Paused || shown!=Game.Page || last==0) PublishScene(true);
#endif
        if (shown!=Game.Page || saved!=Game.SavedCheckpoint || completed!=Game.Completed)
        {
            shown=Game.Page;
            saved=Game.SavedCheckpoint;
            completed=Game.Completed;
            MainActivity.Log($"draw={shown} level={Game.Level} canvas={canvas.IsHardwareAccelerated} tick={Game.Tick} checkpoint={saved ?? "-"} completed={completed} version={GameLink.Version}");
        }
        int checkpoint=canvas.Save();
        canvas.Translate(viewport.X,viewport.Y);
        canvas.Scale(viewport.Scale,viewport.Scale);
        canvas.ClipRect(0,0,Game.Width,Game.Height);
        foreach(var item in Game.Items)
            if(Game.Visible(item)) DrawItem(canvas,item);
#if NCMA_MOBILE_SCENE
        if (Game.Page=="menu.play") DrawControls(canvas);
#endif
        canvas.RestoreToCount(checkpoint);
        if (firstPlay && Game.Page=="menu.play")
        {
            firstPlay=false;
            MainActivity.MarkLaunch("play");
        }
        drawnRevision=Game.Revision;
        if (Game.Paused) StopClock();
        else Schedule();
    }
    private void DrawItem(Canvas canvas, MobileItem item)
    {
        float x=item.X,y=item.Y,w=item.Width,h=item.Height,r=item.Radius;
        bool enabled=Game.Available(item);
        paint.Color=new Color(unchecked((int)item.Fill));
        if (!enabled) paint.Alpha=108;
        else if(Game.Pressed(item)) paint.Alpha=174;
        if(item.Fill>>24!=0) canvas.DrawRoundRect(x,y,x+w,y+h,r,r,paint);
        paint.Color=new Color(unchecked((int)item.Foreground));
        if(!enabled) paint.Alpha=110;
        if(item.Kind=="Slider")
        {
            float stop=x+w*Game.Value(item);
            canvas.DrawRoundRect(x,y,stop,y+h,r,r,paint);
            canvas.DrawCircle(stop,y+h*.5f,10,paint);
        }
        var label=Game.Label(item);
        if(label.Length==0) return;
        paint.TextSize=item.Size;
        float maxWidth=w-item.Left-3;
        float measured=paint.MeasureText(label);
        if (measured>maxWidth && maxWidth>0) paint.TextSize*=maxWidth/measured;
        float baseline=item.Kind=="Text" ? y-paint.Ascent() : y+(h-paint.Descent()-paint.Ascent())/2;
        canvas.DrawText(label,x+item.Left,baseline,paint);
    }
    internal void Close()
    {
        if(closed) return;
        closed=true;
        StopClock();
        Game.Dispose();
        paint.Dispose();
        font.Dispose();
    }
}
