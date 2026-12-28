using Ncma.Gui;
using Ncma.Gameplay;
using Ncma.Editor.Services;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    // Mirrored by WorkspacePresentation.h. A non-numeric item's equal range endpoints
    // are an optional presentation hint. Neither its event value nor its ID changes.
    private enum Visual
    {
        Default = 0, Muted = 1, Heading = 2, Warning = 3, Error = 4, Status = 5,
        Full = 6, Primary = 7, Danger = 8, Command = 9, Search = 10,
        ObjectRow = 11, ObjectSelected = 12, AssetRow = 13, AssetSelected = 14,
        LayerRow = 15, LayerSelected = 16, Closed = 17, Open = 18,
        Objects = 20, Inspector = 21, Viewport = 22, Folder = 23, Console = 24, Tools = 25,
        Tab = 26, ActiveTab = 27, BranchClosed = 28, BranchOpen = 29, EmptyView = 30,
        FocusText = 31, FocusSearch = 32, Dialog = 33, Success = 34, Problem = 35, Keys = 36, Identifier = 37, Popover = 38,
        GridOff = 39, GridOn = 40,
        AxisUnlocked = 41, AxisLocked = 42, PositionReset = 43, RotationReset = 44, ScaleReset = 45,
        ComponentClosed = 46, ComponentOpen = 47, GridHint = 48
    }

    private void AddStyled(GuiItemKind kind, ulong high, ulong low, string label, ActionView? action = null,
        string value = "", bool enabled = true, Visual visual = Visual.Default)
    {
        if (kind is not (GuiItemKind.PanelBegin or GuiItemKind.Label or GuiItemKind.Button or GuiItemKind.Text
            or GuiItemKind.SelectionButton or GuiItemKind.AssetButton))
            throw new ArgumentException("Visual hint requires an item without a numeric range.");
        int hint = workspaceStyle ? (int)visual : 0;
        Add(kind, high, low, label, action, value, min:hint, max:hint, enabled:enabled);
    }

    private bool _showObjectIdentity;
    private bool _followLog = true;

    private static string ComponentCaption(string type) => type switch
    {
        Ncma.Runtime.TransformData.Generated.TypeId => "变换",
        Ncma.Scene.Rendering.StaticMeshData.TypeId => "静态网格",
        Ncma.Scene.Rendering.SkinnedMeshData.TypeId => "蒙皮网格",
        Ncma.Scene.Rendering.CameraData.TypeId => "相机",
        Ncma.Scene.Rendering.DirectionalLightData.TypeId => "平行光",
        Ncma.Scene.Rendering.MaterialOverrideData.TypeId => "材质覆盖",
        Ncma.Scene.Rendering.EnvironmentLightingData.TypeId => "环境光照",
        Ncma.Scene.Rendering.PostProcessData.TypeId => "后期处理",
        Ncma.Scene.Rendering.SceneShadowData.TypeId => "场景阴影",
        _ => type
    };

    [Flags]
    private enum InspectorGroup { Components = 1, Scripts = 2, Rendering = 4 }
    private InspectorGroup _collapsedGroups;
    private readonly HashSet<string> _collapsedComponents = new(StringComparer.Ordinal);
    private int _lockedTransformAxes;

    private bool ComponentSection(Guid target, string type, int row, string title, string hint)
    {
        bool open = !_collapsedComponents.Contains(type);
        AddStyled(GuiItemKind.Button, 861, (ulong)row + 1, title, new("component_section",target,type),
            value:hint, visual:open ? Visual.ComponentOpen : Visual.ComponentClosed);
        return open;
    }

    private bool InspectorSection(InspectorGroup group, string title)
    {
        bool open = (_collapsedGroups & group) == 0;
        AddStyled(GuiItemKind.Button, 24, 53+(ulong)group, title, new("inspector_section", Index:(int)group),
            visual:open ? Visual.Open : Visual.Closed);
        return open;
    }

    private void Note(ref ulong labelId, string text, Visual visual = Visual.Muted) =>
        AddStyled(GuiItemKind.Label, 3, labelId++, text, visual:visual);

    private void ObjectBrowser(ref ulong labelId, int matches, bool writable)
    {
        string count = _objectSearch.Length == 0 ? $"{matches}" : $"{matches} / {_page!.Total}";
        Region(2, "场景对象", _geometry.Objects, count);
        AddStyled(GuiItemKind.Text, 24, 50, "搜索对象", new("workspace_search"), value:_objectSearch, visual:Visual.Search);
        if (_objectSearch.Length != 0)
            AddStyled(GuiItemKind.Button, 24, 51, "清除筛选", new("clear_search"), visual:Visual.Full);
        AddStyled(GuiItemKind.Button, 2, 8, "+ 新建对象", new("create"), enabled:writable, visual:Visual.Primary);
        if (matches > 32)
        {
            Button(9, "上一页", "previous", _offset > 0); Line();
            Button(10, "下一页", "next", _offset + 32 < matches);
            Note(ref labelId, $"第 {_offset / 32 + 1} 页，共 {(matches + 31) / 32} 页");
        }
        else if (matches == 0)
            Note(ref labelId, _objectSearch.Length == 0 ? "场景中还没有对象。" : "没有匹配的对象。");
    }

    private void WorkspaceTools(ref ulong labelId)
    {
        Note(ref labelId, "创作与审阅", Visual.Heading);
#if NCMA_AI
        if (_aiAuthoring is not null)
            AddStyled(GuiItemKind.Button, 24, 64, "模型工作区", new("aiui_toggle"), visual:Visual.Primary);
#endif
        if (workspace.Owner.Workflows is not null)
            AddStyled(GuiItemKind.Button, 24, 65, "工作流审批与回执", new("wf_toggle"), visual:Visual.Full);
        if (workspace.Owner.DomainProposals is not null)
            AddStyled(GuiItemKind.Button, 24, 66, "审阅领域提案", new("domain_toggle"), visual:Visual.Full);
        if (workspace.Owner.Workflows is null && workspace.Owner.DomainProposals is null)
            Note(ref labelId, "当前未启用项目审批工具。");
        Note(ref labelId, "本机诊断", Visual.Heading);
        AddStyled(GuiItemKind.Button, 24, 67, "任务调度", new("schedule_toggle"), visual:Visual.Full);
        if (_runtimeInspection is not null)
            AddStyled(GuiItemKind.Button, 24, 68, "运行对象检查", new("runtime_toggle"), visual:Visual.Full);
        Note(ref labelId, "MCP 连接", Visual.Heading);
        Note(ref labelId, projectRoot is null ? "打开项目后可启用本机 MCP。" : "默认关闭。配对和授权需你确认。");
    }

    private void WorkspaceConsole(ref ulong labelId)
    {
        if (preferences?.Current.ShowConsole == false) return;
        if (log is not null && _logSequence != log.Sequence)
        {
            _logEvents = log.Snapshot;
            _logSequence = log.Sequence;
        }
        int last = Math.Max(0, (_logEvents.Length - 1) / 8 * 8);
        _logOffset = _followLog ? last : Math.Clamp(_logOffset, 0, last);
        if (last > 0)
        {
            Add(GuiItemKind.Button, 13, 1, "较早", new("log_previous"), enabled:_logOffset > 0);
            Line(); Add(GuiItemKind.Button, 13, 2, "较新", new("log_next"), enabled:_logOffset < last);
            Line(); Add(GuiItemKind.Button, 13, 3, "最新", new("log_latest"), enabled:!_followLog);
        }
        if (_logEvents.Length == 0 && _messages.Count == 0 && _renderDiagnostics.Length == 0 && _page!.Play is null)
            Note(ref labelId, "暂无日志");
        foreach (string message in _messages)
            if (!_logEvents.Any(entry => entry.Code == "editor.command" && entry.Message == message))
                Note(ref labelId, message, Visual.Error);
        for (int i = Math.Min(_logOffset + 8, _logEvents.Length) - 1; i >= _logOffset; i--)
        {
            var entry = _logEvents[i];
            Visual level = entry.Level switch { "error" => Visual.Error, "warning" => Visual.Warning, _ => Visual.Muted };
            AddStyled(GuiItemKind.Label, 3, labelId++, $"{entry.Time.ToLocalTime():HH:mm:ss}   [{entry.Level}]  {entry.Code}",
                value:$"#{entry.Sequence}  {entry.Correlation:D}", visual:level);
            foreach (string chunk in InspectionText.Split(entry.Message, 8192)) Note(ref labelId, chunk, Visual.Default);
        }
    }

    private string DisplaySceneName()
    {
        string name=BoundMessage(workspace.Owner.Document.Name,120);
        return _page!.State.FilePath is null && name is "Presentation smoke" or "Untitled" ? "未命名场景" : name;
    }

    private void WorkspaceStatus(ref ulong labelId)
    {
        var page = _page!;
        string mode = page.Play?.State switch
        {
            null => "编辑", PlayState.Running => "运行中", PlayState.Paused => "已暂停",
            _ => page.Play.State.ToString()
        };
        string saved = page.State.FilePath is null ? "未保存" : page.State.Dirty ? "已修改" : "已保存";
        string name = page.State.FilePath is { } path ? BoundMessage(Path.GetFileName(path),120) : DisplaySceneName();
        Region(94, "状态", _geometry.Status);
        StatusLine(3, labelId++, $"{mode}   ·   {saved}   ·   {name}",
            $"对象 {page.Total}     |     Direct3D 11     |     F1 操作指南");
        End();
    }
}
