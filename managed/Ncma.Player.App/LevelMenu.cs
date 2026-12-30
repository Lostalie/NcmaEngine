using Ncma.Application.Runtime;
using Ncma.Gameplay;
using Ncma.Platform;
using Ncma.Ui;
using Ncma.Ui.Rendering;

namespace Ncma.Player.App;

// A small trusted controller for declared widgets. No script callbacks or gameplay
// input stamps are needed for title, paused, or input-capture interactions.
internal sealed class LevelMenu : IDisposable
{
    private readonly LevelContext level;
    private readonly GameServices services;
    private readonly SceneUiActions routes;
    private readonly UiRuntime ui;
    private readonly WindowsGameIme ime = new();
    private readonly Dictionary<string,Guid> names = new(StringComparer.Ordinal);
    private readonly Dictionary<string,Guid> controls = new(StringComparer.Ordinal);
    private readonly Action<string,string> hud;
    private readonly UiAction[] gameplay = new UiAction[PlaySession.MaxUiActions];
    private readonly List<(Guid Id,GameAction Action)> keys = [];
    private GameFlowRun Run => level.Run;
    private GameOptions Options => Run.Settings.Value;
    private GameOptions? shown;
    private string question = "";
    private string? start;
    private bool settings, restore, activePause;
    private GameAction? assign;
    private int conflict;
    internal bool TogglePause { get; private set; }
    internal bool ToggleMute { get; private set; }
    internal bool InSettings => settings || question != "" || Capturing;
    internal bool Capturing => assign.HasValue && conflict == 0;
    internal bool Exclusive => level.IsTitle || activePause || settings || question != "" || Capturing;
    internal bool Editing => ui.Focus != Guid.Empty && ui.Element(ui.Focus).Kind == UiKind.TextInput;
    internal bool Composing => Editing && ui.Widget(ui.Focus).Composition.Length != 0;
    internal bool Changing { get; private set; }

    internal LevelMenu(GameServices services, LevelContext level, UiRuntime ui, SceneUiActions routes)
    {
        this.services = services;
        this.level = level;
        this.ui = ui;
        this.routes = routes;
        var definition = ui.CaptureDefinition();
        var catalog = Run.Content.Levels!;
        LevelUiRoutes.Validate(definition, catalog.Select(l => l.Id), catalog[Run.Content.Entry].Id);
        foreach (var element in definition.Elements)
        {
            names.TryAdd(element.Name,element.Id);
            controls.TryAdd(element.Action,element.Id);
            if (element.Action.StartsWith("flow.key.", StringComparison.Ordinal))
                keys.Add((element.Id,Enum.Parse<GameAction>(element.Action[9..])));
        }
        hud = (name,text) => { if (!name.StartsWith("menu.",StringComparison.Ordinal)) Label(name,text); };
        Refresh();
    }

    private void Label(string name, string text)
    {
        if (names.TryGetValue(name, out var id) && ui.Element(id) is { Kind: UiKind.Text, Font: var font } &&
            font != Guid.Empty) ui.SetText(id,text);
    }

    private void Group(string name, bool show)
    {
        if (names.TryGetValue(name,out var id)) ui.SetFlags(id,show,show);
    }

    private void Slider(string action, int value)
    {
        if (controls.TryGetValue(action, out var id)) ui.SetValue(id, value / 100f);
    }

    internal static string Code(int key) => key switch
    {
        256 => "Esc", 257 => "Enter", 32 => "空格",
        >= 385 => "鼠标 " + (key - 383),
        >= 290 and <= 301 => "F" + (key - 289),
        >= 320 and <= 329 => "小键盘 " + (key - 320),
        >= 330 and <= 336 => "小键盘 " + (key == 335 ? "Enter" : "./*-+ ="[key-330].ToString()),
        _ => ((char)key).ToString()
    };

    private static string ActionName(GameAction key) => key switch
    {
        GameAction.Left => "左移", GameAction.Right => "右移", GameAction.Backward => "后退",
        GameAction.Forward => "前进", GameAction.Jump => "跳跃", GameAction.Attack => "攻击",
        GameAction.Dodge => "闪避", GameAction.Interact => "交互", GameAction.Confirm => "确认",
        GameAction.Back => "返回", GameAction.Pause => "暂停", GameAction.Mute => "静音", _ => ""
    };

