# 游戏联网插件

**设计决定 · M10**　项目只启用一个开发层插件 `game.network`。传输、会话、同步和编辑工具是它的内部模块。单机项目无需联网依赖、账号或网络会话。项目打开、导入、保存、预检和导出本身都不会发起联机。

**实现状态**　[内置清单](../managed/Ncma.Editor.Services/Plugins/GameNetwork/Network.ncplugin)登记三个 Runtime 模块和一个 Editor 模块。[试验宿主](../managed/Ncma.Editor.Services/Plugins/GameNetwork/Editor/NetworkExperiment.cs)校验所选项目、清单摘要、配置和初始对象，显式启动[双端本机回环](../managed/Ncma.Editor.Services/Plugins/GameNetwork/Runtime/LoopbackPair.cs)。当前实现随开发宿主构建，运行时只激活已选能力。两份离线成品均排除试验模块。操作步骤见[工作区指南](M10_WORKSPACE.md#本机联网试验)，测试范围见[联合验证](M10_VERIFICATION.md)。

## 系统边界

| 归属 | 对外能力 | 数据与生命周期 |
| --- | --- | --- |
| **传输模块** | 提供端点、连接、批量收发、超时、取消和关闭，报告可靠性、顺序与容量 | 持有传输句柄、缓冲、收发任务和队列上限。可脱离场景、渲染、编辑器和脚本宿主独立测试 |
| **独立 C# 会话服务** | 协议版本协商、会话状态、身份校验、消息编解码、去重、重连 | 持有会话代次、输入序号、消息预算和协议状态。只认识连接与版本化消息，不持有 World |
| **游戏同步适配模块** | 把获准的输入交给固定步，提交后生成选定的快照和事件 | 持有网络 ID 到当前实例实体的映射。按游戏规则检查控制权和时序，只通过现有调度和命令接口访问模拟 |
| **可选编辑工具** | 显示当前配置、提供者、队列峰值、拒绝原因和回放诊断 | Editor 模块只读受限统计，不参与 Player 链接或消息处理 |
| **宿主** | 核验项目选择、授权、装配和关闭插件 | 启动时注入已核验的接口，协调停止和回收。核心不内置会话，不要求玩法继承联网基类 |

**[底层插件](ARCHITECTURE.md#底层插件与开发层插件)仅指内部高性能计算内核。** 网络连接、收发和队列由传输模块管理。若实测表明大批快照的差异计算成为瓶颈，才考虑把这一段计算交给内核。输入是有界的数据块，输出是差异结果。内核不持有会话，不决定同步对象，不访问 World。调用内核无需在项目中再登记插件。

## 配置与依赖

离线与回环配置共用一个 `ProjectId`。联网在插件管理器中只占一项 `game.network`。宿主在启动时绑定运行模块，模块间的编译引用由清单中的 `dependencies` 描述。运行模块不能依赖编辑检查器。

- **默认单机。** 无插件工程不声明联网插件，也不用为它写排除项。已登记联网插件的工程可在离线配置中显式排除它。共享 `Scripts/` 不直接依赖联网实现，否则预检须指出强引用路径并阻止矛盾配置。
- **显式试验。** `Development` 配置选择 `game.network`。受信开发宿主在试跑时使用插件内部的本机回环传输。回环模拟两个端点，只验证本机收发和同步行为。
- **关闭与发布。** 核对依赖后重建组合，运行时不热卸载。区分功能停用和文件裁剪。对正式联网成品另验传输实现、运行模块与实际包内容。示例只描述组合，不授予加载项目代码、引入外部包或访问网络的权限。

### 两份配置的最小对照

下面只列联网配置。新建的 3D 模板还使用官方显示提供者 `ncma.render.scene-hud`，由 Release 与 Demo 保留。编辑器首次登记联网时默认关闭，并在发布配置中显式排除。启用后才写入下例的试验选择。

以下是**清单示例**，只用于读取与依赖预检。假定项目已声明 `"pluginSettings": "Settings/Plugins.json"`、存在 `Scenes/Main.ncmascene`，且只登记一个联网插件。示例不含可执行代码。

`Plugins/Network/Network.ncplugin` 包含三个 Runtime 模块和一个 Editor 模块。会话依赖传输，同步与检查器分别依赖会话。

```json
{
  "schemaVersion": 2, "id": "game.network", "displayName": "游戏联网",
  "version": "1.0.0", "minimumHostApi": "1.0.0", "platforms": ["Windows"], "license": "Project",
  "modules": [
    {"id": "net.transport", "scope": "Runtime", "buildUnit": "game.net.transport"},
    {"id": "net.session", "scope": "Runtime", "buildUnit": "game.net.session", "dependencies": ["net.transport"]},
    {"id": "net.sync", "scope": "Runtime", "buildUnit": "game.net.sync", "dependencies": ["net.session"]},
    {"id": "net.inspector", "scope": "Editor", "buildUnit": "game.net.inspector", "dependencies": ["net.session"]}
  ]
}
```

`Settings/Plugins.json` 只登记联网插件，不登记内部模块或计算内核。

```json
{
  "schemaVersion": 2,
  "plugins": [
    {"id": "game.network", "manifest": "Plugins/Network/Network.ncplugin", "version": "1.0.0", "enabled": true}
  ]
}
```

`Settings/BuildProfiles/Offline.ncexport` 明确排除联网插件。省略 `plugins` 会继承项目中已启用且未被排除的插件，单写空列表也不能消除内容强引用。

```json
{
  "schemaVersion": 2, "profileId": "offline", "purpose": "Release",
  "scenes": ["Scenes/Main.ncmascene"], "plugins": [],
  "excludePlugins": ["game.network"]
}
```

`Settings/BuildProfiles/Loopback.ncexport` 只选择联网插件。回环由开发宿主与插件内传输模块配合完成。

```json
{
  "schemaVersion": 2, "profileId": "loopback", "purpose": "Development",
  "configuration": "Debug", "plugins": ["game.network"]
}
```

**预检应区分三种错误。** 会话引用不存在的传输模块时报告 `plugin_module_missing`。Runtime 依赖 Editor 时报告 `plugin_module_scope`。模块依赖成环时报告 `plugin_module_cycle`。本例不添加 `layer` 字段，也不把内部模块 ID 填入项目插件列表。

## 一次固定步

```text
收包    传输模块回调 → 有界收件队列 → 会话校验 → 按目标 Tick 排队
模拟    获准输入 → 同步模块 → 游戏模拟与受检提交 → 已提交快照
发包    快照与事件 → 会话编码 → 有界发件队列 → 传输模块
```

1. 接收侧只交付有长度上限的消息副本。按连接、协议版本、长度、频率、会话代次和序号校验。无效消息丢弃并计数，不能触发脚本回调。
2. 固定步开始时，同步模块检查目标 Tick、控制权、映射和实体代次。未来输入只在限定窗口内排队，过期、重复和越权输入不执行。回环样例不做回滚重演。
3. 通过声明读写的调度任务和结构命令执行游戏规则。同一调度的跨阶段新值遵循显式 Resource、直接前驱和 `ReadOutput`。提交失败不发出成功事件。
4. 提交后只导出白名单字段。可替代的旧快照可以合并，可靠消息队列满时必须报告背压或结束会话，不能静默覆盖。发送不能阻塞固定步。记录容量、峰值、丢弃与拒绝原因。

## 身份、协议与生命周期

- 网络实体 ID、连接句柄、持久对象 UUID 和 ECS 实体句柄各自独立。映射至少校验会话代次、运行实例和实体代次。协议单独定义版本、字段范围、编码与兼容策略。不得发送整个场景、组件内存或任意反射字段。
- 不给 GameObject、组件或 Behaviour 基类加入 RPC、自动复制、角色、连接回调或网络所有权字段。同步规则由适配模块持有。网络 ID、令牌和缓存不写 `.ncmascene`、发布配置或编辑历史。
- 断线时撤销旧映射、取消未提交输入。重连协商新代次并重新建立映射。场景切换先停止消费并解除旧映射，再释放场景。只有明确支持跨场景会话时才保留连接。
- 停止 Play 或撤权时拒绝新工作，取消收发，排空或明确丢弃剩余消息，解除映射，逆序关闭会话和传输。关闭失败保留诊断和重试入口，不把仍在使用的句柄交给新实例。
- Python、模型、工具 gRPC 和 stdio MCP 均不提供游戏会话。联机不授权远程编辑器操作，工具进程不持有联机 World。

## 验收与后续范围

实际用例包括[插件解析与故障注入](../managed/Ncma.Editor.Services.Tests/M10WorkspaceTests.Network.cs)、[固定步比较](../managed/Ncma.Editor.Services.Tests/M10WorkspaceTests.Benchmark.cs)与[成品检查](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.M10.cs)。本机队列每端 32 个槽，单槽最多 64 字节，样例消息为 40 字节。实验中没有外部网络服务或独立收发线程。

| M10 检查 | 必须看到的结果 |
| --- | --- |
| 默认单机 | 未安装联网插件仍可新建、编辑、Play 和导出。运行时无联网任务和端点，另查引用、文件和加载记录 |
| 组合负例 | 模块缺失、依赖环、作用域错误、版本冲突和离线强引用均在启动前说明原因。保留原配置和上一份可用成品 |
| 本机双端 | 启动两个隔离会话与模拟实例。发送一次带序号的移动输入，接收端只应用一次，发回已提交的位置和 Tick。两端不共享 World 或可变缓冲 |
| 故障与恢复 | 注入重复、乱序、延迟、丢包、超长消息、队列满和断线。重连后旧包无效，停止后端点、任务和映射回到基线 |
| 热路径 | 核对同一回放的直接绑定与插件组合结果。逐消息与逐实体路径不查插件、不做反射派发、不等待同步 IPC |

真实跨机联机另行定义玩法、拓扑、认证与传输保护、延迟和带宽预算后再选后端。服务端权威、客户端预测、纠正重演、快照插值与命中补偿按玩法单独评估。本机回环不证明跨机可用、跨平台确定性或公网服务已部署。
