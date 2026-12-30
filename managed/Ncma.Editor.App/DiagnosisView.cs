using Ncma.Editor.Services;

namespace Ncma.Editor.App;

// All editor state stays on the owning thread. The worker only sees immutable paths
// or verified, read-only snapshots. A failed reload never presents an older result.
internal sealed class DiagnosisView(bool packages)
{
    private sealed record Snapshot(PerformanceTrace? A, PerformanceTrace? B, PackageComparison? Packages);
    private sealed record Result(Snapshot? Data = null, string? Output = null, string? Error = null);
    private Snapshot? snapshot;
    private Task<Result>? job;
    private CancellationTokenSource? cancellation;
    public bool Packages => packages;
    public bool PathsHidden { get; private set; }
    public void TogglePaths()
    {
        if (Busy || !Ready) return;
        PathsHidden = !PathsHidden;
        Stamp = new();
    }
    public string Left { get; private set; } = "";
    public string Right { get; private set; } = "";
    public string Error { get; private set; } = "";
    public string Status { get; private set; } = "";
    public bool Busy => job != null;
    public bool Reading => cancellation != null;
    public bool Ready => snapshot != null;
    public bool Pair => snapshot?.B != null;
    public object Stamp { get; private set; } = new();
    public const int Rows = 5, Lines = 12;
    public string Query { get; private set; } = "";
    public string Miss { get; private set; } = "";
    public int MatchedLine { get; private set; } = -1;
    private int lastFile = -1;
    public int Selected { get; private set; }
    public int? Baseline { get; private set; }
    public int Count => snapshot?.Packages?.Changes.Count ?? snapshot?.A?.Count ?? 0;
    public int[] Entries { get; private set; } = [];
    public int Page { get; private set; }
    public int Section { get; private set; }
    public int Filter { get; private set; }
    public string[] Text { get; private set; } = [];
    public int Offset { get; private set; }
    public int Pages => Math.Max(1, (Entries.Length + Rows - 1) / Rows);
    public int Sheets => Math.Max(1, (Text.Length + Lines - 1) / Lines);
    public string[] Filters { get; } = packages
        ? ["全部", "变化", "新增", "移除", "相同", "副本", "原生库", "内容", "许可"]
        : ["全部", "最慢", "事件", "重试", "存档", "命中", "换关", "暂停", "失焦", "恢复", "上传", "GPU 缺测", "资源", "写盘"];
    public string[] Sections { get; } = packages ? ["汇总", "文件来源", "模块"] : ["总览", "帧与固定步", "资源", "A / B 对齐"];

