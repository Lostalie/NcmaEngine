# M8.7：当前CodeGen合同、执行范围与隔离历史（2026-11-24）

## 当前进度：原生动画/FBX 通过，CodeGen 既有结果不变（2026-11-26）

原 `NcmaAnimationTests` 与 `NcmaFbxImportTests` 已完成 **Debug、Release 各 2/2**，共 4 次入口执行。覆盖动画采样、根运动、事件/过渡/历史/ABI，以及真实 ASCII/二进制 FBX、参考蒙皮、稳定身份和非法输入拒绝；原命令、断言与 CTest 超时属性均未改变。

原生产物仍来自 `10AC17A5...` 历史捕获；已与当前 `79F65F9A...` 捕获核对，8 项差异全是托管测试文件，相关原生源码未变。本轮没有重编原生、重新标记旧产物或替换正式 EXE。首次验证脚本因 EXE 路径斜杠表示不同在启动前拒绝（0 测试），证据保留；第二轮只修路径表示，两配置均通过完整日志与输出复核。

累计按各自来源记录 **159/197/config＝142 原入口＋17 补充入口**，不是全部在当前源码上重跑。剩余 **1 个非延期入口：EditorServices GPU 预览**；37 个延期入口仍不计通过。GPU 图像正确性测试 v2 仍待确认、未实施，不靠重复运行或放宽断言消除历史失败。

下一步需确认 GPU 测试 v2 的受限同步方案，再实施并验证；独立 Figma UI 实现、人工/E5-D/长稳与 M8.7/M8 整体验收仍待完成。本轮正式 151 文件、journal、固定输入与受检历史证据不变，无部署、提交推送、模型/密钥或安全配置操作。

本轮新增的是两个原生入口，不混计为 CodeGen 内部用例。最终报告 SHA `5373554B9C76EBE91F5531FE2D0C46CADB826B5DC1413772D4B04972F42787CF`，完整来源与历史失败见[验收计划](M8_7_IMPLEMENTATION_PLAN.md)。

## 前一批归因：资产导入通过，CodeGen 既有结果不变（2026-11-26）

原 `NcmaAssetImportTests` 完整入口已通过：**Debug 26/26（16.2271 秒），Release 26/26（12.4305 秒）**。保留原 120 秒上限、26 个用例及所有断言；两配置各执行一次，没有筛选或重试直到通过。

覆盖真实 FBX 导入 worker、ASCII/二进制与静态模型、重导入身份/拓扑确认、派生资源发布及冷重启、Play/Undo/Redo 版本隔离，以及崩溃、超时、内存限制、撤权、取消和损坏结果拒绝。成功不代表任意用户 FBX、长稳、零分配、目标机性能或实际编辑器界面验收。

测试依赖图从 `79F65F9A...` 捕获副本显式离线构建，两配置均 **0 警告/0 错误**。原生插件和打包工具沿用 `10AC17A5...` 历史产物，并核对生产源码一致；没有将旧包重贴为新构建，也未运行或部署正式 EXE。

三次测试前的验证脚本失败均为 **0 次执行**，保留不改判；真正执行后，旧汇总器缺少路径比较函数，两个原入口已经成功退出。新补充报告仅重解析既有完整日志/JUnit，核对全部 26 项顺序与输出，**新增测试执行为 0**。

累计按各自来源记录 **157/197/config＝140 原入口＋17 补充入口**，不是全部在当前源码上重跑。剩余 **3 个非延期入口**：原生 Animation、FbxImport 和 EditorServices GPU 预览；37 个延期入口不计通过。GPU 图像测试 v2 仍待确认、未实施。

下一步核对并运行两个原生动画/FBX 入口。独立 Figma UI 实现、人工/E5-D/长稳及 M8.7/M8 整体验收仍未完成。正式 151 文件、部署 journal、固定输入与受检历史证据未变；无提交推送、模型/密钥或安全配置操作。

CodeGen三个原入口的既有结论与证据不变；本轮新增的是资产导入入口，不能混计为CodeGen内部用例。完整归因见[验收计划](M8_7_IMPLEMENTATION_PLAN.md)，资产导入补充报告SHA为 `31271F0389B312507BF44CB9476F1D14CD4656FAEA500DE96D844FE4A89D1C54`。

## 前一批归因：CodeGen 三个原入口均已有双配置结果（2026-11-26）

原 `NcmaCodeGenTests.BuildContracts` 和 `PublishContracts` 已完成 **Debug、Release 各 2/2**。每配置实际执行构建序列 17 条命令（含 4 次预期拒绝）及 Editor/Player 两次发布，合计 38 条原始命令；原断言、3600 秒入口上限及 180 秒子命令上限均未修改。

构建验证覆盖无操作构建、增量/干净构建一致性、声明和引用移除/恢复、冲突失败保护，以及运行/发布目录拒绝编译器依赖泄漏。发布产物分别为 Editor 65 文件、Player 51 文件，逐项审计；**未启动这些 EXE，也未替换正式安装**。当前只验证本机 SDK 9.0.315，不代表 SDK 8 或 VS 宿主矩阵通过。

使用同一 `79F65F9A...` 捕获的完整源码副本与已验证测试运行时，四个独立目录分别使用显式本地还原源及私有缓存。首次准备脚本的条件字符串数组构造错误在测试前被拒绝（0 次执行）；失败证据保留，第二轮仅修验证助手，未修改产品/测试源码。

累计按各自来源记录 **156/197/config＝139 原入口＋17 补充入口**，不冒充全部在当前源码上重跑。剩余 **4 个非延期入口**：EditorServices GPU 预览、AssetImport、Animation、FbxImport；37 个延期入口不计通过。GPU 图像测试 v2 仍待确认，尚未添加等待。

下一步审核并执行剩余资产导入/动画入口。独立 Figma UI 实现、人工验收、E5-D、长稳和 M8.7/M8 整体验收仍未完成。本轮正式 151 文件、部署 journal、固定输入及历史证据不变，无部署、Git、模型或密钥操作。

默认26用例、BuildContracts17条命令、PublishContracts两次实际发布分别计账，均已有双配置原入口结果。构建/发布本轮最终报告 `898C89FE4D10BB2511502FE13DDAD0896CD6D69BC355105B6FABA7BBC67DBD60`；首次准备失败0测试 `CFF4651F...` 保留。24个报告负控制不算引擎入口；本机SDK9实测不代表SDK8/VS矩阵。详见[验收计划](M8_7_IMPLEMENTATION_PLAN.md)。

## 前一批归因：默认入口通过时，构建/发布尚未执行（2026-11-26）

原 `NcmaCodeGenTests` 无参数入口已完成：**Debug 26/26（10.4317 秒），Release 26/26（8.37866 秒）**，保留原 60 秒超时，无用例筛选、跳过或断言修改。五个源码分组的 26 个 case 名称/顺序及完整日志逐项核对。

覆盖组件生成与失效、数值 Export、跨程序集身份/聚合、生产组件字段元数据差分及原 19 类型组合注册。日志还核对 5 个畸形身份样本、14 个模块清单样本、10 对拒绝差分；这些内部样本不另算登记入口。两边各 7 个报告负控制也不算引擎测试。

从当前 `79F65F9A...` 捕获副本离线构建 CodeGen 测试完整依赖图，双配置均 0 警告/0 错误；不是全解决方案或原生重编译。首次准备因验证脚本无序属性的 JSON 顺序比较失败，实际 0 次测试；保留原记录，在新目录仅改为有序属性后复用已核验构建。

累计按各自来源保留 **154/197/config＝137 原入口＋17 补充入口**，不是所有 154 项都在新 `79F6` 源码上重跑。剩余 **6 个非延期入口**：EditorServices 预览问题、CodeGen BuildContracts/PublishContracts、AssetImport、Animation、FbxImport；37 个延期入口不计通过。GPU 图像正确性测试 v2 仍待用户确认，未添加等待或改写历史失败。

下一步先审核原 BuildContracts/PublishContracts 的离线还原、动态夹具、子编译进程和发布产物闭包，再执行原入口；本次默认入口不能替代它们。正式 EXE、部署日志、固定输入和历史证据未变；无提交推送、模型或密钥访问。独立 Figma UI、人工/E5-D/长稳和整阶段验收仍未完成。

默认入口完整报告 `codegen-default-second/final.json` SHA `40F85D1370E9DC31EF50B352C4F398EBD9ABFAD19E6C296433C2464F041676C3`，首次准备失败 `D179892B...` 仍保留、0执行；不是因引擎断言失败重试。当前的26项生成器语义测试与两个实际构建/发布合同入口分别记账，不能替代尚未运行的命令序列、发布模式或SDK/宿主矩阵。详细来源与原限制见[验收计划](M8_7_IMPLEMENTATION_PLAN.md)。

## 前一批归因：预览背压复现，尚未新增验收（2026-11-26）

已完成失败分支诊断，但**尚未修复或接受完整 Editor 入口**。只在四处原断言失败后采集状态，原判断条件、帧数、超时及生产代码均未改变。

诊断版原完整入口 Debug/Release 本次各 461/461 通过（125.86/122.43 秒），随后预先固定的 10 轮 × 4 原用例 × 2 配置复现共 80 次：Debug 36 通过/4 失败，Release 28 通过/12 失败。不能用前一次偶然全绿覆盖后续失败。

16 个失败现场全部显示：动画快照有效、相机和几何存在，`SkinBackpressureFrames=1`、`GpuSubmitted=false`，渲染帧未故障、API 验证错误/警告为 0。实际命中三槽蒙皮上传的非阻塞 Busy 路径；不是本轮证据中的动画推进失败。隐藏窗口未刷新/驱动排队原因尚未单独证明，不能宣称已发现生产渲染缺陷。

建议四项图像正确性测试 v2 在每帧提交前使用既有、有 2 秒上限的 `WaitIdle`，保留原 16/16/4/8 帧、图像、动画与资源释放断言，原完整入口 180 秒不变；生产非阻塞路径和独立背压测试不改，不重试直到通过。**该测试同步策略已询问用户，尚未批准/实施。**

新增验收覆盖为 0，既有 153/197/config 不重新宣称为本次源码全量验证；7 个非延期入口仍未全部接受，37 个延期入口不计通过。独立 Figma UI、人工/E5-D/长稳及 M8.7/M8 整体验收仍未完成。正式 EXE、部署日志、固定输入及旧失败证据未变；未部署、提交推送或访问模型/密钥。

新测试源码79F6只加入失败观察，不能将旧153入口声称为新源码全量执行。本次完整入口报告F2FC6F9F与80次诊断报告B9B91E53分别保留；2次完整入口执行与80次诊断动作不得累加为82个覆盖入口。诊断中重复原Action不新增注册项；CodeGen/BuildContracts/PublishContracts仍未执行，不受本轮通过/失败替代。详细状态与证据见[当前验收记录](M8_7_IMPLEMENTATION_PLAN.md)。

## 历史归因：首次完整Editor入口失败，累计153/197（2026-11-26）

原 `NcmaEditorServiceTests` 完整入口已执行双配置，**未通过**。Debug 460/461，Release 457/461，耗时分别 126.050/127.984 秒；两边均跑完全部 461 个独立 case，保留原 180 秒超时，无筛选、跳过或断言修改。

失败集中在独立动画 GPU 预览：AI 速度绑定预览两配置均失败；Release 另有动画图画布、分层蒙皮、Montage/Notify 预览失败。当前只确认预览提交断言失败，尚未证实是 GPU 背压、场景提取还是其他原因，不把推测写成结论。

累计通过覆盖仍为 **153/197/config**（136 原入口＋17 补充）；剩余 7 个非延期入口中，1 个本次已测失败、6 个尚待执行。24 个 PowerShell 5.1＋13 个完整 apphost 仍延期，未计通过。独立 Figma 参考 UI 制作界面、人工/E5-D/长稳及 M8.7/M8 整体验收仍未完成。

下一步先给这 4 处预览断言补齐不改变行为的诊断，区分图快照、相机/几何、蒙皮上传背压与实际提交结果，再修复已证实问题并重跑完整双配置。不得靠放宽断言、增加超时、忽略 GPU Busy 或重复运行直到偶然通过来结案。

权威补充报告 `editor-full-second/completion-addendum/final.json` SHA `C355152AB475F1F42E237DAA655C25021B6640C1EF3C570BADDB04FA29AE01E8`，两次原入口真实执行，Debug未重跑。原旧runner计数0不准确，按原CTest/JUnit/完整日志纠正为Debug1＋Release1；保留原失败，不覆盖。该失败不属于PS5.1/apphost延期类别，不扩大环境归因。CodeGen/BuildContracts/PublishContracts尚未执行，本批不能替代其验收。

## 前一批归因：3个构建门禁已验证，累计153/197（2026-11-26）

3个原始构建门禁已在隔离目录完成双配置验证：**Debug 3/3、Release 3/3通过**，第三轮共6次执行，原断言和超时保持不变。覆盖C/C++头文件依赖跟踪、GUI双着色器和16组封闭着色器的确定性生成及失败保护。

累计 **153/197个登记入口/config**（136个原入口＋17个补充入口），剩余 **7个非延期入口＋37个延期入口**（24个PowerShell 5.1＋13个完整apphost）；延期不计通过，M8.7/M8尚未整体验收。

第一轮按用户要求暂停，未执行测试。第二轮Debug/Release各2/3通过：隔离验证脚本把原CMake路径改成混合斜杠，使依赖测试比较同一个头文件路径时失败；当时尚未执行后续no-op/头文件变更检查。第三轮只把隔离入口路径恢复为原来的正斜杠格式，重新执行全部3项；未修改引擎源码、原测试源码、断言或超时。前两轮目录和失败原始记录完整保留，不改判，也不重复计入覆盖数。

当前成功报告：`out/verification/m8-7/build-guards-third/final.json`，SHA256 `1CC067596B1738EA444C0048F32088C36C8AF7A4EE5CC5C52CA2C4645F6EC100`。第二轮原失败final `3C769A1D92D79E48C2C8369B6206782565341E855CB38EAD79EF10F6A89D7132`不改判；第三轮新增6次实际执行，但只新增3个不同登记入口/config。完整日志6正向/18负控制不是额外引擎用例。

无引擎整图/全解决方案重编译；确实执行了原测试的C/C++探针和坏HLSL编译器夹具构建，后者依原脚本在两配置下均使用Release。正式151文件、部署日志、固定输入和历史证据未变，无部署、Git或模型/密钥访问。

下一步审核并执行原 `NcmaEditorServiceTests` 汇总入口（180秒），先核对实际Editor、原生动画参考、MCP子进程、资源与可写夹具闭包；随后继续CodeGen及Build/Publish合同、资产/动画/FBX入口。独立Figma参考UI操作界面的实现与人工验收、E5-D目标机性能、长稳验收仍单独保留。 **CodeGen原入口及Build/Publish合同仍未验收**；本批CMake/着色器构建测试不能替代它们，下一入口亦尚未完成完整就绪审核。

## 前一批归因：图形/呈现6入口，累计150/197（2026-11-25）

图形与呈现 6 个原入口已完成双配置验证：**Debug 6/6、Release 6/6 通过**，共12次实际执行。覆盖真实DX11、图形DLL卸载/重载、GUI呈现与像素窗口，以及原有 `dotnet` 候选DX11/CPU烟测；候选均8帧后正常释放资源，未替代独立apphost验收。

累计 **150/197 个登记入口/config**（133个原入口＋17个补充入口）；剩余 **10个非延期入口**、**37个延期入口**（24个PowerShell 5.1＋13个完整apphost）。延期不计通过，M8.7/M8尚未整体验收。

首轮准备因错误的“每目标1个编译单元”假设失败，0测试；第二轮修正为渲染目标11个、其余各1个，原始CTest双配置6/6通过，但JUnit默认1024字节截断呈现输出导致汇总失败。首轮与第二轮失败记录全部保持不变。第三份独立报告仅复核同次执行的完整 `LastTest.log`：逐项核对原命令、目录、JUnit终止状态和全部原标记，新增12个正向日志检查及48个汇总器负例；**没有重跑测试、扩大输出/超时限制、修改断言或把12次计成24次**。

当前报告：`out/verification/m8-7/native-graphics-report-third/final.json`，SHA256 `BBA62B72E9138015F27A0709F0F93993B75A8C8E2E31C49DF3C91999CED8A7A0`；原12次执行位于 `native-graphics-second`，原失败汇总2D945E39不变。完整命令/目录、终止状态、全标记、输入/输出哈希和历史核验通过，报告阶段不产生新的引擎测试。

下一步核对并执行3个构建门禁：`NcmaDependencyTrackingTests`、`NcmaGuiShaderBuildTests`、`NcmaClosedShaderBuildTests`；之后继续EditorServices汇总、CodeGen及其Build/Publish合同、资产/动画/FBX入口。独立Figma参考UI界面的实现与人工验收、E5-D目标机性能、长稳验收仍单独保留。

CodeGen及独立Build/Publish合同仍未验收，不因原生/呈现通过自动关闭。无新构建或正式安装替换，模型/用户密钥未访问。

## 前一批归因：原生基础/ABI8，累计144/197（2026-11-25）

原生基础与 C ABI 8 个原入口已完成双配置验证：**Debug 8/8、Release 8/8 通过**，共16次执行。Pose、ASCII/Binary FBX 导入、真实 Box2D/Jolt 物理与角色、插件 ABI、C 布局和基础架构检查均通过；保留各入口原超时设置及 Release 断言。

累计 **144/197 个登记入口/config**（127个原入口＋17个补充入口）；剩余 **16个非延期入口**、**37个延期入口**（24个PowerShell 5.1＋13个完整apphost），延期不计通过。

本次没有重新编译：旧原生捕获10AC与当前6817的物理副本共核验5,103个相同文件，差异仅3个托管动画测试文件；当前4,053个非托管输入也逐项一致。复用已通过0警告/0错误构建的原生二进制，并在新私有目录重新测试，不改写旧回执、不沿用旧测试成绩。

每配置13PE＋2FBX/15文件6目录，CTest-N8及原配置/超时逐项相同；C11静态断言6/68不是74个运行测试，原生顺序检查不膨胀为CaseHarness数量。首轮在测试前因CTest的argv[0]斜杠规范化造成比对失败，第二轮仅修正验证脚本预期值，整个首轮保留。两轮不合并计数，16次正式执行均来自second。

证据目录：`out/verification/m8-7/native-current-second`。baseline `C8839C6C6CBB1290C082A13E9550FF89CB1B4450258DC4EB8B7393C18DBA2BDE`；prepare `39524DD85C9ABE8CDACD2FB5B52BDB4B1E5CCB1BA37F75CE16D737AD0D095CA6`；final `C4681A1B4740ABE9713E86C141844B15EDEBA80197D6CB4885205C21FF45578B`，failure=null、protected=true。

下一步审核并执行原生图形/呈现6入口：`NcmaRendererNativeTests`、`NcmaGraphicsReloadTests`、`NcmaPresentationNativeTests`、`NcmaPlatformPixelWindowTests`、`NcmaCandidateGraphicsSmoke`、`NcmaCandidatePresentationSmoke`；先核对源码、工具链、图形运行环境与依赖闭包，保留原超时及断言。它们不替代已延期的完整Editor/Player apphost门禁。

CodeGenTests及独立BuildContracts/PublishContracts仍未当前验收；不会因原生输入等价证明而自动通过托管CodeGen合同。正式151文件、部署日志、固定输入与历史证据均未变，无部署或提交推送。这是功能回归，不是E5-D、0B、长稳或完整产品入口验收；Vulkan仅有加载器探测，不代表已实现渲染。M8.7/M8与独立Figma参考UI界面仍未整体验收。

## 前一批：Gameplay 全登记入口已覆盖，累计136/197（2026-11-25）

本批剩余22个Gameplay原入口，Debug/Release均 **22/22通过**（44次执行），各原30秒不变。每配置7入口内68项顺序工作负载/检查及15个独立Joint入口分别记录；100/1000/4096对象的空写、稀疏、全量、成员变更和替换均通过。CTest用例耗时合计21.616634/24.876766秒，不是帧时或目标性能。

