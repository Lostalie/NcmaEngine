using Ncma.Gui;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private bool _showGuide;
    private (ulong High, ulong Low)? _focusRequest;
    private string _feedback = "";
    private bool _feedbackWarning;
    private long _feedbackUntil;

    private void Feedback(string message, bool warning = false)
    {
        if (!workspaceStyle) return;
        _feedback = BoundMessage(message.Replace('\n',' ').Replace('\r',' '), 128);
        _feedbackWarning = warning;
        _feedbackUntil = Environment.TickCount64 + (warning ? 7000 : 3600);
    }

    private void StatusLine(ulong high, ulong low, string state, string detail)
    {
        bool show = Environment.TickCount64 < _feedbackUntil && _feedback.Length != 0;
        AddStyled(GuiItemKind.Label, high, low, state, value:show ? _feedback : detail,
            visual:!show ? Visual.Status : _feedbackWarning ? Visual.Problem : Visual.Success);
    }

    private void ShowGuide()
    {
        if (_showGuide) { DismissWorkspaceDialog(); return; }
        if (workspace.HasDraft || _ui?.HasDraft == true)
        { Feedback("请先完成当前草稿，再打开操作指南", true); return; }
        ClosePopovers();
        _showGuide = true;
        _generation = checked(_generation + 1);
    }

    private void WorkspaceGuide(ref ulong label)
    {
        string area = _uiMode ? "UI 创作" : _graphMode ? "动画图" : "场景编辑";
        BeginDialog(232, area + "  ·  操作指南", 568, _graphMode ? 386 : _uiMode ? 408 : 544);
        Note(ref label, _uiMode ? "从界面文件开始" : _graphMode ? "编辑动画图" : "在场景中编辑对象", Visual.Heading);
        if (_graphMode)
        {
            Note(ref label, "在左侧打开 .ncmaanim 文件，核对并批准本机文件编辑，再选择“开始草稿”。", Visual.Default);
            Hint("打开动画图文件", "Ctrl+O");
            Hint("搜索节点", "Ctrl+F");
            Hint("准备保存并完整验证草稿", "Ctrl+S");
            Hint("无草稿时撤销 / 重做", "Ctrl+Z   /   Ctrl+Y");
            Note(ref label, "验证后，核对完整候选与依赖，批准显示的精确提案，再点“本机提交保存”。", Visual.Default);
            Note(ref label, "离开前请先保存或取消草稿。要处理场景文件，请先返回场景。", Visual.Warning);
        }
        else
        {
            Note(ref label, _uiMode
                ? "从“新建 / 打开 / 审批”选择 .ncmaui，核对文件权限。选中图层后，在右侧检查器修改属性。"
                : "从左侧新建或选择对象，在右侧检查器修改名称和变换。输入后按 Enter 提交，按 Esc 取消本次输入。", Visual.Default);
            Hint(_uiMode ? "新建 / 打开 UI 文件" : "新建 / 打开场景", "Ctrl+N   /   Ctrl+O");
            Hint(_uiMode ? "提交 UI 草稿或校验文件" : "保存场景", "Ctrl+S");
            if (!_uiMode) Hint("场景另存为", "Ctrl+Shift+S");
            Hint(_uiMode ? "搜索图层" : "搜索对象", "Ctrl+F");
            if (!_uiMode) Hint("在资源的“浏览”页搜索", "Ctrl+Shift+F");
            Hint(_uiMode ? "重命名单个可写图层" : "重命名选中对象", "F2");
            Hint("撤销 / 重做", "Ctrl+Z   /   Ctrl+Y");
            if (_uiMode) Hint("定位选中图层", "F");
            else
            {
                Hint("展开删除确认，核对 UUID", "Delete");
                Hint("对准所选对象 / 重置浏览相机", "F   /   Home");
                Hint("返回上次使用的场景相机", "Shift+Home");
                Hint("显示或隐藏地面网格和坐标轴", "G");
                Note(ref label, "检查器中单击组件标题可折叠。点锁保护单个轴，切换对象后解锁。点回转箭头可恢复该轴的默认值。", Visual.Default);
                Note(ref label, "在场景视口按住右键旋转，中键平移，滚轮缩放。", Visual.Default);
            }
            Note(ref label, _uiMode
                ? "输入框会优先接收按键。请在编辑模式展开图层和检查器。保存 UI 后仍需单独审阅场景 HUD。"
                : "输入框会优先接收按键。运行时请先停止再编辑。切换工作区可使用“窗口”，窄窗口请用“菜单”。");
        }
        Note(ref label,"再点高亮的菜单项即可收起。F10 打开菜单，左右切换分类，上下选择，Enter 执行，Esc 返回。",Visual.Default);
        AddStyled(GuiItemKind.Button, 238, 4, "返回" + area, new("dialog_close"), visual:Visual.Full);
        End();

        void Hint(string action, string keys) =>
            AddStyled(GuiItemKind.Label, 239, (ulong)_items.Count, action, value:keys, visual:Visual.Keys);
    }

    private bool WorkspaceShortcut(uint key, bool control, bool shift)
    {
        if (key == 290 && !control && !shift && (_showGuide || !WorkspaceDialogOpen))
        { ShowGuide(); return true; }
        if (WorkspaceDialogOpen) return true;
        if (_showPreferences || _toolsOverlay || _layoutBefore is not null) return false;
        if (_graphMode) return GraphShortcut(key,control,shift);
        if (key == 71 && !control && !shift && HasSceneGrid && SceneHudInputAllowed && !workspace.HasDraft)
        {
            ToggleSceneGrid();
            return true;
        }
        if (!control && (key == 268 || key == 70 && !shift) && !_uiMode && !_graphMode &&
            SceneHudInputAllowed && workspace.Owner.Play is null && !workspace.HasDraft)
        {
            if (key==70) FocusSceneObject();
            else if (shift) ReturnToSceneCamera();
            else { _orbit=new(); SceneCamera=Guid.Empty; _pickScene=null; Feedback("已重置浏览相机"); }
            return true;
        }
        bool find = control && key == 70, rename = !control && !shift && key == 291;
        bool delete = !control && !shift && key == 261;
        if (!find && !rename && !delete) return false;
        if (workspace.HasDraft || _graphMode || _ui?.HasDraft == true) return false;
        if (_uiMode)
        {
            if (delete || shift || _uiTest) return false;
            if (_uiFocusCanvas || _uiDefinition is null)
            { Feedback("请打开 UI 文件并退出聚焦布局", true); return true; }
            if (rename && (_uiController.Selection.Length != 1 || _ui?.Writable != true ||
                           _uiController.Locked(_uiController.Selection[0])))
            { Feedback("请先选择一个可写、未锁定的图层", true); return true; }
            _focusRequest = find ? (142UL,1UL) : (31UL,100UL);
        }
        else if (find)
        {
            if (shift && (_assetTab != AssetTab.Browse || _assetWorkflow is null ||
                (_assetWorkflow.Count == 0 && _assetSearch.Length == 0)))
            { Feedback("请在有资源的项目中切到“浏览”页", true); return true; }
            _focusRequest = shift ? (17UL,33UL) : (24UL,50UL);
        }
        else
        {
            if (workspace.Owner.Edit!.State is not { Selection:not null, Frozen:false, HistoryInvalidated:false, EditBusy:false } ||
                workspace.Owner.Play is not null)
            { Feedback("请在编辑模式选中一个可写对象", true); return true; }
            if (delete)
            {
                _showObjectIdentity = true;
                _deleteConfirmation = "";
                _focusRequest = (2,12);
                Feedback("请核对对象并输入 UUID，确认后才能删除", true);
            }
            else _focusRequest = (2,11);
        }
        _activeMenu = -1;
        return true;
    }

    private void NavigateHistory(bool redo)
    {
        var state = workspace.Owner.Edit!.State;
        if (workspaceStyle && (redo ? state.RedoCount : state.UndoCount) == 0)
        { Feedback(redo ? "暂无可重做的操作" : "暂无可撤销的操作", true); return; }
        bool projectFiles = workspace.Owner.Edit!.IsSavedProjectHistory(redo);
        workspace.History(workspace.Stamp, redo);
        if (projectFiles) _refreshRenderAssets = true;
        if (_uiMode) SynchronizeUi();
        if (_graphMode) SynchronizeGraph();
        Feedback(((redo ? "已重做  " : "已撤销  ") + HistoryLabel(redo ? state.RedoLabel : state.UndoLabel)).TrimEnd());
    }

    private static string HistoryLabel(string? label) => label switch
    {
        "Create GameObject" => "新建对象", "Delete GameObject" => "删除对象",
        "New scene" => "新建场景", "Open scene" => "打开场景", "Edit name" => "对象重命名",
        "Edit transform" => "修改变换", "Edit declared_field" => "修改属性",
        "Edit component/binding" or "Edit component_page" or "Edit component" => "修改组件或脚本绑定",
        "Edit render_field" => "修改渲染属性", "Edit environment_field" => "修改环境属性",
        "Edit post_field" => "修改后处理", "Edit export" => "修改脚本参数",
        "Enable binding" => "切换脚本绑定", "Attach Behaviour" => "添加脚本",
        _ => BoundMessage(label ?? "",80)
    };
}
