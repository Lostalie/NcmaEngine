using Ncma;

namespace Relay;

// The game owns the order, the lit signals and the one-byte checkpoint payload.
public sealed class Session : Behaviour
{
    private int step;
    private bool failed;
    private IGameFlow Flow => Context.Services!.Flow!;

    protected override void OnCreate()
    {
        if (Flow.LevelId != "console") return;
        step = Flow.CheckpointId switch
        {
            null when Flow.Progress.IsEmpty => 0,
            "amber" when Flow.Progress.Span is [1] => 1,
            _ => throw new InvalidDataException("unknown signal state")
        };
        Show();
    }

    private void Show()
    {
        Flow.Hud("progress",step + "  /  3");
        Flow.Hud("mission",step switch
        {
            0 => "点亮琥珀色信号，开启航道",
            1 => "已点亮琥珀灯。下一步选薄荷绿",
            2 => "最后一步，点亮天蓝色信号",
            _ => "航道已接通。选择发送，返回标题"
        });
        Flow.Hud("amber-state",step >= 1 ? "已点亮" : "待命");
        Flow.Hud("mint-state",step >= 2 ? "已点亮" : "待命");
        Flow.Hud("blue-state",step >= 3 ? "已点亮" : "待命");
    }

    protected override void OnFixedUpdate(double seconds)
    {
        if (Flow.LevelId != "console" || failed) return;
        if (Flow.Bindings.Pressed(Context.Input,GameAction.Interact))
        {
            if (step == 3) Flow.Complete();
            else if (step == 1 && Flow.SavedCheckpoint == null) Flow.SaveCheckpoint("amber",[1]);
            return;
        }
        for (int i = 0; i < Context.UiInput.Count; i++)
        {
            string action = Context.UiInput[i].Action;
            if (action == "relay.send")
            {
                if (step == 3) Flow.Complete();
                else if (step == 1 && Flow.SavedCheckpoint == null) Flow.SaveCheckpoint("amber",[1]);
                return;
            }
            int lamp = action switch { "relay.amber" => 0, "relay.mint" => 1, "relay.blue" => 2, _ => -1 };
            if (lamp < 0 || step == 3) continue;
            if (lamp != step)
            {
                failed = true;
                Flow.Fail("顺序错误，信号中断");
                return;
            }
            step++;
            Context.Services!.PlayCue("tap");
            if (step == 1) Flow.SaveCheckpoint("amber",[1]);
            Show();
            return;
        }
    }
}
