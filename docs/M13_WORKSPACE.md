# M13 · 性能诊断与按需打包

[实施计划](M13_IMPLEMENTATION_PLAN.md) · [实验预算](M13_BUDGETS.md) · [M13c 优化实测](M13_OPTIMIZATION.md) · [M13b 验证记录](M13_VERIFICATION.md) · [两份示例的玩法](M12_WORKSPACE.md)

适用于 Windows x64 开发版。可以直接打开已有记录，不必打开原工程、启动游戏或加载项目脚本。生成记录、运行示例或测试导出时只使用可信的本地项目。正式游戏保持无参数入口。

使用 M13c 预览包时，先解压到可写的本地目录，打开根目录的 `index.html`。要查琥珀灯操作，在「工具 → 性能诊断」分别读取 `Diagnostics/Paced/Before.nctrace` 和 `After.nctrace`，定位到原始循环 `#75`。先看控制和进度提交的耗时，再对照下一次 Present 返回间隔。这两份带停顿的轨迹用于复查单次操作，汇总数据见[优化实测](M13_OPTIMIZATION.md)。

## 从一次重试找到慢帧

1. 在编辑器中结束未保存的脚本等创作操作，打开 **工具 → 性能诊断…**。用 **选择 A…** 打开 `retry.nctrace`，按 **读取并核对**。第一条路线建议选灯塔控制台。换成路灯守卫的 `continue.nctrace` 可查第一次有效命中。
2. 选 **重试**，按列表里的“重试完成”，切到 **帧与固定步**。核对关卡、代次、检查点 `amber`、对应的存档修订与已提交步。用 **前一帧**、**后一帧** 找上一次输入和下一次呈现。失焦和菜单期间可以没有新模拟步。追赶时一个循环内可能有多次提交。
3. 选 **最慢**，先看循环墙钟和各阶段。平台阶段包含窗口事件、回放注入和菜单输入。**写盘** 列出发生过设置或进度写入的帧。每类列出成功数、尝试数、编码字节、强制刷新、替换和解锁、其余准备与复核耗时。失败操作也计入。写入和换关是所在阶段的一部分，不能再加到循环耗时上。
4. 选 **命中** 或 **上传** 检查路灯守卫。在 **帧与固定步** 查看角色、物理批次和绘制计数，切到 **资源** 查看具体提交对象、网格修订、材质及其纹理、阴影和蒙皮信息。上传字节按可核实的计数器范围展示，多个对象共享的资源不能按绘制次数摊成每个对象的上传量。UI 同时显示实例、修订和布局次数。
5. 在 **资源** 中选中排空后的标题帧，点 **固定 / 取消快照**，再选后续同状态标题帧。核对设备、关卡状态和清单完整性。比对缓存内各资产的创建序号、最后获取、引用数和内容摘要。换关失败时看请求号、旧关卡或未发布候选、关闭尝试与剩余持有者。相同请求下一次尝试应从上一次的剩余项继续。
6. 用 **选择 B…** 加入同路线的另一次独立采集，重新读取，打开 **A / B 对齐**。核对首个不同事件、样本、结果与比较条件。不同源、不同驱动、不同初始进度、画面读回、缺测或结果不一致时保留差异，停止性能排名。时间戳只在同一进程内相减。
7. **导出 Markdown…** 或 **导出 JSON…** 将摘要、所选位置和对照保存为新文件，放在成品目录之外。报告可用于评审，交互式复查还要保留原始 `.nctrace`。保留构建与回放原件用于内部复查。不要分享私人存档、原始输入、工程路径、完整进程日志或构建任务目录。

### 直接跳到一条记录

- 输入循环号如 `69` 或 `#69`，点 **跳到循环**。按 A 记录的原始宿主循环号查找。列表下标、模拟步、GPU 渲染帧号各自独立。选中的循环在筛选范围外时，列表切回全部。输入错误、掉样或循环号越界时保留原位置。
- 在 **资源** 里输入对象 ID、网格摘要前缀或“同一状态”，点 **查找详情**。从当前分段开始跨段查找，匹配行标为黄色。再次点击跳到下一条匹配行，末尾回到开头。检索范围是当前选项卡的文字，不会改动帧和固定快照。
- **隐藏路径** 收起 A、B 文件框，保留当前详情和比较。点 **显示路径** 可再选文件。分享截图时还要核对工程名、资产标识和文件名等是否适合公开。

