using System.Numerics;

namespace Ncma.Mobile;

public sealed partial class MobileGame
{
    // All positions live in the same logical safe area as the authored HUD.
    internal Vector2 StickCenter => new(Width*.134f,Height*.572f);
    internal Vector2 AttackCenter => new(Width*.871f,Height*.564f);
    internal Vector2 DodgeCenter => new(Width*.749f,Height*.608f);
    internal float StickRadius => Height*.127f;
    internal float AttackRadius => Height*.099f;
    internal float DodgeRadius => Height*.074f;
    internal Vector2 Stick { get; private set; }
    internal bool Attacking => attackPointer>=0;
    internal bool Dodging => dodgePointer>=0;
    internal bool SteeringAndLooking => stickPointer>=0 && cameraPointer>=0;
    private int stickPointer=-1, cameraPointer=-1, attackPointer=-1, dodgePointer=-1;
    private bool attack, dodge;
    private float lastCameraX;
    private readonly ulong[] held=new ulong[InputState.WordCount], down=new ulong[InputState.WordCount],
        up=new ulong[InputState.WordCount], previousHeld=new ulong[InputState.WordCount];

    partial void ControlDown(int id,float x,float y)
    {
        if (id==stickPointer || id==cameraPointer || id==attackPointer || id==dodgePointer ||
            x<0 || x>=Width || y<0 || y>=Height || !float.IsFinite(x+y)) return;
        Vector2 p=new(x,y);
        if (stickPointer<0 && Vector2.Distance(p,StickCenter)<=StickRadius*1.14f)
        {
            stickPointer=id;
            ControlMove(id,x,y);
        }
        else if (attackPointer<0 && Vector2.Distance(p,AttackCenter)<=AttackRadius)
        {
            attackPointer=id;
            attack=true;
        }
        else if (dodgePointer<0 && Vector2.Distance(p,DodgeCenter)<=DodgeRadius)
        {
            dodgePointer=id;
            dodge=true;
        }
        else if (cameraPointer<0 && x>Width*.42f && y>=Height*.18f && y<Height*.73f)
        {
            cameraPointer=id;
            lastCameraX=x;
        }
        else return;
        Revision++;
    }

    partial void ControlMove(int id,float x,float y)
    {
        if (id<0 || !float.IsFinite(x+y)) return;
        if (id==stickPointer)
        {
            Vector2 move=(new Vector2(x,y)-StickCenter)/StickRadius;
            Stick=move.LengthSquared()>1 ? Vector2.Normalize(move) : move;
            Revision++;
        }
        else if (id==cameraPointer)
        {
            active.Yaw=MathF.IEEERemainder(active.Yaw+(x-lastCameraX)*4/Width,2*MathF.PI);
            lastCameraX=x;
        }
    }
    partial void ControlEnd(int id,bool cancel)
    {
        if (id<0) return;
        if (id==stickPointer) { stickPointer=-1; Stick=default; }
        else if (id==cameraPointer) cameraPointer=-1;
        else if (id==attackPointer) { attackPointer=-1; if (cancel) attack=false; }
        else if (id==dodgePointer) { dodgePointer=-1; if (cancel) dodge=false; }
        else return;
        Revision++;
    }
    partial void ResetControls()
    {
        Stick=default;
        stickPointer=cameraPointer=attackPointer=dodgePointer=-1;
        attack=dodge=false;
        Array.Clear(previousHeld);
    }
    partial void FocusControls()
    {
        // Play discards transient edges on the first focused frame.
        Array.Clear(held);
        active.Session.SubmitInput(new(active.Session.SessionId,++sequence,true,held,held,held));
    }
    partial void SubmitControls()
    {
        Array.Clear(held);
        void Hold(GameAction action)
        {
            int key=active.Bindings[action];
            held[key/64]|=1UL<<(key%64);
        }
        // The existing gameplay contract is digital. Map the stick to eight
        // directions in camera space and keep physics on the fixed-step path.
        if (Stick.LengthSquared()>.045f)
        {
            var move=Vector2.Transform(Vector2.Normalize(Stick),Matrix3x2.CreateRotation(-active.Yaw));
            if (move.X<-.383f) Hold(GameAction.Left);
            if (move.X>.383f) Hold(GameAction.Right);
            if (move.Y<-.383f) Hold(GameAction.Forward);
            if (move.Y>.383f) Hold(GameAction.Backward);
        }
        if (attack || Attacking) Hold(GameAction.Attack);
        if (dodge || Dodging) Hold(GameAction.Dodge);
        for (int i=0;i<held.Length;i++)
        {
            down[i]=held[i]&~previousHeld[i];
            up[i]=previousHeld[i]&~held[i];
            previousHeld[i]=held[i];
        }
        active.Session.SubmitInput(new(active.Session.SessionId,++sequence,true,held,down,up));
        attack=dodge=false;
    }
}
