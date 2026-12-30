using System.Text.Json;
using Ncma.Application;
using Ncma.Export;

namespace Ncma.Editor.Services;

public enum PackageFilter { All, Changed, Added, Removed, Identical, Duplicates, Native, Content, Licenses }
public sealed class PackageComparison
{
    public PackageReview A { get; }
    public PackageReview B { get; }
    public IReadOnlyList<PackageDelta> Changes { get; }
    public long Delta => B.Summary.Bytes - A.Summary.Bytes;
    public long? ArchiveDelta => B.Summary.ZipBytes - A.Summary.ZipBytes;
    public bool SameDelivery { get; }
    public bool SameContent { get; }
    private readonly Dictionary<string, PackageItem> before, after;

    public PackageComparison(PackageReview baseline, PackageReview candidate)
    {
        A = baseline;
        B = candidate;
        before = A.Files.ToDictionary(f => f.Path, StringComparer.Ordinal);
        after = B.Files.ToDictionary(f => f.Path, StringComparer.Ordinal);
        var list = new List<PackageDelta>();
        foreach (string file in before.Keys.Union(after.Keys, StringComparer.Ordinal))
        {
            var a = before.GetValueOrDefault(file);
            var b = after.GetValueOrDefault(file);
            string status = a == null ? "新增" : b == null ? "移除" : a.Sha256 == b.Sha256 ? "相同" : "变化";
            list.Add(new(file, status, a?.Bytes, b?.Bytes, (b?.Bytes ?? 0) - (a?.Bytes ?? 0),
                A.Summary.ZipBytes.HasValue && B.Summary.ZipBytes.HasValue ?
                    (b?.CompressedBytes ?? 0) - (a?.CompressedBytes ?? 0) : null, a?.Sha256, b?.Sha256));
        }
        Changes = list.OrderByDescending(d => Math.Abs(d.Delta)).ThenBy(d => d.File, StringComparer.Ordinal).ToArray();
        if (Changes.Sum(d => d.Delta) != Delta) throw new InvalidDataException("package_delta_total");
        SameDelivery = A.Summary.Mode == B.Summary.Mode && A.Summary.Purpose == B.Summary.Purpose;
        SameContent = A.Summary.Project == B.Summary.Project && A.Summary.Profile == B.Summary.Profile &&
            A.Summary.Required == B.Summary.Required && A.ComparableContent == B.ComparableContent &&
            A.ComparableContent != null && Changes.Where(d => d.File.StartsWith("assets/", StringComparison.Ordinal) ||
                d.File.StartsWith("scenes/", StringComparison.Ordinal)).All(d => d.State == "相同");
    }

