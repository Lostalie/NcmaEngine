# M9.6 · Windows x64 / DX11 本机验收记录 · r1/v11（历史）

[后续 r3 验证与当前交接包](M9_WINDOWS_R3.md)。本文仅对应 r1，原长稳失败保留。

**本机结果：Debug 61/61，Release 61/62，限本轮 M9 与关联回归。** 两种配置的 18 个核心、8 个成品、35 个关联入口通过（Debug 成品首轮 7/8，次轮 8/8）。Release 独有的一小时长稳未通过，干净目标机和人工试玩待验收。M9 未结项。

本轮使用 `F:\Ncmaeng` 中实测的工作区快照（含未提交文件），不是 Git HEAD。下文路径相对该工作区。`out` 是本地证据，不能从一次 Git 检出推定这些结果。未发布、未上传、未推送，亦未替换编辑器安装。

## 复现与取证

- 依据 [Windows 手册](M9_WINDOWS.md) 逐配置使用 `scripts/Prepare-M9Windows.ps1` 的 Native、Managed、Assets、List、Freeze、Verify。参数 `-Run r1`，原生和托管构建均不走部署批处理。VS 2022、x64 Ninja、.NET SDK 9.0.315（实测工具，不要求锁定）、离线运行包 8.0.28。
- 原生构建沿用本轮未改变的原生源码和相应构建输出；v11 重建全套托管工程（解决方案 64 个项目，加 11 个测试及工具项目）。双配置 0 警告、0 错误。每个配置登记 34 个原生二进制、75 个托管项目、65 个运行时套件文件、构建工具和依赖。两边的 5,622 条源码记录完全相同。本文、README、路线图、M9 计划和 Windows 手册在 v11 核对后更新，未计作重编译或复验。
- 证据根 `out/verification/m96/r1/<配置>`。`ctest-N.txt` 与 `ctest.json` 名称及顺序一致；Debug 221、Release 222。Release 比 Debug 只多 `NcmaWindowsGame.Soak`。每种配置均含 17 个 M8.7 补充入口。本轮限定 M9 与相关回归，不是重做所有历史门禁。每个配置另有 160 个未运行入口（143 个原入口和全部 17 个补充入口），不抵扣、不计通过，不沿用 M8.7 旧成绩。
- 使用上述根下的 `native` 作为 `ctest --test-dir`，`-C <配置> --no-tests=error -j 1`，按组用 `-R` 选择，日志和同名 JUnit 分开留存。用 `-Stage Verify -Revision v11` 再核对清单。仅按完整入口计数；嵌套故障注入、重试和早期试跑不另加分。

| 配置 | `inputs-v11.txt` SHA-256 | 原生 / 托管日志（同目录） |
| --- | --- | --- |
| Debug | `ED19B1C3748A83345BF7F340685E105395817B30A2BA348120371E235FD9352E` | `native-bb1d478dc956484d8710ce7d82260464.log` / `build-62a7358d8fde451aad094349aa4d320a.log` |
| Release | `310B7CE68E1F37FC845C562B2AAB36C9CF355F6D17D7C44962BF20AB2C867F58` | `native-bb6e67c5e0584d62852cbbbcdeb3d4de.log` / `build-cd994474499d424793f672310d496a04.log` |

- 验收前后正式安装 155 个文件：`NcmaEngine.exe` SHA-256 `274FE4580535748318981BC8C3377B981FB705C66585003A4F4A1372553670BF`，安装 journal `E585FD95C25EC9AD5E57A434C96FD18E90A993FF72BDDFA9ECBDF626E32AD0F0`。
- 修复后双配置入口范围：

| 组与 JUnit 文件 | Debug | Release | 说明 |
| --- | ---: | ---: | --- |
| `m9-core-v11.xml` | 18/18 | 18/18 | 物理、成品合同、热路径、渲染、应用、插件、构建预检、冷缓存、导出事务 |
| `m9-matrix-v11-b.xml` / `m9-matrix-v11.xml` | 8/8 | 8/8 | 取各自完整一轮。不是把两次 Debug 成绩拼接 |
| `m9-fixes-v11.xml` | 4/4 | 4/4 | 原 DX11 参考采集、渲染、Pose 与场景渲染 |
| `m9-other-v11.xml` | 31/31 | 31/31 | 其余关联回归，包含原有编辑器及 Player 入口 |

关联入口还依赖先前的 M2.7 固定样例，不把它们计为新导出。`out/verification/m2-7/<配置>/packages.json` 的 SHA-256 在回归前后相同，Debug `68EDD794344AEB22A72E34375A65ED9BB3032CBE6296302F2852952249546667`，Release `E2BF2E123A6BE2A3E4AFFF36C476CFDA4C4FAA151101DAB0C762154D4555E743`。