    internal void Refresh()
    {
        activePause = services.KeyPause || services.ScriptPause;
        bool normal = !settings && question == "" && !Capturing;
        Group("menu.title", normal && level.IsTitle);
        Group("menu.play", normal && !level.IsTitle && !activePause);
        Group("menu.pause", normal && !level.IsTitle && activePause);
        Group("menu.options", settings && question == "" && !Capturing);
        Group("menu.confirm", question != "");
        Group("menu.capture", Capturing);
        if (level.IsTitle && Run.Store.Blocked)
            foreach (var button in controls)
                if (button.Key.StartsWith("flow.new.",StringComparison.Ordinal)) ui.SetFlags(button.Value,true,false);
        if (controls.TryGetValue("flow.continue", out var resume)) ui.SetFlags(resume,true,level.CanContinue);
        if (controls.TryGetValue("flow.recover", out var recovery)) ui.SetFlags(recovery,level.CanRecover,level.CanRecover);
        if (controls.TryGetValue("flow.resume",out var resumePlay)) ui.SetFlags(resumePlay,level.Failure == null,level.Failure == null);
        Label("menu.state",level.Failure ?? "已暂停");
        Label("menu.question",question);
        Label("menu.notice",Run.Message);
        if (controls.TryGetValue("flow.name",out var name) && shown?.Name != Options.Name && ui.Focus != name)
            ui.SetText(name,Options.Name);
        if (shown != Options)
        {
            shown = Options;
            Slider("flow.master",shown.Master);
            Slider("flow.interface",shown.Interface);
            Slider("flow.effects",shown.Effects);
            Label("menu.profile",shown.Name.Length == 0 ? "访客" : shown.Name);
            Label("controls",$"移动  {Code(level.Bindings[GameAction.Forward])} / {Code(level.Bindings[GameAction.Left])} / " +
                $"{Code(level.Bindings[GameAction.Backward])} / {Code(level.Bindings[GameAction.Right])}      " +
                $"攻击  {Code(level.Bindings[GameAction.Attack])}      闪避  {Code(level.Bindings[GameAction.Dodge])}");
            Label("menu.master","总音量  " + shown.Master);
            Label("menu.interface","界面音  " + shown.Interface);
            Label("menu.effects","效果音  " + shown.Effects);
            Label("menu.shortcuts",$"Tab  选择      {Code(level.Bindings[GameAction.Confirm])}  确认      {Code(level.Bindings[GameAction.Back])}  返回");
            if (controls.TryGetValue("flow.mute",out var mute) && ui.Element(mute).Font != Guid.Empty)
                ui.SetText(mute,shown.Muted ? "开启声音" : "静音");
            foreach (var key in keys)
                if (ui.Element(key.Id).Font != Guid.Empty)
                    ui.SetText(key.Id,$"{ActionName(key.Action)}   {Code(shown.Bindings[key.Action])}");
        }
        if (level.Completed && level.IsTitle && names.TryGetValue("menu.new",out var again) && ui.Element(again).Font != Guid.Empty)
            ui.SetText(again,"再玩一次");
        level.DrainHud(hud);
    }

    internal void Begin() { TogglePause = ToggleMute = Changing = false; }

    private void Change()
    {
        Changing = true;
        ime.Cancel();
    }

    private void Save(GameOptions settings)
    {
        if (!Run.Settings.Apply(settings))
        {
            Run.Message = "设置未保存，请重试";
            RestoreName();
            shown = null;
        }
        else Run.Message = Run.Store.Blocked ? Run.Store.Issue : "已保存设置";
    }

    internal void RestoreName()
    {
        if (controls.TryGetValue("flow.name",out var id)) ui.SetText(id,Options.Name);
        ime.Cancel();
    }

    private void CancelDialog()
    {
        assign = null;
        conflict = 0;
        question = "";
        restore = false;
        start = null;
        Change();
    }

    internal void CancelCapture()
    {
        ime.Cancel();
        if (Capturing) CancelDialog();
    }

