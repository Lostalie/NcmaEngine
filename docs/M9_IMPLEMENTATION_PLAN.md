# M9 Windows 游戏导出与发布详细设计

**G V2.1 · 2026-12-28 推进 M9.6 联合验收。** 用户调整阶段顺序，保留 [M8.7 未结项记录](M8_4_TO_M8_7_CLOSEOUT.md)。作者项目、依赖预检、目标组合、物理与渲染迁移、插件审阅与受控写入、本地源码捕获、离线依赖准备、独立编译、产物静态验证与受控安装、重启、工作流、配置与构建预检见 A～I 实现记录，M9.2～M9.5 代码进度见文末 Windows 实现记录。现有功能与验收状态以[架构边界](ARCHITECTURE.md)和[路线图](ROADMAP.md)为准。各步下方为当时的开发记录；同源复测、保留项和适用范围见 [双配置结果](M9_WINDOWS_NATIVE.md)及[长稳与离机交接](M9_WINDOWS_SOAK.md)。

交付目标：在同一游戏项目选择发布配置，审阅依赖、权限及体积变化，生成可搬移的 Windows x64 游戏。玩家双击 EXE 后可持续游玩，无需编辑器、原始项目或开发工具。编辑器安装不是游戏导出，测试 Player 也不是成品。

## 1. 从用户选择到运行时

| 用户管理的对象 | 唯一职责 | 不得承担 |
| --- | --- | --- |
| GameProject · `.ncmaproject` | 一个稳定 ProjectId、游戏身份、默认入口、代码与资源范围 | 多产品容器；为每个画质档复制项目 |
| 开发层插件 · `.ncplugin` | 可选能力的描述、依赖、配置、贡献和交付单位 | 每帧转发请求、拥有全局组件副本、凭描述文件获得执行权 |
| BuildProfile · `.ncexport` | 同一项目的场景、插件选择、平台、质量、运行方式及输出策略 | 修改项目身份、绕过禁用项、携带密钥或执行任意命令 |

内部 **Module** 是职责清晰的代码单元，不是第四种用户配置。一个插件可贡献多个模块，必需模块无需插件外壳。简单项目把 `Scripts/` 当作默认 Runtime 模块，不要求创建 `Plugins/`。不增加 `.ncgame`、`.ncmodule`，不以发布配置复制 ECS 或项目资源。

建议目录：`Assets/`、`Scenes/`、`Scripts/`、`Plugins/Combat/Combat.ncplugin`、`Settings/Plugins.json`（项目选择与已批准配置）、`Settings/BuildProfiles/*.ncexport`。本机工具路径、目标绝对目录、凭据不写共享配置。存档按稳定游戏身份隔离；Demo、Benchmark 使用独立数据命名空间，不覆盖正式存档。

## 2. 插件与模块的硬边界

**先判可选性，再判调用方式，最后判是否需要独立编译。** 三项互不推导。不得按 DLL 数量定义插件，也不规定“调用 N 次才算热路径”。