累计 **136/197个登记入口/config** 已验证，其中含全部17个补充入口（原180入口中119个＋补充17个）；当前Gameplay登记的32个入口均已覆盖。剩余 **24个非延期入口**（22候选＋2独立CodeGen合同）仍需当前输入核验及执行，另有24个PowerShell 5.1和13个完整apphost入口按用户指示延期，不计通过。

7顺序组68计数与15独立Joint不混算，22外层汇总/config；原入口30秒/CTest-N各1/197清单绑定不变。所有完成标志、Joint两检查点、输入/输出按每次独立回执核对。测试合成样本括号错误在0引擎测试时被报告器拒绝，原Report8B8B0E3B/失败记录保留并pin；仅修正样本文本，新22正/110负控制通过，不改断言。

同捕获22048789/source6817/BBAC复用EAF7138A图，103文件/25实际PE/runtime18/41源码pin，无新构建。44次输入18/6、TEMP0/1、报告1/1、0links/helpers，历史/固定25树8索引/正式151/journal不变。baseline 915464A2AE2E4CE34371DF68E96425C53694BE3E77FF3AAF4DAD0485B8C9FCCA，prepare C990390F5256A9481975C773CC098F12663B1F723DDB7E02BA759748713269F6，final FA52ED4755286782CE9706F5C797027327ECCC1FB3B83E42DEE8D51AC6BE0C32，failure=null/protected=true；证据 `out/verification/m8-7/gameplay-remainder-first`。

功能诊断使用原 `measured=false`：仍执行原少量计时/分配采样，但不输出正式样本、无性能阈值，不代表0B、E5-D、大世界帧率或历史配对合同通过。无产品/测试源码修改、新构建/restore、原生运行、正式EXE替换、提交推送、模型/密钥访问。 `remaining-scope.json`仅按原分类计划AD5164做剩余归因，不是启动许可。下一步先核对原生基础/ABI的捕获源码差异、工具链及产物闭包，推进 `NcmaPoseKernelTests`、`NcmaImportKernelTests`、`NcmaImportContractC`、`NcmaPhysicsNativeTests`、`NcmaCharacterNativeTests`、`NcmaPluginAbiTests`、`NcmaPluginContractC`、`NcmaArchitectureTests` 双配置。仍需逐项启动条件审核，不把历史10AC通过记录直接并入当前6817；随后完成其余非延期构建/图形、EditorServices汇总、CodeGen、资产/动画/FBX入口。 独立FigmaUI/人工/长稳仍待验收，M8.7/M8未关闭，不进入M9。

## 前一批：Gameplay 运动与Harness通过（当时114入口，2026-11-25）

原 `Movement`、`Harness` 两个 Gameplay 入口，Debug/Release 均 **2/2通过**，各自原30秒不变。每配置 **41个命名用例（38运动＋3路由）**，另有 Harness 内部故障汇总自检；2外层分组、4条SUMMARY不重复计数。

原197清单绑定每次私有CTest-N/JSON各1，2合成正控制/10负控制仅校验汇总器。完整Movement38原用例及Harness3路由＋内部汇总自检到达末尾；不是原生运动或性能验收。运动写入权限、stamp/容量/有限值校验、输入信号与World原子提交、提交前/后故障、Reload新身份、失败关闭资源保留及显式Stop重试均由原用例覆盖。数值替身已改变而World未提交时，快照失效并fail-stop，不宣称数值状态已回滚；成功提交后的观察者故障不回滚已提交状态。32轮生命周期检查不是原生泄漏或长稳验收。

复用EAF7138A/22048789/source6817/BBAC，103文件/25实际PE/runtime18及31源码pin核验；本批无新构建。四次各输入18文件6目录、报告1/1；Movement TEMP0/1，Harness TEMP0/6，0links/helpers。全历史、固定25树8索引和正式151/journal不变。

baseline 1EFA14396185E21A4F7CBF4635A96AE30D34093155E1975B8635F2F5020AA31A，prepare 2BA6F0C4978AB04D683587FDAFB9D841DFBED88C976827D8D66921BD20A538EA，final 2FBE289DFE0120AEE373FA8E8054E500435707857452F3C0F1C02AF1A5E33709，failure=null/protected=true；证据 `out/verification/m8-7/gameplay-movement-first`。

累计 **114个不同入口/config（含补充）**，不是全部197。下一步原 `NcmaGameplayTests.Baseline`（30秒）：`--group Baseline`走未测量模式/8对象的11种顺序工作负载，先核对闭包与完成标志，再双配置执行；不进入E5-D目标机性能验收。 37延期/人工/E5-D/长稳保持，M8.7/M8未验收，无部署/Git/M9；独立UI未交付。

## 前一批：Gameplay 成本、增量与结构批次通过（当时112入口，2026-11-25）

原 `SimulationCosts`、`IncrementalGameplay`、`IncrementalCommit`、`StructuralBatch` 四个 Gameplay 入口，Debug/Release 均 **4/4通过**，各自原30秒不变。每配置覆盖 **41个命名用例（3＋12＋26）及22个成本顺序检查**，不合并为63个独立用例。

每配置4原入口、41内层命名、22顺序checks、4外层分组、7汇总；原197清单绑定每次私有CTest-N/JSON各1，4合成正控制/20负控制只验证汇总器。成本入口失败不推断后续检查已执行；本次均实际到达22checks末尾。复用EAF7138A/22048789/source6817/BBAC，103文件/25实际PE/runtime18及26源码pin核验，无新构建。

稳定步骤的编码/实例复用、稀疏写入、元数据隔离、pending句柄和结构批次原子性均通过。原正常GC下128次空推进的off/on分配量相等断言通过，但成功日志不输出原始分配值，不代表baseline=0、整帧0B或目标机性能验收。 不放宽GC/阈值、不新增重试，不把机制计数或托管RenderView当实际渲染性能。八次执行各输入18文件6目录、TEMP0/1、报告1/1、0links/helpers；历史与原失败保留，固定25树8索引/正式151/journal不变。

baseline 14A23E2F272DDCF0590F231D2A70D674263E3A7BA99C430C6A626391E2CB5E45，prepare 804669CC5A8BE5AEF0340BA6D49D5F176CC9B9075E2B562B73FDD5CFF7BD8C44，final 08B51C4DF0F1642E06C3E32B54C3608D10ED735C64BAA4A0D082DE5AA8531B07，failure=null/protected=true；证据 `out/verification/m8-7/gameplay-incremental-first`。

累计 **112个不同入口/config（含补充）**，不是全部197。下一步原 `NcmaGameplayTests.Movement`（30秒），完整审核权威、耦合提交、故障和资源持有用例后运行双配置；当前初读确认使用FakeNumerics，不能算作Jolt角色验收。 37延期/人工/E5-D/长稳保持，M8.7/M8未验收，无部署/Git/M9，独立UI未交付。

## 前一批 Gameplay 调度与恢复：108个不同入口（2026-11-25）

原 `NcmaGameplayTests.Schedule`（6项）和 `NcmaGameplayTests.Recovery`（2项）在 Debug、Release 均通过，各自保留原30秒限制。Debug耗时0.487276/4.80682秒，Release耗时0.308569/4.78921秒；每配置8个内层用例、2个原入口，完整汇总通过。

每入口独立私有CTest-N/JSON各1绑定原197清单，每配置8内层＋2外层、4汇总，不按10独立用例计数；2合成正控制/10负控制仅验证报告器。复用原buildEAF7138A/22048789/source6817/BBAC，核验各103产物/25实际PE/runtime18和22源码pin，无新构建/restore。

实际worker超时后，显式恢复产生新会话并暂停，资源未回收时允许步进但阻止Stop/Reload，释放worker后正常停止；提交前回滚和提交后保留结果均通过。耦合参与者为托管测试替身，不是原生插件、任意卡死回调或性能验收。 原500ms任务超时、15秒gate兜底和2秒Stop/Reload等待不改，原finally显式释放；无新GC干预/等待放宽/原断言修改。Schedule首例名含render但未断言RenderView/GPU，2workers配置中的单任务也不是吞吐验收。

四次执行各输入18文件6目录、TEMP0/1、报告1/1、0links/helpers，全部历史失败和新证据保留；固定25树8索引/正式151/journal未变。baseline 46CBEC050D415D6C3C0F7F3772518B03D5A1764CA39C5A0B94ECA0602AD73F2B，prepare 3E10DE9F9522869842D34CF952FB7AAE895B572E26DA1D5EF0DEBE859A99A0E5，final 9586A7E67A35D130B41EF3162E3A1C1EF4063B2AED9FEB51352E36AB48EB5763，failure=null/protected=true。证据 `out/verification/m8-7/gameplay-schedule-first`。

累计 **108个不同入口/config（含补充）**，不是全部197。下一步原 `NcmaGameplayTests.SimulationCosts`（30秒），继续核对成本计数/测量范围后运行双配置，不恢复E5-D目标机正式验收。正式EXE、延期37项、人工/E5-D/长稳状态不变，M8.7/M8尚未整体验收，不进入M9。 独立UI仍未实现/人工验收，本批无部署/Git。

## 前一批 Gameplay Core：106个不同入口（2026-11-25）

原 `NcmaGameplayTests.Core` 双配置各 **53/53 用例通过**（Debug 0.695352s / Release 0.515337s），保持原30秒限制。复用上批同捕获、0警告/0错误的 Gameplay.Tests 产物，完整文件与配置核验通过，本轮没有新构建。生命周期、原子命令、输入/信号回滚、固定步与作者/运行状态隔离通过；不是实际FPS、零分配或长期性能验收。

每配置53个有序内层BEGIN/PASS/END＋SUMMARY53/53/0，外层Gameplay/Core1/1/0，共2汇总，不是54独立用例；197原清单绑定私有CTest-N/JSON各1。53名合成正控制/5负控制只验证汇总器。复用build EAF7138A/22048789/source6817/BBAC，核验103产物/25实际PE/runtime18及16源码pin，无restore/编译/产品包。

原64轮生命周期128弱引用回收保留原GC.Collect/WaitFinalizers/至多10轮等待；未新增GC干预，不是原生泄漏/长期内存或0B证明。逻辑帧切分/插值不执行GPU；程序集直接依赖反射不等于任意传递依赖安全保证。私有输入18文件6目录、TEMP0/1、派生报告1/1、0links/helpers，所有输入输出及历史失败保留。

baseline C8B4ED481EF28450A8A6BDC5BE381C6BE9E2C5EDE81BE214243B7605662E1CB7，prepare FAD7597ED79F29330849E7428441D233B159BEB1251D6290629B485D554DC2FE，final 1D1404CA91942328147D180D5D0EBE339807E5729DF36302EDC0CC72C38F04B6，failure=null/protected=true；全历史/固定25树8索引/正式151/journal不变。证据 `out/verification/m8-7/gameplay-core-first`。

累计 **106 个不同入口/config（含补充入口）**，不是全部197。下一步原 `NcmaGameplayTests.Schedule`（30秒）的完整用例和依赖审核，再运行双配置。正式EXE、延期37项和人工/E5-D/长稳状态不变，M8.7/M8尚未整体验收，本轮未部署或提交推送。 Figma独立UI仍未实现/验收，不进入M9。

## 前一批 Gameplay UI：105个不同入口

原 `NcmaGameplayTests.Ui` / `--group Ui` 30秒，Debug1/1 0.480129秒、Release1/1 0.264382秒；各18有序内层 BEGIN/PASS/END + SUMMARY18/18/0，外层Gameplay/Ui1/1/0，共两条汇总，不是19个独立用例。197原清单绑定私有CTest-N/JSON各1。汇总器18名合成正控制/5负控制不计功能用例。

同22048789/source6817/BBAC捕获 Gameplay.Tests 图显式离线restore后no-restore/no-incremental，双配置0警告/0错误，22.2508118/21.7241855秒；各103产物/25实际PE/runtime18/13源码pin。启动精确注册、复制输入、固定步消费与补偿只消费一次、整批原子拒绝、七维stamp和单调sequence、128队列、UTF-16文本16384/65536、ValueChanged有限归一值、生命周期撤销和故障隔离通过。

原正常GC下64次空UiInput读取严格0B通过，无新增NoGCRegion/预热重试/阈值放宽；不是非空提交、整帧或进程零分配。纯托管合成动作，没有原生/资产/窗口/apphost/模型/MCP，不是实际GUI/IME/目标性能/Figma独立工作区验收。私有输入18文件6目录、TEMP0/1、报告1/1、0links/helpers，全部输出与原失败保留。

全历史/固定25树8索引/正式151/journal未变；baseline E05D75B5F41C9CFD8EF55E89AD07209E2D9F6732445D47277853BBE5264CDB35/build EAF7138A811B562837951FC22F156F778D1FD0FE5FB1ECCA024AF36DF5A0DDE6/final 844EA89905283FB0C6232D2E9BED13789C357852CEFDA8E7853751E9AD5A43AD，failure=null/protected=true。证据 `out/verification/m8-7/gameplay-ui-first`。

104＋1＝105不同入口/config含补充，非全197。下一步原GameplayTests.Core --group Core30秒，先审核完整生命周期/命令/结构变化/固定步/故障与依赖再双配置；尚未运行。延期37/人工/E5-D/长稳保持，M8.7/M8未验收，无部署/Git/M9。

## 前一批 UI 包准备：104个不同入口

原 NcmaEditorServiceTests.UiPackagePreparation60秒，Debug1/1 1.456秒、Release1/1 1.32388秒，各11有序BEGIN/PASS/END＋SUMMARY11/11/0；197原清单绑定私有CTest-N/JSON各1。11名合成正控制/4负控制仅验证汇总器。

复用ui-selection-second同22048789/source6817/BBAC Services.Tests双配置图（原buildCE4856D8，0警告/0错误），完整651文件/271实际PE/runtime81再核对，16源码pin相同；本批无新编译/restore/原生或产品包构建。精确审批、项目/路径/指纹、不可写移动、场景历史不变、代际/撤权/过期/取消/跨线程重入、失败stage保留+新审批恢复、postrename显式重试、32代上限与精确Action类型通过。手动时钟推进61000ms，不是实际等待或性能证明。

每配置11项目39正式NCU1+1未发布prepared+11作者UI+11空锁=62文件68目录；40payload头部/哈希/作者字节相同，prepared目标不存在，正式包7项目计数1/1/1/1/1/2/32。单个Root+Button，其余Root，无外部资源，不代表复杂UI/字体渲染或64MiB/256MiB极限。输入88/7、TEMP0/1、报告1/1，0links/helpers，全部证据保留。首例原断言未加载Renderer/Text，不代表GPU/独立EXE/0B或Figma工作区验收。

全历史/固定25树8索引/正式151/journal未变；baselineDBFF397DC6C6E6B4B68F5ABE8BB9DABD63661CEDA78FF2C455ABF9CB03579C75/finalA361B76ACDED32A121C35B2853D04B01AA37670FE2AF7451535117E50E2A0AFD failure=null/protected=true。证据 `out/verification/m8-7/ui-package-preparation-first`。

103＋1＝104不同入口/config含补充，非全197。下一步GameplayTests.Ui --group Ui30秒/18用例审核后双配置；尚未构建执行。延期37/人工/E5-D/长稳保持，M8.7/M8未验收，无部署/Git/M9。

## 前一批 UI 场景选择：103个不同入口

原 NcmaEditorServiceTests.UiSelection60秒：Debug1/1 1.01381秒、Release1/1 0.808714秒；各6有序BEGIN/PASS/END＋SUMMARY6/6/0，私有CTest-N/JSON各1绑定原197清单。6名合成正控制/4拒绝控制仅验证报告器，不计原用例。

同22048789/source6817/BBAC捕获Services.Tests图离线0警告/0错误，89.4550044/88.049471秒；651产物/271实际PE/runtime81/16源码pin。真实Presenter合成事件覆盖准备不自动发布、精确审批、stale/frozen/revoke拒绝、场景代际/唯一选择/原UndoRedo与保存引用；5项目7个最小NCU1包头/哈希/作者字节及保存generation2逐一核对。18输出文件32目录，运行输入88/7与可变输出分离，TEMP0/1、报告1/1、0links/helpers。无原生窗口/GPU、独立EXE、真实AI或性能/0B验收，不代表Figma独立UI界面实现。

首轮helper入口匹配漏空格，编译前失败8B1F0E4C保持失败/0构建0测试；新目录仅修正helper，首轮13文件3目录不变。UI设计文档42B6A810增量显式衔接，未重写Transport回执。全历史/固定25树8索引/正式151/journal不变；baseline5FD5CF99C765FEFF4328B88C0027948CA0A1617FFE27D265D8524E684922C48F、buildCE4856D8C535F77F69E3C1F8B28CAFDB34DB8C08CE9B781E408ED4738239BBB7、finalEBFBA752CF859269B3DB511BD68F113DD13281AE814C5290AE1E3D8D68D314A8，failure=null/protected=true。证据 `out/verification/m8-7/ui-selection-second`。

102＋1＝103不同入口/config含补充，非全197。下一步UiPackagePreparation60秒/11用例尚未运行；延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批完整EditorTransport：102个不同入口

原 NcmaEditorTransportTests30秒，Debug1/1 15.4851秒、Release1/1 15.2894秒；8有序BEGIN/PASS/END＋SUMMARY8/8/0，安全PASS不计第九组。197原清单与私有CTest-N/JSON各1绑定，无live/正式measure；8名合成正控制与4负控制只验证汇总器。

同22048789/source6817/BBAC捕获Transport.Tests/MCP图离线双配置0警告/0错误，20.9045628/20.251232秒；98产物/22实际PE/runtime20/helper7/27源码pin。用户SID私有管道、配对/写审批/精确UUID删除/撤销、共享历史与幂等性、四客户端64队列/超时/取消/断连/代际、871 ECS读取checks通过。两个真实dotnet MCP子进程正常退出，前一workflow仅退出断言、cost另有PID/时间/exit记录；不执行产品apphost或真实模型。

8对象/1warmup/2samples探针pipe4/history3/MCP7保留生产audit IO；6个probe audit共64请求逐行身份/原顺序及哈希校验，三份原JSON均非measured/非性能接受。通用诊断owner+harness read/write分配中位数Debug33632/83232B、Release33680/83280B，非0B或完整进程分配；生命周期8预热后32弱引用全释放、最终句柄264回基线，原GCcollect不变。不是目标机、长稳或人工配对验收。

私有运行/helper/两契约与可变输出分离；sessions3audit，probe3JSON+6audit/10目录，TEMP0/1，49owned descriptor清除，0links/0helpers，全部日志保留。全历史/固定25树8索引/正式151/journal不变；baseline2601B543C46971BC15647DEA4F24269A4CA1FCC10D2E87754EAC0CDDB0373988、build8016F2822D9481CF27A8FB512959EC47C1704F09F9E53C97F2C268FD691812AB、final16A4726DC1772E7C9ABC6F5D74F61DDCD241CAA94A78652074416F0A494D9219 failure=null/protected=true。证据 `out/verification/m8-7/editor-transport-first`。

101＋1＝102不同入口/config含补充入口，非全197。下一步原NcmaEditorServiceTests.UiSelection60秒的6用例、私有包/原历史/审批输入审核，尚未构建执行。延期37/人工/E5-D/长稳保持，M8.7/M8未验收，无部署/Git/M9。

## 前一批完整EditorCore：101个不同入口

原NcmaEditorCoreTests30秒，Debug1/1 1.47766秒、Release1/1 1.29395秒；55个有序PASS/2条汇总＝主48＋读取7，主组36＋原批量8＋元数据消费4。无BEGIN/END，不只读主组；197原清单、私有CTest-N/JSON各1保持原参数/超时，缺依赖不跳过。55名合成正控制与4种拒绝控制仅用于汇总器自检。

同22048789/source6817/BBAC直接Editor.Core.Tests捕获图双配置0警告/0错误，15.1590946/14.3321994秒（编译11.34/11.07），68产物/11实际PE/运行11，16源码pin；无原生或正式产品重建。权限范围/撤销/缓存重放、精确多UUID删除、完整候选与规范化漂移、单批单Undo、预览/冻结/历史和保存状态通过。声明Transform13字段分页无默认/场景值、默认值原授权事务/往返/UndoRedo、缺声明不可用通过；不是全CodeGen差分、真实AI审批或脚本执行验收。查询原完整oracle、计数不增加全量capture、有界响应与精确续页通过；正常GC，未测0B/性能。

