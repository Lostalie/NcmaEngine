using Ncma.Gameplay;
using Ncma.Ui;

namespace Ncma.Application.Runtime;

/// <summary>Only these action IDs can control the packaged host. Other proposals
/// continue down the normal fixed-step route when gameplay owns the input.</summary>
public static class LevelUiRoutes
{
    // Only data. The packaged Player decides whether to install the resulting
    // action table. A passive authoring preview never installs it into Play.
    public static SceneUiActions Describe(UiDefinition definition)
    {
        var actions = definition.Elements.Where(e => e.Action.Length > 0).Select(e =>
            new SceneUiAction(e.Action, e.Kind switch
            {
                UiKind.Button => GameplayUiActionKind.Activate,
                UiKind.Slider => GameplayUiActionKind.ValueChanged,
                UiKind.TextInput => GameplayUiActionKind.TextChanged,
                _ => throw new InvalidDataException("game_ui_route")
            })).Distinct().ToArray();
        return new(actions);
    }

    public static void Validate(UiDefinition ui, IEnumerable<string> levels, string title)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var element in ui.Elements)
        {
            if (element.Name.StartsWith("menu.", StringComparison.Ordinal) && !names.Add(element.Name))
                throw new InvalidDataException("game_duplicate_menu_name");
            string action = element.Action;
            if (!action.StartsWith("flow.", StringComparison.Ordinal)) continue;
            bool valid = action switch
            {
                "flow.name" => element.Kind == UiKind.TextInput,
                "flow.master" or "flow.interface" or "flow.effects" => element.Kind == UiKind.Slider,
                "flow.continue" or "flow.recover" or "flow.retry" or "flow.title" or "flow.resume" or "flow.options" or
                "flow.back" or "flow.accept" or "flow.pause" or "flow.reset" or "flow.mute" => element.Kind == UiKind.Button,
                _ when action.StartsWith("flow.new.", StringComparison.Ordinal) =>
                    element.Kind == UiKind.Button && action[9..] != title && levels.Contains(action[9..]),
                _ when action.StartsWith("flow.key.", StringComparison.Ordinal) => element.Kind == UiKind.Button &&
                    Enum.TryParse<GameAction>(action[9..], out var key) && Enum.IsDefined(key) && key.ToString() == action[9..],
                _ => false
            };
            if (!valid) throw new InvalidDataException("game_unknown_menu_action:" + action);
        }
    }
}
