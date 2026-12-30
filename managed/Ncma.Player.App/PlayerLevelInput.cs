using System.Numerics;
using Ncma.Gameplay;
using Ncma.Interop;
using Ncma.Platform;
using Ncma.Rendering;
using Ncma.Ui;

namespace Ncma.Player.App;

internal sealed partial class PlayerPresentation
{
    private readonly ulong[] blocked = new ulong[8];
    private bool blockFirstInput;
    private float previousScaleX, previousScaleY;

    private UiViewport InterfaceView(WindowState state)
    {
        float scale = _view.Menu != null && windowSize is { } size
            ? Math.Clamp(Math.Min((float)state.FramebufferWidth / size.Width, (float)state.FramebufferHeight / size.Height), .25f, 8)
            : state.ScaleX;
        return new(state.FramebufferWidth,state.FramebufferHeight,scale,default);
    }
    private UiViewport? inputView;
    private bool Edge(int button) => (_pressed[button / 64] & (1UL << (button % 64))) != 0;

    private void ProcessLevelInput(PlaySession play, LevelContext level, WindowState state, ReadOnlySpan<InputEvent> events)
    {
        var menu = _view.Menu;
        menu?.Begin();
        PauseKey = MuteKey = false;
        var keys = level.Bindings;
        var viewport = InterfaceView(state);
        bool resized = inputView.HasValue && (inputView != viewport || previousScaleX != state.ScaleX || previousScaleY != state.ScaleY);
        previousScaleX = state.ScaleX;
        previousScaleY = state.ScaleY;
        inputView = viewport;
        bool lost = _input.CancelInteraction || !RendererWindowSurface.CanPresent(state);
        foreach (ref readonly var e in events) lost |= e.Kind == 6 && e.Action == 0;
        _input.CopyGameplayBits(false,false,_held,_pressed,_released);
        bool keyboard = false, mouse = false;
        bool cancel = lost || resized || blockFirstInput || level.Run.Retiring;
        blockFirstInput = lost;
        if (cancel)
        {
            menu?.CancelCapture();
            _view.UiInput?.Cancel();
            play.CancelPresentationInput();
        }
        else if (menu?.Capturing == true)
        {
            foreach (ref readonly var e in events)
                if (e.Action == 1 && (e.Kind == 1 && e.Key < 384 || e.Kind == 2 && e.Key < 8))
                {
                    menu.Capture((int)e.Key + (e.Kind == 2 ? 384 : 0));
                    break;
                }
            cancel = true;
        }
        else
        {
            bool text = menu?.Editing == true;
            if (menu != null && _view.UiInput is { } binding)
            {
                var view = _view.Ui!;
                var input = _view.UiWindowInput;
                bool admitted = play.State == PlayState.Running && binding.Observe();
                view.PrepareView(viewport);
                bool composing = menu.Composing;
                menu.UpdateIme(view,input);
                composing |= menu.Composing;
                bool back = Edge(keys[GameAction.Back]);
                if (back && !composing && (!text || keys[GameAction.Back] == 256))
                {
                    if (text) { menu.CancelCapture(); binding.Cancel(); }
                    else menu.Back();
                    cancel = true;
                }
                else
                {
                    var capture = input.Pump(view.Runtime,state,events,Vector2.Zero,
                        confirm: keys[GameAction.Confirm], composing: composing);
                    keyboard = capture.CaptureKeyboard;
                    mouse = capture.CapturePointer;
                    text |= menu.Editing || composing;
                    // A HUD button can keep a visible focus ring without owning all
                    // subsequent movement keys. Menu navigation still consumes its frame.
                    if (!menu.Exclusive && !text && view.Runtime.Focus is var focus && focus != Guid.Empty &&
                        view.Runtime.Element(focus).Kind == UiKind.Button && !Edge(258) && !Edge(keys[GameAction.Confirm]))
                        keyboard = false;
                    if (capture.Cancelled) { binding.Cancel(); cancel = true; }
                    else
                    {
                        try
                        {
                            // Shape prospective text before committing it to settings or a script.
                            view.PrepareView(viewport);
                            menu.UpdateIme(view,input);
                            view.PrepareView(viewport);
                            menu.Route(input.Drain(view.Runtime),binding,admitted);
                        }
                        catch (PluginException e) when (text && e.Result == PluginResult.UnsupportedFeature && e.Phase == "prepare_text")
                        {
                            menu.RestoreName();
                            binding.Cancel();
                            view.PrepareView(viewport);
                            level.Run.Message = "字体不支持该字符，请重试";
                            cancel = true;
                        }
                    }
                }
                PauseKey = menu.TogglePause;
                MuteKey = menu.ToggleMute;
                cancel |= menu.Changing;
            }
            if (!text && !cancel)
            {
                if (!level.IsTitle && menu?.InSettings != true) PauseKey |= Edge(keys[GameAction.Pause]);
                MuteKey |= Edge(keys[GameAction.Mute]);
            }
            if (PauseKey || menu?.Changing == true)
            {
                _view.UiInput?.Cancel();
                play.CancelPresentationInput();
            }
        }
        bool suppress = cancel || level.IsTitle || menu?.Exclusive == true ||
            play.State == PlayState.Paused || PauseKey || MuteKey;
        for (int i = 0; i < blocked.Length; ++i)
        {
            // Keep a captured physical button masked through its release. Neither
            // that release nor an OS repeat may become a new gameplay edge.
            ulong raw = _held[i];
            ulong hide = suppress || (i < 6 ? keyboard : mouse) ? ulong.MaxValue : blocked[i];
            blocked[i] = raw & hide;
            _held[i] &= ~hide;
            _pressed[i] &= ~hide;
            _released[i] &= ~hide;
        }
        bool focused = !suppress && _input.Focused && !mouse;
        double dx = _focused && focused ? _input.PointerX - _x : 0, dy = _focused && focused ? _input.PointerY - _y : 0;
        _x = _input.PointerX; _y = _input.PointerY; _focused = focused;
        play.SubmitInput(new(play.SessionId, _input.Sequence, _input.Focused && !suppress,
            _held, _pressed, _released, dx, dy));
    }

#if !NCMA_SHIPPING
    internal UiRuntime? LevelUi => _view.Ui?.Runtime;
    internal Guid LevelCamera => _view.Camera;
#endif
}