输入11个测试运行文件（测试apphost不执行）＋不执行的Build标记；四随机叶目录6文件/含根5目录，TEMP0文件1目录、派生报告1/1、0links，所有夹具留存。损坏文件仍为{bad}、锁定保存目标仍为A、Dirty保存B69；FileShare.None可能在目标读取时拒绝，不宣称File.Replace阶段已测试失败。历史/固定25树8索引/正式151与journal不变，辅助0。baseline634D182666B1AA53025FCFDB54CE1898C3B7B7E718E44AA3BD7DA79EAC1DDA50、build1F91ED84EF9A2CE1EFA55E1FE292F34A32C324D589A1FFB10120B480692C0B50、final8567A301007813D595AF69560B4663257234E630AFEAD66E62D0660F89B6A0E2 failure=null/protected=true，证据 `out/verification/m8-7/editor-core-first`。

100＋1＝101不同入口/config含补充入口，非全197。下一步NcmaEditorTransportTests30秒完整本地管道/MCP stdio子进程/配对审批/helper合同闭包审核，尚未构建执行，不选live/正式性能。延期37/人工/E5-D/长稳不变，M8.7/M8未验收，无部署/Git/M9。

## 前一批完整SceneDocument：100个不同入口

原NcmaSceneDocumentTests30秒，Debug1/1 3.96033秒、Release1/1 3.81141秒；每配置94个有序PASS、3条汇总＝主70＋运行元数据11＋作者读取13，包含Prefab方法组隔离用例。不是只验证主组，也不是94个CTest入口。197原清单/私有CTest-N与JSON各1保持原参数/超时，缺依赖不跳过。94名合成日志正控制及4种拒绝控制仅验证汇总器。

同22048789/source6817/BBAC直接Scene.Tests捕获图双配置0警告/0错误，12.865445/12.1288481秒（编译9.03/8.87），每配置59产物/7实际PE/运行9，16源码pin；未重建原生或正式产品。真实原子保存/锁定失败目标字节保留、旧格式拒绝、Prefab显式清单/平面展开/边界/私有磁盘往返通过；不重试旧失败场景。编辑UUID/冻结JSON与运行ECS隔离、确定性Bake、真实prepared元数据提交/检查点/代际、4MiB精确边界和有界inspection/authoring分页通过。无全量capture回归是计数断言，不是0B/性能测量；正常GC，无AI/GPU/行为脚本执行/独立EXE验收。

9托管输入＋不执行的Build标记与可变输出分离；6场景文件/8目录、TEMP1Prefab/4目录、派生结果1/1、无links。所有新输出保留，旧失败/固定25树8索引/正式151和journal不变，辅助0。baseline1B3B99E109DF8AD14E738756A0612D6FA45C836CAB6D6DD6E6B50FB24BB72D55、build6995DA8BC2B21026007A5650C4EADB3E3889B74561B908F543BA4D7FB6E5FA28、final8869B52EBBCE410E140B238A04666FB2346B4357ABF46E4050D7EA319CBEF4B3 failure=null/protected=true；证据 `out/verification/m8-7/scene-document-first`。

99＋1＝100不同入口/config含补充入口，非全197。下一步NcmaEditorCoreTests30秒完整命令/权限/UndoRedo/元数据消费与查询审核及捕获构建，尚未执行。延期37/人工/E5-D/长稳不变，M8.7/M8未验收，无部署/Git/M9。

## 前一批完整Headless：99个不同入口

原NcmaManagedHeadlessTests30秒，第二轮Debug1/1 7.17016秒、Release1/1 6.50353秒；每配置208有序PASS和10条汇总＝主90＋后续118。没有BEGIN/END协议，不将首条90/90当完整结果。197原清单、私有CTest-N/JSON各1保持参数和原超时，仅DLL/cwd/TEMP重绑，不跳过依赖，不调用可选benchmark。

同22048789/source6817/BBAC直接Runtime.Tests捕获构建，双配置0警告/0错误，11.0718104/10.3881448秒（编译7.31/7.14），各52产物/4实际PE/运行7，30源码pin。首轮Debug原测试208/208通过7.15536秒，但汇总器误取数组Count；原final2C927781BA2A63B731A7F0CB055DFD20B6E8B3F3D2E130A0F97D0631656501C8保持失败/Release未跑。新目录改逐项count，四个拒绝控制＋只读旧日志复核通过，复用原构建全新双配置重跑；未重建原生/产品、未改原测试和断言，首轮2615文件863目录保留。

ECS代际/查询/pool/COW/结构原子性/增量校验/字段模型、Composition与调度阶段锚点/权限/完成视图/预算/稀疏双bank/真实worker超时恢复/任务指标通过。Runtime局部生成元数据用例不是全CodeGen差分入口的替代。已有Find v2受检NoGCRegion、serial/worker各3次4096查找严格0B及空0B/非零80B控制保留；其他局部0B测试保持正常GC。完整8步4096行总分配Debug89632552/89651048B、Release89655136/89648448B，不是整帧0B或E5-D验收；query冷328/3616/32416B、热0B、分页fork144B、copy输出3224/32024/131096B均按原范围报告。

每配置输入7文件6目录、TEMP0文件1目录、派生报告1文件1目录，无links/native/资产/apphost。首轮全部证据、既有历史失败、固定25树8索引和正式151/journal未变，辅助0。second baseline35FC34A6B998DF599BDEE208F948FA43B584982CCE760A46BACCD8E95250C21B、prepareA81D7E341629C5DD038ED0B43692423B19A6D0C7E2AE50D508DD0A6AC03D4847、final1511986FA750CD4F68208B95E0C238A7635C1F5A1F116809BF2F64CE1C00A1E7 failure=null/protected=true。证据 `out/verification/m8-7/managed-headless-second`；first保留，98＋1＝99不同入口/config含补充入口，非全197。

下一步NcmaSceneDocumentTests30秒全部94个登记用例/原子保存及私有输出边界审核、捕获图构建，尚未执行。延期37/人工/E5-D/长稳不变，M8.7/M8未验收，无部署/Git/M9。

## 前一批完整Interop：98个不同入口

原NcmaInteropTests30秒，Debug1/1 0.310687秒、Release1/1 0.137858秒；11BEGIN/PASS/END及SUMMARY11/11/0匹配。197原清单与私有CTest-N/JSON各1绑定，仅DLL/fixture目录/cwd重绑，无缺依赖跳过或超时放宽。完整LastTest为case证据，JUnit不完整system-out不作为全量依据。

同22048789/source6817/BBAC，新建Interop.Tests及依赖捕获图双配置0警告/0错误，9.8476376/9.0826181秒（编译6.11/5.88）；每配置52文件/4实际PE/runtime7，12源码pin。六种原生fixture Good/WrongMajor/Short/Fail/Timeout/Missing来自受保护10AC/A1E8，不声称原生重编译、全解决方案或正式产品刷新。

实际ABI布局/偏移、DLL租约/重复关闭/失效Status、owner线程、四类失败后同loader恢复、依赖拓扑与失败保留、256项释放队列/溢出拒绝/回调失败显式恢复、重复/循环/路径/版本/kind/SHA/缺文件拒绝，以及32轮每轮双独立context通过。Missing-export DLL确实存在，Missing.dll确实不存在。Timeout fixture首次Shutdown确定性返回错误、再次显式关闭成功，不是挂起线程/实际耗时超时/隔离进程测试。正常GC，无分配量/0B/渲染/人工/目标性能/任意插件沙箱验收。

输入13文件7目录＝7托管＋6fixture；TEMP0文件1目录、派生结果1文件1目录，0links。无字体/资产包/Build标记/图像/产品EXE；case-report是明确标记的日志派生物，不冒充原results.json。原生和系统依赖逐项受检，不扩大为Windows工具链完全封闭。

完整历史含Presentation首批汇总失败、固定25树8索引、正式151/journal不变，辅助0。证据 `out/verification/m8-7/interop-tests-first`；baselineE2318F916AE02510667F7288BFFFF0C2255D042A49FE848EB3C4F1C7375EB4F0、buildAEDAB5D814B7F67A91360908F31452D13776E30B14FF06CE35EEA095774A0DE8、final1407F0DC1C71A1E00D27CDE04E13D9D87C7A1172CD9FC00023C27CAA28C02A70，failure=null/protected=true。97+1=98不同入口/config含补充入口，不是全197通过。

下一步NcmaManagedHeadlessTests30秒，先审核全部Runtime/ECS/调度/元数据与既定分配测试范围及捕获构建，尚未构建执行。延期37/人工/E5-D/长稳不变，M8.7/M8未验收，无部署/Git/M9。

## 前一批完整Presentation：97个不同入口

原NcmaPresentationTests60秒，Debug1/1 0.458644秒、Release1/1 0.263176秒；11BEGIN/PASS/END及SUMMARY11/11/0匹配。197原清单与私有CTest-N/JSON各1绑定，DLL/插件/cwd重绑，无缺依赖跳过、超时放宽或apphost替代。

同22048789/source6817/BBAC，新建Presentation.Tests捕获图双配置0警告/0错误，22.8105038/22.4442535秒（编译18.89/18.90）；每配置106文件/28实际PE/runtime19、15源码pin。首批Debug实际11pass0.471737秒后汇总器testsptte拼写错误，first final7A0E159C477E217D9ED5A3098535F2F3661DE3BAD7B247BF9E31640382929A09保持失败/保护未完成/Release未运行。第二批只修汇总器，在新目录重跑双配置，复用经完整文件/配置核验的构建，首批整树保留不变；Debug重复不增加覆盖。

实际32轮Platform精密等待句柄（35次合法等待）、ABI1.0无隐式计时器、9种ABI布局、合成输入边沿/捕获/原子校验、隐藏GLFW DPI/标题/关闭、失败创建租约清理、CPU ImGui视图代次/预算/32轮窗口GUI生命周期通过。仅直接程序集引用名单检查，不扩大全进程闭包保证。Platform/Renderer/Gui DLL被选择，但没有显式RendererSession/GPU绘制，不计GPU API0/0。正常GC，无分配量/0B/等待精度/抖动/FPS/人工UI或目标性能结论；默认嵌入Latin字体，无外部字体读取/复制。

输入26文件7目录＝19托管＋7原生10AC/A1E8；TEMP0文件1目录，派生结果1文件1目录，0links。missing-font.ttf前后不存在；case-report来自完整原日志，不冒充原results.json，无图像、Editor包、FBX/Cook/Build标记/独立EXE。

完整历史含首批失败、固定25树8索引、正式151/journal不变，辅助0。证据 `out/verification/m8-7/presentation-tests-second`；baseline336B22E28CFDF2E2ACE99C7E4DDA6809A6FDEB420CB4C2159FE17B7D3ABFE2B1、buildE3F4889B9E89CCBEA82F8EC33B693A4AF66C23D8099930E6101FF98E1203F3F1、finalEB3ADE564B069217366928D75846E3207106C5497233544FC924E3F070049C77，failure=null/protected=true。96+1=97不同入口/config（含补充入口），不是全197通过。

下一步NcmaInteropTests30秒及六fixture/ABI/租约/清理/捕获构建审核，尚未构建执行。延期37/人工/E5-D/长稳不变，M8.7/M8未验收，无部署/Git/M9。

## 前一批完整UI：96个不同入口

原NcmaUiTests60秒，Debug1/1 4.82214秒、Release1/1 4.39935秒，完整37BEGIN/PASS/END和SUMMARY37/37/0匹配。四个Windows/插件条件case实际运行，未因参数缺失跳过；原197清单与私有CTest-N/JSON各1匹配，无缺依赖绕过或apphost替代。

从22048789/source6817/BBAC捕获副本新建Ui.Tests及依赖，显式离线restore、no-restore/no-incremental编译；Debug35.9508649/Release35.1097191秒（编译31.57/31.34），均0警告/0错误。每配置166文件/55实际Ncma PE/runtime31，16直接源码pin；非全解决方案、原生或产品发布重建。

37case包括严格codec/4MiB+1/数组所有权、原权限/事务/UndoRedo/草稿/外部冲突、三处journal故障恢复、布局/缓存/DPI、指针/焦点/Unicode/IME逻辑、窗口输入路由/游戏键鼠屏蔽、16轮实际纯UI渲染和16轮CPUText，以及保存HUD/脏文字画布。API0/0由Graphics/Canvas/Dirty原断言绑定；输入为合成事件，无人工IME/可见编辑器验收。msyh字体D79C55E6仅本机测试，不复制发布。

正常GC两项原0B断言：4096缓存Layout、256纯Input/Layout/Drain。两配置3075复制构造1884720B/捕获24728B满足原<4MiB/≤50224；64次脏input/Prepare/Submit/Present2560B≤4096、shape0、上传159744B；16次text/backspace179648B、16shape、上传162816B。后三项只来自原JSON日志，不等于整帧0B、物理带宽或目标机性能通过。

输入38文件7目录＝31托管＋7原生；实际选择Platform/Renderer/Text，原生10AC/A1E8未重编译，无GUI/Editor包/字体复制/FBX/Cook/Build标记。TEMP6文件23目录，10个随机项目8authoring2canvas，无reparse、最终树保留。原harness无results.json/保存图像，case-report为明确标记的派生日志报告，结果目录1文件1目录，不冒充原报告或独立整图oracle。

完整历史含旧失败、固定25树8索引、正式151/journal未变，辅助0。证据 `out/verification/m8-7/ui-tests-first`；baselineC336874D6C5A7B5DDA604590DEA85D0BB93EE3D5F3F1597737E09AF599FC59EB、build4C04003B9B47C78ACBD379547CC06E9734A27A05F3D3B3C6FA59907A9D176B3B、final97C2012F71E79430399F76635BE58531C812C4E4EAEC5F139D24B70A6A73171C，failure=null/protected=true。95+1=96不同入口/config。

下一步NcmaPresentationTests60秒case/依赖/捕获构建审核，尚未执行。延期37/人工/E5-D/长稳不变，M8.7/M8未验收，无部署/Git/M9。

## 前一批独立阴影边界：95个不同入口

原ShadowBoundaryImages120秒，Debug1/1 1.76104秒、Release1/1 1.47913秒，各81＝40图像误差＋40遮挡预期＋API0/0；四个Pass调用位置展开，私有CTest-N/JSON各1绑定原197。原容差≤2保持，无缺依赖跳过/新构建/独立产品EXE替代。

实际四档×opaque/alpha-half/alpha-empty/contact/self/slope-bias/border/outside-volume/near-clipped-caster/subpixel；40组128RGBA全部最大误差1。独立CPU矩形深度、透明/裁剪/偏置、PCF/PCSS及PBR/ACES/sRGB参考，共享投影/预设/输入；不是任意网格/透视/动画验证。22无阴影/18有阴影的occluded为CPU参考计数，不是GPU独立测值，outside-volume仍有中央阴影。

每配置272输入文件/30目录，121结果文件/2目录（80PNG＋40caseJSON＋摘要），TEMP0文件/3目录，无链接。报告工具重新解码80PNG，2,621,440字节整图比较及首个worst坐标/actual/expected全部匹配；PNG格式/哈希受检，未额外独立验CRC或实施跨配置像素相等门禁。原摘要两配置33E1BDDA70B9D33E10CBA120A99981B758989E1D88EC99B9F9F4647F70F19342仅证明摘要一致。

同22048789/source6817/BBAC Rendering587/239PE/runtime75复用，15个不同直接sourcepin；7插件/完整Editor145仍10AC/A1E8，单键路由不改原manifest/索引。仅选择Platform/Renderer，无GUI字体/FBX/根ImportKernel-AnimationKernel/Sample/Cook/apphost需求；全部插件复制不代表全部加载。

正常GC但未量分配/帧率，API0/0来自原断言/日志而非摘要API字段，外层资源仍在using后正常退出；无整个GPU归零断言。完整历史与旧失败、固定25树8索引、正式151/journal未变，辅助0。证据 `out/verification/m8-7/shadow-boundary-first`，baseline03F2FFA9725D16B164AC503DFA28A226BFCFF8384B689A91BB21B3162E30F1A0，finalDA86B9763F74F45FFE8A3D49CCF337C908C681A470B406F3692280D4F1663C24，failure=null/protected=true；94+1=95不同入口/config。

下一步NcmaUiTests60秒依赖/捕获构建准备，尚未执行；不自动恢复Rendering完整/混合apphost，延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批真实FBX动画阴影：94个不同入口

原ShadowAnimation240秒，Debug1/1 3.60497秒、Release1/1 3.01074秒，各4056项（基础4056＋实际warmupDrains/busyAttempts，本次均0）。私有CTest-N/JSON各1绑定197；原误差≤2、正常GC严格0B、断言不变，无缺依赖跳过、新构建或产品EXE替代。

ASCII/Binary真实FBX按30Hz导入，各选首mesh及变化最多的一个clip（Default Take/Skeleton|Spin，均.7916666666666666秒），64个不同palette；非全clip/mesh遍历。2FBX×4档×64pose＝512整图CPU/GPU比较，前32pose128²、后32pose160²；最大误差1，两配置ASCII0/Binary1。CPU独立加权位置/法线/切线，共用原生采样palette和光栅/PBR/滤波，不是独立滤波或动画采样参考。

512次过期Submit拒绝且无CopiedBytes增长；全部画面外caster顶点右侧越界，384次额外阴影>10像素、Off暗化0/其他>10；每FBX192启用姿态有阴影。extra逐项未序列化，原断言/日志绑定。16块尺寸资源预算与释放恢复通过，非物理VRAM。

16行×64成功Warm＝1024测量帧，正常GC均0B、无新pipeline/静态上传、精确draw及每行64palette批次/32768B。原最多2尝试和BUSY后诊断WaitIdle保留，等待在测量外；本次未触发，不宣称实测重试覆盖。活跃提交时间不包含整帧、导入、采样或回读；GPU时间无来源frame，性能不验收。skinMeshes/pipelines0/API0/0由原末尾断言保证，非整个GPU归零，原摘要不含API计数字段。

同22048789/source6817/BBAC Rendering587/239PE/runtime75复用，21个不同源码/工程/FBXpin；原7插件、根目录Animation/ImportKernel和完整Editor145仍10AC/A1E8。无NcmaNative、GUI/字体/Sample/Cook/宿主需求；新单键路由不改原发布索引。实际FBX身份由pin/poses.sourceHash核对，SkinFixture占位A源摘要不是身份凭证。

输入276文件33目录、结果71文件18目录（64端点PNG＋2poses＋4资产＋摘要）、TEMP0文件3目录，无链接。原摘要Debug E4896374DCA8D95343A823B2E7FE24AE6826EF9705BB92E2E6DEA738727DDB8C、Release BB17C4BC82FFAFD6B0AA2BAC646989BB6E475520F79FA6331FEE68F358E9FC94；实际计时不同，不做跨配置像素等同门禁。qualityError/minShadow跨同档两尺寸累积，不能当成第二块独立统计。

完整历史含旧失败树、固定25树8索引、正式151/journal未变，辅助0。证据 `out/verification/m8-7/shadow-animation-first`，baseline3E49D88C46AE520868ACC385283D9D450CFD894311CE71EBB1432E1E4F2B17FA，final91924C051EA9C6A2DA0243BB96A2925175B8756A75069BBCE79CFF85C7BD8597，failure=null/protected=true。93+1=94不同入口/config。

下一步ShadowBoundaryImages120秒，先核对独立边界/Alpha/偏置/滤波参考；未执行。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批阴影源宿主：93个不同入口

原ShadowHosts180秒，Debug1/1 3.34192秒、Release1/1 2.98985秒，各39项＝Player6＋EditorPump16＋控制/权限7＋三轮Play9＋EditorAPI1（18个Pass位置展开）。私有CTest-N/JSON各1绑定197；原断言不变，无缺依赖跳过、新构建或产品EXE替代。