| 场景 | 归属和调用方式 | 禁止或拒绝条件 |
| --- | --- | --- |
| 始终必需的基础设施 | Runtime、ECS、元数据、资源身份、调度、输入抽象保留在核心；最小编辑器、事务和插件管理留在编辑宿主 | 禁用 World、拆出第二个调度器、Player 依赖编辑器 |
| 配置、依赖检查、菜单、检查器、构建选择 | 插件管理层提供元数据与生命周期，按用户操作或输入版本变化重算 | 读取描述时执行代码、按帧扫描插件目录、逐帧重算依赖 |
| 每帧、固定步、逐对象/骨骼/接触点、渲染提交、UI 重排 | 由运行模块直接使用类型化组件、预绑定接口、批量缓冲或调度任务；不能由插件管理器中转 | 按名称找服务、反射派发、每元素装箱或分配、跨进程同步调用 |
| 一个功能既可选又高频 | 插件只选实现和注册模块；模块执行热循环。变更选择后重建组合、重启生效 | 每帧探测是否安装或在战斗中切换组件表；缓存跨 World 的借用指针 |
| 低频启动但数据量大的导入、Cook、批量生成 | Tool 插件负责入口，批处理模块或独立 worker 做计算，设置预算、取消和受控提交 | 按顶点或资产反射派发，在 tick 中等待工具或下载 |
| [引擎计算内核](ARCHITECTURE.md#底层插件与开发层插件) · 渲染、物理、数值计算 | C# 模块持有受检会话，初始化时验证 ABI/能力，按批次经薄 C ABI 交互 | 逐实体跨语言往返、跨边界传托管对象或 STL、建立第二份通用组件存储 |
| Python、模型与网络 | 异步有界消息。受检副本进出，结果在宿主同步点验证后消费。[联网插件](NETWORKING.md)独立于工具通信，内部模块负责传输、会话和同步适配 | 远端直接修改 World、Python Behaviour、在 GameObject 上引入 RPC 或复制职责 |

### 2.1 三种访问示例

- **战斗 → 角色**：Combat 插件声明依赖；Combat.Runtime 在组合时绑定组件合同。普通系统以预建 Query 批量处理；受调度的伤害任务只声明所需组件/资源并通过 `ScheduleContext.Read/Write` 访问。禁止在目标循环内调用 `GetPlugin("Character")`，也不把热访问改成每个目标发一条事件。
- **伤害 → HUD**：本次调度内，HUD 若要读取前一阶段写入的新生命值，不能直接重读初始组件列。生产任务声明资源写并 `WriteResource`，消费任务声明资源读及直接前驱，使用 `ReadOutput(producer, resource, destinationSpan)` 读取已可见输出；只需提交后状态时由呈现层读取已提交快照。保留 `cross_phase_component_read_requires_resource` 拒绝规则，不按图顺序偷偷共享可写引用。
- **可选物理 → 移动**：必需提供者缺失则预检失败；可选功能必须声明无物理的明确语义，组合时绑定无物理实现或不注册相应任务。Core 不反向引用 Jolt；切换项目选择不能让旧任务持有新会话句柄。

同一运行实例只有一个权威 World。游戏模块不得绕过线程亲和、命令批次、提交序列、冲突和预算检查。回调结束归还借用视图；创建/销毁及组件增删走现有结构批次，新实体初始化用结构添加而非写旧列。高频模块可以独立编译；低频功能也不必单独出 DLL。

### 2.2 迁移等级与可验证状态

| 等级 | 实现承诺 | 证明与降级规则 |
| --- | --- | --- |
| L1 功能插件 | 统一开关与生命周期；可共用程序集、原生 DLL 和生成根 | 禁用时不初始化该功能、不注册其执行任务/菜单，不再持有专属资源。共享类型仍可能注册、文件仍可能随包；如实列出保留原因 |
| L2 独立编译插件 | 独立的托管项目或受控原生构建变体，按目标组合生成引用和注册根 | 通过构建图、生成表、传递依赖、运行包、实际加载记录和负例共同证明裁剪。仍被依赖则保留并标明来源，要求严格排除则构建失败 |
| L3 生态插件 | 后续独立分发、来源治理、升级、撤回及兼容验证 | 本版仅允许可信本地来源和审阅后的受控构建；不实现在线市场、自动下载、运行中热装卸 |

界面分别展示 **期望启用、实际激活、类型已注册、参与本次编译、包含在目标包**。后两项区分引擎预编译和本次编译，不根据一个开关推断全部状态。文件层面标记“未验证 / 保留（给出引用链）/ 已验证移除”。仅未加载、隐藏菜单或关闭分支，都不能作为移除证据。

优先把已有渲染、动画、角色、UI、物理映射为 L1，先测体积、启动、驻留或独立交付收益，再决定 L2。新项目插件、可选工具和已有独立产物优先走 L2；纯 2D 交付若要求不携带 3D 载荷，则对应拆分是发布前提，而不是可延后的界面优化。

## 3. M9.1：项目与插件组合

### A — 项目身份和清单

复用 [ProjectContext](../managed/Ncma.Application/ProjectContext.cs) 的项目身份、场景、程序集、路径与资源检查。现有 `ProjectPlugin(Id, Path)` 不是执行许可；当前 [PlayerRunner](../managed/Ncma.Player.App/PlayerRunner.cs) 拒绝非空项目插件覆盖。在新合同和验证路径完成前保留拒绝，不将旧字段解释为可以加载的 DLL。

| 输入 | 最小字段或规则 |
| --- | --- |
| 项目 | 稳定 ProjectId、名称、默认启动场景、游戏逻辑入口、受限资源根；默认 Scripts 模块不产生空插件 |
| 插件声明 | schema、稳定小写 ID、版本、最低宿主 API、显示名、模块列表、必需/可选依赖、能力要求/提供、资源根、平台、许可；来源与信任由宿主记录，插件不能自证可信 |
| 模块项 | 插件内唯一 ID、作用域、受检构建单元 ID、依赖与注册贡献；不接受命令行、回调地址、任意路径或脚本片段 |
| 项目选择 | 期望启用/禁用、明确的能力提供者、按插件版本校验的配置；解出的精确版本和来源哈希另存为可复验记录 |
| 发布配置 | profileId、平台/RID、构建配置、运行时模式、场景和显式动态资产根、插件根与排除项、质量、窗口、品牌；未指定项使用记录在计划中的显式默认值 |

新数据使用严格版本、封闭字段和有界集合。路径限定在受检根内，拒绝越界、链接重定向、大小写冲突及未知格式。沿用 [ExtensionPlan](../managed/Ncma.Extensions/ExtensionPlan.cs) 的 ID、同主版本闭区间、最低宿主版本及预算：64 个扩展、每项最多 16 个依赖、最多 256 条边；另按原注册表限制预检组件模块闭包。新增字段须版本化；不靠忽略字段或扩容绕过拒绝。

#### M9.1-A 首轮任务

首轮建议用同一个游戏的正式版和试玩版验证字段归属。两份配置共享 ProjectId，可分别指定入口和资源范围。交给 B 的是**经过校验的项目、插件声明和配置数据**，以及能定位到文件和字段的诊断。此时不加载插件、不编译游戏、不生成发布目录。

| 顺序 | 从现有实现出发 | 建议交付与用例 |
| --- | --- | --- |
| 1. 固定旧格式行为 | [现有示例](../engine/assets/examples/player/sample.ncmaproject)使用 v1、`gameplayAssembly` 和空 `plugins`。[项目测试](../managed/Ncma.Application.Tests/Program.cs)已有显式保存、路径与重复字段检查 | 列出 v1 与新合同的字段映射。准备带有效场景和程序集的示例副本，保留 ProjectId、入口和物理默认值。打开时不改写旧文件，不推断 DLL 对应的源码目录 |
| 2. 读取零插件项目 | [ProjectContext](../managed/Ncma.Application/ProjectContext.cs) 的 v1 读取器要求存在场景与 DLL，项目文件上限为 64 KiB | 把作者项目中 `Scripts/` 的模块描述与已构建的程序集路径分开。准备没有 `Plugins/`、尚未编译的作者项目，读取清单无需运行构建。v1 的路径与存在性校验继续保留 |
| 3. 读取一个本地插件 | 旧 `ProjectPlugin.Id` 允许大写和下划线，最长 128 字符。[ExtensionDescriptor](../managed/Ncma.Extensions/ExtensionPlan.cs) 使用最长 96 字符的小写 ID 规则 | 用 `game.combat` 准备单插件样例。旧 ID 不静默改写，新清单拒绝非法 ID、重复模块、越界路径和超预算依赖。保留 [PlayerRunner](../managed/Ncma.Player.App/PlayerRunner.cs) 的 `project_plugin_overrides_unimplemented` 拒绝行为 |
| 4. 读取两份发布配置 | 使用同一 ProjectId 的 Release 与 Demo，分别指定入口和资源根 | 给出解析后的默认值与来源，区分项目字段和配置覆盖。拒绝配置改写游戏身份、注入命令或携带凭据。配置切换不改原项目和另一份配置。完整配置合成留到 H |

**交给 B 的材料**包括版本与字段对照表、只读解析结果、零插件与单插件样例、两份配置和对应的正反例。未知版本、重复字段、路径重定向和大小写冲突应能定位到输入，失败后保留原文件。B 再解析依赖和反向引用，C 再组合与启动。开发期只做静态或必要编译检查，准备的用例统一纳入 [M9.6](#8-m96统一测试和结项)。

#### M9.1-A 实现记录 · 2026-12-27

作者项目与清单类型现由 [Ncma.ProjectModel](../managed/Ncma.ProjectModel/Ncma.ProjectModel.csproj) 编译，继续使用 `Ncma.Export` 命名空间。快速对照[无插件样例](../engine/assets/examples/export/Minimal/Minimal.ncmaproject)和[灯塔岛](../engine/assets/examples/export/Island/Island.ncmaproject)：

```csharp
using Ncma.Export;

var game = AuthoringProject.Load("engine/assets/examples/export/Island/Island.ncmaproject");
var release = game.ReadProfile("Settings/BuildProfiles/Release.ncexport");
var demo = game.ReadProfile("Settings/BuildProfiles/Demo.ncexport");
// release.ProjectId == demo.ProjectId；对比 StartupScene.Value 和 StartupScene.Origin。
```

| v1 [ProjectContext](../managed/Ncma.Application/ProjectContext.cs) | v2 [AuthoringProject](../managed/Ncma.Export/AuthoringProject.cs) | 不自动转换的原因 |
| --- | --- | --- |
| `projectId`、`name` | 保持同名、非空 GUID 和显示名称 | 各配置只继承 ProjectId，不接收覆盖 |
| `startupScene` | 保持同名；`scenes` 省略时仅此入口，显式列表必须含入口 | 各场景要求存在且通过 SceneDocumentCodec 检查 |
| `gameplayAssembly` | `scriptRoot` 默认 `Scripts`，可指定其子目录，要求目录存在 | v1 必须有 DLL，不能从 DLL 推断源代码路径；v2 不执行编译 |
| `physicsEnabled`、`renderer` | 物理仍默认关闭，后端改由发布配置指定，当前仅 Direct3D11 | D 的物理预览按配置选择求解器，角色域未迁移 |
| `plugins` 中的 DLL | `pluginSettings` 可省略；若指定，只允许 `Settings/Plugins.json` | 设置记录期望状态和精确版本，不继承旧路径的执行权限 |
| 相机、运行包、着色器和各运行库 | 作者侧 `assetRoots`、配置侧 `dynamicAssets`；不接收旧运行包字段 | 已构建载荷不等于源资产根，转换与打包在 M9.2 处理 |

[项目选择](../engine/assets/examples/export/Island/Settings/Plugins.json)、[插件声明](../engine/assets/examples/export/Island/Plugins/Combat/Combat.ncplugin)和发布配置各自使用 schemaVersion 1。读取所有声明，包含停用项。校验 ID、版本固定、必需/可选依赖的版本区间、模块作用域和显式提供者匹配；不探测 DLL。`buildUnit` 与 `contributions` 是标识符，不是可执行入口。插件自定义参数、完整宿主 API 兼容性、模块依赖闭包、冲突与注册预算尚不在本片内。

| 配置 | 入口 | 资源范围 | 直接选择 |
| --- | --- | --- | --- |
| [Release](../engine/assets/examples/export/Island/Settings/BuildProfiles/Release.ncexport) | 继承 Main | Common、Full | 继承 game.combat |
| [Demo](../engine/assets/examples/export/Island/Settings/BuildProfiles/Demo.ncexport) | 仅 Demo | 仅 Common | 显式排除 game.combat，不影响 Release |

[只读模型](../managed/Ncma.Export/Manifests.cs)的 `Setting<T>` 标记 Default、Project 或 Profile。配置默认 Windows / win-x64 / Direct3D11、Release、自包含、High、1280×720 窗口和项目名品牌 1.0.0。允许收窄项目已列出的场景、资源目录与启用插件。动态资产是选定目录下的显式文件，尚未做资产代次解析。即使通过本地字段校验，后续也可能因传递依赖被拒绝。

清单每份最多 64 KiB、JSON 深度 16，路径相对所属根，逐段检查大小写与重解析点。错误按 `ManifestException.File / Field / Code` 定位。只读结果不是磁盘新鲜性证明或构建许可。开发期仅编译检查 [Ncma.Application.Tests](../managed/Ncma.Application.Tests/ExportManifestTests.cs) 的 Debug、Release 依赖图，均为 0 警告、0 错误。新增用例已在 Debug 与 Release 下通过；不沿用 M8.7 的测试结果。

### B — 依赖解析和影响分析

1. 读取已授权的项目和本地候选目录中的元数据，不执行插件代码。Engine / Project / Shared / ThirdParty 是来源；Runtime / Editor / Developer / Test / Tool 是模块作用域。相同 ID 存在多份未明确选择的来源时拒绝遮蔽。
2. 使用选定配置和目标场景求根集合。配置只可在项目已批准范围内收窄；必需依赖递归闭合，新增启用需求先列出原因供用户确认。明确排除与必需依赖冲突时失败，不暗改项目。可选依赖仅在已选择且兼容时绑定，缺失必须有已声明的替代路径。
3. 能力提供者按目标和显式绑定解析；无匹配或多解未决时返回候选及引用链。校验 API、ABI、版本、作用域和循环。固定结果转换为原 `ExtensionPlan` 所需的完整显式集合；稳定排序、同输入同计划，不自动联网。
4. 对场景、动画图、脚本、UI、资源、其他插件和全部配置建立反向索引。禁用前给出受影响对象 UUID 和路径。未能证明安全或仍有强引用时拒绝，保留文档和最后有效组合。允许先单独审阅迁移方案，不静默删除缺失类型的数据。

#### M9.1-B 实现记录 · 2026-12-27

[PluginAnalysis](../managed/Ncma.Export/PluginAnalysis.cs) 读取项目快照及 `Settings/BuildProfiles/` 下全部配置（最多 128 份，单层目录）。每个配置单独解析，失败不覆盖任何已有结果。示例只做元数据预检：

```csharp
using Ncma.Export;
using Ncma.Extensions;

var game = AuthoringProject.Load("engine/assets/examples/export/Island/Island.ncmaproject");
var analysis = new PluginAnalysis(game, new ExtensionVersion(1, 0, 0));
var release = analysis.Resolve("release"); // game.combat；未选特效时回退到 combat.runtime
var demo = analysis.Resolve("demo");       // 不自动加入 game.combat
var impact = analysis.InspectDisable("game.combat"); // 项目仍有提供者绑定
```

- [来源与清单](../managed/Ncma.Export/PluginReader.cs)：插件设置 v1 继续明确指定项目文件。设置 v2 可指定项目文件，或从宿主经 `PluginCandidate.Read` 登记的本地文件中按 ID 选择，`source` 可收窄到 Engine、Shared、ThirdParty。同名多解拒绝，精确版本不符拒绝。记录来源和本次读取字节的 SHA-256，不给文件授予权限。
- 插件声明 v2 增加模块 `nativeAbi`、`behaviours` 及可选依赖的 `fallback`（声明者自己的 Runtime 模块 ID）。模块内依赖按同一插件内的模块 ID 解析，只能依赖同作用域或 Runtime。原生要求与宿主按构建单元提供的 ABI 号比对，不装载 DLL。v1 未声明回退时，不允许将不可用的可选依赖直接忽略。
- [解析器](../managed/Ncma.Export/PluginResolver.cs)：按发布配置、选定场景及域引用取根，先求必需依赖和能力闭包，再绑定已入选且版本兼容的可选项。显式提供者优先，不在失败后换实现。无明确绑定时仅接受唯一可用候选。启用需求、排除冲突、版本和环使用 `PluginConflict.Code / Chain / Candidates` 返回，用户可据此单独确认变更。最终将精确版本和依赖交给原 `ExtensionPlan.Compile`，不修改项目或启动模块。
- [禁用影响](../managed/Ncma.Export/PluginUse.cs)：复用本轮解码的场景，按 Runtime 模块声明的非能力贡献 ID 和脚本类型精确匹配对象，保存 UUID、文件与字段。汇总全部配置、必需/可选边和能力绑定；直接指定的配置根是强引用，继承的默认勾选不是。报告包含间接受影响的插件。任一配置求解失败也会阻止禁用。
- **证据边界**：动画图、脚本源、UI 和资产的深度引用由受信宿主按领域传入 `DomainScan`，不是从字符串猜测。扫描须对应同一作者项目快照；未提供或不完整的领域列入 `UnverifiedDomains`，即使依赖图可生成也不允许安全禁用。编辑器采集范围与限制见 E 第二部分，修改输入须重新核实。该结果不是构建、启用或卸载批准。

[分析用例](../managed/Ncma.Application.Tests/PluginAnalysisTests.cs)已接入现有应用测试入口，Debug 与 Release 均已通过。B 的解析结果交给 C 核验引用、注册、任务图和生命周期。

### C — 代码生成、ECS 和生命周期

- 编译图按目标生成引用，禁止 Runtime 反向引用 Editor、Test、Tool 或仅开发模块。共享合同向下依赖 Core；通过提取小型合同解决循环。宿主不可无条件引用希望裁剪的实现。
- 以每程序集生成的 `ComponentModule` 和 `ExtensionComposition` 贡献组装唯一 `CompositionRegistry.Build()`。每个目标核对实际生成类型与预期类型；编辑器可以含额外工具，但场景所需的组件 ID、布局和脚本绑定必须与目标一致。
- 独立生成 `ScheduleGraph`，校验访问模式、资源、任务前驱和线程亲和。插件依赖图只控制激活顺序，不隐式建立任务边。注册/调度验证失败不对外发布半成品。
- 复用原受控生命周期，先取得所有权再启动，全组就绪后才开放能力。停用时先撤权、阻止新调用，再排空并逆序关闭；关闭失败保留依赖，分别报告外层持有和扩展持有，显式批准后才重试。改变程序集、ABI、组件集合或系统图需结束 Play 并重新组合/重启，禁止就地热卸载。

#### M9.1-C 实现记录 · 2026-12-27

1. **构建引用**：[RuntimeBuildGraph](../managed/Ncma.Export/RuntimeBuildGraph.cs) 从同一份 `PluginAnalysis` 按配置求解。仅将入选 Runtime 模块按 `buildUnit` 归并，输出至多 128 个有序构建单元，拒绝混入非运行时作用域或合并后成环。单元间的引用来自模块依赖，不从插件启动顺序推导。`Units` 可以在缺扫描证据时查看，不能据此启动。
2. **生成注册**：受信宿主显式绑定核心、基础合同和每个单元。核对已链接程序集的引用、生成提供者、模块实例及传递依赖，不从项目路径加载 DLL。无组件根只允许不声明组件和脚本类型的单元。`ExtensionComposition` 支持一个插件贡献多个程序集，复用唯一 `CompositionRegistry.Build()`，核对各 ID 来源、CLR 类型、版本、运行时挂载、Schema、字段顺序、标志和默认值。编辑器可含额外类型。
3. **场景和调度**：[Prepare](../managed/Ncma.Export/RuntimeBuildGraph.Prepare.cs) 要求四域扫描齐全。复核入选场景与分析时的字节摘要，分别用编辑器和目标组件表烘焙，对比运行映像与脚本绑定摘要，只为入口创建一个 World。合并核心任务和入选单元已绑定的任务，交由 `ScheduleGraph`、`ScheduleExecutor` 校验资源、读写、线程、前驱、内核和通道。准备失败不调用扩展工厂。
4. **生命周期**：[RuntimePluginSession](../managed/Ncma.Export/RuntimePluginSession.cs) 先交付未启动的所有者。`Start` 固定脚本代次，原扩展组全部就绪后启动 Play。固定步直接运行 Play 和 ECS。停止先撤权，再排空工作线程，逆序关闭扩展，最后释放脚本租约。失败保留外层 `OuterRetained` 与组内 `RetainedServices / CloseRetryRequired`；只有受信所有者明确批准后调用 `RetryClose`。闭合后不能重启同一个实例。

**边界与验证**：这是冷端引用计划和受信宿主的组合接口，不生成 MSBuild 工程、安装包或新的 Player 入口。实际功能迁移从 D 开始。扫描器、插件管理器、二进制裁剪与实际加载证据仍待后续；本步不能证明减包。[组合用例](../managed/Ncma.Application.Tests/PluginCompositionTests.cs)已登记到应用测试工程，双配置入口通过。

### D — 现有功能渐进迁移

先列出现役调用者、程序集根、原生导入、任务和资产清单。第一条纵向用例选择物理：无物理 / 仅 Box2D / 仅 Jolt / 两者同时。先隔离 L1 启动和执行，再有依据地拆 L2 变体。若仍共用 NcmaPhysics，清单必须显式说明。第二条用例选纯 2D 与 3D + HUD：保留必要 DX11 基础与文字，单独核验 PBR、IBL、阴影、后处理、骨骼和 3D 物理依赖。动画、角色、UI 编辑能力按同一表逐步接入，不为迁移改写运行算法。

#### M9.1-D · 物理组合实现记录 · 2026-12-27

[Solvers 示例](../engine/assets/examples/export/Solvers/Solvers.ncmaproject)使用同一空场景和四份配置。v2 项目的 `physicsEnabled` 是总开关，不代表启动两个求解器。配置从已启用插件中选择；显式排除的求解器若被强引用则拒绝解析。下表是计划与运行约束，不是测试回执。

| 配置 | 入选插件 | 原生世界 / 固定步 | 计划保留的物理文件 |
|---|---|---|---|
| `none` | 无 | 0；不创建服务、不接入物理步 | 无 |
| `box2d` | `ncma.physics.box2d` | 1 个 2D 世界 | 共享 DLL + 两份许可 |
| `jolt` | `ncma.physics.jolt` | 1 个 3D 世界 | 共享 DLL + 两份许可 |
| `both` | 两者 | 先 2D、再 3D，各一步 | 同一个 DLL + 两份许可 |

- **解析与输入**：[RuntimePhysicsPlan](../managed/Ncma.Export/RuntimePhysicsPlan.cs) 固定首批提供者版本 1.0.0，模块 ID 与插件 ID 一致，分别贡献 `physics.2d` 和 `physics.3d`。两者共用 `ncma.physics` 构建单元。`PluginAnalysis` 由受信宿主传入 `nativeAbis["ncma.physics"] = 1`（主版本）；实际启动再校验 ABI 1.1 和能力表，不能用声明代替协商。四域扫描仍为启动前提。
- **现役入口**：v1 的 [Editor](../managed/Ncma.Editor.App/Program.cs) 和 [Player](../managed/Ncma.Player.App/PlayerRunner.cs) 仍按项目布尔值创建 [PhysicsService](../managed/Ncma.Physics/PhysicsService.cs)，没有切到 v2。角色域由 `CharacterPlayRuntime / MovementCoordinator` 使用 ABI 1.2；`ncma.character.capsule`、`ncma.physics.box` 为 Jolt 强引用。v2 本轮仅支持独立数值刚体；角色域适配未完成时明确拒绝，不创建第二个角色求解器。
- **按需接入**：[PhysicsPreview.Prepare](../managed/Ncma.Export.Physics/PhysicsPreview.cs) 接收构建图、去除上述两个内置插件及其共享单元的 `RuntimeTarget`、编辑器组件和脚本目录、宿主指定的插件根及可选刚体批次。根目录不从项目读取。`Session.Start()` 才创建服务和世界；`Session.AdvanceFixedStep()` 在 Play 事务预检通过后直接调用选中的求解器，失败停止发布两侧快照。`Inspect()` 区分授权维度、当前活跃世界、服务持有的模块和已提交步数。关闭先撤权、排空、逆序销毁，最后一个世界释放后才卸载。
- **编译和载荷**：桥接项目引用 `Ncma.Export`、`Ncma.Physics`，二者不反向引用桥接项目。求解器不新增生成组件、独立 ECS 调度任务或外部内容资产；启动箱体来自有界数值批次。原生 [PhysicsPlugin.cpp](../engine/source/plugins/physics/PhysicsPlugin.cpp) 的 `CreateWorld` 按维度创建求解器。当前 [打包脚本](../scripts/Package-M2_7.ps1) 将 `NcmaPhysics.dll`、Box2D 与 Jolt 许可一同放入物理变体；仅启用一维时记录 `shared_box2d_jolt_binary`，不声称 L2 裁剪或已经导出成品。
- **验收**：[物理入口](../managed/Ncma.Physics.Tests/PhysicsCompositionTests.cs)登记四种运行组合及维度隔离、缺少绑定、第二个求解器启动失败回退、ECS 失败不步进；[应用入口](../managed/Ncma.Application.Tests/PluginAnalysisTests.cs)登记两种角色域强引用。实际 DLL 加载路径、原生计数、运动、快照和卸载等用例已在 Debug 与 Release 下通过。

#### M9.1-D · 渲染组合实现记录 · 2026-12-27

[RuntimeRenderPlan](../managed/Ncma.Export/RuntimeRenderPlan.cs) 只解析计划。两个内置插件的版本为 `1.0.0`，各自只有一个同名 Runtime 模块，唯一能力及贡献为 `render.view`，共用 `ncma.render.dx11` 单元，声明 `nativeAbi: 1`。宿主提供该单元的 ABI 主版本。两者互斥；不选两者时仍可使用无画面的运行会话。

| 配置 | 实际启动路径 | 独立检查 |
|---|---|---|
| `ncma.render.flat2d` | 宿主创建 `pureUi: true` 设备，直接向主画面提交 UI | 只需 Flat2D 变体。拒绝 Jolt、3D 组件、动画/动作定义、场景资产租约、相机和额外的姿态、阴影或后处理输入。可独立选 Box2D |
| `ncma.render.scene-hud` | 普通 DX11 设备，先提交场景，再覆盖 UI；场景未提交时清屏 | 需要网格、显式相机、匹配项目的场景资产租约和 UI。PBR 依据 IBL 选 Scene3D 或 SceneEnvironment；蒙皮需要姿态内核及其受信哈希。High 阴影和开启的后处理分别要求匹配的已校验库。Jolt 仍独立选择 |

- **现役调用与依赖**：[v1 Player](../managed/Ncma.Player.App/PlayerPresentation.cs) 仍按原流程准备场景，不反向引用导出器。[预览桥](../managed/Ncma.Export.Rendering/RenderPreview.cs) 依赖 `Ncma.Export`、`Ncma.Ui.Rendering` 和 `Ncma.Rendering.Scene`。纯 2D 空场景可用 `RuntimeCore.Minimal`；3D 夹具用 `Ncma.Scene.Rendering` 的生成根和显式资产契约。桥本身不注册新组件、脚本或调度任务。宿主负责窗口、独占的 DX11 设备、缩放、`Present` 和包的生命周期。两条路径均使用 `NcmaPlatform.dll`、`NcmaRenderer.dll`；UI 包含字体才使用 `NcmaText.dll`，蒙皮才使用 `NcmaAnimationKernel.dll`。物理依赖沿用上表。
- **准备与帧路径**：为配置中的每个场景提供且仅提供一项 `RenderInput`。显式 UI 选择核对项目、文档、代次及哈希，关闭时拒绝；未声明时用宿主给出的默认包。`preview.Bind(target)` 补齐渲染单元和注册项，交给 `graph.Prepare` 或 `PhysicsPreview.Prepare`。四域扫描、编辑器与目标组件/脚本一致性仍是前提。全部场景通过后可读 [Requirements](../managed/Ncma.Export.Rendering/RenderRequirements.cs)。`Session.Start()` 只启动入口场景。固定步之外调用 `preview.Submit(frame, viewport)`，帧内不查插件表。关闭顺序为停止 Play 并排空任务、逆序释放扩展和动画观察者、销毁 Play；失败保留所有权供显式重试。
- **证据边界**：提供着色器文件集时检查全部场景需要的变体并拒绝多余项。当前 3D 文件合同即便阴影关闭也要求带阴影和不带阴影两种变体；实际绘制数看 `Inspect().Costs`。未提供文件集时仅沿用开发环境默认着色器。当前支持被动 UI，交互路由不能静默降级。两种预览仍共用托管桥与 DX11 原生库，不代表 L2 裁剪、游戏导出或 v1 入口替换。
- **双配置入口通过**：[三条 CTest 入口](../managed/Ncma.Rendering.Tests/ExportRenderTests.cs)为 `NcmaRenderingTests.ExportContracts`、`ExportFlat2D`、`ExportSceneHud`（同一前缀）。覆盖互斥、缺少绑定、跨场景误选、设备模式、相机与资产缺失、原生模块及资源、文字像素、HUD 叠加、几何与阴影计数和关闭。IBL、High、后处理、蒙皮组合的真实内容与包体对照仍需联合验收。

### E — 插件管理器

编辑器在“编辑 → 插件管理器”展示来源、作用域、版本、等级、期望/实际状态、依赖和反向引用、所需重启及上次构建载荷。勾选只产生草稿；应用前展示新增依赖、冲突、影响范围和配置差异。禁用受阻时定位具体引用，待重启状态不冒充已生效。最小编辑器、项目管理和插件恢复入口不可禁用。

#### M9.1-E 第一部分 · 只读项目与开关草稿 · 2026-12-27

1. 在工作区点 **编辑 → 插件管理器**（窄窗口使用“菜单”），选择本机 v2 `.ncmaproject`，例如 [Solvers](../engine/assets/examples/export/Solvers/Solvers.ncmaproject)。不替换当前编辑场景，不运行项目代码。已有“工具 → 可信扩展”仍负责宿主审核。当前只选择项目内清单；外部来源需要宿主显式提供已核实候选，缺少候选即拒绝，不搜索目录。
2. “插件信息”区分来源、精确版本、API、作用域、构建单元、原生 ABI、必需/可选依赖、项目期望和草稿。当前仅按 L1 展示；未连接运行会话和上次构建回执时直接标明，不从勾选推断运行状态或已裁剪文件。编辑器核心和项目恢复入口不是清单中的可选插件。
3. “反向引用”列出强弱、文件、字段、对象 ID 和受影响插件。“变更审阅”用同一求解器对比每份发布配置，默认选择随草稿更新，显式选择、排除项和固定提供者不随之改写。只在两侧都能求解时计算增减，冲突保留链与候选。运行模式额外核对物理和渲染约束。勾选不自动启用依赖，不释放运行中服务。
4. [PluginDraft](../managed/Ncma.ProjectModel/PluginDraft.cs) 是内存中的不可变提案，沿用读取时的项目和扫描结果，**不是写入授权**。[编辑器](../managed/Ncma.Editor.App/EditorPresenter.PluginManager.cs)按事件构建详情页，场景、动画图和 UI 工作区共用现有模态输入隔离。关闭面板保留会话草稿；切换审阅对象前先撤销全部草稿。直接勾选不写盘、不热卸载；受控应用见下节。
5. **构建边界**：[Ncma.PluginContracts](../managed/Ncma.PluginContracts/Ncma.PluginContracts.csproj) 单独编译原有 `ExtensionPlan.cs`；[Ncma.ProjectModel](../managed/Ncma.ProjectModel/Ncma.ProjectModel.csproj) 编译清单、依赖、物理与渲染计划及草稿。原路径保留、每个源文件只有一个编译归属。默认编辑器无需 `Ncma.Export`、`Ncma.Extensions` 及其执行宿主；可选扩展版保留源补丁与执行宿主。受信源补丁若进入运行契约，必须同时明确列出其唯一描述符契约。其他非框架引用仍拒绝。
6. **双配置入口通过**：登记默认编辑器 `NcmaEditorServiceTests.PluginManager`，以及应用层草稿对照、固定配置、缺失契约负例。

#### M9.1-E 第二部分 · 四域扫描、确认写入与单步撤销 · 2026-12-27

1. **选择项目 → 扫描引用 → 修改开关 → 审阅应用 → 确认写入配置**。扫描前如已有草稿须先撤销草稿。编辑器按发布配置列出依赖与增减；审阅需逐页看到末页，Play 期间禁止写入。取消、关闭、改动草稿均使原确认失效。
2. [四域扫描](../managed/Ncma.Editor.Services/PluginDomainScanner.cs)只遍历声明的脚本、项目与插件资产根，复用场景快照、动画图、UI、资产元数据和材质解码器。按 UUID 追溯资源与子资产的插件归属，按精确能力核对导入器和 UI 动作。未解析的资源、未知格式、坏文件、重定向与超预算会阻止应用。目录深度最多 32，最多 4096 个目录项，扫描文件单份最多 8 MiB，快照累计读取最多 128 MiB。
3. **脚本并非完整语义分析**：默认产品不加载编译器或游戏程序集。现阶段仅处理空文件及能完整识别的空行为类（基类为 `Ncma.Behaviour` 或清单声明的限定行为名）；其余返回 `semantic_scan_required`，不能将未核实视作无依赖。复杂项目仍需后续受信编译器分析。
4. [设置会话](../managed/Ncma.Editor.Services/PluginSettingsSession.cs)在审阅、确认时分别按路径和内容重建[输入快照](../managed/Ncma.Editor.Services/PluginProjectSnapshot.cs)，用拟写入配置重跑求解。只改 `Settings/Plugins.json` 的 `enabled` 布尔值，保留其他字节；同目录暂存、刷新、替换、校验旧件与新快照。保留唯一命名的 `.bak`；失败时如有 `.tmp` 也保留，不删除、不强盖、不自动重试。**撤销上次写入**需重新审阅，仅限本会话上一笔且输入未变，按原字节恢复，不占用场景历史。
5. [宿主回执接口](../managed/Ncma.Editor.Services/PluginProductObservation.cs)复核项目、修订、配置、身份和完整插件集。待重启不代表已生效；激活、类型注册、编译及入包分别显示。只接收受信宿主的已验证数据，不从项目读取自报回执。已接入[密封成品的构建记录](../managed/Ncma.Editor.Services/GamePluginEvidence.cs)，仅绑定本次会话核验过的来源、项目、修订和配置；与重启激活及实际进程加载记录分别取证。
6. **双配置入口通过**：[插件管理用例](../managed/Ncma.Editor.Services.Tests/PluginSettingsTests.cs)覆盖四域阻断、外部修改、失效审阅、原字节撤销、真实面板事件与场景隔离、构建和运行证据分离。编译检查不计为用例通过。

### F — 项目插件开发与本地接入

模板提供 `Combat.ncplugin`、`Runtime/`，按需加 `Editor/`、`Assets/`、`Tests/` 和许可。显式选择本地来源，依次审阅文件和权限、捕获副本、单独准备离线依赖、编译、验证、确认安装、重启。各步骤独立留回执；源码、工具或依赖身份变化使后续批准失效。审阅元数据不构成运行授权，可信 C# 扩展不是安全沙箱。

#### M9.1-F 第一部分 · 模板与本地来源审阅 · 2026-12-27

**新建插件**：在“编辑 → 插件管理器”选择 v2 项目（可用无插件项目），停止 Play 并清空开关草稿。选择“新建战斗模板”，逐页查看目标与文件，点击“已读本页”，全部读完后确认。生成 [Combat 模板](../managed/Ncma.Editor.Services/CombatPluginTemplate.cs)：

- `Plugins/Combat/Combat.ncplugin`：清单 v2，`game.combat` 1.0.0，声明 Runtime 和独立 Test 构建单元。
- `Runtime/Damage.cs`：示例按批次处理不重叠的生命值与伤害缓冲区，不查插件表，不持有 World。
- `Tests/DamageChecks.cs`：示例覆盖普通、致命和负伤害，尚未由宿主编译或运行。
- `LICENSE.txt`：项目许可占位说明，分发前由作者确定实际许可。

目标为新目录，遇到同名 ID、已有目录、路径重定向或目录身份变化即拒绝。逐文件排他新建，最后写入清单并回读。**不是目录级原子事务**：失败保留已创建的文件，需人工检查。不改 `.ncmaproject`、`Settings/Plugins.json` 或场景历史；不自动注册或启用。

**审阅本地插件**：点击“审阅本地插件…”并显式选择刚创建或独立目录内的 `.ncplugin`。[读取器](../managed/Ncma.Editor.Services/LocalPluginInputs.cs)仅接收本地固定磁盘上的 v2 C# 源码包，当前最低 API 字段须为 1.0.0。顶层仅选定清单、`LICENSE.txt` 和声明的目录。必需 `Runtime/`，可选 `Editor/`、`Tests/`，各映射单个不同构建单元且仅含直接子文件 `.cs`。显式声明 `Assets/` 时可附一层 UTF-8 文本资源（`.ncmaui`、`.ncmaanim`、`.ncmatset`、`.ncmaterial`、`.ncmeta`），此时不证明资产有效。限定 18 个文件、单件 64 KiB、总计 256 KiB。不接受额外工程、脚本命令、原生模块、DLL、链接、隐藏项和嵌套目录。其他既有插件描述仍可在 E 中查看，不等于符合此来源合同。

[审阅](../managed/Ncma.Editor.Services/LocalPluginReview.cs)按文件展示完整 JSON 转义文本、角色、字节数和 SHA-256。确认时重新核对项目修订、目录及文件身份、集合与字节。取消、关闭、修改草稿或重新扫描使原审阅失效。仅保留本次会话内的原始字节副本，收据不授予后续权限。后续构建不得重新从来源目录编译。

已将 [13 个用例](../managed/Ncma.Editor.Services.Tests/LocalPluginTests.cs)登记到 `NcmaEditorServiceTests.PluginManager`，双配置入口通过。

#### M9.1-F 第二部分 · 独立离线依赖准备 · 2026-12-27

**操作入口**：确认捕获后，在插件管理器点击“审阅 Debug 依赖”或“审阅 Release 依赖”。核对捕获摘要、计划摘要、工具和输入明细及目标目录，再点“仅批准离线准备”。取消保留本次源码捕获；关闭、切换项目、撤销或修改开关则放弃会话授权。Play 中不准备。

1. **范围**：[专用配方](../managed/Ncma.Editor.Services/PluginOfflinePack.cs) `ncma.plugin.net8.offline.v1` 只准备独立 C# 插件的框架引用，沿用清单内模块依赖校验。跨插件必需/可选依赖和外部能力要求明确拒绝。不接受任意工程、包源、工具路径、命令行或原生构建。不会联网，不执行 `dotnet restore`、编译器、生成器或游戏代码。
2. **计划**：读取本机 Program Files 下 dotnet 安装，沿用 SDK 选择逻辑，要求稳定版 SDK 8 以上，选择最高稳定 8.0.x 引用包，无仓库级 SDK 锁定。按 `data/FrameworkList.xml` 逐项核对 `ref/net8.0` 的 DLL、程序集名与版本。仅读取 PE 元数据，不加载程序集。绑定主机、C# 编译器、配置及相关 Roslyn 文件；不等同于已验证整个编译运行环境。
3. **审批**：[当前会话](../managed/Ncma.Editor.Services/PluginSettingsSession.Preparation.cs)只接受当前编辑器持有的同一计划对象，60 秒有效，一次消费。批准时重新核对项目和来源身份、捕获、工具链、引用包、配置与输出父目录。原始目录只用于发现漂移，写入源码只取会话内捕获。缺依赖、输入变化、过期、重放或同名占用均拒绝，不沿用引擎工程授权。
4. **可复核输出**：在所选项目 `out/plugin-preparation/<独立编号>/` 排他创建 `source/` 和 `ref/`。核对文件集合及摘要后写 `preparation.json`，失败保留现场。点击“复核准备结果”重新验证来源、工具、输出身份、文件和回执；不从 JSON 重建授权。此为本地开发资料，包含源码和许可，不能并入游戏成品。
5. **验证与下一步**：[新增 9 个用例](../managed/Ncma.Editor.Services.Tests/PluginOfflineTests.cs)，独立入口 `NcmaEditorServiceTests.PluginOffline`，30 秒，双配置入口通过。

#### M9.1-F 第三部分 · 独立编译审批、执行和回执 · 2026-12-27

1. **插件管理器 → 审阅编译计划 → 仅批准本次编译**。必须已有当前会话的离线准备结果，审批只对同一计划对象有效，60 秒过期且不重放。清单列明模块、依赖、输出、配置、准备回执与工具环境摘要。Play 中禁止启动。
2. [编译环境](../managed/Ncma.Editor.Services/PluginCompilerEnvironment.cs)在第二部分的文件句柄与内容校验上增加 Roslyn、精确版本运行时和宿主解析器的目录、文件身份及内容核对。要求本机已安装受信的稳定工具链及对应运行时，缺件拒绝，不下载。审批前后重新核实来源、准备副本、工具环境和命令摘要。依赖系统及本机受信工具链，不是任意代码安全沙箱。
3. [专用配方](../managed/Ncma.Editor.Services/PluginCompilationReview.cs)由 dotnet 直接调用 SDK 内的 C# 编译器，明确指定语言版本、框架引用、受检源码和 DLL 输出。每个模块独立编译，Runtime 在前，Editor、Test 只能引用清单声明的先行运行库。Debug 嵌入调试信息，Release 优化。不开启隐式还原、编译服务器、自带工程、响应文件、分析器或生成器。不调用插件代码。当前仍限 F 第二部分的独立 BCL 插件。
4. [任务](../managed/Ncma.Editor.Services/PluginCompilerJob.cs)在独立 Windows 作业中启动，编辑器轮询退出情况。一次编译总预算 60 秒，取消或超时停止后续模块，等待当前进程及其子进程自然退出，不强杀。无法确认排空时保留所有权，禁止关闭或签发成功结果。输入重新检查、进程结果和输出检查是不同条件。
5. **输出与复核**：在准备目录旁创建 `out/plugin-preparation/compile-<编号>/`，每个模块生成 DLL 和本地 SARIF 诊断。检查程序集名称与输出集合后写入 `compilation.json`。编译器报错时记录退出码、诊断编号及未启动模块；若输出不完整或无法核验则保留现场并报告失败，不保证有回执。可点“复核编译结果”重新核对准备输入、工具环境、产物和回执。诊断可能含路径和源码信息，不进游戏包。
6. **双配置入口通过**：[编译用例](../managed/Ncma.Editor.Services.Tests/PluginCompileTests.cs)分为 `NcmaEditorServiceTests.PluginCompileContracts`（4 项）与 `NcmaEditorServiceTests.PluginCompileHost`（4 项，真实编译器）。编辑器工程的编译检查不替代上述用例。

#### M9.1-F 第四部分 · 产物静态验证与回执 · 2026-12-28

1. **插件管理器 → 审阅产物验证 → 仅批准静态验证**。只有本会话成功编译的结果可申请。列出配置、编译回执、逐模块 DLL 哈希、验证计划和输出位置。独立审批限当前对象、单次消费、60 秒有效；可取消，Play 中禁止启动。复核编译结果不等于批准验证。
2. [验证会话](../managed/Ncma.Editor.Services/PluginSettingsSession.Validation.cs)重新固定项目与来源、准备副本、工具环境、编译结果及回执，用已核对的文件句柄读取字节。写回执前再次复核输入及目录成员。编译状态失效时，同时撤销下游验证状态；失效或不完整的输入不签发成功结果。
3. [静态规则](../managed/Ncma.Editor.Services/PluginArtifactValidation.cs)从受审清单独立核对模块、文件名、程序集身份、非空且唯一的模块版本标识（MVID）、纯托管 DLL 及无入口点。实际程序集引用必须匹配当次 .NET 8 引用包的完整身份，或为 Editor / Test 显式依赖且已通过的 Runtime。允许编译器省略未使用的引用，不按名称前缀放行。拒绝原生导入、多文件、类型转发和模块初始化器。逐模块记录结论；不加载、不运行 Test、也不证明行为安全或运行期依赖完整。
4. [验证回执](../managed/Ncma.Editor.Services/PluginValidationReceipt.cs)写入独立的 `out/plugin-preparation/validate-<编号>/validation.json`，保留原编译目录。静态规则拒绝时记录失败原因。复核验证回执只检查原输入、目录、文件身份及哈希，失败记录仍然是失败。回执不构成安装、执行或发布许可。
5. **双配置入口通过**：[验证用例](../managed/Ncma.Editor.Services.Tests/PluginValidationTests.cs)登记为 `NcmaEditorServiceTests.PluginValidation`（4 项，真实编译器），覆盖审批隔离和过期、模板真实引用与回执篡改、原生导入与初始化器、编译后 DLL 变化。

#### M9.1-F 第五部分 · 项目插件受控安装与回执 · 2026-12-28

1. **插件管理器 → 审阅安装计划 → 仅确认本次安装**。要求当前会话的成功静态验证回执，停止 Play。显示插件 ID、版本、配置、目标目录、验证回执、安装计划摘要、逐文件路径、字节数及 SHA-256。审批 60 秒内一次有效，取消或过期不写文件。编译成功、验证通过、回执复核均不授予安装权限。
2. [会话](../managed/Ncma.Editor.Services/PluginSettingsSession.Installation.cs)在审阅和确认时核对项目修订、来源、准备副本、工具、编译产物、验证回执与安装目录身份。确认只能消费同一会话的原计划。确认后再从已固定的准备文件及编译产物句柄复制，不从来源目录取安装字节。输入变化会使旧审阅失效。
3. [安装目录](../managed/Ncma.Editor.Services/PluginInstallationOutput.cs)固定为项目内 `Plugins/installed-<验证编号>/`。保留原名的 `.ncplugin`、`LICENSE.txt`、已审阅的 `Assets/`、`Runtime/` 及可选 `Editor/` 下的模块 DLL。排除 Test DLL、源码、编译日志、框架引用；清单保留原始模块描述，不能由描述推断文件已安装。Debug DLL 仍可能含嵌入调试信息。这是作者项目的安装，不是游戏发布包。
4. **不覆盖，不自动重试。** 逐目录和文件排他新建，回读清单、文件集合、内容与物理身份，再次复核上游后最后写入 [`installation.json`](../managed/Ncma.Editor.Services/PluginInstallationReceipt.cs)。不是目录级原子替换；中断时保留现场，先人工检查，重新审阅验证可生成新编号。复核安装结果会拒绝回执或产物被替换、添加、删除及上游失效。撤销或关闭审阅仅释放会话记录，不能卸载文件。
5. 不改 `.ncmaproject`、`Settings/Plugins.json`、场景、当前组合或正式引擎安装。不从目录发现并执行 DLL，不凭磁盘回执恢复授权。
6. **双配置入口通过**：[安装用例](../managed/Ncma.Editor.Services.Tests/PluginInstallationTests.cs)登记为 `NcmaEditorServiceTests.PluginInstallation`（4 项，真实编译器），覆盖跨会话、取消、过期、载荷与未启用状态、回执篡改、目标抢占、上游证据失效；静态验证拒绝用例另断言不可发起安装。

#### M9.1-F 第六部分 · 选择、重启与激活证据 · 2026-12-28

1. **登记到项目**：[选择审阅](../managed/Ncma.Editor.Services/PluginSelectionReview.cs)在成功安装后追加一项默认关闭的选择。现有项目保留原 JSON 字节和提供者，仅在数组末追加；首项另为项目声明添加 `pluginSettings`，不接管未引用的既有设置文件。先用原项目读取器和四域扫描器预检完整候选，拒绝同名 ID、冲突、过期及输入漂移。
2. [一次性确认](../managed/Ncma.Editor.Services/PluginSettingsSession.Selection.cs)核对目录身份、安装目录、项目与设置，排他写备份及临时文件。首次登记先新建设置，再替换项目文件；其余仅替换设置。不是多文件原子操作，失败保留现场，不自动撤销或重放。启用另走现有开关和显式写入，登记不自动启动。
3. [重启前复核](../managed/Ncma.Editor.Services/PluginSettingsSession.Restart.cs)按发布配置求解实际启动集合，检查已登记库的配置、MVID 与安装文件集合。确认与启动前均复核，60 秒内只消费一次。受信宿主从 [PluginRestartRequest](../managed/Ncma.ProjectModel/PluginRestartRequest.cs) 构造运行图，启动时核对已绑定程序集身份；未绑定宿主的默认编辑器只显示预检，不动态加载代码。离开会话后不从项目文件恢复安装授权。
4. [运行证据](../managed/Ncma.Export/RuntimeBuildGraph.Restart.cs)仅在实际扩展组和 Play 都运行时生成，逐项检查访问权，按已组合注册表核实类型。旧会话关闭或故障后不再作为当前激活状态；不同项目、计划、重复或过期结果均拒绝。此处不把 DLL 存在视为运行证明。
5. **双配置入口通过**：`NcmaEditorServiceTests.PluginSelection` 三项登记用例及 [组合测试](../managed/Ncma.Application.Tests/PluginCompositionTests.cs)两项启动、重放、停止和输入漂移用例。

#### M9.1-F 补充验收 · r3/v5

前述三项选择用例和运行组用例使用不同的工程。新增[同一 DLL 端到端用例](../managed/Ncma.Editor.Services.Tests/PluginActivationTests.cs)，只在独立 CTest 宿主中使用当轮内置 Combat 模板。核对捕获的所有模板字节、静态验证结果和安装库摘要后，在确认重启的会话中预绑定一次强类型伤害委托。错误程序集在执行第一个工厂前被拒；正确库的首个固定步将生命值 20/4/7 更新为 17/0/7。该模块无组件，证据为已激活、未注册类型。关闭后证据失效，原票据不能重启。默认编辑器不加载项目 DLL；不代表任意第三方代码或独立游戏的扩展接入验收。

Debug / Release 各重建 75 个托管项目（0 警告、0 错误），分别执行 `NcmaArchitectureTests`、`NcmaApplicationServiceTests` 和 `NcmaEditorServiceTests.PluginSelection`，各 3/3，选择组各 4/4。`out/verification/m96/r3/<配置>/inputs-v5.txt` 在测试前登记、测试后复核。对比 v4，托管产物仅测试程序集改变。未重建交接 ZIP，不合并进 [v4 的 63 个入口](M9_WINDOWS_R3.md)。此段在测试后补记。

| 配置 | activation-v5.xml SHA-256 | Combat Runtime DLL SHA-256 |
| --- | --- | --- |
| Debug | `E676EFCB9B0592FADD866EE98983C2D1B6E671AC940058030B7021B1D1A909AD` | `271267F63710B6FA84020B3FD956E141EC924129B4CE560F8B896A31A57035ED` |
| Release | `3DF6156E716D864DC49BAD3CA9FA6C41AB8D0B65F649B61FDCD38EDBFC893476` | `8E0305E2C96DA4C90E3DC3906C4B369791BC03C445336FAA27A69B0B2AD216D3` |

### G — AI 和 MCP

通过现有网关提供只读查询（如 `plugin.list`、`plugin.impact`）、草案（`plugin.create.propose`、`plugin.disable.propose`）和请求（`build.request`），与图形界面共用计划、领域命令与 M8.6 账本。返回限定范围内的差异、依赖链和脱敏诊断。绑定项目、修订、来源、精确计划摘要、时效及权限；过期、撤权或重复票据拒绝。模型不能自批、读密钥、下载依赖或执行任意 shell。项目设置的可撤销编辑与构建、安装、启动等外部副作用分别处理；不声称 Undo 可以回滚外部进程。

#### M9.1-G 实现记录 · 2026-12-28

- [工作流插件入口](../managed/Ncma.Editor.Services/EditorWorkflows.Plugins.cs)注册一个只读描述 `ncma.plugin`，仅接受 `ncma.workflow` 完整审批后的原始票据。插件管理器扫描后可将独立作者项目纳入工作流审阅；改变关联撤销既有工作流授权，再对配对受众和计划作独立审批。60 秒可见性、来源身份、项目修订、选择时钟及计划指纹均受检查，插件审计条目版本为 4。
- `plugin.list` / `plugin.impact` 使用从 0 开始的 `page`，每页最多 16 行，不含原始路径、客户内容或异常消息。`plugin.create.propose` 只支持已知 `game.combat` 模板；`plugin.disable.propose` 复用四域冲突分析。`build.request` 只提交配置选择请求。建议仅允许作为末步，完整回执后还需本地采纳，不直接写文件、安装或运行。新增 `NcmaEditorServiceTests.PluginWorkflows`，双配置入口通过。

### H — 多发布配置

| 配置 | 根选择与用途 | 约束 |
| --- | --- | --- |
| Development | 日常场景、运行模块、显式开发诊断 | 可依赖目标机 .NET，不带完整编辑器 |
| Release | 正式入口与运行依赖 | 默认自包含，排除编辑、开发、测试与工具代码 |
| Demo | 试玩入口与受限内容 | 禁止引用未选功能，独立数据目录 |
| LowSpec | 保留同一游戏身份，调整质量和资源变体 | 不静默去掉游戏规则或把仅降画质标为减包 |
| CombatTest / Benchmark | 独立测试场景与必要探针 | 非正式发行，记录实际负载及启用项 |

示例：CombatTest 选择 `game.combat`，依赖 `ncma.character`、`ncma.animation` 和 Physics3D 能力。项目已批准的绑定为 Jolt 时，计划显示自动引入链。若配置排除 Jolt 且没有适用绑定，报 `PLUGIN_REQUIRED_EXCLUDED`；不修改 Release、不重新启用项目插件、不触碰已有输出。

#### M9.1-H 实现记录 · 2026-12-28

- [灯塔岛六种配置](../engine/assets/examples/export/Island/Settings/BuildProfiles)演示同一项目下的用途、入口、动态资源和插件差异，测试用空场景不代表可玩负载。`.ncexport` v2 显式声明 `purpose`，允许受限 `.ico` 和 LowSpec 的 `referenceProfile`；v1 字段集仍封闭。
- [配置约束](../managed/Ncma.ProjectModel/ProfilePolicy.cs)区分发布用途与编译优化。v2 正式产品禁止 Debug；Demo 与负载测试须独立入口。LowSpec 对照 Release 的场景、动态资产、资源根、运行插件及提供者，同游戏存档槽，不承诺减包。多配置正反例已在 Debug 与 Release 下通过。

### I — 构建与发布窗口

“文件 → 构建设置”选择配置、入口、品牌、架构和输出位置，预览自动依赖、保留原因、预计体积与相对上次差异。预检、构建、构建并运行分离，支持取消及查看失败回执。M9.1 只交付可审阅的计划，后续执行能力未就绪时按钮不可用并解释原因。

建议由 `Ncma.Export` 承担平台中立计划与协调，`Ncma.Export.Windows` 负责 win-x64 适配；发布读取合同置于轻量运行层，不让 Player 引用导出器。`ExportPlan` 固定项目及修订、配置、目标、精确插件与模块集、运行/工具依赖、输入和配方摘要、输出边界及旧包身份。改变任何受批输入须重新规划。计划不创建发布目录、不写项目、不隐式还原或安装。

#### M9.1-I 实现记录 · 2026-12-28

[文件 → 构建设置](../managed/Ncma.Editor.App/EditorPresenter.GameExport.cs)选择作者项目和配置，切换启动场景、运行模式、品牌名和输出目录。无配置时只在此窗口提供内存 Release。仅支持 win-x64 / DX11。[预检](../managed/Ncma.Editor.Services/GameExportWorkspace.cs)不创建目录；[计划](../managed/Ncma.ProjectModel/ExportPlan.cs)绑定扫描修订、项目文件身份、受检输入、配方、模块、工具、目标与既有成品清单。与运行组合共用构建单元闭包。展示保留原因、模块增减、估计口径及失败诊断。此时仅预检；M9.4～5 已接入另行审批的发布事务。新增 `NcmaEditorServiceTests.GameExport`，双配置入口通过。

## 4. M9.2：空缓存构建和增量 Cook

1. **明确输入。** 启动场景与显式场景集合、类型化引用、插件声明、脚本显式动态根构成资源图。按 UUID、类型、代次和内容摘要解析模型、骨骼、动画图、材质、贴图、字体、UI、环境和 Shader。遍历依赖并记录每条引入路径；不猜测脚本字符串，不打包整棵插件目录。
2. **冷构建。** 在捕获副本和空缓存中复用导入协调器及独立 worker，按已批准设置生成资源。缺 FBX、配方、依赖或许可说明则停止。只从已核验导入代次构造运行包，不回读未批准工作树或修改编辑器有效缓存。
3. **烘焙。** 复用 `SceneDocument.BakeRuntime`、`RuntimeSceneImage` 与现有编解码逻辑，补严格运行文件读取入口。保留 UUID、对象顺序、组件与脚本合同，排除 Undo、运行句柄和编辑器状态。场景按目标注册表校验，不恢复旧场景格式。
4. **打包。** 复用 [NCP1](../managed/Ncma.Assets.Runtime/RuntimeAssetPackage.cs) 的单包 64 MiB、索引 2 MiB、4,096 资产预算。先按不可分依赖组装包；多包须新增总索引、跨包验证、租约和总预算，验证通过前禁止假设已有跨包解析。单组超限明确失败，不静默放宽预算。
5. **增量。** 缓存键覆盖源内容、导入/烘焙设置、工具与格式版本、目标变体、依赖摘要。验证命中内容，损坏则隔离并重建。相同输入的冷/暖运行内容一致，排除作业号、输出路径和时间戳；不把整个 EXE 一律假定为逐字节确定。变更与失败记录保留。

## 5. M9.3：独立 Player

沿用 [Ncma.Player.App](../managed/Ncma.Player.App/Ncma.Player.App.csproj)，将验证启动策略与 Shipping 启动策略分开，不另造 World 或游戏循环。

- 现有 [PlayerOptions](../managed/Ncma.Player.App/PlayerOptions.cs) 的 `--project`、默认 120 秒预算、Tick 和报告参数留给开发验证。正式游戏无参启动，不受测试倒计时限制，也不能借测试参数加载外部项目、程序集或改写报告目标。
- 从可执行文件所在目录定位运行清单，验证项目身份、目标、必需文件、哈希、组件合同、插件 ABI 和场景引用；按批准的静态组合绑定模块。发布模式直接消费预烘焙场景，不再走 [PlayerSceneLoading](../managed/Ncma.Player.App/PlayerSceneLoading.cs) 的作者文档加载与现场 Bake。缺项不回退到开发目录。
- 对用户 C# 游戏入口与所选模块生成同目标引用和注册根，校验 Behaviour、脚本和元数据。静态组合指选择固定、按图启动，不要求原生 DLL 全部静态链接。默认不使用激进 trimming、AOT 或单文件发布。
- 游戏名称、图标、版本和窗口来自已审阅设置。运行数据、Gameplay 程序集、必要插件、字体、Shader 和许可随包；载荷清单记录实际路径、大小和摘要。Editor、MCP、开发 AI、密钥、源码、导入器、SDK、Python 工具不进入正式包。符号单独归档；日志、设置和存档写稳定的用户目录，即使安装目录只读也能运行。

## 6. M9.4：发布事务与恢复

`计划已批准 → 暂存 → 构建与 Cook → 完整性验证 → 备份 → 切换 → 启动验证 → 完成`。取消、失败、回滚和需人工恢复分别记账。

- 使用独立游戏发布目录及日志。拒绝覆盖源码、资源根、缓存、编辑器 `out/bin`、其他项目或无可验证身份的现有目录；检查祖先、重解析点、空间、锁定和旧包清单。复用原部署核验原则，不放宽编辑器安装脚本的目标限制。
- 暂存与切换位于同一受检卷；构建和启动验证分别取得相应授权。验证前旧包保持可用。先核验暂存包与实际宿主，再次比对目标与原批准身份，记录各转换点，保留可恢复备份。目录移动分步记录，不假设多次移动整体原子。
- 切换前取消只终止当前任务；切换后失败仅在目标和备份身份一致时恢复。首装无备份或遇到外部变更时停止并报告 RecoveryRequired，保留证据，不强杀、不强覆。重启后先核对日志与文件集，禁止盲重放。
- `ExportReceipt` 关联计划摘要、具体工具链与输入、产物、实际启动结果、耗时、体积、缓存命中和诊断。SHA-256 说明一致性，不代表发行者签名。构建、安装、运行、人工验收、Git 与对外发布分别授权和记账。

## 7. M9.5：Windows 产品化

本版仅支持 Windows x64 / DX11，Null 只做无图形验证。微信小游戏、Android、iOS 及 Vulkan/OpenGL 不注册为可发布目标。首版文件夹输出，ZIP 从同一已验证目录生成并解压复验；安装程序、商店、签名服务和自动更新不在本轮。

| 变体 | 独立目标环境验证 |
| --- | --- |
| Framework-dependent | 在具备所需 .NET 运行时但没有 SDK、编辑器、Python 或原工程的机器启动；缺运行时有明确提示 |
| Self-contained | 在无预装目标 .NET 运行时的干净环境启动；单独核验本机库、DX11 驱动、CPU 架构、许可与版本，不以发布参数作为验收 |

现有 [候选包脚本](../scripts/Package-M2_7.ps1) 是框架依赖型和样例基础，不是用户项目导出器。两个变体均检查只读目录、中文及空格路径、搬移、错误 ABI、损坏/缺件和正常关闭。虚拟机兼容结果不代替目标物理设备的 GPU 验收。

## 8. M9.6：统一测试和结项

小阶段内可编写测试、做静态检查和必要编译；**完整 M9 实现后统一跑功能、集成、烟测和性能测试**。先冻结源码、插件版本/选择、依赖、工具、产品、场景和测试清单。Debug/Release 全部项目与原生目标要求 0 警告、0 错误；按 `ctest -N` 与 JSON 比对、说明增减，原入口和补充入口分别计数。缺依赖不计通过，安全可继续的用例全部执行后汇总；保留失败和未到达项，不改超时、断言或宿主来换取通过。

| 验收组 | 最小覆盖和判据 |
| --- | --- |
| 组合与负例 | 零插件项目、官方模板、单插件、依赖闭包、关键跨插件组合和两两覆盖。重复 ID、版本冲突、环、提供者多解、反向引用、越权、过期审批和关闭失败均可诊断，无半生效状态 |
| 热路径 | 同一输入对比直接模块与经插件选择后绑定的同一实现；固定步、批量伤害、骨骼、物理和绘制分别取样。组合后热循环的插件查找、描述解析、反射派发、同步 IPC 次数必须为 0；记录 CPU p50/p95/p99、任务字节和分配、ABI 次数、上传、GPU 与驻留。预先冻结预算、负载和基线，缺测不填 0，不声称全引擎 0B |
| 裁剪与确定性 | 无物理/两种单物理/双物理，2D、3D、3D+HUD，关停与重新启用；逐项比对计划、生成类型、程序集引用、原生依赖、文件清单和已加载模块。冷/暖一致，坏缓存、缺动态根和超预算均有受检结果 |
| 独立成品 | 纯 2D 示例验证 UI/文字、输入、可选 Box2D，无非必要 3D 载荷；3D 动作示例验证 FBX 蒙皮、动画图、根运动、Jolt、镜头、攻击、PBR/阴影、HUD、存档、暂停及音效。音频运行能力若缺失须补齐，不能按无声通过 |
| 恢复与平台 | 导出取消、磁盘满、锁定、备份后中断、切换后启动失败、外部改写；验证旧包和用户数据。两种 Windows 变体均实机启动、退出和搬移，无开发路径回退 |
| 玩家与长稳 | 真实操作、画面/音效与逻辑联动，至少 1 小时持续运行，记录帧时间、内存、句柄、故障及退出回收。E5-D 大世界探索目标按[独立指标](ROADMAP.md)另行验收，样例和编辑器 8 帧烟测不能代替 |

输出：每个配置的计划与最终清单、模块保留/裁剪理由、产物与验证回执、失败及恢复日志、人工记录和风险清单。失败后修复并重新冻结受影响输入与回归范围。不能拿不同源码的成绩拼总数；未达到的门槛列为待验收，不自动部署或推送。

## 9. Windows 实现记录 · 2026-12-28

本节记录源码，不预判验收。当前平台为 Windows x64 / DX11；不走构建编辑器的批处理，不会覆盖编辑器安装。

- **M9.2**：[构建图](../managed/Ncma.Editor.Services/CookGraph.cs)给出根与依赖，[烘焙器](../managed/Ncma.Editor.Services/GameCooker.cs)使用审核过的字节、冷导入工作区和内容寻址缓存。FBX 通过独立导入进程；烘焙场景及多包 NCP1 重新打开核验，损坏缓存保留原件。动态资源必须在配置中显式声明。
- **M9.3**：[成品入口](../managed/Ncma.Player.App/GameLaunch.cs)由生成的 GameLink 固定运行清单。无命令行参数，无测试时限。加载程序验证 `game.index.json`、`game.runtime.json`、场景与包后，在既有 PlayerRunner 上运行。项目脚本通过 `Context.Services` 访问存档、静音、音效、已提交伤害与可选的批量 Box2D 平面。WinMM 只播放受检 PCM16；优先级队列和同时播放声部均有界。设置、日志和存档按 ProjectId 和数据槽隔离。
- **M9.4**：[事务](../managed/Ncma.Editor.Services/ExportTransaction.cs)将文件夹生成、验证、旧目录备份和切换分步记录。切换前后各启动一次真实 Player，以 PID、进程创建时间、会话、场景步进和帧数核对启动回报。备份无法证明或目录被改写时不执行恢复。 Windows 仅对切换前最终候选独占复核的共享冲突设置 2 秒只读预算；每次重新验证，超时仍失败，不重试移动。
- **M9.5**：Windows 实现在编辑器服务内，运行合同在 Application.Runtime，不让 Player 依赖导出器。两个发布模式通过相同的离线依赖准备、编译、切换审批。ZIP 只从已验证成品创建，解压逐项验证。使用和复验见 [Windows 操作手册](M9_WINDOWS.md)。
- **M9.6**：验收以冻结清单、编译日志和真实回执为准。测试限制在专有临时示例目录，未授权切换用户游戏或正式编辑器。干净目标机、人工操作和 E5-D 独立记账。

#### M9.5～M9.6 补充验收 · r3/v7

[样例脚本](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.Example.cs)读取上轮手动保存值和命中总数，再叠加本轮已提交的有效命中。[回放](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.Replay.cs)复用保存目录，销毁并重新创建游戏会话，第二轮不再拖动滑块。测试专用目录内独立归档每次就绪通知；正式启动协议不变。两配置的本轮结果、v6 失败及离机交接范围见[同源复验](M9_WINDOWS_REENTRY.md)。

#### M9.5～M9.6 原生依赖 · r4/v1

Windows 游戏原生库静态链接 MSVC 运行库，数据仍由各模块持有并在同一模块释放。通过 [SDK 冷路径检查](../managed/Ncma.Editor.Services/GameNativeImports.cs)核对每个受信插件的 x64 架构和导入依赖。两种发布模式均使用这一约束，不改变 .NET 的交付方式。依赖变化、负例和交接包见[本轮记录](M9_WINDOWS_NATIVE.md)。

#### M9.6 长稳与离机交接 · r5/v1

[Release 长稳](M9_WINDOWS_SOAK.md)自动入口 1/1 通过。失焦时间、帧间隔和资源增长单列，不视为连续一小时前台模拟。离机交接仍使用原 r4 的 8 个 ZIP，按 A、B 两台机器分装，9 个环境与试玩用例尚无人工签收。
