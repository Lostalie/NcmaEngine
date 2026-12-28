using Ncma.Editor.Services;
using Ncma.Gui;

namespace Ncma.Editor.App;

// Presentation-only navigation review. Original UiDraft/UiCommands remain the sole writer.
internal sealed unsafe partial class EditorPresenter
{
    private sealed record UiNavigationReview(EditorUiStamp Stamp, ActionView Action, double Value, string Path);
    private UiNavigationReview? _uiNavigation;
    private ulong _uiNavigationConsumedFrame;
    private bool UiNavigationCurrent => _uiNavigation is { } review && _ui is { HasDraft: true } &&
        _ui.Stamp == review.Stamp && _ui.Writable;

    private bool RequestUiNavigation(ActionView action, double value = 0)
    {
        if (_ui is not { HasDraft: true }) return false;
        if (_uiNavigation is not null) return true;
        if (action.Kind == "ui_select" && (value != Math.Floor(value) || value is < 0 or > 3))
        {
            Record("ui_navigation_invalid_selection");
            return true;
        }
        if (action.Operation is UiIntent intent && intent.Stamp != _ui.Stamp)
        {
            Record("ui_navigation_stale");
            return true;
        }
        _uiNavigation = new(_ui.Stamp, action, value, _uiPath);
        _activeMenu = -1;
        // Do not increment ViewGeneration: native GUI resets would cancel the retained draft.
        return true;
    }

    private bool GuardUiDraft(ActionView action, GuiEvent e, string text)
    {
        if (_uiNavigationConsumedFrame == e.Frame) return true;
        if (action.Kind.StartsWith("ui_navigation_", StringComparison.Ordinal))
        {
            if (e.Phase == 3) ResolveUiNavigation(action);
            return true;
        }
        if (_uiNavigation is not null) return true; // Includes events queued behind the opening click.
        if (!_uiMode || _ui is not { HasDraft: true }) return false;
        if (action.Kind is "ui_switch" or "anim_switch" or "ui_focus_workspace" or
            "ui_choose_new" or "ui_choose_open" or "ui_review_new" or "ui_review_open" or
            "ui_select" or "ui_tool" or "ui_hand" or "ui_test" or "ui_preview_reset" or "ui_close_request")
            return e.Phase != 3 || RequestUiNavigation(action, e.Value);
        if (action.Kind is "workspace_menu" or "workspace_close_menu" or "menu_group" or "menu_back" or "menu_exit")
            return false; // Presentation only. Exiting still uses the normal draft review.
        if (action.Kind is "ui_save" or "ui_revoke") return false; // Explicit existing commit/revocation.
        if (action.Kind is "ui_field" or "ui_text_page" or "ui_canvas")
        {
            bool own = _uiActiveInput == (e.WidgetHigh, e.WidgetLow);
            bool wheel = action.Kind == "ui_canvas" && ((int)e.Value & 64) != 0;
            if (own && !wheel) return false;
        }
        if (e.Phase == 3) Record("请先提交或放弃当前 UI 草稿；本次操作未执行。");
        return true;
    }

    private void BeginUiInput(GuiEvent e, EditorUiStamp stamp)
    {
        if (!_ui!.HasDraft) _ui.Begin(stamp);
        else if (_uiActiveInput != (e.WidgetHigh, e.WidgetLow))
            throw new InvalidOperationException("ui_draft_input_owner_changed");
    }

    // Esc dismisses a navigation question without discarding the draft. Focus loss,
    // overflow, revocation, shutdown and explicit CancelInteraction retain their safety policy.
    public void EscapeInteraction()
    {
        if (_uiNavigation is not null) { _uiNavigation = null; _uiNavigationConsumedFrame = _frame.Frame; return; }
        if (WorkspaceDialogOpen) { DismissWorkspaceDialog(); return; }
        if (_activeMenu >= 0)
        {
            if (_cameraMenu) OpenMenu(_activeMenu,_playMenu,_compactGroup);
            else OpenMenu(CompactMenu && _activeMenu==WindowMenu && _compactGroup>=0 ? WindowMenu : -1);
            return;
        }
        if (_showPreferences) { _showPreferences = false; return; }
        if (_toolsOverlay) { _toolsOverlay = false; return; }
        if (_graphMode && _graphAuthor?.HasDraft == true)
        { Feedback("动画草稿已保留，可在左侧保存或取消", true); return; }
        _deleteConfirmation = "";
        CancelInteraction();
    }