实际六次PlayerRunner：三图形成功、一Headless成功、两exit3/dependency_failed启动前拒绝；六份v2报告均无report/shutdown错误、API0/0。成功Tick均3，图形帧数排序Debug[3,24,169]/Release[7,27,176]，报告随机名无角色标签，不猜测对应High/Off/custom。3Tick/1⁄60/内部30秒非30fps；负例API0是默认计数，不证明渲染成功。

High/Off像素差异、坏显式索引先于原生/游戏启动拒绝、Headless不要求未使用图形闭包、自定义256不匹配拒绝/2048通过。自定义拒绝前可能初始化图形，不能由空模块报告推断无DLL加载。

一个真实隐藏Editor/ImGui宿主，原GuiEvent控件Off仅加一Undo，Undo/Redo恢复同次像素；原Agent默认拒绝/精确object与component能力允许/非法quality不改变状态。三轮Play World独立、High保持/控件冻结，暂停重载Stop后Edit字节/像素不变。无Behaviour挂载，仅加载/重载真实Sample目录；非动画/FBX/独立画质/人工OS/整个EditorApplicationLifetime/性能/0B验收，不读取模型配置或密钥。

同22048789/source6817/BBAC Rendering587/239PE/runtime75＋Gameplay651/271PE复用，31个不同源pin、字体/系统依赖受检；原7插件/完整Editor145保留10AC/A1E8来源。新单键私有索引只路由完整包，原项目14个Shader文件副本逐字节核对；无ImportKernel或Cook子进程。输入274文件31目录、结果30文件14目录（含六份Player报告/空project.lock）、TEMP1日志7目录，无链接。日志3事件＝2info＋1材质槽资产warning，非GPU验证警告。

摘要C9F9900FF692DA145F5B18A6337686B812906685AC91964B87B45327F614AA35只存计数/API/范围字段，无像素落盘/跨配置图像等同。完整历史含旧失败树、固定25树8索引、正式151/journal未变，辅助0。证据 `out/verification/m8-7/shadow-hosts-first`，baseline17873E3F7F8CAE2E4AD9957AE4482B37ACF03591732ED5589CD00ACDC580C386，finalFE357E80103771EF9E16C85C0918F40D1384F0ED4EF02E80423944E66BBCE5F9，failure=null/protected=true。92+1=93不同入口/config。

下一步ShadowAnimation240秒，先核对ASCII/BinaryFBX、两个内核、High库及CPU参考；未执行。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批场景阴影：92个不同入口

原ShadowScene120秒，Debug1/1 1.48372秒、Release1/1 1.23837秒，各52项＝37正向＋15预期拒绝（19Pass/11Bad位置展开）。原断言/正常GC保持，私有CTest-N/JSON各1绑定197；无新构建、缺依赖跳过或产品EXE替代。

实际DX11合成静态四顶点网格，非FBX导入或动画；原作者文档Bake为独立运行实例，运行修改后作者字节不变。四档0/512/1024/2048分辨率与逻辑ResidentBytes、Off投影0/其他>0、离帧准备/尺寸/审批撤销/三种重入/旧状态/缺High库边界通过。默认Medium1024与自定义256策略保留；显式不匹配不能覆盖旧图。

两项严格当前线程0B：8轮预热后64次High Submit＋Present（无新管线）和64次默认Prepare；无NoGCRegion，非整个帧/原生内存/FPS验收。High/Reinhard/Bloom/中性IBL精确依赖及Off保留其他效果通过，pipeline/post/environment域释放/API0/0，不声称尚持有的view target也为0。

同22048789/source6817/BBAC Rendering587/239PE/runtime75复用；20个不同源pin受检且重复拒绝。7插件/Editor145保持10AC/A1E8，单键私有索引只路由完整包，不改原manifest/发布索引。输入272文件30目录、结果11文件10目录、TEMP0文件3目录/无链接。四幅128×128PNG保存且签名/尺寸/哈希检查，无独立画质oracle或跨配置图像等同门禁。摘要SHA0F90897B90F8A810D0DC4DEFA68E732159E0863E7C0E998E52B61677F650A3C0仅计数/分配/范围字段。

历史更正：前一批ShadowLibrary的19条直接源码pin记录只有18个不同路径（ShadowLibraryCook重复），原脚本/回执不改写；完整捕获/Cook图原已核验，不更改180项结果或覆盖数。本批去重守卫落实。

完整历史含旧失败树、固定25树/8索引、正式151/journal未变，辅助0。证据 `out/verification/m8-7/shadow-scene-first`；baseline54CAA049C86EEFA4F209746A78646AE21D11949475A3B9B1B3E38A6B0F456701；final89FA661AB5832B3AA8536E10A26242FB24F3DE0F8B6D7368AFF69E1FA25F3CFB，failure=null/protected=true。91+1=92不同入口/config。下一步原ShadowHosts180秒，先核对Gameplay.Sample/GUI/字体/High闭包及源宿主；未执行。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批High阴影库：91个不同入口

原ShadowLibrary180秒，Debug1/1 16.8606秒、Release1/1 15.8909秒，各180项＝141正向＋39预期拒绝。23个Pass/23个Bad位置展开；私有CTest-N/JSON各1绑定197，无产品/原测试/断言修改或新构建。6个dotnet子进程（3Cook＋3CPU）保留各60秒期限，无产品apphost。

独立Editor/Player Cook各43文件，其中High4变体＋索引5文件字节相同；pureUI2文件无High。CPU复制/6读锁、父目录移动/异线程关闭、hash/取消/索引/JSON/manifest/损坏/硬链接/缺失/profile拒绝通过。三个独立CPU子进程均确认原6个native/compiler模块与Editor程序集未加载。

实际GPU拒绝伪造作者摘要后的错误SV_TARGET1，证明元数据非GPU权限。四类缓存命中重入拒绝后仍可用，授权撤销/最终审批/线程/旧库/pureUI边界及16项缓存满额拒绝保持。12组确定性High/Tone组合、78项角色字节比较、12幅64×64标量参考图像通过，最大误差0/API0/0。空几何背景不代表实际阴影、动画/蒙皮、环境PBR或性能；animatedShadowOracle=false，像素未序列化。

完整私有Editor145/DX11Player114/Null57文件与原manifest校验；Null无3Dshader。两套6文件High子集在原私有产品五个High文件排他锁定时仍能独立加载/CPU预检，不是完整产品迁移或EXE启动。私有三键索引仅路由新副本，原索引与manifest不变。

同22048789/source6817/BBAC Rendering587/239PE/runtime75＋Cook89/20PE/runtime17，19直接源码/工程路径受检。7插件/三产品仍10AC/A1E8来源。输入460文件46目录，结果163文件54目录/0reparse，私有硬链接保留；TEMP0文件3目录。摘要SHA 9AE94E513E58AA162EB66BB9851DB0E94B0294D2C57CC7E8BAD5F65D2E80DFA3仅数值/范围字段一致，非跨配置像素或0B证明。

首轮准备脚本缺少路由父目录，未运行任何测试；final91805706B80478569C827DD5BF32D0E85468A4D8BD8417996E4296A2730D5BF0维持失败。第二批仅补建受检目录，原断言不变，首轮完整树受保护。

第二批Debug180项通过16.8117秒后，审计误把正反斜杠的同一路径判不同；final83A6B5FE066FEC2C413F0E20BA75B7F1C31607683DB6BA3EECC3A6AF6A7FBF2F保持失败/Release未执行。第三批规范化路径且保留out/reparse/完整文件校验，已对旧实际结果只读复核，并在测试前后检查绑定；两失败树原样保护，重复Debug不增覆盖。

历史（含旧PostLibrary报告失败）/固定25树8索引/正式151文件/journal未变，辅助0。证据 `out/verification/m8-7/shadow-library-third`，baseline 109221570FFB418373D01223A6D1FF6855DBE4CD799F8ED8E8D25CAEFAB1887B，final EC94CC7897AC6F6BB06EF5E180846333C0206576698458A236230E750D8F60F7。90+1=91不同入口/config。下一步原ShadowScene120秒，先核对High/Post/环境资产、场景夹具与原严格分配口径；未执行。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批后处理库：90个不同入口

原PostLibrary120秒，Debug1/1 16.2783秒、Release1/1 15.1074秒，各149项＝109正向＋40预期拒绝。24个Pass/29个Bad位置展开；私有CTest-N/JSON各1绑定197，无产品/原测试/断言修改或新构建。3个Cook和1个CPU子进程保留各60秒期限，junction创建10秒。

Editor/Player各43文件，后处理26文件逐字节相同；pureUI仅2文件。27文件只读持有、父目录移动/跨线程关闭拒绝、复制包存活、8次重开及schema/JSON/hash/manifest/case/profile/取消/损坏/缺失/超限/硬链接/junction等原负例通过。独立CPU子进程检查原6个native/compiler模块及Editor程序集未加载。

GPU全库准入不预装scene/post/skin，回调关闭/重入/最终审批/撤销/未知id/跨线程/旧库/pureUI边界保持；自定义Tone的非Tone修改及SV_TARGET1被拒绝。24变体加自定义BGR共25幅64×64图像，对照独立Half→曲线→sRGB标量计算，最大误差0（原允许1），API0/0。全为空几何背景，不是实际阴影、蒙皮、环境/PBR场景、宿主、物理设备丢失、人工或性能验收；像素未序列化，摘要相同不证明跨配置像素相同。

同22048789/source6817/BBAC Rendering587/239PE/runtime75＋Cook89/20PE/runtime17；13源码/工程路径与工具固定。7插件/145支持包仍10AC/A1E8历史来源，未执行惰性Build.bat。输入288文件31目录，结果469文件62目录/私有junction1不遍历，硬链接另行保留；TEMP0文件3目录。摘要SHA C917151205E7EF796C6E4AA6BD7DF47CE54D6922FA9D4AF495D096DBBE4CB438。

首轮Debug149项通过15.9764秒，但报告器将376＋43＋43＋2＋5误写479，应为469；首轮final106A3DD95C9CA98E308C9526DF6F10CD52BF0785650A61DBAD5AC50DEEB17B3C仍失败/Release未执行。新报告器先只读复核，再新批次双配置重测；全部首轮证据保持，重复Debug不另增名称。

历史/固定25树8索引/正式151文件/journal未变，辅助0。证据 `out/verification/m8-7/post-library-second`，baseline 69E4F70E900B825E22D6C1A8C43AAD0FC66A0A4ECA86EBB95EC7FBE42E260904，final C56967E1815E259E5AB48E6CFCE9ABB4577B24565D7C53EBFF403B1FF47D5902。89+1=90不同入口/config。下一步原ShadowLibrary180秒，先核对三产品manifest/库/迁移读锁及Cook/CPU子进程闭包；未执行。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批呈现状态保留：89个不同入口

原PresentationState120秒，Debug1/1 6.37963秒、Release1/1 5.7857秒，各55项＝三模型各14＋UI6＋Edit7（24个Pass位置展开）。私有CTest-N/JSON各1绑定197，无产品/原测试/断言修改或新构建。

合成/真实ASCII/真实Binary各选一条动画，实际ImportKernel30Hz及PoseKernel/DX11参与。非零已提交顶点变化、CPU动画转交/提前释放和异World借用拒绝、全设备关闭后的资产持有、同World/PlayStatus/检查点/新设备像素与顶点逐字节一致、Step一次继续变化全部通过；非全部片段或独立CPU数值参考。原WaitIdle保留，无性能推论。

纯UI原字体包保留同UiRuntime/文本/0.73滑块，旧队列/焦点/stamp失效，相同字节的不同包不能替换身份，像素相同/LiveGroups0/API0/0。两个实际Edit宿主覆盖预览0.4秒保留、文档替换与Undo/Redo、尚未正常呈现时过期拥有/借用动画退役。只读owner字段，非全ApplicationLifetime/人工确认/正式Editor Play恢复；三模型+UI API0/0不扩展为Editor独立断言。

同22048789/source6817/BBAC Rendering587/239PE/runtime75＋Gameplay651/271PE/Sample双文件；39源码/资产路径、两FBX/原ProggyClean/系统字体固定。7插件/145支持包+ImportKernel仍10AC/A1E8，无旧NcmaNative对照。输入277文件36目录，结果14文件30目录，TEMP 2日志9目录/0链接。4个NCA/metadata集，一个空作者锁，日志6事件含2资产警告。摘要SHA C3234D44BF08AE6394DA9233EC4416B9C66B0150372522123EA24F2A4E2206CA仅范围摘要相同；内存像素/顶点未落盘，非跨配置图像或0B验收。

历史/固定25树8索引/正式151文件/journal未变，辅助0。证据 `out/verification/m8-7/presentation-state-first`，baseline 52951164C89DE1A0ED6B5E66DFACD1A49950FABBDBE4A1BCD930BF9DFA9BF182，final D50F031274F590F3C9580CBF31E615F76DAE685FEF11E36C7AAE1E019DEE4334。88+1=89不同入口/config。下一步原PostLibrary，先检查Shader.Cook/CPU子进程及私有移动/junction负例闭包；未执行。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批Player同会话恢复：88个不同入口

原PlayerGraphicsRecovery120秒，Debug1/1 4.70623秒、Release1/1 4.60393秒，每配置39项＝直接呈现16＋成功Runner8＋否决15。28个Pass位置展开，五个实际Player呈现宿主、四次完整Runner；私有CTest-N/JSON各1绑定197清单，无产品/原测试/断言修改或新构建。

直接暂停呈现保留原World/PlayStatus/CPU动画、同次视口像素和作者字节，过期/异线程/重用/被捕获Pause重入拒绝。真实提交故障与外部目标阻挡退役需明确放弃帧、释放目标、新审查重试；首ExplicitAbandon数值诊断跨代次/卸载保留，终止关闭不能重新恢复。完整Runner逐帧验证UiFixture私有X==Tick/Z1/ScaleY2和同一会话，失败退役后两次确认恢复；正常结束API0/0、Idle/CPU源解锁。三种否决均保留owner，单独关闭才清理，原ResourceMemory报告不变。

四份实际Player v2报告：成功exit0/tick18、Debug提交帧187/Release181；三个否决exit5/gameplay_fault/presentation_shutdown_failed，fault=null。负例默认renderedFrames0/API0不是未Submit或图形通过证明。18是目标tick，60/30是内部秒数限制而非FPS；未设帧率上限。

成功资源观察10条/两代renderer/末条AfterShutdown-NoRenderer；否决各3条/止于BeforeShutdown。正常GC观察区间分配成功[0,384,256,256,256,256,384,256,256,0]B、否决[0,384,256]B；不含末尾样本/复制序列化，不是0B验收。逻辑域有重叠、无物理GPU总量，MemoryAccepted=false。无独立EXE/人工弹窗/真实设备丢失、真实FBX、Editor/HUD/Physics、金图或性能验收。

同22048789/source6817/BBAC Rendering587/239PE/runtime75含UiFixture8文件，暂存2，不使用Sample或新建Player图。7插件/145支持包仍10AC/A1E8，35源码及系统依赖固定。合成双骨骼网格/片段使用实际姿态内核与DX11。输入273文件31目录，结果11文件9目录，TEMP0文件3目录/0链接；无Editor作者锁/日志。摘要SHA 0214469096AE38056CF8BFB454A1F7F6ADE87E06ED5FD9375122361CB8407DBE仅范围摘要相同。

历史/固定25树8索引/正式151文件与journal不变，辅助0。证据 `out/verification/m8-7/player-graphics-first`，baseline 8A7650711D83990653ECA692A06DB46BEA48BC0B0D401C2655B89B175C21DC32，final D156DFC0BAB49A70BA136E6EE18ECCA767E0A17A6B426357D0BE639E652551F0。87+1=88不同入口/config；下一步原PresentationState，先核对ASCII/Binary FBX、ImportKernel、Sample、字体/Editor闭包后覆盖动画/UI/Edit运行态保留。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批Play运行与暂停恢复：87个不同入口

原PlayGraphicsRecovery120秒，Debug1/1 3.64324秒、Release1/1 2.96345秒；每配置29项＝运行12＋暂停16＋关闭1。16个Pass位置展开，一个实际ApplicationLifetime/Editor/GUI宿主和两个顺序Play会话；私有CTest-N/JSON各1绑定原197清单，产品/原测试/断言未改，无新构建。

实际UiFixture.RecoveryProbe的私有计数通过X==Tick、Z1、ScaleY2验证。过期审查拒绝，被捕获的Pause重入仍使准备失败，明确重试保留同一动画实例和PlayStatus。正式共享循环三次脚本确认（运行1/暂停2），暂停的真实外部GPU目标阻挡退役需显式释放；确认/重试不改变Play状态及冻结历史。模拟时钟每次+600后，运行tick增量0..4且TotalDroppedSeconds不变，暂停完整Status相等；补上活动Play计时断言，不是逐帧精确delta或性能验收。

暂停分支完整像素同次比较相等；运行分支不要求动态画面相等。Step只增加一tick，Stop恢复原Edit，最终应用Retained0/CPU源解锁；两分支API0/0。只读字段，无owner注入；无人工弹窗、设备丢失、独立EXE、交互HUD/Physics、0B或金图验收。

合成四顶点双骨骼双片段模型经ModelImportPlanner生成NCA，实际姿态内核/DX11参与，未读取真实FBX或旧CPU对照。UiFixture DLL/deps来自同一22048789/source6817/BBAC Rendering587/239PE图，源子集8文件、暂存2；runtime75、7插件/145支持包仍10AC/A1E8、34源码路径与字体/系统依赖固定，无Sample替代或新Gameplay图构建。输入273文件31目录、结果8文件12目录、TEMP 1日志7目录/0链接，日志3事件含1资产警告。摘要SHA 21BEF08B67CF35E446D6FE281A08BA5589EFB7C35D2B68F3A8C55A853978365A只证明范围摘要一致，不是跨配置图像证明。

历史/固定25树8索引/正式151文件与journal不变，辅助进程0。证据 `out/verification/m8-7/play-graphics-first`，baseline 62EE9ADDFD3E63200E01F79A4DEF126F1A485BD622B362FE8CB979DA8640360C，final 44FDCAEAAD3B4E4B2BF4C9A37ED80AE8847B88145715AF10CE9705B1FD40C3E6。86+1=87个不同入口/config；下一步原PlayerGraphicsRecovery的展示宿主/完整Runner恢复及拒绝路径和报告保留。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批共享编辑器恢复循环：86个不同入口

原EditorRecoveryLoop120秒，Debug1/1 3.7469秒、Release1/1 3.1178秒；每配置39项＝直接恢复13＋受阻重试17＋三种拒绝各3。17个Pass位置展开，五个实际ApplicationLifetime/Editor/GUI宿主；私有CTest-N/JSON各1绑定原197，产品/原测试/断言未改，无新构建。

真实第3帧Present失败在Run退出后才确认；普通一次批准、外部目标阻挡退役时两次不同Token批准。保持原文档/World/current投影/Undo/CPU资产，恢复应用与新设备到第6帧；4次尝试包含失败帧3，不是4个成功帧。额外第7帧视口与故障时捕获相等，Undo/Redo可用、首故障对象保留，正向API0/0。null/false/throw三种确认策略不恢复、不放弃、不继续帧；单独关闭式清理后Retained0而Failed保留。

每次确认模拟时钟+600秒，无实际等待；原Run重新建立时钟基线经源码核对，但本入口没有逐帧delta或活动Play计时断言，不能作为精确仿真时间验收。schema2明确scriptedConfirmation=true/manualWindowsDialog=false/playRecovery=false/physicalDeviceLoss=false。只读字段，无owner注入；静态合成夹具，无真实FBX/动画/Physics/独立EXE/性能/金图验收。

同22048789/source6817/BBAC Rendering587/239PE/runtime75＋Gameplay651/271PE，Sample DLL/deps、7插件/145支持包10AC/A1E8、27源码路径和字体/系统依赖固定。输入273文件28目录、结果10文件12目录、TEMP 5日志15目录/0链接；日志15事件含5资产警告，不是GPU警告。摘要SHA 8EED872BFCA7B5C4B6CBACE03D6B5BDC19785554D3EFB08CF5E0AF39316AEC18仅摘要相同。

