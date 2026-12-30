using Ncma;

namespace Relay;

// Spawn resolves a current-build UUID before the physics world is created.
// The mission resets the target and short-lived effects on every activation.
public sealed class Session : Behaviour
{
    private IGameFlow Flow => Context.Services!.Flow!;
    private bool crossed, lost, clear;
    private int cooldown;
    private float previous = -1;
    private ulong hits;
    protected override void OnCreate()
    {
        if (Flow.LevelId != "yard") return;
        crossed = Flow.CheckpointId switch
        {
            null when Flow.Progress.IsEmpty => false,
            "amber" when Flow.Progress.Span is [1] && Flow.SpawnObject != null => true,
            _ => throw new InvalidDataException("unknown patrol state")
        };
        Flow.Hud("mission", crossed ? "薄荷灯旁有目标。靠近并攻击" : "沿蓝线前进，经过琥珀色路灯");
    }

    protected override void OnFixedUpdate(double seconds)
    {
        if (Flow.LevelId != "yard" || lost) return;
        var p = GameObject.LocalTransform.Position;
        bool interact = Flow.Bindings.Pressed(Context.Input,GameAction.Interact);
        for (int i = 0; i < Context.UiInput.Count; i++) interact |= Context.UiInput[i].Action == "relay.send";
        if (clear)
        {
            if (interact) Flow.Complete();
            return;
        }
        if ((!crossed && Math.Abs(p.X) < 1.7f && p.Z <= .25f) ||
            (interact && crossed && Flow.SavedCheckpoint == null))
        {
            crossed = Flow.SaveCheckpoint("amber",[1]);
            if (crossed)
            {
                Context.Services!.PlayCue("tap");
                Flow.Hud("mission","已到琥珀灯。向前攻击薄荷灯旁的目标");
            }
        }
        if (cooldown > 0) cooldown--;
        if ((Math.Abs(p.X) > 2 || p.Z < -4.5f || p.Z > 5) && cooldown == 0)
        {
            Flow.TakeDamage(50);
            cooldown = 24;
        }
    }

    protected override void OnUpdate(double seconds)
    {
        if (Flow.LevelId != "yard" || lost) return;
        float health = Flow.Health ?? throw new InvalidOperationException("missing controlled health");
        if (health != previous)
        {
            previous = health;
            Flow.Hud("health","生命    " + (int)health + " / 100");
            if (health <= 0)
            {
                lost = true;
                Flow.Fail("越过警戒线，守卫倒下");
                return;
            }
        }
        if (hits != Context.Services!.LandedHits)
        {
            hits = Context.Services.LandedHits;
            Flow.Hud("hits","命中    " + hits);
            Flow.Hud("mission","守卫成功！选择完成，返回标题");
            clear = true;
        }
    }
}
