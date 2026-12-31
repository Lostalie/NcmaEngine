using Android.Graphics;
using Ncma.Mobile;
using System.Numerics;

namespace Ncma.AndroidHost;

internal sealed partial class GameView
{
    internal readonly SceneStream Stream = new();
    private long lastSceneLog;
    private ulong lastHit;
    private float? lastHealth;
    internal void OnSurfaceState(bool ready)
    {
        if(closed) return;
        Game.Surface(ready);
        StopClock();
        if (ready) Invalidate();
    }
    private void PublishScene(bool force)
    {
        Game.PublishScene(Stream,Width,Height);
        if (force || frames-lastSceneLog>=120 || Game.Hits!=lastHit || Game.Health!=lastHealth)
        {
            lastHit=Game.Hits;
            lastHealth=Game.Health;
            lastSceneLog=frames;
            MainActivity.Log($"scene={Game.Level} {Game.SceneStatus}");
        }
    }
    private void DrawControls(Canvas canvas)
    {
        paint.SetStyle(Paint.Style.Fill);
        var center=Game.StickCenter;
        float r=Game.StickRadius;
        paint.Color=Color.Argb(164,6,15,24);
        canvas.DrawCircle(center.X,center.Y,r,paint);
        paint.SetStyle(Paint.Style.Stroke);
        paint.StrokeWidth=2;
        paint.Color=Color.Argb(190,146,218,228);
        canvas.DrawCircle(center.X,center.Y,r-1,paint);
        paint.SetStyle(Paint.Style.Fill);
        for (int i=0;i<4;i++)
        {
            float a=i*MathF.PI/2;
            canvas.DrawCircle(center.X+MathF.Cos(a)*r*.84f,center.Y+MathF.Sin(a)*r*.84f,3,paint);
        }
        var thumb=center+Game.Stick*(r*.61f);
        paint.Color=Color.Argb(224,115,229,206);
        canvas.DrawCircle(thumb.X,thumb.Y,r*.36f,paint);
        Button(Game.DodgeCenter,Game.DodgeRadius,"闪避",Game.Dodging,false);
        Button(Game.AttackCenter,Game.AttackRadius,"攻击",Game.Attacking,true);

        void Button(Vector2 p,float radius,string text,bool pressed,bool primary)
        {
            paint.Color=pressed ? Color.Rgb(255,255,241) :
                primary ? Color.Argb(240,255,195,107) : Color.Argb(214,15,43,55);
            canvas.DrawCircle(p.X,p.Y,pressed ? radius*.91f : radius,paint);
            paint.Color=primary || pressed ? Color.Rgb(13,28,34) : Color.Rgb(201,253,242);
            paint.TextSize=radius*.48f;
            canvas.DrawText(text,p.X-paint.MeasureText(text)/2,p.Y-(paint.Ascent()+paint.Descent())/2,paint);
        }
    }
}
