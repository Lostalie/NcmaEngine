# M9 · Windows 游戏导出与验收

[长稳结果与离机交接](M9_WINDOWS_SOAK.md) · [本机验收记录、散列及风险](M9_WINDOWS_NATIVE.md) · [离机检查和反馈说明](M9_WINDOWS_TARGETS.md) · [存档回放](M9_WINDOWS_REENTRY.md) · [v4 记录](M9_WINDOWS_R3.md) · [r1 历史](M9_WINDOWS_ACCEPTANCE.md)

支持 win-x64 / DX11。开发验证继续使用带参数的 Player；成品是一个完整目录中的 `NcmaPlayer.exe`，不接受启动参数，没有 120 秒倒计时。不要只复制 EXE。Vulkan、OpenGL、主机和移动端不在本轮。

## 从作者项目到成品

1. 使用 v2 `.ncmaproject`、`Settings/Plugins.json` 和 `Settings/BuildProfiles/*.ncexport`。启动场景需要在发布场景集合内。只启用一个画面提供者；2D 可以使用 Box2D，角色域需要 Jolt。脚本放在 `Scripts/`，显式列出动态资产，不会扫描字符串猜测资源。当前离线配方不支持任意项目文件、构建脚本和联网下载。示例源码在 [WindowsGameTests.Example.cs](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.Example.cs)，测试时生成独立项目，不会改写作者工程。
2. 在同一版本的源码、托管库和原生资源上制作可信 SDK；输出必须是不存在的新目录。不能把游戏 SDK 放进作者项目或游戏目标。以下命令使用下文 Release 验收准备生成的内容，在仓库根执行。目录名 `r1` 替换为已核对的本轮编号；本机仓库为 `F:\Ncmaeng`。 使用新构建的原生库：如果出现 `export_sdk_native_dependency:<库名>:<依赖>`，按[依赖说明](M9_WINDOWS_NATIVE.md)重新构建并在新目录创建 SDK；不要在游戏目录手工补 DLL 或仅重写索引。

```powershell
dotnet managed\Ncma.GameSdk.Tool\bin\Release\net8.0\Ncma.GameSdk.Tool.dll create F:\Ncmaeng\managed\Ncma.Player.App F:\Ncmaeng\managed\Ncma.Player.App\bin\Release\net8.0 F:\Ncmaeng\managed\Ncma.CodeGen\bin\Release\netstandard2.0 F:\Ncmaeng\out\verification\m96\r1\Release\runtime F:\Ncmaeng\out\verification\m96\r1\RelaySDK
```

3. 在**文件 → 构建设置**选择项目、发布用途、启动场景、品牌和目标。输入可信 SDK 绝对路径。FrameworkDependent 需要目标机具备对应 x64 .NET 8 运行时；SelfContained 在构建时需要精确版本的 `microsoft.netcore.app.runtime.win-x64.<version>.nupkg`。可选本机缓存或隔离的平铺离线目录。SDK 中含构建工具及宿主源，只把导出的成品交给玩家。
4. 预检不写输出。依次核对计划和依赖摘要、批准离线准备，再确认编译与 Cook。编译使用已审阅的源副本。准备后 60 秒未确认会取消，不通过更改项目文件或复用过期票据继续。
5. 暂存结束后，可单独选择 **生成 ZIP 并解压核验**。如需切换，先审阅新旧目录和身份，再确认 **切换及两次启动**。这将实际执行游戏脚本；不是无副作用的文件预览。正常关闭候选后核实旧包、备份、切换、再启动并验证退出。构建、切换、外发及 Git 推送不是同一个授权。
6. 启动中断时先保存日志，使用 **检查中断与恢复**。目标或备份身份变化、首装无备份、目录被占用时应停止并调查。恢复只处理已核实的目录，不重放先前的执行许可。

**遇到共享冲突。** Windows 仅在切换前最后一次独占复核候选时对 `0x80070020` 留出最多 2 秒。每次都从头检查证据、目录身份、文件及内容。成功后 `Installed` 记录中的 `export_switch_ready_after_N_rechecks` 表示额外复核了 N 次，并非移动了 N 次。仍报 `export_switch_verify_io_80070020` 时保留候选、目标和日志，先核对占用与中断状态；不要手工移动、覆盖或重放步骤。移动、目标冲突、回滚、证据错误均不走等待。

