namespace Ncma.Editor.Services;

public sealed partial class PerformanceTrace
{
    // Draws belong to the pre-switch scene. The end-of-loop memory snapshot can
    // already belong to the next scene, even when both use the same DX11 device.
    private void AddSubmission(List<string> lines, int index, ResourcePoint snapshot)
    {
        var f = Frames[index];
        if (f.View?.Ui is { } ui)
        {
            var previous = index > 0 && Frames[index - 1].Loop.Sequence + 1 == f.Loop.Sequence ? Frames[index - 1].View : null;
            string passes = previous?.Ui == ui && f.View.LayoutPasses >= previous.LayoutPasses
                ? (f.View.LayoutPasses - previous.LayoutPasses).ToString()! : "未知";
            string revision = previous?.Ui != ui ? "新实例或上帧未知" :
                previous.UiRevision == f.View.UiRevision ? "修订未变" : "修订变化";
            lines.Add($"UI {ui:N}  {revision}  布局增加 {passes} 次  本帧上传 {f.Presentation?.Counters?.UiUploadedBytes.ToString() ?? "未知"} B");
        }
        if (f.View?.Scene is { } scene)
        {
            lines.Add($"实际提交 {f.SourceLevel}.{f.SourceGeneration}  渲染帧 {scene.Frame}  缓存 {f.View.Cache}  省略 {scene.Omitted} 个绘制区间");
            var assets = snapshot;
            if (assets.CacheGeneration != f.View.Cache)
            {
                int old = index > 0 ? ResourceAnchor(index - 1) : -1;
                assets = old < 0 ? Header.Ready : Frames[old].Memory;
            }
            foreach (var draw in scene.Draws)
            {
                string pass = draw.Shadow ? "阴影" : "主视图";
                lines.Add($"{pass}  对象 {draw.Object:N}  {(draw.Skinned ? "蒙皮" : "网格")} {draw.Mesh:N} v{draw.Revision}  内容 {draw.Hash[..16]}");
                lines.Add($"  材质集 {draw.Set:N}  槽 {draw.Slot}  实际材质 {draw.Material:N}  缓存条目 {draw.MaterialEntry}");
                if (assets?.CacheGeneration != f.View.Cache) { lines.Add("  无对应缓存快照"); continue; }
                var material = Array.Find(assets.Assets, a => a.Created == draw.MaterialEntry && a.Asset == draw.Material && a.Kind == "material");
                if (material.Asset == Guid.Empty) { lines.Add("  快照中无此材质"); continue; }
                foreach (ulong id in material.Textures ?? [])
                {
                    var texture = Array.Find(assets.Assets, a => a.Created == id && a.Kind == "texture");
                    lines.Add(texture.Asset == Guid.Empty ? $"  纹理条目 {id} 未采到" :
                        $"  纹理 {texture.Asset:N} v{texture.Revision}  内容 {(texture.Content ?? texture.Hash)[..16]}  {texture.Bytes} B");
                }
            }
        }

        if (snapshot.Assets.Length == 0 || snapshot.CacheGeneration == 0) return;
        // Search once by cache-local creation ID. Report observed submissions,
        // never substitute an acquisition or a missing draw for actual GPU use.
        var last = new Dictionary<ulong, ulong>();
        var meshes = snapshot.Assets.Where(a => a.Kind == "mesh")
            .ToLookup(a => (a.Asset, a.Revision, a.Content));
        for (int i = index; i >= 0; --i)
        {
            if (Frames[i].View is not { } view || view.Cache != snapshot.CacheGeneration || view.Scene == null) continue;
            ulong loop = Frames[i].Loop.Sequence;
            foreach (var draw in view.Scene.Draws)
            {
                last.TryAdd(draw.MaterialEntry, loop);
                if (draw.Skinned) continue;
                foreach (var entry in meshes[(draw.Mesh, draw.Revision, draw.Hash)]) last.TryAdd(entry.Created, loop);
            }
        }
        foreach (var a in snapshot.Assets)
        {
            if (a.Textures == null || !last.TryGetValue(a.Created, out ulong loop)) continue;
            foreach (ulong id in a.Textures) last[id] = Math.Max(last.GetValueOrDefault(id), loop);
        }
        lines.Add("最近观察到的绘制提交（纹理按材质依赖关联，未观察到不代表未使用）");
        foreach (var a in snapshot.Assets)
            lines.Add($"  条目 {a.Created}  {a.Kind}  {a.Asset:N}  {(last.TryGetValue(a.Created, out var loop) ? $"循环 #{loop}" : "未知")}  内容 {a.Content?[..16] ?? "未知"}");
    }
}