全历史/固定25树8索引/正式151文件及journal未变，辅助进程0。证据 `out/verification/m8-7/editor-recovery-loop-first`，baseline A86394A4B1AFD9B9B8C2E73E7AF67F3D7A827595E4ED0B44DFD9DC88745720B1，final B2398FDCCD8E23185E68C21C2C387D8AE104540E2E2EEB0D11366A7DE20EA752。85+1=86个不同入口/config；下一步原PlayGraphicsRecovery，需实际UiFixture/RecoveryProbe与动画依赖，尚未执行。延期37/人工/E5-D/长稳保留，M8.7/M8未验收，无部署/Git/M9。

## 前一批编辑器同会话图形恢复：85个不同入口

原EditorGraphicsRecovery120秒，Debug1/1 5.07049秒、Release1/1 4.36718秒。每配置38项＝首宿主25＋Edit/Play部分关闭10＋准备重入3（33个Pass位置＋5项循环展开）。私有CTest-N/JSON各1绑定原197清单；产品/测试/断言未改，没有新构建。

实际更换DX11设备：来源变化时重烘焙投影，来源未变时保留运行World；同一文档/EditSession/presenter/Undo历史、CPU资产租约、基本Play对象/Status保留。一次显式AdvanceFrame(.01)仅用于使审查失效，不保证固定tick；重建本身不推进Play。真实失败帧经内部受信审查ExplicitAbandon后重建，旧诊断保持、视口精确相等。独立目标阻挡退役与Edit/Play scene.Close真实Busy分别覆盖，显式释放/重新审查才能恢复；被捕获的准备重入仍拒绝外层候选。只读字段观察，无owner注入或反射清理。

一份合成四对象quad、四个真实隐藏Editor/GUI宿主，未启用Physics、无真实FBX/动画/模型调用。不是完整ApplicationLifetime/正式循环、独立EXE、人工恢复弹窗或设备丢失验收；没有分配/FPS/独立金图。API0/0由原断言证明，四个资产材质槽警告另记，不混为GPU警告。

复用22048789/source6817/BBAC Rendering587/239PE/runtime75、Gameplay651/271PE及实际Sample DLL/deps；7插件/145支持包仍10AC/A1E8，26源码路径与字体/系统依赖固定。每配置输入273文件28目录，结果10文件12目录，TEMP 4日志13目录/0链接。schema2摘要SHA 5490E83FAF526716B9D0AB532C6DD95FB58AD30ACB0EC94470327C32DD79CA28仅摘要一致，不是跨配置图像证明。

历史/固定25树8索引/正式151文件及journal未变、辅助进程0。证据 `out/verification/m8-7/editor-graphics-first`，baseline 2DB2E0F4F68CB32BDABE27FB41181E27EA95E02C4A6C67802F6D4F5D2806E21D，final 9EBFFFE5F7A08B15FFB5DDEBCF9E5664F816810153CBCF71A480D20B1ED724E2。84+1=85个不同入口/config；下一步原EditorRecoveryLoop及共享ApplicationLifetime确认/拒绝/继续帧验证。延期37/人工/E5-D/长稳不变，M8.7/M8仍未验收，无部署/Git/M9。

## 前一批资源更新安全：84个不同入口

原ResourceUpdateSafety120秒，Debug1/1 0.72597秒、Release1/1 0.582248秒；每配置34项计数检查＝30个Pass位置＋4项循环展开。私有CTest-N/JSON各1绑定原197清单，产品/测试/断言未改，没有新构建。

真实DX11中，解析器被捕获的重入仍拒绝外层发布；借用者不能直接释放缓存资源，材质的纹理依赖继续持有。材质显式新代次与旧代次共存，实际64×64像素按原断言保持/变化；真实destroy_mesh/Busy保留缓存对象、字节记账和原生计数，结束帧后显式Trim才退役。合成绑定姿态数值源和中性环境CPUcook/GPU全部浮点纹素保持通过，不是FBX/动画/IBL画质验收。

原结果记录34/API0/0及两项false接受标志。缓存/环境/材质/纹理归零不等于整个renderer资源归零，摘要写出时直接mesh/viewtarget仍在using作用域。同次读回没有独立金图或落盘像素；不覆盖分配/FPS、GUI/Editor/Player或物理设备丢失。

复用22048789/source6817/BBAC Rendering587/239PE/runtime75，7插件/145支持包10AC/A1E8和15源码路径绑定；输入271文件27目录、结果1文件2目录、TEMP 0文件3目录/0链接。摘要SHA E53AAACDC01A4A1887E96AE482CFC630FDA376D6B434C920D6AD28A521285B1D仅摘要一致。全历史/固定25树8索引/正式151文件与journal未变，辅助进程0。

证据 `out/verification/m8-7/resource-update-first`，baseline 5D0673DEEB8C8BE48FA02A78B1A94F9ED597649AAE381DE86D5C46FF5D57C00D，final 93AECD2F32FA9DB6CE8798D53CFDBA63A7A65C178A2B862D346F27DFC0A82C8C。83+1=84个不同入口/config。下一步原EditorGraphicsRecovery及实际Gameplay/GUI/字体/项目闭包核对；延期37/人工/E5-D/长稳不变，整阶段未验收，无部署/Git/M9。

## 前一批窗口表面：83个不同入口

原WindowSurface120秒，Debug1/1 2.5069秒、Release1/1 2.05075秒；69项＝直接48＋Editor16＋Player5，私有CTest-N各1绑定原197清单。原正常GC32次预热＋64次同状态Prepare严格0B断言通过，没有改变测量或新增NoGCRegion；原JSON不含分配计数，不扩展为整个宿主0B/性能验收。

真实resize4097拒绝时保留64×64已提交尺寸和请求/首因，显式帧外311×193恢复；终止renderer只能关闭并换新代次。实际Editor在合成最小化/零尺寸下保持目标/token、不提交GPU帧，恢复后作者字节不变；真实GUI图像锁Busy保留旧目标和候选，关闭先释放GUI。Player启动Play但不推进仿真，隐藏时held-W/截图被抑制，同代次恢复像素相等和311×193读回通过。字段只读检查，无owner附着/反射恢复；不是人工最小化/DPI、设备丢失、完整Runner/ApplicationLifetime或独立图像验收。

复用22048789/source6817/BBAC Rendering587/239PE/runtime75与Gameplay651/271PE，实际Gameplay.Sample DLL/deps、7插件/145支持包10AC/A1E8、22源码路径及字体/系统依赖；无产品/原测试修改或新构建。输入273文件28目录，结果10文件12目录，TEMP 1日志7目录/0链接；精确空project.lock正常保留。摘要同SHA 53BDC5A6B78990E610749A826BAF25C57D619987DC46C507E9885E1D159DDE89只说明范围摘要相等；API0/0和像素关系由原断言证明，原始数值/像素未写入摘要。

全历史含旧Editor失败树、固定25树8索引、正式151文件/EXEF60240AE/journal6FD35018不变，辅助进程0。证据 `out/verification/m8-7/window-surface-first`，baseline 3AA6AE498938EBC150896EAA5A30557829AE02D297375E13929178C87619386E，final 950916C886B0C23CDFD1399890318010C5E1341F9A45890BB66D533A71DF4613；82+1=83个不同入口/config。下一步原ResourceUpdateSafety120秒，尚未执行；延期37/人工/E5-D/长稳不变，整阶段未验收，不部署/Git/进入M9。

## 前一批完整Editor应用生命周期：82个不同入口

原EditorLifetime120秒，第二轮Debug1/1 2.41174秒、Release1/1 2.23526秒；每配置22项＝帧故障13＋新宿主3＋部分启动6。私有CTest-N各1绑定原197清单；三个实际ApplicationLifetime/Editor/GUI宿主覆盖真实Submit后Busy保留、资产代次锁、主故障不变、错误线程拒绝及显式关闭重试。受信内部AbandonFrameForShutdown不Present、不是Agent公开权限；新World同配置视口字节相等/API0/0。反射只读取实际owner字段，不附着owner或反射恢复。

首次Debug22项2.45788秒通过，但汇总器漏算正常的空project.lock，final B97E4BA7FB34D5222141C40B4E66DA1DB5DA254856B13D6294D404ECA62EFC4D保持失败、Release未运行。根据原资产服务源码将报告器改为10文件、精确锁路径/零字节/空SHA，先只读核对再新目录完整重跑；产品/原断言/120秒未改，不把重复Debug加进覆盖数。

复用22048789/source6817/BBAC，Rendering587文件239PE/runtime75＋Gameplay651文件271PE；实际Gameplay.Sample DLL/deps，7插件/145支持包仍10AC/A1E8，20源码路径与字体/系统依赖固定。合成四对象静态模型、catalog加载，无Play/Physics启用/FBX/动画/独立EXE/设备丢失/独立图像/0B/FPS验收。三个smoke私有日志共6事件，包含2条原资产材质槽警告，不是假称全日志0警告。

每配置输入273文件28目录，结果10文件12目录，TEMP3日志11目录/0链接；摘要同SHA43C15E1F只是范围摘要一致，不是跨配置图像证明。完整历史含第一轮失败树、固定25树8索引、正式151文件/EXEF60240AE/journal6FD35018不变，辅助进程0。第二轮baseline070DAE30BB8384C51194556798783544EB2D26E544E21A07338501E145EA2B71，final 921DA557F27B6B15EF9009907C7FDA0BDDC682BD41173986568281405F4033B3，根 `out/verification/m8-7/editor-lifetime-second`。81+1=82个不同入口/config，文档审计另存。

下一步原WindowSurface120秒及GUI锁/Editor-Player/正常GC零分配依赖核对；尚未执行。延期37/人工/E5-D/长稳保持，整阶段未验收，不部署/Git/进入M9。

## 前一批完整PlayerRunner生命周期：81个不同入口

原PlayerRunnerLifetime120秒，Debug1/1 2.24104秒、Release1/1 2.07588秒；每配置46项＝Null/DX11各13＋四种回调重入各2＋真实Submit后的待提交帧12。私有CTest-N各1绑定原197清单，不跳过依赖。真实PlayerProbe关闭失败后的runtime/Physics/图形资产保留、禁止后续Run、错误线程拒绝、显式关闭与原报告字节不变、新World/session、公开终止式帧放弃均通过；没有owner字段附着/反射恢复。

每配置十份原v2报告：3正常、2 runtime关闭exit6、4回调重入exit5、1 presentation关闭exit5；6Null/4图形，Null仍启用Physics。最后一份顶层Reason仍为通用gameplay_fault，原首个展示诊断为host_presentation_failed；renderedFrames/API默认0不能用作未Submit或图形成功证据。实际活动帧/Busy/保留由原断言证明。合成四对象静态模型，不含真实FBX、GUI/Editor会话、独立apphost、设备丢失、图像参照或性能/0B验收。

同捕获22048789/source6817/BBAC；Rendering587文件239PE与Player446文件177PE复用，准确Player.Tests DLL/deps实际复制，不替换为Gameplay.Sample。7插件/145支持包仍10AC/A1E8，17源码路径固定，无新构建或产品/原断言修改。输入273文件31目录，结果19文件9目录，TEMP0文件3目录/0链接；摘要同SHA41E90CE7只证明范围摘要相等。所有历史、固定25树8索引、正式151文件/EXEF60240AE/journal6FD35018不变，辅助进程0。

证据 `out/verification/m8-7/player-runner-lifetime-first`：baseline B40E1917BDF9B205639BD7D5C27BFABFB1ACA8E0A7B53B60E21A3A7CE7A0191C，final 06B00ECE54EA7A1B22CB5B8F2FF47C48A03986D5B491C52FCBC33C7F194050AA。80+1=81个不同入口/配置，完整集合与验后文档审计另存。下一步原EditorLifetime120秒及Gameplay.Sample/GUI/字体/私有用户数据依赖核对，尚未执行；延期37/人工/E5-D/长稳保持，整阶段未验收，不部署/Git/进入M9。

## 前一批场景构造安全：80个不同入口

原SceneConstructionSafety120秒，Debug1/1 3.20134秒、Release1/1 3.19141秒；每配置70项＝两种真实FBX各30＋实际Player/Editor各5。私有CTest-N各1绑定原197清单，不跳过依赖。12种部分构造组合、被捕获的重入仍导致Failed、禁止覆盖/提交、四条直接及两条宿主destroy_mesh/Busy保留、显式同owner关闭/依赖顺序和错误线程不消耗空owner通过。

真实FBX由固定ImportKernel.LoadAndCopy30Hz读取后生成NCA；两个宿主测试另用合成模型/空owner字段注入，不冒充真实FBX宿主游玩。原作者与运行检查点及具体Skin/Pipeline/cache/API0/0断言通过；JSON没有API数值字段，不人为补充。freshSubmit成功没有像素或顶点数值参照，无完整Runner/Play、物理设备丢失、0B/FPS/目标性能验收。

复用22048789/source6817/BBAC Rendering587文件239PE/runtime75；原生7插件+2根目录Import/Pose核和145支持包仍10AC/A1E8。22源码/资产路径与捕获一致，FBX027A56DE/D30ACC61及运行库、字体、编译器固定；夹具metadata A×64不是源文件真实SHA。输入275文件30目录、结果9文件27目录、TEMP1日志7目录/0链接；两配置摘要同SHA B085B4DF只证明70项/范围字段相等。

全历史（含上批两次汇总失败）、固定输入及正式151文件/journal未变，0helper。本批无新失败/产品修复；final `6255BD82B44CA74A52266298777AD990A1D08EFEF1B75256103B3A09A771BDFD` failure为空/protected=true。79+新名称=80/config，下一步PlayerRunnerLifetime120秒与真实游戏程序集/Physics依赖；延期37/人工/E5-D/长稳/M8.7-M8未验收保持，无新构建/部署/Git/模型密钥操作。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史。

## 场景交换与启动保留通过：当前79个不同入口

原SceneExchangeSafety120秒，Debug1/1 5.58317秒、Release1/1 5.72631秒；私有CTest-N各1绑定原197清单，未跳过依赖。五个顺序子用例21/15/17/22/17＝92项，五份报告与终止摘要分别核对；两份宿主报告不含API数值字段，API0/0来自其原断言，不伪造序列化字段。

覆盖真实管线Busy、原安装与失败候选共同保留、环境GPU/CPU资产pin、帧边界/拒绝/错误线程/被捕获重入、显式恢复或close-only关闭重试、普通Player启动拒绝与实际宿主依赖释放。三个环境owner槽和两个pipeline槽是测试专用空字段注入，非完整Play/PlayerRunner或物理设备丢失；静态quad/NCA为合成，不是FBX导入/动画。真实DX11/中性环境CPU烘焙/Bloom与同次完整图像/作者及运行检查点断言通过，无独立图像、落盘图像、0B或FPS验收。

复用22048789/source6817/BBAC Rendering587文件239PE，runtime75；历史7DLL/145支持包仍10AC/A1E8。23源码与msyh/D3DCompiler固定，Editor smoke/projectnull在私有TEMP记录三份日志，无用户配置/密钥/模型。每配置输入271文件27目录、结果31文件44目录、TEMP3文件11目录/0链接。

首轮Debug原92检查通过后汇总变量冲突；第二轮Debug通过后旧JUnit变量引用失败，二者Release未执行，原失败final50C8395C/C74CC7DF保持。第三轮只修验证脚本，先只读验证完整汇总路径，再完整重跑双配置；两轮失败整个目录和全部历史/固定输入/正式151文件及journal未变，0helper。最终 `515C6CEFEA491DFD8F819FE86F848BB4CC0A535C232DA062529829682C3F4F97` failure为空/protected=true。78+新名称=79/config，重复Debug不计新覆盖。下一步SceneConstructionSafety120秒；延期37/人工/E5-D/长稳/M8.7-M8未验收保持。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史。

## 场景候选安全通过：当前78个不同入口

原SceneCandidateSafety120秒，Debug1/1 1.03604秒、Release1/1 0.853122秒，各35项计数检查；私有CTest-N各1绑定原197清单，未跳过依赖。构图回调8种修改、Tone/完整着色器3种修改、后处理3种修改的拒绝与原状态保留通过；捕获拒绝异常也不能使候选继续发布。错误线程先被拒而不污染owner准备状态；活动帧在Build回调前拒绝。合法曝光和Bloom改变画面，显式恢复/禁用还原，范围内资源/API0/0通过。

图像是64×64空geometry/caster列表的真实DX11清屏/后处理输出，完整RGBA仅在同次运行内比较，不是独立参照或跨配置图像证明；未保存图像。两配置摘要JSON同SHA `D5927F38768F5776FC04C7EE13AFE682457B8E5DEED5EDE42A1EBAEC1A4A5669` 只证明摘要字节相同。没有FBX/动画/游戏逻辑/World历史、Editor/Player会话、GUI或独立apphost；受信C#审批回调测试不是AI自授权或任意C#沙箱保证。无分配/FPS/物理设备丢失验收。

复用22048789/source6817/BBAC Rendering587文件/239PE，75runtime/7nativeDLL/145支持包；原生与包仍属10AC/A1E8。测试内HLSL编译并非新产品构建。输入271文件27目录、输出1JSON2目录、TEMP0文件3目录/0链接。全部历史、固定输入及正式151文件/journal未变、0helper；final `9E3ADA3D874BA79AF0D94687B7AF9E14C6E32692690575D10480F6533606A86D` failure为空/protected=true。77+新名称=78/config，精确清单保留。下一步SceneExchangeSafety原120秒及5子用例依赖审阅；延期37/人工/E5-D/长稳和M8.7/M8未验收保持。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史。

## 资源/内存/报告验证通过：当前77个不同入口

原ResourceLedger/RendererMemory/MemoryOperationCosts/ReportSerialization各60秒，Debug4/4（0.956483/0.441201/0.590342/0.363052秒）、Release4/4（0.766173/0.400190/0.506921/0.359339秒），每配置37/9/64/24共134项计数检查。私有CTest-N各1绑定原197清单，无缺依赖跳过。三入口实际DX11，序列化入口只运行托管报告函数；没有独立apphost。

八域逻辑计数彼此可能重叠，不加总为VRAM；关闭后逻辑归零不等于驱动/分配器全释放。RendererMemory原不支持原生查询分支未运行，本批实际覆盖NoRenderer/Available/ReadFailed和35观察保留32/遗漏3。成本136条均完成、顺序不重叠、8片段与16Editor行字节计数一致；正常GC，Debug/Release总raw owner分配1,115,376/1,075,008B，后续NoRenderer每轮41,296B、LiveDx11每轮51,480B。NoRenderer仅向观察器传null，真实DX11仍存在；标签不是实际启动/关闭跨度。不是全宿主0B、冷进程或目标性能验收。

四份序列化报告均为合成schema1，原反射writer为独立字节参照，原Write/Flush、现有文件保护、非有限数及超预算不留部分文件断言保留；不能当作四次真实Player会话或旧报告文件分支通过。

复用22048789/source6817/BBAC Rendering587文件/239PE、75runtime；原生7DLL/145支持包仍属10AC/A1E8。无构建/产品/原断言修改。每入口输入271文件27目录；结果分别1/1/9/4文件、2目录；TEMP均0文件，前三项3目录、序列化1目录/0链接。全历史/固定输入/正式151文件及journal未变、0helper。final SHA256 `17F5DC3AC23FECBB9FBE2F8C0461966B286558B7DFD1AA2D0190C0F63D6988AB` failure为空/protected=true，73+四新名称=77/config。下一步SceneCandidateSafety120秒；延期37/人工/E5-D/长稳和M8.7/M8未验收保持。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史。

## GPU诊断与分域计时通过：当前73个不同入口

原GpuDiagnostics/GpuTiming/GpuWorkTiming各60秒，Debug3/3（0.710105/0.566909/0.589054秒）、Release3/3（0.537293/0.522951/0.580846秒）。每配置15/24/21共60项计数检查，私有CTest-N各1绑定原197清单，无跳过。首次故障frame53与独立宿主frame61副本、关闭/卸载后保留；主域57/seq2、蒙皮11/seq1、UI21/seq2/revision7及代次/资源身份通过。仅显式Abandon，不是物理设备移除。

