# M10 项目工作区实施计划

**2026-12-29 · M10.1～M10.4 已实现，M10.5 本机自动验证通过，人工签收待完成。** 从空目录创建场景、编译和绑定 C# 行为、试跑、重开、启用可选本机回环，并从同一工程导出试玩版与正式版。参阅[工作区操作](M10_WORKSPACE.md)与[自动结果、复测和人工待办](M10_VERIFICATION.md)。

[范围](#范围与已有基础) · [创建与重开](#m101-新建与重开) · [工作区](#m102-统一项目选择) · [脚本与试跑](#m103-脚本与-play) · [插件与联网](#插件分层与联网) · [发布](#m104-试玩与发布) · [验收清单](#m105-联合验收) · [版本路线](ROADMAP.md#m9-之后的版本路线)

## 范围与已有基础

主线沿用 Windows x64 / DX11 和 v2 项目。保留 v1 入口与 M9 独立 Player。M10 不改变 [M9.6 实机验收](ROADMAP.md#接下来的验收顺序)或 M8.7 的结论。下表记录阶段开始时的基础与实施范围。

| 已有入口 | M10 要解决的问题 |
| --- | --- |
| [新窗口打开项目](../managed/Ncma.Editor.App/EditorProjectLauncher.cs)检查 v1、DX11 与空插件覆盖。[作者项目读取器](../managed/Ncma.Export/AuthoringProject.cs)能解析 v2 | 从统一入口区分格式，直接创建和重开 v2。只读查看无需执行项目代码 |
| [场景工作区](../managed/Ncma.Editor.Services/EditorWorkspace.cs)、[插件选择](../managed/Ncma.Editor.Services/PluginSettingsSession.cs)和[构建设置](../managed/Ncma.Editor.Services/GameExportWorkspace.cs)各自验证输入 | 让各面板明确指向同一项目和配置，保留各自的编辑、授权和撤销边界 |
| [脚本验证](../managed/Ncma.Editor.Services/ExportScriptModel.cs)、[运行组合](../managed/Ncma.Export/RuntimeBuildGraph.cs)、[Play 改动审阅](../managed/Ncma.Editor.Services/EditorRuntimeChanges.Apply.cs)已有代码路径 | 把创建脚本、定位编译错误、绑定、试跑和恢复串起来。默认编辑器进程继续隔离未经批准的项目代码 |
| [M9 配置与成品](M9_WINDOWS.md)已有依赖预检、构建与安全替换 | 加入可编辑的 Demo 配置，并在试跑与成品之间核对同一组已保存输入 |

**顺序**　M10.1 先交付可重开的工程。M10.2 让各面板共用它。M10.3 完成无插件试跑后再接入可选联网插件。M10.4 用同一工程交付两个独立成品。M10.5 汇总同一批输入的验证结果。新平台、通用 Prefab、在线插件市场和正式跨机联机留在各自路线中。

## M10.1 新建与重开

**交付物**　项目入口提供“新建项目”“打开项目”和创建预览。先实现无自定义插件的最小模板。以[最小工程](../engine/assets/examples/export/Minimal/Minimal.ncmaproject)核对格式，每次新建独立分配非空 `ProjectId`。以下用 `Beacon` 说明目录关系。

```text
Beacon/
  Beacon.ncmaproject
  Scenes/Main.ncmascene
  Scripts/Game.cs
  Settings/BuildProfiles/Release.ncexport
```

| 步骤 | 应完成的工作 | 失败时的处理 |
| --- | --- | --- |
| 预览 | 选择父目录、项目名和模板，列出目标路径、新 ID 与待写文件。支持中文和空格 | 路径越界、重定向、目标非空或文件名冲突时指出具体路径。取消预览不落盘 |
| 创建 | 在新建的同卷暂存目录中生成 v2 项目、合法场景、最小 C# 行为和显式 Release 配置。核对清单、脚本根、场景和配置，再次确认目标身份后发布 | 目标出现外部文件即停止。中断后只识别本次创建记录与文件，报告可恢复位置，保留用户原有内容 |
| 重开 | 区分 v1 与 v2。v1 保留 [ProjectContext](../managed/Ncma.Application/ProjectContext.cs) 和原信任提示。v2 先加载数据并展示入口、依赖和诊断 | 未知版本、损坏输入、缺场景时不猜测格式，不改写原件，不加载程序集。失败不替换原工作区 |

**实现入口**　[创建预览与同卷发布](../managed/Ncma.Editor.Services/ProjectCreation.cs)生成[内置模板](../managed/Ncma.Editor.Services/StarterProject.cs)，用 `AuthoringProject.Load` 与 `ReadProfile` 复核显式 Release。[窗口入口](../managed/Ncma.Editor.App/EditorProject.cs)区分两种格式。重开沿用原身份，另建工程分配独立 ID。

## M10.2 统一项目选择

**交付物**　一个窗口只绑定一份项目会话，标题与构建面板同时显示项目名、根目录、当前配置和已保存状态。另开项目默认使用独立窗口。无需在运行中热换项目。

| 谁持有数据 | 记录内容 | 失效与恢复 |
| --- | --- | --- |
| 编辑宿主的项目会话 | 规范路径、文件身份、`ProjectId`、窗口会话代次、当前场景与配置 ID | 同名目录或复制项目不能凭 ID 共享审批。关闭、重新打开、改变配置时废弃旧的运行和构建请求 |
| 各文档工作区 | 场景、UI、动画图及插件草稿的版本、未保存标记和既有历史 | 切换前列出未保存内容，可保存、返回或按原规则明确放弃。任何一项取消都不悄悄丢弃其余草稿 |
| 运行与构建请求 | 本次配置、已保存输入摘要、工具和组件组合、审核范围 | 文件外部变动、延迟回调或旧窗口结果到达时重新比对。过期结果仅供查看，禁止启动、替换或写回 |

复用 [PluginProjectSnapshot](../managed/Ncma.Editor.Services/PluginProjectSnapshot.cs) 的修订信息与 [GameExportWorkspace](../managed/Ncma.Editor.Services/GameExportWorkspace.cs) 的物理身份检查。场景服务继续持有编辑历史。响应该项目的对象选择、脚本绑定、插件草稿与发布操作都核对会话代次。打开一份未保存场景并另开同名工程，是这一阶段的首个交互用例。

## M10.3 脚本与 Play

**交付物**　从对象检查器创建或选择 `Scripts/` 里的 C# 行为。用“按键移动一个对象”验证从脚本到场景的全过程。项目源码可在外部编辑器修改，M10 不要求内置完整 IDE。

1. **创建和绑定。** 预览脚本路径与类型名，拒绝覆盖。先保留待绑定意图，编译和类型检查通过后才把绑定写入当前文档的一次可撤销编辑。撤销绑定不自动删除源文件。
2. **编译和纠错。** 对已保存的代码、引用、插件选择与工具生成受检输入，复用离线准备与分步审批。诊断显示相对文件、行列、错误码和所在配置。失败保留上一份有效产物，清楚标出版本过期，不自动拿旧代码试跑。
3. **启动与暂停。** 重新核对输入和执行授权，在受信运行宿主中按当前配置装配。保持一个运行实例一个 World、唯一 `CompositionRegistry.Build()` 和既有调度器。首版沿用暂停、单步和停止，不在运行中替换组件表或 ABI。
4. **停止与写回。** 停止后编辑场景保持原样。仅对显式选择且通过差异审阅的本地改动开放既有写回途径，拒绝旧代次、已删除对象和未授权字段。联机临时状态不能进入场景历史。关闭失败保留诊断和重试入口。

### 插件分层与联网

M10.2 负责显示插件关系，M10.3 负责试跑，M10.4 负责验证实际入包。完整定义见[引擎内核与项目插件](ARCHITECTURE.md#底层插件与开发层插件)，网络消息路径见[联网设计](NETWORKING.md#一次固定步)。

| 面向用户的操作 | 宿主和执行模块的责任 | 可见结果 |
| --- | --- | --- |
| 查看插件 | 管理器只列开发层插件，展示来源、版本、模块作用域、依赖和禁用影响 | 作者可追溯哪些配置依赖该功能。计算内核只出现在构建或性能诊断中，没有独立安装和启停操作 |
| 启用联网 | 选择 `game.network`。传输、会话、同步和编辑检查由插件内不同模块承担 | 只需一个项目插件。缺模块、作用域错误、版本冲突和强引用在启动前定位 |
| 运行本机样例 | 在受信试验宿主中用插件内的回环传输连接两个隔离的模拟实例。仅在显式选择联网试验配置时建立会话 | 同一移动输入只应用一次，观察端读到已提交位置。断线重连后，旧代次输入无效。停止后连接、任务和映射释放 |
| 关闭联网 | 核对引用，再次组合并重启。禁止把开关变更当作正在运行的会话已切换 | 默认离线工程可独立编辑、运行与导出，能分别查看激活、注册、编译、入包与实际加载状态 |

**接入顺序。** 先用[项目清单示例](NETWORKING.md#两份配置的最小对照)验证单插件内部依赖。让插件面板、试跑和构建复用[项目快照](../managed/Ncma.Editor.Services/PluginProjectSnapshot.cs)的同一份已审阅输入，内容变化即重新预检。试跑使用受信测试模块，不扩大现有编译配方。外部来源的候选清单仍须单独核对。项目内回环无需额外的引擎插件目录。

**性能边界。** 常规网络收发、会话管理和同步规则留在联网模块。若快照差异计算成为瓶颈，先固定输入并取得参考结果，再比较批量内核的端到端耗时、分配和复制成本。引擎内部优化不得改变项目清单、授权或游戏语义。

## M10.4 试玩与发布

**交付物**　从当前工程创建 Demo，预览相对 Release 的差异，分别运行并导出。沿用 [ProfilePolicy](../managed/Ncma.ProjectModel/ProfilePolicy.cs)、[ExportPlan](../managed/Ncma.ProjectModel/ExportPlan.cs) 和 [M9 发布事务](M9_WINDOWS.md#从作者项目到成品)。

| 配置 | 场景与插件 | 预期结果 |
| --- | --- | --- |
| Release | `Scenes/Main.ncmascene`，显式限定正式内容。默认离线 | `Release` 编译，数据槽 `game`，成品独立启动 |
| Demo | 新增 `Scenes/Demo.ncmascene` 并登记到项目场景集合。显式指定试玩入口和场景子集，排除正式版专属资源 | `Release` 编译，数据槽 `demo`。首次启动不读正式进度。变更试玩内容不改写原 Release 配置 |
| Development 联网试验 | 显式选择联网插件，在开发宿主运行本机回环 | 核对内部模块绑定与停止回收。试验配置不用于分发，检查工具不进入游戏成品 |

**按顺序交付**

1. 创建 Release 时就写明正式版的场景范围。创建 Demo 时展示对项目场景清单、新场景和配置文件的完整差异。复用编辑事务，外部冲突或中断时可恢复，禁止只写半份配置。参照[灯塔岛正式版](../engine/assets/examples/export/Island/Settings/BuildProfiles/Release.ncexport)和[试玩版](../engine/assets/examples/export/Island/Settings/BuildProfiles/Demo.ncexport)。
2. 逐配置对比入口、场景、静态和动态资源、插件提供者、运行时、许可及存档槽。用当前保存版本生成计划，预览后任一依赖变化都使原审批失效。默认单机项目无须登记联网插件。若项目已启用联网试验，发布配置应显式排除其专属插件，并复核共享脚本没有强引用。未登记联网插件的项目不要生成指向未知 ID 的排除项。
3. 复用离线准备、受控构建、暂存核对、目标替换和 ZIP 解压复验。目标被占用、切换中断或内容被外部修改时，按原流程保留上一份可用成品和用户数据。核对最终文件、类型和加载记录，区分功能停用与物理移除。
4. 在无作者工程的环境启动两份成品，核对场景、移动行为、重开存档与隔离。正式游戏排除 Editor、开发 AI、MCP、Python 工具、仅供试验的传输实现、项目源码和凭据。若实际提供联网成品，须另验相应运行模块与传输后端，不能借用离线或回环成绩。

## M10.5 联合验收

**验收状态**　Debug 和 Release 各通过 4 个 M10 专项入口、43 个相关回归入口及 68 个界面用例。详见[联合验证记录](M10_VERIFICATION.md)。[从空目录到独立成品的人工流程](M10_VERIFICATION.md#人工签收)仍待签收。

| 编号 | 操作与判定 | 适合扩展的既有用例 |
| --- | --- | --- |
| A01 | 中文及空格路径新建、重开、另建同名工程。重开身份不变，另建身份不同，v1 示例不改写 | [项目清单](../managed/Ncma.Application.Tests/ExportManifestTests.cs) |
| A02 | 预览取消、目录碰撞、目标被替换、写入中断。原文件逐项不变，恢复路径明确，不运行脚本 | [文件与事务](../managed/Ncma.Editor.Services.Tests/ExportTransactionTests.cs) |
| A03 | 两窗口分别保留场景、UI 和动画草稿。切换取消、外部修改及旧回调都不能写入另一个工程 | [工作区交互](../managed/Ncma.Editor.Services.Tests/WorkspaceInteractionTests.cs) |
| A04 | 写错脚本，定位后修复，绑定并移动对象。过期代码不能自动运行，停止后场景复原，显式写回可撤销 | [Play 写回](../managed/Ncma.Editor.Services.Tests/RuntimeChangeApplyTests.cs) |
| A05 | 对比战斗与物理插件。验证缺失、多解、禁用、过期候选和循环依赖。预检失败不产生半生效组合 | [解析](../managed/Ncma.Application.Tests/PluginAnalysisTests.cs) · [组合](../managed/Ncma.Application.Tests/PluginCompositionTests.cs) |
| A06 | 分别在未安装联网、安装但关闭、显式开启回环下运行。验证重复输入、队列上限、重连与退出回收 | [联网验收表](NETWORKING.md#验收与后续范围) · [双端用例](../managed/Ncma.Editor.Services.Tests/M10WorkspaceTests.Network.cs) |
| A07 | 从同一项目生成两份包。检查入口、插件、依赖、存档槽和重开结果，确认 Demo 未带入正式版专属内容 | [游戏导出](../managed/Ncma.Editor.Services.Tests/GameExportTests.cs) · [搬移](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.Relocated.cs) |
| A08 | 审批后修改脚本或插件、占用目标、注入切换失败。旧包可启动，备份与用户数据完整，过期授权无效 | [拒绝路径](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.Refusals.cs) |
| A09 | 同一输入对比直接绑定与插件选择后绑定的固定步。输出一致，热循环内插件查找、反射派发、同步 IPC 各为零 | [双端测量](../managed/Ncma.Editor.Services.Tests/M10WorkspaceTests.Benchmark.cs) · [调用点核对](../managed/Ncma.Editor.Services.Tests/M10WorkspaceTests.Calls.cs) |

**签收方式**　按编号保存输入标识、构建与运行日志、实际模块、启动与退出结果、失败原因、恢复证据和人工记录。A09 运行前固定硬件、负载、时间及资源预算，保留帧耗时分位数、分配、驻留和回收数据。未测项标为未测，原始失败和复测分别留存。只有从空目录到独立成品的人工流程与全部适用用例都有证据后，才能判定 M10 结项。编辑器部署和 Git 推送单独处理。
