# M14 · 在 Windows 上选择游戏的图形后端

**适用范围**　Windows x64 开发版、独立 Player、编辑器发起的候选包试跑和游戏导出。编辑器主窗口、内嵌 Play、材质预览和缩略图继续使用 DX11。每次试跑启动新进程。更换后端需要重新构建游戏。

[实施计划](M14_IMPLEMENTATION_PLAN.md) · [本机验证与限制](M14_VERIFICATION.md) · [架构](ARCHITECTURE.md#m14-图形后端) · [M12 样例](M12_WORKSPACE.md)

## 从本机样例开始

本机联合验证产物在 `out/m14/Windows-x64`。从源码自行构建时按[构建步骤](#准备构建环境)生成开发目录，再按[复验步骤](M14_VERIFICATION.md#复验步骤)创建样例与报告。下列目录属于本机交付，未随源码提交。

| 目的 | 入口与操作 |
| --- | --- |
| 直接试玩 | 从 `games` 选择 `Console` 或 `Guard`，再选 `DX11`、`Vulkan` 或 `OpenGL`。整包解压后无参数启动 `NcmaPlayer.exe`。六份 ZIP 均自带 .NET 运行时 |
| 修改工程 | 用 `editor/NcmaEngine.exe` 打开 `examples/Console/Relay.ncmaproject` 或 `examples/Guard/Relay.ncmaproject`。两个项目都提供下表中的三份发布配置。先复制到可写的开发目录，保留 `Guard/out/assets` 的已处理资源 |
| 对照画面 | 用桌面浏览器打开 `frames.html`。按相同回放时刻对照真实读回、差值与判据 |
| 查看成本 | 打开 `metrics.html`，选择样例、后端与回放阶段。到连续运行区点击「定位最低区间」查看低点。同目录的 `summary.json`、`runs.csv` 和 `runs.json` 可用于核对[实测结果](M14_VERIFICATION.md#最终复核) |
| 检查能力 | 在仓库的 Python 环境运行 `python -m ncma_tools.cli inspect .`，查看 `rendering` 的目标、画面模式与配方。该命令描述源码能力。实际开发包以 `development.json` 为准，显卡支持以目标 Player 的运行报告为准 |

`out/m14/NcmaEngine-M14-Windows-x64.zip` 内含开发宿主、SDK、两个可编辑工程、画面对照页和使用说明。六份成品 ZIP 与成本报告单独放在本机交付目录。报告包含本机构建路径，分发游戏时只需选择 `games` 中对应的 ZIP。

## 本机安装版

通过 `LaunchEditor.cmd` 或 `out\bin\NcmaEngine.exe` 启动。安装版使用独立的游戏 SDK，路径为 `out\game-sdk\M14-<提交短号>`。在「文件 → 构建设置」中将「可信 Windows 游戏 SDK」设为该目录的绝对路径。根目录包含 `ncma-game-sdk.json` 和 `backends`，三个后端共用这个入口。保留旧版 SDK 供旧工程使用。开发包仍按下文使用随包的 SDK。

编辑器更新与[延期验收](M14_VERIFICATION.md#延期处理记录)分开记录。试玩成品请完整解压对应游戏 ZIP，启动 `NcmaPlayer.exe`。

### Windows 编辑器日志与偏好

普通进程使用 `%LOCALAPPDATA%\NcmaEngine`，测试运行使用 `%TEMP%\NcmaEngine\EditorRuns`。Windows 将编辑器进程标为低完整性时，编辑器在首次写入前选用当前用户的 [LocalLow 已知文件夹](https://learn.microsoft.com/en-us/windows/win32/shell/knownfolderid)下的 `NcmaEngine`，将空编辑器、内置样例与临时测试分别放在 `Editor`、`Projects` 和 `EditorRuns`。低完整性进程的偏好与普通进程分开保存。已有配置不迁移，权限不变。

独立作者工程的状态仍放在工程内的 `out\user`。若目标目录无写权限，保留原始错误。Windows 的[完整性级别](https://learn.microsoft.com/en-us/windows/win32/secauthz/mandatory-integrity-control)会限制写入位置。该处理仅适用于编辑器，游戏存档与[延期的目标机试玩](M14_VERIFICATION.md#延期处理记录)仍按原规则验证。

## 从工程导出

1. 用 M14 开发版编辑器打开一个 v2 工程，保存文档。进入「文件 → 构建设置」，选择发布配置、入口、框架依赖或自包含。为各后端指定**不同的输出目录**，例如 `D:\Games\Guard-Vulkan`。目录应位于游戏工程、SDK 和离线包源之外。
2. 选择 `Direct3D11`、`Vulkan` 或 `OpenGL`，点击「只读预检」。核对画面模式、后端、配方和场景要求。修改草稿后，上一次试跑会标记为历史结果。界面中的选择只影响本次构建。若要长期保存，按下文为工程建立独立的发布配置。
3. 对原先绑定 `ncma.render.dx11` 的内置画面插件，改用 Vulkan 或 OpenGL 时先查看迁移提示，再选「确认仅为本次构建适配」。引擎在当前计划中映射模块，作者清单和工程文件保留原样。撤销适配或换目标后重新预检。第三方提供者、未知版本和冲突声明仍会被拒绝。
4. 将游戏 SDK 指向本次构建的 `sdk` 根目录或编辑器自带的 `tools\game-sdk`。选择自包含时还需同版本 win-x64 运行包，离线源填写存放 `.nupkg` 的目录。点击「审阅发布工具与离线依赖」，检查特性、程序摘要、图形文件、许可和运行组件。批准离线准备后，独立审阅本次编译与构建。
5. 看到“候选包”后选择「在目标后端试跑」。确认会执行候选包的游戏脚本。试跑使用独立预览进度，关窗后核对编辑器后端、游戏请求、实际设备、驱动、帧与模拟步。申请和确认相隔超过 60 秒时重新审阅。试跑期间可取消并等待退出。
6. 选择「审阅切换与启动验证」，检查输出目标和旧版本，再确认切换及两次启动。沿用 [Windows 发布事务](M9_WINDOWS.md)，可从「检查中断与恢复」查看失败和备份。选择「生成 ZIP 并解压核验」获得同一份游戏的归档。
7. 整个目录搬移后或解压到新目录后，双击根目录的 `NcmaPlayer.exe`。成品不接受附加参数。保留 `game.index.json`、`game.runtime.json`、`plugins`、`assets` 和许可证等原有文件。游戏进度跟随 ProjectId 和数据槽，改后端不会创建新存档身份。对比实验应使用隔离进度。

### 在工程内保留三套配置

在 `Settings/BuildProfiles` 复制 `Release.ncexport` 两次，为每份配置设置唯一的 `profileId`。只改下表中的字段并保留原文件其余内容。省略 `renderer` 时沿用 DX11。案例见[三份配置的生成与迁移测试](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.M14.cs)。

| 文件示例 | `profileId` | `renderer` | Windows 配方 |
| --- | --- | --- | --- |
| `Release.ncexport` | `release` | `Direct3D11` | `ncma.windows.dx11.v2` |
| `ReleaseVulkan.ncexport` | `release-vulkan` | `Vulkan` | `ncma.windows.vulkan.v1` |
| `ReleaseOpenGL.ncexport` | `release-opengl` | `OpenGL` | `ncma.windows.opengl.v1` |

新工程内置画面提供者使用 1.1.0 和 `ncma.render.view.v1`。1.0.0 和 `ncma.render.dx11` 的组合保留原语义。项目选用一个 `ncma.render.flat2d` 或 `ncma.render.scene-hud`，引擎再根据目标选择原生实现。高频操作使用已绑定的批量接口，后端无需在插件管理器启用。联网仍由可选开发层插件提供。

## 设备条件

| 后端 | 最低目标和检查 | 包内特有的内容 |
| --- | --- | --- |
| DX11 | Direct3D 11 硬件，FL 11.0 起 | DXBC，沿用 NCS1 和 NPH1，旧运行清单 1 / 2 |
| Vulkan | 1.2 起、Win32 表面、图形与呈现能力、交换链和所需格式，SPIR-V 1.5 | Vulkan 目标的 NCS2 和 NPH2、核定的 `vulkan-1.dll` 与 `VulkanRT-License.txt`，运行清单 3 / 4 |
| 桌面 OpenGL | 4.6 Core，上下文、SPIR-V 程序装入和特化能力 | OpenGL 目标的 NCS2 和 NPH2，运行清单 3 / 4。由系统与显卡驱动提供图形实现 |

上表列出可用格式。实际带入的程序取决于场景，只有使用相应后处理时才携带 NPH。3D 还要检查 HDR、深度和 sRGB 格式，环境材质需要立方体贴图，GPU 蒙皮需要计算支持。工具离线核对所有入包场景和明确的动态引用。目标设备会在初始化时再次核对能力。后端身份、程序或必要能力不匹配时停止启动，无自动后端降级。

### 诊断和恢复

- **没有实际设备**　先查看报告 `graphics.requested`、`compiled`、`actual`、`failedStage` 和 `guidance`。`build` 表示缺对应构建，`loader`、`module_identity` 或 `programs` 需要重新校验完整包。`vulkan_present_queue` 表示没有能向该窗口呈现的队列。确认驱动和设备，或取得单独验证过的另一版本。
- **已经开始绘制**　查看 `graphics.firstFault` 的操作、原生错误域、错误值及设备代次。重建前可拒绝并退出。确认后恢复同一后端，已提交的玩法状态保留，未完成的切关取消。帧计数在退出时满足 `submitted = presented + abandoned` 且 `pending = false`。不要把放弃帧算作呈现。
- **存档或日志无法创建**　正常启动使用 `%LOCALAPPDATA%\NcmaGames\<ProjectId无连字符>\<DataSlot>`，预览位于 `NcmaGames\Previews`。检查当前用户写入权限和目录状态。验收工具使用专属临时目录。不要把验收环境变量设为全局值。

## 准备构建环境

使用 Windows x64、PowerShell 7.3 或更新版、VS 2022 的 MSVC x64 与 CMake / Ninja 工具、引擎所需的 .NET 8 SDK、运行时及离线 NuGet 缓存。保留本仓库的 [M9 准备脚本](../scripts/Prepare-M9Windows.ps1)。自动验收还需 Python 3.10 或更新版和 NumPy 1.20 或更新版。默认 DX11 工程无需启用另外两个 CMake 目标。

为 M14 单独准备已审阅的离线工具目录，将 `NCMA_GRAPHICS_SDK` 指向它。本机使用 LunarG Vulkan SDK 1.4.370.0、匹配的 VulkanRT x64 加载器和 Khronos OpenGL 头文件。仓库不包含下载包。工具与目标产物的 SHA-256 记录在 `approval/cook.json` 和 `development.json`。

| 目录 | 所需内容 |
| --- | --- |
| `Include` | 对应 SDK 的 `vulkan` 及相关头文件，另备 `GL/glcorearb.h`、`KHR/khrplatform.h` |
| `Lib` | x64 的 `vulkan-1.lib` |
| `Bin` | `dxc.exe`、`dxcompiler.dll`、`spirv-cross.exe`、`spirv-val.exe`、`SPIRV-Tools-shared.dll`，以及 `glslang.exe`、`glslang.dll`、`SPIRV.dll`、`glslang-default-resource-limits.dll` 和工具自身运行依赖 |
| `Bin` 中的 Vulkan 文件 | 匹配 [GameGraphicsLink](../managed/Ncma.Application.Runtime/GameGraphicsLink.cs) 固定摘要的 `vulkan-1.dll` 与 `VulkanRT-License.txt`。开发机还需 `VK_LAYER_KHRONOS_validation` 清单和动态库，含同步验证所需依赖 |

直接运行开发版 Player 时默认开启 API 验证。DX11 需要调试层，OpenGL 需要调试上下文。Vulkan 需要 Khronos 验证层和同步检查。在本次 PowerShell 会话用 `VK_LAYER_PATH` 指向含验证层清单的目录。若只设置工具根目录而未能找到验证层，报告会显示 `graphics.failedStage` 为 `validation`，零帧、零模拟步退出。成品关闭 API 验证，离线编译器和验证层不随游戏分发。开发者可在 [CMake 目标](../engine/build/cmake/NcmaGraphics.cmake)检查窗口、原生链接和运行库复制。

### 构建并直接运行开发 Player

以下命令在仓库根目录执行。示例 `-Run` 和 `-Set` 应使用尚未占用的短名称。命令仅产生独立开发输出，不升级 `out\bin` 下的正式安装。

```powershell
$env:NCMA_GRAPHICS_SDK = 'D:\Tools\NcmaGraphics'
$env:VK_LAYER_PATH = Join-Path $env:NCMA_GRAPHICS_SDK 'Bin'
$Build = @{ Run='demo14'; Configuration='Release'; Set='dev' }
.\scripts\Build-M14Windows.ps1 @Build -Stage All
$Root = Join-Path $PWD 'out\m14\demo14\Release\dev'
$Player = Join-Path $Root 'player'
& "$Player\NcmaPlayer.exe" --project "$Player\sample\sample.ncmaproject" --renderer vulkan --ticks 120 --max-runtime-seconds 30 --report "$Root\sample-vulkan.json"
```

开发参数分别是 `d3d11`、`vulkan`、`opengl`。示例含帧数上限，可去掉 `--ticks` 和运行时限进行交互。编辑器入口为同一输出中的 `editor\NcmaEngine.exe`。独立游戏 SDK 根目录为 `sdk`，DX11 使用根清单，其他目标位于 `backends\Vulkan` 和 `backends\OpenGL`。开发版 Player 可以选择同目录下的候选实现，导出的每个游戏进程只绑定一个。

构建可拆成 `Prepare`、`Cook`、`Package` 三步。额外后端默认成对构建，也可在构建脚本指定 `-Backends Vulkan` 或 `-Backends OpenGL`。每个目标从同一套 HLSL 出发，DXC 生成 Vulkan 目标程序，OpenGL 再经 SPIRV-Cross 和 glslang 生成独立环境的程序。`spirv-val` 分别验证两个环境。OpenGL 的离线 SPIR-V 环境标识 `opengl4.5` 与运行时要求的 4.6 Core 上下文是两个不同条件。只有构建端接触源码。第一次构建和暖构建逐文件相符，生成的 `PortablePrograms.h` 供对应原生模块核对程序组合。

首次开发后可按[复验步骤](M14_VERIFICATION.md#复验步骤)核对六个组合。未编入的后端在开发 Player 中以退出码 7 拒绝，启动前没有模拟步。