### 如何读时间线

| 数据 | 解读 |
| --- | --- |
| 宿主 | 单调时钟记录循环、呈现返回间隔、控制、限帧、平台、输入、模拟、呈现和恢复。帧上限不保证稳定刷新。暂停、失焦、最小化、菜单、切换和读回与游玩样本分开 |
| 模拟 | 帧内按步展开。检查提交标记、线程、调度和执行区间。失败的步不增加 tick。重叠任务的时长不能相加当作墙钟。物理批次区分准备、数值执行和可辨认的复制，合并提交的环节按实际范围显示 |
| DX11 | 整帧查询覆盖开始视图内工作到提交结束，不含 Present 等待和范围外的离屏工作。主提交、蒙皮和 UI 的区间可重叠。按设备代次、域、序号去重，延迟结果回到产生帧。尚未返回、失效、断开、失败和跳过各自保留。没有有效数据时没有 GPU 耗时结论 |
| 内存 | 私有内存、工作集、累计分配、托管堆、GC 已提交空间与碎片、程序集、加载上下文、句柄和音频缓冲分别查看。GPU 账本各域按逻辑占用计，部分范围重叠。未接入独立的物理显存读数 |
| 覆盖率 | 分位数取排序后第 `ceil(p × N)` 项。间断处重新累计连续超限长度。短段只报观察值。记录队列拥塞、文件预算、任务与资源清单截断均需结合缺失数判断 |

## 自己录一段开发版运行

下例在源码根目录使用已编译的 Release 开发宿主，以自带的无窗口示例录制 64 步。将 `Release` 换成 `Debug` 可复核调试版本。使用窗口和 DX11 时需准备匹配的原生模块与着色器，移除 `--headless`，指定 `--renderer d3d11`。无窗口模式没有 GPU 数据。

```powershell
$cfg = 'Release'
$base = Join-Path $PWD ("out\capture-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path "$base\sample" | Out-Null
Copy-Item -LiteralPath 'engine\assets\examples\player\sample.ncmaproject',
    'engine\assets\examples\player\start.ncmascene',
    "managed\Ncma.Gameplay.Sample\bin\$cfg\net8.0\Ncma.Gameplay.Sample.dll",
    "managed\Ncma.Gameplay.Sample\bin\$cfg\net8.0\Ncma.Gameplay.Sample.deps.json" -Destination "$base\sample"
$hostDll = "managed\Ncma.Player.App\bin\$cfg\net8.0\NcmaPlayer.dll"
dotnet $hostDll --project "$base\sample\sample.ncmaproject" --headless --ticks 64 --profile "$base\capture.nctrace" --report "$base\run.json"
if ($LASTEXITCODE) { throw "Capture failed. See $base\run.json" }
$reviewDll = "managed\Ncma.Editor.Services.Tests\bin\$cfg\net8.0\Ncma.Editor.Services.Tests.dll"
dotnet $reviewDll --m13-trace-review "$base\capture.nctrace" - "$base\review.json"
```

- `--profile` 默认关闭。文件名须以 `.nctrace` 结尾，父目录须存在。已有文件、重复参数或无效目标会被拒绝。普通录制没有受控重放的输入摘要、初始进度证明和实验预算，适合单次定位。比较优化时使用下文的固定路线。
- v1 记录以 `NCMATR01` 开头。上限为 32,768 个循环、128 MiB、每块 128 KiB。采集线程用非阻塞入队交付副本，后台线程顺序写出，退出时排空并封存。队列默认 256 条。超大单帧会留下缺口，后续可写帧仍会保留。相邻帧只有在世界、场景、设备和缓存匹配且绘制列表完全相同时才复用上一份列表。
- 查看 `run.json` 的退出码、`profile_incomplete` 或 `profile_write_failed` 与报告中的丢弃计数。丢样保留断点。中断造成的缺尾、长度不符、摘要不符、越界或不支持的版本会被拒绝。文件摘要只校验完整性，不能证明来源可信。
- 命令行复核用服务测试程序。`--m13-trace-review A.nctrace B.nctrace result.md` 支持第二项为 `-`，`--m13-package-review A目录 B目录 result.json` 要求两份成品。两种命令均按 `.md` 或 `.json` 选择格式，不覆盖原文件。

## 从一个文件核对发布包