运行数据位于 `%LOCALAPPDATA%\NcmaGames\<项目 GUID 的 32 位十六进制值>\<数据槽>\` 下的 `Logs`、`Saves` 与 `Settings`。Release 和 LowSpec 共用 `game`；其他发布用途分槽。`P` 暂停/恢复，`M` 静音。示例的平面控制台用滑块与确认键保存；动作场景用 WASD、J、K。声音只使用本地的短 PCM16 WAV，动作音由已提交的正伤害触发。

## M9.6 · 固定验收口径

使用 Windows x64、VS 2022 C++ 工具、其自带 CMake/Ninja、.NET SDK 及匹配的 .NET 8 引用包、apphost、离线运行包与本机 NuGet 缓存。需要能运行 DX11 和音频的桌面。`scripts/Prepare-M9Windows.ps1` 使用 PowerShell 7.3+ 编排，不改变原 CTest 的 powershell.exe 宿主或任何执行策略。独立输出限定在 `out/verification/m96/<轮次>/<配置>`；常规 .NET 输出仍在项目各自的 bin/obj 下。真实测试包和人工检查用的工程写入 `out/verification/m9w/<独立编号>`。

每个配置依次运行 `Native`、`Managed`、`Assets`、`List`、`Freeze` 和测试后的 `Verify`。例如 `pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Native -Configuration Release -Run r1`。自包含离线包来自 `out/verification/m9-pack`。所有阶段都不部署编辑器。CMake 的 `NCMA_M9_LONG_TESTS=ON` 只给 Release；`NCMA_BUILD_M87_SCOPED_TESTS` 注册的补充入口不抵消原入口。`ctest -N` 名称、顺序、总数与 JSON 一一对应。冻结文件含源码与未跟踪输入、正式安装摘要、工具、运行库、各工程输出及 CTest 清单。发生修复后用新的 `-Revision v2` 等保留原记录；清单或资源改变需重建相关输入。

| 组别 | 必须检查 |
| --- | --- |
| 现有测试 | 原生、托管和 CTest 原入口与补充入口分列。未执行、缺依赖、失败、自动通过、人工确认分列。不能把编译成功当作用例通过。 |
| 项目与插件 | 应用、选项、四域扫描、离线准备、编译、验证、安装、重启、撤销与审批时效；按 [M9 计划](M9_IMPLEMENTATION_PLAN.md) 处理依赖冲突。 |
| 导出 | 冷暖 Cook、缓存损坏、编译与运行合同、备份/回滚/外部改写，核对类型、模块和实际载荷。 |
| 成品 | 每个配置 2 种运行时 × Flat、FlatBox、Action、ActionBoth。每个样例验证暂存、安装、异地解压启动、退出、启动计数连续和成功提交音效。另在同一验证进程内运行两个独立游戏会话，重新读取存档后验证滑块保存值、动作累计命中和上版备份。解压测试对所有文件持有只读共享锁，在空 CWD 中复验原文件集；不代表已在无写权限的 NTFS 目录或另一台干净机器测试。 |
| 长稳 | Release SelfContained ActionBoth 的 ZIP 还原副本。就绪后至少 3,600 秒，至少 36,000 帧、108,000 Tick、660 份采样，正常退出且无校验/关停错误。约 5 秒一次记录工作集、私有内存、句柄、CPU 时间；剔除前 60 次，比较之后 60 次与末尾 60 次中位数，句柄增长不超过 32、私有内存增长不超过 128 MiB。帧间隔以 0.1 ms 分桶，单列最大值及超过 80 ms 次数。这不是 E5-D 的大世界目标机性能结论。 |

### 开销对照（先定口径再运行）

同一输入，直连 A、选择后绑定 B，顺序 ABBA。各运行先 64 步预热再取 256 次。每步 4,096 个伤害计算，16 × 64 骨骼一次批量采样。另测 128 个动态 Box2D 刚体的原生求解时间和 256×256 带文字 HUD 提交。两组必须得到同一任务图、位置、姿态与像素。校验任务字节/回调线程分配均为零，姿态 ABI 每步一次，已缓存 HUD 不追加上传，绘制数和原生驻留相符，固定步加提交平均分配增量不超过 64 B/帧。观测范围不是全引擎零分配。

记录 CPU p50/p95/p99。B 的 p95 上限为 A 的 1.5 倍加固定余量：固定步 50、伤害 5、采样 15、原生物理 10、绘制 50 微秒。Present 分列，测试等待 GPU 在计时外；每轮去重有效 GPU 样本不少于 75%，p95 小于 16.667 ms，缺测记空且不通过。新增派发层检查 IL 调用边，插件访问、描述解析、反射调用及同步 IPC 引用必须为 0，并以四个反例校验分析器。它不检测任意第三方代码或原生库内部行为。

### 人工与目标环境

保留 `game.index.json` 摘要、CPU/GPU/驱动、运行时和安装位置。分别在只有 .NET 8 运行时的机器和没有 .NET 的机器验证对应包；验证缺运行时提示、只读安装目录、不同 DPI、真实输入焦点、静音与暂停恢复、角色动作与击中音同步、重新进入读取存档。记录每个失败或未做步骤。不能以开发机成功或自动音频提交回执代签。
