# M11 · 资产与预制体

2026-12-29 启动。面向 Windows x64 / DX11 的 v2 作者项目。[操作指南](M11_WORKSPACE.md) · [验证记录](M11_VERIFICATION.md) · [开发路线图](ROADMAP.md) · [引擎架构](ARCHITECTURE.md) · [M3.7 原设计](M3_7_IMPLEMENTATION_PLAN.md)

## 作者要能做什么

在场景中制作一盏路灯，保存成模板，放置两份。把第二盏的材质从琥珀色换为薄荷绿。更新模板的模型，两盏路灯都采用新模型，第二盏仍然是薄荷绿。一次撤销应同时还原模板、场景和实例记录。关闭重开后能继续制作，导出的游戏保留最终画面。

## 实施顺序

| 阶段 | 工作 | 核对方法 |
| --- | --- | --- |
| M11.1 保存与放置 | 沿用已有提取和放置预检。提供模板库、放置位置和确认步骤 | 两次放置得到独立的实例和对象 UUID。原对象保留，位置相对模板基准烘焙，跨对象引用随实例重映射 |
| M11.2 实例覆盖 | 移动整份实例、单独改材质、还原、应用到模板、解除关联、删除指定成员 | 未关联对象仍可普通编辑。场景级客户端无文件权限。删除只影响批准的 UUID |
| M11.3 同步与恢复 | 当前场景内按同源实例预览差异，更新模型与材质集，保留独立颜色 | 同字段冲突显示原值、模板值、本地值，逐项选择后才能提交。试验撤销、重做、外部改写和故障恢复 |
| M11.4 找资产 | 模型缩略图、独立材质球预览、从资产定位到使用对象 | 预览不改场景、选择或历史。点击引用可定位，多处使用可逐项查看，缺失时能看到原因 |
| M11.5 联合验收 | 用同一份工程完成制作、关闭重开、导出和独立 Player 复核 | 对照模型及颜色、前后文件摘要、独立运行和进程退出结果。分别记录自动检查和人工观察 |

## 数据和权限

- 编辑器沿用 M10 的项目窗口、唯一的 EditSession、资产目录和失效检查。制作功能随编辑器提供，游戏无需选择插件。没有新增运行时调度、内核或网络依赖。
- 项目内的 `Assets/<模板 UUID>.ncprefab` 使用已有 v1 格式。每个场景的 `Assets/<场景相对路径摘要>.ncinstances` 保存实例映射、放置基准、原模板和每份实例独有的覆盖集。路径按相对工程根目录的正斜杠形式计算。工程整体可搬移。
- 覆盖按模板对象 UUID、组件类型和已登记的字段路径查找。首批允许单独选择材质，更新模型时连同对应材质集一起替换。实例关联留在作者文档，运行时读取普通 `.ncmascene` 对象。
- 操作仅针对当前已保存的场景。先完成其他编辑，再预览、确认写入。模板、当前场景的实例记录和扁平场景共用一份可恢复日志、一次历史提交。重审前后核对当前工程、场景、资产和文件内容。离开窗口、进入 Play 或发生外部改写时拒绝过期操作。
- 不自动同步其他场景。模板成员增删、组件结构变更和无法验证的脚本绑定单独报告。嵌套、变体、运行时生成、跨场景批量发布及 AI 写入留待后续。

## 实现入口

| 关注点 | 实现 |
| --- | --- |
| 实例映射、字段检查、三方合并 | [实例文档](../managed/Ncma.Scene/Prefabs/PrefabInstances.cs) · [映射与同步](../managed/Ncma.Scene/Prefabs/PrefabSynchronization.cs) |
| 预览、审阅及写入 | [预制体服务](../managed/Ncma.Editor.Services/EditorPrefabLibrary.cs) · [变更计划](../managed/Ncma.Editor.Services/EditorPrefabLibrary.Plan.cs) · [编辑会话](../managed/Ncma.Editor.Core/SavedProjectEdits.cs) · [文件事务](../managed/Ncma.Assets.Authoring/PrefabFiles.Transaction.cs) |
| 资产浏览和显示 | [分页与引用](../managed/Ncma.Editor.Services/EditorAssetShelf.cs) · [GPU 预览](../managed/Ncma.Editor.App/AssetPreviewRenderer.cs) · [确认窗口](../managed/Ncma.Editor.App/EditorPresenter.PrefabDialog.cs) |
| 运行与发布 | [工程依赖扫描](../managed/Ncma.Editor.Services/PluginDomainScanner.cs) · [编辑器用例](../managed/Ncma.Editor.Services.Tests/WorkspaceM11HostTests.cs) · [独立 Player](../managed/Ncma.Editor.Services.Tests/WindowsGameTests.M11.cs) |

## 验收边界

M10 已部署的版本与 M11 开发构建分开。既有 [M10 人工签收](M10_VERIFICATION.md)、M9.6 干净目标机和 M8.7 保留项独立跟踪。完成本阶段开发用例不会自动关闭旧门禁。