打开 **构建设置 → 包体对比…**，或在性能诊断里按 **切到包体对比**。A 为基准，B 为候选。用按钮选择 `game.index.json`、构建任务生成的 `NcmaPlayer.zip`，或粘贴成品目录的绝对路径。

1. **汇总** 分开显示目录、ZIP 和解压副本，检查项目、配置、内容、目的与交付方式。字节差为 B 减 A。目录包括自身索引，ZIP 含压缩数据和容器开销。相同内容的多份实体文件仍实际占用空间，报告只对相同摘要做标记。
2. 在 **变化**、**移除**、**原生库** 或 **许可** 里选中文件，或输入 `NcmaPhysics.dll` 并按 **定位文件**。按相对路径查找，不区分字母大小写。再次点击可循环查找下一个匹配项。用 **文件来源** 核对 SHA-256、字节、引用链和共享原因。`.ncpak` 按容器计一次，各资源的偏移、长度和摘要用于追溯。自包含包会把运行库和许可指向已核对的 .NET 离线包成员，例如 `System.Net.NetworkInformation.dll`。网络插件 `game.network` 单独按清单、构建单元、文件和实际加载记录核实。
3. **模块** 区分请求、选择、注册、编译来源、随包、加载和运行。检查首次就绪、换关与退出前的覆盖范围。共享库加载不能证明其中每个功能都在执行。没有绑定的运行报告或编译依据时，加载、激活或排除结论保留为未知。
4. 复核构建应保留同一任务的 `journal`、`build-report.json`、`run-*.json`、ZIP 及其原始 `expanded` 目录。任意拷贝的 ZIP 不会被当作已验证的归档。只有搬移后的独立游戏目录时，仍能核对其当前文件，无法补出原构建、启动和链接证明。

### 选择求解器

在构建设置中先审阅实际场景和强引用，再用 **物理打包** 切换策略，重新审阅离线输入、生成候选并验证启动。默认 **共享库**。选择 **只含已选求解器** 时，单求解器构建需要匹配的 SDK 变体和链接证明。没有可用变体就拒绝该请求。切换目标后仍要通过原有发布事务和存档保护。

| 发布计划 | 共享库 | 只含已选求解器 | 检查重点 |
| --- | --- | --- | --- |
| 无物理 | 不携带物理 DLL | 同左 | 两份求解器实现和对应许可均不入包 |
| 仅 Box2D | 两个实现 | Box2D 变体 | 平面模拟实际推进，严格构建排除 Jolt |
| 仅 Jolt | 两个实现 | Jolt 变体 | 角色与场景模拟，严格构建排除 Box2D |
| 两者 | 两个实现 | 两个实现 | 两份许可，一个 `plugins/NcmaPhysics.dll` |

开发层插件是项目可组合的功能。底层的“插件”是引擎内部为高性能计算设置的编译与调用边界。物理能力掩码为 Box2D = 1、Jolt = 2，组合为 3。求解器变体在构建时选取，使用相同的 ABI 和目标文件名。不能在运行中替换 DLL 或通过删除许可完成裁剪。共享保留原因 `shared_box2d_jolt_binary` 不表示未选求解器已启用。工具不会把 `solver.json`、链接图、回放控制器或诊断面板带入正式游戏。

## 重跑验证

从独立的完整源码副本开始，每个配置使用自己的副本或已准备好同配置旧版回归输入的工作区。使用 Windows x64、PowerShell 7.3+、Python 3.11+、含 C++ 与 CMake 工具的 VS、项目所需 .NET SDK 和 .NET 8 x64 离线缓存。需要可创建窗口的 DX11 环境。参见[构建说明](BUILDING.md)和 [M9 Windows 验证](M9_WINDOWS.md)。把匹配工具链的 `microsoft.netcore.app.runtime.win-x64.<版本>.nupkg` 放到 `out\verification\m9-pack`，与项目和成品分离。验证会使用独立项目 ID 和测试存档，运行可信的测试脚本、工作进程和本机成品。

```powershell
$cfg = 'Release'
$run = 'm13a'
$test = '.\scripts\Test-M13Windows.ps1'
& $test -Configuration $cfg -Run $run -Stage Prepare -Jobs 4
& $test -Configuration $cfg -Run $run -Stage List
& $test -Configuration $cfg -Run $run -Stage RegressionInputs
& $test -Configuration $cfg -Run $run -Stage Regression
& $test -Configuration $cfg -Run $run -Stage Matrix
```