## 目标机交接

本机 [操作步骤](M9_WINDOWS_TARGETS.md) 对应 `out/verification/m96/r1/Windows-v11` 中的八个 Release ZIP。复制前后按原 ZIP 逐个验证 SHA-256，附 `README.md`、`packages.csv`、`SHA256SUMS.txt`、`acceptance.csv`。散列只验证一致性，不代替软件来源审查。该目录不是正式安装。

| ZIP | SHA-256 |
| --- | --- |
| FD-Flat.zip | `EDA686C10AA6666DCC19E44FB4EB758F4CA3477B3EF03A40C62263F8A8580C19` |
| FD-FlatBox.zip | `822C729505F23511C9BE5159E525072B78C1D908FB3685B3C207C3923722ADA1` |
| FD-Action.zip | `BDC1880651FA1B483DE5D4BDC53E7A56D06BC854435B1F80EE1DE552A7A75525` |
| FD-ActionBoth.zip | `32259251C5F8BD26CC5F20FE3A152155F19B65AA7188C2D1FC56B0C2D92C488B` |
| SC-Flat.zip | `C515F0259DE9C697F3114081F8714E942D1B8EEDA74B3BBFC5D7A78722E17CC2` |
| SC-FlatBox.zip | `8139E470E54656E0EE861B7DFC9078D23FD3ED5EB007B99FCDCFB43C0A482481` |
| SC-Action.zip | `ABFD4438703CEA8784B38EA0D2F0A177F05FED5CE12695F00A83ADBC7F508327` |
| SC-ActionBoth.zip | `B2B55CE392215387B1380DBAC47B1A3AFF6209571857AF1095A7D1AA13F1FD51` |

- **目标机待验收**：目前没有“只装 x64 .NET 8 运行时”与“无现代 .NET”的干净 DX11 实机。两组分别测试，另核验缺运行时提示、只读安装权限、中文和空格搬移、不同 DPI、用户目录、实际退出和数据连续性。
- **人工待验收**：玩家画面、输入焦点、动作与音效联动、存档复进等按验收表单独记录。测试进程返回成功不能代签。M8.7、E5-D 及其他平台不在此次验收结论内。

## 实际成品与裁剪

FD 是 FrameworkDependent；SC 是 SelfContained。每行一个一次性工程，证据目录在 `out/verification/m9w/<末列编号>`；下面的唯一项目轮次目录包含 `Source`、`游戏 Relay`、`relocated.json`、`observations.jsonl` 及 `replay/replay.json`。完整项目标识、构建方案和包身份见 `game.runtime.json`、`game.index.json`、导出日志和 `.ncma-release-*/<事务>/build-report.json`。每个成品的 ProjectId 不同，不能用不同 ZIP 的存档检查续读。

| 配置 | 成品 | 实际 CLR | 求解器 | 文件 | ZIP 字节 | 异地帧 / Tick | 间隔 p95 / 峰值 ms | >80 ms | 证据编号 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Debug | FD-Flat | shared-net8 | 0 | 50 | 2144127 | 127 / 129 | 16.9 / 69.57 | 0 | `b03dd6d9ed0341f7` |
| Debug | FD-FlatBox | shared-net8 | 1 | 54 | 3731434 | 131 / 133 | 16.9 / 76.65 | 0 | `8885fe401ce448fd` |
| Debug | FD-Action | shared-net8 | 2 | 73 | 3979992 | 132 / 138 | 18.1 / 92.89 | 1 | `7d58d0127df04bde` |
| Debug | FD-ActionBoth | shared-net8 | 3 | 74 | 3980463 | 130 / 136 | 18.1 / 98.34 | 1 | `9cba5cecda714ebd` |
| Debug | SC-Flat | bundled | 0 | 234 | 38257623 | 128 / 131 | 16.9 / 77.68 | 0 | `d6119f1408ac45d6` |
| Debug | SC-FlatBox | bundled | 1 | 238 | 39844937 | 130 / 132 | 16.9 / 67.96 | 0 | `908d11c013134c43` |
| Debug | SC-Action | bundled | 2 | 257 | 40093798 | 128 / 133 | 17.8 / 89.83 | 1 | `cb16c7395549481c` |
| Debug | SC-ActionBoth | bundled | 3 | 258 | 40093062 | 130 / 137 | 18.0 / 106.50 | 1 | `7410e37459014bca` |
| Release | FD-Flat | shared-net8 | 0 | 50 | 1606721 | 128 / 130 | 16.8 / 69.98 | 0 | `faec9ecc100d41ab` |
| Release | FD-FlatBox | shared-net8 | 1 | 54 | 2318241 | 129 / 132 | 16.9 / 89.89 | 1 | `ac6f39c864364741` |
| Release | FD-Action | shared-net8 | 2 | 73 | 2494157 | 131 / 136 | 17.5 / 81.98 | 1 | `88ca039a88a440b3` |
| Release | FD-ActionBoth | shared-net8 | 3 | 74 | 2494588 | 130 / 135 | 17.5 / 85.73 | 1 | `84a0a4e0317c4143` |
| Release | SC-Flat | bundled | 0 | 234 | 37720137 | 129 / 131 | 16.8 / 72.76 | 0 | `f2123bd6515d4e01` |
| Release | SC-FlatBox | bundled | 1 | 238 | 38431722 | 127 / 129 | 16.8 / 72.03 | 0 | `c4ffe99804f74db4` |
| Release | SC-Action | bundled | 2 | 257 | 38607789 | 132 / 137 | 17.3 / 87.26 | 1 | `ace0b38d94a541a7` |
| Release | SC-ActionBoth | bundled | 3 | 258 | 38607636 | 130 / 136 | 17.3 / 96.60 | 1 | `ea5007a0c1ad4513` |