正常GC、原32次预热后，主读取128、主快照128、工作域读取256、工作域快照256四个严格0B区间通过；JSON直接保存两项allocation=0，另外两项是原测试断言结果，不伪称有独立原始字节字段。WaitIdle/readback在读取测量外，拷贝的域毫秒数不是可加总整帧/FPS。合成4顶点/2骨骼模型，不调用FBX导入、动画采样、游戏逻辑、GUI、Editor/Player会话或独立apphost。

同一22048789/source6817/BBAC Rendering587文件/239实际PE复用；原生7DLL与145文件支持包仍属历史10AC/A1E8。无构建/产品/测试断言修改。每入口输入271文件27目录、结果1文件2目录、TEMP0文件3目录/0链接，全部历史/固定输入/正式151文件及journal未变，0helper。final SHA256 `090DC1266A706C9941A0D7C0B1A9D468584A2FB4108D26B08BBEBB275D060F2A`，failure为空/protected=true。70+三个新名称=73/config，精确名称列表入回执。下一步四项资源账本/内存/报告验证；延期37/人工/E5-D/长稳与M8.7/M8未验收保持。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史。


## 宿主成本观测通过：当前70个不同入口

原PresentationCosts，Debug1/1 8.25192秒、Release1/1 8.18537秒，原90秒与私有CTest-N各1保持，各113项主检查＋34项账本检查。真实进程内Player/Editor/Null及GUI/原生路径，不是独立apphost；每配置9份Player v2报告（8正常＋1预期取消130）、24阶段启动和13阶段呈现的原始耗时/分配分账、两条完整4样本ncloop均核对。取消不执行第二次输入/呈现，缺插件启动失败与捕获回调故障保留；显式恢复、Play/Step/Reload/Stop通过，不等于物理设备丢失。

32次预热后128次观察器Begin/End严格0B；4次Editor循环CPU238,696/239,952B、DX11 381,144/381,784B，不能泛化为宿主0B。Windowed请求1920×1080而实际1920×1061，两配置均如实标为不匹配；BorderlessPixels两尺寸精确，未推断DPI或显示FPS。CPU Editor仍有GUI/插件模块；Player Null才是0图形模块/0帧。

同一22048789/source6817/BBAC Rendering587/239PE与Gameplay651/271PE复用，原生/支持包历史10AC未改写；无构建/产品/断言修改。输入273文件、结果36文件、TEMP3日志/0链接；全部保护范围及正式151文件/journal保持，0helper。final SHA256 `669CE77B9E787548CB8F45E1BD7ACE4217650B1238DBEB98E3AE7326304635AC`，failure为空/protected=true；累计69+新名称=70/config，精确列表入回执。下一步原GpuDiagnostics/GpuTiming/GpuWorkTiming各60秒，先核对合成模型/原生与间接范围；延期37/人工/E5-D/长稳保持，不宣布M8.7/M8整体或性能验收。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史。

## 四档3D成本/图像通过：当前69个不同入口

原SceneCostJointOff/Low/Medium/High，Debug4/4、Release4/4，原180秒/入口与私有CTest-N各1/197清单保持。每配置计数检查806/860/860/920，每项180整图比较最大误差1≤3；实际FBX导入/NCA重开、9片段×4采样时刻、三种管线和High专用像素契约通过。独立后处理参照基于实测HDR，并非独立全着色参照。

每项60×16原提交区间和60×32完整Skin/scene/Bloom/directHUD/Present/观察区间，正常GC下原严格0B均通过。完整成本尝试15,360次，Debug-Low1次及Release-High37次busy，没有伪造提交或自动重试。16次提交区间另有Release-Off9次、High1次busy，单独记账。姿态/骨骼调色板预计算，单窗口前WaitIdle；不包含动画采样/游戏逻辑，不推导FPS或E5-D。全部六个GPU槽复制/源帧归因，Resolved可能是预热或诊断旧帧，不等于完整GPU覆盖。

同一22048789/source6817/BBAC受检Rendering构建复用，587文件/239实际PE；无新构建或产品/原断言修改。每入口私有输入276文件、输出75文件，API0/0/资源释放通过。历史/固定25树8索引/正式151文件及journal保持，0残留helper。`scene-cost-joint-first/final.json` SHA256 `D1B9934BC9866055E7AC7D20A333460C09638FCA8DE9057F0A51A65C9722C961`，failure为空/protected=true；65+4新名称=69，不复用旧误计值。

下一步原PresentationCosts90秒，补齐Gameplay.Sample/GUI字体/原生输入绑定，核对进程内Player/Editor/Null、窗口、节流、启动/循环/阶段及恢复；不启动延期独立apphost。37项延期、人工/E5-D/长稳、M8.7/M8未验收状态不变，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史批次。

## 纯2D成本/图像通过：当前65个不同入口

原UiCostJoint Debug1/1（0.999166秒）、Release1/1（0.734161秒），原90秒/CTest-N各1/197清单保持，每配置95项检查。3,075元素、512×400及DPI2的6组独立整图最大误差0；12RGBA/config实际/预期/跨配置哈希相同。正常GC下256次热态Prepare严格0B，24次脏Prepare各40B（原≤64B）、提交窗口各0B，但整个24次更新含记录/Present/回收38,712B，不宣称全路径0B。原完整列表上传约959,400B/次，尚无局部脏上传；资源回收/纯2D/API0/0通过。

每配置Main当前27Pending/2Valid，MainResolved另有来自诊断帧2和31的两条记录，辅助逐槽保留来源；不相加为整帧GPU，不据此通过E5-D。冷启动分配6,677,960/6,602,128B满足原<12MiB，所有时间仅本机观测。没有GUI/Editor/Player会话或独立产品EXE、人工/长稳验收。

同一6817 Rendering587/239PE复用，native七DLL/145文件支持包仍10AC，D3DCompiler47钉住，0新构建或产品/断言改动。输入271文件27目录、结果13文件2目录、TEMP0文件3目录，无reparse。全部历史、固定输入、正式151文件不变，0辅助残留；最终 `9EA2BE3C02123BED6A3F3B65B31B4A5EBEFD646EE5799960C2CEC8DACF9B5BB3` 成功/完整性通过。更正后的64名称＋本轮新名称＝**65/config**，不沿用历史误计值。

下一步SceneCostJoint四档各原180秒，先核对实际FBX/原生/着色器/间接范围，再做三管线图像和热态成本；37项延期、人工/E5-D/长稳及M8.7整体未验收状态不变，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史批次。

## 源码 HUD 准备/发布通过：当前64个不同入口

原SceneUiPublication Debug1/1（3.05101秒）、Release1/1（2.58228秒），原120秒/CTest-N各1/197清单不变，每配置26项检查。准备代2不改变默认代1HUD，显式一次历史发布/UndoRedo/Off、无效依赖清除旧画面、16帧缓存不重传、三轮PlayStop、显式图形重建和保存后Player/Null/Editor重开通过；作者UI排他锁定，运行包闭包生效。非人工、独立apphost、真实设备丢失、0B或性能验收。

两份v2Player报告均exit0/2tick/API报告关闭0；图形8Debug/10Release帧，Null0帧/模块。每配置一张955056B RGBA，对应SHA5F2AC19A...相同。当前6817 Rendering587/239PE、Gameplay651/271PE复用，native/145文件包仍10AC，0新构建/产品或断言改动。输入273文件28目录、结果17文件15目录、TEMP2日志9目录，无reparse；正式151文件/固定输入/历史不变，0辅助残留。

首轮Debug实际26项通过后因辅助JUnit拼写testspute中断；首轮final7C027D52...及全部证据保留，Release未执行。新second仅修正报告后双配置重跑，最终 `106C3F790AB47288B6936DBE1C042D0E2C11FA63233023942CDC2B6EDB2558AE` 成功/完整性通过。**上轮已更正63名称＋本轮真正新增1名称＝64/config**，完整名称绑定bindings/final/post；不是复用历史误计64/65或重复累计首轮。

下一步UiCostJoint原90秒，纯2D大UI成本/图像联合验证，先审输入及延迟GPU/回读口径，严格保留原断言；37项延期、人工/E5-D/长稳及M8.7整体验收状态不变，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次及当时统计。

## 源码 HUD 交互通过，累计入口去重更正

原SceneUiInteraction Debug1/1（3.9227秒）、Release1/1（3.53757秒），原120秒和CTest-N各1保持。42个源码标签按20次Player输入与三轮Editor循环展开为97项检查，原报告标签频次/完整日志核对通过。真实进程内Player/Editor/Null、公共SDK脚本单次消费、取消旧输入、Edit/Play隔离、重载及显式图形恢复保持原实例/历史/画面；非人工点击或真实设备丢失。每配置3份Player报告（1预期exit7、2成功）、4份RGBA证据完整，API/报告/关闭错误0；无分配量/FPS测量。

复用6817捕获Rendering587文件/239PE，额外复制同图UiFixture DLL/deps和捕获字体，系统msyh独立钉住；native/145文件支持包保留10AC来源。输入274文件/36目录、结果19文件/15目录、TEMP1日志/7目录，0reparse，全部历史/固定输入/正式151文件不变，残留0。最终 `25C4FE2A42F74873BAA3C3665CB46C4C99BDA9D8F90CA92318B1C3BEEDB3BCE3`。

**当前不同入口数为63/config。** 逐名核对29个选定当前源码批次，66条成功记录去重为63；重复的是KernelReferenceCapture、SceneUiHosts.NonApphost和SceneUiSurfaces。Kernel此前已扣除，后两次重测却误计为新入口；因此旧文档64和本轮冻结final/post的65均不是当前不同入口数。旧Player第二轮成功保留，但计账选用第三轮；两者名称相同，不增加覆盖。独立附录SHA `3E08744F5BEDF1021F30288FA33D9734708073A7FA2739B1F5D2715F6591990F`仅纠正统计，原测试成败、延期与哈希均不改判。最终交接以handoff.json的63为准。

下一步SceneUiPublication原120秒，区分已经通过的Products.NonApphost补充入口；37项延期、人工/E5-D/长稳及M8.7整体验收状态不变，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下保留历史批次及当时统计。

## 透明 HUD 表面与 GUI 合成验证通过

原SceneUiSurfaces Debug1/1（0.732854秒）、Release1/1（0.559434秒），原60秒/CTest-N各1及197项清单来源保持。每配置24项原检查＝10项正向＋14项预期拒绝：预乘Alpha表面、普通GUI直通Alpha状态恢复、租约所有权/依赖保留、变更/缩放失效和显式释放通过。33帧循环中32帧缓存复用无额外上传/生产；关闭Targets/Leases/LiveGroups=0、API0/0。此入口没有分配量/耗时测量，不宣称0B或FPS。

每配置2份128×128 RGBA＋2份JSON，对应文件哈希一致；表面中心127/0/0/127、蓝底合成127/0/128/255、普通GUI0/128/127/255均符合原像素容差。不是整图独立参照或人工验收。GUI沿用嵌入默认字体，无外部字体/Editor/Player/Gameplay加载；复用当前Rendering587文件/239PE，原生与145文件支持包仍保持历史10AC来源，不是新发布。各输入271文件/27目录、结果4文件/2目录、TEMP0文件/3目录，0reparse；历史、固定输入和正式151文件不变，残留0。

最终 `91F621772E20731C796973FC50F21A478D042A63D6848DAA663A546C295A5488`，当前64不同入口/config。下一步源码SceneUiInteraction原120秒，需先核对Gameplay.UiFixture/字体/运行包；不提前执行迁移/apphost入口。延期37及整阶段未验收保持，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 场景 UI 宿主补充验证通过

SceneUiHosts.NonApphost Debug1/1（11.5074秒）、Release1/1（10.8559秒），原180秒/子进程90秒/标签保持，CTest-N各1。每配置586项保留检查＝406外层＋两组Player23/Null16/Editor51；6个实际源码/隔离迁移探针、34份Player v2报告（14正常、16预期exit3、4预期exit7）通过，API/关闭/报告错误0。三项apphost边界均明确deferred(user)，父子回执完整、originalSuiteAccepted=false，原完整入口不改判。

真实HUD颜色/字形/图像、源与字体锁定、运行包消费、Text惰性加载、Null无图形、权限/UndoRedo/缩放/三轮PlayReloadStop保持。8份RGBA对应源码/迁移及配置哈希一致；原32帧热态记录40B、无reshape/上传/重建，含Stopwatch创建不扣除，不宣称0B或性能验收。UI完整交互/人工未验收。

复用当前Rendering587/239PE和Gameplay651/271PE，无新构建或产品/断言修改。捕获ProggyClean与系统msyh分别钉住，历史10AC包145/114/57文件来源保持。各输入275文件/36目录、结果415文件/44目录、TEMP8日志/21目录，0reparse但保留受控硬链接负例；历史、固定输入和正式151文件不变，残留0。最终 `4DF77925F977D387DCF1121F027D9E2C982BD7A5FD00A006777E493C4F652306`；当前63不同入口/config。下一步SceneUiSurfaces原60秒，延期37及整阶段未验收保持，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 管线宿主与迁移包通过

原PipelineHosts Debug1/1（23.2559秒）、Release1/1（22.4663秒），原180秒/子进程90秒、CTest-N各1及197项清单来源保持。每配置1,616项检查、4源码＋4迁移dotnet探针、54份Player v2报告；22正常、20预期启动拒绝、12预期运行故障，报告/关闭/API错误0。原权限、撤权、重入、ECS观察者只读、Undo/Redo、Play/Reload/Stop与恢复通过；18条图像记录、产品程序集29/22/22/22项路径和manifest哈希完整核对。

当前Rendering587/239PE与Gameplay651/271PE复用，0新构建；历史10AC包145/114/57文件及全部副本保持，不改标来源。原作者文件锁定，运行宿主仅消费打包资产；无独立apphost启动/人工验收。每配置4条16帧观测约0.97MB托管分配，GPU样本无效；原入口只要求无热态重建/上传，不能宣称整帧0B或性能通过。

首次Debug原测试已通过，但辅助汇总误将报告v2当v1而失败；只修辅助版本核对，新second目录完整重跑，首轮final E74619B1及全部树保持。输入274文件/31目录、输出449文件/50目录、TEMP6日志/17目录，0reparse；历史、固定输入和正式151文件不变，残留0。最终 `283EAA23A9E8B4FCC49C5595B8B91142DB9F09AEDC47F7B22CC6E517AB288199`；当前62不同入口/config。下一步SceneUiHosts.NonApphost补充验证及三项明确延期回执审查，37项延期和整体未验收不变，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 联合后处理图像通过

原JointPostImages Debug1/1（9.27912秒）、Release1/1（5.48519秒），原180秒与CTest-N各1/197项清单来源保持。每配置582项检查（含148项原EnvironmentJointImages），3份实际FBX导入、9动画片段/36时间样本；独立CPU/GPU顶点误差最大1.430511474609375e-6、蒙皮阴影/IBL整图误差最大1。10类场景×2尺寸×2管线×3曝光=120组后处理/UI整图，最大误差1（原≤3）；后处理参照独立，HDR输入来自实际GPU，不宣称完整光照算法独立参照。40组各16次稳态尝试均0B，实际640提交/0busy；测量外WaitIdle、正常GC及原断言不变，非目标机性能结论。

当前Rendering图587文件/239PE复用，无新源码构建。精确三FBX、七插件DLL与两个根目录kernel、Windows运行库/编译器哈希受检；原生/145文件包仍为10AC来源，不改标发布。私有输入276文件/30目录，结果55文件/2目录（50PNG、3NCA、2报告），TEMP0文件/3目录，0reparse；完整历史、固定输入和正式151文件不变，残留0。最终 `08E3DB44D13880DE2A5BB1254E4122B19AB4F1A7666D44638253DE5AA6AF4007`；当前61不同入口/config，下一步PipelineHosts原180秒及其独立子进程/包输入审查，延期37与整体未验收保持，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 自定义管线示例通过

原CustomizationExamples Debug1/1（1.42140秒）、Release1/1（1.17344秒），原120秒、CTest-N各1、197项清单来源和依赖保持。每配置99项源代码复核检查，不是99个CTest/CaseHarness用例。实际DX11完整管线/几何阶段替换、HDR增益＋Bloom、IBL/阴影及失败恢复通过；13组整图独立scalar/Half参照maxError0。两条替换路径各64次稳态提交/呈现当前线程分配严格0B，正常GC，无重建/上传；关闭绑定/管线/环境计数0，API0/0，编辑模型字节不变。

当前捕获Rendering图各587文件/239PE复用并校验，新构建0。私有输入271文件/27目录、结果34文件/13目录、TEMP0文件/3目录，均0reparse；原生与145文件资产包仍属10AC，不改标为当前发布。仅合成模型与环境，未运行真实FBX/UI联合、独立EXE或目标机性能验收。完整历史、固定输入和正式151文件不变，残留0；最终 `A9148A1A718804D6C8869CC2C24C905F4D96F63511F3FC112EBD8596504FBED8`。当前60不同入口/config；下一步JointPostImages原180秒，37项延期与整体未验收保持，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 后处理宿主与编辑面板通过

PostHosts/PostAuthorHosts原入口Debug、Release各2/2通过，原各120秒保持。原总结Debug80/116、Release80/119项检查，由固定52/90项＋可变逐帧回调组成，不是固定用例数。36份Player报告包含预期拒绝exit2/3/5，无报告/关闭/API错误；不依据随机文件名虚构精确运行角色归属。真实进程内宿主、权限命令、Undo/Redo、Play/Stop、脚本重载和失败候选恢复通过。Low托管UI事件将阴影设为512、额外Post绑定归0，真实图形故障恢复后591×404图像字节完全一致；人工点击/性能/独立EXE未验收。

复用当前捕获Rendering587文件/239PE与Gameplay支持651文件/271PE图，新构建0。四个私有输入各273文件/28目录；Hosts结果55文件、AuthorHosts59文件，各14目录；TEMP各2日志/9目录，0reparse。原生/资产10AC来源和真实系统字体哈希保留；所有新原子保存限新夹具，旧失败场景未重试。旧证据、固定输入及正式151文件不变，残留0。最终 `A8054C46AE87BCD6081EA7283FA01DEA97718BD96746BEBF009C82CC09D8EA3E`，当前59不同入口/config；下一步CustomizationExamples原120秒，延期37与整体未验收保持，无产品/断言修改、部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 共享场景后处理通过

原PostScene Debug1/1（1.28秒）、Release1/1（1.07秒），原120秒和197项清单来源保持，CTest-N各1项。每配置54项检查，实际128×128 DX11的Off/Bloom/EV/Tone/IBL/阴影切换、候选拒绝与显式恢复通过；原64次热态Submit/Present当前线程托管分配严格0B，正常GC未改。Post绑定/Scene管线关闭归0、API0/0、编辑模型字节不变；不是全引擎0B或E5-D结论。

复用同源Rendering图各587文件/239实际PE配置项，新构建0；原生/资产仍10AC来源不改标。每配置私有输入271文件/27目录、结果7文件/10目录（6个合成资产＋原报告）、TEMP0文件/3目录、0reparse；无实际FBX导入、真实HDR、独立产品EXE、Python/模型/密钥。原生、资产、固定输入、所有旧失败/成功证据与正式151文件不变，残留0。最终回执 `98C4562241E9456CB12E87DA71DE946C0B79BDE0EFF10515B98853855F9104A3`，当前57不同入口/config；下一步PostHosts/PostAuthorHosts进程内集成与面板，延期37和整体未验收保持，无产品/断言修改、部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 后处理模块组合通过

原PostModules Debug1/1（0.93秒）、Release1/1（0.69秒），原120秒保持，CTest-N各1项。每配置67项源代码对应检查，实际DX11双模块串联64×64 RGBA图像对独立Half/ACES/sRGB参照最大误差0、API0/0；不是67个CTest入口、截图或E5-D性能结论。复用Rendering图各587文件/239实际PE配置项，未重建、未修改产品或断言。

首轮辅助检查误把完整原生目录当成仅7DLL运行闭包，启动测试前失败；第二轮区分完整源目录与精确7DLL复制集，原失败保持。每配置私有输入271文件/27目录、结果1文件/2目录、TEMP0文件/3目录、0reparse；历史原生及145文件资产包保留10AC来源。原生完整目录、旧证据、固定输入与正式151文件复核不变，残留0。最终回执 `D7451E9A29C7983212EF528756993A04C4DC074802FE5D920FD9210B41B92F4F`，当前56不同入口/config；下一步PostScene原120秒，严格0B断言不变，延期37与整阶段未验收保持，无部署/Git。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 真实gRPC/Python与客户端迁移通过