    public int[] Select(PackageFilter filter)
    {
        return Enumerable.Range(0, Changes.Count).Where(i =>
        {
            var d = Changes[i];
            var x = before.GetValueOrDefault(d.File);
            var y = after.GetValueOrDefault(d.File);
            string kind = (x ?? y)!.Category;
            return filter switch
            {
                PackageFilter.All => true, PackageFilter.Changed => d.State == "变化",
                PackageFilter.Added => d.State == "新增", PackageFilter.Removed => d.State == "移除",
                PackageFilter.Identical => d.State == "相同",
                PackageFilter.Duplicates => x?.Duplicates.Length > 0 || y?.Duplicates.Length > 0,
                PackageFilter.Native => kind == "原生库", PackageFilter.Licenses => kind == "许可",
                PackageFilter.Content => d.File.StartsWith("assets/", StringComparison.Ordinal) ||
                    d.File.StartsWith("scenes/", StringComparison.Ordinal), _ => false
            };
        }).ToArray();
    }
    private static string Bytes(long? n) => n.HasValue ? $"{n:N0} B" : "未知";
    private static string Fact(bool? value) => value.HasValue ? value.Value ? "是" : "否" : "未知";
    public string Caption(int index)
    {
        var d = Changes[index];
        return $"{d.State}  {d.Delta:+#,0;-#,0;0} B   {d.File}";
    }
    public string[] Overview()
    {
        List<string> list =
        [
            $"目录差 (B - A)  {Bytes(Delta)}   ZIP 差 {Bytes(ArchiveDelta)}",
            $"内容及配置匹配 {Fact(SameContent)}   运行时与发布目的匹配 {Fact(SameDelivery)}",
            SameDelivery && SameContent ? "仅报告已核对的大小差，耗时与运行内存另测。" : "仅展示差异，内容或交付条件无法匹配。",
            string.Join("    ", Changes.GroupBy(d => d.State).Select(g => $"{g.Key} {g.Count()} 项"))
        ];
        foreach (var (side, review) in new[] { ("A", A), ("B", B) })
        {
            var s = review.Summary;
            list.Add($"{side}  {s.Profile} · {s.Mode} · {s.Purpose}  {s.Files} 文件  {Bytes(s.Bytes)}");
            list.Add($"  清单自身 {Bytes(s.IndexBytes)}  ZIP {Bytes(s.ZipBytes)}  解压 {Bytes(s.ExpandedBytes)}");
            list.Add($"  构建任务 {s.Job?.ToString("N") ?? "未知"}  试运行至退出 {s.LaunchMs?.ToString() ?? "未知"} ms");
            list.Add($"  成品 {s.Product}");
            list.Add($"  计划 {s.Plan}");
            list.Add($"  物理需要 {s.Required}  运行库能力 {s.Binary?.ToString() ?? "未知"}  已激活 {s.Active?.ToString() ?? "未知"}  平面步 {s.PlaneSteps?.ToString() ?? "未知"}");
            list.Add($"  采样 {string.Join(" → ", s.Coverage.Take(12))}");
            foreach (var gap in review.Gaps) list.Add("  缺测 · " + gap);
        }
        foreach (var category in A.Files.Concat(B.Files).Select(f => f.Category).Distinct().Order())
        {
            long a = A.Files.Where(f => f.Category == category).Sum(f => f.Bytes);
            long b = B.Files.Where(f => f.Category == category).Sum(f => f.Bytes);
            list.Add($"{category}  {Bytes(a)} → {Bytes(b)}  差 {Bytes(b - a)}");
        }
        return list.ToArray();
    }
    private static IEnumerable<string> Module(string side, ModuleFootprint m)
    {
        yield return $"{side}  {m.Id}  项目请求 {Fact(m.Requested)}  发布选入 {Fact(m.Selected)}  激活 {Fact(m.Active)}";
        yield return $"  注册 {m.Registration}  构建 {m.Build}  入包 {Fact(m.Packaged)}  加载 {Fact(m.Loaded)}";
        foreach (var reason in m.Reasons) yield return "  " + reason;
    }
    public string[] Modules()
    {
        List<string> result = ["共享库的加载记录不能单独证明求解器执行。激活来自进程报告。"];
        foreach (var id in A.Plugins.Concat(B.Plugins).Select(m => m.Id).Distinct().Order())
        {
            foreach (var (side, review) in new[] { ("A", A), ("B", B) })
            {
                if (review.Plugins.SingleOrDefault(m => m.Id == id) is { } row) result.AddRange(Module(side, row));
            }
        }
        foreach (var (side, r) in new[] { ("A", A), ("B", B) })
        {
            result.Add($"{side}  生成根 {r.GeneratedTypes.Count}  实测注册 {r.Summary.RegisteredTypes.Length}");
            for (int i = 0; i < r.SceneTypes.Count; i++)
                result.Add($"  场景 {i + 1}  " + string.Join(" / ", r.SceneTypes[i]));
            result.Add("  已加载原生  " + string.Join(" / ", r.Summary.Native));
            result.Add("  已加载托管  " + string.Join(" / ", r.Summary.Managed));
        }
        return result.ToArray();
    }
    public string[] Detail(int index)
    {
        var d = Changes[index];
        List<string> result = [Caption(index), $"目录 {Bytes(d.Before)} → {Bytes(d.After)}   ZIP 条目差 {Bytes(d.ZipEntryDelta)}"];
        void Side(string side, PackageReview r, PackageItem? item)
        {
            if (item == null) { result.Add($"{side}  文件不存在"); return; }
            result.Add($"{side}  {item.Category}   {Bytes(item.Bytes)}  ZIP 条目 {Bytes(item.CompressedBytes)}");
            result.Add("  SHA-256  " + item.Sha256);
            result.AddRange(item.Reasons.Select(x => "  " + x));
            foreach (string twin in item.Duplicates) result.Add("  相同内容  " + twin);
            foreach (var m in r.Plugins.Where(m => m.Files.Contains(item.Path) ||
                item.Path == SolverPackagingRules.Library && m.Id.StartsWith("ncma.physics.", StringComparison.Ordinal)))
                result.AddRange(Module(side, m));
            if (r.Link is { } proof && item.Path == SolverPackagingRules.Library)
            {
                result.Add($"  {proof.Compiler} / {proof.Configuration}  {proof.Implementation} → {proof.Solver}  ABI 1.{proof.Minor}");
                result.Add("  链接映射 " + proof.MapSha256);
                result.Add("  静态库 " + proof.LibrarySha256);
            }
            foreach (var asset in r.Assets.Where(a => a.Container == item.Path))
                result.Add($"  {asset.Kind} {asset.Asset:N} v{asset.Generation}  文件偏移 {asset.Offset}  {asset.Bytes} B");
            var parents = r.Dependencies.ToLookup(e => e.Dependency, StringComparer.Ordinal);
            var pending = new Queue<string>();
            pending.Enqueue(item.Path);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int edges = 0;
            while (pending.TryDequeue(out string? name))
            {
                if (!seen.Add(name)) continue;
                foreach (var edge in parents[name])
                {
                    if (++edges > 512) { result.Add("  引用过多，其余见 JSON 依赖表"); return; }
                    result.Add($"  {edge.Consumer} → {edge.Dependency}  ·  {edge.Reason}");
                    pending.Enqueue(edge.Consumer);
                }
            }
        }
        Side("A", A, before.GetValueOrDefault(d.File));
        Side("B", B, after.GetValueOrDefault(d.File));
        return result.ToArray();
    }

    public void Export(string file, int selected = 0) =>
        OfflineDiagnosis.Write(file, new { format = "ncma.package-review", version = 1, A, B, Changes, Delta, ArchiveDelta, SameContent, SameDelivery },
            "包体对比", Overview().Concat(Modules()).Concat(Detail(selected)).Concat(Changes.Select((_, i) => Caption(i))));
}
