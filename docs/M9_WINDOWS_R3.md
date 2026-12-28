# M9.6 · Windows 新目录复验 r3/v4

**本机自动测试：Debug 63/63、Release 63/63，限本轮选定范围。M9 尚未结项。** 这是带未提交文件的工作区快照，不是 Git HEAD，也不是全仓测试。Release 另有一小时长稳未签收：[r1/v11](M9_WINDOWS_ACCEPTANCE.md#长稳)只完成 47,192 / 108,000 Tick，本次没有借用其成绩。两台干净的 Windows x64 / DX11 目标机测试和人工试玩待验收。未部署、上传或推送。

[导出与恢复](M9_WINDOWS.md) · [离机验收](M9_WINDOWS_TARGETS.md) · [历史记录](M9_WINDOWS_ACCEPTANCE.md) · [详细设计](M9_IMPLEMENTATION_PLAN.md)

## 构建与范围

根目录 `F:\Ncmaeng`，本轮证据在 `out/verification/m96/r3/<配置>`。按[独立准备手册](M9_WINDOWS.md)运行 `scripts/Prepare-M9Windows.ps1`，使用 `-Run r3 -Revision v4`，依次执行 Native、Managed、Assets、List、Freeze，并在每组后独立 Verify。使用 VS 2022 的 CMake、CTest 及 Ninja，本机 .NET SDK 9.0.315 和离线 win-x64 运行包 8.0.28（仅记录实测版本）。未调用整条部署脚本。与 r2/v3 捕获相比，代码改动限于 `ExportTransaction.cs` 和 `ExportTransactionTests.cs`。

| 配置 | 原生 Ninja | 托管警告 / 错误 | CTest 登记数 | inputs-v4.txt SHA-256 |
| --- | ---: | ---: | ---: | --- |
| Debug | 322/322 | 0 / 0 | 223 | `50DD146AA3AA219BB721727B70EF83ABBF48FDD26CA3A369339081089B05C966` |
| Release | 322/322 | 0 / 0 | 224 | `840469042D4D1B997B9C8BB061BC9D74146C4DCEF63D3739997BC95F7B7B4BCA` |

- 每配置 75 个托管项目（解决方案 64 + 附加 11）。Debug 日志 `native-a340f8de70294031aee2d6a9a9867f25.log`、`build-da7c9e9e42494360ba4843e1b0f96b9a.log`；Release `native-d75dbe634d3c417b956048083916ec84.log`、`build-f2e67a755686486aad1533c280917f74.log`。
- 冻结 5,624 条仓库输入，另含原生 34、发布资源 65、托管 75、工具 4、测试清单 4、SDK 与离线包各 1、正式安装 155 及其 journal。报告与链接在验证结束后整理，未将新文档冒充冻结输入。
- `ctest -N` 与 `ctest.json` 按编号、名称逐一对应。每配置比 r1 新增两个真实 apphost 拒绝入口。使用 `--no-tests=error -j 1`，没有调高原超时。`switch-v4.xml` 单独验证的事务入口在 core 内重复运行，只计一次。

### 入口计数

| 本轮 JUnit | Debug | Release | 验证内容 |
| --- | ---: | ---: | --- |
| `core-v4.xml` | 20/20 | 20/20 | 物理、组合与插件、离线编译、受检安装、重启、预检、冷 Cook、热路径、渲染、导出事务和两个成品拒绝入口 |
| `matrix-v4.xml` | 8/8 | 8/8 | 每种配置各跑一整轮成品组合，未拼接旧轮次 |
| `fixes-v4.xml` | 4/4 | 4/4 | DX11 参考采集、完整渲染、托管姿态、场景渲染 |
| `other-v4.xml` | 31/31 | 31/31 | 其他关联回归，含原始编辑器服务和 Player 入口 |
| `NcmaWindowsGame.Soak` | 不登记 | 未执行 | 独立前台长稳，原失败保留 |

- `out/verification/m96/r3/coverage-v4.csv` 按配置、编号和名称列出全部 447 行、原入口或补充入口、分组、状态、耗时和 JUnit 哈希。表的 SHA-256：`5347F51494913D22AA076B044E31BF53DD5C6E208C7D08838E85811130FA7302`。每配置 160 个不在本次选择范围的入口（143 个原入口 + 17 个 M8.7 补充入口）列为 OutsideScope，不当作已验证。Release 长稳另列 PendingForeground。
- 回归仍使用先前 M2.7 固定样例，不将其算作新导出的产品。M2.7 两份包索引、M2.8 两配置参考图及夹具说明在本轮前后哈希一致。正式安装 `out/bin/NcmaEngine.exe` SHA-256 为 `274FE4580535748318981BC8C3377B981FB705C66585003A4F4A1372553670BF`，`out/deployment/editor-journal.json` 为 `E585FD95C25EC9AD5E57A434C96FD18E90A993FF72BDDFA9ECBDF626E32AD0F0`，未更换。

## 负例与切换故障

- 每种配置在 FrameworkDependent 和 SelfContained 下各从独立 Flat 工程构建一个成品。在新目录生成 5 种故障副本，分别运行真实 apphost，最后核对没有安装、没有写入游戏设置或存档、未发出就绪通知，且原暂存包身份未变。每种模式 6 个断言组；这不是 6 个独立 CTest 入口。
- 开发参数返回 2；缺少渲染器和等长修改场景使文件清单不一致，返回 3。给运行清单追加空格并重建外层索引也返回 3；外层清单通过，内嵌内容绑定仍然拒绝。ABI 负例在新目录使用本次构建的 `NcmaFixtureWrongMajor.dll`；Renderer 请求 1.2，夹具只接受 minor 0，协商阶段即拒绝，并非声称继续校验了表内的主版本号。重建的外层索引通过。回执要求 `renderer`、`PluginModule.Check`、`dependency_failed`、退出 3、帧/Tick/存档提交/播音均 0、无关停错误。参见[成品负例](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.Refusals.cs)。
- r2/v1 Release 两个负例入口各 5/6：退出条件正确，但两个新项目在启动时都多出空的 Settings 目录。已改为[读取不创建数据目录](../managed/Ncma.Player.App/GameStorage.cs)，第一次提交写入时再创建；非目录和重解析点仍拒绝。原日志 `Release/refusals-v1.xml` 保留。r2/v2 双配置 `refusals-v2.xml` 均 4/4；不计入 r3/v4。
- r2/v2 Release `matrix-v2.xml` 为 7/8。SC-Flat 样例 `2523058281ed43fc` 在 SwitchIntent 后 IOException。候选退出 0，目标不存在，暂存 234 个文件（含索引）77,606,305 字节均与清单一致。未确定具体占用或调用位置，保留目录和原回执。v3 新增切换前验包、目标检查、移动、移动后复核、落日志的受限错误码（不收集路径或异常正文）。[持有文件的负例](../managed/Ncma.Editor.Services.Tests/ExportTransactionTests.cs)证实切换前复核返回 `export_switch_verify_io_80070020`、候选包保留；不证明以往故障成因相同。没有自动重试目录移动、降低独占要求或放宽超时。
- r2/v3 Debug `matrix-v3.xml` 为 7/8。SC-ActionBoth 样例 `750ec3b301bd42e4` 暂存启动退出 0，在 SwitchIntent 后报 `export_switch_verify_io_80070020`，未移动，目标不存在；暂存 258 个文件（含索引）87,508,473 字节，清单一致。可定位为切换前共享冲突，无法确定持有者。Release 8/8；两配置核心和 fixes 已通过，未执行 other 组。原失败目录和记录保留，不从失败任务继续切换。
- r3/v4 仅在新任务切换前的[候选包独占复核](../managed/Ncma.Editor.Services/ExportTransaction.cs)遇到 Windows `0x80070020` 时等待。首次冲突后共用 2,000 ms 预算，25/50/100/200 ms 退避，单次上限 200 ms。每次重新验证证据、目录身份和完整文件清单、内容及独占条件；逾期结果不采信。证据错误、目标变化、取消或其他 I/O 错误不按共享冲突重试。移动、备份、回滚和启动都不重试。2 秒是就绪复核预算，不是整个事务或夹具的总时限，未改变入口超时。
- 测试单列持续占用、释放、取消、内容变化和目标被占用。持续占用最终仍报原共享冲突，未切换；不对旧失败目录重试。

双配置 `core-v4.xml` 中事务组分别为 12/12，以下为夹具端到端用时（毫秒），包含准备与断言，不是只读等待本身的计时。`released` 要求两次启动、一次安装；其余三种短路径要求只启动候选且未安装。持续占用和三个拒绝分支均不把候选当作已安装成品。

| 配置 | 持续占用 | 释放 | 取消 | 内容变更 | 目标被占 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Debug | 2105.65 | 130.47 | 92.22 | 118.11 | 129.95 |
| Release | 2132.71 | 132.51 | 88.18 | 122.22 | 126.15 |

启动拒绝证据编号（FD / SC）：Debug `0aa674ef59e64aee` / `ffc272694a334cb8`，Release `eb84354dac734514` / `c45bb0a1698f4c3f`。四个入口各 6/6。每个 ABI 负例的日志哈希对应唯一进程报告，用户数据只有日志，无 Settings / Saves。

## 成品、回执和运行时

本机 `out/verification/m96/r3/artifacts-v4.csv` 逐包列出项目、模块、运行时、文件数、字节数、ZIP / 计划 / 索引 / 最后一条日志 / 三份启动报告的 SHA-256、复核次数与帧数据。该表 SHA-256：`E4121108785567A203CD6DBD3FE52F9AF0DA885AA91CF9DF87494B95B4620D9B`。原始证据见 `out/verification/m9w/<证据编号>` 与独立项目在本机的 Player 日志。

- 对比 2,476 个已安装文件（含索引），16 组执行各有 8 条顺序与前序哈希一致的事务记录。仅 Debug SC-Flat 的 Installed 记录标记 `export_switch_ready_after_1_rechecks`；完整只读复核一次后就绪，切换仅执行一次。其余 15 组无额外复核。
- 每组分别暂存、安装、ZIP 解压搬移启动，共 48 份真实 apphost 正常退出报告。日志身份、清单、加载模块与类型匹配，验证和关停无错误；这 48 份均未观测到暂停。FD 从包外加载共享 .NET 8，SC 使用随包运行时。搬移测试的只读共享锁和空工作目录不能替代无写权限的 NTFS 目录或干净目标机。
- 物理位掩码 0/1/2/3 依次为关闭、Box2D、Jolt、双求解器。0 不带 `NcmaPhysics.dll`；其他三者每配置共用一份物理内核并保留两套许可。Flat/FlatBox 仅带 Flat2D 着色器，不带场景资产包、骨骼内核或阴影库。动作包有 4 个阴影着色器及一份 defaults.json。实际加载的原生插件清单与包内插件相同。DX11 内核、托管模块与注册类型仍共享，不声明完整 L2 二进制裁剪。
- 验证宿主独立回放每个样例，按键暂停和输入失焦各一次，均恢复；静音开关、确认保存与画面变化通过。平面样例提交 2 次提示音；动作样例真实命中一次、提交 3 次音效，均无丢弃。回放不计入 48 次启动，不代替手感、听感和画面签收。
- 搬移启动短测中，8 个动作样例分别出现一次超过 80 ms 的帧间隔，Debug 最高 106.05 ms、Release 最高 97.84 ms。8 个平面样例均为 0 次。这是启动短测中的实测记录，不是 E5-D 性能验收，也没有据此归因。

| 配置 | 成品 | CLR 来源 | 文件 | ZIP 字节 | 异地帧 / Tick | 回放按键 / 失焦 ms | 异地 p95 / 峰值 ms | >80 ms | 证据编号 |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| Debug | FD-Flat | shared-net8 | 50 | 2147041 | 128 / 130 | 46.93 / 32.70 | 16.9 / 70.71 | 0 | 9d21acf7400a46c6 |
| Debug | FD-FlatBox | shared-net8 | 54 | 3734340 | 127 / 130 | 41.12 / 33.05 | 16.9 / 77.02 | 0 | 0de5799967b94f96 |
| Debug | FD-Action | shared-net8 | 73 | 3982952 | 128 / 135 | 42.54 / 34.70 | 18.1 / 106.05 | 1 | 5070b37f2aff465f |
| Debug | FD-ActionBoth | shared-net8 | 74 | 3983315 | 131 / 137 | 43.79 / 32.87 | 18.4 / 90.88 | 1 | 93e35825a0b04486 |
| Debug | SC-Flat | bundled | 234 | 38260545 | 128 / 130 | 46.81 / 32.22 | 16.9 / 63.15 | 0 | b422fdae88584185 |
| Debug | SC-FlatBox | bundled | 238 | 39847810 | 129 / 131 | 46.33 / 32.53 | 16.9 / 68.86 | 0 | e9389d42b56c4e3a |
| Debug | SC-Action | bundled | 257 | 40096689 | 128 / 134 | 47.18 / 33.18 | 18.3 / 91.46 | 1 | 3a810752e3994890 |
| Debug | SC-ActionBoth | bundled | 258 | 40096779 | 132 / 138 | 42.92 / 33.49 | 18.4 / 96.08 | 1 | 1e7edc33141646d5 |
| Release | FD-Flat | shared-net8 | 50 | 1609632 | 132 / 135 | 46.37 / 32.86 | 16.9 / 74.34 | 0 | 50738021cfef4238 |
| Release | FD-FlatBox | shared-net8 | 54 | 2321133 | 128 / 130 | 45.91 / 33.15 | 16.8 / 70.25 | 0 | 01f99669b8e84e74 |
| Release | FD-Action | shared-net8 | 73 | 2497190 | 130 / 135 | 44.65 / 33.05 | 17.3 / 80.84 | 1 | 5c6f241388c348d7 |
| Release | FD-ActionBoth | shared-net8 | 74 | 2497591 | 132 / 137 | 44.47 / 32.86 | 17.5 / 86.55 | 1 | ae4794d89408478e |
| Release | SC-Flat | bundled | 234 | 37723076 | 132 / 134 | 46.30 / 32.98 | 16.9 / 65.65 | 0 | 94ac5bce8e284bc5 |
| Release | SC-FlatBox | bundled | 238 | 38434583 | 130 / 132 | 45.29 / 32.94 | 16.9 / 70.44 | 0 | 636f799392b84bb1 |
| Release | SC-Action | bundled | 257 | 38610969 | 132 / 138 | 48.85 / 33.15 | 17.4 / 96.47 | 1 | 7af7c654d7164138 |
| Release | SC-ActionBoth | bundled | 258 | 38610868 | 132 / 139 | 42.01 / 33.33 | 17.4 / 97.84 | 1 | dd1c969e4cb340a1 |

## 热路径，固定输入 ABBA

口径、预算、样本量见[事先登记的开销对照](M9_WINDOWS.md#开销对照先定口径再运行)。直连为 A；按插件选择后绑定同一实现为 B。下表前六个数值列均为微秒 p50/p95/p99；GPU 列是测得的 HUD 工作时间 p95（有效样本数），不能当完整帧耗时。最后一列是固定步线程平均分配。

| 配置与轮次 | 固定步 | 伤害 | 姿态 | Box2D 原生步 | 提交 | Present | GPU ms | B/步 |
| --- | --- | --- | --- | --- | --- | --- | --- | ---: |
| Debug A1 | 12166.9/15466.9/17375.9 | 26.1/44.9/51.3 | 12071.6/15298.9/17254.4 | 240.9/389.9/402.5 | 30/43.2/146.8 | 69/97.9/143.3 | 0.002496 (256) | 13384 |
| Debug B2 | 11805.2/14831.4/15866.4 | 25.4/42.3/47.7 | 11698.3/14680.2/15612 | 256.8/403.8/465.3 | 27/38.9/112.8 | 60.1/84.7/102.4 | 0.002432 (256) | 13384 |
| Debug B3 | 11586.3/14821.3/15881 | 25.6/42.7/53.7 | 11476.9/14692.1/15741.9 | 264.2/400.9/410.9 | 34.2/45.4/135.9 | 77.6/103.6/118.5 | 0.002496 (256) | 13384 |
| Debug A4 | 11611.5/14084.2/15682.5 | 25.3/41.7/47.7 | 11500.7/13982.1/15532.2 | 270.6/395.4/416 | 28.4/41.6/114.6 | 66.4/96.2/131.9 | 0.002336 (256) | 13384 |
| Release A1 | 180.4/220.7/228.6 | 22.9/29.6/31.4 | 128.3/145.8/151.4 | 22.5/28.8/37.4 | 25.8/36.3/105.8 | 72.7/98.9/153.3 | 0.002464 (256) | 13352 |
| Release B2 | 196.3/244.7/268.6 | 24.3/30.6/53.8 | 131.5/152.1/167.1 | 32.1/41.6/45.6 | 25/36.2/119.3 | 65.2/95.3/98.7 | 0.0024 (256) | 13352 |
| Release B3 | 166.8/206/210.3 | 20.1/29.2/30.8 | 115.7/144.9/147.5 | 32.2/38.4/45.4 | 29.8/52/171.9 | 85.2/124.2/225.4 | 0.002528 (256) | 13352 |
| Release A4 | 138.5/205.7/211.3 | 16/29/31.2 | 99.7/144.1/148.7 | 22.7/37.8/43.9 | 25.7/36.2/130.4 | 72/105.4/181.8 | 0.002464 (256) | 13352 |

- 证据：`out/verification/m9/hot-<配置>/scene-fixture/<编号>` 的 `hot.json` 和 `dispatch.json`；Debug `1050efb994504c9ba36ed1e749e6f0ab`，Release `30d077d9cbfd40b38e0417fc849e7788`。
- 两种配置分别核对 102 条绑定层 IL 调用边；插件查找、描述解析、反射调用和同步 IPC 计数均为 0。这是限定范围的检查，不覆盖任意项目代码。每配置四轮的任务图、输出、刚体与像素摘要一致。每轮姿态 ABI 256 次、骨骼 262,144 个、求解器 512 批、UI 256 次提交 / 512 个绘制，UI 追加上传 0。
- 伤害、姿态、绘制分配均为 0 B。固定步分配非零，A / B 之差为 0。求解器每轮处理 1,838,080 B；姿态驻留 7,024 B，UI 驻留 39,028 B。没有将传输量、驻留与托管分配混算。

## 目标机交接

本地 `out/verification/m96/r3/Windows-v4` 为本轮 **Release 测试包**。八个 ZIP 复制前后逐个核验哈希，并从交接目录直接读取所有 1,238 个归档文件，逐项对照已运行成品的文件名、长度与 SHA-256。总压缩大小 162,305,042 字节。附 `README.md`、`SHA256SUMS.txt`、`packages.csv` 和 `acceptance.csv`。散列用于核对内容一致性，不能代替来源验证。不要混用上轮的 ZIP、项目 ID、存档或验收表。

请按[离机步骤](M9_WINDOWS_TARGETS.md)将各 ZIP 解压到独立短目录，用普通用户运行 `NcmaPlayer.exe`。A 机只装 x64 .NET 8 运行时，测试 FD 四包；B 机无现代 .NET，测试 SC 四包，并用 FD-Flat 检查缺运行时提示。9 行全部留作 Pending；不得以开发机、虚拟机或模拟输入代填。

| ZIP | SHA-256 |
| --- | --- |
| FD-Flat.zip | `2D5662AFAC0B4CF91CA1A6077B0D470238A65694DDAE135CAA30C413215913F9` |
| FD-FlatBox.zip | `FF3DB78A6F1149B75558BF543C455E3259E708BC942FB3FD22C131E7119F5A3A` |
| FD-Action.zip | `43EE49F61C26E271AEF6952FD40F00B6733C2D247FA9E7DF6BD60250B0676BE0` |
| FD-ActionBoth.zip | `65C05726C7DCCE2A7CA9E77214E284F1D4B00105FDC0A86520CD0B4E55ADE60C` |
| SC-Flat.zip | `BFA42814701004A1F8C5B1AFB318E6D0A050B28D09850A3CE9FBCA4C4E4B9D5A` |
| SC-FlatBox.zip | `22C7015EB9EBA84D171C43481A043BD7E1388AD94B5B90B8E5B541FB806DF4FB` |
| SC-Action.zip | `B49BD7559EA37FEEAE2FC24FE6E79F7733F5E6084709C87B05D0BECFBAAA361B` |
| SC-ActionBoth.zip | `640609129868A517103D4E62120473C69D07D24D611A7B55720FC122F2595FAA` |

## 长稳复测与待验收项

本轮未启动第三次一小时长稳。历史两次分别提前关窗和活跃 Tick 不足。第二轮计时 3,601.369 秒，退出时为 Paused；该轮没有分项计时，不能确定具体暂停原因。后续须用新捕获和原入口完整运行，不能拿短测或计时满一小时代替。当前程序仍会在失焦或窗口不可呈现时暂停。新报告中的 `game.cadence.pauses` 按已观测帧间隔累计，归因于区间起点的状态；只保留总数、分项和末帧状态，不采集桌面、按键序列或其他窗口标题。输入失焦包含最小化；不可呈现另计。`keyMs` 和 `scriptMs` 区分 P 与脚本请求；同一段时间可能同时归于失焦和按键，`totalMs` 只累计一次。这里只统计最后一次观测前的帧间隔，不含进程启动和关窗清理。

**不改运行策略的复测（推荐）**：使用已经授权且可连续保持前台的 Windows x64/DX11 测试桌面，按下方复测命令选原 CTest。人工只负责确认启动条件和提供完整空闲时间，由测试自动采样、受控关窗和核对回执；不可锁屏、最小化或切换窗口。不得通过模拟按键、强抢焦点、禁用锁屏或改动玩家版暂停行为来跑分。若只能使用共享桌面，这项验收继续保留。另设后台运行配方将改变被测行为，应另行评审，只能作为补充测试。

**仍需独立证据**：仅有 x64 .NET 8 运行时和无现代 .NET 两台干净实体目标的实际启动、缺运行时提示、搬移、只读权限及 DPI 测试；真实玩家画面、动作音效与按键、设置和存档复进。M8.7 和 E5-D 的保留项不由 M9 代签。

### 复测条件

须独占一个可交互的 Windows x64 DX11 桌面。游戏在后台时即使仍可见也可能暂停。预留完整一小时及准备、回收时间；确认窗口能始终保持前台，期间不要切到编辑器、终端或聊天窗口，不按 P、不锁屏、不最小化、不手动关窗。请勿为测试更改系统安全策略。没有独立桌面时保留未验收。

以下为独立新轮次 `r4` 的例子；若已用过该名称，所有路径和参数一起换成新编号。每条命令单独执行，检查退出码，不覆盖历史输出。

1. 在开发验证机按[准备手册](M9_WINDOWS.md)使用新的轮次目录，空目录重建 Release、登记 CTest 和输入清单。与 r3/v4 不同的源码使用独立记录。不得用双击交接包计时替代 CTest；该入口还要构建、核对、搬移和控制关闭。

```powershell
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Native -Configuration Release -Run r4 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Managed -Configuration Release -Run r4 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Assets -Configuration Release -Run r4 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage List -Configuration Release -Run r4 -Revision v1
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Freeze -Configuration Release -Run r4 -Revision v1
```

2. 在仓库根仅选 `NcmaWindowsGame.Soak`，保留原 4,800 秒入口上限。使用与准备阶段相同的 CTest，确保输出文件不存在。

```powershell
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\ctest.exe' --test-dir out/verification/m96/r4/Release/native -C Release --no-tests=error -R '^NcmaWindowsGame\.Soak$' -j 1 --test-output-size-passed 2000000 --test-output-size-failed 2000000 -O (Join-Path (Get-Location).Path 'out/verification/m96/r4/Release/m9-hour.log') --output-junit (Join-Path (Get-Location).Path 'out/verification/m96/r4/Release/m9-hour.xml')
```

3. 保存 CTest 退出码，即使失败也要独立执行以下核对。`Verify` 只检查输入一致性，不把失败、少跑或中断改判为通过。

```powershell
pwsh -NoProfile -File scripts/Prepare-M9Windows.ps1 -Stage Verify -Configuration Release -Run r4 -Revision v1
```

4. 同时核对 `m9-hour.xml` 只有一个具名测试且无失败、错误或跳过；按日志对应的独立样例编号查 `observations.jsonl`、`relocated.json` 和用户数据下的 Player 关停报告。核实游戏与构建身份，逐项对照[长稳阈值表](M9_WINDOWS_ACCEPTANCE.md#长稳)，记录状态、时间与增长量。缺证、漂移或任一门槛不足都不能签收。