    public void Fail(Exception e) => Error = e.Message.ReplaceLineEndings(" ");
    public void Change(int which, string input)
    {
        if (Busy || (which == 0 ? Left : Right) == input) return;
        if (which == 0) Left = input; else Right = input;
        Reset();
    }
    private void Reset()
    {
        Error = Status = Query = "";
        ClearMatch();
        snapshot = null;
        Page = Selected = Section = Filter = Offset = 0;
        Baseline = null;
        Entries = [];
        Text = [];
    }
    private static string Location(string path) =>
        Path.GetFileName(path) == "game.index.json" ? Path.GetDirectoryName(path)! : path;
    private static Result Read(bool pack, string left, string right, CancellationToken token)
    {
        try
        {
            if (pack)
            {
                var a = PackageReview.Open(Location(left), token);
                var b = PackageReview.Open(Location(right), token);
                return new(new(null, null, new(a, b)));
            }
            var first = PerformanceTrace.Open(left, token);
            var second = right.Length == 0 ? null : PerformanceTrace.Open(right, token);
            return new(new(first, second, null));
        }
        catch (OperationCanceledException) { return new(Error: "已取消读取"); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { return new(Error: ex.Message); }
    }
    public void Load()
    {
        if (Busy) return;
        Reset();
        var left = Left.Trim().Trim('"');
        var right = Right.Trim().Trim('"');
        if (left.Length == 0 || (Packages && right.Length == 0)) { Error = "请选择所需文件"; return; }
        bool pack = Packages;
        cancellation = new();
        var token = cancellation.Token;
        job = Task.Run(() => Read(pack, left, right, token));
        Stamp = new();
    }
    public void Cancel() => cancellation?.Cancel();
    public void Save(string file)
    {
        if (Busy || snapshot is not { } data) return;
        Error = Status = "";
        int index = Selected;
        int? baseline = Baseline;
        job = Task.Run(() =>
        {
            try
            {
                if (data.Packages is { } diff) diff.Export(file, index);
                else data.A!.Export(file, index, data.B, baseline);
                return new Result(Output: Path.GetFileName(file));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { return new Result(Error: ex.Message); }
        });
        Stamp = new();
    }
    public bool Poll()
    {
        if (job is not { IsCompleted: true }) return false;
        var answer = job.GetAwaiter().GetResult();
        job = null;
        bool cancelled = cancellation?.IsCancellationRequested == true;
        cancellation?.Dispose();
        cancellation = null;
        Stamp = new();
        if (cancelled) Error = "已取消读取";
        else if (answer.Error != null) Error = answer.Error.ReplaceLineEndings(" ");
        else if (answer.Output != null) Status = "已新建报告  " + answer.Output;
        else
        {
            snapshot = answer.Data!;
            Select(0);
            Show(0);
        }
        return true;
    }
    public string Caption(int index) => snapshot!.Packages?.Caption(index) ?? snapshot.A!.Caption(index);
    public void SetQuery(string text)
    {
        if (Busy || text == Query) return;
        Query = text;
        ClearMatch();
    }

    private void ClearMatch()
    {
        Miss = "";
        MatchedLine = -1;
        lastFile = -1;
    }

    public void Locate(bool detail)
    {
        if (snapshot is not { } data || Busy || string.IsNullOrWhiteSpace(Query)) return;
        string term = Query.Trim();
        Stamp = new();
        if (detail)
        {
            int start = MatchedLine < 0 ? Offset * Lines : MatchedLine + 1;
            ClearMatch();
            for (int n = 0; n < Text.Length; n++)
            {
                int line = (start + n) % Text.Length;
                if (!Text[line].Contains(term, StringComparison.OrdinalIgnoreCase)) continue;
                MatchedLine = line;
                Offset = line / Lines;
                return;
            }
            Miss = "当前详情中未找到，已保留原位置。";
            return;
        }

        int priorFile = lastFile;
        ClearMatch();
        int index = -1;
        if (data.Packages is { } pack)
        {
            term = term.Replace('\\', '/');
            for (int n = 0; n < Count; ++n)
            {
                int next = (priorFile + 1 + n) % Count;
                if (!pack.Changes[next].File.Contains(term, StringComparison.OrdinalIgnoreCase)) continue;
                index = next;
                break;
            }
        }
        else
        {
            if (term.StartsWith('#')) term = term[1..].TrimStart();
            if (!ulong.TryParse(term, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out ulong number) || number == 0)
            {
                Miss = "请输入正整数循环号，例如 #69。";
                return;
            }
            index = data.A!.FindLoop(number);
        }
        if (index < 0)
        {
            Miss = Packages ? "没有匹配的文件，已保留原位置。" : "这份记录没有该循环，已保留原位置。";
            return;
        }
        if (!Entries.Contains(index))
        {
            Filter = 0;
            Entries = Enumerable.Range(0, Count).ToArray();
        }
        Open(index);
        if (Packages) lastFile = index;
    }

    public string LineText(int line)
    {
        string value = Text[line];
        if (line != MatchedLine || value.Length <= 1100) return value;
        int start = value.IndexOf(Query.Trim(), StringComparison.OrdinalIgnoreCase) - 80;
        if (start <= 0) return value;
        if (char.IsLowSurrogate(value[start])) --start;
        return "…" + value[start..];
    }

    public void Select(int filter)
    {
        if (!Ready || (uint)filter >= Filters.Length) return;
        Filter = filter;
        Entries = snapshot!.Packages?.Select((PackageFilter)filter) ?? snapshot.A!.Select((ProfileFilter)filter);
        Page = 0;
        Stamp = new();
        if (Entries.Length > 0) Open(Entries[0]);
        else Show(0);
    }
    public void Open(int index)
    {
        if ((uint)index >= Count) return;
        Selected = index;
        int row = Array.IndexOf(Entries, index);
        if (row >= 0) Page = row / Rows;
        Show(Section is 0 || (Packages && Section == 2) ? 1 : Section);
    }
    public void Move(int start, bool sheet)
    {
        ClearMatch();
        if (sheet) Offset = Math.Clamp(start, 0, Sheets - 1);
        else Page = Math.Clamp(start, 0, Pages - 1);
        Stamp = new();
    }
    public void Pin()
    {
        if (snapshot?.A is not { } trace || Count == 0) return;
        int anchor = trace.ResourceAnchor(Selected);
        Baseline = Baseline == anchor || anchor < 0 ? null : anchor;
        Show(2);
    }
    public void Show(int section)
    {
        if (snapshot is not { } data || (uint)section >= Sections.Length || section > 0 && Count == 0 ||
            (section == 3 && !Pair)) return;
        ClearMatch();
        Section = section;
        Offset = 0;
        Stamp = new();
        Text = data.Packages is { } pack
            ? section switch { 1 => pack.Detail(Selected), 2 => pack.Modules(), _ => pack.Overview() }
            : section switch
            {
                1 => data.A!.Detail(Selected),
                2 => data.A!.ResourcesAt(Selected, Baseline),
                3 => data.A!.CompareAt(data.B!, Selected),
                _ => data.A!.Overview()
            };
    }
}
