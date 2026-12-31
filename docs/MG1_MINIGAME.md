# MG.1 · 从 Flat2D 项目构建小游戏

**2026-12-31 · 本机开发版。** 微信优先，抖音与快手共用同一份项目输入。已验证编辑器使用的构建服务和命令行，未在桌面逐项点击 MG.1 菜单，也未上传或提交审核。[MG.0](MG0_MINIGAME.md) 的官方工具记录只覆盖当时的包。快手客户端验收延期。

## 从编辑器使用

1. 在 Windows 引擎源码工作区准备 .NET SDK、Node、npm 和 PowerShell 7.2 以上。实测 SDK 9.0.315、Mono browser-wasm 8.0.28 和 Node 24.13.0。使用 PowerShell 7 执行 `.\scripts\Configure-MG1.ps1`，在 `out/mg1/toolchain.json` 记录当前 shell 路径与摘要。更新 PowerShell 后重新执行。工具链配置只留在本机。
2. 编辑器构建默认离线。已有 [MG.0 构建](MG0_MINIGAME.md#复建和验收)的 npm 和 NuGet 缓存可复用。新工作站可先运行 MG.0，或按下文导出输入后首次联网还原构建依赖。构建不会登录平台。
3. 从源码工作区运行本版编辑器。打开已保存的 v2 作者项目，选择「文件 → 构建设置」和 Release 配置，填写已有父目录下的新输出目录。小游戏目标留空使用微信、版本 1、进度格式 2。升级用配对的 [A](../tests/MG1/Console-A.ncexport) 和 [B](../tests/MG1/Console-B.ncexport)。把目标文件放在 Windows 配置目录外。
4. 选择「小游戏只读预检」。确认项目、目标、入口、脚本、逻辑尺寸、存档槽和摘要。只对可信代码选择「确认并离线构建小游戏」。也可仅导出构建输入交给本机脚本，输入目录含源码，不可上传。
5. 打包完成后分别选择 `wechat/`、`douyin/` 或 `kuaishou/` 作为平台工程根目录。`build.json` 留在外层。编辑器仅生成测试工程。预检识别 `platform` 值 `wechat`、`douyin`、`kuaishou` 或 `all`，使用 `renderer=MiniGameCanvas`。版本更新保持项目 ID 和数据槽，增加 `versionCode`。

## 命令行与复测

在仓库根目录运行。下例使用已有的 M14 工程、M15 本地还原源和本机工作负载。也可用已配置的本机 NuGet 源构建导出工具。每次使用新的成品目录，A 和 B 使用同一个作者项目。

```powershell
.\scripts\Configure-MG1.ps1
$examples = "$PWD\out\m14\main2\Release\examples"
$project = "$examples\Console\Relay.ncmaproject"
$local = "$PWD\out\mg1"
dotnet build managed/Ncma.MiniGame.Tool -c Release --artifacts-path "$local\host" --source "$PWD\out\m15\feed" -p:NuGetAudit=false
$tool = "$local\host\bin\Ncma.MiniGame.Tool\release\Ncma.MiniGame.Tool.dll"
$edition = 'A'
$spec = @($project,"tests/MG1/Console-$edition.ncexport","$local\Console-$edition")
dotnet $tool plan @spec
$approved = Read-Host '核对目标与源码后输入本次 Hash'
dotnet $tool build @spec $approved
```

把 `$edition` 改为 `'B'` 后重新生成 `$spec`，预检并按本次摘要构建。也可将 `build` 替换成 `stage`，然后运行 `.\scripts\Build-MG1.ps1 -Stage $spec[2] -ApprovedHash $approved -BuildName sample-A`。已缓存依赖时加 `-Offline`。两种路径的目标目录分别是新成品目录和构建输入目录，不能混用。

```powershell
node tests/MG1/export.test.mjs $tool $examples
node tests/MG1/minigame.test.mjs "$local\Console-A" "$local\Console-B"
```

使用 [MG.0 本机 Canvas 依赖](MG0_MINIGAME.md#可选的本机画面检查)时，可设置 `$env:MG1_RENDER='1'` 与 `$env:MG1_FONT='C:\Windows\Fonts\msyh.ttc'` 再执行第二条测试，截图在各版本的 `frames/`。测试字体和绘图库不会进入平台目录。

## 项目、宿主与存档

- [预检](../managed/Ncma.Editor.Services/MiniGameExport.cs)复用移动端的关卡、脚本、布局与资源捕获，仅支持中立 Flat2D、多关卡、无物理、共享固定界面和受支持的行为绑定。脚本与关卡来自实际项目。只读预检不运行脚本。更换目标、源码或输出位置需要重新核对。[构建服务](../managed/Ncma.Editor.Services/MiniGameBuild.cs)复核清单和逐文件摘要后再发布到新目录。
- [打包器](../scripts/Build-MG1.ps1)先[核对文件、摘要、数量和相对路径](../scripts/Verify-MG1.mjs)，只编译独立目录中的批准副本。项目 C# 和烘焙内容进入 [WASM 程序集](../platforms/MiniGame/Player/Player.cs)。主包负责画布、触控和能力检测。`engine/` 按 [Cocos Creator 微信分包思路](MG0_MINIGAME.md#构建与运行时)承载静态运行时、程序集、WAV 和许可。加载时核对内容摘要。微信和抖音使用 Brotli，快手使用原始 WASM。
- [Canvas 宿主](../platforms/MiniGame/Player/host.js)按窗口安全区缩放，转发触控、键盘、可见性和时钟。C# 决定命中、滑杆、菜单、存档和固定步。使用系统字体，声音通过宿主提供的音频接口播放。尚未承诺任意 UI、远程资源、联网、3D、物理或无 SIMD / 异常处理的客户端。
- 进度、常规备份、设置和脚本槽由 `ncma.mg1.<平台>.<项目>.<槽>` 隔离。MG.0 探针存档独立保留。包内序列化存档总长上限为 1 MiB，写后回读，不支持跨设备同步。抖音提供用户目录时轮转两份文件。升级在用户选择「继续」后执行，坏档、未来版本和写入失败停止操作并保留可恢复数据。

## 本机证据与边界

首轮 `out/mg1/test-A1` → `out/mg1/MG1-Console-B` 由编辑器共用的 `BuildMiniGame` 生成 B 版。项目 `921e2b21-dcbb-4921-af31-e391876a3352`，两个关卡、一个项目脚本、117 个界面元素，逻辑尺寸 960 × 540。Android 公共代码调整后，另在 `out/mg1/M15-final-A` → `out/mg1/M15-final-B` 重新构建和执行三端离线测试。结果见 `out/mg1/M15-final-tests.log`。下表为复测 B 版的本地目录字节数。

| 平台 | 主包 | 引擎分包 | 总计 |
| --- | ---: | ---: | ---: |
| 微信 | 12,999 | 2,378,347 | 2,391,346 |
| 抖音 | 12,943 | 2,378,347 | 2,391,290 |
| 快手 | 13,825 | 4,347,628 | 4,361,453 |

- Node 模拟宿主执行真实 WASM 和 C#。通过分包中断重试、姓名输入回调、提示音调用、触控取消、A → B 继续至 1 / 3、拒绝旧程序覆盖新档、错序重试、通关重启和新局确认。微信与快手另验坏档和配额失败。首轮离线画面与记录见 `out/mg1/MG1-Console-B-render.log` 和各自的 `frames/`。
- 独立微信副本 `MG1-Variant` 让原场景行为调用第二份 C# 脚本，画面文本出现测试标识。导出负例覆盖 3D、Android 目标、未知字段、旧摘要、源码改变、成品冲突、清单外脚本和文件被修改。
- 本机仍报告 IL2026、IL2070 裁剪警告。Node 模拟宿主还会报告 MIME 不匹配并回退到 ArrayBuffer 加载。三端 WASM 复测都已完成。模拟宿主替代平台 API，未测实际编译包体、网络下载、峰值内存、中文输入法、听感和触控延迟。微信模拟器、各端客户端、无 SIMD 或无异常处理时的可用方案须独立验证。