- 16 个完整包，每包暂存、安装、解压搬移各启动一次，合计 48 份来自实际 apphost 的进程回执。重新核对过 2476 个安装文件（含索引）；同包三次的受管、原生模块及注册类型列表一致。异地回执按身份和哈希匹配；SC 观察到随包加载 coreclr 与 hostpolicy，FD 观察到独立于包的共享 .NET 8。只读共享锁与空工作目录不等于没有 NTFS 写权限的目标机。
- 0/1/2/3 分别是无物理、Box2D、Jolt 和双求解器。0 不带 NcmaPhysics.dll；其余使用同一个原生二进制，单求解器仍保留两份许可。Flat、FlatBox 只有 Flat2D 着色器，不带场景 3D 资产包、阴影库或骨骼内核；共享托管模块、生成类型与 DX11 库仍保留。不宣称所有代码均按插件二进制拆分。
- 输入回放在验证宿主中另行执行，并非以上 48 次独立启动。检查暂停、恢复、静音、取消静音、确认保存、不同帧像素及音效提交。2D 验证滑块和 2 次提示音；3D 验证一次真实命中和 3 次音效提交。无丢弃不等于玩家听感确认。真实包不允许用回放参数启动。
- 上表的时间来自短测进程全程，不是长稳测量。短测中共有 9 个进程超过 80 ms，最大 106.50 ms。未以短测推算 GTX 1060 / RX 580 等级的大世界指标。

## 热路径，固定输入 ABBA