第五轮Debug2/2（50.66秒）、Release2/2（50.10秒），原300/180秒/RUN_SERIAL和197项来源不变，CTest-N各2项。每配置9组外层/6项嵌套契约完整；迁移客户端1,174项检查包含1,154项产品探针，192次串行请求、26处原文件锁定、7DLL精确迁移加载。真实本机TLS/Python与回收通过，不是模型、性能或独立产品EXE验收。

复用当前C#图各64文件/7实际PE配置项，未重建；Python四文件来自独立回执复制输入，C#捕获不含worker。旧客户端包仍10AC来源不重标。前两轮准备失败、第三/四轮Debug原测试通过但辅助数组核对失败均保留；第五轮仅修正来源归属、只读路径检查与扁平路径/成员计数。94旧根及各配置11新根均核验，各4,952文件/4,392目录、0reparse但保留硬链接负例。当前55不同入口/config，正式151文件、固定输入和历史不变，0残留；下一步后处理PostModules原120秒，延期与整阶段未验收保持，无产品修改/部署/Git。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 可选扩展Player：两种构建变体通过

Debug2/2（0.96秒）、Release2/2（0.82秒），原60秒/RUN_SERIAL与197项注册来源不变，CTest-N各2项。每变体1个完整原case，生成的Player组件表读取已保存sample-tag=0.375，默认表拒绝未知组件；实际进程内Headless/Null完成1tick/1object，作者字节不变、无故障和关闭错误。无GPU/独立EXE/真实模型执行，不以Null模式代替这些验收。

四个捕获Player图0警告/错误、各470文件/190实际PE配置项。正式Player含扩展库且无Editor/AI/Gui/旧宿主依赖；测试harness中的Editor.Core属于测试支持，两变体均无AI。“AI＋扩展”是构建标志组合，不代表Player推理集成。每变体/配置77文件/14目录，TEMP0文件/1目录，均0reparse/原输入不变。当前53不同入口/config，正式151文件、历史和固定输入未变，0残留；下一步gRPC/Python及迁移客户端输入/进程边界审查。37项延期及整阶段未验收保持，无产品修改/部署/Git。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 可选扩展Editor：独立/AI组合通过

Debug2/2（2.69秒）、Release2/2（2.16秒），原60秒/RUN_SERIAL和197项来源不变，CTest-N各2项。每配置独立16例＋组合23例，条件分支和两条动态循环展开后与完整日志逐项一致；每变体1份已审阅源码导出，组合8条原D11记录确认扩展撤权后外层仍保留、AI排空后才完全释放。无真实源码应用/扩展安装或模型调用。

首次扩展Debug编译通过但辅助检查误将harness既有AI支持依赖判成正式产品泄漏，原失败保持tests0。第二目录冻结首次证据，仅修正产品/测试支持检查，四个新捕获图均0警告/错误；独立各675文件/284实际PE项，组合各681/287。正式独立Editor不含AI，harness两变体均含AI支持是原项目依赖，不能混称产品依赖。实际CPU/DX11宿主通过不替代独立EXE/人工/性能验收。当前51不同入口/config，正式151文件和历史/固定输入不变，0残留；下一步可选Player两个变体，37项延期仍保持，无产品修改/部署/Git。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## OfflineHost：生产AI工作区离线回归通过

Debug1/1（1.60秒）、Release1/1（1.36秒），原60秒/RUN_SERIAL及197项来源不变，CTest-N各1项。CPU/DX11×未配置/配置未使用共4例/config，完整日志顺序/汇总与源循环展开一致；4份原结果各10帧，Play推进/历史/关闭通过，受管HTTP/Socket/DNS事件0。实际进程内宿主和生产工作区，无传输替身、无请求/探测、无真实模型或用户密钥；0受管事件不冒充全网络监测。

复用前批捕获AI-only图，完整657文件/276实际PE配置项各自重验，未重建，不替代独立apphost/人工/性能验收。每配置夹具103文件/18目录、TEMP4文件/11目录，均0reparse，输入及旧证据/正式151文件不变。当前49个不同入口/config；下一步可选扩展Editor两种变体的同源构建和边界审查，不能拿AI-only图代替组合。原37延期门禁和整阶段未验收状态保持，无产品修改/部署/Git。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 可选AI编辑器：四个原入口完整通过

Debug4/4（6.39秒）、Release4/4（5.67秒），原60秒/RUN_SERIAL/标签和197项来源不变，ctest-N各4项。Presenter8、Credentials6、HostLifetime9、DomainPresenter9，共32用例/config，捕获源码条件分支与两个CPU/DX11循环展开清单，和完整日志逐段BEGIN/PASS/END/汇总一致；共用harness标签的凭据/宿主必须分段核验。

直接捕获可选AI测试图与实际Editor/MCP/Gameplay双配置0警告/错误，657文件/274个Ncma点前缀实际PE配置文件项各自一致，不是全解决方案/原生/包重建。凭据NativeApi/HTTP为合成替身；宿主为真实进程内CPU/DX11，本地动画MCP子进程真实运行并退出。原审批/撤权/Commit/Undo/Redo、不合作请求持有owner到显式排空、内存场景与测量封存均通过，不等于真实模型、独立EXE或性能验收。每配置夹具185文件/105目录、TEMP7文件/17目录，均0reparse；原输入、正式151文件及旧证据不变，0残留。当前48个不同入口/config，下一步OfflineHost无请求的生产离线边界；延期37/人工/E5-D/长稳不变，无产品修改/部署/Git。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## AIContracts：原完整合同与本机HTTP入口通过

Debug1/1（6.86秒）、Release1/1（6.53秒），原60秒、197项来源清单不变，ctest-N各1项。当前捕获中230个字面名称+5个显式循环展开的19个名称，共249个唯一用例，与完整日志BEGIN/PASS/END及SUMMARY逐项核对；每配置249/249通过。另核对8份原场景/UI联合记录：2提交具有真实原回执和字节变化，6次提交前拒绝无新回执、字节未变；realServiceAccepted/humanAccepted保持false。

直接AI.Tests默认图离线双配置0警告/错误，513产物文件/214实际Ncma PE配置文件项（含复制件）各自一致，非全解决方案、可选Editor、原生或包重建。实际HTTP仅127.0.0.1随机端口，远程配置注入模拟处理器及合成凭据；候选EXE样本绝不执行，测量身份标签不是本轮产品来源证明。独立TEMP各667文件/405目录/0reparse，保留1组自有硬链接拒绝夹具，不能写成“无任何链接”。当前44个不同入口/config，正式151文件及全部继承证据不变，无产品改动/部署/Git。下一步可选AI编辑器四入口的同源构建和隔离边界核对；延期/人工/E5-D/长稳仍未验收。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## CPU模块：原完整入口通过

Debug1/1（0.99秒）、Release1/1（0.91秒），原`NcmaModuleTests`60秒及197项来源清单保留，ctest-N各1项。每配置18个源代码登记用例与完整BEGIN/PASS/END/汇总逐项匹配，8,408项断言全部通过；断言数不冒充用例数。有界队列/请求生命周期预算、超时未合作worker保留、取消隔离、回复身份/失效、owner约束及关闭排空均保留原断言，模拟适配器不代表HTTP/真实推理验收。

同一6817捕获直接Modules.Tests离线双配置0警告/错误，52产物文件/4实际Ncma PE配置项各自一致；非全解决方案/原生/包重建。首次辅助解析只允许字母方法名，漏掉AuthoringV2，在CTest前拒绝、0测试；新目录修正辅助解析、冻结旧树并复用完整受检构建。两个工作/临时目录均0文件/0链接。当前43个不同入口/config，下一步AIContracts输入及本地回环通信审计；正式151文件、旧输出/失败/回执均不变，无产品修改、部署/Git。原37延期门禁和人工/E5-D/长稳不变，不宣称M8.7整体通过。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 默认产品无Python依赖：保留检查与分区契约通过

Debug2/2（4.33秒）、Release2/2（4.20秒）；原30/180秒、标签、RUN_SERIAL及197项原清单不变，ctest-N各2项。每配置10个契约用例与609项保留断言通过，609不是CaseHarness用例数。两个回执绑定解释器实际FileShare.None锁定，完整Editor/Null Player迁移副本与受检包文件集/字节一致；editor.validate/editor.smoke/playerNull.ticks三处独立EXE回调及派生结果明确延期。