    internal void Back()
    {
        if (question != "" || Capturing) CancelDialog();
        else if (settings) { settings = false; Change(); }
        else if (!level.IsTitle) { TogglePause = true; Change(); }
    }

    internal void Capture(int code)
    {
        if (!Capturing) return;
        if (code == 256) { CancelDialog(); return; }
        if (!GameBindings.Bindable(code)) { Run.Message = "该键保留给菜单，请换一个键"; return; }
        var action = assign!.Value;
        if (level.Bindings.Assigned(code) is { } other && action != other)
        {
            conflict = code;
            question = $"{Code(code)} 已用于{ActionName(other)}，交换两个键位？";
            Change();
        }
        else
        {
            Save(Options with { Bindings = level.Bindings.Rebind(action, code) });
            CancelDialog();
        }
    }

    private void Accept()
    {
        if (question == "") return;
        if (start != null) level.NewGame(start, true);
        else if (restore) level.Recover(true);
        else if (assign is { } action && conflict != 0)
            Save(Options with { Bindings = level.Bindings.Rebind(action, conflict, true) });
        CancelDialog();
    }

    private void Dispatch(UiAction command)
    {
        var action = command.Action;
        int volume = (int)MathF.Round(100 * command.Value);
        switch (action)
        {
            case "flow.accept": Accept(); break;
            case "flow.back": Back(); break;
            case "flow.options" when activePause || level.IsTitle: settings = true; Change(); break;
            case "flow.continue": level.Continue(); Change(); break;
            case "flow.recover" when level.CanRecover:
                restore = true; question = "确认保留原档并从上次有效进度恢复？"; Change(); break;
            case "flow.retry": level.Retry(); Change(); break;
            case "flow.title": level.ReturnToTitle(); Change(); break;
            case "flow.resume" when activePause:
            case "flow.pause" when !activePause && !level.IsTitle: TogglePause = true; Change(); break;
            case "flow.reset": Save(Options with { Bindings=GameBindings.Default }); Change(); break;
            case "flow.mute": ToggleMute = true; break;
            case "flow.master": Save(Options with { Master = volume }); break;
            case "flow.interface": Save(Options with { Interface = volume }); break;
            case "flow.effects": Save(Options with { Effects = volume }); break;
            case "flow.name":
                if (command.Text.Length > 32 || command.Text.Any(char.IsControl))
                {
                    RestoreName();
                    Run.Message = "显示名最多 32 个字符";
                }
                else Save(Options with { Name = command.Text.Normalize() });
                return;
            default:
                if (action.StartsWith("flow.new.",StringComparison.Ordinal))
                {
                    if (level.HasProgress)
                    {
                        question = "新游戏会替换已有进度。确认开始？";
                        start = action[9..];
                    }
                    else level.NewGame(action[9..]);
                    Change();
                }
                else if (action.StartsWith("flow.key.",StringComparison.Ordinal))
                {
                    assign = Enum.Parse<GameAction>(action[9..]);
                    Label("menu.wait","请按下新的" + ActionName(assign.Value) + "键");
                    Change();
                }
                break;
        }
        services.InterfaceCue();
    }

    internal void Route(ReadOnlySpan<UiAction> batch, SceneUiInput binding, bool admitted)
    {
        if (batch.IsEmpty) return;
        int count = 0;
        UiAction? host = null;
        foreach (ref readonly var command in batch)
        {
            if (command.Action.StartsWith("flow.",StringComparison.Ordinal))
            {
                _ = routes.Map(ui,command);
                // A drag or multi-scalar commit may have several cumulative values.
                // Only its final value is persisted. Never run two menu commands.
                if (host == null || host.Value.Element == command.Element) host = command;
            }
            else if (admitted && !Exclusive) gameplay[count++] = command;
        }
        try
        {
            if (host is { } action) Dispatch(action);
            else if (count != 0) binding.Submit(gameplay.AsSpan(0,count));
        }
        finally { Array.Clear(gameplay,0,count); }
    }

    internal void UpdateIme(SceneUiPresentation view, UiWindowInput input)
    {
        if (Editing && view.InputCaretPixels is { } point)
            input.Preedit(ui,ime.Observe(ui.Focus,point));
        else ime.Cancel();
    }

    public void Dispose() => ime.Cancel();
}
