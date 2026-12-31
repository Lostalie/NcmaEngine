# NcmaEngine 引擎架构

**编辑器修改场景文档，游戏逻辑修改运行实例。** 每次点击 Play 都从文档生成独立的游戏世界。通常停止后，编辑器回到原来的场景。若想保留游戏里的变化，要在停止前选中对象、审阅差异并确认写回。

[从启动看全局](#从启动看全局) · [场景的一生](#场景的一生) · [一次固定步](#一次固定步) · [内容与画面](#内容与画面) · [工具与权限](#工具与权限) · [工程边界](#工程边界) · [插件与发布](#插件与发布) · [改动入口](#改动入口)

本文保留 M9 设计与 2026-12-29 确认的[计算内核与项目插件定义](#底层插件与开发层插件)。M10 的窗口、运行授权和发布路径见[项目工作区](#m10-项目工作区)。阶段进度见[开发路线图](ROADMAP.md)，旧版说明与历次迁移见[架构历史](ARCHITECTURE_HISTORY.md)。

## 从启动看全局

NcmaEngine 是面向动作游戏与交互内容制作的 C# 引擎。编辑器可以制作场景、资产、动画图和 UI。开发用 Player 是独立运行项目的程序，图形模式使用 DX11，无窗口模式用于固定步验证。M9 使用同一 PlayerRunner 和窗口循环，通过独立的构建配方生成无参 Windows 成品。

| 入口 | 启动时做什么 | 运行时保留什么 |
| --- | --- | --- |
| [编辑器](../managed/Ncma.Editor.App/Program.cs) · `NcmaEngine.exe` | 建立应用生命周期、窗口和工作区。有项目时打开启动场景，配置可用的资产和制作服务 | 场景文档、选择、编辑历史和视口。点击 Play 后另有一份运行实例 |
| [图形 Player](../managed/Ncma.Player.App/PlayerRunner.cs) · `NcmaPlayer.exe` | 读取项目、校验场景与脚本，准备资源、图形和所需物理服务 | 独立游戏会话与呈现资源，不持有编辑工作区和 Undo |
| [无窗口 Player](../managed/Ncma.Player.App/PlayerOptions.cs) · `--headless` | 同一程序采用 Null 模式，指定步数，仍检查模拟需要的资源 | 按指定次数推进固定步，不绘制、不派发帧级 `OnUpdate` |

**开发验证 Player** 启动需要 `--project`，未指定 `--report` 时自动生成报告路径。运行时间预算默认 120 秒，最多 3,600 秒。M9 的[独立游戏成品](M9_WINDOWS.md)采用无参入口，可以双击 EXE 持续游玩。

### 状态归谁管理

下图的箭头表示数据流。调用者与被调用者的工程引用另见[工程边界](#工程边界)。

```mermaid
flowchart TB
    Human["编辑器操作"] --> Edit["EditSession · 校验与撤销"]
    Tool["已获批的领域命令"] --> Edit
    Edit --> Doc["SceneDocument · 编辑记录"]
    File["项目与启动场景"] --> Load["Player 冷加载"]
    Doc -->|Play| Bake["BakeRuntime · 生成运行镜像"]
    Load --> Bake
    Bake --> Instance["RuntimeSceneInstance · 每次加载独立"]
    Instance --> World["World · 实体与组件"]
    Logic["Behaviour / System / 调度任务"] -->|受检写入| World
    World -->|已提交的状态| Draw["场景提取与 UI 合成"]
    Draw --> DX["DX11 画面"]
    World -.->|仅编辑器，暂停后确认差异| Edit
```

- **C# / .NET 8** 管理文档、资产、编辑命令和运行状态。运行时采用实体、组件与系统（ECS）组织游戏逻辑。实体代表对象，组件保存数据，系统批量执行规则。
- **C++** 通过原生插件提供窗口、ImGui、DX11、物理与数值内核。它持有设备、求解器等专用资源，通用场景和游戏规则归托管侧。
- **Python** 用于独立的可选工具进程。它只接收限定范围的数据副本。游戏循环不等待 Python、模型或网络响应。

## 场景的一生

以“在编辑器移动小船，试跑后保留这艘船的改动”为例。关键问题是每一步写到哪里。

| 步骤 | 数据与职责 | 失败或取消 |
| --- | --- | --- |
| 1. 打开 | [ProjectContext](../managed/Ncma.Application/ProjectContext.cs) 校验项目和相对路径。[SceneDocument](../managed/Ncma.Scene/SceneDocument.cs) 保存按顺序排列的对象、组件值、脚本绑定和 UUID 索引 | 文件不合法时保留原文档，不忽略未知组件 |
| 2. 编辑 | [EditorWorkspace](../managed/Ncma.Editor.Services/EditorWorkspace.cs) 核对界面所属会话与修订。拖动先形成草稿，确认后由 [EditSession](../managed/Ncma.Editor.Core/EditSession.cs) 执行领域命令并记入共享历史 | 旧点击、错误目标或过期修订被拒绝。取消草稿不产生一次有效编辑 |
| 3. 保存 | [SceneDocumentFiles](../managed/Ncma.Scene/SceneDocumentFiles.cs) 先校验文档和已有目标，写入同目录临时文件并刷新，再按原计划创建或替换 | 若创建过程中已有同名文件，拒绝覆盖。替换结果不明确时保留恢复数据，禁止删除目标后重试 |
| 4. 开始 Play | [EditorSessionOwner](../managed/Ncma.Editor.Services/EditorSessionOwner.cs) 核对场景修订、资产代次和脚本绑定，生成镜像并实例化。运行期间冻结场景编辑 | 启动失败按持有关系关闭资源。若关闭未完成，保留资源和冻结状态供重试 |
| 5. 运行 | [RuntimeSessionOwner](../managed/Ncma.Application.Runtime/RuntimeSessionOwner.cs) 管理脚本目录的借用、运行组合和 Play 会话。将小船移到另一个位置时，改变的是本次运行的 World | 这一步没有修改编辑文档 |
| 6A. 直接停止 | 关闭会话，释放借用资源，回到原编辑文档 | 丢弃本轮运行产生的位移。若要保留，请在停止前选择 6B |
| 6B. 保留指定对象的改动 | 先暂停，再按对象的持久标识（UUID）[提取差异](../managed/Ncma.Editor.Services/EditorRuntimeChanges.cs)。用户确认变更摘要与删除目标后，[停止 Play 并应用](../managed/Ncma.Editor.Services/EditorRuntimeChanges.Apply.cs)到原编辑事务 | 会话、修订、脚本代次改变，或停止未完成时拒绝写回。成功后仍可撤销，持久化另行保存 |

### 文件、镜像和实例

[`BakeRuntime`](../managed/Ncma.Scene/SceneDocument.Bake.cs) 在明确的加载边界读取文档快照，验证组合并规范化组件、脚本和导出字段，保留对象顺序。[`RuntimeSceneImage`](../managed/Ncma.Scene/RuntimeSceneImage.cs) 保存可重复加载的内容及其摘要。每次 `Instantiate` 都按实际注册表复验，建立新的 [`RuntimeSceneInstance`](../managed/Ncma.Scene/RuntimeSceneInstance.cs) 和 World。编辑器视口还可以建立独立的[编辑预览](../managed/Ncma.Editor.App/EditorSceneProjection.cs)，预览使用停在第 0 步的实例，文档变化后可重新生成。

[开发 Player](../managed/Ncma.Player.App/PlayerSceneLoading.cs) 启动时读取作者场景并执行同一转换，主循环不持有作者文档。[成品入口](../managed/Ncma.Player.App/GameLaunch.cs)将转换前移到构建阶段，启动时读取已烘焙的运行镜像，不需要作者项目。

| 数据 | 保存位置和有效期 |
| --- | --- |
| 游戏与资产身份 | `ProjectId` 和持久 UUID 用于跨文件、跨会话定位，受控资产另核对代次和摘要 |
| 作者文件 | [项目入口](../managed/Ncma.Editor.App/EditorProject.cs)支持 `.ncmaproject` v1 和 v2、场景 [`.ncmascene` JSON v1](../managed/Ncma.Scene/SceneDocumentCodec.cs)、界面 [`.ncmaui` v1](../managed/Ncma.Ui/UiCodec.cs)、动画图 [`.ncmaanim` v5](../managed/Ncma.Animation/Graph/AnimationGraphCodec.cs)、蒙太奇 [`.ncmamontage` v1](../managed/Ncma.Animation/Montage/AnimationMontageCodec.cs) |
| 运行引用 | [Entity](../managed/Ncma.Runtime/Entity.cs) 由 World 身份、槽位和代次组成。删除复用或更换实例后，必须凭 UUID 重新解析。实体句柄、GPU 句柄和撤销栈不写入场景 |

场景对象是扁平列表。对象可以为空，Transform 按需添加。骨骼、动画图与 UI 各有内部结构，均不引入场景变换继承或递归删除。旧 `.ncscene` 不再读取、转换或保存。

### M12 关卡切换与进度

**关卡是发布配置内的可达场景。** v2 作者工程可选用 v3 版 `.ncexport`。[作者目录](../managed/Ncma.ProjectModel/LevelCatalog.cs)将关卡 ID 映射到已选场景，检查点 ID 映射到本关带变换的对象。预检和烘焙共用[逐关卡画面检查](../managed/Ncma.Editor.Services/GameRenderInputs.cs)。[运行清单](../managed/Ncma.Application.Runtime/GameLevels.cs)的第 2 版随包交付这份映射。旧配置继续生成第 1 版清单，直接进入原场景。

| 生命周期 | 负责的状态 | 交接规则 |
| --- | --- | --- |
| 一份成品 | 发布配置限定可达关卡、场景镜像、相机、UI 和检查点映射 | 用稳定 ID 找到当前包内条目。重排不改变身份。插件组合与画面模式在启动时确定 |
| 一次运行 | 宿主持有窗口、设备、输入焦点与当前会话。游戏 C# 规则提出切换请求 | 在帧边界准备目标。失败保留原会话，成功才交接输入与呈现。每个运行实例只持有一个权威 World，候选不接收玩法输入或推进固定步 |
| 一次关卡会话 | 实体、脚本、物理状态、UI 票据及场景资源租约 | 离开后旧引用失效，重进时重新解析 UUID。暂停菜单由宿主响应，不给暂停中的玩法补发输入 |
| 跨版本进度 | 按项目和数据槽隔离的关卡 ID、检查点 ID、版本与游戏进度 | 用新版镜像重建关卡，验证后恢复进度。[会话快照](../managed/Ncma.Scene/RuntimeSceneInstance.cs)只在原会话内使用。升级失败保留原件 |

[游戏脚本](../managed/Ncma.Managed/GameFlow.cs)通过 `Context.Services.Flow` 请求操作。每次激活有独立的会话 ID 和代次。[宿主](../managed/Ncma.Player.App/GameFlowRun.cs)核对当前会话与操作序号，最多保留一个未提交请求。单纯保存检查点不重建场景。遇到切换时，[PlayerRunner](../managed/Ncma.Player.App/PlayerLevels.cs)先在原窗口和设备上准备独立的场景、渲染绑定、物理世界、脚本和 UI。启动回调不能提交存档、切换或播放声音。准备及存档检查通过后才交换所有权。旧资源关闭失败时暂停并重试释放，不重放已提交操作。

[编辑器关卡预览](../managed/Ncma.Editor.App/EditorProject.cs)按作者目录规则固定界面包，切换标题页和游戏页时只改变视口中的 UI 实例。声明的按钮、滑块与文本框可用于校验和编辑。只有宿主显式提供的动作表能接入单场景 Play。成品仍要求精确的 `assets/` 路径和内容摘要。

编辑器通过[试跑审阅](../managed/Ncma.Editor.Services/GameExportWorkspace.Release.cs)启动同一份暂存成品，数据写进独立预览槽。原编辑文档和选择留在编辑器进程内。[启动校验](../managed/Ncma.Editor.Services/GameHostCommand.cs)将标题就绪和分段报告绑定到同一运行 ID，核对会话、World、模块、步数、帧数和命中总数。长会话保留启动段和最近 192 段，更早的中间段只保留合计。

[可运行样例与格式](M12_WORKSPACE.md) · [异常恢复用例](M12_IMPLEMENTATION_PLAN.md#m126-联合验收) · [本机验证与人工项](M12_VERIFICATION.md)

## 一次固定步

**帧**是应用处理输入和呈现画面的节奏，**固定步**是游戏规则推进一次的单位。两者可以不同步。[编辑器帧循环](../managed/Ncma.Application/ApplicationLifetime.cs) 依次处理平台事件、编辑意图、外部请求、呈现准备、输入、Play 和显示。Player 有自己的主循环，两者共用 [PlaySession](../managed/Ncma.Gameplay/PlaySession.cs) 与 [WorldRunner](../managed/Ncma.Runtime/WorldRunner.cs)。

### 跟一次真实的脚本调用

打开[参考项目](../engine/assets/examples/player/sample.ncmaproject)，沿 `startupScene` 找到[启动场景](../engine/assets/examples/player/start.ncmascene)。对象 `Reference Character` 有一个变换和一个 [RotatorBehaviour](../managed/Ncma.Gameplay.Sample/RotatorBehaviour.cs)。场景把转速设为每秒 45 度、倍率设为 1。按默认 1/60 秒的固定步计算，每步绕 Y 轴转 0.75 度。脚本通过 `GameObject.LocalTransform` 读写同一实体的组件，下一步从提交后的旋转继续。

这三个文件适合追踪代码。实际启动 v1 项目还要有编好的 `Ncma.Gameplay.Sample.dll`。[脚本目录](../managed/Ncma.Scripting/ScriptCatalogService.cs) 从受信程序集加载候选类型并校验导出字段，[脚本绑定](../managed/Ncma.Scripting/ScriptBindingClosure.cs)记录目录代次与解析结果。

- **启动与停止。** 会话创建 Behaviour 实例，调用 `OnCreate`，对已启用的行为调用 `OnEnable`。停止时为相应实例执行 `OnDisable` 和 `OnDestroy`。
- **重载。** 普通会话先暂停并预检新实例。预检失败保留旧实例，旧实例清理后若新实例激活失败则进入故障状态。已绑定物理求解或其他组合资源时，`PlaySession.Reload` 走停止和重建流程。这条路径只处理游戏脚本，不提供任意插件的热装卸。

### 数据与执行

| 角色 | 负责的状态 | 使用约束 |
| --- | --- | --- |
| [World](../managed/Ncma.Runtime/World.cs) | 每个运行实例的一份实体、组件池和时钟 | 所有者线程访问。当前上限 4,096 个对象，每个对象最多 64 个组件，快照预算 4 MiB |
| [GameObject](../managed/Ncma.Managed/SceneWorld.cs) | 同一 Entity 的游戏代码入口 | 读写底层组件，不另存一份位置、生命值或组件集合 |
| [Behaviour](../managed/Ncma.Managed/Behaviour.cs) 与 System | 对象脚本生命周期和跨对象规则 | 普通系统用[强类型查询](../managed/Ncma.Runtime/EntityQuery.cs)，运行中的增删经命令或[结构批次](../managed/Ncma.Runtime/World.StructuralBatch.cs)提交 |
| [ScheduleGraph](../managed/Ncma.Runtime/ScheduleGraph.cs) | 显式任务、读写集合、前驱与线程约束 | 默认串行，可显式启用有界工作线程。旧脚本和系统不会自动并行 |
| [CompositionRegistry](../managed/Ncma.Runtime/CompositionRegistry.cs) | 从生成的程序集模块建立组件注册表 | 在启动或重组时调用 `Build()`。有类型描述不代表获得写权限 |

### 以角色攻击为例

1. **读输入。** 读取本步按键和已提交的 UI 动作，处理待执行的生命周期回调。默认固定步长为 1/60 秒，交互帧默认最多追赶 8 步。严格模式在超预算时拒绝推进。
2. **提出变化。** `OnFixedUpdate`、顺序系统和已绑定的调度任务生成本步候选。角色根据动作状态和根运动提出位移。普通组件读取看到已提交状态，不能依赖另一段逻辑刚写入的候选值。
3. **处理碰撞。** [运动协调器](../managed/Ncma.Movement/MovementCoordinator.cs) 预检后调用绑定的数值服务。角色位移受碰撞约束，指定的写入者发布最终结果。动画和脚本不能同时争写受控的变换。
4. **提交。** `PlaySession.RunStep` 准备组件、绑定、实例、命令回执、输入消费与呈现数据。提交成功后才对外提供新状态，观察器只读。帧模式可执行零个或多个固定步，再派发对 World 只读的 `OnUpdate`。无窗口固定步模式不派发它。
5. **呈现。** 从已提交数据提取画面。图形恢复可以重建显示资源，不能重放已消费的攻击输入。

**调度任务如何读到前一步的新值？** 任务回调只使用 [ScheduleContext](../managed/Ncma.Runtime/ScheduleContext.cs)。例如伤害计算要把结果交给本次调度中的统计任务，生产者须声明资源写入并调用 `WriteResource`，消费者声明读取、把生产者列为直接前驱，再调用 `ReadOutput`。重复读组件初始列不会得到本次输出，插件启动次序也不产生任务依赖。

### 失败时保留什么

| 故障位置 | 处理边界 |
| --- | --- |
| 托管候选提交前 | 中止本次候选，保留已提交状态。脚本私有变量与外部 IO 不在事务范围内 |
| 物理求解已执行，后续提交失败 | 求解器可能已经前进。耦合会话进入故障状态，停止并按受控路径重建，不能假定物理状态已经回滚 |
| 提交后观察器失败 | 已提交的 tick 保留，故障交给会话处理，不重复执行该步 |
| 显示设备或资源关闭失败 | [Editor](../managed/Ncma.Editor.App/EditorRunLoop.cs) 与 [Player](../managed/Ncma.Player.App/PlayerRunner.cs) 只在允许的呈现故障点请求恢复。仍有借用者时保留资源与关闭责任，待明确重试 |

## 内容与画面

### 从源文件到可加载资源

1. **登记与导入。** 资产用 UUID 标识。[ImportCoordinator](../managed/Ncma.Assets.Authoring/ImportCoordinator.cs) 管理任务，独立 [ImportWorker](../managed/Ncma.Asset.ImportWorker/Program.cs) 校验输入并调用导入内核，产生候选。成功提交后才能把新代次交给消费者。
2. **解析与持有。** [SceneAssetPreparation](../managed/Ncma.Scene.Rendering/SceneAssetPreparation.cs) 按模拟或呈现需求检查依赖。Play 取得对应代次的使用权，重导入不能在运行途中偷偷替换资源。停止时先释放借用资源的呈现对象，再释放底层资源。
3. **运行时读取。** [RuntimeAssetPackage](../managed/Ncma.Assets.Runtime/RuntimeAssetPackage.cs) 支持 NCP1 运行包，单包上限 64 MiB、索引 2 MiB、4,096 个资产。M9 将不可拆分的依赖组写入 NCP1，校验总索引和租约，单组超限则阻断。

### 从游戏状态到画面

| 子系统 | 输入和输出 | 容易混淆的边界 |
| --- | --- | --- |
| 角色与动画 | [ScenePlayRuntime](../managed/Ncma.Characters/ScenePlayRuntime.cs) 组合动画与角色。动画图、BlendSpace、分层、蒙太奇和事件生成姿态与根运动，数值内核参与采样与蒙皮 | 骨骼内部层级不改变场景对象组织。根位移由运动系统结合碰撞结果发布 |
| [Ncma.Scene.Rendering](../managed/Ncma.Scene.Rendering/RenderSceneExtractor.cs) | 从已提交的场景与组件提取视图，解析资产、相机、光照和动画数据 | 负责场景语义。逐帧提取无需重新序列化整个编辑文档 |
| [Ncma.Rendering.Scene](../managed/Ncma.Rendering.Scene/SceneRenderSession.cs) | 组织渲染会话、GPU 资源、阴影、环境光、后处理与显示目标 | 负责把视图画出来。生成、替换和释放图形资源都要核对生命周期 |
| [用户界面与游戏内显示（HUD）](../managed/Ncma.Ui.Rendering/SceneUiPresentation.cs) | 独立 UI 文档经布局、预览、[准备并发布](../managed/Ncma.Editor.Services/EditorUiPublication.cs)后，场景通过选择引用运行包 | UI 草稿、预览、已发布 HUD 各自独立。撤销场景选择不删除不可变包。编辑器 ImGui 只负责工具界面 |

2D 和 3D 共用设备、资源与提交设施。纯 2D 走独立 UI 和文字路径，3D 可选用 PBR、GPU 蒙皮、阴影、IBL、色调映射和 Bloom，再合成 HUD。公共 [RenderGraph](../managed/Ncma.Rendering/RenderGraph.cs) 和已注册的特性支持定制。纯 2D 是否已从产品中移除全部无关 3D 文件，必须检查具体包。

### M11 预制体与资产预览

v2 作者项目把模板写在 `.ncprefab`，把各场景的成员映射、放置基准、原版本和字段覆盖写在 `.ncinstances`。放置时生成独立对象 ID，位置和内部引用展开到场景。模板升级按对象 ID、组件类型和已登记的字段做三方合并。编辑器列出差异，作者逐项处理冲突，通过原有 EditSession 提交。文件事务覆盖模板、当前场景的实例记录和已保存的场景，撤销与重做复用同一历史。

预览器从资产目录按页准备静态网格与材质，独立相机和离屏目标只负责展示。项目扫描器检查模板、实例与资产的强引用。运行和导出沿用扁平场景，Player 无须加载作者文件，也无需启用额外的项目插件或计算内核。详见 [M11 实施计划](M11_IMPLEMENTATION_PLAN.md) 与 [操作指南](M11_WORKSPACE.md)。

## 工具与权限

编辑器同时接受本地操作、MCP 请求和可选 AI 提案。三者能做的事由宿主授权决定，涉及编辑的操作最终回到相应的领域命令。

| 入口 | 到达编辑器的路径 | 决策点 |
| --- | --- | --- |
| 人工编辑 | [EditorPresenter](../managed/Ncma.Editor.App/EditorPresenter.cs) 收集意图，工作区生成命令，EditSession 处理历史 | 核对当前文档、修订、目标和交互状态。删除对象须确认 UUID |
| [MCP 工具](EDITOR_MCP.md) | [独立进程](../managed/Ncma.Editor.Mcp/Program.cs) 通过协议和本机管道发送请求，[EditorEndpoint](../managed/Ncma.Editor.Transport/EditorEndpoint.cs) 在所属线程处理队列 | 配对、只读能力与具体写入许可分开。通信线程不执行场景修改 |
| [AI 提案](M8_3_DOMAIN_PROPOSALS.md) | [可选编辑器模块](../managed/Ncma.Editor.Modules/DomainModuleBridge.cs) 发送获批的有界观察，接收结构化提案。C# 预检内容并呈现差异 | [确认执行](../managed/Ncma.Editor.Services/EditorDomainProposals.Execution.cs)前复核项目、会话、修订、权限和时效。模型无权自批 |
| 构建与扩展 | [来源捕获](../managed/Ncma.Extensions.Hosting/ExtensionSourceCapture.cs) 固定已审阅的文件，[工作流](../managed/Ncma.Editor.Services/EditorWorkflows.cs) 关联计划、审批、作业与回执 | 从捕获副本构建。审阅、编译、安装、重启与发布各有边界。撤销场景修改不能撤销外部进程和安装 |

[DeepSeek 适配器](../managed/Ncma.AI/DeepSeekChatAdapter.cs) 在 C# 侧。[gRPC 工具进程](../managed/Ncma.Modules.Grpc/LocalWorkerHost.cs) 是独立可选链路，工具调用通过不代表模型完成了编辑。默认产品不要求 Python。用户级连接设置、会话凭据与项目数据隔离，密钥不入包。[游戏联网](NETWORKING.md)由可选的开发层插件组织传输、会话与同步。GameObject 保持本地语义。

## 工程边界

### 改代码前先确定方向

| 要做的改动 | 属于哪一侧 | 核对方法 |
| --- | --- | --- |
| 两个宿主都要跑的规则 | 放进运行模块，由各入口组合。游戏逻辑只使用运行时数据 | 从 Player 沿引用检查，不能为了一个功能引入 Editor 或编辑历史 |
| 仅在制作时使用的命令 | 由工作区创建，交给编辑服务和领域事务 | 停止 Play 后仍能撤销。运行包无需附带制作工具 |
| 大量姿态、接触点或绘制项 | 由绑定好的模块处理，需要原生计算时一次传入有界批次 | 查循环内的调用次数和数据所有者，避免逐项跨语言或同步等待工具 |
| 新的可选能力 | 沿用宿主的注册表、调度器和生命周期，明确谁释放持有的资源 | 同时列出禁用后的行为和仍被其他功能依赖的文件。M9 统一管理方式见[插件与发布](#插件与发布) |

### 托管工程

以下只统计 `managed/` 下各 `.csproj` 显式声明的 `ProjectReference`，含入口本身。69 个工程中含测试、示例和工具。以两个应用为起点沿引用去重，可得到下表。

| 开关 | [Editor.App](../managed/Ncma.Editor.App/Ncma.Editor.App.csproj) | [Player.App](../managed/Ncma.Player.App/Ncma.Player.App.csproj) |
| --- | ---: | ---: |
| 默认 | 30 | 23 |
| `NcmaEnableAI` | 33 | 23 |
| `NcmaEnableExtensions` | 32 | 25 |
| 两者同时开启 | 35 | 25 |

默认两端共享 22 个托管工程。默认 Player 的引用路径不经过 Editor、Gui、资产制作或导入工程。`Runtime` 不直接引用其他托管工程。`Managed` 和 `Scene` 分别引用 `Runtime`，`Gameplay` 再将二者组合。AI 只为编辑器引入 `Editor.Modules`、`AI`、`Modules`。可选扩展为两个宿主各增加 `Extensions.Hosting` 和 `Extensions`。上述数字不包含原生 DLL、NuGet 包、独立工具或动态加载的游戏程序集，不能据此推断入包体积。

[Directory.Build.targets](../managed/Directory.Build.targets) 在编译时引入 [Ncma.CodeGen](../managed/Ncma.CodeGen/ComponentGenerator.cs) 分析器，与运行时共享[字段规则](../managed/Ncma.CodeGen.Shared/FieldContract.cs)。生成的 `ComponentModule` 用于类型注册，分析器及 Roslyn 依赖不得进入正常产品引用或发布结果。

### 原生插件

这里的“原生插件”沿用工程中的库与加载器命名。窗口和 GUI 等平台适配模块也可能以 DLL 交付。只有承担高性能计算任务的内部模块才称为[底层插件](#底层插件与开发层插件)。

[CMake 构建目标](../CMakeLists.txt) 和[候选包脚本](../scripts/Package-M2_7.ps1) 分别回答“能构建哪些原生模块”和“给哪个产品放入哪些文件”。[PluginLoader](../managed/Ncma.Interop/PluginLoader.cs) 负责相应插件的装载与检查。跨语言调用使用有版本号的 C 二进制接口（ABI）、固定布局的值、容量受限的批量缓冲与不透明句柄。宿主约定谁分配、何时释放、在哪个线程关闭。CLR 对象、STL 容器和 C++ 异常不跨边界。

| 原生目标 | 作用 | 所有权边界 |
| --- | --- | --- |
| `NcmaPlatform`、`NcmaGui` | GLFW 窗口与输入、Dear ImGui 呈现 | C# 处理编辑命令。Player 无需编辑器 GUI |
| `NcmaRenderer`、`NcmaText` | DX11 设备与图形执行、文字处理 | C# 管理管线策略和资源使用期，原生侧管理设备对象 |
| `NcmaPhysics` | Box2D 与 Jolt 求解 | [PhysicsService](../managed/Ncma.Physics/PhysicsService.cs) 和运行组合按需启用，两个求解器现共用一个原生目标 |
| `NcmaAnimationKernel`、`NcmaImportKernel`、`NcmaNative` | 姿态数值、独立导入、动画和角色预览等接口 | 导入工具与运行包分离。`NcmaCore` 是原生静态库，游戏 World 和主程序仍在 C# |

### 对照实际 Player 包

`Player.App` 直接引用托管的 `Ncma.Physics`。这说明游戏能调用物理服务。要判断目标包里有没有求解器，还需查看打包脚本和目标文件。下面以同一批 Windows x64 的 Release 候选为例。

| DX11 候选 | 托管 `Ncma.Physics.dll` | 原生 `plugins/NcmaPhysics.dll` | 清单列出的文件 | 文件字节合计 |
| --- | --- | --- | ---: | ---: |
| `player-dx11` | 有 | 无 | 113 | 6,636,057 |
| `player-dx11-physics` | 有 | 有 | 116 | 8,022,140 |

开启物理的候选多出 **1,386,083 字节**，来自原生求解器以及 Box2D、Jolt 两份许可文件。两者都带 `NcmaAnimationKernel.dll`。因此，若要交付不含无关 3D 文件的纯 2D 成品，还需按功能检查原生目标、注册、着色器和实际加载记录。

本例来自源码 `AA94CB3F…`、捕获 `ad931437…` 的候选。可在该捕获的 `source/out/verification/m2-7/Release/packages.json` 找到两个包的位置。按各包 `deployment-manifest.json` 的 `files` 逐项核对大小和哈希，不计清单自身，不含压缩效果。这里只说明当次包内文件，运行时是否加载需另验。

## 插件与发布

### 底层插件与开发层插件

**“底层插件”是引擎内部高性能计算内核的工程称呼。** 它负责用更低的时间和资源成本完成一批计算。引擎决定何时调用、如何绑定和释放。项目作者只管理开发层插件，内核没有独立的项目插件身份。

| 判断项 | 底层插件（计算内核） | 开发层插件（项目插件） |
| --- | --- | --- |
| 解决的问题 | 一批计算怎样高效完成 | 项目要增加哪些可选功能 |
| 谁管理 | 引擎的构建系统与相应运行模块 | 开发者通过项目插件管理器登记、选择、审阅和启停 |
| 配置与交付 | 内核本身不登记 `.ncplugin`，不提供项目级安装或开关。可以静态链接、独立编译或共享原生库 | `.ncplugin` 声明功能、依赖与贡献的模块，`Settings/Plugins.json` 和 `.ncexport` 管理项目选择与发布范围 |
| 数据与执行 | 接收有界输入，执行批量计算，返回结果。可持有专用求解器、缓冲或设备句柄 | C# 模块持有玩法规则、会话和编辑命令。组件由 World 持有，文档由既有编辑事务提交 |
| 验证重点 | 结果正确性、耗时、分配、数据复制量和跨语言调用次数 | 依赖、授权、禁用影响、独立运行、恢复与实际入包情况 |

**判断方法。** “项目是否需要联网”由开发者决定。“一批骨骼姿态如何混合得更快”由引擎决定。必需能力同样可以使用计算内核。可选功能也可以完全由托管模块实现。

#### 内核的调用边界

1. C# 负责规则、调度和结果提交。运行模块初始化时绑定强类型接口，原生内核通过版本化 C ABI 校验布局、容量和能力。固定步和逐项循环不查询插件管理器。
2. 只传计算需要的数据。以[姿态混合](../managed/Ncma.Animation.Native/PoseKernel.Blend.cs)为例，动画系统确定输入姿态与权重，内核批量输出局部姿态和模型矩阵。动画状态机、事件和游戏规则仍由托管侧管理。
3. 优化前后使用相同输入和精度约束比较结果，计入整理数据、跨边界传输和回收的成本。接口、DLL 或原生代码本身不足以证明性能收益。

#### 如何理解现有清单

- **功能和实现分开。** [Box2D](../engine/assets/examples/export/Solvers/Plugins/Box2D/Box2D.ncplugin)与 [Jolt](../engine/assets/examples/export/Solvers/Plugins/Jolt/Jolt.ncplugin) 清单描述可选物理能力，共用 `ncma.physics` 构建单元。[物理服务](../managed/Ncma.Physics/PhysicsService.cs)管理求解器。选择一种物理能力不需要再为求解内核安装插件。
- **一个插件可以有多个模块。** [战斗示例](../engine/assets/examples/export/Island/Plugins/Combat/Combat.ncplugin)同时声明运行与编辑模块。[联网示例](NETWORKING.md#配置与依赖)将传输、会话和同步组织在同一个开发层插件中。常规收发与连接管理属于联网功能。只有确需加速的批量计算才考虑交给内核。
- **保持格式兼容。** [PluginSource 与 ModuleScope](../managed/Ncma.Export/Manifests.cs)分别表示来源和模块作用域。`Developer`、`nativeAbi` 和 [L1～L3](M9_IMPLEMENTATION_PLAN.md#22-迁移等级与可验证状态)都不定义内核身份。沿用 [v2 清单](../managed/Ncma.Export/PluginReader.cs)，不增加 `layer` 字段。内核依赖可在构建诊断中展示，无需项目作者单独管理。

[M10 实施计划](M10_IMPLEMENTATION_PLAN.md#插件分层与联网)列出项目插件的操作和验收边界。

### M10 项目工作区

- **项目身份。** [创建事务](../managed/Ncma.Editor.Services/ProjectCreation.cs)先预览，再在同卷暂存，检查清单、实际 Release 配置和输入后才发布。v1 沿用 `ProjectContext`。v2 由每个窗口自己的 [AuthoringSession](../managed/Ncma.Editor.Services/AuthoringSession.cs)记录项目 ID、根目录和文件身份、窗口、代次、配置与场景。打开时不执行项目脚本。
- **编辑和运行。** 场景、UI、动画图和插件各自持有草稿与历史。[C# 面板](../managed/Ncma.Editor.Services/BehaviourWorkspace.cs)分开审核离线准备、编译和执行。绑定时从可移植 PDB 的源文档及程序集元数据匹配类型，不运行构造函数。只有本次执行授权才能加载已核验的内存镜像。停止或完成受审写回后释放可执行脚本，关闭失败仍由原宿主负责重试。
- **开发层联网。** [回环插件](NETWORKING.md)在开发宿主中对两个独立实例执行输入和快照同步。每个实例使用自己的 World 和调度器。消息、端点和句柄不会写入场景。插件发现与依赖解析在固定步之外完成。
- **多配置和恢复。** [变更审阅](../managed/Ncma.Editor.Services/ProjectChanges.cs)用内存文档预览新配置和依赖差异，按已核实的路径和文件身份切换。重启后[恢复操作](../managed/Ncma.Editor.Services/ProjectRecovery.cs)复核记录、原文件与候选内容。正式版和试玩版共享脚本与项目 ID，分别限定入口、资源和存档槽，沿用 [M9 发布事务](M9_WINDOWS.md#从作者项目到成品)。

### 项目与装配现状

**G V2.1 · M9.1-E 插件审阅。** 项目决定游戏身份，插件描述可选能力，模块执行具体工作，发布配置选择同一游戏的交付变体。作者侧 [Ncma.Export](../managed/Ncma.Export/AuthoringProject.cs) 负责 v2 项目、插件选择和发布配置的只读预检，[示例与字段表](M9_IMPLEMENTATION_PLAN.md#m91-a-首轮任务)说明与 v1 的区别。[PluginAnalysis](../managed/Ncma.Export/PluginAnalysis.cs) 按配置求解依赖、报告禁用影响和未核实领域。[RuntimeBuildGraph](../managed/Ncma.Export/RuntimeBuildGraph.cs) 按配置核对生成模块、组件契约与场景脚本，单独编译 ECS 调度图。[RuntimePluginSession](../managed/Ncma.Export/RuntimePluginSession.cs) 持有固定脚本租约与 Play，停用时先撤权、排空再逆序关闭。独立的 [Ncma.Export.Physics](../managed/Ncma.Export.Physics/PhysicsPreview.cs) 按配置绑定 Box2D、Jolt 或两者，固定步在 Play 预检后调用数值模块。无物理时不创建该服务；单一求解器仍共用原生 DLL。[Ncma.Export.Rendering](../managed/Ncma.Export.Rendering/RenderPreview.cs) 将纯 2D 与 3D + HUD 绑定到不同设备模式。纯 2D 直接提交 UI，3D 按场景准备 PBR、阴影、环境、后处理及姿态依赖，再叠加被动 HUD。两条路径共用 DX11 库，区分计划变体与实际绘制次数。当前 Player 不依赖导出器。

编辑器从 [Ncma.ProjectModel](../managed/Ncma.ProjectModel/Ncma.ProjectModel.csproj) 读取作者项目与 [PluginDraft](../managed/Ncma.ProjectModel/PluginDraft.cs)，共用独立的 [Ncma.PluginContracts](../managed/Ncma.PluginContracts/Ncma.PluginContracts.csproj) 元数据契约。默认编辑器不链接扩展执行宿主。[PluginDomainScanner](../managed/Ncma.Editor.Services/PluginDomainScanner.cs) 在显式操作时读取脚本、动画图、UI 与资产，不执行项目代码。无法可靠识别的输入阻止写入。[PluginSettingsSession](../managed/Ncma.Editor.Services/PluginSettingsSession.cs) 在审阅与确认时分别复核输入，只替换 `Settings/Plugins.json`，保留原件和单步撤销，不修改场景历史、不热卸载。待重启与[实际激活、类型注册、编译和入包回执](../managed/Ncma.Editor.Services/PluginProductObservation.cs)相互独立；正式回执生产、按配置裁剪和游戏导出仍待实现。

**M9.1-F 本地源码。** [插件管理器](../managed/Ncma.Editor.App/EditorPresenter.PluginManager.cs)可在 v2 项目新建 [Combat 模板](../managed/Ncma.Editor.Services/CombatPluginTemplate.cs)。新建源码不写项目选择；伤害计算由 Runtime 模块直接处理调用方的缓冲区，检查模块独立。[本地读取器](../managed/Ncma.Editor.Services/LocalPluginInputs.cs)复用 Windows 固定文件句柄检查，将来源、清单、文件集合和项目修订绑定到[会话审阅](../managed/Ncma.Editor.Services/PluginSettingsSession.Local.cs)。确认得到的是内存副本，不是执行或安装许可。

**M9.1-G～I 冷路径。** 插件提案走现有工作流账本，单独绑定作者项目；发布预检只接受受限配置。`Ncma.ProjectModel` 保有 [构建单元闭包](../managed/Ncma.ProjectModel/RuntimeBuildUnit.cs)与计划模型，实际宿主复用相同解析。`Ncma.Application.Runtime` 中的 [成品清单](../managed/Ncma.Application.Runtime/GamePayload.cs)核对目录实际文件集及内容，不依赖编辑器和工具，也不是发行签名。

**插件离线依赖。** [准备会话](../managed/Ncma.Editor.Services/PluginSettingsSession.Preparation.cs)复用模块依赖校验和受检文件句柄，不复用引擎工程的还原或执行许可。[专用配方](../managed/Ncma.Editor.Services/PluginOfflinePack.cs)仅支持独立 C# 模块与本地 net8.0 引用包。来源文件只做新鲜度检查，实际暂存取自已审阅副本。[准备输出](../managed/Ncma.Editor.Services/PluginPreparationOutput.cs)独立于安装目录和场景历史，记录配置、捕获、工具与引用集合。回执仅供复核；编译会重新核对并单独审批。

**项目插件编译。** [受控编译计划](../managed/Ncma.Editor.Services/PluginCompilationReview.cs)为每个声明的模块单独生成固定编译参数，显式指定准备副本、框架及模块引用。编辑器不加载项目插件或 Roslyn，由本机受检 dotnet 进程运行 C# 编译器。[编译任务](../managed/Ncma.Editor.Services/PluginCompilerJob.cs)在 Windows 作业中顺序启动模块，到进程树排空才释放输入。取消、超时和观察失败阻止后续启动。[编译回执](../managed/Ncma.Editor.Services/PluginCompilationReceipt.cs)只记录本次编译与产物，不等于验证、安装、激活或发布回执。

**项目插件静态验证。** 成功编译后单独审阅并确认。[检查器](../managed/Ncma.Editor.Services/PluginArtifactValidation.cs)只从受检句柄读取 PE 和程序集元数据，以批准的框架引用和清单声明的模块边界约束真实引用；不解析加载插件类型，不运行测试或初始化器。[验证回执](../managed/Ncma.Editor.Services/PluginValidationReceipt.cs)与编译结果分目录保存，记录成功与拒绝。回执完整、静态规则通过、允许安装和实际激活是四个独立结论。

**项目插件安装。** 成功静态验证后，[安装会话](../managed/Ncma.Editor.Services/PluginSettingsSession.Installation.cs)独立确认一次，在作者项目 `Plugins/installed-<验证编号>/` 下从固定句柄发布清单、许可、资源及 Runtime / Editor 模块。Test 不安装。[安装回执](../managed/Ncma.Editor.Services/PluginInstallationReceipt.cs)记录文件集合和身份，不能授权启动。安装不修改项目选择，也不注册类型、重启、激活或热卸载；所有工作在编辑器显式操作时完成，运行热路径不查插件表。

**选择和重启。** 另行确认后登记为关闭。项目选择变更与扩展组运行是不同事件：[一次性启动请求](../managed/Ncma.ProjectModel/PluginRestartRequest.cs)从已扫描配置取得计划，在正式启动前再次检查来源和库。受信运行宿主启动新组合后才可报告[实际状态](../managed/Ncma.Export/RuntimeBuildGraph.Restart.cs)。编辑器未挂接该宿主时只提供预检，不执行项目插件。

| 用户管理的文件 | 职责 | 与当前实现的衔接 |
| --- | --- | --- |
| `.ncmaproject` | 一个稳定 ProjectId，默认 `Scripts/` 为游戏模块，无自定义插件也可开发 | v1 仍要求现成场景和程序集。旧 `ProjectPlugin(Id, Path)` 不授予执行权，当前 Player 拒绝非空插件覆盖 |
| `.ncplugin` | 可选功能的版本、依赖、能力与所贡献的模块 | 一个插件可贡献多个模块，不要求一插件一 DLL。必需能力保留在核心 |
| `.ncexport` | 同一身份下的发布目标、入口、内容、质量和运行方式 | 发布配置仅能收窄批准范围，不携带密钥。无需 `.ncgame` 或用户维护的 `.ncmodule` |

### 怎样判断要不要做成插件

先问开发者是否需要选择一项功能，再单独判断其中的计算是否值得交给内核。项目身份、事务、调度和最小宿主始终保留。可选功能由管理器处理版本、授权、依赖和启停。逐帧渲染、物理步进或大量资源处理，即使每帧只调用一次，也由启动时绑定的执行模块直接完成。

### 做一个可选战斗功能时

1. **选择能力。** 项目可以选择是否启用战斗。插件管理器在编辑或启动时解析角色、动画和物理依赖。禁用时检查场景、资产、代码和配置。若对象仍强引用生命值组件，列出对象和引用路径并拒绝禁用，保留原数据。
2. **绑定与执行。** 启动时绑定运行模块。逐实体伤害直接通过强类型系统、ECS 或批量接口计算。高频循环不查插件、不反射派发、不逐项发消息、不等待同步 IPC。组件、ABI 或任务图变化后重新组合或重启，不热卸载。
3. **检查实际裁剪。** L1 表示功能已关闭。L2 要核对编译和交付产物。若只启用 Box2D 而 DLL 仍含 Jolt，记录其保留原因。分别核对期望启用、实际激活、类型注册、编译、入包和加载。L3 分发与升级治理后置。

### 一次导出必须回答的四个问题

| 关系 | 需要回答 | 复用的基础 |
| --- | --- | --- |
| 插件依赖 | 哪些能力由谁提供，谁先启动，禁用影响谁 | [ExtensionPlan](../managed/Ncma.Extensions/ExtensionPlan.cs) 处理明确给出的集合，M9.1-B 先解析项目选择、能力和依赖，再交给原入口 |
| 编译引用 | 实际编译并注册了什么，是否还有传递依赖 | [ExtensionComposition](../managed/Ncma.Extensions.Hosting/ExtensionComposition.cs) 最终调用唯一 `CompositionRegistry.Build()` |
| 任务调度 | 哪个任务能读写什么，如何取得前一阶段的新值 | 由调度图验证访问和前驱，独立于插件激活顺序 |
| 资源依赖 | 哪些场景、脚本动态资源、着色器和许可必须一起交付 | [资源依赖检查](../managed/Ncma.Scene.Rendering/SceneAssetDependencyClosure.cs)与运行包是基础，M9 增加空缓存 Cook 与发布清单 |

M9 先生成只读导出计划，随后构建运行内容、生成独立 Player、验证暂存包并受控切换发布目录。正式包排除编辑器、MCP、开发 AI、Python 工具、源码和凭据。分阶段交付条件见 [Windows 导出设计](M9_IMPLEMENTATION_PLAN.md)。

**Windows 实现边界。** ProjectModel 固定计划，Editor.Services 负责受限输入、Windows 工具和目标事务，Application.Runtime 负责清单与成品校验。Player 只链接固定的 C# 游戏逻辑和运行模块。冷路径按清单选择 Box2D/Jolt，Box2D 在已提交固定步使用批量接口，角色运动由 Jolt 协调，二者共用一个原生库。动作伤害提交后只累计已落地命中；脚本从 `Context.Services` 读计数并选择音效和存档，不在求解或伤害循环中调用插件。详见[实际使用、限制及验收](M9_WINDOWS.md)。

### M13 诊断与按需构建

**采集侧只读取数据。** [开发宿主](../managed/Ncma.Player.App/PerformanceRecorder.cs)按运行、会话、世界、关卡和设备代次关联[循环](../managed/Ncma.Application/LoopCosts.cs)、[模拟步](../managed/Ncma.Gameplay/PlaySession.Costs.cs)、[实际绘制](../managed/Ncma.Rendering.Scene/SceneDrawCapture.cs)和[资源租约](../managed/Ncma.Player.App/PerformanceResources.cs)。原模块保留调度、资源所有权与释放职责。默认关闭采集。开启时，[后台写入器](../managed/Ncma.Player.App/TraceWriter.cs)只接收有界数值副本，记录缺口、失败和尾部摘要。正式游戏编译时排除采集与回放控制入口。

**时间与证据。** [DX11 整帧计时](../engine/source/plugins/renderer/FrameTiming.inl)用可选的 query24/v1，现有主提交、蒙皮和 UI 仍按各自的域读取。异步结果回指设备代次和产生帧，不等待 GPU。[离线读取](../managed/Ncma.Editor.Services/PerformanceTrace.cs)验证格式、区间和引用。编辑器只显示已读入的副本。[对比](../managed/Ncma.Editor.Services/PerformanceComparison.cs)先核对环境、操作、进度和已提交结果。缺少输入证明时仅给出观察值。

**构建侧负责选择和举证。** [物理计划](../managed/Ncma.Export/RuntimePhysicsPlan.cs)给出需要的能力。[选择规则](../managed/Ncma.Editor.Services/SolverPackaging.cs)决定使用共享库还是 SDK 内预链接的 Box2D、Jolt 单独变体，并将策略、文件摘要和证明纳入构建与缓存身份。变体由[构建系统](../engine/source/plugins/physics/SolverEvidence.cmake)生成。显式排除缺证时停止。内核不经过项目插件管理器，不允许热卸载。[包体复查](../managed/Ncma.Editor.Services/PackageReview.cs)关联构建回执、运行包成员、注册信息、游戏文件、原始归档及实际探测记录，区分选择、入包、加载与执行。网络仍是可选开发层插件。

[实施计划](M13_IMPLEMENTATION_PLAN.md) · [诊断与构建操作](M13_WORKSPACE.md) · [测试预算](M13_BUDGETS.md) · [验证记录](M13_VERIFICATION.md)。

### M14 图形后端

[M14 开发版](M14_WORKSPACE.md)的 Windows x64 独立 Player 在启动时绑定 DX11、Vulkan 或桌面 OpenGL。项目通过[画面提供者](../managed/Ncma.Export/RuntimeRenderPlan.cs)选择纯 2D 或 3D 加 HUD，发布配置用 `renderer` 指定图形后端。后端由引擎提供，插件管理器不增加单独的 API 开关。

- **选择与构建**　[后端定义](../managed/Ncma.Runtime/GraphicsBackend.cs)集中处理配置名、开发参数、配方与 C ABI 编号。旧画面模块的 `ncma.render.dx11` 继续有效。新版 `ncma.render.view.v1` 在[形成计划](../managed/Ncma.ProjectModel/ExportPlan.cs)时解析为所选后端的一个构建单元。[图形依赖选择](../managed/Ncma.Editor.Services/GameRenderInputs.cs)检查所有场景和动态引用。[运行清单](../managed/Ncma.Application.Runtime/GameGraphicsLink.cs)将选择与所需特性、程序和加载器身份绑定。
- **程序与设备**　DX11 沿用 NCS1 / NPH1。另两个目标用[离线编译器](../managed/Ncma.Shader.Cook/PortableCompiler.cs)从相同 HLSL 生成按环境隔离的 SPIR-V，写入 NCS2 / NPH2。每个 SDK 内只有一个 `plugins/NcmaRenderer.dll`。实际渲染模块保留 Renderer v1 结构，经[设备查询](../engine/source/plugins/contracts/NcmaRendererDevice.h)报告编译后端、能力、设备代次和驱动。Platform 1.5 仅为 OpenGL 请求上下文。
- **提交与恢复**　C# 组织渲染图、资产和帧寿命。原生 [DX11](../engine/source/plugins/renderer/RendererPlugin.cpp) 和 [Vulkan / OpenGL 共享实现](../engine/source/plugins/portable/Renderer.cpp)持有设备对象，按批处理图形命令。设备失效后由[宿主确认](../managed/Ncma.Player.App/PlayerGraphicsRecovery.cs)是否重建同一后端。已提交、已呈现、放弃和待定帧分别计数。图形恢复保留已提交的玩法状态及 World 所有权，撤销尚未提交的切关。
- **验证时**编辑器主界面保留 DX11，独立试跑记录目标后端、实际设备和呈现结果。用[两份样例的六组对照](M14_VERIFICATION.md)验证图像、异常与回收，桌面结果只作为新平台的对照。

### M15 新平台交付规划

**一个工程，多份目标配置。** [Windows 发布计划](../managed/Ncma.ProjectModel/ExportPlan.cs)保留桌面配置。[Android 导出器](../managed/Ncma.Editor.Services/AndroidExport.cs)从已保存的配置读取同一项目、关卡、脚本和资源。独立目标文件指定渲染器、应用 ID、版本号和进度格式。中立 `Flat2D` 映射到 `AndroidCanvas`，符合[场景约束](../managed/Ncma.Editor.Services/AndroidSceneExport.cs)的 `Scene3DWithHud` 可选实验目标 `AndroidVulkan`。只读预检不执行游戏脚本或原生导入器。

[编辑器构建任务](../managed/Ncma.Editor.Services/AndroidBuild.cs)从自身引擎目录读取工具配置，确认后复核快照和目标，隔离输入、后台编译并核验成品。签名密钥只留在开发机。Canvas 按可见状态变化或系统请求重绘。Vulkan 通过[场景构建服务](../managed/Ncma.Editor.Services/AndroidSceneBuild.cs)从可信 SDK 烘焙模型和材质，随包交付 NCP1、许可及每种 ABI 的场景、物理和动画库。两条路径分别编译，裁剪 Android 框架，Canvas APK 不携带这些 3D 文件。

[《路灯守卫》](M15_ANDROID_GUARD.md)复用 M14 设备、资源、深度和交换链能力。游戏线程持有权威 World、Jolt 物理、角色姿态和关卡租约，每个固定步完成后提供[呈现快照](../managed/Ncma.Mobile.Scene/ScenePresentation.cs)。[窗口宿主](../platforms/Android/Vulkan/VulkanSurfaceView.cs)持有原生窗口引用，渲染线程只消费最近的快照，独占设备并提交蒙皮、阴影和场景绘制。暂停、尺寸改变或销毁时先停止提交并释放设备，再归还窗口。场景资源与游戏进度独立于窗口寿命。HUD 由 Canvas 绘制。[窗口和离屏诊断](M15_ANDROID_VULKAN.md)继续独立保留。

[小游戏](MG1_MINIGAME.md)复用 2D 项目捕获与 C# 玩法，通过 WASM 和平台宿主转接画布、触控、键盘、声音与存储。入口与引擎分包分开生成。微信优先，抖音和快手分别构建。Android 原生包和小游戏各自保存进度，升级只在对应应用、平台、项目与数据槽内验证。

- **构建时**按目标核对插件与模块、生成注册入口并准备内容。目标工具链负责生成对应安装包或小游戏工程。旧配置和旧清单继续按原规则读取。
- **运行时**由目标宿主接收平台事件，管理图形表面、触控、声音和存储。C# 调度器在固定步边界处理操作，每个实例保留一个权威 World。宿主随目标交付，联网仍由开发层插件选择，批量计算内核按实际性能需求接入。
- **验收时**对照同一项目的 Windows 成品和目标真机，分别记录 2D、3D、前后台恢复与跨版本读档。参见 [M15 实施计划](M15_IMPLEMENTATION_PLAN.md)和 [Android 宿主与验收记录](M15_ANDROID.md)。

## 改动入口

| 要修改的行为 | 先读 | 对照用例 |
| --- | --- | --- |
| 对象身份、查询或任务权限 | [Entity](../managed/Ncma.Runtime/Entity.cs) · [调度上下文](../managed/Ncma.Runtime/ScheduleContext.cs) | [代次失效](../managed/Ncma.Runtime.Tests/EntityIdentityTests.cs) · [访问权限](../managed/Ncma.Runtime.Tests/SchedulePermissionTests.cs) |
| 保留 Play 修改 | [差异与命令准备](../managed/Ncma.Editor.Services/EditorRuntimeChanges.Apply.cs) | [停止与写回](../managed/Ncma.Editor.Services.Tests/RuntimeChangeApplyTests.cs) |
| 场景保存与工作区 | [文件服务](../managed/Ncma.Scene/SceneDocumentFiles.cs) · [操作指南](EDITOR_WORKSPACE_UX.md) | [场景读写](../managed/Ncma.Scene.Tests/Program.cs) · [工作区交互](../managed/Ncma.Editor.Services.Tests/WorkspaceInteractionTests.cs) |
| 角色动作、UI 制作 | [角色运行组合](../managed/Ncma.Characters/CharacterPlayRuntime.cs) · [独立 UI 工作区](UI_SYSTEM_DESIGN.md) | [动作联合检查](../managed/Ncma.Player.Tests/ActionJointChecks.cs) · [UI 工作区](../managed/Ncma.Editor.Services.Tests/UiWorkbenchTests.cs) |
| 扩展与交付 | [可信扩展](../managed/Ncma.Editor.App/EditorTrustedExtensions.cs) · [构建说明](BUILDING.md) | [扩展组合](../managed/Ncma.Extensions.Tests/ExtensionCompositionTests.cs) · [Player 运行包](../managed/Ncma.Player.Tests/RuntimePackageChecks.cs) |

这些链接用于定位实现和已有用例。实际测试范围及结论由[对应阶段记录](ROADMAP.md#接下来的验收顺序)确定。