捕获6817直接Modules.Grpc.Tests图离线双配置0警告/错误，64文件/7实际Ncma PE配置项各自一致，非全解决方案/原生/包重建。环境/输入回执强制规范工作区路径，故保留原workspace、Python和包索引，只重绑测试DLL/当前源码/cwd/temp；新输出落入规范目录中的独立GUID，不复制伪造回执或借“无Python文件”代替真实锁。旧5组输出、Python树、历史/固定输入及正式151文件全部不变。当前42个不同入口/config，下一步CPU模块契约；未执行解释器/模型，无产品改动、部署/Git，不接受原完整门禁或M8.7整阶段。[完整证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## Player：实际保留功能与分区契约通过

最终Debug2/2（42.66秒）、Release2/2（40.31秒）；原30/120秒、标签和197项原清单不变，ctest-N各确认2项。完整日志10契约+38外层case/config完成/0失败，原结果的66项功能摘要不是额外66个case。12项EXE调用及其派生报告均明确延期；进程内DX11、实际Jolt、两种FBX与资源包各32次Play/Stop不能替代独立apphost验收。

当前6817捕获副本直接Player.Tests图双配置0警告/错误，446文件/177实际Ncma PE配置项各自一致。首次脚本残留旧splat变量在restore前拒绝；第二轮功能测试通过，但ActionJoint旧路径启发式将Release报告误标Debug（实际PE仍Release），不接受该报告的配置归因。第三轮用常规配置目录、增加报告配置核验后重跑通过，前两轮证据不改写；无产品/测试代码修改。K7仍为320×240合成观察，budget/manual/longRun=false。当前40个不同入口/config，下一步NoPythonProducts补充回归；正式EXE、历史证据不变。[详细证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 场景渲染：基础补充入口与分区契约通过

Debug2/2（2.53秒）、Release2/2（2.38秒），原30/60秒与标签逐项保留；ctest-N均点数2，来源仍为原197项注册。完整日志每配置10契约+147外层case均完成/0失败，但其中一个外层case的独立Editor回调明确deferred(user)，不因外层PASS宣称apphost通过。4096次缓存读取严格0B，未调整GC或断言。

本次从6817捕获副本离线构建Scene.Rendering.Tests图，双配置0警告/错误，492文件/199实际Ncma PE配置检查各自一致，非全解决方案重建。首次准备因捕获不含Build.bat而停止，未执行CTest；新目录复用前批受检标记，只供测试定位输出根，不执行Build。第一次失败保留，产品和测试源码不变；新输出、旧证据和正式安装核验完成。当前38个不同入口/config，旧10AC的48项仍属历史，下一步Player补充回归。[详细证据](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 主渲染：Main补充入口及原kernel前置测试通过

Debug2/2（149.51秒）、Release2/2（143.56秒），Main耗时149.01/142.87秒；原30/240秒、DEPENDS、FIXTURES_REQUIRED/SETUP逐项保留。新kernel输出在全新根生成，与旧参考完全一致，Main和legacy图像差异0。32次图形生命周期、64帧缓存提交0B、真实FBX数值对照及嵌套动画/物理/环境原断言通过；18个独立apphost调用边界/config仍延期，不是原完整门禁或E5-D通过。

第一轮辅助函数RmDir与rmdir别名冲突，在不存在的新目录处提前拒绝，无删除/构建/测试；第二轮两配置在私有out/bin缺部署清单处失败，后续case未达到。改用不冲突函数并复制完整受检包，第三轮成功，前两轮证据不覆盖。只新增Shader.Cook捕获源码双配置离线构建（0警告/错误），不宣称全69重建；Main仅净增1个不同入口，当前36/config。正式安装与旧证据未改，下一步SceneRendering补充回归。[完整绑定、失败与结果](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 图形恢复：High/Off/Low/Medium四项补充入口通过

Debug4/4（144.79秒）、Release4/4（129.51秒），原300秒及子探针120秒不变，无源码修改或新构建。每档父报告1218检查，32个隔离产品探针/config覆盖真实FBX、Jolt、合成根运动伴随角色、HUD、重复恢复、窗口变化和Reload/Stop；原CPU状态/像素/释放/隔离断言保留。32个独立apphost调用边界/config明确延期，非原完整门禁通过；受控故障不等于物理设备丢失。

成本报告保持开发用途，48×100运行样本/config不用于目标机E5-D结论。当前定向35入口/config，历史10AC48不混计；正式安装、旧参考图与先前失败证据未变。下一步准备Main补充入口的参考图fixture及资产依赖。[绑定、结果、证据与边界](M8_7_IMPLEMENTATION_PLAN.md)。以下为历史批次。

## 联合渲染：Joint与ShadowJoint补充入口通过

原197项注册不变，选择SceneUiJointProducts.NonApphost和ShadowJointProducts.NonApphost，Debug/Release各2/2通过；继承原300秒（非本轮抬高）、原标签及断言。父报告856/904项检查/config，ASCII/Binary各运行Editor/Player/Null隔离程序集探针。三个管线模式、实际FBX动画、闭包拒绝、阴影切换和历史/卸载验证保留；子探针计数单列，Player帧回调次数随实际渲染帧变化，不机械等同于固定case数量。

两项各6个独立apphost边界明确deferred(user)，不将原完整门禁改判通过。新增绑定仅为新根的捕获FBX两份、同配置导入DLL及已核验运行依赖；原生/包仍明确复用10AC，托管图为6817，无重构建。当前定向31入口/config，历史48项不混计，正式安装和旧参考图未改。[详细绑定、结果与后续](M8_7_IMPLEMENTATION_PLAN.md)。

## HUD迁移与发布：两个补充入口通过，原完整门禁保持延期

最新相关差异与证据已复核：显式NonApphost分区仅记录独立EXE边界，null分区仍执行原完整代码；交互、画面、历史、程序集/原生模块隔离与释放断言保留。不是全仓库穷尽审计，所审范围未发现新的阻断缺陷。UiFixture属于渲染依赖图但不能只复制主测试运行目录，本批单独放入受检DLL/deps。

SceneUiRelocatedInteraction.NonApphost、SceneUiPublicationProducts.NonApphost：Debug/Release各2/2通过，原180秒及标签保持，原197清单不变。父报告各417/398项检查；子探针计数单独留存，未盲目累加。每配置六个EXE边界均有准确deferred(user)回执；原完整两入口没有被改判通过。

复用6817托管项目图和明确未改的10AC原生/包产物，重新核对239个实际Ncma DLL文件项/config与完整输入字节。新输出各741文件/101目录/0链接，原参考图、旧失败、固定输入和正式安装保持。当前定向29入口/config，历史10AC48不混计；下一步核对FBX/HUD及阴影联合依赖，M8.7仍未整体验收。[详细记录](M8_7_IMPLEMENTATION_PLAN.md)。

## 渲染基线：原入口与补充入口分别记账

双配置均运行 4 个原入口（KernelReferenceCapture、SceneUiSurfaces、ShadowPresets、ShadowFilterImages）和 2 个补充入口（ApphostPartitionContracts、SceneUiHosts.NonApphost），共 6/6 通过。补充 HUD 宿主的三个独立 EXE 边界均保留 `deferred(user)`，不能据此将原完整宿主登记为通过。当前定向累计 27 个入口/配置，含源自 10AC 的未改原生/包输入，不与历史 48 项相加。[输入绑定与结果](M8_7_IMPLEMENTATION_PLAN.md)。

## 当前6817：三个工作流宿主已执行，渲染分区依赖另行绑定

OriginalHost、ContinuationHost 和 DomainSourceHost 的默认变体双配置各 3/3、55/55 用例通过，累计 21 个入口/config。CaptureHost、SourceCreationHost 和真实 SDK 链没有混入本批。非 apphost 渲染并非无依赖：SceneUiHosts 通过原生插件目录向上查找仓库标记，随后读取字体、Gameplay、shader 与包索引；Main 另需 kernel 参考图。以上渲染分区本批未执行。[完整记录](M8_7_IMPLEMENTATION_PLAN.md)。

## 后续进展：当前6817还原/离线/SDK输入三入口通过

原197注册保持；新增执行Restore、Offline、SdkInputContracts三个原完整入口，Debug/Release各3/3、15+11+5=31case/config通过。原30秒、串行、标签保持，只显式重绑测试DLL/新夹具根/cwd；完整LastTest与JUnit终态交叉核对，未使用截断stdout推算用例总数。

复用上一批同一捕获的默认Editor.Services.Tests项目图，双配置完整产物/271个实际Ncma DLL文件项配置重新核验，无重构建。真实文件所有权测试与合成还原回执不等于真实SDK链执行；原生插件操作数保留但未执行，未恢复PS5.1或完整Editor/Player门禁。新夹具各264文件/428物理目录/0链接，旧证据含C6B报告器失败保持不变。

当前6817定向18入口/config（Pose1+服务4+工作流13），旧10AC48仍单列历史。下一步核对剩余宿主/非apphost渲染入口的依赖及写入边界，继续可执行回归；正式EXE和固定输入未改，无部署/Git，不宣布整阶段完成。[权威结果与边界](M8_7_IMPLEMENTATION_PLAN.md)。

## 后续进展：当前6817工作流合同十入口双配置通过

原197注册保持；选择Contracts、Lifecycle、Output、Toolchain、Observation、ManagedClosure、Staging、Native、CaptureContracts、SourceCreationContracts十个完整入口。原LABELS、RUN_SERIAL、30秒及全部case保持，只显式绑定当前测试DLL、新夹具根和工作目录，原插件操作数保留但该范围不执行插件/真实worker/Editor/Player/PS5.1。

默认Editor.Services.Tests完整直接项目图两配置0警告/错误，各271个Ncma DLL文件项实际PE配置匹配。CTest各10/10，94个外层case/config通过。JUnit每项输出按原1024B限制截断，首份汇总C6B错误地据此找不到末尾summary；该失败与fullprotection=true原样保留。独立复核4A67读取哈希固定的完整LastTest，精确区分外层用例和内层故意7pass1fail，并逐项比对BEGIN/PASS/END，未重跑或修改测试。

当前6817定向累计15个入口/config（此前5+本批10），旧10AC48不混计。正式151文件/固定输入/两批服务夹具与旧冻结均保持；真实SDK链、模型、人工/性能及37延期门禁未因此通过。[权威完整日志复核与后续](M8_7_IMPLEMENTATION_PLAN.md)。

## 后续进展：同一6817服务四入口双配置通过

本轮从22048789捕获重新构建应用生命周期、扩展、资产、物理测试依赖图，原完整入口各4/4通过；每配置122顶层用例与9嵌套场景UI用例到达并通过。原197清单不变，独立四项注册只显式重绑定新DLL、夹具/报告/工作目录；30/30/180/120秒保持，没有跳过缺失依赖。

临时四成员解决方案令未列入的Release依赖回退Debug，首轮在Release样例目录缺失时拒绝启动；Debug通过结果与混合Release产物/失败A846原样保留。第二轮改直接构建四个Release项目图，逐项0警告/错误，36项目输出均Release；最终读取两配置各206个Ncma DLL文件项的PE配置属性，全部匹配（含副本，不是206个唯一程序集）。没有更改产品/测试/注册源码或原断言。

当前6817定向累计Pose+四服务=5入口/config；旧10AC CodeGen/core/native48项仍为历史，未重新标为当前整阶段通过。最终EC717CE9与完整保护审计7F085EFA见[M8.7最新记录](M8_7_IMPLEMENTATION_PLAN.md)。正式EXE/固定输入未改，Release共享支持未切换；24PS5.1+13完整apphost保持延期，其他未验收项不计通过。

## 最新源码边界：姿态报告修复已定向验证

用户要求修复前轮发现的配置误判，现仅3个动画测试文件变更，新捕获22048789/source6817与旧10AC不同。新动画测试依赖图双配置0警告/错误，完整Pose各121/121通过，原0B和60秒限制保持。旧CodeGen2项、托管核心36项、原生10项/config的原证据不改写，不能自动重标为新6817整体回归。正式安装/固定目录/8索引仍保持旧状态，后续需明确同源输入或未变产物绑定后继续。详见[M8.7修复记录](M8_7_IMPLEMENTATION_PLAN.md)；以下为旧10AC及更早历史。

## 后续进展：原生与互操作双配置各10/10通过

同一10AC捕获继续执行原生/互操作10项，每配置全部通过；加此前托管核心36项和CodeGen合同2项，累计48/197个不同入口/config。其他候选由122减为112，24项PS5.1及13项完整apphost保持延期。新独立注册再次核对全部197项命令、配置、属性及解析来源，没有修改旧CodeGen结果或冻结输入。最终92190CB0及PoseManaged同名报告静态缺陷见[M8.7最新记录](M8_7_IMPLEMENTATION_PLAN.md)；该缺陷入口本轮未运行。正式安装、共享Debug支持保持，无部署/Git，以下均保留为历史范围记录。

## 后续进展：托管核心双配置各36/36通过

下文当前CodeGen合同2/2每配置继续有效；后续同源托管核心36/36每配置及两项夹具边界重复复测4/4已通过，累计38个不同入口/config。剩余候选由158减为122，24项PS5.1及13项完整apphost延期不变。首次输出目录预期有误、补充集合比较误报均保留并单独补审，不改写本页旧证据。权威最终9FAFE63A和实际夹具边界详见[M8.7最新记录](M8_7_IMPLEMENTATION_PLAN.md)；正式EXE未变，无Git/部署或整阶段验收结论。

## 最新结论：当前10AC CodeGen双配置4/4通过

本轮从唯一工作区 `F:\NcmaEngineRelease\source` 继续，产品、测试、注册和构建源码均未修改。捕获仍为 `74727a1932534a7dad07226d90150daf`、5105文件，source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`。本轮结果不借用旧E9DD CodeGen通过记录。

### 本轮范围

双配置实际清单均197项：180原入口加17补充入口。名称、全部命令/属性/配置及解析后的来源追踪逐项核对，划分如下：

| 类别 | 每配置数量 | 本轮结论 |
| --- | ---: | --- |
| 原CodeGen BuildContracts、PublishContracts | 2 | 绑定独立执行器并通过 |
| 其他非延期候选 | 158 | 未执行；候选不等于已完成启动条件审核 |
| PowerShell 5.1入口 | 24 | 继续延期，不计通过 |
| 完整/混合实际Editor、Player apphost入口 | 13 | 继续延期，不计通过 |

重新检查捕获中的NoPython、场景交互、场景渲染非法依赖和深层Montage四条已修复路由，保留原控制结果及416行断言审计。它不是其余158项完整间接调用隔离或运行时依赖闭包的证明。旧 `M8_7_REGRESSION_SCOPE.json` 保持原哈希B646C326，仅作历史范围依据，没有重标为197项新报告。

### 独立注册与输入保护

直接在原生构建目录调用CTest（包括清单查询）会写入Testing日志，故本轮新建独立注册目录，而不是修改已冻结原生树。复制原根CTestTestfile.cmake，162项默认指向原构建根的工作目录仅显式指定同一原路径；复制后197项命令、属性及来源逐项相等。原四个SDK子目录实际没有CTestTestfile.cmake或DartTestfile.txt，副本保持相同缺省状态，并在测试前后复核不存在；不制造空测试替代缺失依赖。

只有原两项CodeGen入口得到执行授权与最终离线环境绑定，CTest仍使用原3600秒入口超时、原180秒子命令超时和全部断言，不加stop-on-failure。使用17个已核验本地nupkg、原隔离配置及每配置私有缓存；不调用整条Build脚本，不启动实际Editor/Player、模型、Python worker或PowerShell 5.1，不触碰AI配置与密钥。

新冻结覆盖919树、54042树内条目及10639独立文件，集合之间可能重叠，不当作唯一文件总数。包括当前捕获、正式安装、固定输入和旧备份、历史冻结/失败、新旧包与模块输入、完整原生树、CodeGen绑定、精确执行器及注册缺省状态；外部工具仅核验选定可执行文件，不声称完整SDK/NuGet工具链密封。CodeGen新输出位置在测试前要求不存在，运行后作为证据保留，后续不得再对这些已生成输出使用运行前的不存在断言。

### 实际执行结果

| 配置 | 原CTest入口 | 结果 | 耗时 |
| --- | --- | --- | ---: |
| Debug | NcmaCodeGenTests.BuildContracts | 通过 | 70.54秒 |
| Debug | NcmaCodeGenTests.PublishContracts | 通过 | 77.32秒 |
| Release | NcmaCodeGenTests.BuildContracts | 通过 | 72.25秒 |
| Release | NcmaCodeGenTests.PublishContracts | 通过 | 77.36秒 |

每配置17条构建合同命令、2条发布合同命令，共38条。每配置4个预期拒绝分别为NCMA007两次、NCMADEP001和NCMADEP002各一次，均按预期非零退出；这是负例通过，不是把非预期编译失败抹掉。四份原始子回执、完整命令日志及六组发布文件清单/字节均独立复核，最终不存在合同辅助进程。发布Editor和Player仅检查发布合同，未启动发布的EXE。

双配置各自的运行前后输入审计均通过，共四份审计；最终再次核验整个冻结及当前53CA活动输入。正式151文件、EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`、journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`、25固定树/8索引与原生Testing日志保持原样。共享仍Debug；Release CodeGen独立于共享支持，不能据此声称Release共享输入已激活。

### 辅助失败与证据位置

前三次准备均在任何测试执行前停止，失败原样保留：首次空根路径传入Join-Path；第二次名称校验漏掉现有ai-extensions的连字符；第三次误认为四个SDK子目录都有测试注册文件。仅修正独立辅助器，未改产品、测试断言、原注册或超时。前三目录完整17/18/12文件及失败记录纳入新保护；第四轮复用已核验的第二轮七份文档备份，未伪称重新执行依赖准备。

本轮根目录：`out/verification/m8-7/refresh-launch-fourth`。

- `plans.json`：`AD5164DCC91932B54A518D81E6104CEC2EB26384FAD2FAD48C971302101CF772`，当前197项分类、来源与精确执行绑定。
- `freeze.json`：`5C762FFF53EBEB65586D3FA9AB810E3EE49A1749BD19911D8F7941D8EEC90713`，本轮启动前冻结，不覆盖旧7987记录。
- `run-Debug`、`run-Release`：原JUnit、stdout/stderr、进程身份、启动参数、前后审计及结果。
- `final.json`：`323BFFA2DB9547BE95D2F46E930AC4B31F9EE97B9A09CFEBE707D33B612EE2AE`，failure=null、frozenInputsUnchanged=true，四份子回执、发布文件及日志指纹。
- 原始测试输出：捕获副本 `source/out/verification/ecs-e6/codegen-build-contracts/{Debug,Release}` 下各两个全新目录，旧证据未覆盖。
- `post-documentation.json`：文档更新后检查记录，补核90个实际project.assets.json的唯一local feed/config/private cache绑定；此记录不是网络流量观测。

### 下一步与未关闭事项

核对并绑定剩余158项候选的启动依赖、间接调用与预期写入目标，再推进合格范围Debug回归；Release共享支持须另行受检切换后回归。当前CodeGen结果仅为4/4，不是197项/config全量通过或M8.7整体验收。24项PS5.1、13项完整apphost、人工/E5D/长稳等原延期状态保持；无部署、提交或推送，不进入M9。

## 历史结论：四处已知缺口已补齐，控制验证通过（2026-11-16）

本批仅修改测试及注册代码。唯一工作区仍为 `F:\NcmaEngineRelease\source`；旧树、正式安装、AI配置及密钥不动。原17文件已逐字节备份，新增2个独立测试隔离器。新捕获：

- capture：`74727a1932534a7dad07226d90150daf`，5105个源码文件。
- source：`10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`。
- manifest：`A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`。

所有编译均从上述捕获副本执行；只从已验证本地缓存复制22个唯一nupkg到新feed，各图独立离线restore后执行`--no-restore --no-incremental`，未调用整条Build脚本、联网、模型或实际Editor/Player。不是重用旧产品来冒充新源码验收。

### 修复范围

| 原入口 | 显式隔离的实际EXE边界 | 继续保留 |
| --- | --- | --- |
| NoPythonProducts | Editor validate、Editor smoke、Null Player ticks（3） | 完整包hash、无Python/传输依赖、迁移路径、解释器排他锁和释放 |
| SceneUiRelocatedInteraction | Editor、Player、Null拒绝验证（3） | 原隔离程序集dotnet交互探针、包迁移、资源锁、Player依赖隔离 |
| SceneRendering | Editor无效插件依赖负例（1） | 全部其他场景/环境/命令/租约/Play/包测试，原CaseHarness汇总 |
| Rendering.NonApphost/Main | 深层Montage的Player Headless、DX11（2） | 原动画/GPU/包检查及每轮DeploymentManifest校验、pack排他访问 |

补充开关是显式选择，不由环境自动开启。默认/null模式保留原ProcessStart、原超时和全部结果断言；不以dotnet替换实际EXE。新增隔离器拒绝未知、重复、缺失ID，失败不变成通过；每次报告分别记录deferred(user)/not-reached，且`originalSuiteAccepted=false`。Main经Skin→Animator→Montage→M6显式传参，控制用例验证漏掉任一个深层边界都会失败。原交互探针本来就是独立测试，不是新增的apphost替代通道。

源码审计逐项保留416行原断言、4段原Process/报告断言代码、2个Editor原调用表达式，并核对4条深层参数传递边。这是静态保全证明，**不是完整调用链的运行验收**。

### 编译与实际执行

| 完整测试依赖图 | Debug（含离线准备） | Release（含离线准备） | 编译结果 |
| --- | ---: | ---: | --- |
| Ncma.Rendering.Tests | 83.51秒 | 84.43秒 | 两者0警告/0错误 |
| Ncma.Scene.Rendering.Tests | 69.25秒 | 68.88秒 | 两者0警告/0错误 |
| Ncma.Modules.Grpc.Tests | 11.42秒 | 11.56秒 | 两者0警告/0错误 |

之后按原30秒控制入口期限执行私人CTest绑定，每配置3/3通过：Rendering控制12/12、NoPython控制10/10、Scene控制10/10，共 **Debug32/32、Release32/32**。每个控制harness跑完所有case后汇总；CTest没有首错即停。全部六个测试进程终结，没有执行完整保留功能/GPU入口、实际Editor/Player、Python worker、PS5.1或SDK链。

实际`ctest -N`及JSON清单双配置均为：默认180，显式开启补充后197＝180＋17。较前次新增3个保留功能入口及2个控制入口。原180项均在；对照旧捕获核对所有属性/超时及可用命令，仅允许明确核验后的源目录、构建目录、capture根和manifest绑定变化。原生目标本批只配置未构建，每份清单15个入口省略command；**这些依赖缺失没有被跳过后计为通过，清单不表示运行就绪**。完整新原生/运行依赖须在后续准备。

### 失败记录与证据边界

首份Verify脚本在读取未构建原生目标的缺失command字段时失败；第二份在历史部署测试命令仍绑定旧capture身份时拒绝。二者均发生于控制测试启动前，原脚本、清单及失败JSON原样保留。第三份先验证command存在性一致，再严格核对旧/新capture根与manifest后比较其余命令；没有修改产品或测试源码、原超时、断言，也没有将前两次失败改判通过。

证据目录：`out/verification/m8-7/scoped-gaps-first`（源码备份、新捕获、六图编译、源码审计、首次失败）、`scoped-gaps-second`（第二次失败）、`scoped-gaps-third`（最终清单、JUnit及全case日志）。

| 记录 | SHA256 |
| --- | --- |
| first/compile-result.json | E7682638F4FD082E1AC98BB47C091461A8D9EC5C5B40BB78C8EDC8ED33E85A82 |
| first/source-audit.json | B6538F6C26C56A3D7DC572B702B4AF872BBE2D1FA76BA1143F0DAAFE1FEB4093 |
| third/verify-result.json | 77CC92801286590EEA2619EC2E579CA8C30D76B2B5FA14428381F737C8F4CB09 |

最终验证failure=null、priorFrozenInputsUnchanged=true。旧7987冻结的494树/5285独立文件及正式151文件、EXE `F60240AE...`、journal `6FD35018...` 保持不变。当前固定输入/8索引仍属于E9DD、共享仍Debug；它们不是10AC的新回执。历史E9DD CodeGen4/4保留，但不得当成10AC通过。

**下一步：** 准备10AC同源全量输入、原编译回执、原生/运行依赖，按原备份与校验流程准备固定目录和配对共享支持，再建立新冻结、重审间接调用并执行合格范围回归。本轮只接受隔离控制，不接受完整保留功能、全69/native、M8.7/M8、人工/模型/E5D/长稳；PS5.1/实际apphost门禁继续延期。未部署、未提交推送，不进入M9。

## 历史：E9DD CodeGen合同回归与缺口发现

在唯一工作区 `F:\NcmaEngineRelease\source`，沿用c9887754捕获、5103源码文件、source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`、manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。未修改产品、测试、注册或构建源码，没有重标旧回执。

已绑定CodeGen离线执行环境，建立新输入冻结，并顺序完成Debug、Release的原两条合同入口，**合计4/4通过**。真实子回执、预期拒绝、独立发布产物及测试前后冻结输入复核通过。正式151文件、journal、23个固定目录、8索引和共享Debug支持未变。

同时发现四处间接实际EXE调用隔离缺口：三个此前列为候选的原入口，以及一个已有NonApphost补充入口。**整体回归尚未就绪，不能据此宣布M8.7/M8通过。** 未恢复PS5.1/完整apphost门禁，不进入M9。

## 实际执行

| 配置 | 原BuildContracts | 原PublishContracts | 结果 |
| --- | ---: | ---: | --- |
| Debug | 70.80秒 | 75.67秒 | 2/2通过，CTest总146.48秒 |
| Release | 71.31秒 | 76.94秒 | 2/2通过，CTest总148.26秒 |

每配置构建模式执行17条命令，含SDK识别、声明变化、独立重建、增量移除/恢复引用、依赖泄漏及干净发布；其中4条按原合同拒绝：两次NCMA007、NCMADEP001、NCMADEP002。负例退出1是预期结果，不记成普通编译成功。发布模式另外执行Editor/Player两次独立framework-dependent win-x64发布，检查产物没有生成器/Roslyn依赖。总计38条原命令；不是重新构建全69项目，也不是启动这些发布EXE。

保持原CTest命令、属性、3600秒入口上限、原180秒编译子进程期限和断言，不抬高超时；CTest不在第一条入口失败时停止。启动器清空继承环境后仅恢复必要系统键，明确绑定本地feed、NuGet配置与每配置独立缓存。原测试创建新的私有源码/输出；没有联网下载、项目密钥读取、模型调用或正式部署。

Release只执行独立CodeGen合同，代码路径不消费共享out/managed支持；它的发布与临时编译输出均独立。因此共享支持保持Debug，不代表Release其余运行测试已经配对。其余回归前仍需受检切换对应共享支持。

## 新发现的隔离缺口

| 入口 | 已确认调用链 | 必须保留的非apphost内容 |
| --- | --- | --- |
| NcmaModuleTests.NoPythonProducts | NoPythonProducts → RunNoPython → Editor验证/烟测与Null Player实际EXE | 包hash、迁移路径、无Python/传输依赖、解释器锁及释放 |
| NcmaRenderingTests.SceneUiRelocatedInteraction | relocatedOnly → SceneUiRelocatedInteraction → 默认Editor/Player拒绝实际EXE | 包迁移、原资源排他锁、可信API交互、Player依赖隔离 |
| NcmaSceneRenderingTests | RegisterEnvironmentAssetTests → Editor无效依赖负例 → Process.Start | 其余场景/环境、租约、命令、Play隔离及包断言 |
| NcmaRenderingTests.NonApphost | RunOriginal → TestSkinnedScenes → TestAnimatorScenes → TestMontageScenes → TestM6FinalAcceptance → Player Headless/DX11实际EXE | 全部蒙皮、Animator/Montage、独立oracle、包与资源锁断言 |

第四项同时影响原NcmaRenderingTests，但原完整入口本就处于已延期apphost组。现有Main分区仅枚举既知边界，未拦截上述深层两次启动；此前分区控制10/10的历史结果保留，**不能再当成完整调用链已隔离的证据**。这些缺口尚未修改，不用跳过整组来伪造通过，也不改用dotnet替代实际apphost。

证据路径和源码hash登记在本轮plans.json的findings；原source8BB范围JSON不覆盖，原失败台账不改判。当前实际192项清单，命令/属性与上一批一致，0禁用；分类为：

- 2条CodeGen独立入口：已执行通过。
- 152条其他非延期候选：本批未执行，未赋予整体启动就绪状态。
- 24条PS5.1：继续用户延期。
- 10条原完整apphost混合入口：继续延期，已有补充覆盖仍按自身范围判断。
- 3条新识别混合原入口：未执行，待保留断言的显式隔离。
- 1条隔离不完整的NonApphost补充入口：未执行，待补齐深层边界。

以上合计192，不把后三类未执行计作PASS；不存在“剩余所有测试通过”的结论。

## 冻结、终检与证据

证据根：`out/verification/m8-7/scoped-launch-third`。

- plans.json：`6BC3597FE0A80E9647F0FDEED1190DCE15A787F05B8A3515AE438A8B9293F4F9`。
- freeze.json：`79871E594C44802C8596AC2C8881420B1138B4C8320F5CA58168F7FAF4123E97`。
- Debug结果：`E5FE1B38F57953D709E3B928E60BE76CF2E51645B1D6EC223EC1FC7E8570E20A`。
- Release结果：`7834761FC010D02FB7B4D4AFC2DCDCEB443AD39D033B23A92821727E4642BFE3`。
- final.json：`C784C433A28188170622840B044ACE4EDBD0EE63727300FF773ED7C8F2DA888C`，failure=null、frozenInputsUnchanged=true。

冻结登记494棵目录树、29116条树内文件项、5285个独立文件，含5103捕获源码；树和独立文件可能重叠，不能相加宣称唯一物理文件数。包括正式安装、固定输入/双份旧保留、候选/可选图、all69/分区、原生、模块/SDK、152准备目录、CodeGen及独立Python输入。明确记录新的参考/结果位置原先不存在。只有CodeGen启动器绑定完成，其他入口没有启动权限；外部SDK仅选定工具字节核验，不宣称密闭工具链或全环境冻结。

终检逐项核对四份真实子回执、38命令、八个预期拒绝、六组发布审计文件、双配置JUnit及冻结；无合同测试残留进程。另对最终实际生成的每配置45份project.assets.json逐项核验，源/配置/包缓存全部匹配本地绑定；这是最终还原元数据观察，不宣称完整网络流量追踪。冻结后新生成测试输出与冻结输入分开记录，不回写旧证据。

两次辅助准备失败保留在scoped-launch-first/second：首次把CTest筛选后的回溯索引重编号误判为依赖变化，修复为比较精确命令/属性与解析后的原始回溯；第二次是辅助变量覆盖既有路径，修复变量名。两次均未启动产品测试，第三次独立准备通过；旧脚本与失败记录纳入冻结，未覆盖或改判。

活动输入检查点仍2E7C2589，准备检查点B6CCD679、原生53C9791B仍有效，本轮冻结是新增保护层，不替代或重盖历史记录。正式EXE SHA仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

## 下一步

先补齐以上四处测试隔离，原入口和全部原断言不变；显式补充入口必须记录延期边界且完整执行保留部分。新测试/注册源码变化后，按新捕获准备同源产物与回执、重新核对清单/共享支持/冻结，再运行合格范围。当前4/4只属于本捕获CodeGen合同，不自动转为新源码或整阶段通过。

本批无正式EXE替换、提交/推送、人工/模型、E5-D目标机或长稳验收。
