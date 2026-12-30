using Ncma.Gui;
using Ncma.Platform;

namespace Ncma.Editor.App;

internal sealed unsafe partial class EditorPresenter
{
    private const string DiagnosisPrefix = "extensions_diagnosis_";
    private DiagnosisView? _diagnosis;

    private bool ApplyDiagnosis(ActionView action, string text)
    {
        var command = action.Kind[DiagnosisPrefix.Length..];
        if (command is "open" or "packages")
        {
            bool pack = command == "packages";
            if (_diagnosis != null || GameBusy || HasAuthoringDraft ||
                (pack ? !_exportOpen || !ReferenceEquals(action.Operation, _exportOptions) : _showExtensions)) return true;
            _showExtensions = true;
            _activeMenu = -1;
            _showPreferences = _toolsOverlay = false;
            _diagnosis = new(pack);
        }
        else
        {
            if (_diagnosis is not { } view || !ReferenceEquals(view.Stamp, action.Operation)) return true;
            if (view.Busy && command != "cancel") return true;
            int i = action.Index;
            try
            {
                switch (command)
                {
                    case "close":
                        _diagnosis = null;
                        _showExtensions = _exportOpen;
                        break;
                    case "switch": _diagnosis = new(!view.Packages); break;
                    case "toggle_paths": view.TogglePaths(); break;
                    case "path": view.Change(i, text); return true;
                    case "pick":
                        if (filePicker?.Invoke(view.Packages ? LocalFileKind.OpenGamePackage : LocalFileKind.OpenPerformanceTrace)
                            is { } file) view.Change(i, file);
                        break;
                    case "load": view.Load(); break;
                    case "cancel": view.Cancel(); break;
                    case "save":
                        if (filePicker?.Invoke(i == 0 ? LocalFileKind.NewMarkdownReport : LocalFileKind.NewJsonReport)
                            is { } path) view.Save(path);
                        break;
                    case "query": view.SetQuery(text); return true;
                    case "locate": view.Locate(i == 1); break;
                    case "filter": view.Select(i); break;
                    case "section": view.Show(i); break;
                    case "pin": view.Pin(); break;
                    case "row": view.Open(i); break;
                    case "page": view.Move(i, false); break;
                    case "sheet": view.Move(i, true); break;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { view.Fail(ex); }
        }
        _generation = checked(_generation + 1);
        return true;
    }

    private void BuildDiagnosis(DiagnosisView view, float width, float height, ref ulong label)
    {
        if (view.Poll()) _generation = checked(_generation + 1);
        ActionView Intent(string action, int index = 0) => new(DiagnosisPrefix + action, Index: index, Operation: view.Stamp);
        void Button(ulong key, string caption, string action, int index = 0, bool enabled = true, Visual visual = Visual.Default) =>
            AddStyled(GuiItemKind.Button, 89, key, caption, Intent(action, index), enabled: enabled, visual: visual);
        // Status/Success are positioned at the window centre by the status-bar renderer.
        // Ordinary dialog text must remain in the scrolling layout.
        bool pack = view.Packages;
        BeginProjectDialog(433, pack ? "包体对比" : "性能诊断", pack ? "目录与 ZIP    /    模块与依赖" : "离线回放    /    CPU · GPU · 资源", width, height);
        Button(1, _exportOpen ? "返回构建设置" : "关闭", "close", enabled: !view.Busy);
        if (view.Busy)
        {
            if (view.Reading) { Line(); Button(2, "取消读取", "cancel"); }
            Note(ref label, view.Reading ? "正在检查记录格式、身份和内容摘要…" : "正在新建离线报告…", Visual.Muted);
            End();
            return;
        }
        Line(); Button(3, pack ? "切到性能诊断" : "切到包体对比", "switch");
        if (view.Ready)
        {
            Line(); Button(15, view.PathsHidden ? "显示路径" : "隐藏路径", "toggle_paths");
            Line(); Button(5, "导出 Markdown…", "save", enabled: filePicker != null);
            Line(); Button(6, "导出 JSON…", "save", 1, filePicker != null);
        }
        Line(); Button(4, "读取并核对", "load", enabled: view.Left.Length > 0 && (!pack || view.Right.Length > 0), visual: Visual.Primary);
        if (!view.Ready || !view.PathsHidden)
        {
            for (int i = 0; i < 2; ++i)
            {
                Button((ulong)(7 + i), i == 0 ? "选择 A…" : "选择 B…", "pick", i, filePicker != null);
                Line(); AddStyled(GuiItemKind.Text, 89, (ulong)(10 + i),
                    i == 0 ? "基准路径" : pack ? "候选路径" : "对照路径（可选）",
                    Intent("path", i), i == 0 ? view.Left : view.Right, visual: Visual.Search);
            }
        }
        if (view.Error.Length > 0) Note(ref label, BoundMessage(view.Error, 480), Visual.Error);
        if (view.Status.Length > 0) Note(ref label, BoundMessage(view.Status, 480), Visual.Default);
        if (!view.Ready)
        {
            Note(ref label, pack ? "选择两份 game.index.json、构建生成的 NcmaPlayer.zip，或粘贴成品目录的绝对路径。"
                : "打开一份 .nctrace 查看帧与资源。选择第二份记录可以对齐事件，检查结果和耗时差异。");
            Note(ref label, pack ? "保留原构建任务、ZIP 与解压目录可核对加载和裁剪情况。独立目录只显示可验证的文件。"
                : "记录由本地开发宿主或回放验证生成。读取时不会打开工程或运行游戏脚本。");
            Note(ref label, "报告保存在新的 .md 或 .json 文件中，请放在成品目录之外。");
            End();
            return;
        }
        bool query = !string.IsNullOrWhiteSpace(view.Query);
        Button(12, pack ? "定位文件" : "跳到循环", "locate", enabled: query);
        Line(); Button(13, "查找详情", "locate", 1, query && view.Text.Length != 0);
        Line(); AddStyled(GuiItemKind.Text, 89, 14, pack ? "文件名或详情关键词" : "循环号或详情关键词",
            Intent("query"), view.Query, visual: Visual.Search);
        if (view.Miss.Length > 0) Note(ref label, view.Miss, Visual.Warning);
        for (int i = 0; i < view.Filters.Length; i++)
        {
            if (i != 0) Line();
            Button((ulong)(20 + i), view.Filters[i], "filter", i, visual: i == view.Filter ? Visual.ActiveTab : Visual.Tab);
        }
        int page = view.Page;
        int start = page * DiagnosisView.Rows;
        Button(40, "上一页", "page", page - 1, page > 0);
        Line(); Button(41, "下一页", "page", page + 1, page + 1 < view.Pages);
        Line(); Note(ref label, $"{view.Filters[view.Filter]}   {view.Entries.Length} 项    /    第 {page + 1} / {view.Pages} 页", Visual.Muted);
        for (int i = start; i < Math.Min(start + DiagnosisView.Rows, view.Entries.Length); i++)
        {
            int id = view.Entries[i];
            Button((ulong)(50 + i - start), BoundMessage(view.Caption(id), 512), "row", id,
                visual: id == view.Selected ? Visual.ObjectSelected : Visual.ObjectRow);
        }
        if (view.Entries.Length == 0) Note(ref label, "没有匹配项。可切回全部，或查看总览。", Visual.Warning);
        for (int i = 0; i < view.Sections.Length; ++i)
        {
            if (i > 0) Line();
            Button((ulong)(60 + i), view.Sections[i], "section", i,
                i == 0 || view.Entries.Length > 0 && (i != 3 || view.Pair), i == view.Section ? Visual.ActiveTab : Visual.Tab);
        }
        if (view.Section > 0 && !pack)
        {
            Line(); Button(65, "前一帧", "row", view.Selected - 1, view.Selected > 0);
            Line(); Button(66, "后一帧", "row", view.Selected + 1, view.Selected + 1 < view.Count);
            Note(ref label, BoundMessage(view.Caption(view.Selected), 640), Visual.Heading);
            if (view.Section == 2)
            {
                Button(67, "固定 / 取消快照", "pin");
                if (view.Baseline is int anchor)
                {
                    Line(); Note(ref label, BoundMessage("与后续快照比较    " + view.Caption(anchor), 640));
                }
            }
        }
        if (view.Sheets > 1)
        {
            Button(70, "上段", "sheet", view.Offset - 1, view.Offset > 0);
            Line(); Button(71, "下段", "sheet", view.Offset + 1, view.Offset + 1 < view.Sheets);
            Line(); Note(ref label, $"{view.Sections[view.Section]}   {view.Offset + 1} / {view.Sheets}", Visual.Muted);
        }
        int first = view.Offset * DiagnosisView.Lines;
        for (int i = first; i < Math.Min(first + DiagnosisView.Lines, view.Text.Length); ++i)
            Note(ref label, BoundMessage(view.LineText(i), 1100),
                i == view.MatchedLine ? Visual.Warning : i == first ? Visual.Heading : Visual.Default);
        End();
    }
}