    private void BuildUiNavigationReview(ref ulong label)
    {
        if (_uiNavigation is not { } review || _showKeepPlay || AiAuthoringModal || _showExtensions) return;
        float width = Math.Min(520, Math.Max(1, _geometry.Status.Width - 16));
        Panel(230, "离开当前 UI 编辑前", Math.Max(0, (_geometry.Status.Width - width) / 2), 72,
            width, Math.Max(1, Math.Min(330, _geometry.Status.Y - 80)), "Esc  返回", Visual.Dialog);
        var panel = _items[^1]; panel.Value = 2; _items[^1] = panel;
        Add(GuiItemKind.Label, 130, label++, $"文档 {review.Stamp.Document:D}\n修订 {review.Stamp.Content}\n目标：{NavigationLabel(review.Action.Kind)}");
        Add(GuiItemKind.Label, 130, label++, UiNavigationCurrent
            ? "草稿尚未提交。提交仍使用原权限和原事务；不会自动发布场景 HUD。"
            : "文档、修订或权限已变化；此离开请求失效，请留在当前界面重新操作。");
        Add(GuiItemKind.Button, 130, 1, "提交草稿后继续", new("ui_navigation_commit", Operation:review), enabled:UiNavigationCurrent);
        Add(GuiItemKind.Button, 130, 2, "放弃草稿后继续", new("ui_navigation_discard", Operation:review), enabled:UiNavigationCurrent);
        Add(GuiItemKind.Button, 130, 3, "留在当前界面", new("ui_navigation_stay", Operation:review));
        End();
    }

    private static string NavigationLabel(string kind) => kind switch {
        "ui_switch" => "场景工作区", "anim_switch" => "动画工作区", "ui_focus_workspace" => "切换聚焦布局",
        "ui_choose_new" or "ui_review_new" => "新建 UI 文档", "ui_choose_open" or "ui_review_open" => "打开 UI 文档",
        "ui_select" => "更改 UI 选择", "ui_tool" or "ui_hand" => "更改 UI 工具", "ui_close_request" => "关闭编辑器", "ui_test" => "切换隔离预览",
        "ui_preview_reset" => "重置隔离预览", _ => throw new InvalidOperationException("Unknown UI navigation.")
    };

    private void ResolveUiNavigation(ActionView decision)
    {
        if (_uiNavigation is not { } review || !ReferenceEquals(decision.Operation, review)) return;
        bool current = UiNavigationCurrent;
        _uiNavigation = null; // Consume before callbacks; failure never retries the destination.
        _uiNavigationConsumedFrame = _frame.Frame;
        if (decision.Kind == "ui_navigation_stay") return;
        if (!current) { Record("ui_navigation_stale"); return; }
        try
        {
            if (decision.Kind == "ui_navigation_commit")
            {
                _uiPreview?.Prepare(_ui!, UiPreviewViewport);
                _ui!.Confirm();
            }
            else if (decision.Kind == "ui_navigation_discard") _ui!.Cancel();
            else throw new InvalidOperationException("Unknown UI navigation decision.");
            CancelUi(); // Draft has already been resolved explicitly.
            SynchronizeUi();
            ActionView action = review.Action;
            if (action.Operation is UiIntent intent) action = action with { Operation = new UiIntent(_ui!.Stamp, intent.Payload) };
            if (action.Kind is "ui_review_new" or "ui_review_open") _uiPath = review.Path;
            var e = new GuiEvent { Phase = 3, Value = review.Value };
            if (!ApplyUi(action, e, "") && !ApplyGraphEditor(action, e, ""))
                throw new InvalidOperationException("Unknown UI navigation destination.");
        }
        catch (Exception error) when (error is not OutOfMemoryException and not AccessViolationException)
        {
            // Original Confirm owns its failure/rollback policy. A preparation failure
            // can leave a valid draft; do not call general cancellation or navigate.
            if (_ui?.HasDraft != true) { _uiGesture = null; _uiActiveInput = null; _uiTextEdit = null; }
            Record("UI 导航未执行：" + (error is Ncma.Editor.Core.EditRejectedException rejected ? rejected.Code : error.Message));
        }
    }
}