口径、预算、样本量见[事先登记的开销对照](M9_WINDOWS.md#开销对照先定口径再运行)。直连为 A；按插件选择后绑定同一实现为 B。下表前六个数值列均为微秒 p50/p95/p99；GPU 列是测得的 HUD 工作时间 p95（有效样本数），不能当完整帧耗时。最后一列是固定步线程平均分配。

| 配置与轮次 | 固定步 | 伤害 | 姿态 | Box2D 原生步 | 提交 | Present | GPU ms | B/步 |
| --- | --- | --- | --- | --- | --- | --- | --- | ---: |
| Debug A1 | 12254.8/15387.7/17778.2 | 25.7/42.9/59.1 | 12149.3/15278.1/17627 | 251.2/401.2/412.4 | 29.1/44.4/143.2 | 68.1/102.7/156.3 | 0.002528 (256) | 13384 |
| Debug B2 | 11502.5/13732.6/15003.1 | 25.3/42.3/54.5 | 11391.1/13633.9/14888 | 363.9/828.5/2101.7 | 31.4/45.2/128 | 65.3/96.1/123.6 | 0.0024 (256) | 13384 |
| Debug B3 | 11495.7/14550.8/16178.5 | 25.3/41.8/47.4 | 11363.6/14433.8/16049.9 | 241.3/331.6/399.5 | 28.8/39.5/107.4 | 65.5/96.2/134.4 | 0.002432 (256) | 13384 |
| Debug A4 | 11643.2/14136.1/15346.3 | 25.2/42.7/52.6 | 11540.4/14046.5/15222.8 | 237.5/388.5/405.9 | 36.4/50.7/134.1 | 81.1/120.8/172.5 | 0.002432 (256) | 13384 |
| Release A1 | 133.8/152.3/225.6 | 15.7/18.2/26.3 | 97.4/103.1/158.3 | 25/35.8/44 | 22.4/33.3/120.6 | 61.2/92.7/112.9 | 0.002464 (256) | 13352 |
| Release B2 | 134.7/204.1/210.9 | 15.4/28.2/29.5 | 98.3/139.4/142.1 | 34.1/39.8/45.5 | 24.3/34.6/101.3 | 64/92/128.4 | 0.002368 (256) | 13352 |
| Release B3 | 185.8/214.1/222.1 | 22.7/29.2/30.2 | 129/144/147.7 | 23.9/37/41.3 | 25.4/35.8/131 | 67/99.8/108.7 | 0.002496 (256) | 13352 |
| Release A4 | 186.5/210.1/217.7 | 23.9/29.5/33.1 | 132.8/145.7/150.1 | 22.8/35.1/40 | 30.4/43.6/147.6 | 90.9/120.6/199 | 0.002496 (256) | 13352 |

- 证据：`out/verification/m9/hot-<配置>/scene-fixture/<编号>` 的 `hot.json` 和 `dispatch.json`；Debug `634a32aeee8346128e3748cb3edaac15`，Release `05c123a6de8c4fc6a20722d2ba55c2b7`。
- 两种配置分别核对 102 条绑定层 IL 调用边；插件查找、描述解析、反射调用和同步 IPC 计数均为 0。这是限定范围的检查，不覆盖任意项目代码。每配置四轮的任务图、输出、刚体与像素摘要一致。每轮姿态 ABI 256 次、骨骼 262,144 个、求解器 512 批、UI 256 次提交 / 512 个绘制，UI 追加上传 0。
- 伤害、姿态、绘制分配均为 0 B。固定步分配非零，A / B 之差为 0。求解器每轮处理 1,838,080 B；姿态驻留 7,024 B，UI 驻留 39,028 B。没有将传输量、驻留与托管分配混算。

## 长稳

`Release/m9-hour-v11.xml`：**首次手动关窗中断（原测试失败），不能以进程返回 0 代替长稳通过**。样例 `03092ecd1a2f442b`，项目 `a2a3fac9d08f40269fa4460e94559c54`。07:16 UTC 启动的自包含 ActionBoth 在测试发出关窗请求前以 `window_closed` 退出，记录时长 404.54 秒、24,184 帧、18,752 Tick、80 个资源样本；验证错误、验证警告和关停错误均 0。帧间隔 p50/p95/p99 为 16.7/17.1/17.2 ms，峰值 159.60 ms，超过 80 ms 两次。未取得完整基线和末段窗口，不判定内存或句柄稳定。

用户确认手动关窗后，使用相同配置、断言、超时和全新输出重测。`Release/m9-hour-v11-b.xml`：**跑满一小时，活跃模拟未通过**。`out/verification/m9w/f0d98d864ceb48fc` 下的 `observations.jsonl`、`relocated.json` 与 Player 关停报告匹配。本轮是独立生成的 SelfContained ActionBoth，项目 `28e8a8d8a591400d9e1c495f78dd5e34`；不是复用某个待交接 ZIP 或原来 404 秒的计时。

| 项 | 要求 | 本轮实测 |
| --- | --- | --- |
| 帧间隔累计（含暂停） | ≥ 3,600 秒 | 3601.369 秒 |
| 成功呈现 / Tick | ≥ 36,000 / ≥ 108,000 | 215,288 / **47,192（未达标）** |
| 帧间隔样本 / 资源采样 | ≥ 36,000 / ≥ 660 | 215964 / 710 |
| 句柄中位数 | 增长 ≤ 32 | 946 → 946（变化 0） |
| 私有内存中位数 | 增长 ≤ 128 MiB | 181.51 → 181.80 MiB（变化 0.29 MiB） |
| 退出、验证与回收 | 受控退出、无错误 | window_closed，退出码 0；验证错误 / 警告 0 / 0；关停错误 0 |

按测试原规则，排除前 60 次，分别对第 61～120 次和末 60 次排序取第 30 项。峰值：工作集 150.11 MiB，私有内存 185.79 MiB，句柄 979。帧间隔 p50/p95/p99 为 16.7/17/17.2 ms，最大 217.16 ms，超过 80 ms 共 4 次。由于活跃 Tick 不足，资源数据仅作观察，不能据此判定有效负载下的长稳通过或 1080p 大世界性能达标。

**原因边界。** 退出前 Play 状态为 `Paused`，Box2D 也只记录 47,192 步。固定步为 1/60 秒，对应约 786.53 秒模拟时间。渲染和采样可以在暂停时继续。该样例没有脚本主动请求暂停；[窗口状态](../managed/Ncma.Player.App/PlayerPresentation.cs)在失焦或不可呈现时置为暂停条件，[游戏服务](../managed/Ncma.Player.App/GameServices.cs)合并该条件和手动 P 键意图。[帧循环](../managed/Ncma.Player.App/PlayerRunner.cs)仍会呈现。该轮没有逐次焦点/暂停时间线，不能断言是某次切窗或某个按键导致。既有 [长稳入口](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.Relocated.cs)先检查活跃帧条件，后面的资源增长断言未到达；表中增长量根据原始 JSONL 独立复算，不替代失败的入口。

### 复测条件

须独占一个可交互的 Windows x64 DX11 桌面。游戏在后台时即使仍可见也可能暂停。预留完整一小时及准备、回收时间；确认窗口能始终保持前台，期间不要切到编辑器、终端或聊天窗口，不按 P、不锁屏、不最小化、不手动关窗。请勿为测试更改系统安全策略。没有独立桌面时保留未验收。

以下为独立新轮次 `r2` 的例子；若已用过该名称，所有路径和参数一起换成新编号。每条命令单独执行，检查退出码，不覆盖历史输出。

1. 在开发验证机按[准备手册](M9_WINDOWS.md)使用新的轮次目录，空目录重建 Release、登记 CTest 和输入清单。与 v11 不同的源码使用独立记录。不得用双击交接包计时替代 CTest；该入口还要构建、核对、搬移和控制关闭。

```powershell
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Native -Configuration Release -Run r2 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Managed -Configuration Release -Run r2 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Assets -Configuration Release -Run r2 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage List -Configuration Release -Run r2 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Freeze -Configuration Release -Run r2 -Revision v1
```

2. 在仓库根仅选 `NcmaWindowsGame.Soak`，保留原 4,800 秒入口上限。使用与准备阶段相同的 CTest，确保输出文件不存在。

```powershell
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\ctest.exe' --test-dir out/verification/m96/r2/Release/native -C Release --no-tests=error -R '^NcmaWindowsGame\.Soak$' -j 1 --test-output-size-passed 2000000 --test-output-size-failed 2000000 -O (Join-Path (Get-Location).Path 'out/verification/m96/r2/Release/m9-hour.log') --output-junit (Join-Path (Get-Location).Path 'out/verification/m96/r2/Release/m9-hour.xml')
```

3. 保存 CTest 退出码，即使失败也要独立执行以下核对。`Verify` 只检查输入一致性，不把失败、少跑或中断改判为通过。

```powershell
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Verify -Configuration Release -Run r2 -Revision v1
```

4. 同时核对 `m9-hour.xml` 只有一个具名测试且无失败、错误或跳过；按日志对应的独立样例编号查 `observations.jsonl`、`relocated.json` 和用户数据下的 Player 关停报告。核实游戏与构建身份，逐项对照上表阈值，记录状态、时间与增长量。缺证、漂移或任一门槛不足都不能签收。

## 故障与复验

1. 早期试跑的不通过记录保留在同一证据根的各版本文件中，不参与 v11 加总。v10 的关联回归 Release 32/35、Debug 33/35。两边在固定层数猜仓库路径、相机检查提前遮蔽资源错误处失败；Release 另遇已有权重报告。已将仓库实参传入各动画渲染夹具、通过编译元数据选择配置、按轮次隔离报告；Player 恢复先验证资产再要求相机。保留 `CreateNew`、原错误码、断言及超时。v11 双配置的姿态各 122 个用例通过；缺件、损坏与相机负例按原断言通过。
2. v11 Debug 首次矩阵 `m9-matrix-v11.xml` 为 7/8。`b8d88ac507d74093` 的 SC-ActionBoth 在候选正常退出后、SwitchIntent 之后、Installed 之前以 IOException 失败。复核 258 个文件和索引身份匹配，目标不存在。未证明具体的占用进程或确切系统调用。原始包和 6 份日志保留，未降低独占检查；在同一冻结输入、新目录重新执行全部 8 项，`m9-matrix-v11-b.xml` 8/8 通过。将偶发切换失败记为开放风险。
3. 自包含 ZIP 在很深的解压路径中出现 `Cannot use file stream`（NcmaPlayer.deps.json 路径长度 260）。文件存在且摘要一致；原长路径测试未缩短，新增了实际进程的 coreclr 与 hostpolicy 加载位置核对。搬移启动和退出通过不代表提示已消除，也不证明任意超长安装路径都受支持。目标机优先用短目录，并另记长路径观察。