- `Prepare` 使用新的运行标识，准备原生、托管、运行资产与测试清单。Windows MSVC 默认构建两种独立变体。开发用 SDK 的源目录包含 `solvers/box2d` 与 `solvers/Jolt`，各有 `NcmaPhysics.dll` 和 `solver.json`。`List` 应列出一个编辑器服务测试和十二个产品用例。
- `RegressionInputs` 只给独立源码副本使用。它在该副本的 `out/managed` 放置示例程序集，在 `out/build` 准备原生输入，并调用原有 M2.7 候选打包脚本。场景交换测试直接读取这一配置的编辑器候选和部署清单。检测到已有安装、生成树、包索引或不同内容时停止。已按原流程准备同配置输入的工作区跳过这一步。不要对在用的安装目录执行此操作。
- `Regression` 串行检查 45 项，覆盖引擎、编辑器、M10～M12、Player、呈现与拒绝路径。相比 M13b 的 44 项，增加原生渲染器测试，检查第 24 号查询及阴影资源的共享、失败回滚与释放。`Matrix` 独立于旧版候选包，在两种交付方式下各运行两条路线与四种物理组合。两阶段均保留 CTest 日志和 JUnit。矩阵成功后继续逐文件复核，拒绝混用不同源码或 SDK 的轮次。每轮保留新的目录。计时期间避免并行编译、全盘扫描或另一套图形测试。
- 产物位于 `out\verification\m96\<run>\<配置>\m13-Matrix-*`。`fixtures.txt` 列出本轮对应的十二个 `m9w` 根目录。`review` 下有 Markdown、JSON、循环与 GPU 区间 CSV、资源 CSV 和写盘 CSV。对同一轮重复复算时，先保留原目录层次，再指定新的报告目录。

```powershell
# $batch 指向所选的 m13-Matrix-* 目录
$roots = @(Get-Content -LiteralPath "$batch\fixtures.txt")
$out = Join-Path $batch ("review-" + [guid]::NewGuid().ToString('N'))
python -B -X utf8 scripts\Inspect-M13Evidence.py --complete --out $out @roots
```

固定路线的输入、事件摘要和独立进度由 [F08 回放](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.M12Replay.cs)生成。`route-0`、`route-1` 的读回图用于画面对照。`abba-*` 比较采集开关，`writer-*` 比较后台写入缓冲复用，`cycle-*` 核对十次往返和 120 个空闲步，`regression` 注入已知延迟，`recovery` 检查恢复与重开。前两组在 Release 各做三轮 A → B → B → A。按[冻结规则](M13_BUDGETS.md)判读。Debug、画面读回、启动探测和受控宿主分别记录，正式游戏帧率需要独立实测。换关后私有内存仍有增长时，可参考[从标题快照追到字体载入的复查过程](M13_TEXT_RETENTION.md)。

### 验证反复换关的资源

离线复核会取十次回到标题、旧关卡已排空的第一份完整记录。以第一次为基准，逐次核对设备代次、资产标识、修订、摘要、字节数和引用数，以及网格、蒙皮、场景管线的数量与逻辑字节。此时还未操作设置菜单，活动声音应为零，已加载的音效样本字节数应保持一致。空闲输出设备不计作活动声音。

相同内容的资源重新创建后，缓存代次、创建序号和获取顺序可以变化。打开设置后 UI 缓冲区可能扩容，单独查看该域。缺失或重复的账本域、无效计数、尚未结束的提交和不完整的资产清单都不能作为回收证据。

这些规则已纳入常规构建的 Python 测试。在源码根目录执行 `python -B -X utf8 python/tests/test_m13_evidence.py -v`，可以单独用内存样本检查。复核真实记录仍需运行上方的 `Inspect-M13Evidence.py`。本轮操作间隔和百次换关的结果见[优化记录](M13_OPTIMIZATION.md)。

### 人工复查

- 启动两份搬移后的游戏。按[示例说明](M12_WORKSPACE.md)验证真实输入法候选、改键、失焦、声音、保存、退出重开。记录实际设备和现象。
- 对照灯塔信号、重试后的控制台、路灯材质和命中 HUD。将画面与相机、字体、分辨率、画质、事件及驱动信息一起交给后端复验。图像读回和纯计时分轮。
- 由另一位开发者从重试事件找出一项具体工作，从一个 DLL 找到保留链，并核实报告能解释缺测。人工签收与自动执行分列。
