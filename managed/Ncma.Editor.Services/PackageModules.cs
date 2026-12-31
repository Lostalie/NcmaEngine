using Ncma.Application;
using Ncma.Export;

namespace Ncma.Editor.Services;

public sealed partial class PackageReview
{
    private List<ModuleFootprint> BuildModules()
    {
        var selected = manifest.Modules.Select(m => m.Split(':')[0]).ToHashSet(StringComparer.Ordinal);
        string[] known = [RuntimePhysicsPlan.Box2DPlugin, RuntimePhysicsPlan.JoltPlugin, RuntimeRenderPlan.FlatPlugin,
            RuntimeRenderPlan.ScenePlugin, "game.network"];
        List<ModuleFootprint> result = [];
        foreach (var id in selected.Concat(known).Concat(requests.Keys).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal))
        {
            bool enabled = selected.Contains(id);
            bool? wanted = requests.TryGetValue(id, out var desired) ? desired : null;
            uint bit = id switch { RuntimePhysicsPlan.Box2DPlugin => 1, RuntimePhysicsPlan.JoltPlugin => 2, _ => 0 };
            bool rendering = id is RuntimeRenderPlan.FlatPlugin or RuntimeRenderPlan.ScenePlugin;
            string file = bit != 0 ? SolverPackagingRules.Library :
                rendering ? "plugins/NcmaRenderer.dll" : "Ncma.Plugin." + id + ".Runtime.dll";
            bool present = files.ContainsKey(file);
            string[] rows = manifest.Modules.Where(m => m.StartsWith(id + ":", StringComparison.Ordinal)).ToArray();
            string[] moduleUnits = rows.Where(units.ContainsKey).Select(m => units[m]).Distinct().ToArray();
            bool? bundled = !present ? false : bit != 0 && selection != null ? (selection.Binary & bit) != 0 :
                bit != 0 && !enabled ? null : true;
            bool? observed = launch == null ? null : bit != 0 ? (compiled & bit) != 0 && native.Contains("NcmaPhysics.dll") :
                rendering ? native.Contains("NcmaRenderer.dll") : managed.Contains(Path.GetFileNameWithoutExtension(file));
            bool? running = launch == null ? null : bit != 0 ? (active & bit) != 0 :
                rendering ? enabled && observed == true : null;
            bool excluded = !enabled && bundled == false && inspected && archiveSize.HasValue && launch != null &&
                scopes.Contains("退出前") && observed == false && bit != 0 && selection != null &&
                (selection.Binary == 0 || selection.Proof != null) && compiled == selection.Binary;
            if (enabled && (bundled == false || !present)) throw new InvalidDataException("package_missing_module:" + id);
            string status = !inspected ? "编译未知" : bundled == false ? "未参与" : bit != 0 && selection?.Proof != null ?
                "SDK 独立预编译" : rendering || bit != 0 ? "SDK 共享预编译" : "已安装预编译";
            List<string> why = [];
            List<string> related = [];
            if (bit != 0)
            {
                string name = bit == 1 ? "Box2D" : "Jolt";
                string notice = bit == 1 ? SolverPackagingRules.BoxLicense : SolverPackagingRules.JoltLicense;
                if (files.ContainsKey(notice))
                {
                    related.Add(notice);
                    Reason(notice, $"{id} → {RuntimePhysicsPlan.SharedUnit} → {name} 许可");
                }
                if (present && bundled != false)
                {
                    string source = selection?.Source ?? "SDK";
                    string path = $"{id} → {RuntimePhysicsPlan.SharedUnit} → {source}";
                    if (!enabled) path += selection?.Reason == "shared_box2d_jolt_binary" ?
                        " · shared_box2d_jolt_binary，未选功能仍随库发布" : " · 缺少独立链接证明";
                    why.Add(path);
                    Reason(file, path);
                }
                if (excluded) why.Add("构建、许可、ZIP、解压及运行库能力均已核对，已排除");
                else if (!enabled && bundled == false) why.Add("目录中未见该实现，缺少完整排除证明");
                if (observed == true && running != true) why.Add("进程已加载实现，采样时未观察到求解器激活");
            }
            else if (rendering)
            {
                string message = $"{id} → {units.Values.FirstOrDefault(u => u is RuntimeRenderPlan.SharedUnit or "ncma.render.vulkan" or "ncma.render.opengl") ?? RuntimeRenderPlan.SharedUnit} → {file} · " +
                    (enabled ? "视图已选" : "当前后端共用文件，未选视图仍在库内");
                Reason(file, message);
                why.Add(message);
            }
            else if (present)
            {
                foreach (var unit in moduleUnits)
                {
                    string message = $"{id} → {unit} → {file}";
                    Reason(file, message);
                    why.Add(message);
                }
                string notice = $"licenses/notice-{id}.txt";
                if (files.ContainsKey(notice)) { related.Add(notice); Reason(notice, id + " → 运行库许可"); }
            }
            if (present && bundled != false) related.Add(file);
            foreach (var unit in moduleUnits) if (present && bundled != false) Edge(unit, file, "预编译库");
            string license = $"licenses/plugin-{id}.txt";
            if (files.ContainsKey(license)) { related.Add(license); Reason(license, id + " → 开发层插件许可"); }
            var declared = moduleUnits.SelectMany(m => registrations.GetValueOrDefault(m) ?? []).Distinct().ToArray();
            string registration = !inspected ? "未知" : declared.Length == 0 ? "无独立贡献类型" :
                string.Join(" / ", declared.Select(n => $"{n} · {(launch == null ? "注册未知" : types.Contains(n) ? "已注册" : "注册表未见")}"));
            result.Add(new(id, wanted, enabled, running, registration, status, bundled, observed, related.ToArray(), why.ToArray(), excluded));
        }
        return result;
    }

    private string Category(string path, string? resource) => path switch
    {
        GamePayload.IndexName => "交付索引",
        GameContent.FileName or "assets/packages.index" => "运行清单",
        _ when path.StartsWith("licenses/", StringComparison.Ordinal) => "许可",
        _ when runtimeFiles.Contains(path) => ".NET 运行时",
        _ when path.StartsWith("plugins/", StringComparison.Ordinal) => "原生库",
        _ when path.StartsWith("assets/shaders/", StringComparison.Ordinal) ||
            path.StartsWith("assets/postprocess/", StringComparison.Ordinal) ||
            path.StartsWith("assets/shadows/", StringComparison.Ordinal) => "着色器",
        _ when resource == "Font" => "字体",
        _ when resource == "Audio" => "音频",
        _ when resource == "Ui" => "界面与内嵌字体",
        _ when path.StartsWith("assets/", StringComparison.Ordinal) || path.StartsWith("scenes/", StringComparison.Ordinal) => "游戏内容",
        "NcmaPlayer.exe" => "启动器",
        _ when path.EndsWith(".json", StringComparison.Ordinal) => "运行清单",
        _ when path.StartsWith("Ncma", StringComparison.Ordinal) || path == "Game.Logic.dll" => "托管程序集",
        _ => "来源待核"
    };

    private List<PackageItem> DescribeFiles()
    {
        var byContent = files.Values.GroupBy(x => x.Sha256).ToDictionary(g => g.Key, g => g.Select(f => f.Path).Order().ToArray());
        var resources = manifest.Resources.ToLookup(r => r.File);
        List<PackageItem> result = [];
        foreach (var f in files.Values.OrderByDescending(f => f.Size).ThenBy(f => f.Path, StringComparer.Ordinal))
        {
            var items = resources[f.Path];
            string category = Category(f.Path, items.FirstOrDefault()?.Kind);
            foreach (var r in items) Reason(f.Path, $"{Summary.Profile} → {r.Kind} / {r.Key}");
            string? retained = f.Path switch
            {
                GamePayload.IndexName => "目录封存索引，单列自身字节",
                GameContent.FileName => "发布配置、运行模块、内容与关卡清单",
                "assets/packages.index" => "运行资源分卷目录",
                "plugins/glfw3.dll" => "窗口 → NcmaPlatform → GLFW",
                "plugins/NcmaPlatform.dll" => "Windows 窗口、事件与输入",
                "plugins/NcmaText.dll" => "界面字体 → 字形栅格化",
                "plugins/NcmaAnimationKernel.dll" => "场景 → 蒙皮角色 → 姿势计算",
                "Game.Logic.dll" => "本次编译 → 关卡脚本与生成根",
                "NcmaPlayer.dll" => "本次编译 → 正式宿主与固定游戏入口",
                "NcmaPlayer.exe" => "win-x64 → .NET apphost",
                _ when category == "着色器" => $"DX11 → {manifest.Display.View} → " +
                    (f.Path.Contains("/shadows/") ? "高质量阴影" : f.Path.Contains("/postprocess/") ? "后处理" :
                    f.Path.Contains("Flat2D") ? "界面" : "场景与所需变体"),
                _ when category == ".NET 运行时" => Summary.Mode + " → .NET win-x64 运行文件",
                _ when category == "托管程序集" && !reasons.ContainsKey(f.Path) => "Player → 托管公共依赖及传递引用",
                _ => null
            };
            if (retained != null) Reason(f.Path, retained);
            if (!reasons.ContainsKey(f.Path)) Reason(f.Path, $"{Summary.Profile} → {category} · 无更细来源");
            var duplicates = byContent[f.Sha256];
            result.Add(new(f.Path, category, f.Size, f.Sha256, archiveSize.HasValue ? sizes[f.Path] : null,
                reasons[f.Path].Distinct().ToArray(), duplicates.Length < 2 ? [] :
                    duplicates.Where(p => p != f.Path).Take(32).ToArray()));
        }
        return result;
    }
}
