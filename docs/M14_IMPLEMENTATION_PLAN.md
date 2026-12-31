# M14 · 图形后端实施计划

**2026-12-31 · M14.1～M14.6 已接入开发版。M14.7 已完成本机双配置功能对照、Release 计时与[六组各一小时的连续运行](M14_VERIFICATION.md#一小时连续运行)。** 采集开销超预算、短时降速、跨显卡兼容性及人工试玩已[登记延期](M14_VERIFICATION.md#延期处理记录)，保留原判据和未签收状态。

同一份 Windows x64 游戏内容可以分别用 **DX11、Vulkan、桌面 OpenGL** 运行。开发者在发布配置中指定后端，生成可单独启动的游戏。玩家看到一致的画面和交互，启动失败时能知道选了哪个后端、哪里失败、如何恢复。

[版本路线](ROADMAP.md#m9-之后的版本路线) · [渲染架构](ARCHITECTURE.md#m14-图形后端) · [实施顺序](#实施顺序) · [验收矩阵](#m147-联合验收) · [构建与试跑](M14_WORKSPACE.md) · [实测与限制](M14_VERIFICATION.md)

## 开发者最终能做什么

1. 使用 [M12 的两份样例](M12_IMPLEMENTATION_PLAN.md#两份可玩的样例)。对每个样例保留原 DX11 配置，复制两份发布配置，分别指定 Vulkan 和 OpenGL。场景、材质、行为脚本、输入和 UI 文档保持一致。
2. 在「文件 → 构建设置」查看画面模式、目标后端、所需设备能力、着色器变体和将入包的文件。缺少能力时能定位到资源、场景或配置字段。预检不写发布目录。
3. 点击“在目标后端试跑”，启动独立 Player。回执分别显示编辑器后端、游戏请求的后端和设备实际创建的后端。修改后端后重新启动试跑，运行中的 World 和编辑器视口保持原状。
4. 导出一个只包含所选后端的游戏目录和 ZIP。移走作者工程与 SDK，解压后双击 `NcmaPlayer.exe`。若驱动不满足要求，提示更新驱动或取得另一个已验证版本。程序不自行换用 DX11、软件设备或 Null。

**首版边界**　交付独立 Player、编辑器发起的独立试跑和 Windows 导出。编辑器主界面、内嵌 Play、材质球及缩略图继续使用 DX11，明确标注预览来源。编辑器全后端切换、运行中热切换、多后端合包、移动端和小游戏均单独评估。这里的 OpenGL 指桌面版，M15 另行验证各平台。

## 实施顺序

| 阶段 | 主要交付 | 完成时可核对的结果 |
| --- | --- | --- |
| [M14.1 基准与能力](#m141-基准与能力) | 固定两条回放，整理 DX11 依赖和设备能力 | 能追踪从配置到设备的选择，旧项目默认值和拒绝路径保持原样 |
| [M14.2 公共接口与着色器](#m142-公共接口与着色器) | 把设备、窗口、资源、编译产物和诊断的后端差异隔离 | DX11 可沿新路径执行。错误的后端、布局、缓存和设备代次均能被识别 |
| [M14.3 Vulkan](#m143-vulkan) | 先跑通窗口与 2D，再接入 3D、蒙皮、光影及 HUD | 能从目标 Player 取得真实绘制、呈现、读回、恢复及 API 验证记录 |
| [M14.4 OpenGL](#m144-opengl) | 在同一框架内接入独立上下文、资源和程序 | 复用两条回放，核对上下翻转、深度、状态污染、上下文失效和回收 |
| [M14.5 试跑与发布](#m145-试跑与发布) | 串联配置、预检、SDK、运行清单和发布事务 | 每个样例导出三个独立目录。错误变体无法混装，失败保留旧包 |
| [M14.6 窗口与恢复](#m146-窗口与恢复) | 用相同操作驱动三个后端的恢复和退出 | 缩放、最小化、设备异常与关窗有确定结果。恢复不重跑玩法 |
| [M14.7 联合验收](#m147-联合验收) | 逐后端核对画面、接口、运行包、性能和人工体验 | 按六个组合逐格给出结论，保留失败、重测、未覆盖设备与限制 |

按 DX11 → Vulkan → OpenGL 的顺序实现。未排定发布日期。每个小阶段同步编写用例，只做必要的静态检查或编译。功能、图像、故障、性能和长稳集中在 M14.7 执行。上表是交付判据，只有取得相应证据后才对外列为支持。

## M14.1 基准与能力

复用 [M11 的两盏路灯](M11_WORKSPACE.md)、[M12 的 F08 回放](M12_IMPLEMENTATION_PLAN.md#m126-联合验收)和 [M13 的回放与预算](M13_IMPLEMENTATION_PLAN.md#m131-回放与预算)。固定内容摘要、随机种子、初始存档、模拟步、输入、相机、字体、分辨率、DPI、画质、帧率限制与垂直同步。M12 或 M13 输入未定时，可用 [M7 图形用例](M7_IMPLEMENTATION_PLAN.md)设计接口和测试夹具，交付前换回同批样例重测。旧成绩不计入 M14。

下表保留 M13 开发完成时的设计起点。各链接指向现有实现。当前配方、工具和验证步骤见[开发版指南](M14_WORKSPACE.md)。

| M13 基线 | M14 改动 |
| --- | --- |
| [发布配置](../managed/Ncma.Export/AuthoringProject.cs)只接受 `Direct3D11`。[画面选择](../managed/Ncma.Export/RuntimeRenderPlan.cs)把两种画面提供者都绑定到 `ncma.render.dx11` | 分开解析画面模式和后端。缺省仍为 DX11，未知值在 `$.renderer` 报错 |
| [开发 Player 参数](../managed/Ncma.Player.App/PlayerOptions.cs)可解析 `vulkan`，[运行入口](../managed/Ncma.Player.App/PlayerRunner.cs)会以 `renderer_unimplemented` 拒绝。[成品启动](../managed/Ncma.Player.App/GameLaunch.cs)固定使用 DX11 | 开发入口和成品共用选择校验。成品只读经过核验的运行清单 |
| [原生注册表](../engine/source/runtime/renderer/rhi/RenderBackendRegistry.cpp)能解析 Vulkan 名称，[探测器](../engine/source/runtime/renderer/rhi/vulkan/VulkanRuntimeProbe.cpp)只查加载器。[渲染模块](../engine/source/plugins/renderer/RendererPlugin.cpp)直接持有 DX11 对象 | [构建脚本](../CMakeLists.txt)里的 `NcmaRenderer` 是实际接入点。旧 [OpenGL 代码](../engine/source/runtime/renderer/api/OpenGLRenderAPI.cpp)仅供审阅，不能据此标记可用 |
| [窗口模块](../engine/source/plugins/platform/PlatformPlugin.cpp)创建无上下文窗口，[工具界面](../engine/source/plugins/gui/GuiPlugin.cpp)借用 DX11 设备 | 建窗前确定窗口类型。编辑器与独立 Player 分进程持有设备，游戏 UI 不依赖工具界面 |
| [渲染图](../managed/Ncma.Rendering/RenderGraph.cs)和[渲染会话](../managed/Ncma.Rendering/RendererSession.cs)沿用 DX11 能力预设，[故障读取](../managed/Ncma.Rendering/RendererFailureDiagnostics.cs)限定后端编号 | 先核对设备实际能力，再编译管线。诊断保留原生错误种类和首个故障 |

### 画面模式与后端分开选择

- **画面模式**沿用开发层插件 `ncma.render.flat2d` 和 `ncma.render.scene-hud`。每份图形成品只选一个 `render.view` 提供者。纯 2D 不创建或分发无关的 3D 管线、着色器、阴影图、环境贴图和姿态内核。
- **图形后端**由 `.ncexport` 的 `renderer` 选择。由引擎提供设备实现，每个进程启动时绑定一次。插件管理器不新增三个 API 开关。保留旧插件清单对 DX11 构建单元的约束，为新版内置提供者引入明确的中立构建单元映射，旧清单选择新后端时显示迁移预览，未经确认不改文件。
- **性能计算**沿用[底层插件定义](ARCHITECTURE.md#底层插件与开发层插件)。批量蒙皮等由引擎内核执行。C# 持有 World、场景提取、调度和管线策略，C++ 持有设备对象并批量提交。帧内不查插件表，不按对象跨语言派发。联网仍按需选择 `game.network`，图形验收使用离线配置。

## M14.2 公共接口与着色器

**沿用一套渲染框架。** [场景提取](../managed/Ncma.Scene.Rendering/RenderSceneExtractor.cs)和[游戏 UI](../managed/Ncma.Ui.Rendering/SceneUiPresentation.cs)提供已提交数据。[场景会话](../managed/Ncma.Rendering.Scene/SceneRenderSession.cs)和渲染图决定绘制顺序、依赖和资源用途。C++ 按启动时选择的后端，把同一份执行计划转换为具体命令。后端不持有玩法状态，场景、材质和脚本不接触图形 API 类型。

| 边界 | 具体约定 |
| --- | --- |
| 设备与能力 | 保持 [Renderer v1](../engine/source/plugins/contracts/NcmaRenderer.h) 结构大小及 DX11 编号。通过版本化查询增加后端身份、设备、驱动、格式、采样、计算、同步、计时和验证能力。C ABI 的编号与 C++ 枚举显式映射，禁止直接强转 |
| 选择与预检 | 先核对构建支持、目标配方、全部场景所需特性和着色器，再在目标机核对真实设备。设备未创建时实际后端为空。缺少必要能力时在玩法开始前拒绝，计时等可选能力缺失单列 |
| 管线 | 纯 2D 只走有序 UI 批次、裁剪、字体、缓存与合成。3D 按配置走蒙皮、阴影、几何、环境光、HDR、色调映射、Bloom 和 HUD。官方与自定义特性使用同一套资源读写校验 |
| 图像语义 | 以 DX11 对照图固定屏幕左上原点、深度范围 0～1、正面绕序、矩阵布局、纹理方向、透明混合和线性／sRGB 转换位置。仅在原生适配或着色器生成中的一个位置完成每项转换。用非对称角标和遮挡物检出重复翻转 |
| 资源 | 句柄绑定设备代次和资源身份。完成信号和借用计数共同决定何时释放。跨代、重复释放和越界批次在提交前拒绝。窗口尺寸变化只重建受尺寸影响的资源 |
| 诊断 | 在[首个故障快照](../engine/source/plugins/contracts/NcmaRendererFault.h)基础上区分后端、失败阶段、原生错误域和错误值。正常帧不做同步读回、全设备等待或字符串日志拼接 |

### 构建时生成目标程序

保留 [DX11 的 NCS1 合同](M7_1_C4A_RUNTIME_CONTRACT.md)与[读取器](../managed/Ncma.Rendering/RuntimeShaderPackage.cs)。扩展 [Shader Cook](../managed/Ncma.Shader.Cook/Program.cs)，按后端生成有明确格式版本的离线包。先用 UI、静态网格、蒙皮计算各一个程序验证绑定，再覆盖环境、阴影和后处理。离线工具按文件摘要计入程序身份，具体版本与目录见[构建环境](M14_WORKSPACE.md#准备构建环境)。

| 目标 | 构建产物 | 加载时核对 |
| --- | --- | --- |
| DX11 | 保持 DXBC 和原有索引 | 原生反射、绑定槽和现有程序包校验保持有效 |
| Vulkan | 用 [DXC](https://docs.vulkan.org/guide/latest/hlsl.html) 将受检 HLSL 编译为目标环境的 SPIR-V | 入口、阶段、描述符、常量偏移、顶点格式、计算组大小及设备特性 |
| OpenGL | 使用 [SPIRV-Cross](https://github.com/KhronosGroup/SPIRV-Cross) 生成中间 GLSL，再用 [glslang 的 OpenGL 模式](https://github.com/KhronosGroup/glslang/blob/main/StandAlone/StandAlone.cpp) 离线生成 OpenGL SPIR-V | 校验资源位置、纹理与采样器配对、缓冲布局、程序特化及链接结果。中间源码只留在工具端 |

两个 SPIR-V 目标分别按各自环境使用 [SPIRV-Tools](https://github.com/KhronosGroup/SPIRV-Tools) 验证。即使扩展名相同也不得混用。缓存键包括后端、目标环境、程序角色、输入及包含文件摘要、特性组合、绑定布局和工具版本。变更任一项只能命中符合新身份的产物。设备专用缓存另含设备与驱动身份，失效时可用受检程序重建。

冷构建、暖构建和替换错误包均要留证。禁止把新字节码塞入旧 DXBC 字段、运行时回源编译或静默取消阴影等功能。若某个定制特性缺少目标变体，指出模块、材质和失败阶段，保留上次可用输出。

## M14.3 Vulkan

当前配方以 Windows x64、Vulkan 1.2 和窗口呈现能力为起点，按实际特性逐项准入。版本号不能替代设备检查。

1. **设备与窗口。** 在原生模块内核对加载器、实例扩展、窗口表面、物理设备、图形与呈现队列、表面格式和交换链。沿用 GLFW 无上下文窗口，记录所选设备与实际 API 版本。[GLFW Vulkan 指南](https://www.glfw.org/docs/latest/vulkan_guide.html)
2. **第一幅可验证画面。** 画出 2D 控制台的非对称角标、文字、相互覆盖的半透明面板和裁剪区域。提交帧、实际呈现并读回指定区域。窗口创建、清屏或绘制单个三角形仅用于定位问题。
3. **接入 3D。** 从两盏路灯的静态网格、深度和不同材质开始，加入骨骼姿态、GPU 蒙皮、阴影、环境光、色调映射、Bloom 与 HUD。检查计算写入到顶点读取、深度写入到采样以及离屏目标到呈现的同步。
4. **同步与诊断。** 分开管理在途帧和交换链图像。呈现等待信号量按交换链图像安排复用，不能只凭提交栅栏就复用。验证构建开启 `VK_LAYER_KHRONOS_validation` 和同步检查，记录启用结果与消息。[交换链同步](https://docs.vulkan.org/guide/latest/swapchain_semaphore_reuse.html) · [验证层](https://docs.vulkan.org/guide/latest/validation_overview.html)

## M14.4 OpenGL

当前配方要求 Windows x64、桌面 OpenGL 4.6 Core 和 SPIR-V 程序装入能力。实际验证的显卡和驱动见[验证记录](M14_VERIFICATION.md)。较旧设备若需要独立配方，应另行评估兼容性、工具链和测试成本。

1. **建窗和线程。** 在[平台 ABI](../engine/source/plugins/contracts/NcmaPlatform.h)增加可选的上下文创建请求，为 OpenGL 创建匹配的窗口。在所属线程绑定上下文后加载函数并核对版本、扩展和调试能力。DX11 与 Vulkan 保留无上下文路径。[GLFW 上下文指南](https://www.glfw.org/docs/latest/context_guide.html)
2. **程序与资源。** 按 [OpenGL 4.6 Core 规范](https://registry.khronos.org/OpenGL/specs/gl/glspec46.core.pdf)装入目标程序并特化、链接。检查顶点数组、缓冲、纹理、采样器、帧缓冲完整性和读写屏障。切换 Pass 时显式设置视口、裁剪、深度、剔除、混合和颜色写入状态。
3. **复跑相同内容。** 重放 2D 与 3D。重点核对纹理和读回方向、文字基线、深度遮挡、法线、阴影边缘与 HUD 透明度。再连续执行 3D、HUD、下一帧 3D，检查前一批绘制状态是否残留。
4. **异常与释放。** 验证构建开启调试上下文和[调试输出](https://raw.githubusercontent.com/KhronosGroup/OpenGL-Registry/main/extensions/KHR/KHR_debug.txt)。记录上下文实际采用的[重置通知策略](https://www.glfw.org/docs/latest/window_guide.html)和[重置状态](https://raw.githubusercontent.com/KhronosGroup/OpenGL-Registry/main/extensions/KHR/KHR_robustness.txt)。不具备重置通知能力时明确列为未覆盖。健康退出时在正确上下文内释放对象，再解绑并销毁窗口。

## M14.5 试跑与发布

**每份配置固定一个后端。** 旧配置省略 `renderer` 时仍取 `Direct3D11`。新配置可用 `Vulkan` 和 `OpenGL`。缺少目标 SDK 时不允许发布。只改变图形目标时保留 ProjectId、入口、内容和已有存档隔离规则。比较用例从相同进度副本启动，各写入独立测试目录。

| 环节 | 实施入口与行为 |
| --- | --- |
| 作者选择 | [构建设置](../managed/Ncma.Editor.App/EditorPresenter.GameExport.cs)与[工作区](../managed/Ncma.Editor.Services/GameExportWorkspace.cs)显示后端、能力缺口、重启要求和上次试跑的实际结果。草稿变化后旧试跑标记为历史结果 |
| 形成计划 | [ExportPlan](../managed/Ncma.ProjectModel/ExportPlan.cs)保留 M13 实际使用的 `ncma.windows.dx11.v2`，为新后端分配独立版本化配方。让目标后端、构建单元、SDK、工具和变体摘要参与计划身份，修改后重新预检和审阅 |
| 构建 SDK | [资源选择](../managed/Ncma.Editor.Services/GameRenderInputs.cs)遍历全部打包场景和动态依赖。[原生导入核对](../managed/Ncma.Editor.Services/GameNativeImports.cs)按配方检查依赖与许可，分别记录随包库、系统库和驱动提供的能力。未选后端不能成为必需依赖 |
| 生成游戏 | [运行清单](../managed/Ncma.Application.Runtime/GameContent.cs)按版本携带后端、画面提供者、所需能力和程序包身份，保留旧格式的严格读取及字节校验。新格式缺后端或与索引、原生模块、实际设备不符时拒绝启动 |
| 启动与发布 | [呈现入口](../managed/Ncma.Player.App/PlayerPresentation.cs)在创建窗口前确定后端，核对[运行报告](../managed/Ncma.Player.App/PlayerReport.cs)。沿用 [Windows 发布流程](M9_WINDOWS.md)的暂存、校验、切换、启动复验和恢复。成品无参数启动，不接受命令行改写后端 |

**原生库边界**　三个配方在各自隔离目录产出同名 `NcmaRenderer.dll`，通过构建身份、文件摘要和设备查询核实后端。检查从 [CMake](../CMakeLists.txt) 到 [SDK](../managed/Ncma.Editor.Services/GameSdkCommand.cs) 的链接和复制清单。Vulkan 或 OpenGL 游戏不能因未用的 DX11 工具代码而依赖 ImGui 或 DX11 渲染实现。系统或驱动间接加载的库单列来源。仅凭 DLL 名称不能判断实际绘制后端。

**失败示例**　选择 Vulkan 导出，目标机只有加载器且无设备可向该窗口呈现。启动报告应显示“请求 Vulkan，未创建设备，无法取得可呈现队列”，给出检查驱动和选择已验证版本的办法。此时游戏逻辑未开始，原存档不变。若失败发生在首帧呈现，则应保留已创建设备的身份和失败帧，不能把它写成探测失败。

## M14.6 窗口与恢复

沿用[窗口状态](../managed/Ncma.Rendering/RendererWindowSurface.cs)、[帧寿命](../managed/Ncma.Rendering/RendererFrameLifetime.cs)与 [Player 图形恢复](../managed/Ncma.Player.App/PlayerGraphicsRecovery.cs)的确认流程。分别处理可重建的显示资源和已经失效的设备。

| 事件 | 处理与复核 |
| --- | --- |
| 调整尺寸、跨 DPI、窗口与无边框启动 | 用帧缓冲像素重算目标、视口、裁剪和点击坐标。连续缩放后核对四角标记及按钮热区。尺寸不变不重复创建资源 |
| 最小化或零尺寸 | 挂起呈现并等待事件，仍可响应关窗。不创建零尺寸目标，不忙等，不把暂停时间混入有效渲染帧 |
| Vulkan 交换链失效 | [取得图像](https://docs.vulkan.org/refpages/latest/refpages/source/vkAcquireNextImageKHR.html)或[呈现](https://docs.vulkan.org/refpages/latest/refpages/source/vkQueuePresentKHR.html)返回过期时停止使用旧交换链，按有效尺寸重建。次优状态安排受控更新。设备丢失转入设备故障处理 |
| DX11 设备移除、Vulkan 设备丢失、OpenGL 上下文重置 | 停止提交，保存首个原生错误和最后提交帧。隔离旧代资源，不能完成的在途帧显式记为放弃。由宿主确认后重建同一后端并重传受检资源。重建失败提供退出和诊断，不循环重试 |
| 恢复恰逢命中、存档或切关 | 只恢复最近已提交的场景和呈现状态。不得重复推进模拟步、扣血、播音或写检查点。未提交的切关按 M12 规则取消，旧代句柄拒绝使用 |
| 关窗或取消恢复 | 终止新提交，回收借用、缓存、设备和窗口，记录释放顺序与结果。故障代放弃的帧与正常完成的帧分列，超时保留诊断 |

## M14.7 联合验收

下表记录本机自动功能验证进度，R08 成本与人工体验分开记录在[实测与限制](M14_VERIFICATION.md)。复测时先冻结同批源码、工具、SDK、配置和样例。分别记录 Debug、Release 开发验证，分发使用 Release 成品。先取 DX11 对照，再逐一验证 Vulkan 和 OpenGL。每个格子对应一份可独立运行的产物，目录和 ZIP 来自同一份内容。每个新后端先验证 2D，再验证 3D。两条路径都通过后才能宣布该后端支持两种画面模式。

| 回放 | DX11 对照 | Vulkan | OpenGL | 核对时刻 |
| --- | --- | --- | --- | --- |
| 灯塔控制台 · `Flat2D` | D2 自动通过 | V2 自动通过 | G2 自动通过 | 中文输入确认、第一盏信号点亮、裁剪与叠层、失败重试、返回标题 |
| 路灯守卫 · `Scene3DWithHud` | D3 自动通过 | V3 自动通过 | G3 自动通过 | 琥珀色灯下存档、薄荷绿灯前转身、角色命中、HUD 更新、关窗续玩 |

### 六份成品共用的验收表

| 编号 | 操作 | 通过条件 |
| --- | --- | --- |
| R01 选择 | 旧配置、显式配置、缺加载器、设备能力不足、错误提供者、禁用的构建变体 | 默认值不变。成功时请求后端、配方和实际设备一致。失败指向具体阶段，无静默回退 |
| R02 绘制 | 回放两份样例，固定模拟步取图。另补 M7 的环境光、阴影档位、蒙皮及 Bloom 专项 | 正常呈现且指定区域非空，画面差异满足预设规则，交互事件和检查点一致。纯 2D 路径无 3D 初始化 |
| R03 API | 分别启用 [DX11 调试层](https://learn.microsoft.com/en-us/windows/win32/direct3d11/using-the-debug-layer-to-test-apps)、Vulkan 验证层及同步检查、OpenGL 调试输出 | 确认检测实际生效。正常路径 API 错误与未处理警告均为零。用独立负例验证诊断，缺验证环境标记未验 |
| R04 窗口 | 改变宽高比、最小化、恢复、跨 DPI、失焦、重新聚焦和关窗 | 无黑屏、拉伸或输入错位。恢复后首个有效画面与最新状态对应，最小化期间可退出 |
| R05 故障 | 分别在创建、提交、呈现、读回、恢复和退出时注入失败。另记真实设备事件 | 错误域、设备代次与操作可追溯。恢复或退出结果可复现，无重复玩法副作用。注入和实机证据分列 |
| R06 寿命 | 循环切关、调整尺寸、重建和关闭，故意保留借用、重用旧句柄 | 拒绝过期访问，健康退出后引擎持有对象和未归还借用均为零。资源规模稳定，无逐轮增长 |
| R07 包与版本 | 交叉替换程序包、删除变体、改动清单、取消发布，再搬移正确目录并解压启动 | 错包被拒，旧包可用。核对选项、注册、编译、文件和实际加载。无未选的引擎后端、工具源码或开发依赖 |
| R08 成本与试玩 | 在相同硬件上运行固定输入，分别测量正常模式和开启验证的模式。人工完成两条路线 | 按 M13 预算报告耗时、分配、上传、驻留和包体差异。附人工画面及操作记录，列出尚未覆盖的显卡、驱动和时长 |

### 怎样判定画面和性能

- **先对齐状态，再比较图像。** 用场景 ID、模拟步、相机和已提交事件定位截图。标题与暂停界面按菜单事件序号定位，退出续玩按检查点摘要衔接。输入顺序、命中次数、材质身份、点击目标和 HUD 数值必须一致。画面先统一读回方向和色彩空间，原始读回结果另存。
- **分区检查。** 纯色内区比较通道差值，边缘看覆盖位置，文字看基线和裁剪，光影区看亮度、阴影边界及遮挡。先从 DX11 重复采样和设计要求确定每区容差、允许超限像素比例和关键锚点。比较前锁定规则，保留原图、差分图、掩码和超限位置。全图平均值不能抵消丢字、反色或缺失对象。
- **成本按相同范围统计。** 沿用 [M13 对照方法](M13_IMPLEMENTATION_PLAN.md#如何判断优化有效)，A 固定为 DX11，B 分别取 Vulkan 或 OpenGL，在独立进程按 A、B、B、A 顺序运行。测量使用 Release，关闭截图和验证层，另测采集开销。区分启动、预热、稳态与恢复，逐轮给出样本量、CPU 帧耗时中位数和 P95／P99、GPU 有效采样范围、慢帧、分配、上传和驻留峰值。无效 GPU 样本不得按零毫秒计入。若沿用 [M7 计时范围](M7_IMPLEMENTATION_PLAN.md)，单列蒙皮和离屏 UI，不能把主提交区间当整帧。
- **压力用例。** 每个组合先重复 20 轮窗口变化和切关，再在目标机跑 1 小时，记录有效呈现时间、模拟步、资源峰值与退出余额。[验收脚本](../scripts/Test-M14Windows.ps1)按组合执行。隐藏窗口的真实呈现、成品前台运行和人工试玩分别记录。无窗口固定步、虚拟机启动、故障注入和短烟测分别记录，不能替代对应实机验收。

每次记录构建与内容摘要、配置、请求和实际后端、显卡与驱动、API 版本、验证开关、帧与模拟步、原生错误、截图和耗时、资源余额、退出码及人工结论。某一格缺证据就保留该项，不扩大支持范围。

### 交给 M15 的内容

参阅[平台交接清单](M14_VERIFICATION.md#交给-m15)。向 [M15 新平台交付](M15_IMPLEMENTATION_PLAN.md#实施顺序)提供设备能力表、两条输入回放、关键画面与容差、程序变体清单和故障样本。把 Vulkan 的绘制与资源管理同 Windows 建窗、表面创建和驱动装载分开。若首发选 Android，需重新核对 ARM64 原生库、目标着色器、窗口表面销毁与恢复。微信小游戏、iOS 各自验证宿主和图形接口。桌面结果只用于对照。

## 第一批任务

以下是起步任务，已纳入[开发版构建](M14_WORKSPACE.md)与[联合检查](M14_VERIFICATION.md)。

1. 在[配置拒绝用例](../managed/Ncma.Application.Tests/ExportManifestTests.cs)和 [Player 拒绝用例](../managed/Ncma.Player.Tests/Program.cs)旁补齐旧配置、未知后端、未编入目标和请求与设备不一致的用例。保留原有 Vulkan 未实现时退出码 7、零模块、零 Tick 的检查，放到明确缺少该后端的构建中。
2. 从[渲染模块构建](../CMakeLists.txt)、[原生入口](../engine/source/plugins/renderer/RendererPlugin.cpp)、[托管会话](../managed/Ncma.Rendering/RendererSession.cs)和成品启动四处列出 DX11 绑定点。先让 DX11 通过新增的设备身份与能力查询，不改旧包字节格式。
3. 在[窗口测试](../managed/Ncma.Rendering.Tests/WindowSurfaceTests.cs)、[图像判断](../managed/Ncma.Rendering.Tests/EnvironmentImageOracle.cs)和[恢复用例](../managed/Ncma.Rendering.Tests/PlayerGraphicsRecoveryTests.cs)中抽出共用输入与断言。首个 Vulkan 用例从 2D 控制台开始，必须能识别误用 DX11、上下翻转、透明层顺序错误和窗口还原后空白。
