# M8.7 联合验收实施计划

> 2026-12-26，F 统一验收的[自动回归](M8_4_TO_M8_7_CLOSEOUT.md#六修复版完整回归)已通过。按用户决定，16 个测试目录保留烟测后状态，不再恢复。M8.7 与 M8 尚未结项，见[收尾顺序](ROADMAP.md#接下来的验收顺序)。下方各轮记录保留当时结论。

> 2026-12-25 复核：[M8.4～M8.6 遗留事项与 M8.7 收尾](M8_4_TO_M8_7_CLOSEOUT.md)。按源码版本区分原自动回归与保存修复专项；下方记录保留各轮当时的结果。

原 PS5.1 入口的后续双配置复测见 [Windows 工作流](../README.md#windows-工作流)。以下保留当时的宿主机诊断。

## 历史：恢复 PS5.1 路线 B，策略已改但验收未通过（2026-12-05）

按用户“纠正后执行”，仅真实账户原 PS5.1 CurrentUser 改为 RemoteSigned，其他作用域不变；Debug/Release 原 InventoryContracts 各 0/1、CTest exit 8、case 完成数 0，其余 23 项/配置未执行。原脚本被 Windows 分类为 Internet，NotSigned，且没有 Zone.Identifier；不自动解除来源或改 ACL/MIC/区域映射/证书。原 24 项清单各自重新发现并核对一致，173/197 计分不变，M8.7/M8 不关闭。

当前 RemoteSigned 未回滚，`changeSecurityPolicy=true` 是必须保留的审计事实。正式 151 文件、回退备份、journal、受检脚本与直接绑定输入、旧清单及日志均未变；两次辅助诊断/报告器失败与最终独立审计一起保留。下方延期为此前决策，不覆盖本轮恢复尝试。[完整执行记录](M8_7_PS51_ROUTE_B_2026_12_05.md)。

## 当前决定：24 项 PS5.1 延期与例外交付（2026-12-05）

用户批准保留未验收状态下提交推送、更新 EXE，并明确延期 24 项 PS5.1。计分仍为 Debug/Release 各 173/197，延期不等于通过，不关闭 M8.7/M8、人工或目标机性能验收。24 项已具备双配置独立清单；UI 示例/着色器工具四个完整依赖图均 0 警告/错误，清单检查不是测试执行。

本次实际独立 Release AI EXE 包校验通过，随后原 DX11 八帧烟测在日志初始化处 exit 4（`editor_user_data_access_denied / 0x80070005`）。未进入正式部署；完整 151 文件、旧备份、journal 和候选均未变。只读检查观察到 Low 标签，不把标签设置者或所有历史失败原因归因于本次观察；不修改 ACL/MIC/策略，不更换宿主以制造通过。原失败和两次审计脚本路径适配失败完整保留，第三版仅修只读路径后独立核验通过。源码例外交付可以继续，EXE 更新仍要求受支持环境下重新通过原安装预检。[交付记录](M8_7_DELIVERY_2026_12_05.json)。

> 2026-11-24 用户设计更新：UI 制作操作区域参考 Figma，并要求独立操作界面，见 [UI 系统设计](UI_SYSTEM_DESIGN.md)。本次仅更新设计约束，旧“不恢复 Figma 参考”限制不再适用于 UI 操作区域；该文档变更本身不改变历史自动/人工测试结果、当时累计102入口或既定 UiSelection 验证安排；后续实际进度见下方当前执行。新的界面实现与真实桌面验收另行记录。

## 前一执行：Rendering 补充入口完成，PS5.1 门禁仍阻塞（2026-12-04）

同一B4AB捕获、完整Rendering托管图、同源五类发布包及原生插件全文件核验后，建立每配置936文件的独立只读输入副本；仅重新绑定五个私有产品路径，其余索引内容逐项相等。未重新构建、发布或部署，历史通过计分0。冻结197入口，私有注册共22个补充入口；Main保留原NcmaKernelReferenceCapture依赖及fixture属性，真实重跑两次30秒参考图准备。其余原180/240/300秒不变，未抬高超时，未用Build.bat/Build.ps1替代验证。

| 配置 | 范围 | 秒数 | 隔离程序集探针 | 显式延期apphost边界 |
|---|---|---:|---:|---:|
| Debug | Main | 158.014 | 8 | 18 |
| Debug | SceneUiHosts | 11.9188 | 3 | 3 |
| Debug | RelocatedInteraction | 5.23458 | 3 | 3 |
| Debug | Publication | 6.93499 | 3 | 3 |
| Debug | Joint | 21.9186 | 6 | 6 |
| Debug | ShadowJoint | 25.5671 | 6 | 6 |
| Debug | Recovery | 39.6126 | 8 | 8 |
| Debug | RecoveryOff | 39.3653 | 8 | 8 |
| Debug | RecoveryLow | 38.6341 | 8 | 8 |
| Debug | RecoveryMedium | 39.309 | 8 | 8 |
| Debug | Contracts | 0.124448 | 0 | 0 |
| Release | Main | 152.294 | 8 | 18 |
| Release | SceneUiHosts | 11.3881 | 3 | 3 |
| Release | RelocatedInteraction | 4.99398 | 3 | 3 |
| Release | Publication | 6.52604 | 3 | 3 |
| Release | Joint | 19.7446 | 6 | 6 |
| Release | ShadowJoint | 23.3088 | 6 | 6 |
| Release | Recovery | 35.2569 | 8 | 8 |
| Release | RecoveryOff | 34.1567 | 8 | 8 |
| Release | RecoveryLow | 34.5933 | 8 | 8 |
| Release | RecoveryMedium | 34.592 | 8 | 8 |
| Release | Contracts | 0.106903 | 0 | 0 |

主补充保留32渲染生命周期、M6联合128周期/32Reload/32后求解器故障、ASCII/二进制蒙皮数值和图像断言；两配置参考图和旧参照max/mean均0。联合场景/UI/阴影与Recovery High/Off/Low/Medium都实际运行隔离程序集探针，每配置61次，Player保持无Editor/MCP/GUI依赖。71处apphost边界均有精确deferred(user)回执，不虚构进程输出；这些补充入口从不替代完整原入口，也不是目标硬件性能、整帧零分配或人工游玩验收。

首次执行22补充＋2内核依赖全部退出0，但外层汇总5F9EE81B失败：Main缺少已存在的内核报告函数；其他九种图形分区用字典Keys读取PSCustomObject。两个Contracts各12用例原汇总已通过。原失败JSON、执行器、22组完整日志/JUnit/回执/全部输出均保持原样。独立AuditV2仅导入原受固定哈希约束的内核报告器，以及适配对象字段枚举；其余审计函数体逐字相同。独立复核22/22通过，报告581E3DE0，复核新测试次数0，不把旧失败汇总改判或重写。每图形分区另有7类坏回执拒绝，每Contracts有5类报告坏输入控制。

矩阵每配置173通过（156原入口＋17补充）、24项Windows PowerShell 5.1环境阻塞、其他未验收入口0。原PS5.1.19041.6456/Desktop/FullLanguage只读查询有效策略Restricted，五作用域均Undefined；查询不是脚本验收，不重复运行未变化的阻塞入口，不改策略、不Bypass、不用PS7替代。用户要求全部24项通过后才交付仍有效，M8.7未完成。下一步需要受支持且不绕过策略的原Windows PowerShell 5.1测试环境，再执行24项及最终收尾。

证据：rendering-supplements-b4ab-first为不可变的原失败汇总和真实测试输出；rendering-supplements-b4ab-audit/result.json为独立成功复核，post-documentation.json为文档后保护记录。原完整历史、恢复的两份LastTest.log（5D568182）及改写副本/原子备份（0C53410B）、正式151文件、EXE F60240AE和journal6FD35018均保留。未调用模型/读取用户密钥，未部署、提交、推送或进入M9。

## 前一检查点：完整 Player 与两个补充入口通过（2026-12-04）

当前捕获7a4432c2/source B4AB76CA/manifest C3E89618（5116文件）构建Player.Tests完整依赖图，Debug/Release显式离线还原后no-restore/no-incremental，均0警告/错误。通过原ProductBridge核验同源发布捕获ECA85C45，再逐项核对Editor、Null、DX11及两种可选物理Player的完整文件集合/字节/清单，原包只读，测试只用独立副本；Gameplay样本来自当前默认完整图DDD56F56。不是全解决方案、原生重建或重新发布。

| 配置 | 入口 | 用例 | 秒数 |
|---|---|---:|---:|
| Debug | NcmaPlayerTests | 37 | 66.8623 |
| Debug | NcmaPlayerTests.NonApphost | 38 | 59.3797 |
| Debug | NcmaPlayerTests.ApphostPartitionContracts | 10 | 0.0825232 |
| Release | NcmaPlayerTests | 37 | 64.4974 |
| Release | NcmaPlayerTests.NonApphost | 38 | 57.1927 |
| Release | NcmaPlayerTests.ApphostPartitionContracts | 10 | 0.0733523 |

冻结197入口清单，私有注册-N/JSON各1，保留原dotnet、120/120/30秒和全部CaseHarness顺序。完整Player37用例每配置执行12个真实apphost边界：无关cwd运行；搬迁Null/DX11可选物理及各自篡改拒绝；只读场景Null包；Editor DX11参考烟测8帧且resources released；篡改渲染包拒绝；ASCII及二进制FBX各自Null/DX11独立运行。测试未使用dotnet代替这些子EXE。每个完整/非apphost入口还生成2个纯运行包，保留各32次创建/运行/停止、包固定/释放、负例后原字节恢复与无authoring/GUI依赖断言。

NonApphost38用例明确记录全部12处deferred(user)、originalSuiteAccepted=false，不生成延期的进程回执；它的通过不替代完整入口。10个分区契约验证默认原回调、异常身份、闭合集合、重复/缺失边界、快照隔离及全用例汇总。六个报告器自检均有5类坏输入拒绝控制；历史日志只作为逐字节相同完整测试源码的用例清单，历史产品通过计分0。本批不宣称目标机帧率、整机性能或人工游玩验收。

首次加载器被历史同名变量覆盖，命令终止于构建前，外层工具观察F5ACCE05（不是伪造进程原始日志）及整个player-b4ab-first目录保留；新命名空间正常完成两次构建。随后准备器局部变量Host命中PowerShell只读变量，报告85BFC12C失败、0测试/0准备行，原空工作目录及失败脚本保留。V2仅更名该局部变量并创建全新player1594b夹具，五个严格审计函数与失败版本逐字相等；旧失败不改判。

测试报告 30D46009AB320EB12F57A396BCFC90A38D3F4433C24F0B1B4B14AFB8A7C01A98；player-b4ab-second/post-documentation.json绑定最终文档。此前159项证据、两份恢复日志及改写版本、全部失败记录、完整原生树、正式151文件和journal均不变。每配置162通过（156原入口＋6补充）、24项PS5.1阻塞、11未验收（Rendering补充）。非PS5原入口均通过不等于M8.7完成；24项原PS5.1仍须全部通过才更新EXE/提交推送，未改变安全策略、宿主或验收范围。

## 前一检查点：SceneRendering 完整入口及两个补充入口通过（2026-12-04）

当前捕获7a4432c2/source B4AB76CA/manifest C3E89618（5116文件）构建Scene.Rendering.Tests完整依赖图，Debug/Release显式离线还原后no-restore/no-incremental，均0警告/错误。实际Editor使用已核验同源默认图DDD56F56；逐项核对完整产物集合、字节、PE配置和deps运行闭包。不是全解决方案或原生重建。

| 配置 | 入口 | 用例 | 秒数 |
|---|---|---:|---:|
| Debug | NcmaSceneRenderingTests | 147 | 2.80556 |
| Debug | NcmaSceneRenderingTests.NonApphost | 147 | 2.54205 |
| Debug | NcmaSceneRenderingTests.ApphostPartitionContracts | 10 | 0.0852285 |
| Release | NcmaSceneRenderingTests | 147 | 2.66788 |
| Release | NcmaSceneRenderingTests.NonApphost | 147 | 2.47518 |
| Release | NcmaSceneRenderingTests.ApphostPartitionContracts | 10 | 0.0678506 |

原冻结197清单只重绑定当前完整runtime与私有cwd，各注册单独-N/JSON核对1项；原dotnet和60/60/30秒保持，不在历史原生目录重新枚举。完整原入口147例，包含真实Editor apphost无效依赖测试：私有项目和不存在插件目录，原15秒子进程上限，必须exit2及原invalid_configuration文本，且不能启动场景渲染。NonApphost另147例仅明确延期editor.invalid-dependency，报告originalSuiteAccepted=false；10个契约用例证明默认仍执行原回调、异常身份保留、未知/缺失/重复边界拒绝、所有用例继续运行。补充通过绝不替代完整入口。

四次完整/非apphost运行均保留256对象、512次预热、4096次缓存提取、严格0B的正常GC断言。场景原子保存、Play/Stop隔离、资产闭包/包搬迁、阴影选择、运行查询和1/256/4096实例等原断言保持；这不是GPU/G4、目标机帧率或完整引擎零分配验收。原始负例硬链接及一个owned-link-target junction均在私有输出区，完整快照记录但不遍历junction，未删除任何证据。

首次清单提取误计两个嵌套负例为顶层，预检CAFC75EE失败（0构建/0测试）；完整目录保留于scene-rendering-b4ab-first，新批次baseline绑定其精确快照。仅锚定顶层声明提取10个契约用例，不修改产品/测试断言。旧日志只提供逐字节相同完整测试源码的用例顺序清单及报告器自检，历史通过计分0；六组均有5类坏输入拒绝控制。

测试报告 22DF3176FDDDC769AE79EF4F16C48D73A9720FD74CE1C2B342658CDBB49A2087；scene-rendering-b4ab-second/post-documentation.json绑定最终文档。所有此前156项证据、两份恢复日志及改写版本、失败记录、完整原生树、正式151文件及journal不变。每配置159通过（155原入口＋4补充）、24项PS5.1阻塞、14未验收（1原入口＋13补充）。M8.7仍未完成；未更新正式EXE，未提交推送，未修改安全策略或绕过原PS5.1宿主。

## 前一检查点：四个可选扩展原入口通过（2026-12-04）

完整当前捕获7a4432c2/source B4AB76CA/manifest C3E89618（5116文件）。Editor/Player的两种可选组合各Debug/Release，8个完整托管依赖图显式离线还原后no-restore/no-incremental，均0警告/错误；产物全集/字节/实际PE配置/运行依赖逐项校验，非全解决方案/原生重新构建。

| 配置 | 原入口 | 原用例 | 秒数 | 完整产物 / 实际PE |
|---|---|---:|---:|---:|
| Debug | NcmaExtensionTests.Editor.extensions | 16 | 0.712859 | 675 / 284 |
| Debug | NcmaExtensionTests.Editor.ai-extensions | 23 | 2.14799 | 681 / 287 |
| Debug | NcmaExtensionTests.Player.extensions | 1 | 0.425342 | 470 / 190 |
| Debug | NcmaExtensionTests.Player.ai-extensions | 1 | 0.410402 | 470 / 190 |
| Release | NcmaExtensionTests.Editor.extensions | 16 | 0.551456 | 675 / 284 |
| Release | NcmaExtensionTests.Editor.ai-extensions | 23 | 1.66888 | 681 / 287 |
| Release | NcmaExtensionTests.Player.extensions | 1 | 0.411129 | 470 / 190 |
| Release | NcmaExtensionTests.Player.ai-extensions | 1 | 0.422532 | 470 / 190 |

首次构建已0/0，但新增核对器把测试宿主的无条件Editor.Modules→AI引用误用为正式产品限制，报告1F00617B失败、执行测试0。完整失败目录、日志/产物/脚本保存209580AA；新目录只修正测试工程与产品的依赖分类。仅扩展的实际Editor仍不包含AI，AI扩展Editor明确包含AI，实际Player两组合均不包含Editor/GUI/AI/旧桥接。未修改产品代码、编译选项含义或原断言，旧失败不改判。

8个原入口各建独立私有完整runtime/cwd/TEMP/注册，绑定冻结197清单；只在私有注册运行-N/JSON各1，不触碰历史LastTest。原dotnet、60秒、RUN_SERIAL和全CaseHarness顺序保持。选中分支的完整源码/项目/共享harness与原捕获逐字节对应，原生保留129E来源及全651/415树，未改盖当前标签。8份旧日志+每份5类坏输入仅自检报告器B4C62878，历史产品通过计分0。首轮8条真实入口均exit0，但两个AI扩展Editor在cwd新建了NVIDIA Corporation/umdlogs两级空目录，输入文件无增删改，审计失败报告FAED5B8BEB4F6C5FB4EF739910C43BCA6A30BE6E3E383C437F157BDDDA5B2A17保留，完整8目录及差异清单EEEDDB85不变。V2仅在全新AI扩展Editor工作夹具预声明精确两目录，五个严格输入/结果/图/用例审计函数逐字相等，不增加忽略规则。第二轮8/8真实入口通过，累计16次原入口调用；旧失败绝不改判。

Editor16/23完整覆盖空壳/显式装配、内外层持有、原权限批次及Undo、过期事件、四种磁盘/源审阅情形。唯一导出必须保留已审阅before/after字节，而不是后来修改的candidate。AI组合另保留5个实际CPU/DX11宿主日志及8条inner/outer退役诊断，封存不等于自动排空/重试；模拟HTTP仅原测试处理器，无真实模型或用户密钥。各Player原可选组件用例保留默认注册表拒绝未知组件、加载实际生成组件、Null模式1 tick/1对象/零警告错误并确认无Editor依赖；这不是独立Player apphost验收。

测试报告 4CCE481B0D4189D181A5B65D12AF0D32D149C7CF1328884037AA61104608D6EC；extensions-b4ab-second/post-documentation.json登记最终文档及完整历史审计。恢复的两份142字节日志、改写副本、全部历史失败、正式151文件和journal均不变。当前156通过（154原入口+2补充）+24项PS5.1阻塞+17未验收（2原入口+15补充）；完整SceneRendering/Player、补充入口及原PS5.1仍待完成。未部署、未Git发布，M8.7/目标机性能/人工门禁不改判。

## 前一检查点：动画、UI、呈现三个原入口通过（2026-12-04）

当前捕获7a4432c2/source B4AB76CA/manifest C3E89618完整5116输入。三项目完整依赖图各Debug/Release构建，显式本地feed还原后no-restore/no-incremental，六次均0警告0错误；完整产物集合/字节/实际PE配置和依赖闭包核验，未使用整条Build包装，不声称全解决方案或原生重新构建。

| 配置 | 原入口 | 原用例 | 秒数 | 完整产物 / 实际PE |
|---|---|---:|---:|---:|
| Debug | NcmaPoseManagedTests | 121 | 43.3284 | 110 / 28 |
| Debug | NcmaUiTests | 37 | 4.61517 | 166 / 55 |
| Debug | NcmaPresentationTests | 11 | 0.362944 | 106 / 28 |
| Release | NcmaPoseManagedTests | 121 | 1.75086 | 110 / 28 |
| Release | NcmaUiTests | 37 | 4.41165 | 166 / 55 |
| Release | NcmaPresentationTests | 11 | 0.252447 | 106 / 28 |

冻结197清单中精确选择三个原入口，每配置全新私有runtime/cwd/TEMP/单项注册；-N/JSON各1，只在私有注册中运行，不改历史LastTest。原dotnet、60秒、完整CaseHarness及正常GC保持。只重绑定当前程序集、Pose显式仓库夹具根和私有cwd；原生操作数不变。动画23份完整测试/共享harness源码与原121用例清单逐字节对应；UI/呈现完整源码及当下源顺序核对。每配置169 BEGIN/PASS/END与唯一汇总，全部用例执行，不借旧通过加分。

Pose覆盖两份FBX（6骨/5片段与7骨/4片段）原CPU逐值相对/绝对误差断言、时钟提交/回滚/图层/混合/蒙太奇与资源归零。权重16384查询严格0B。32角色x1024骨x8迭代保留原诊断数值与两种不相等合同，明确没有native性能优势结论。每配置9个报告/负例文件，独立顶层配置、嵌套Debug/Release防覆盖报告均留存；代码pin硬链接仅为原合成25字节夹具，不指向用户数据，无清理/重试旧证据。

UI37用例含4个原生入口、16轮图形/文本生命周期。4096次缓存布局、256次独立指针输入保留原0B断言；完整64次输入窗口只承诺原4096B上限，文本输入统计允许非零，不将它们或整个引擎描述成零分配。3份原成本报告、10个唯一私有UI项目（8 authoring/2 canvas）和全部输出保留；不声称人工IME、整图像素质量、目标机FPS。呈现11项为CPU ImGui数据及32轮计时器/窗口生命周期；不是GPU、实际计时精度或人工交互验收。

首次报告器自检B734D8DA因模拟资产记录缺name字段失败，产品测试执行0，原脚本/记录/副本E06C9D28保留。V2只给模拟记录加已有文件名、用新报告副本；原报告断言不动，UI纯报告器仅把PowerShell自动变量名input改为局部pointerCost。六份历史日志及每份五种坏输入自检424B7D37通过，历史产品通过记分0。真实六条原入口本轮只执行一次且全部通过。

原生仍保留129E来源/产品回执，不改盖当前标签；核对10个相关编译单元的源码桥接与MDd/MD、完整651/415原生树，以及系统字体原字节。前后保护此前149项、所有旧失败、恢复日志与改写副本、正式151文件和journal；无用户密钥/模型服务/PS5.1调用、部署或Git发布。build FE557636；test 7461268B1E606415EFB833D95A2075D74E2747367C8E3D6015F79FFE364E340F；post-documentation.json登记文档和最终完整审计。

当前152通过（150原入口+2补充）+24项PS5.1阻塞+21未验收（6原入口+15补充）。继续SceneRendering、Player、4扩展与补充分区；24项PS5.1原宿主全部通过仍为交付前提，M8.7未完成，E5-D性能与人工门禁不改判。

## 前一检查点：启动烟测与实际 DLL 重载三个原入口通过（2026-12-04）

当前捕获7a4432c2/source B4AB76CA/manifest C3E89618完整5116输入核对。复用默认完整依赖图DDD56F56，Debug/Release均0警告0错误；重新检查每配置651产物/273实际PE配置，新增构建0。两个烟测用完整独立NcmaEngine运行时复制，默认无AI/扩展依赖；不读取用户密钥或调用模型。

| 配置 | 原入口 | 秒数 | 结果 |
|---|---|---:|---|
| Debug | NcmaCandidateGraphicsSmoke | 1.48024 | 通过 |
| Debug | NcmaCandidatePresentationSmoke | 0.430398 | 通过 |
| Debug | NcmaGraphicsReloadTests | 1.35256 | 通过 |
| Release | NcmaCandidateGraphicsSmoke | 1.62848 | 通过 |
| Release | NcmaCandidatePresentationSmoke | 0.367385 | 通过 |
| Release | NcmaGraphicsReloadTests | 1.98615 | 通过 |

首轮预检06DA5083在测试启动前拒绝：原CTest TIMEOUT是Double，辅助脚本重建为Int32，严格类型比对不一致。EB8C6224完整保留旧脚本、失败回执和私有目录，测试执行0。V2只沿用原属性类型，数值仍为原30/60秒；全新六组私有目录，旧失败不改判。

第二次启动前拒绝925FEF01同样执行0项：系统字体msyh.ttc有两个Windows硬链接，源码捕获器正确拒绝。诊断5DA36A30保留六个未运行目录与所有旧辅助脚本，逐个确认仅字体触发该拒绝。V3保持捕获器硬链接规则不变，仅对原系统字体使用受检祖先句柄及FileShare.Read只读文件句柄，锁住写入/删除并核验19704352字节和原SHA；不改字体/链接/ACL或产品测试，第三轮使用全新六个目录。

第三轮6个原入口均exit0，但外围审计把目录记录对象当路径比较且漏掉根标记点，6项不计通过、全部旧输入/输出及失败保留。V4只读取目录记录.path并验证根标记；完整身份快照核验仍保留，未增加输出豁免。报告器先用六份旧完整日志及每份五类反例通过自检2D3F5350，仅代表报告器验收。第4轮用全新六个目录重新执行，累计12次原产品调用，矩阵仅新增3项。

原冻结197项中精确选择3项，每配置私有单入口注册，-N/JSON各1，无缺依赖跳过。烟测仍为原dotnet入口，仅重绑定当前程序集与私有cwd/TEMP；不是独立Editor apphost验收。原生重载保持原实际EXE、四DLL及字体操作数，不换宿主。CPU30秒，其余60秒，正常GC和原断言不变。完整LastTest日志/实际命令/终态JUnit逐项核对，报告器拒绝空、重复、截断、错误计数、额外失败五类坏证据。

DX11 reference及CPU GUI各8帧，成功终态resources released；私有日志只含同一关联ID的初始化和首帧两条info，运行时输入完整集合/字节不变。TEMP是明确的输出通道，保全全目录，并只接受原应用日志与已知空NVIDIA目录，不忽略历史日志。原生每配置3轮真实FreeLibrary+GetModuleHandle验证四DLL已卸载；新API拒绝全部旧句柄、64x64精确清屏回读/API0错误0警告依原测试成立。不宣称整机性能、人工UI或一般任意插件热重载能力。

保留原生129E来源和构建回执，检查GraphicsReloadTests.cpp编译单元MDd/MD、当前与原捕获测试源/字体原字节、原生651/415全树，不重盖当前源码标签。前后完整保护146历史、所有失败版本、两份已恢复LastTest与改写副本、正式151文件/journal。test-result SHA 0ADF0E5DCE5F9AB718A077A32728E9ECDB711AF8EC32EF3AB2DA5962A4BE969C；post-documentation.json记录最终审计与文档哈希。无产品源码/断言修改，无部署/提交/推送。

当前149通过（147原入口+2补充）+24项PS5.1阻塞+24未验收（9原入口+15补充）。继续Pose/UI/Presentation、SceneRendering、Player、4扩展及补充分区。24项PS5.1未通过，不改变安全策略或替换宿主；M8.7未完成。

## 前一检查点：workflow 十六个原入口通过（2026-12-04）

当前捕获7a4432c2/source B4AB76CA/manifest C3E89618，完整5116输入身份核对。复用 ui-widget-identity-fix-first/default-graph/result.json（SHA DDD56F56）双配置完整默认Services.Tests依赖图；原显式离线还原、无隐式还原的构建均0警告0错误，本轮新增构建0。每配置完整651产物和273实际PE配置核验，不把旧构建当作新构建。

来自冻结197清单的16个原入口，各配置全新16组私有工作/runtime/MCP/sample/8脚本、独立TEMP/cwd和单入口CTest注册。只重绑定测试程序集、夹具根和私有cwd；原生操作数、原dotnet、RUN_SERIAL、13项30秒/3项180秒和正常GC不变。-N/JSON只在新注册目录执行，每组1项；不写历史LastTest.log。缺依赖不得跳过。

| 配置 | 原入口 | 原用例数 | 秒数 | 结果 |
|---|---|---:|---:|---|
| Debug | Contracts | 8 | 0.300594 | 通过 |
| Debug | Lifecycle | 15 | 0.1538 | 通过 |
| Debug | Output | 10 | 0.251197 | 通过 |
| Debug | Toolchain | 11 | 0.257064 | 通过 |
| Debug | Observation | 8 | 0.202202 | 通过 |
| Debug | ManagedClosure | 5 | 0.163366 | 通过 |
| Debug | Staging | 5 | 0.152661 | 通过 |
| Debug | Native | 7 | 0.199633 | 通过 |
| Debug | CaptureContracts | 4 | 0.173875 | 通过 |
| Debug | SourceCreationContracts | 21 | 0.430073 | 通过 |
| Debug | Restore | 15 | 0.36282 | 通过 |
| Debug | Offline | 11 | 0.968519 | 通过 |
| Debug | SdkInputContracts | 5 | 0.103574 | 通过 |
| Debug | OriginalHost | 14 | 18.1917 | 通过 |
| Debug | ContinuationHost | 29 | 3.88516 | 通过 |
| Debug | DomainSourceHost | 12 | 5.94718 | 通过 |
| Release | Contracts | 8 | 0.146962 | 通过 |
| Release | Lifecycle | 15 | 0.145382 | 通过 |
| Release | Output | 10 | 0.244617 | 通过 |
| Release | Toolchain | 11 | 0.259142 | 通过 |
| Release | Observation | 8 | 0.188884 | 通过 |
| Release | ManagedClosure | 5 | 0.153814 | 通过 |
| Release | Staging | 5 | 0.140138 | 通过 |
| Release | Native | 7 | 0.192068 | 通过 |
| Release | CaptureContracts | 4 | 0.154781 | 通过 |
| Release | SourceCreationContracts | 21 | 0.413988 | 通过 |
| Release | Restore | 15 | 0.358899 | 通过 |
| Release | Offline | 11 | 0.925624 | 通过 |
| Release | SdkInputContracts | 5 | 0.104943 | 通过 |
| Release | OriginalHost | 14 | 17.8979 | 通过 |
| Release | ContinuationHost | 29 | 3.90648 | 通过 |
| Release | DomainSourceHost | 12 | 5.91035 | 通过 |

每配置180个原用例：10个契约入口94、3个准备入口31、3个宿主入口55。对当前Program选择器、完整Workflow相关源文件及共享夹具做原字节桥接；历史日志只提供不变的预期名称/顺序，历史通过记分为0。逐项核对新执行的BEGIN/PASS/END、完整LastTest.log、终态JUnit、实际命令和原超时。报告器预检32份历史日志并拒绝每份5类坏输入，仅作为报告器自检，非产品通过。

Observation外层8项均通过；原内层故障注入固定8项7通过1失败，核对精确失败名称/异常类型、全部后续用例及顺序，不改判或忽略任意失败。其他入口拒绝任何额外FAIL或汇总。各harness保留跑完所有case再汇总行为。

真实MCP子进程覆盖独立审批、有限修复、撤销/过期/修订冲突、不可反向继承旧权限、原Commit/Undo及UI文件事务。OriginalHost保留实际DX11/ImGui2帧、1280x720 BMP、验证0警告0错误和原文档/历史不变断言；核验BMP尺寸/字节，不额外声称像素质量、物理输入或人工验收。13个契约/准备与Continuation的合成执行不算真实SDK/原生构建，不调用真实模型/用户密钥/PS5.1，不替代独立产品apphost和E5-D性能验收。

原生保留129E来源/构建身份，未重盖B4标签。完整保护此前130项历史、首轮失败、两份恢复日志与改写副本、当前运行输入和全部本轮输出、原生651/415文件、正式151文件及journal。test-result SHA EAAE746143E2132444A796DA069CEEB465BE1ED9179BAB4E52C708E422977968；post-documentation.json绑定文档与最终审计。正式EXEF60240AE/journal6FD35018不变，未部署、提交或推送。

首轮32条原入口退出码均0，但OriginalHost双配置的外围审计遗漏正常out/sessions输出，保留两项失败回执623B7D03。98个原输入文件集合/字节均不变；仅多一个审计目录与一个两行日志。精确保全E299A45D保留全部32组原输出、输入和失败状态，不改判旧失败。V2使用全新32组夹具，启动前创建并纳入空out/sessions，仅允许OriginalHost生成一个audit-UUID.jsonl；逐项验证18个字段、同一instance/connection/session/requestId、先permission_denied再trusted_editor_ui独立批准后ok、修订0至1、精确两条和无额外文件/子目录。该日志是明确受检输出通道，不是宽泛忽略目录。其余输入/原测试断言/超时不变，原历史LastTest.log没有任何例外。两轮共64条原入口执行；矩阵只增加16项。

当前146通过（144原入口+2补充）+24项PS5.1阻塞+27未验收（12原入口+15补充）。继续产品原入口与补充分区；全部24项PS5.1原宿主通过仍是交付前提，M8.7未完成。

## 前一检查点：AIEditor 五个原入口通过（2026-12-04）

当前捕获 7a4432c2 / B4AB76CA / C3E89618 经完整源身份检查。NcmaEnableAI=true、NcmaEnableExtensions=false 的完整 Editor.Services.Tests 依赖图（含实际 Editor、MCP、Gameplay）Debug/Release 分别约 90.67/89.99 秒，均 0 警告、0 错误。使用现有受检本地 feed 显式离线还原，再 --no-restore --no-incremental 构建，不是全解决方案重建。build-result SHA C206BAB5。

五个原入口来自冻结197清单，各自私有 CTest -N/JSON 为1项，原 dotnet、RUN_SERIAL、60秒和正常GC保留。独立工作目录复制当前 runtime/MCP/sample，逐项验证 deps 闭包、实际 PE 配置及源字节；缺依赖不得跳过。原生插件保留129E源码/原构建身份，完整原生插件产物集及配置/编译记录核验，不把旧插件重新盖章为B4构建。

| 配置 | 原入口 | 用例数 | 秒数 | 结果 |
|---|---|---:|---:|---|
| Debug | Presenter | 8 | 0.753878 | 通过 |
| Debug | Credentials | 6 | 0.209723 | 通过 |
| Debug | HostLifetime | 9 | 2.07666 | 通过 |
| Debug | DomainPresenter | 9 | 3.45835 | 通过 |
| Debug | OfflineHost | 4 | 1.59707 | 通过 |
| Release | Presenter | 8 | 0.558786 | 通过 |
| Release | Credentials | 6 | 0.205536 | 通过 |
| Release | HostLifetime | 9 | 1.54145 | 通过 |
| Release | DomainPresenter | 9 | 3.3 | 通过 |
| Release | OfflineHost | 4 | 1.33422 | 通过 |

每配置36个原用例：Presenter8、Credentials6、HostLifetime9、DomainPresenter9、OfflineHost4。逐项核对完整 BEGIN/PASS/END、源码展开名称/顺序、唯一汇总及 JUnit；报告器拒绝空、重复、截断、缺项、错误汇总五类坏证据。

实际 CandidatePresentation CPU/DX11 路径覆盖所有者线程限制、未完成AI请求关闭保留、禁止恢复帧、显式排空后释放、原循环测量封存。UI/动画/元数据 presenter 使用真实审批事件与原 Commit/Undo/Redo，动画夹具运行真实 MCP 子进程。凭据测试替换原生边界，只使用合成字符串/内存；HTTP使用原测试处理器，不调用真实模型、不弹真实凭据窗、不读取用户密钥。

OfflineHost 使用未替换的生产AI初始化但不发起请求，四种 CPU/DX11 与未配置/已配置未连接组合各10帧，保留 Play推进、编辑字节隔离、历史往返、幂等关闭和资源释放断言。实际记录 managed HTTP/socket/DNS EventSource 事件为0；不是操作系统防火墙或全部网络行为证明。测量场景的合成产品输入不执行，不属于E5-D目标机性能验收，也不是独立发布EXE或人工UI验收。

首轮十个原测试退出码均为0，外围严格输入集合审计四项失败：HostLifetime/OfflineHost双配置各新增两个空目录 NVIDIA Corporation 和 NVIDIA Corporation/umdlogs，90个原输入文件集合/字节均不变。仅报告观察，不断言驱动来源。test-result SHA AC3EE8EF 保持失败，原日志/JUnit/完整十组输出保留。首次保全辅助脚本还在PowerShell空数组展开为null处失败；失败记录F9F6B6D3及原脚本保留，修正仅恢复数组类型，未改测试。精确保全回执DDAD9FF4核对所有旧文件/目录身份，没有改判旧失败。

第二轮采用全新十组工作目录，只在四个真实宿主夹具启动前创建并严格纳入上述两个空目录；没有给审计增加忽略项，也没有删除目录、改安全策略、换宿主、抬高超时或更改产品断言。第二轮10/10通过，实际总执行20条原入口；验收矩阵仍只增加五个原入口，不重复计数。preparation-v2 SHA38E7AA3B，test-result-v2 SHA E5271ACA2B7C9FBB20BC0AF572025957F341D70872DCFAD135862F26089EFF2E，post-documentation.json绑定最终文档及复核结果。

完整保护前125项历史、原失败/恢复日志/改写版本、当前新旧运行依赖和字体、原生651/415文件、正式151文件及journal。正式EXEF60240AE/journal6FD35018不变，无部署、提交、推送、模型或密钥访问。

本轮后130通过（128原入口+2补充）+24项PS5.1阻塞+43未验收（28原入口+15补充）。下一步剩余workflow/SDK和产品原入口；24项PS5.1原宿主全通过才可交付，M8.7仍未完成。

## 前一检查点：CodeGen 三个原入口通过（2026-12-04）

当前捕获 7a4432c2 / B4AB76CA / C3E89618 的完整 5116 文件用于本轮。CodeGen.Tests 完整依赖图 Debug/Release 显式离线 restore 后 build --no-restore --no-incremental，均 0 警告、0 错误；不是全解决方案重建。build-result SHA 1E15B716，preparation SHA E1E6D625。

六个独立夹具分别完整复制捕获源码，绑定当前运行时闭包、实际 PE 配置和原冻结 197 项清单。私有 CTest 各 1 项 -N/JSON 就绪检查；没有在历史原生目录运行枚举。默认测试 60 秒；Build/Publish 原外层 3600 秒、子编译 180 秒及输出收尾 10 秒均不变，非临时抬高超时。

| 配置 | 原入口模式 | 秒数 | 结果 |
|---|---|---:|---|
| Debug | default | 7.24022 | 通过 |
| Debug | build | 92.8884 | 通过 |
| Debug | publish | 82.2168 | 通过 |
| Release | default | 6.54298 | 通过 |
| Release | build | 74.2886 | 通过 |
| Release | publish | 81.4347 | 通过 |

默认每配置 26/26，包含 5 个畸形身份清单、14 个模块参数/归属/provider 样本和 10 对生成器/运行时拒绝观察。原字段差分遍历全部 managed 产品源并覆盖可选 sample-tag，逐项核对字段 id/顺序/kind/flags。

BuildContracts 每配置实际完成 17 条命令：SDK 版本查询加 16 条构建/发布命令。涵盖干净/无变更/编辑/独立重建、删除与恢复声明、局部和引用程序集冲突、移除引用后强制重编译、恢复引用以及编译器运行/发布泄漏。4 个预期失败保持非零退出及 NCMA007/NCMADEP001/NCMADEP002；没有把负例错误宣称为零错误构建。PublishContracts 每配置实际发布 Editor 和 Player 两个产品，并扫描全部发布程序集/依赖闭包无 Roslyn 泄漏，未启动这些 apphost。

构建测试保留其原 MSBuild restore 行为，但通过记录的进程环境强制单一离线 NuGet 配置、本地 feed、独立 packages/http/home。逐个实际 project.assets.json 及 nupkg 哈希复核，无用户源/网络/额外回退。引擎源码与生成配方文件句柄持续锁定；配方只更改物理源根和备用输出目录，反向规范化 XML 与原配方相等，动态 Fixture 源码及编辑历史由原测试另行生成、留证。当前选择 SDK 9.0.315，不是把仓库重新钉 SDK，也不等于 SDK8/VS 全框架宿主矩阵或 hermetic SDK 验收。

首次 Test.ps1 在构造启动器时引用旧全局上下文而失败，0 测试，test-result.json SHA D7DF96EE、execution-plan.json SHA 190C9401 和原脚本均保留。TestV2 仅显式绑定私有 CTest/cwd，保留原宿主、参数、超时、环境白名单和全部断言。原三入口这次各配置只实际执行一次。完整日志/JUnit、原17命令日志/binlog、生成历史、发布审计、六组输出和报告负例控制均保留。

test-result-v2 SHA 66811984271733A40F85A3D05E911F184AC7A5D14CBE31EC229BA297F27F1C93；post-documentation.json 记录独立复核和文档哈希。保护前122项完整证据及历史失败、两份精确恢复日志与改写副本、原生651/415文件、正式151文件及journal；EXEF60240AE/journal6FD35018不变。无模型调用、密钥访问、安全策略变更、部署、提交或推送。

仅增加三个原入口：125 通过（123 原入口+2 补充）+24 项 PS5.1 阻塞+48 未验收（33 原入口+15 补充）。其余 SDK/AIEditor/workflow/产品入口仍须执行，24 项 PS5.1 原宿主全通过才可交付；M8.7 未完成，E5-D 目标机性能不在本轮结论内。

## 前一检查点：独立客户端原迁移门禁通过（2026-12-03）

当前7a4432c2/B4AB76CA/C3E89618捕获的5116文件已完整复制到新独立工作区out/verification/m8-7/mcb4，私有捕获5ba44616/69372894。源文件集合、内容逐项相同，只机械重定向生成编译配方中的绝对路径；反向规范化后与原配方C46F4E69逐字节匹配。新捕获身份独立记录，不改写旧回执，不把旧129E包重新标为当前。

使用原Prepare-PackageDependencies的modules范围，每配置两个明确离线任务，再以原参数执行完整Grpc.Tests依赖图build --no-restore --no-incremental、原Package-ModuleClient发布。Debug/Release完整图均0警告/0错误，两个新库包各22文件/7DLL，实际PE配置和原依赖归档/许可证闭包检查保留。只生成新私有索引，没有替换固定索引、默认Editor/Player或正式安装；不是全解决方案重建。

| 配置 | 完整图构建秒数 | 原测试秒数 | 原检查数 | 实际请求 | 结果 |
|---|---:|---:|---:|---:|---|
| Debug | 8.9395305 | 9.67459 | 1174 | 192 | 通过 |
| Release | 8.5823577 | 9.29429 | 1174 | 192 | 通过 |

原NcmaModuleTests.RelocatedClient在两配置各执行一次：原dotnet宿主、RUN_SERIAL、180秒、正常GC、全部断言不变。新私有CTest各1条-N/JSON来自冻结197清单，明确映射当前捕获、新Python回执、独立runtime/cwd/TEMP；旧原生目录没有枚举。核对真实命令、JUnit终态与完整LastTest.log，没有缺依赖跳过或宿主替换。

每配置1174检查含1154产品检查。完整发布包迁移到Unicode目录后，源包22文件、Python源码/grpc入口/venv及base解释器共26文件独占锁定；隔离ALC实际加载7个迁移程序集并逐项核对路径/哈希，禁止从测试程序集、默认ALC或NuGet回退。原16个负例（7个缺依赖、7个内容损坏、清单改动、额外文件）完整留证，逐个核对变化范围。

真实复制Python工作进程完成3组不同载荷、每组64次，共192次本机TLS/gRPC请求；原响应摘要、UTF8字节、单次消费、正常关闭及资源释放断言不变。启动/往返分位数/工作集/owner分配报告保持原限制：包含轮询与测试开销，不含全部后台/worker分配，不是E5-D目标机FPS、0B或全链性能验收，没有模型推理或用户密钥。

Python通过原离线准备流程从现有受检runtime与wheel生成，环境回执17884C39、输入回执E4F928DF；四份worker源码单独回执绑定，不声称包含于C#源码捕获。每配置新增一个owned-worker和一个relocated-client，共四轮输出全部保留，原156轮worker输出与NoPython四轮不变。

preparation SHA34DD5704，test-result SHA B4328AE29C15F83C1EB99B8FD927E5087170B36031E97112386979F5E7429543，post-documentation.json记录独立复核和文档更新。完整源码/配方/依赖缓存/新旧包/运行时/负例/历史失败、恢复的两份日志与改写版本、原生651/415文件、正式151文件及journal继续核对。正式EXEF60240AE/journal6FD35018不变，无安全策略改动、部署、提交或推送。

本轮只增加RelocatedClient一个原入口：122通过（120原入口2补充）+24项PS5.1阻塞+51未验收（36原入口15补充）。当前CodeGen/SDK、AIEditor/workflow和剩余产品入口仍需完成；24项PS5.1原宿主全通过才交付，M8.7仍未完成。

## 前一检查点：无Python默认产品原入口通过（2026-12-03）

沿用当前7a4432c2/B4AB76CA/C3E89618已构建的Ncma.Modules.Grpc.Tests完整Debug/Release依赖图（F3F1DF33）；重新核对全文件及实际PE配置。本轮新构建、新发布均为0。默认Editor/Null产品源自独立发布捕获ECA85C45，5116文件集合/内容与当前B4AB捕获完全相同，绝对路径规范化后的编译配方一致；保留两份捕获的不同身份，不重写来源标签。

| 配置 | 范围 | 秒数 | 原检查数 | 实际apphost调用 | 结果 |
|---|---|---:|---:|---:|---|
| Debug | 完整原入口 | 6.88178 | 613 | 3 | 通过 |
| Debug | NonApphost补充 | 4.45601 | 609 | 0 | 通过 |
| Release | 完整原入口 | 6.80495 | 613 | 3 | 通过 |
| Release | NonApphost补充 | 4.39096 | 609 | 0 | 通过 |

完整原入口每配置613检查：实际启动NcmaEngine.exe --validate-package、--smoke-test，以及NcmaPlayer.exe --headless --ticks 2，三份实际日志、Null exitCode=0/tick=2/modules空列表逐项复核。独占锁住新私有环境的venv与base两个已知Python解释器；最小PATH/用户数据环境、源包与Unicode迁移副本完整清单和依赖排除断言不变。此结论不是“机器上不存在其他Python”的证明。

NonApphost补充每配置609检查，三条明确deferred(user)边界和originalSuiteAccepted=false保留；没有启动实际apphost，不能替代完整原入口。四次均保留原dotnet宿主、RUN_SERIAL、180秒入口超时与30秒子进程上限、正常GC、全部断言，无缺依赖跳过。新私有CTest各1条-N/JSON绑定冻结197清单，旧原生目录未枚举。

独立工作区out/verification/m8-7/npb4通过原New-PythonWorkerInputs/New-PythonWorkerEnvironment，从原受检Python副本与两份wheel进行新离线准备；环境回执5C566B6B、输入回执A4447FCA。没有联网下载、改旧环境、重写固定索引或安装正式产品。4份worker来源独立回执，不假称包含于当前C#源码捕获。新四轮产品输出与完整Python/产品/运行时均保留。

首次准备前审计37B55A82因传入混合路径分隔符失败，零测试/未创建私有工作区；V2只做GetFullPath后传给原审计器。首次测试预检E8324DEF因参数名碰到PowerShell自动变量input失败，零测试；对照证明枚举器与正常命名参数的差异，AuditV2仅改参数名。旧脚本和失败记录完整保留，没有把失败改判通过；产品和原测试源码均未修改。

首次文档汇总42DC96F8在三条精确矩阵补丁后停止：末项计数字段没有逗号，原整行锚点拒绝。V2完整备份中间矩阵2D227C77，逐项验证仅两条状态和一个计数已变化，再完成剩余补丁；旧汇总失败/补丁记录不改写，未重新运行测试。

test-result-v2 SHA 3F7D0EAEF07D2638DB5B1B5EA4A254BCC0A0CA25C87B07047EC35FB310536C2C；preparation-v2 SHA457DC0D4，post-documentation-v2.json记录再次逐项审计和文档更新。原156轮Python输出、前119项证据、两份恢复日志/改写版本、原生651/415文件、正式151文件及journal保持不变；EXEF60240AE/journal6FD35018。没有模型/密钥访问、安全策略修改、部署或Git写入。

矩阵只新增1个原入口与1个补充入口：121通过（119原入口2补充）+24项PS5.1阻塞+52未验收（37原入口15补充）。RelocatedClient、SDK及其余AIEditor/workflow/产品入口仍需验收；24项PS5.1必须原宿主全部通过才交付，M8.7未完成。

## 前一检查点：真实Python与gRPC原门禁通过（2026-12-03）

沿用当前7a4432c2/B4AB76CA/C3E89618捕获副本已构建的Ncma.Modules.Grpc.Tests完整Debug/Release依赖图，来源module-contracts-b4ab-first/build-result SHA F3F1DF337F649F1F59C1D51E90CBFD648E3F0D41B317F8134DFEDF5C5F4B2B65。重新核对完整产物集与实际PE配置，原显式离线restore/no-restore/no-incremental、0警告/0错误证据保持；本轮新构建0，不重印旧产物的来源标签。

| 配置 | 原入口秒数 | 外层 + 嵌套用例 | 结果 |
|---|---:|---:|---|
| Debug | 41.2238 | 9 + 6 | 通过 |
| Release | 40.7261 | 9 + 6 | 通过 |

两次均为完整原NcmaModuleTests.Grpc，一次运行，保留原dotnet、RUN_SERIAL、300秒超时、正常GC和全部断言。冻结197清单中的来源路径由旧129E明确映射当前B4AB捕获根，运行时与TEMP/TMP/cwd放在新私有目录；仅在新私有CTest目录-N/JSON，旧原生目录不再枚举。实际命令/cwd、完整BEGIN/PASS/END及汇总、JUnit终态逐项复核。

真实Python3.12隔离环境65e54d51的准备回执B17D3FCC、输入回执907417F8与完整环境/输入文件集合在前后均一致。四份工作源码在受检副本和当前工作区逐字节核对，当前C#捕获本身不包含Python，这两类来源分开标注，不声称同一次全仓库冻结。没有安装依赖、联网下载、改动虚拟环境或降低文件身份检查。

9个外层用例为准备输入契约、身份认证、协议拒绝、工作持有、畸形回复、真实worker、owned host、安装拒绝、host故障；嵌套6例继续验证准备必需、精确根/独占锁、运行后修改字节、新增源码、回执重复字段以及外部解释器替换拒绝。原六份断言汇总分别4295、46、211、44、16、12条，不据此推断未单独打印的检查数量。

实际覆盖TLS认证及证书钉住、原始协议拒绝后的继续健康、取消后的worker持有、严格回复上下文、独立进程Unicode结果、授权安装锁、精确测试进程崩溃、显式新实例重启、不重放旧请求、EOF正常关闭、失败持有与原显式恢复、启动超时/输出/PID/断连/context负例。故障注入只针对原fixture自身核对身份的进程；没有对其他进程发终止命令。无模型推理、用户凭据、World写入、人工服务或目标机性能验收。

每配置新增2个owned-worker、1个installation-refusal、0个relocated-client、6个python-routing-contracts，共9轮；双配置18轮全部保留。加原138轮共156轮逐目录核对字节/目录身份与集合，不清理失败证据。原生651/415文件、两份恢复日志、改写版本、历史失败及正式151文件继续通过完整保护链；EXE F60240AE/journal6FD35018不变。

证据out/verification/m8-7/grpc-b4ab-first，test-result SHA 9A68F45000580D4356E1AEA250AB6AA0A6863E225FCFABA6EFD797D082ABF701，post-documentation.json独立记录最终审计；无新构建、源码修改、部署、提交、推送或安全策略变更。矩阵只新增此原入口：119通过（118原入口1补充）+24项PS5.1阻塞+54未验收（38原入口16补充）。NoPythonProducts、RelocatedClient、SDK和其余产品门禁仍未由本结果验收；24项PS5.1须原宿主全通过才交付，M8.7未完成。

## 前一检查点：模块与AI契约通过（2026-12-03）

继续7a4432c2／B4AB76CA／C3E89618捕获副本，不修改产品或测试代码。三个测试项目各自显式离线restore、独立缓存和输出，再以no-restore/no-incremental构建完整依赖图；逐份核对Ncma程序集真实PE配置。不属于全解决方案、原生重建或发布包重建。

| 配置 | 完整直接依赖图 | 还原+构建秒数 | 警告 / 错误 |
|---|---|---:|---|
| Debug | Ncma.Modules.Tests | 10.37 | 0 / 0 |
| Debug | Ncma.AI.Tests | 76.43 | 0 / 0 |
| Debug | Ncma.Modules.Grpc.Tests | 12.02 | 0 / 0 |
| Release | Ncma.Modules.Tests | 9.51 | 0 / 0 |
| Release | Ncma.AI.Tests | 75.63 | 0 / 0 |
| Release | Ncma.Modules.Grpc.Tests | 12.21 | 0 / 0 |

| 配置 | 冻结清单入口 | 具名用例 | 秒数 | 结果 |
|---|---|---:|---:|---|
| Debug | NcmaModuleTests | 18 | 0.995679 | 通过 |
| Debug | NcmaModuleTests.AIContracts | 249 | 6.54883 | 通过 |
| Debug | NcmaModuleTests.ApphostPartitionContracts | 10 | 0.0808736 | 通过 |
| Release | NcmaModuleTests | 18 | 0.877892 | 通过 |
| Release | NcmaModuleTests.AIContracts | 249 | 6.41214 | 通过 |
| Release | NcmaModuleTests.ApphostPartitionContracts | 10 | 0.066795 | 通过 |

两个原入口保留60秒超时，分区补充入口保留30秒超时，全部原dotnet参数、正常GC、原断言及all-case失败汇总不变。每配置独立完整runtime、TEMP/TMP、cwd；仅在新私有注册表执行CTest-N/JSON，精确绑定冻结197清单中的三项，不枚举历史目录。全部554条BEGIN/PASS/END及六个原汇总、实际命令/cwd、JUnit终态和完整日志重新核对。

模块18用例涵盖有界负载、后台提议、身份/schema、故障隔离、队列与重复、超时后持有、取消、旧结果、单次交付、stop/drain、owner线程、生命周期预算、authoring v2及剩余预算。AI249用例包含连接池、响应池、诊断、审批撤销、场景/动画/UI草稿、测量与候选链等；另验证每配置8条M87-JOINT场景/UI证据，成功必须有原提交回执且字节改变，拒绝必须无回执且字节不变。HTTP真实回环仅用本机fixture；远程服务使用假传输/测试密钥，无真实模型或用户凭据访问。

分区10用例属于supplemental-not-substitute，仅证明默认执行原回调、异常身份、封闭三边界、完整/重复检查、隔离及失败后继续；不授予NoPythonProducts完整apphost、Python工作进程、真实服务、人工UI或性能通过。原完整NoPythonProducts/Grpc/RelocatedClient仍待运行。

首次报告器自检因对原返回数组再次使用数组子表达式而失败：1个嵌套数组而非18个名字，产品测试执行数0，failure SHA9FD34794/protectedfalse及原脚本全部保留。V2只移除报告器这一层包装，实际记录1vs18及逐项相等，四个报告负例（缺PASS、缺断言汇总、重复汇总、截断）仍拒绝；不修弱原产品测试，不把旧失败改判通过。

V2脚本末行控制台标签仍打印原失败报告的哈希；该标签不作为验收输入。本次独立读取并钉住实际test-result-v2.json SHA FFCE2A23747FC3FE246B900557B16F0BD8A4F9181B7F9F7A9034FE906F7FFFB1，首次失败9FD34794仍保持失败；未改写已执行脚本或重跑产品测试。

完整当前/原捕获46份用例与TestSupport文件字节一致，六个构建图、六份私有运行闭包、所有保留输出和既有115项证据重新核对。原651/415原生完整清单及两份恢复日志无例外，改写版本/失败记录保留。证据out/verification/m8-7/module-contracts-b4ab-first；build-result SHA F3F1DF337F649F1F59C1D51E90CBFD648E3F0D41B317F8134DFEDF5C5F4B2B65；test-result-v2 SHA FFCE2A23747FC3FE246B900557B16F0BD8A4F9181B7F9F7A9034FE906F7FFFB1；post-documentation.json另记最终保护审计。

矩阵118通过（117原入口1补充）+24强制PS5.1阻塞+55未验收（39原入口16补充）。正式151文件EXE F60240AE/journal6FD35018不变；无安全策略、部署、Git、模型或密钥变更。下一步真实模块进程/产品闭包及SDK、AIEditor、workflow原门禁。24项PS5.1必须原宿主全部通过才交付，M8.7未结束。

## 前一检查点：全部32项gameplay原入口通过（2026-12-03）

继续7a4432c2／B4AB76CA／C3E89618捕获副本；无产品或测试源码修改。Ncma.Gameplay.Tests两配置各自显式离线restore、独立输出及缓存，再no-restore/no-incremental完整依赖图构建，核对每份Ncma程序集真实PE配置和完整文件集。不是全解决方案、原生或产品发布重建。

| 配置 | 还原+构建秒数 | 警告 / 错误 |
|---|---:|---|
| Debug | 22.88 | 0 / 0 |
| Release | 22 | 0 / 0 |

| 原始group | Debug秒数 | Release秒数 | 结果 |
|---|---:|---:|---|
| Core | 0.672871 | 0.525416 | 通过 / 通过 |
| Schedule | 0.31941 | 0.328019 | 通过 / 通过 |
| Recovery | 4.80987 | 4.7978 | 通过 / 通过 |
| SimulationCosts | 0.210977 | 0.200314 | 通过 / 通过 |
| IncrementalGameplay | 0.772627 | 0.763274 | 通过 / 通过 |
| IncrementalCommit | 0.32421 | 0.29495 | 通过 / 通过 |
| StructuralBatch | 0.481953 | 0.462431 | 通过 / 通过 |
| Movement | 0.593179 | 0.529398 | 通过 / 通过 |
| Ui | 0.282216 | 0.274925 | 通过 / 通过 |
| Harness | 0.0924954 | 0.098214 | 通过 / 通过 |
| Baseline | 0.337454 | 0.347371 | 通过 / 通过 |
| ReadBaseline | 0.332527 | 0.313123 | 通过 / 通过 |
| MemoryV2 | 0.0940354 | 0.0940574 | 通过 / 通过 |
| BaselineV2 | 0.351849 | 0.332915 | 通过 / 通过 |
| ReadBaselineV2 | 0.338359 | 0.317032 | 通过 / 通过 |
| DenseDiagnostics | 0.231723 | 0.237144 | 通过 / 通过 |
| ReadDiagnostics | 0.316437 | 0.283261 | 通过 / 通过 |
| Joint.100.none | 0.347092 | 0.343722 | 通过 / 通过 |
| Joint.100.sparse | 0.353146 | 0.35348 | 通过 / 通过 |
| Joint.100.full | 0.378708 | 0.362033 | 通过 / 通过 |
| Joint.100.membership | 0.380637 | 0.340069 | 通过 / 通过 |
| Joint.100.replace | 0.380329 | 0.359849 | 通过 / 通过 |
| Joint.1000.none | 1.05423 | 1.06004 | 通过 / 通过 |
| Joint.1000.sparse | 1.06054 | 1.04647 | 通过 / 通过 |
| Joint.1000.full | 1.15808 | 1.14424 | 通过 / 通过 |
| Joint.1000.membership | 1.09377 | 1.04961 | 通过 / 通过 |
| Joint.1000.replace | 1.075 | 1.10437 | 通过 / 通过 |
| Joint.4096.none | 2.54913 | 3.24069 | 通过 / 通过 |
| Joint.4096.sparse | 2.55043 | 3.21119 | 通过 / 通过 |
| Joint.4096.full | 2.90681 | 3.54611 | 通过 / 通过 |
| Joint.4096.membership | 2.54116 | 3.24716 | 通过 / 通过 |
| Joint.4096.replace | 2.96169 | 3.26365 | 通过 / 通过 |

每配置一次串行运行全部32原始入口，每项原dotnet宿主、--group参数和30秒超时不变，缺依赖不跳过。新私有CTest-N/JSON精确对应冻结197中的全部32个gameplay名称；每入口独立完整runtime/TEMP/TMP/cwd，分段apply_patch生成新注册表（每段不超过12000字符），不枚举或改写历史原生目录。全64项原JUnit终态通过，实际命令/cwd、完整逐项输出、BEGIN/PASS/END及汇总均重新核对；报告缺场景汇总/缺PASS/重复汇总/截断四负例拒绝。

核心十组内161条具名用例：Core53、Schedule6、Recovery2、IncrementalGameplay3、IncrementalCommit12、StructuralBatch26、Movement38、Ui18、Harness路由3；SimulationCosts另22条串行检查。保留Play生命周期、热重载、事务隔离、结构回执、调度发布、超时worker退役与继续会话、失败后资源持有/显式回收等原断言。Harness原注入两次失败仍跑到最后并保留cleanup的自校验不变；只新增原路由夹具的五个空目录，完整原输入文件/目录身份不变，未清理保留输出。

另22组共83条基准/联合场景检查：Baseline11、ReadBaseline9、MemoryV2 6、BaselineV2 11、ReadBaselineV2 9、DenseDiagnostics2、ReadDiagnostics20，以及3对象规模×5负载共15联合场景。联合场景覆盖100/1000/4096对象的none/sparse/full/membership/replace，验证四次稳定步骤不复制完整World/Scene快照、组件编码量、查询/检查分页/渲染视图/codec一致及编辑模型不变。源码保留原顺序和断言，串行检查若失败不会据部分输出宣称后续已运行。

全部采用原正常GC，无新增NoGCRegion；无--benchmark、--pressure-benchmark或显式测量开关，基准输出measured=false，未交付原始正式性能样本。此结果不是目标机FPS、全帧0B、正式E5-D、真实Jolt移动、物理UI输入、GPU或设备故障验收。Movement仍为确定性fake，UI仅逻辑与隔离，不混入相邻原生物理/GPU门禁的结论。

当前/原捕获的全部29份gameplay和TestSupport文件逐字节一致，历史report纯函数只用于解析，不借用旧成绩或执行旧Common重置捕获身份。完整构建图、64份运行闭包及输出、旧83项证据和原两份恢复日志重新核对，651/415原生文件无例外。先前ITI预检失败DCFD1545和系统依赖V2诊断、改写日志备份/失败记录全部保留。

证据out/verification/m8-7/gameplay-b4ab-first，build-result SHA 0243F86E84A97F5F4CCF840A6CE7C3B8380D6BB6984D9D457AA9DD32ADF55D65，test-result SHA E39AF66904713513A01121E6EC318FE9352430E68DB22FC906F36DB3E9F636A9，post-documentation.json记录最终保护链审计。矩阵仅32项gameplay转通过：115通过+24强制PS5.1阻塞+58未验收（41原入口17补充）。正式151文件EXE F60240AE/journal6FD35018不变，无模型/密钥/安全策略/部署/Git写入。下一步模块、SDK、AI/workflow及产品原入口；M8.7仍未完成。

## 前一检查点：FBX导入、编辑器传输与互操作原入口通过（2026-12-03）

继续7a4432c2／B4AB76CA／C3E89618当前捕获副本，无产品或测试源码改动。三个测试项目分别显式离线restore、独立输出及缓存，再no-restore/no-incremental完整依赖图构建；所有实际Ncma程序集配置和完整文件集核对。非全解决方案、原生或发布重建。

| 配置 | 完整直接依赖图 | 还原+构建秒数 | 警告 / 错误 |
|---|---|---:|---|
| Debug | Ncma.Asset.Import.Tests | 86.85 | 0 / 0 |
| Debug | Ncma.Editor.Transport.Tests | 25.09 | 0 / 0 |
| Debug | Ncma.Interop.Tests | 11.77 | 0 / 0 |
| Release | Ncma.Asset.Import.Tests | 84.01 | 0 / 0 |
| Release | Ncma.Editor.Transport.Tests | 23.01 | 0 / 0 |
| Release | Ncma.Interop.Tests | 10.07 | 0 / 0 |

| 配置 | 原入口 | 秒数 | 结果 |
|---|---|---:|---|
| Debug | NcmaAssetImportTests | 17.0778 | 通过 |
| Debug | NcmaEditorTransportTests | 15.1649 | 通过 |
| Debug | NcmaInteropTests | 0.175774 | 通过 |
| Release | NcmaAssetImportTests | 13.1 | 通过 |
| Release | NcmaEditorTransportTests | 15.2356 | 通过 |
| Release | NcmaInteropTests | 0.143034 | 通过 |

每个入口/config仅执行一次，保持原dotnet、120/30/30秒、正常GC和原断言；每配置26+8+11=45条用例全部终态。23份原测试及导入/MCP辅助进程源码与冻结原生捕获登记相同，只沿用名称而不借用旧成绩。所有原清单取自冻结197项；ctest-N和JSON仅针对新私有单入口目录，不再枚举历史原生目录。

导入包含真实ASCII/binary/static FBX、原内核C ABI、独立工作进程及原故障/取消/预算watchdog、完整五种Editor/Player支持包、哈希依赖和拒绝篡改。三个保留夹具根和长路径输出完整保留；仅允许原long-file输出位置变化，不允许任意输入变动。支持包仍保持129E/6C9D收据及完整manifest文件集，未重盖当前B4AB标识。

传输包含真实仅当前用户私有pipe DACL、owner-thread配对、审批/撤销/历史/并发、两个MCP stdio子进程/config。四种pipe+history+MCP烟测均8对象/1预热/2样本，核对6份持久审计共64请求、actual-helper哈希和cleanExit；运行数据明确measured=false、target/fullPerformance=false、memory pending，不作为E5-D性能或全帧0B验收。

互操作使用六种真实原生插件夹具，分别mode0/1/2/3/4/6；缺失DLL负例继续保持缺失。保留ABI/缺导出/版本/失败/256释放队列/32轮双独立上下文断言。shutdown-timeout为原确定性模拟，不宣称真实墙钟超时或设备故障测试。

首版执行辅助脚本在任何测试启动前失败（DCFD1545），保留test-result.json和Test.ps1，testsExecuted=0，不改判。只读诊断54B70403确认源码捕获器的单链接检查不适用于系统自带kernel32/ole32/ucrtbase的两个硬链接；其余源码/工具输入通过。TestV2将这10个已登记System32依赖交给专用固定器，逐项固定卷/文件ID、大小、实际链接数、创建/写入时间和SHA，保留祖先句柄及禁止写入/删除的文件句柄。仅此System32范围接受已记录的1或2链接，源码捕获器仍要求单链接；错误身份和非System32输入负例均拒绝。不是产品源码/断言/超时修改，也不是绕过安全策略。

原生完整265目标历史构建证据、两个核心加六fixture实际编译单元、MDd/MD和当前/生产者字节核对；PE直接System32依赖真实存在，API-set由操作系统加载器解析到ucrtbase，未把API-set误当必须落盘的DLL。完整651/415原生文件含精确恢复日志均相同，无例外/重标/新编译。当前B4AB与129E仅三处托管UI源码桥接，支持包成绩不替代当前产品验收。

六条原JUnit/全日志/实际命令和cwd、45条用例顺序/汇总、运行闭包及全部私有输出再次审计。报告仅提取经完整SHA钉住的旧纯函数，不执行旧Common以覆盖当前捕获或审计链；导入报告的缺汇总/重复/缺用例/截断四负例全部拒绝。历史失败、两份日志改写备份、80项检查点、正式151文件及journal全部保留。证据out/verification/m8-7/iti-b4ab-first；build-result SHA 9061EB21C7C259A7FB16270B794D69DFBF09DFC2E9BBF9E7A4D3FD9815131AD1，test-result SHA 00F67840FE4CD4B0F89AEC544270203B68073BA7DF5375EDCFB41E77065DAFA2，post-documentation.json为最终链审计。

矩阵仅三条原入口转通过：83通过+24强制PS5.1阻塞+90未验收（73原入口17补充）。无模型/密钥/安全策略/部署/Git写入；正式EXE F60240AE/journal6FD35018不变。下一步gameplay、模块、SDK和其余原门禁，M8.7未完成。

## 前一检查点：应用、资产、扩展及物理原入口通过（2026-12-03）

继续7a4432c2／B4AB76CA／C3E89618当前捕获副本；无产品/测试源码变动。四个测试项目的完整依赖图各自离线显式restore，独立输出与包缓存，再no-restore/no-incremental构建，核对全部实际Ncma程序集配置和文件集。不是全解决方案、原生或产品发布构建。

| 配置 | 直接完整项目图 | 还原+构建秒数 | 警告 / 错误 |
|---|---|---:|---|
| Debug | Ncma.Application.Tests | 72.07 | 0 / 0 |
| Debug | Ncma.Extensions.Tests | 20.35 | 0 / 0 |
| Debug | Ncma.Assets.Tests | 25.7 | 0 / 0 |
| Debug | Ncma.Physics.Tests | 11.38 | 0 / 0 |
| Release | Ncma.Application.Tests | 70.75 | 0 / 0 |
| Release | Ncma.Extensions.Tests | 20.44 | 0 / 0 |
| Release | Ncma.Assets.Tests | 26.08 | 0 / 0 |
| Release | Ncma.Physics.Tests | 11.41 | 0 / 0 |

| 配置 | 原入口 | 秒数 | 结果 |
|---|---|---:|---|
| Debug | NcmaApplicationServiceTests | 0.92096 | 通过 |
| Debug | NcmaExtensionTests | 0.410148 | 通过 |
| Debug | NcmaAssetTests | 10.0402 | 通过 |
| Debug | NcmaPhysicsTests | 9.00817 | 通过 |
| Release | NcmaApplicationServiceTests | 0.768367 | 通过 |
| Release | NcmaExtensionTests | 0.38926 | 通过 |
| Release | NcmaAssetTests | 10.1257 | 通过 |
| Release | NcmaPhysicsTests | 0.945211 | 通过 |

原dotnet宿主、30/30/180/120秒超时、断言、正常GC均不变，每配置执行一次。27份原夹具文件与旧登记来源逐字节相等，仅借用登记名称、不借用旧成绩。每配置应用27（含UI路由聚合一项）+扩展51+资产41+物理3=122顶层用例，另核对9条嵌套UI路由；所有BEGIN/PASS/END顺序、8条harness汇总与资产41条逐项相等，JUnit全部终态无跳过。

应用覆盖服务依赖/反向关闭/失败持有、实际受限游戏程序集目录及Play隔离、时钟循环、严格项目配置和原子保存、复制日志/轮转、UI事件路由。扩展覆盖元数据、生命周期、原组件聚合、精确源码patch数据、Windows真实捕获和完整转义审阅，不包括可选Editor/Player实际入口或安装授权。资产覆盖身份/元数据/可恢复事务/冲突、监视器和有界日志；自有junction保留但不遍历，无指向用户数据的链接或递归清理。完整运行闭包及Sample复制到新私有目录，TEMP/TMP、项目输出均隔离；新私有ctest-N/JSON各4项并核对冻结原197清单，不在原生/历史目录枚举。

物理加载原受检Box2D/Jolt插件，不以缓存声明冒充实际编译配置：三份PhysicsPlugin/PhysicsWorld2D/PhysicsWorld3D实际编译单元的MDd/MD、WX和当前/生产者源码字节逐一核验。原生生产者129E/6C9D与当前B4AB/C3仅三处托管UI改动，完整651/415文件集与已恢复日志严格相等，无日志例外、无重盖收据。低层包装和高层服务各2D/3D × 0/64/1024/4096 = 8种负载，保留4次预热和32次测量，每配置16条报告均调用线程严格0B；正常GC未改为NoGCRegion。高层范围包含Stage/Step/Copy；角色另保留真实Jolt墙/地板、ray/sweep、32生命周期循环和固定缓冲0B断言。只证明这些调用路径，不证明原生分配器、全帧零分配、FPS、目标机E5-D或真实设备故障。

全部源码登记、完整构建图、运行闭包、原JUnit/整日志、四份物理JSON、私有夹具输出及自有链接重新核对。此前foundation文档脚本3E1D失败及V2/部分文档备份保持，原两份恢复日志和改写副本/全部失败记录保持。证据out/verification/m8-7/services-b4ab-first，build-result SHA A57B28A40CBC7DD3CADCBD699836B02865C99FC701577217152F3720D36A7A49，test-result SHA 8C7AF52F9C9F765C22A477EA04D29E6E3B3D6F2F4383374A7555C089D8AE362C，post-documentation.json记录最终全链审计。

矩阵仅四原入口转通过：80通过+24强制PS5.1阻塞+93未验收（76原入口17补充）。正式151文件EXE F60240AE/journal6FD35018不变，无模型/密钥、安全策略、部署或Git写入。下一步FBX资产导入、编辑器传输、interop和后续gameplay/模块/SDK；M8.7未完成。

## 前一检查点：托管基础、场景文档与编辑器核心通过（2026-12-03）

继续同一7a4432c2捕获集／B4AB76CA源码／C3E89618清单，从捕获副本编译，没有修改产品或测试源码。入口与完整依赖按配置分开输出和包缓存，仅受检本地feed显式restore，之后no-restore/no-incremental构建；实际程序集配置和完整文件集逐一核对。不是整个解决方案或新产品发布构建。

| 配置 | 直接完整项目图 | 还原+构建秒数 | 警告 / 错误 |
|---|---|---:|---|
| Debug | Ncma.Runtime.Tests | 11.19 | 0 / 0 |
| Debug | Ncma.Scene.Tests | 12.21 | 0 / 0 |
| Debug | Ncma.Editor.Core.Tests | 14.74 | 0 / 0 |
| Release | Ncma.Runtime.Tests | 10.44 | 0 / 0 |
| Release | Ncma.Scene.Tests | 12.14 | 0 / 0 |
| Release | Ncma.Editor.Core.Tests | 14.77 | 0 / 0 |

| 配置 | 原始入口 | 完整用例数 | 秒数 | 结果 |
|---|---|---:|---:|---|
| Debug | NcmaManagedHeadlessTests | 208 | 7.01045 | 通过 |
| Debug | NcmaSceneDocumentTests | 94 | 4.03708 | 通过 |
| Debug | NcmaEditorCoreTests | 55 | 1.35438 | 通过 |
| Release | NcmaManagedHeadlessTests | 208 | 6.47439 | 通过 |
| Release | NcmaSceneDocumentTests | 94 | 3.69201 | 通过 |
| Release | NcmaEditorCoreTests | 55 | 1.36905 | 通过 |

每配置357条用例，完整源码登记顺序、分组汇总、原JUnit及整段日志同时核对，未以首个成功用例推断整入口。仅私有运行目录、完整运行闭包、TEMP/TMP和惰性根标志作隔离绑定；Build.bat只作为夹具定位标志，绝不执行。原dotnet宿主/无附加参数/30秒超时不变；从冻结197清单核对原入口，新的私有目录各ctest-N/JSON为3项，没有对历史原生目录再次枚举。

运行时208涵盖ECS身份/查询/结构批次/分页存储/增量校验/字段契约/调度权限、回执、预算、故障恢复。Find严格0B沿用用户已批准v2：4096读取、serial/worker各3回调，进入退出NoGCRegion均受检，空0B和已知非零80B控制；其他功能用例正常GC。Warm query4096实体x20轮0B；分页fork和冷查询保留原界限，复制读取只观察输出分配。调度4096对象x8步只作诊断，不选可选benchmark标志，不声称全帧0B、FPS或E5-D目标机通过。

场景94涵盖独立文档、稳定序列化/原子失败、prefab、编辑/运行模型、元数据与有界读取；编辑器核心55涵盖原权限命令、事务/选择/Undo/Redo、文件历史隔离和只读访问。实际文件只写私有夹具目录，保留输出与失败证据。42份源码登记文件、六图产物、运行时闭包、完整日志和所有夹具输出复核。旧来源129E结果不作为B4AB成绩；原两份已批准恢复日志及改写备份/原失败记录全部保留，旧native651+415与正式151文件/journal不变。

证据：out/verification/m8-7/managed-foundation-current-first。build-result.json SHA 0BBEC19D9B9FE2249576C6643EDB75D4E034F1AB9588E4844E1F6923CE11B28A；test-result.json SHA 1101F4C1CC7A4D12907799A445CC534692682F99730330BE9AB65B5C8653CCAA；post-documentation-v2.json记录最终全链审计。首轮交付文档脚本在五个合法状态/数量补丁后因source插入锚点匹配不唯一而保护性停止；3E1D0C85原失败及脚本不改写。V2先完整核验仅三状态和两数量变化，保留部分文档副本及五补丁回执，再使用精确整行锚点续写；测试未重跑，证据断言未改变。矩阵仅三个原入口转通过，76通过+24强制PS5.1阻塞+97未验收（80原入口17补充）。无模型/密钥、安全策略、部署或Git写入，M8.7仍未完成。下一步继续应用服务、资产/导入、物理、传输及gameplay/模块/SDK门禁。

## 前一检查点：两份日志精确恢复，CMake三项重新审计通过（2026-12-03）

用户明确批准精确恢复两份日志并保留改写版本和失败。新入口build-closure-log-restore-first/Restore.ps1先验证两个绝对路径、普通文件/祖先非reparse、142字节及事前SHA、完整原生目录和原失败批次，再通过受检同盘File.Replace逐项恢复；失败即停，无覆盖fallback或权限修改。原子备份和额外恢复前副本均为0C53410B，恢复目标及payload副本为5D568182；完整651Debug+415Release文件集等于事前清单。恢复内容而非文件系统时间/身份，不抹除曾经发生的改写。

恢复报告AAD055B284FFE620D88B61B01F9E825885D2655A73B103F5AC9C17BD720459BD；原失败报告7D4F538E和诊断7401DBC6、原恢复载荷8F483BF2、所有改写副本/日志/JUnit/负例输出仍保留。首轮重新审计在私有197项清单生成时失败：约157,858字符补丁超过Windows参数限制，报告StandardOutputEncoding辅助异常；97E68FAE失败报告和脚本不改写，0测试执行。V2仅将补丁分段到小于24,000字符并显式重定向stdout/stderr，每段及完整清单逐字比较。

新私有目录各自ctest-N/JSON均197项，逐项命令/属性与冻结原清单一致；不再对原目录调用清单枚举。归档报告的inventories保留了两条进度文本和两条清单对象，完成校验按精确顺序、文本及各11段patch回执逐项验证，不静默丢弃未知数据。清单点数不是全部197项就绪或通过结论，只对下列3个原入口的完整证据给验收成绩。

| 配置 | 原入口 | 原执行秒数 | 重新审计 |
|---|---|---:|---|
| Debug | NcmaDependencyTrackingTests | 5.48458 | 通过，未重跑 |
| Debug | NcmaGuiShaderBuildTests | 0.199562 | 通过，未重跑 |
| Debug | NcmaClosedShaderBuildTests | 7.43181 | 通过，未重跑 |
| Release | NcmaDependencyTrackingTests | 4.5217 | 通过，未重跑 |
| Release | NcmaGuiShaderBuildTests | 0.165495 | 通过，未重跑 |
| Release | NcmaClosedShaderBuildTests | 6.85125 | 通过，未重跑 |

保留原DependencyTracking300秒及各内部超时，真实10步骤/config覆盖错误prefix零依赖、修正prefix改变编译身份并重编译C/CXX、稳定no-op及头文件变化重编译。GUI两次确定性生成与5负例、封闭16个shader参考及4负例全部复核；坏HLSL实际C++工具按原夹具始终Release（包括Debug入口），不夸称双配置负例编译。原生生产者129E/6C9D与当前B4AB/C3的三个托管UI差异桥接保持原身份，15相关源文件一致，不重新盖戳或声称重新构建全解决方案。

重新审计报告out/verification/m8-7/build-closure-log-restore-first/reconciliation-v2.json，SHA 6614B186CBD22EBB7111C36B035C75901567C1E99474481B3E47D9AD3ECB9050，原严格ProtectBuild及完整历史/捕获/产品/归档/索引保护链通过，没有审计例外，没有重跑已通过6次测试。post-documentation.json记录文档后保护检查；恢复时完整冻结的原失败批次始终不变。

矩阵仅3个原入口从未验收转通过，73通过+24强制PS5.1阻塞+100未验收（83原入口+17补充）。历史失败字段保持原结论，当前恢复状态更新为已获准/已回写；后续从新检查点继续托管/core/application/scene/gameplay/transport和模块/SDK闭包。正式151文件EXE F60240AE、journal6FD35018不变，无模型/密钥/策略修改、部署、提交推送或M9；M8.7未完成。

## 前一检查点：旧日志内容已按事前哈希恢复，待批准精确回写（2026-12-03）

上一轮未能找到独立旧副本，本轮没有修改旧回执或放宽保护。只读取已固定的142字节改写版，在内存中保持时区CP936字节、CRLF、分隔线及其他内容不变，仅枚举两处分钟级时间戳。范围2026-10-28 00:00至2026-12-03 03:15，共52,036候选；唯一匹配事前完整SHA-256的候选为`Dec 01 13:46`。这恢复的是经事前哈希认证的完整旧payload，不是凭猜测接受日志，也没有恢复文件系统时间或抹除本次改写事实。

- 恢复内容：`out/verification/m8-7/build-closure-current-first/recovered-log.json`，SHA8F483BF2580E7170A45E4A12BB5FC2FAA3B59E0166C4CFE5AEAA4BD8333AAF42，包含完整base64和hex及恢复范围。
- 只读验证器：同目录`VerifyRecoveredLog.ps1`，SHA73EA52EDD22521846C1A61180B41D17C36EDB5CC44F2A1C67838EEC00EA7434E。验证base64/hex一致、142字节完整SHA匹配，两份事前native-before清单（707D196B／0AFD20A1）各自固定旧SHA，当前原路径和改写备份仍为0C53410B。仅byte offset 20/22/25/26/120/122/125/126不同，全部属于两处时间戳；142个单字节翻转负例均拒绝。
- 原失败报告7D4F538E、差异诊断7401DBC6、初次恢复搜索和所有日志保持原样。原目录尚未恢复，没有任何新增测试或验收加分。

已将待确认事项改为“仅精确恢复两份日志、保留改写版本及失败、按原标准重新审计”；不需要扩大日志例外，仍未收到批准。此前准备的Complete.ps1继续禁止直接执行；精确恢复后必须新建可追溯复核入口，不把失败报告改写为通过。

矩阵仍70通过、24强制PS5.1阻塞、103未验收，CMake3项待重新审计；正式EXE F60240AE、journal6FD35018未变，无测试辅助进程，无部署/提交/推送。全部24项PS5.1原宿主通过要求不变。

## 前一检查点：CMake三项测试通过，保护审计失败（2026-12-03）

本轮`build-closure-current-first`在原197清单基础上生成私有3项注册表，保留原工具链、断言、超时和工作目录，只迁移WORK_ROOT到新私有路径。Debug／Release共6次原测试全部通过，完整日志及真实编译负例复核通过（13.12／11.54秒）。没有引用历史通过成绩，没有产品源码或测试断言修改。

但运行器在生成私有注册表前调用原目录的`ctest -N`和`--show-only=json-v1`，这会改写原目录`Testing/Temporary/LastTest.log`，不是完全只读。本次Debug和Release各有一份142字节日志由SHA5D56818259F51C974E38E71AE9BD79313789E65D4AE01AB17FD9E64175CD0728变为0C53410B4E27B6D0B11855C7C53A8A51DA66193F0BE29400FACDEE6C56B7EB63。枚举后的本轮输入快照与测试后的完整目录一致，变化发生在枚举预检阶段；实际测试在私有注册表执行。

完整651+415文件复核确认只有这2个路径变化，其余1,064文件不变。现有日志仅有03:39的开始/结束记录，无case结果，已复制到本轮`changed-inputs/Debug`和`Release`并核验SHA；没有回写原目录。搜索769份独立LastTest.log（43份142字节）和114份归档manifest未找到旧SHA副本，不代表外部不存在备份，也不能据此假造旧字节或把失败改判为通过。

- 本轮原始失败报告：`out/verification/m8-7/build-closure-current-first/final.json`，SHA7D4F538E745DE2EFE5143A9B3C0A1A71D6F8CC636ECDE9375667597FC2172393，testsExecuted=6、allSelectedPassed=true、protected=false。
- 独立差异诊断：同目录`input-change-diagnostic.json`，SHA7401DBC65967811A2D270436FE054FB209A18FB07FD4EC7DB46A7ABBB1B2997C；`archive-search.json`保留只读恢复搜索范围。原native24的8830FE4B报告和42C82017文档后审计保留，它们证明的是本次后续变化之前的状态。
- 报告器执行前的v1/v2只读预检分别误判CRLF的worker.log和tracked.h；原版本与失败保留，v3仅规范读取换行，精确exit=0和define/value仍保留。6组历史结果读取检查及换行2正例/4负例通过，均不计本轮测试成绩。

当前矩阵仍70通过+24强制PS5.1阻塞+103未验收（86原入口+17补充），CMake3项不晋级。已请求用户批准“精确两份辅助日志变更的明确审计例外+重新验收”，或提供可信旧日志副本；尚未获批，不自动恢复、放宽保护或重跑。原准备的`Complete.ps1`未执行且原文档基线已变化，禁止直接运行；获批后必须另建可追溯的复核入口，保留本次失败。

后续CTest枚举只能使用私有注册表和已冻结的原清单，不再在受保护原目录调用清单命令。正式EXE F60240AE、journal6FD35018未变；无模型/密钥、策略修改、部署、提交推送。PS5.1的24项仍须原宿主全部通过，M8.7尚未完成。

## 前一检查点：原生十二项完成（2026-12-03）

首轮预检B7255B2A3523DC2BD507EDB8150E54E55BB73EF7AA5AAF25E87109FD201B9F65执行0测试：辅助脚本错误要求所有目标均有/WX，实际原构建8项有、4项无，原构建回执仍为0警告/0错误。第一轮完整记录不改写；第二轮逐目标核验实际原策略，不增减编译选项，不改断言或源码。

当前捕获7a4432c2/sourceB4AB76CA/manifestC3E89618，与原生生产者d55c8a08/source129E8C2F/manifest6C9D75F6仅三个托管UI文件有差异。全部相关原生/测试/嵌套夹具字节复核，原构建回执、完整产物集、CMakeCache、实际编译单元、MDd/MD及断言启用方式核验；不重写旧身份，不声称重新构建全解决方案。本轮重新执行原12项双配置24次，不计旧测试通过结论，先前58项不重复执行。

| 配置 | 原入口 | 秒 | 原本静默 | JUnit截断 |
|---|---|---:|---|---|
| Debug | NcmaPoseKernelTests | 0.207662 | False | False |
| Debug | NcmaImportKernelTests | 0.226621 | False | False |
| Debug | NcmaImportContractC | 0.0066581 | True | False |
| Debug | NcmaPhysicsNativeTests | 0.0762516 | False | False |
| Debug | NcmaCharacterNativeTests | 0.818352 | False | False |
| Debug | NcmaArchitectureTests | 0.0268097 | False | False |
| Debug | NcmaAnimationTests | 0.103112 | False | False |
| Debug | NcmaFbxImportTests | 1.09239 | False | True |
| Debug | NcmaPluginAbiTests | 0.113628 | True | False |
| Debug | NcmaPluginContractC | 0.108243 | True | False |
| Debug | NcmaRendererNativeTests | 6.9498 | False | False |
| Debug | NcmaPresentationNativeTests | 1.96541 | False | True |
| Release | NcmaPoseKernelTests | 0.013925 | False | False |
| Release | NcmaImportKernelTests | 0.0421679 | False | False |
| Release | NcmaImportContractC | 0.0077296 | True | False |
| Release | NcmaPhysicsNativeTests | 0.0141384 | False | False |
| Release | NcmaCharacterNativeTests | 0.0643867 | False | False |
| Release | NcmaArchitectureTests | 0.0123796 | False | False |
| Release | NcmaAnimationTests | 0.0173828 | False | False |
| Release | NcmaFbxImportTests | 0.0963217 | False | True |
| Release | NcmaPluginAbiTests | 0.094985 | True | False |
| Release | NcmaPluginContractC | 0.0804146 | True | False |
| Release | NcmaRendererNativeTests | 7.16501 | False | False |
| Release | NcmaPresentationNativeTests | 1.22307 | False | True |

- 原197清单绑定私有12项CTest-N/JSON，命令和属性逐项核对；原TIMEOUT未扩大，无额外全局CTest覆盖。保留原二进制、只读输入及工作目录，只把FBX测试的输出参数改到新的受检私有目录。其两个文件最后仍保留原负例内容；没有写入捕获源码或删除历史证据。
- Pose/import/plugin ABI的Release assert通过实际强制TestAssertions.h启用；其他运行时检查使用原throw或自定义assert，两个C程序保持编译期_Static_assert及运行时ABI-major返回。ImportContractC、PluginContractC、PluginAbiTests本来静默，不伪造通过文本。完整LastTest逐项证明结束，JUnit被1024字节截断时只核对原前缀、从完整日志验证终态和报告，不放宽断言。
- 真实ASCII6100/binary7400 FBX报告、骨骼/网格/clip、Unicode路径、不可变导入/预算拒绝；姿态组合/插值/原子批次/线程/陈旧句柄；Box2D/Jolt回滚/fail-stop/生命周期，以及真实Jolt角色地面/墙/斜坡/楼梯/顶棚/遮罩/密集预算和32轮资源生命周期均按原入口执行。
- 原生渲染白盒检查包括ABI边界、线程、无效shader、GPU完成/诊断/时序、句柄分配/失效和保留资源，失败注入仅测试编译单元可用，未向产品开放。它不是实际设备拔除/驱动复位验收。
- GUI原生检查包含10000个合成事件队列、溢出/重新聚焦、图标、32轮精确等待边界、文本编辑/取消和合成secret的一次性4096上限；不读取真实AI配置或密钥。11个设备准备HRESULT失败及11次明确重试、3个新GUI代际、暖帧无重建与销毁失败保留均通过。实际GPU完成6组R8/RGBA等价和18组独立旧shader参考比较，覆盖Latin/CJK、100/150/200%、彩色图集fallback、混合纹理、回调恢复和大于64K顶点的非零偏移；75%仅字体上传payload差异，不是显存/FPS结论。DWM按实际支持位读回，不取代人工界面/DPI验收。

完整日志/JUnit、两套原生输入树、FBX负例输出/TEMP、编译与源身份再次复核。报告out/verification/m8-7/native-closure-current-second/final.json，SHA 8830FE4B0DEE0392B4119302EBEE07D4DB56C712A3A753F0DBD9B71A1CB3DF8A；post-documentation.json记录重解析及文档后审计。此前Rendering4、cost10/features34及全部历史/归档、固定和私有索引、正式151文件EXE F60240AE/journal6FD35018不变，无残留辅助进程。

矩阵70通过+24强制PS5.1阻塞+103未验收（86原入口+17补充）。下一步原CMake构建契约，再推进剩余托管/core/gameplay/transport与模块/SDK闭包；不重复未变化的PS5.1环境拒绝，不改安全策略/宿主，无模型/真实密钥、部署、提交推送。M8.7尚未完成。

## 前一检查点：原始完整Rendering与KernelReference完成（2026-12-03）

首轮预检414BDD052095264C48C67C1985D6CFF01219DD4DC3415B3B9177C328F3488FBC执行0测试：PowerShell条件表达式将单元素fixture依赖数组展开为字符串，严格清单比对拒绝。失败脚本/夹具/清单/回执完整保留；第二轮仅修正辅助脚本的属性传递方式，完整保留原数组类型，不修改测试断言或原命令。

原197清单中的NcmaKernelReferenceCapture和NcmaRenderingTests两项，Debug／Release共4次原始执行通过；不改变30／240秒、FIXTURES_SETUP／FIXTURES_REQUIRED／DEPENDS、正常GC、图像/分配/验证层/释放断言。私有CTest-N各2项，JSON逐项核对原宿主、参数及属性；未跳过依赖，未用NonApphost补充入口替代。

| 配置 | Kernel秒 | 完整Rendering秒 | 输出文件 | 私有Editor日志 | 参考最大/平均误差 |
|---|---:|---:|---:|---:|---:|
| Debug | 0.755781 | 173.31 | 1715 | 10 | 0 / 0 |
| Release | 0.822338 | 164.648 | 1715 | 10 | 0 / 0 |

- 输入：7a4432c2/B4AB76CA/C3E89618的完整Rendering.Tests、实际Editor/Player、UiFixture、Shader.Cook及Sample引用图，所有文件和实际PE配置复核。产品和原生DLL采用3a1d5429/ECA85C45，5116源码逐项等价且身份分开。KernelReference沿用原始注册的busy-retention-fourth二进制，原129E8C2F/6C9D75F6构建回执、完整产物、CMake配置及实际编译单元均核验；当前捕获仅3个UI文件差异，相关原生源码完全相同，不重写旧构建身份或复用旧测试通过结论。无新构建，不宣称全解决方案重新构建。
- Kernel在全新私有根输出256×256 RGBA与fixture.json，要求原DX11验证层且API0/0、资源0。参考使用共同数值着色器，仅核对原内核/托管管线一致性，不是独立算法oracle。完整渲染对本轮新参考及冻结legacy参考保持最大通道误差4、平均0.1。
- 完整入口按原顺序验证着色器编译/包/文件/缓存、自定义stage/GUI、环境cook/GPU/图像/场景/宿主/预设/产品、材质、真实FBX静态/骨骼/NCA/动画、场景资源/性能观测，32轮窗口/渲染/GUI释放与陈旧句柄拒绝。所有后续阶段由原终态结果及完整日志证明到达；没有将局部计数等同独立案例数。
- 每配置真实apphost18次：源端Editor/Player各1、嵌入M6的Headless/DX11 Player各1、环境产品14次（包括原预期失败码2/3）；另8个隔离产品探针，原22条环境产品退出记录逐项核对。嵌入M6的128合成循环、32Reload、32post-solver失败、正常GC成本和Headless/DX11区分保持原界限，不据此宣布目标素材/目标机/人工/长期运行通过。
- 所有原始JSON、图像、LastTest完整日志、JUnit及完整输入/输出重解析和散列复核。环境库的负例junction只指向同一私有夹具中的cases目录，记录不遍历；硬链接负例与失败证据保留，不执行清理。

报告out/verification/m8-7/render-main-current-second/final.json，SHA 9A7B1AC85367EA0401568EF4EE33E7E1AD385A3CB47BC27EBA87A51EF602EF31；post-documentation.json为独立重解析和文档更新后审计。原cost10/features34与更早历史/归档、当前产品/原生/固定与私有索引、正式151文件（EXE F60240AE／journal6FD35018）均未变，无残留辅助进程。

矩阵58通过+24强制PS5.1阻塞+115未验收（98原入口+17补充）。PS5.1仍待受支持原宿主环境，不改策略、不替换宿主、不重复未变化的拒绝。无模型/密钥访问、部署、提交推送；M8.7未完成。下一步推进其余原始托管/原生门禁及模块/SDK闭包。

## 前一检查点：UI／场景成本五项完成（2026-12-03）

本轮复用当前捕获7a4432c2/sourceB4AB76CA/manifestC3E89618的完整Rendering.Tests引用图，实际PE配置/所有文件核验；独立产品与原生输入保持3a1d5429/ECA85C45，5116源码字节等价但manifest身份分开。无新构建、产品或测试源码改动、断言/超时/GC策略调整。

| 配置 | 原入口 | 原计数 | 秒 | 输出文件 | 私有日志 |
|---|---|---:|---:|---:|---:|
| Debug | NcmaRenderingTests.UiCostJoint | 95 | 1.08067 | 13 | 0 |
| Debug | NcmaRenderingTests.SceneCostJointOff | 806 | 12.7566 | 75 | 0 |
| Debug | NcmaRenderingTests.SceneCostJointLow | 860 | 13.5767 | 75 | 0 |
| Debug | NcmaRenderingTests.SceneCostJointMedium | 860 | 13.0997 | 75 | 0 |
| Debug | NcmaRenderingTests.SceneCostJointHigh | 920 | 15.608 | 75 | 0 |
| Release | NcmaRenderingTests.UiCostJoint | 95 | 0.726933 | 13 | 0 |
| Release | NcmaRenderingTests.SceneCostJointOff | 806 | 7.0458 | 75 | 0 |
| Release | NcmaRenderingTests.SceneCostJointLow | 860 | 7.46298 | 75 | 0 |
| Release | NcmaRenderingTests.SceneCostJointMedium | 860 | 7.43186 | 75 | 0 |
| Release | NcmaRenderingTests.SceneCostJointHigh | 920 | 9.7304 | 75 | 0 |

10次原入口各执行一次，UI原90秒、场景原180秒不变。每个夹具独立CTest -N与JSON严格绑定原197清单、宿主、选择器、质量参数；没有缺依赖跳过或NonApphost替换。完整图像/JSON/日志/JUnit与所有输入/输出重新解析和核验。

- UI：3075元素、95个原计数，六组完整RGBA独立整数网格oracle，最大通道误差1。字体无关冷启动分配<12MiB（仅此夹具回归界限，不是一般资源预算）；32次预热后256次静态Prepare严格0B且无上传/绘制，24次暖脏Prepare每次<=64B，保留完整列表上传和2批次顺序；未实现/未宣称部分脏区上传。外层24次脏更新成本包含测试观测/Present/退役，不要求整个区间0B。DPI2与恢复采用程序化resize，不是人工DPI验收。纯2D未初始化3D工作域，关闭释放UI资源。
- 场景：Off/Low/Medium/High原质量，静态FBX和ASCII/Binary骨骼的真实clip及4个采样时间，两个尺寸、默认/自定义stage/完整自定义三模式、三曝光，分别匹配影子资源/High像素需求，验证IBL、Bloom、显示域HUD和骨骼确实贡献。独立Bloom/Tone/HUD oracle使用实测HDR，最大通道误差3；继承顶点误差<=1e-4，不宣称全链路着色oracle独立。
- 每个场景组合保留原16次暖提交严格0B以及32次完整观测循环严格0B。32次是提交尝试，不把Busy计成成功帧；仍非阻塞且至少一次成功。预计算pose/palette的Skin上传/派发、场景、Bloom、直接HUD、Present包含在窗口内；动画采样、游戏逻辑、启动、输入和准备排除。诊断WaitIdle仍仅在测量前，窗口内没有新增等待/读回/重试/JSON。资源/发布不增长，不可变数据不重传；逐帧Main/Present/Skin/HUD批次及palette字节精确归因。
- 原始GPU即时/已解析样本的generation、originFrame、无效值0和来源窗口均复核，直接HUD没有虚构offscreen时间；不同GPU区间不可相加，较早预热/诊断来源不算本次工作量。所有成本保留原始样本，没有转换为平均FPS、1%Low、hitch或E5-D目标机通过。

报告out/verification/m8-7/joint-cost-current-first/final.json，SHA 1A22F602CCA96AC01CEBE184C5DE1B838520741CDB2F9FBEF3B7B2F501844D72；post-documentation.json再次验证原结果及完整文件集。先前34功能入口包含原88FA报告误拒与705FA修正、当前完整图/产品/原生、旧固定/私有索引、正式151文件EXE F60240AE/journal6FD35018、全部历史与归档均未变，无残留辅助进程。矩阵56通过+24强制PS5.1阻塞+117未验收（100原入口+17补充）。不调用模型/密钥，无安全策略修改、部署、提交推送；M8.7尚未完成。

下一步先核对完整NcmaRenderingTests及其KernelReference原依赖的当前输入和输出边界，再运行双配置；其余托管/原生与PS5.1原宿主门禁继续保留，不能用这五项局部成本测试替代。

## 前一检查点：原始渲染功能十七项完成（2026-12-03）

当前7a4432c2/sourceB4AB76CA/manifestC3E89618完整Rendering.Tests、Sample、UiFixture构建图复用并逐文件/实际PE配置核验；5种产品/配置和原生输入来自3a1d5429/ECA85C45，5116源码等价但manifest不合并。新增Shader.Cook完整引用图：独立离线还原、no-restore/no-incremental构建，Debug21.22s、Release20.43s均0警告/错误，不是全解决方案重建。没有产品或测试源码改动。

| 配置 | 原入口 | 原检查计数 | 秒 | 输出文件 | 私有日志 |
|---|---|---:|---:|---:|---:|
| Debug | NcmaRenderingTests.PostLibrary | 149 | 16.467 | 469 | 0 |
| Debug | NcmaRenderingTests.PostModules | 67 | 0.690651 | 1 | 0 |
| Debug | NcmaRenderingTests.PostScene | 54 | 1.08972 | 7 | 0 |
| Debug | NcmaRenderingTests.PostHosts | 75 | 4.22923 | 55 | 2 |
| Debug | NcmaRenderingTests.PostAuthorHosts | 118 | 5.03651 | 59 | 2 |
| Debug | NcmaRenderingTests.CustomizationExamples | 99 | 1.20614 | 34 | 0 |
| Debug | NcmaRenderingTests.JointPostImages | 582 | 9.55322 | 55 | 0 |
| Debug | NcmaRenderingTests.PipelineHosts | 1616 | 24.1045 | 449 | 6 |
| Debug | NcmaRenderingTests.SceneUiInteraction | 97 | 3.84256 | 19 | 1 |
| Debug | NcmaRenderingTests.SceneUiPublication | 26 | 2.81816 | 17 | 2 |
| Debug | NcmaRenderingTests.ShadowPresets | 91 | 1.36928 | 5 | 0 |
| Debug | NcmaRenderingTests.ShadowFilterImages | 38 | 3.30918 | 38 | 0 |
| Debug | NcmaRenderingTests.ShadowLibrary | 180 | 17.2998 | 163 | 0 |
| Debug | NcmaRenderingTests.ShadowScene | 52 | 1.25328 | 11 | 0 |
| Debug | NcmaRenderingTests.ShadowHosts | 39 | 2.92915 | 30 | 1 |
| Debug | NcmaRenderingTests.ShadowAnimation | 4056 | 3.50275 | 71 | 0 |
| Debug | NcmaRenderingTests.ShadowBoundaryImages | 81 | 1.47273 | 121 | 0 |
| Release | NcmaRenderingTests.PostLibrary | 149 | 15.2049 | 469 | 0 |
| Release | NcmaRenderingTests.PostModules | 67 | 0.686837 | 1 | 0 |
| Release | NcmaRenderingTests.PostScene | 54 | 1.05746 | 7 | 0 |
| Release | NcmaRenderingTests.PostHosts | 85 | 4.06159 | 55 | 2 |
| Release | NcmaRenderingTests.PostAuthorHosts | 121 | 4.749 | 59 | 2 |
| Release | NcmaRenderingTests.CustomizationExamples | 99 | 1.22694 | 34 | 0 |
| Release | NcmaRenderingTests.JointPostImages | 582 | 5.61578 | 55 | 0 |
| Release | NcmaRenderingTests.PipelineHosts | 1616 | 23.0482 | 449 | 6 |
| Release | NcmaRenderingTests.SceneUiInteraction | 97 | 3.57872 | 19 | 1 |
| Release | NcmaRenderingTests.SceneUiPublication | 26 | 2.64695 | 17 | 2 |
| Release | NcmaRenderingTests.ShadowPresets | 91 | 1.49748 | 5 | 0 |
| Release | NcmaRenderingTests.ShadowFilterImages | 38 | 2.77104 | 38 | 0 |
| Release | NcmaRenderingTests.ShadowLibrary | 180 | 16.0657 | 163 | 0 |
| Release | NcmaRenderingTests.ShadowScene | 52 | 1.25004 | 11 | 0 |
| Release | NcmaRenderingTests.ShadowHosts | 39 | 2.93648 | 30 | 1 |
| Release | NcmaRenderingTests.ShadowAnimation | 4057 | 3.099 | 71 | 0 |
| Release | NcmaRenderingTests.ShadowBoundaryImages | 81 | 1.3224 | 121 | 0 |

34次原入口各执行一次，原120/180/240秒、正常GC和断言保留；独立CTest -N/JSON与原197清单逐项绑定。检查计数包括动态帧、复制、预热和子探针，不应当作独立用例数或重复汇总。一次失败不会跳过后续入口；本轮全部原入口通过。初次汇总88FA7318因报告器将已经选中的GUID根目录又按父目录前缀匹配，对两个CustomizationExamples误拒，原结果不覆写。ReportV2仅改为精确根相对library/assets/postprocess/example-gain.nph，并增加34文件精确计数、1正例/7负例控制；重新解析原34次日志/报告，0次重跑，所有产品断言保持。

- PostLibrary149、ShadowLibrary180：实际当前Cooker子进程、完整不可变库/签名/角色/预算/别名拒绝、CPU子进程不加载native/compiler/Editor；后处理25与阴影库12组4096像素比较，误差不超过1。私有junction和hardlink负例全部保留，不遍历junction；不等于完整产品EXE启动。
- PostModules67、PostScene54、CustomizationExamples99：组合策略、场景保持/替换、可定制stage/full管线、独立后处理和原正常GC局部严格0B观测。源端PostHosts与AuthorHosts保留9份Player报告/入口以及Low切换、Undo/Redo和恢复图像；随机报告未强行归因到某一未标注角色。
- JointPostImages：真实静态FBX与ASCII/Binary骨骼clip，原四个时间采样、默认/自定义、两尺寸和三曝光；图像误差不超过3、顶点误差不超过1e-4。暖16提交保留Busy和原严格0B，后处理oracle独立，但不宣称整条着色oracle独立。
- PipelineHosts：4源端和4隔离产品程序集探针、54份Player报告、18图像观测、4组暖16成本；未用它代替实际apphost门禁。成本允许原非负分配，不提升为全帧0B。
- SceneUiInteraction97、Publication26：受信路由、固定步输入、失焦/暂停/reload撤销、三个独立Play周期、默认拒绝与Null隔离、generation2发布和项目默认保持。合成事件不是物理输入或人工界面验收。
- ShadowPresets91：70声明检查+21 GPU检查，Off/Low/Medium/High分辨率0/512/1024/2048；原暖32分配上限1024B（不是0B），资源是逻辑记账而非实测物理显存。ShadowFilterImages38：12组独立解析深度/过滤/PBR图像对比，最大误差2，稠密High与环境Off一致。
- ShadowScene52、ShadowHosts39：场景/授权/资源原子保持、局部两窗口64次严格0B、六份Player报告及三次Play/Reload/Stop；源端宿主不冒充独立EXE。ShadowAnimation含512组CPU加权顶点/GPU图像对比、16行暖64严格0B，原有单次有界诊断WaitIdle仅在测量区间外；其动画采样/过滤oracle并非独立。ShadowBoundary81：40组独立深度/过滤边界图像，80张PNG再次逐字节比较共2621440字节；最大误差2，22组零遮挡、18组正遮挡。

报告out/verification/m8-7/rendering-features-current-first/reconciled.json，SHA 705FA2BFE738EB1A64EB68CE6BC550B9DB2BBB698C2FB639635226E13A0D4E68。完整产物、图表、原日志/JUnit、额外依赖、当前构建图及先前失败证据再次核验；正式151文件、EXE F60240AE、journal6FD35018、私有/旧固定索引均未变，无残留测试进程。矩阵51通过+24强制PS5.1阻塞+122未验收（105原入口+17补充）。未运行PS5.1、模型或密钥读取，无安全策略变更、部署、提交推送。M8.7及E5-D目标机、真实设备丢失、人工UI/长跑不因此通过。

下一步：原始完整Rendering/场景成本与其余托管/原生门禁；PS5.1等待受支持原宿主环境，不通过策略绕过或替换宿主制造通过。

## 前一检查点：原始 UI 产品五项完成（2026-12-02）

Rendering.Tests与UiFixture仍绑定7a4432c2/sourceB4AB76CA/manifestC3E89618；Sample复用已核验当前完整构建图。5种默认产品/配置和原生输入来自私有3a1d5429/ECA85C45，5116源码文件与原捕获逐字节一致，只生成recipe的绝对路径重定位；不合并manifest身份，不重签旧回执。无产品/测试源码修改，无新构建。

| 配置 | 原入口 | 原检查计数 | 秒 | 输出文件数 | 私有Editor日志数 |
|---|---|---:|---:|---:|---:|
| Debug | NcmaRenderingTests.SceneUiHosts | 589 | 14.7973 | 419 | 9 |
| Debug | NcmaRenderingTests.SceneUiPublicationProducts | 403 | 9.58562 | 378 | 4 |
| Debug | NcmaRenderingTests.SceneUiJointProducts | 866 | 27.6362 | 863 | 14 |
| Debug | NcmaRenderingTests.ShadowJointProducts | 914 | 31.2372 | 925 | 18 |
| Debug | NcmaRenderingTests.SceneUiRelocatedInteraction | 422 | 6.15937 | 371 | 1 |
| Release | NcmaRenderingTests.SceneUiHosts | 589 | 14.0846 | 419 | 9 |
| Release | NcmaRenderingTests.SceneUiPublicationProducts | 403 | 9.10236 | 378 | 4 |
| Release | NcmaRenderingTests.SceneUiJointProducts | 866 | 25.5708 | 863 | 14 |
| Release | NcmaRenderingTests.ShadowJointProducts | 914 | 29.2061 | 925 | 18 |
| Release | NcmaRenderingTests.SceneUiRelocatedInteraction | 422 | 5.94489 | 371 | 1 |

10次原入口一次性全部通过，独立CTest -N与JSON对齐197清单及原180/300秒。每配置3194计数（589+403+866+914+422）包含复制边界和原子探针计数，不代表3194独立功能用例；不把子检查重复增加到总数。累计42次实际产品EXE、42个隔离程序集产品探针、6个源端宿主探针。主测试完成后逐项重解析原报告、所有2956输出文件/配置及完整依赖字节。

- SceneUiHosts：闭合UI包身份、头/资源/预算/字体分发、损坏与别名拒绝、独占文件pin、原自有硬链接负例；真实显示域像素、字体/图像、Text按需加载、暖32帧与resize、6个宿主探针、34份Player报告和8份原始图像。真实EXE另行证明正常启动，不把源端类调用冒充apphost。
- PublicationProducts：正式准备/批准/发布服务、项目默认与场景generation2、单条历史、Undo/Redo、Off、失效引用清除、恢复后原World/服务/历史、Play/Stop/重新打开及迁移产品的保存后闭包；暖16帧无重复不可变上传。原403计数按实际发布运行文件集和原有26个源端检查推导。
- JointProducts与ShadowJointProducts：真实ASCII/Binary FBX与非bind clip、默认/自定义几何/整条管线、IBL/Bloom/显示域HUD、动画64步、视口resize、Play/Reload/Stop精确图像、High/Off阴影图像变化、闭包拒绝与释放。纯Null不消费模型/环境/阴影库，不将这些presentation-only依赖当作必需；仍拒绝其实际消费的UI/post/质量错误。
- RelocatedInteraction：仅受信API安装动作路由；点击/Space/文本/滑块进入C#固定步、Pause/失焦/Reload撤销、Edit/Play隔离与Stop像素恢复。实际默认Editor/Player分别以原4/7拒绝未注册路由，Player tick0、空session/modules，未新增CLI授权入口。

原产物应用与加载程序集/原生库均匹配独立manifest；Player无Editor/MCP/GUI依赖，原字体ProggyClean来源与字节固定。成本只作正常GC开发观测，不宣称全帧0B、E5-D目标机、真实设备丢失、物理输入/IME/DPI或人工审批界面通过。

报告out/verification/m8-7/ui-products-current-first/final.json，SHA 896AFB1852EAC8DB8405DE8BE2E9F6B50081F8F7314E6D512CF6C93AE84021C1；post-documentation.json再次解析原日志/JUnit/报告并核验保留文件。上一轮8联合测试和两次零执行预检失败、当前完整构建图、10产品/原生树/私有及旧固定索引、正式151文件EXE F60240AE/journal6FD35018、历史与归档均未变，无残留测试进程。矩阵34通过+24强制PS5.1阻塞+139未验收（122原入口+17补充）。无模型/密钥读取、安全策略修改、部署、Git提交推送；M8.7未关闭。

下一步继续当前源码的原始源端UI、后处理、管线、阴影与完整渲染入口，再处理其余托管/原生门禁。PS5.1仍需受支持原宿主环境，已向用户非阻塞询问可用位置；未重跑相同策略拒绝，也未将PS7替代认作原入口通过。

## 前一检查点：真实 EXE 联合恢复四档完成（2026-12-02）

原入口GraphicsRecoveryJoint及Off/Low/Medium双配置8/8通过，每次原300秒，正常GC、全部原断言及真实apphost边界不变。Rendering.Tests/UiFixture来自7a4432c2/B4AB76CA/C3E89618；产品与原生插件来自私有3a1d5429/ECA85C45，其5116源码文件逐字节等价，生成recipe仅绝对路径重定位。两种manifest分别保留，不能合并回执或重签旧129E产品；本轮未重新构建。

| 配置 | 档位 | 父检查数 | 秒 | 输出文件数 | 私有Editor日志数 |
|---|---|---:|---:|---:|---:|
| Debug | High | 1278 | 61.3578 | 1201 | 18 |
| Debug | Off | 1278 | 60.3349 | 1201 | 18 |
| Debug | Low | 1278 | 60.8517 | 1201 | 18 |
| Debug | Medium | 1278 | 60.9043 | 1201 | 18 |
| Release | High | 1278 | 57.3952 | 1201 | 18 |
| Release | Off | 1278 | 55.7394 | 1201 | 18 |
| Release | Low | 1278 | 56.0176 | 1201 | 18 |
| Release | Medium | 1278 | 55.6002 | 1201 | 18 |

每入口含ASCII/Binary真实FBX，各4种完整产品，每产品先隔离加载实际产品程序集，再执行3次真实EXE（普通、成本诊断、未注册HUD拒绝），总64个隔离产品探针和192次真实EXE。26文件运行闭包、实际程序集及原生路径/哈希、Player不依赖Editor/MCP/GUI、纯Null和物理Null边界独立核对。1278为原父检查计数，含复制和子进程结果；不把子探针断言再累加为独立用例。

原探针验证暂停后CPU状态/World/私有行为/HUD/动画、精确恢复图像、二次恢复、窗口转换以及Editor Play/Reload/Stop和正常释放。图形探针各3组100次运行观测，Editor 9组、Player 6组各16帧呈现观测；只记录开发态成本，不是FPS、帧节奏、全帧0B、E5-D目标机或真实物理设备丢失验收。实际CLI默认无成本输出，显式开启后复制成本与tick/session一致；未注册HUD在游戏/native执行前拒绝，Headless不假称GPU恢复。

第一次预检2040E402误把Debug的PDB/ILK计入7个运行DLL；第二次EDE4A483遗漏私有索引父目录；均0产品测试。原始文件和失败保留，第三目录仅修正准备，没有产品/断言/超时改变或功能重跑。八份完整原JUnit、LastTest、所有原始输出和私有TEMP逐文件保存并独立重解析；报告SHA B9CF4AAE712F23676245366AC4E6F983EB30F6ABE5C6D94CE00AD00E1FF310DD。证据out/verification/m8-7/joint-recovery-current-third/final.json及post-documentation.json。

正式151文件/EXE F60240AE、journal6FD35018、10个新候选/原生完整树/私有索引、旧固定索引、历史失败/通过与归档未变，无测试子进程残留。矩阵仅增加4个原入口到29通过+24强制PS5.1阻塞+144未验收（127原入口、17补充）。下一步继续当前产品绑定的剩余原渲染/宿主入口；不以补充分组替代原始入口，不因环境拒绝修改策略/换宿主，不把未执行判为通过。未部署、未提交推送、未访问密钥/模型；M8.7未关闭。

## 前一检查点：同源联合恢复产品输入准备完成（2026-12-02）

原sourceB4AB76CAE2B2DBAD0E6A460643781659FB3D686BA83495036B83548148C7925F不变，无产品/测试/构建脚本源码编辑。原Package-M2_7.ps1会写其工作目录的固定索引，本轮未修改脚本，而是在唯一工作区内的out/verification/m8-7/pb4建立私有生产目录，仅写本轮输出。

私有捕获3a1d542985984b38b9693beb9cf6951c复制原7a4432c2的5116文件、78354889字节，全路径集合/大小/SHA相同；复制的所有生产脚本也与捕获原件字节相同。capture.props只重定位绝对项目、源文件、obj与默认输出路径，反向替换必须恢复原recipe全部字节；新recipe54AD5193BBFF2F0D3E510409A678D918BE9DF13B1FA807FB5DE147823B1A76AD，新manifest ECA85C45BAD8A458098117E198DBACEBB4D39C76A8CEF2B5A471DF6EF0B60C8B，与原C3E89618明确区分。通过原Open-CapturedBuild持有文件/祖先读取句柄并验证全部输入，无链接、无活源码编译、无旧回执重签。打包脚本的Git revision/dirty仅为只读父级作者仓库元数据，准确编译内容由捕获哈希标识，不把私有目录当作新Git仓库。

原Prepare-PackageDependencies每配置5任务，只用本地缓存；Debug12.5030144秒、Release12.079505秒，回执ED4E9A27/F59AB30C，未隐式联网。随后原Package-M2_7（EDA5135F084527E699B0D3A0F785FA95E568B0DADB09D22C7C51EE4091595AFC）在正常MSVC x64环境执行，无整条Build.ps1/Build.bat捷径：

| 配置 | 新原生步骤 | 托管任务 | 产品候选 | 打包实耗/秒 |
| --- | ---: | ---: | ---: | ---: |
| Debug | 265 | 5 | 5 | 178.6307601 |
| Release | 265 | 5 | 5 | 201.2077067 |

托管任务为Sample、ShaderCook构建和Editor、ImportWorker、Player发布，原no-restore/warnaserror与配置参数保留；原生从同一私有捕获完整配置编译，未复用旧129E二进制。原cooker生成shader/environment/post/shadow资源，原manifest与可选模块闭包校验保留。每配置5个原候选：editor、player-null、player-dx11、player-null-physics、player-dx11-physics；其中4个用于当前联合恢复，额外无物理DX11是原生产器的正常输出。当前不启用AI或extensions；不宣称全部托管解决方案构建通过。

所有产品文件、清单源码身份、实际PE配置、离线依赖回执、编译日志和新原生树前后复核。原固定m2-7/m8-4等索引、正式151文件/journal、历史候选与失败证据、当前已验收测试、回退与归档全部保留，未启动Editor/Player EXE，无残留本轮构建进程。最终报告out/verification/m8-7/joint-products-current-first/final.json SHA 4E821435E4A6EDB00D23E40DD598EAFE9DA0CB5A9535F9C465E0CE5E3921C2F8；current-inputs.json列出10个产品、双配置新原生树、私有索引及完整文件哈希；post-documentation.json再次复核。

这是产品准备，不是测试、烟测或安装验收：新增测试0、apphost执行0、通过数不变。矩阵仍25通过+24强制PS5.1阻塞+148未验收（131原入口+17补充）。上轮joint-readiness.json中旧索引不匹配的记录原样保留；新输入通过独立current-inputs.json提供，不回写历史诊断。未部署、未提交推送、未访问模型/密钥、未改变安全策略。

下一步逐项核对并执行原GraphicsRecoveryJoint、Off、Low、Medium（原300秒，包含实际apphost），为测试建立私有索引绑定本轮产品，使用同源Rendering.Tests、UiFixture和新原生导入器/插件。当前harness仍由原7a4432c2编译，产品来自私有3a1d5429；必须保留5116文件和recipe重定位的等价证据，不能把两种manifest合并成单一回执。不得使用NonApphost补充入口或旧129E产品替代。M8.7未关闭。

## 前一检查点：同源 Editor 恢复循环及联合测试依赖审计（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618，无产品、测试或构建源码修改，无新构建。复用当前Rendering.Tests与Gameplay.Sample双配置完整图，前后核对全文件、真实PE配置及运行时闭包；原生和支持包保留129E身份，三文件精确源码桥不赋予旧产品包新的验收身份。

| 配置 | 原入口 | 计数检查 | 原超时/秒 | 实耗/秒 |
| --- | --- | ---: | ---: | ---: |
| Debug | NcmaRenderingTests.EditorRecoveryLoop | 39 | 120 | 3.48886 |
| Release | NcmaRenderingTests.EditorRecoveryLoop | 39 | 120 | 3.12466 |

两个原入口各执行一次，2/2通过；每配置39次计数检查=正常恢复13+资源退役失败后重试17+三种拒绝路径9，不冒称39个独立harness用例。保留原dotnet宿主、120秒、正常GC及所有断言，197总清单与两份私有ctest -N/JSON精确核对。每配置10份结果/夹具文件、5份私有Editor日志，JUnit、原始日志和所有副本前后哈希核验；没有缺依赖跳过后宣布通过。

5个真实ApplicationLifetime/EditorRunLoop宿主：先正常运行2帧，实际GPU活动帧的捕获回调在第3帧Present失败；原循环退出后才调用确认，尚未关闭服务，也未隐式终止活动帧。正常恢复和外部GPU目标阻止退役两条路径，后者保留旧设备并要求全新review/token，释放借用后再次批准才重建；四次剩余尝试结束于应用帧6，不重放失败帧。保持同一Document、EditSession、World、Undo/Redo和CPU资产pin，恢复后精确viewport相等；首故障引用保留、API0错误/0警告，普通关闭释放新代设备与pin。三个受控确认回调各令测试时钟增加600秒；这里只断言原循环调度与帧号，并无数值delta或性能阈值断言，不扩大为全游戏模拟时间验收。

其余三宿主分别无确认、返回拒绝、确认回调抛异常：恢复计数为0，仍停在失败帧3，原GPU帧未被自动abandon，World/history不改变。随后测试单独执行显式close-only清理，全部资源释放但Failed/首故障保留，不视作恢复批准。测试不涉及Play、物理、独立产品EXE、人工Windows对话框、真实显卡device loss、目标机FPS或0B分配验收。

源码EditorRecoveryLoopTests.cs DD91EEF303EB9746E62F3E762A83673ED62660E4ABE45443A4C2A52EBB0B551D与原计数一致；复用纯Report.ps1 51FFD671E14F9CED972FFEC4E3D1B4D09B167E1618AF4763CAB5475F17CD2D79，原Common C05D568E仅AST抽取ErlSourceChecks，未执行历史入口初始化。派生JSON比较只忽略对象键顺序，数组/键集合/值/标量类型仍严格，1正例6拒绝控制保持。

联合测试依赖审计单列joint-readiness.json：四个原入口GraphicsRecoveryJoint、Off、Low、Medium各原300秒，均要求ASCII/Binary FBX、Editor、DX11+Physics Player、Null+Physics Player及纯Null Player；原路径包含真实NcmaEngine.exe/NcmaPlayer.exe、普通/成本诊断CLI与未注册HUD拒绝检查。两个现有索引及8个完整产品清单逐文件核对，均绑定旧source129E8C2F/manifest6C9D75F6，而当前目标为B4AB76CA/C3E89618；这不是本轮环境失败，也不是当前源码通过。四个联合原入口及NonApphost补充入口本轮0执行、状态仍未验收。旧清单不重签、不改固定索引，不用非apphost或旧历史通过抵扣。

报告out/verification/m8-7/editor-recovery-loop-current-first/final.json，SHA A025A1217F6864D1BACB63AA5D08C8DBE7009763A373A1A2C6A4FEE20C280B48；post-documentation.json重新解析原输出并核验所有受保护文件。历史恢复循环/联合结果、上轮8次图形恢复、当前完整图、正式151文件/journal、候选、固定输入、索引及归档保持，无残留测试进程。矩阵仅新增一个原入口：25通过+24强制PS5.1阻塞+148未验收（131原入口+17补充）。无模型/密钥访问、安全变更、部署或Git提交推送。

下一步先完成当前捕获源码的原产品构建/打包准备，使用独立输出和私有索引绑定完整依赖，再执行含apphost的High/Off/Low/Medium原入口；缺少依赖继续标为未执行，不修改宿主、超时或断言。M8.7未关闭。

## 前一检查点：同源图形恢复与 Editor 生命周期门禁（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618。无产品、测试、构建源码修改，无新构建。完整Rendering.Tests及Gameplay.Sample双配置图复用前后核对全部文件、真实PE配置与deps.json闭包；Play/Player所需Gameplay.UiFixture来自同一当前Rendering.Tests图，复制到原约定目录，不另用旧源脚本。原生/支持包保留129E生产者身份，三文件源码桥只证明原生等价，不重签旧回执。

| 配置 | 原入口 | 计数检查 | 原超时/秒 | 实耗/秒 |
| --- | --- | ---: | ---: | ---: |
| Debug | NcmaRenderingTests.EditorLifetime | 22 | 120 | 2.23796 |
| Debug | NcmaRenderingTests.EditorGraphicsRecovery | 38 | 120 | 4.82378 |
| Debug | NcmaRenderingTests.PlayGraphicsRecovery | 29 | 120 | 3.31982 |
| Debug | NcmaRenderingTests.PlayerGraphicsRecovery | 39 | 120 | 4.44466 |
| Release | NcmaRenderingTests.EditorLifetime | 22 | 120 | 2.28033 |
| Release | NcmaRenderingTests.EditorGraphicsRecovery | 38 | 120 | 4.69259 |
| Release | NcmaRenderingTests.PlayGraphicsRecovery | 29 | 120 | 2.95027 |
| Release | NcmaRenderingTests.PlayerGraphicsRecovery | 39 | 120 | 4.49883 |

8个原入口各一次，8/8通过，每配置22+38+29+39=128次计数检查，不冒称独立harness用例。原dotnet、120秒、正常GC和全部断言保持；原197清单与8份私有ctest -N/JSON一一核对，缺依赖不跳过。每配置39份结果/夹具文件与8份私有Editor日志，完整JUnit/日志/结果/程序集副本均复核。合成静态与两骨混权蒙皮夹具，不是用户代表性大世界负载或真实FBX导入验收。

EditorLifetime（22）：3个真实ApplicationLifetime。实际Editor提交GPU帧后的捕获故障触发原生Busy关停，完整服务、CPU资产pin及首故障保留；重复关闭和异线程拒绝不改变所有者。显式公共AbandonFrameForShutdown不Present，原关闭链再试后释放全部依赖与pin，诊断不保留私有回调文字；新启动获得新World和同一场景精确viewport。第三实例在真实已拥有的RenderPipelineService提交后使初始化失败，原生Busy保留部分启动宿主，显式终止/关闭后排空，不重新初始化。

EditorGraphicsRecovery（38）：4个真实Editor宿主。拒绝过期/异线程/重放review；实际DX11旧/新设备账本保持，来源变动重新烘焙投影，未变来源保留World；document/EditSession/presenter、Undo/Redo和现有Play不重建、不隐式推进。实际提交失败后显式abandon复制数值诊断，独立GPU lease阻止旧设备退出并保留所有者，释放后新review再试恢复同运行精确像素。Edit/Play场景部分关闭处于Closing/Busy时仍可经批准路径排空，不走Ready-only访问；捕获的准备期重入仍毒化外层操作，保持业务状态与pin，显式重试后恢复。最终释放所有CPU pin；不是完整ApplicationLifetime主循环、真实硬件device loss或人工审批UI。

PlayGraphicsRecovery（29）：正式ApplicationLifetime/EditorRunLoop，Running与Paused两个Play，真实UiFixture.RecoveryProbe与原生动画内核。脚本X==Tick、Z==1、ScaleY==2，过期review或捕获的Pause重入拒绝，不重启脚本/生命周期。两分支共3次受控确认（Paused多一次GPU lease释放重试），确认回调把测试时钟增加600秒，原循环仍不产生模拟时间跳跃、不重复失败帧、不新增dropped time；Running恢复tick增长最多4，Paused精确状态与蒙皮viewport保持。原Step仅一次，Stop恢复原Edit文档/history，最终服务/pin归零。没有人工Windows对话框或交互HUD验收。

PlayerGraphicsRecovery（39）：先验证同一暂停Play的CPU动画/World/像素、新旧设备账本、过期/异线程/重放review拒绝、失败帧与真实目标借用阻止退役、显式重试保留首个数值诊断，终止关闭失败不重新开放呈现。再运行4次完整PlayerRunner：1次恢复成功、3次预期失败（拒绝/抛异常/重入确认）。成功分支两次确认保留原session/world及脚本私有状态，最终正常关闭；负例每次只捕获/提示一次，保留所有者，再经shutdown-only路径排空。runner/decline/throw/reenter四份持久JSON核对：负例exit5是原断言预期，不是假报通过；没有伪造AfterShutdown内存观测，显式清理不回写旧报告，成功分支保留至少两设备代次和最终NoRenderer，诊断不泄漏私有异常文本。模块仅platform/renderer，无物理，不是独立apphost执行。

四份源码与原核对函数固定：EditorLifetime4041FCA8、EditorGraphicsA1219E45、Play499E7CB8、Player0C9F4E51。纯报告器E130ED11/4D205295/E5A2C09E/9C86876D和纯SourceChecks保持原字节；不执行历史Common的入口初始化，只抽取受检独立函数。再次重解析全部原报告，派生比较只忽略对象键顺序，数组/字段集合/值/标量类型保持严格，继续1正例6拒绝控制。不新增WaitIdle、不放宽像素/原生结果/所有权断言，无零分配、FPS或目标机性能结论。

每入口私有完整运行时、对应脚本全图、7个原生DLL、支持包/assets、未执行Build.bat标志、TEMP和结果目录；Sample/UiFixture实际复制进项目的dll/deps逐字节核对，只有预期3+4+1+0个Editor日志，无额外文件/链接。正式安装不启动不改。历史Editor生命周期首次失败及其他历史恢复证据、本轮前窗口批次（含0执行预检失败）、当前完整图、正式151文件/journal、候选/固定输入/索引和归档全部保留，无残留测试进程。

报告out/verification/m8-7/graphics-lifetime-current-first/final.json，SHA A3A90B646D096820DD72EFA5DE1EE03ECAF852F9E3A213AE4C74D476D2B925C8，failure=null/protected=true；post-documentation.json再次重解析并核验受保护文件。矩阵仅新增4入口：24通过+24强制PS5.1阻塞+149未验收（132原入口+17补充）。未访问模型/密钥、修改安全策略、部署或提交推送。下一步Editor恢复循环及联合恢复/质量档位，先核对独立apphost和产品依赖，不能用非apphost分组替代原产品入口；M8.7未关闭。

## 前一检查点：同源窗口与呈现表面门禁（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618。无产品、测试或构建源码修改，无新构建。复用当前完整Rendering.Tests及Sample双配置图，核对全部文件、deps.json闭包与实际PE配置；原生完整产物清单4E3550AE/51DB7436、编译单元与CMake配置逐项核验，仍绑定129E原生产者。三文件源码桥证明原生源码未变，不修改旧回执身份或借用历史测试通过状态。

| 配置 | 原入口 | 计数检查 | 原超时/秒 | 实耗/秒 |
| --- | --- | ---: | ---: | ---: |
| Debug | NcmaPlatformPixelWindowTests | 89 | 30 | 0.0340084 |
| Debug | NcmaRenderingTests.WindowSurface | 69 | 120 | 2.19573 |
| Debug | NcmaRenderingTests.SceneUiSurfaces | 24 | 60 | 0.569128 |
| Release | NcmaPlatformPixelWindowTests | 89 | 30 | 0.0328331 |
| Release | NcmaRenderingTests.WindowSurface | 69 | 120 | 2.0295 |
| Release | NcmaRenderingTests.SceneUiSurfaces | 24 | 60 | 0.573859 |

六个原入口各执行一次，6/6通过，每配置89+69+24=182次计数检查，不冒称独立harness用例。原生实际NcmaPlatformPixelWindowTests.exe、原dotnet及30/120/60秒保留；原197清单与六份私有ctest -N/JSON对应，无缺依赖跳过。首份Run.ps1生成时变量名重复导致语法检查失败（C92DE52F），没有运行测试；保留原件并固定哈希，修正RunV2后，首轮预检仍在CTest命令逐项比较时停止（EBC7E2CF，0次测试）：CTest只把首个可执行文件路径分隔符规范为正斜线，而私有命令保留混合斜线。已独立核对是同一个绝对路径与同一EXE字节；第二轮仅在生成原生命令时使用CTest标准正斜线表示，继续严格比较整个命令及属性，不换宿主/文件，不放宽比较。首轮完整目录及输入均固定保留，第二轮才实际执行测试，无功能测试重试。

PlatformPixelWindow（89）：实际原生测试EXE使用生产PlatformPlugin.cpp的测试专用帧缓冲不匹配注入，不进入DLL。测试ABI1.2/1.3尺寸、未知版本、错误线程/参数、8种非法描述、失败后不留窗口；隐式DPI不冒充精确像素，实际隐藏无边框窗口分别1920×1080及853×479，检查无装饰/不可缩放/不可见、主显示器原点、实际帧缓冲尺寸、独立计时器、借用Busy与释放后失效。普通窗口保留装饰/缩放；1.3覆盖request/cancel/repeat、非法句柄/异线程拒绝、关闭和模块退出后旧句柄拒绝。源码08D2D2D，展开47个Check调用记号减定义/两lambda，加9次status/9次requireClose及循环额外14+13，得到89。原生只输出两条固定控制台总结，native-summary.json明确是独立派生报告，不冒称原测试JSON。无人工窗口/多显示器DPI/性能验收。

WindowSurface（69）：源码E96DB616与原核对函数一致，48条直接策略、16条Editor、5条Player呈现检查。32次零尺寸挂起不构造资源、不提交帧；原正常GC下预热32次后64次Prepare严格所属线程0B。实际4097宽度原生resize错误保留已提交尺寸与原诊断，不自动重试；显式帧外311×193恢复、活动帧拒绝和终止后必须新generation，纯2D无3D分配。真实Editor最小化和零尺寸保留同一viewport target/token，恢复只Present一次且文档字节不变；真实GUI图像pin让旧目标关闭Busy，保留旧与候选所有者及首故障，关停先释放GUI借用后再释放两个目标。真实PlayerPresentation启动Play但不推进模拟，隐藏状态清除物理输入并停渲染，恢复同代次精确静态像素，实际奇数尺寸capture；API0/0。窗口事件来自受控状态输入，不代表人工最小化/拖动、实际设备丢失、完整PlayerRunner或ApplicationLifetime主循环。0B由原测试断言，未在结果JSON新增伪造分配数值。

SceneUiSurfaces（24）：源码275D5ED7，10条成功条件+14条预期拒绝。原33帧真实128×128 GPU/ImGui合成，首帧保留transparent.rgba/composited.rgba各65536字节和pixel.json，独立复查预乘红色/透明空白、蓝场景上的单次alpha合成、普通GUI直alpha恢复及未覆盖蓝像素；不是全图独立oracle。后32帧不上传纹理、不重新生产目标；未准备、重复借用、GUI借用下释放/关闭、组件变化与resize后旧cache拒绝。96×80新目标替换旧所有者，所有lease/target关闭、API0/0且纯2D无3D组。未新增WaitIdle或改变帧数/原断言，不据此宣布正式Editor HUD或D3整体验收。

每配置原测试输出14文件（窗口夹具10、HUD4），另有派生原生总结1份；原始日志/JUnit/输入/输出闭包全量保留。WindowSurface所需Sample从当前捕获完整图复制，实际项目内gameplay.dll/deps逐字节核验；只有1个私有Editor日志，其他入口无Editor日志。完整原生/托管/支持包和系统依赖核对，私有TEMP不允许额外文件或链接。旧支持包只作隔离夹具，不是新B4AB发布候选，惰性Build.bat标志不执行。

报告out/verification/m8-7/window-surfaces-current-second/final.json，SHA 1532E8BB7B939FAE01987499BF36C72AC8A806BD8DACF5DD0C3BBF6D54E3BCC7，failure=null/protected=true；post-documentation.json独立重解析原报告/原始RGBA/控制台并复核受保护字节。原WsfReport908DDBF0/SsfReportAF83A379保持不变；派生比较只忽略对象键顺序，保留数组/键集合/值/类型并继续1正例6拒绝控制。前一账本/呈现（包括首次拒绝及其独立核对）、历史窗口/HUD证据、当前完整图、正式151文件/journal、候选/固定输入/索引和归档未变，无残留测试进程。矩阵仅新增3入口：20通过+24强制PS5.1环境阻塞+153未验收（136原入口+17补充）。无模型/密钥访问、安全策略改变、部署、提交推送；下一步剩余图形恢复/Editor生命周期等宿主门禁，M8.7未关闭。

## 前一检查点：同源资源账本与报告序列化门禁（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618。无产品、测试或构建源码修改，无新构建。复用rendering-gpu-current-first/build的双配置完整Rendering.Tests引用图（原两次构建0警告/0错误），前后核对完整字节、实际PE配置、deps.json运行闭包；旧源历史结果不给当前通过信用。

| 配置 | 原入口 | 计数检查 | 原超时/秒 | 实耗/秒 |
| --- | --- | ---: | ---: | ---: |
| Debug | NcmaRenderingTests.ResourceLedger | 37 | 60 | 0.776345 |
| Debug | NcmaRenderingTests.ReportSerialization | 24 | 60 | 0.391915 |
| Release | NcmaRenderingTests.ResourceLedger | 37 | 60 | 0.730469 |
| Release | NcmaRenderingTests.ReportSerialization | 24 | 60 | 0.364576 |

四个原入口各执行一次，4/4通过，每配置37+24=61次计数检查，不冒称61个独立harness用例。原dotnet/60秒/正常GC/断言均保留；原197清单与四份私有ctest -N和JSON逐项核对，无缺依赖跳过。每配置实际结果为1份ledger.json及4份序列化JSON，完整结果/JUnit/日志/文件集合独立重解析。

ResourceLedger（37）：真实64×64 DX11，直接测试query22/v1的24字节服务表与152字节快照，短缓冲区保持哨兵字节、未知query24、null、无效句柄和异线程拒绝。8类有序逻辑域逐项对照已有原生计数，实际创建蒙皮、纹理/材质/目标、场景管线、环境、UI图像/UI目标和后处理资源；skin输出与mesh重叠，明确禁止跨域求和。复制数组不可修改原生计数，观测不提交新帧、未用API保持未绑定，拥有资源关闭后8域归零；重建pureUI代次只增加4字节图像，不初始化3D资源，旧renderer读取拒绝，API错误/警告均0。报告保留5份复制快照；这是逻辑账本，不代表物理VRAM、驱动/交换链/分配器完整覆盖或无驻留内存。

ReportSerialization（24）：原反射序列化仅作独立测试oracle，4个合成PlayerReport分别比较生成写入器的精确UTF-8字节、实际PlayerReports.Write/Flush字节及既有文件拒绝覆盖。检查默认诊断字段缺席、null/string/未知枚举、中文/转义/emoji、极值字段、空数组、32条有界资源前缀+1条省略；Editor进程/资源诊断JSON也逐字节对照原序列化。NaN/正负Infinity与超预算输入均在输出前拒绝，精确四文件集合证明无半成品。未运行actual archived-file分支，没有启动实际Player会话；本入口不是性能或零分配测试。

源计数固定哈希：ResourceLedgerTests=A7FADB2D，ReportSerializationTests=E6727CD7。账本22个Pass站点+7次未使用API展开+7次域循环展开+1次disposed检查=37；序列化1+四次Compare共12+默认2+进程3+资源2+非有限数3+预算1=24。原纯报告器resource-memory-first/Report.ps1（F03457AE）不改动；派生报告比较仅忽略对象键顺序，数组/键集合/值/类型保持严格，并继续1正例6拒绝控制。

每入口隔离完整运行时、7原生DLL、旧支持包/assets、永不执行的Build.bat路径标志及私有TEMP。序列化入口不向命令行添加原生参数，也不因部署依赖存在而声称实际加载。完整输入/输出无链接或未声明写入；无Editor日志。原生/支持包仍为129E生产者，由精确三文件源码桥说明原生等价，不重签为B4AB发布候选。

报告out/verification/m8-7/ledger-serialization-current-first/final.json，SHA C912373E92BE0F23B24D6DB901823016D6084FA52F99B3B0CF5747BA5BADD6B1，failure=null/protected=true；收尾post-documentation.json再次重解析原报告并核验受保护文件。上一呈现批次的首次拒绝3F1F20E5与独立核对2C7E9FBE、历史资源证据、当前完整图、正式151文件/journal、候选/固定输入/索引及清理归档全部保留，无残留测试进程。矩阵只新增两个原入口：17通过+24强制PS5.1阻塞+156未验收（139原入口+17补充）。无模型/密钥访问、策略修改、部署、提交推送；下一步窗口/呈现与剩余宿主门禁，M8.7未关闭。

## 前一检查点：同源 Player 生命周期/呈现状态/开销门禁（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618，无产品/测试/构建源码修改。复用当前完整Rendering.Tests图；从捕获副本补建Player.Tests（PlayerProbe）及Gameplay.Sample完整引用图，只用既有离线源，明确restore后build --no-restore --no-incremental，实际PE配置及完整依赖逐项核对。首份辅助Build.ps1的循环生成发生语法错误，未开始任何还原/构建/功能测试；该原件固定哈希保留，修正入口BuildV2单独执行，无功能测试重试。

| 配置 | 新构建依赖图 | 含还原秒 | 警告 / 错误 |
| --- | --- | ---: | --- |
| Debug | Player | 64.5 | 0 / 0 |
| Debug | Sample | 11.43 | 0 / 0 |
| Release | Player | 64.8 | 0 / 0 |
| Release | Sample | 11.47 | 0 / 0 |

上述不是全解决方案、可选AI/扩展或新发布包构建。两个程序集完整输出复制到各入口原路径并查验deps.json闭包；测试原本复制进项目的gameplay.dll/deps仍逐字节验证，不使用旧源脚本冒充当前输入。

| 配置 | 原入口 | 主计数检查 | 原超时/秒 | 实耗/秒 |
| --- | --- | ---: | ---: | ---: |
| Debug | NcmaRenderingTests.PlayerRunnerLifetime | 46 | 120 | 2.07703 |
| Debug | NcmaRenderingTests.PresentationState | 55 | 120 | 6.32034 |
| Debug | NcmaRenderingTests.PresentationCosts | 116 | 90 | 7.84968 |
| Release | NcmaRenderingTests.PlayerRunnerLifetime | 46 | 120 | 2.0697 |
| Release | NcmaRenderingTests.PresentationState | 55 | 120 | 5.90707 |
| Release | NcmaRenderingTests.PresentationCosts | 116 | 90 | 7.85037 |

六次原入口各一次，原CTest全部通过；首份聚合报告拒绝了两个PresentationCosts结果（旧计数113），未登记为通过。随后仅重解析原日志/原JSON并逐项核对，形成独立核对报告，6/6获准记入本批范围。每配置46+55+116=217次主检查，PresentationCosts还实际运行并独立核验34次ECS GPU snapshot ledger检查；不冒称独立harness用例。原dotnet、120/120/90秒、正常GC和全部断言保留，原197清单与六份私有ctest -N/JSON对应，缺依赖不跳过，完整结果/JUnit/日志独立重解析。

首次报告拒绝记录final.json（3F1F20E5）原样保留，不能改写成通过。原因已由历史捕获22048789与当前7a4432c2逐字节证明：主测试PresentationCostTests.cs仍为D54D385D；PlayerWindowChecks由83A1E414变为B5EFB9BE，仅三个精确替换：ABI遍历0/2增加3、未知ABI负例由3变4、成功文案带minor变量。新增ABI1.3走原有非零分支恰好三条pass，所以原113扩为116；不存在删除断言或降低门槛。新ReportV2保留所有其他报表规则，额外固定源码哈希/精确差异/展开计数；每配置1个正控制和7个拒绝控制（113/115计数、非零分配、缺账本、日志错误计数、假性能通过、旧绑定）。原绑定和原报告器均不修改，只在新核对过程中使用源代码推导的计数；无再次执行测试。ReportV2 SHA84845690BB17D63FCCEABDF5DDF3EC2506DC66A0795ADE9E1667CF25D7CFF0A9。

PlayerRunnerLifetime（46）：真实完整Run，headless与DX11均加载实际物理插件；10份持久报告（3成功、7预期故障；6 headless、4 graphical）。普通脚本关闭失败保留World/physics/资产与代码pin，拒绝覆盖报告或再次运行；所有者线程显式RetryShutdown、截图回调在真实Submit后抛错导致Busy，公共AbandonFrameAndRetryShutdown不Present地终止，完整排空后得到新World/session，原故障与脱敏报告不可变。7个负例不是测试失败，也不是设备真实丢失或独立apphost验收。

PresentationState（55）：合成与ASCII/Binary两种真实FBX共三组动画，先证明非零动画进度，再完整关闭/重建渲染设备，保留同一CPU动画/World/暂停状态与检查点、精确GPU顶点/最终像素、随后单步继续。原ProggyClean字体HUD保留文本/滑块值，撤销旧输入队列与stamp，拒绝相同字节但不同包身份。两个真实Editor Edit实例覆盖预览进度、重复恢复、文档替换、Undo/Redo与未提交快照过期；不等同正式Play恢复、完整ApplicationLifetime主循环或人工窗口操作。

PresentationCosts（116+账本34）：保留正常GC下预热后的128次Begin/End所属线程严格0B断言，采样不新增绘制或3D资源，旧帧/设备样本不可重标、失败计数未知不能复用成功值。9份Player报告覆盖默认关闭、headless、1920×1080与853×479窗口/无边框尺寸、30fps准入节拍和等待中取消；实际CPU/DX11 Editor各4轮受限主循环，24段启动/13段呈现时间和原始分配分区、GUI惰性A8图集一次准备、完整6行ncloop及关闭后的复制记录。保留失败启动/截图故障行、图形恢复、Play/Pause/Step/Reload/Stop的归属与不改编辑场景断言。这不是全宿主/整帧零分配、物理显示刷新、代表性负载或E5-D目标机性能验收。

每入口独立完整运行时、当前脚本图、7原生DLL、旧支持包/assets、惰性Build.bat标志和TEMP。只有呈现状态2个/开销3个Editor日志进入私有TEMP；失败启动不制造额外成功日志。保留并核对新报告及锁文件，禁止链接/额外写入，正式安装不启动不改。FBX/字体/导入器与系统依赖沿上轮已固定清单核验；原生/支持包保留129E身份，由精确三文件源码桥说明原生源码相同，不改签为B4AB发布候选。

报告out/verification/m8-7/rendering-presentation-current-first/reconciliation.json，SHA 2C7E9FBE361CBF811D5AB73EC31D1F71428FD4412240D24322E6F1CE9FBBF6E1，failure=null/protected=true。原报告器/源码核对函数固定哈希；仅忽略对象键顺序，不放宽数组/键/值/类型，继续1正例6拒绝控制。历史呈现失败/成功、上一场景/内存/GPU证据、当前完整图、正式151文件/journal、候选/固定输入/索引和清理归档均未变，无残留测试进程。矩阵只新增三入口：15通过+24强制PS5.1环境阻塞+158未验收（141原入口+17补充）。无真实模型/密钥访问、安全策略变更、部署、提交推送。下一步ResourceLedger/ReportSerialization，再推进窗口/剩余呈现和宿主门禁；M8.7未关闭。

## 前一检查点：同源场景候选/构造/交换安全门禁（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618。本轮无产品/测试/构建源码修改或新构建，复用rendering-gpu-current-first/build双配置完整Rendering.Tests引用图，前后核对全部字节、真实PE配置及运行依赖。旧源测试不折算当前通过项。

| 配置 | 原入口 | 计数检查 | 原超时/秒 | 实耗/秒 |
| --- | --- | ---: | ---: | ---: |
| Debug | NcmaRenderingTests.SceneCandidateSafety | 35 | 120 | 0.722883 |
| Debug | NcmaRenderingTests.SceneConstructionSafety | 70 | 120 | 2.92906 |
| Debug | NcmaRenderingTests.SceneExchangeSafety | 92 | 120 | 5.45336 |
| Release | NcmaRenderingTests.SceneCandidateSafety | 35 | 120 | 0.792037 |
| Release | NcmaRenderingTests.SceneConstructionSafety | 70 | 120 | 3.16336 |
| Release | NcmaRenderingTests.SceneExchangeSafety | 92 | 120 | 5.84626 |

原入口双配置各一次，6/6通过，每配置197次检查（35+70+92，不是197个独立harness用例）。原dotnet、120秒、正常GC和原断言不变；原197入口清单与六份私有ctest -N/JSON一一对应，缺依赖不跳过。14份原始results.json、6份完整JUnit/日志核对，交换另保留2份明确标为派生的五组聚合记录，不替代原报告。

SceneCandidateSafety（35）：空geometry/caster列表的真实64×64 DX11候选方案；graph/shader/post回调拒绝重入与被捕获违规、旧plan引用与完整像素不变，合法显式变更产生不同图像并能恢复。不是复杂场景图像独立基准。

SceneConstructionSafety（70）：固定ASCII与Binary两种真实FBX、实际导入器及姿态内核；60次导入后检查、10次实际Editor/Player呈现类检查。12种部分构造失败、6次明确Busy关闭，Empty/Failed/Closing/Closed状态、拒绝覆盖/提交、同一所有者显式关闭和资源排空。保持编辑/运行快照字节不变；实际宿主故障仅挂到测试确认空的owner字段，不是完整CLI/独立apphost恢复。

SceneExchangeSafety（92）：依次完整执行scene exchange21、environment startup15、environment startup hosts17、pipeline startup22、post exchange17；每配置5份独立原始结果及顺序/字段/文件集合全部核验。覆盖真实原生Busy下候选与已安装方案同时保留、停止提交、拒绝授权/异线程/重入、显式帧外恢复/关闭、依赖顺序排空，恢复后完整像素和编辑/运行字节不变；环境与后处理使用合成静态quad/NCA，不能宣称真实FBX负载或物理设备丢失。

实际API0错误/0警告由原测试断言，部分报告不序列化该字段，不补造数据。未测零分配/目标机性能/E5-D。每配置构造1个、交换3个Editor日志仅写独立TEMP；只允许这些日志及已知空驱动目录，禁止链接/额外输出，完整保留并复核，不写正式安装。

托管运行时、7原生DLL、旧支持包/assets和惰性Build.bat标志按精确集合复制，绝不执行Build.bat。构造额外使用busy-retention-fourth原生根目录的NcmaImportKernel/NcmaAnimationKernel，首次在本批单独固定完整SHA，核对原生全构建报告3648A0B8及CMake配置/捕获来源；原有native-products仅覆盖子目录，不能倒称其覆盖根内核。原生与支持包保持129E生产者身份，经精确三文件源码桥确认原生源码相同；不是B4AB新发布候选，不改签旧回执。系统CRT/着色编译器/字体及两份FBX也固定校验。

报告out/verification/m8-7/rendering-scene-safety-current-first/final.json，SHA 266CCF391242955DC1BBA40D95BA9C236B1156C2CA5B4F8434E909E4E7183FD9，failure=null/protected=true。三个历史纯报告脚本固定哈希；构造/交换的原源码核对函数仅从AST提取独立函数，不执行历史Common入口。仅忽略报告对象键顺序，数组/键集合/值/标量类型保持严格，1正例6负例控制。首个辅助脚本生成请求发生JS引号语法错误，未执行shell、创建Run.ps1或运行测试；修正后六个功能入口各执行一次。

前一内存/GPU批次、场景历史（含交换两份旧报告器失败）、当前构建图、正式151文件/journal、候选/固定输入/索引和清理归档未变；无残留测试进程。矩阵仅新增三入口为12通过+24强制PS5.1环境阻塞+161未验收（144原入口+17补充）。未访问模型/密钥、改变安全策略、部署或提交推送。下一步PlayerRunnerLifetime、PresentationState、PresentationCosts等原入口，先核对依赖；M8.7未关闭。

## 前一检查点：同源渲染内存/资源更新安全门禁（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618。本轮没有产品/测试/构建源码修改或新构建，复用rendering-gpu-current-first/build已成功的双配置完整Rendering.Tests引用图；复用前后核对全部产物字节、真实PE配置及完整运行时依赖，不以历史129E测试结果抵扣当前验收。

| 配置 | 原入口 | 计数检查 | 原超时/秒 | 实耗/秒 |
| --- | --- | ---: | ---: | ---: |
| Debug | NcmaRenderingTests.RendererMemory | 9 | 60 | 0.400772 |
| Debug | NcmaRenderingTests.MemoryOperationCosts | 64 | 60 | 0.505129 |
| Debug | NcmaRenderingTests.ResourceUpdateSafety | 34 | 120 | 0.542963 |
| Release | NcmaRenderingTests.RendererMemory | 9 | 60 | 0.399223 |
| Release | NcmaRenderingTests.MemoryOperationCosts | 64 | 60 | 0.484954 |
| Release | NcmaRenderingTests.ResourceUpdateSafety | 34 | 120 | 0.619682 |

六次原入口各执行一次，双配置6/6通过，每配置107次计数检查（不是107个独立harness用例）。原dotnet、60/60/120秒超时、正常GC和断言不变，197清单与各私有ctest -N/JSON入口逐项对应，无缺依赖跳过。每次独立完整托管运行时、7原生DLL、旧支持包/assets、仅作目录标志且从未执行的Build.bat、TEMP及结果目录。原生源码未变，以既有精确三文件源码桥关联；原生与旧支持包仍保留129E生产者身份，不是B4AB新发布候选，不改签回执。

RendererMemory的9次检查覆盖无渲染器、实际可用逻辑字节、关闭后ObjectDisposedException/缺失不能当作零，所有者线程限制、报告嵌套复制隔离；35次观测只保留前32次并显式登记3次遗漏，无完整生命周期/物理显存验收声明。

MemoryOperationCosts的64次检查、136条原始操作区间来自8轮×17项完整调用：进程/资源采集器构造、四检查点Observe、Capture、Editor JSON/标准输出、Player内存片段序列化及文件Flush。四轮无渲染器、四轮真实64×64纯UI DX11；正常GC，记录所属线程原始分配/GC计数/时间和读取有效性，并保留8个JSON片段及16条Editor原始输出。没有严格0B断言，不能宣称零分配、代表性游玩、全PlayerReport成本或E5-D性能通过。

ResourceUpdateSafety的34次检查覆盖借用者/异线程直接释放与被捕获重入拒绝、旧材质和新不可变代次共存、原GPU像素不变、原生destroy_mesh明确Busy时完整保留资源/字节账本、结束帧后显式Trim排空；合成bind pose、材质集合、环境两次授权失败和全部float纹理不变；缓存/环境/材质/纹理最终排空且API0错误0警告。合成quad/绑定姿态不等同真实FBX、设备丢失恢复或报告时整个renderer资源为零。

报告out/verification/m8-7/rendering-memory-current-first/final.json，SHA 9DDC594B11D2B2E1A60989F8381B8CC14FD76ED9FEF65481BA32253C9ABCA463；failure=null/protected=true。两个历史纯数据reporter固定哈希并按当前源码站点重新核对，六份原始报告/JUnit/完整日志独立重解析；仅忽略JSON对象成员顺序，数组/键/值/标量类型不放宽，1正例6负例控制。复核全图、历史内存/资源失败成功证据、上一GPU批次、正式151文件/journal、候选/固定输入/索引和清理归档均未改变，TEMP空、无残留测试进程。预检只读Get-Volume在受限会话拒绝，后续正常DriveInfo读剩余空间；未更改系统策略或卷权限。

矩阵仅新增以上三入口：9通过+24强制PS5.1环境阻塞+164未验收（147原入口+17补充）。没有模型/密钥访问、部署、提交推送或M9推进。下一步SceneCandidateSafety、SceneConstructionSafety、SceneExchangeSafety及后续呈现/宿主门禁；M8.7未关闭。

## 前一检查点：同源 DX11 诊断/计时门禁（2026-12-02）

继续7a4432c2527b4a36ae9da359a71d40b4/sourceB4AB76CA/manifestC3E89618，没有产品、测试、构建源码修改。 首轮辅助准备在任何测试前因捕获不含Build.bat停止，失败8DBB515A原件保留；第二轮仅改用已固定C7246DCE的既有惰性根目录标志，不执行Build.bat，复用成功编译。生成第二轮脚本时的未赋值变量错误同样发生在测试前，修正后才创建执行入口；没有重复任何功能测试。显式离线还原后从捕获副本编译Ncma.Rendering.Tests完整依赖图，Debug85.62秒/Release86.13秒，均0警告/0错误；实际PE配置及全部运行依赖核验。不是全解决方案、AI/扩展变体或新发布包构建。

| 配置 | 原入口 | 计数检查 | 秒 |
| --- | --- | ---: | ---: |
| Debug | NcmaRenderingTests.GpuDiagnostics | 15 | 0.564755 |
| Debug | NcmaRenderingTests.GpuTiming | 24 | 0.524018 |
| Debug | NcmaRenderingTests.GpuWorkTiming | 21 | 0.593107 |
| Release | NcmaRenderingTests.GpuDiagnostics | 15 | 0.514979 |
| Release | NcmaRenderingTests.GpuTiming | 24 | 0.547288 |
| Release | NcmaRenderingTests.GpuWorkTiming | 21 | 0.608951 |

三个原入口双配置各执行一次，6/6通过，每配置15+24+21=60次计数检查，不冒称60个独立harness用例。原dotnet、60秒、断言、正常GC和既有WaitIdle不变；原197清单与每个私有ctest -N/JSON单项对应。每次完整运行时、7个原生DLL、原支持包/assets、仅作路径标志且从未执行的Build.bat及独立TEMP/结果目录。六份原results.json、JUnit和完整日志逐项核对，输入文件/目录身份未变，TEMP空、无残留测试进程。

真实DX11覆盖首次故障副本、禁止编造HRESULT、线程归属、显式abandon、设备重建隔离，主提交/蒙皮/UI生产的来源帧、设备代次、单调序号和精确target/contentRevision；原目标像素一致、API错误/警告0、native资源归零断言全部保留。主计时128次读取和128次快照、任务256次读取和256次快照在正常GC下维持所属线程严格0B；这不是全帧时间/FPS、物理拔卡/驱动故障、E5-D目标机或人工界面验收。

报告out/verification/m8-7/rendering-gpu-current-second/final.json，SHA 223DBEED76EE91B96793FA1325CCD0E686389FCF26651BFD91DCA5FC2FC731D8，failure=null/protected=true。原reporter来自gpu-timing-first，固定SHA DE046534D65B2824B51ACAD498C74159AAC9D7ECC10E2B7DC640BBEE1DC7DBE5；当前源码重新核对原Pass站点与测量循环，历史通过信用0。原生源码与129E相同，旧原生/支持包保留原生产者身份且逐字节校验，不改标为B4AB发布候选。

首份文档审计2E0B6500在文档写入前将Hashtable的JSON成员顺序差异误判为数据变化，原失败保留。v2只规范对象成员顺序，仍精确比较键集合/值/标量类型/数组顺序，1个正例和6个拒绝控制通过；重新核对同一批原日志，无测试重跑。

矩阵仅新增这三个当前入口：6通过+24强制PS5.1环境阻塞+167未验收（150原入口+17补充）。前一编辑器修复证据、旧GPU证据、清理归档、候选/固定输入/索引、正式151文件与journal保持不变；无模型/密钥读取、策略变更、部署、提交推送。下一步当前渲染图的内存/资源安全与呈现宿主原门禁；M8.7未关闭。

## 前一检查点：UI 搜索/发布 ID 修复与三项新源码回归（2026-12-02）

首次本批使用129E源码：UI包准备双配置11/11通过，UiSelection均5/6，明确抛出重复键(31,600)。完整编辑器实际双配置475/475、退出0；辅助报告器错误沿用461计数。原报告C967784DABC9F895E3A0F92AE22B857446E9DC60BE0C60DE54F844D768155CC8完整保留；单独reconciliation 7DE52C017B84EF994F38713DBC341522E86B63F29165CC93F8DD959515E0EFFA核对原461顺序、源码新增7导航+6工作台+1平台关闭用例、所有BEGIN/PASS/END与原嵌套故障控制，5种报告负例/配置通过；0次重跑，不将UI真实失败改判。

根因：搜索与发布代次输入同时使用(31,600)。搜索迁至(142,1)，既有发布ID及权限/审批语义不变；未把Dictionary.Add改为覆盖。既有工作台搜索测试调整定位，UiSelection同一用例增强互不串值及场景、文件、Undo历史隔离断言，原审批/失效事件/Off/UndoRedo断言全部保留。

新捕获7a4432c2527b4a36ae9da359a71d40b4：source B4AB76CAE2B2DBAD0E6A460643781659FB3D686BA83495036B83548148C7925F，manifest C3E89618D71B3A11A70FC21F836FB686F651840E0BDEF3D1365F76020BC7258E，5116文件中仅三文件变化，5113逐文件相同。新完整默认Services.Tests图Debug88.09秒/Release87.92秒（含离线还原），以及新ImportWorker图均0警告/0错误；不是全解决方案、AI/扩展变体或新安装包构建。

| 配置 | 原入口 | 用例数 | 秒 |
| --- | --- | ---: | ---: |
| Debug | NcmaEditorServiceTests.UiPackagePreparation | 11 | 1.57999 |
| Debug | NcmaEditorServiceTests.UiSelection | 6 | 0.941415 |
| Debug | NcmaEditorServiceTests | 475 | 116.138 |
| Release | NcmaEditorServiceTests.UiPackagePreparation | 11 | 1.41999 |
| Release | NcmaEditorServiceTests.UiSelection | 6 | 0.843178 |
| Release | NcmaEditorServiceTests | 475 | 112.385 |

原dotnet、完整默认入口、180/60/60秒及断言保持不变；原197清单与每个私有ctest -N/JSON一项对应，独立完整运行时/捕获源码/真实Worker/FBX/原生依赖/TEMP。每配置492用例，6次入口全部通过。包准备核对39已发布包+1保留prepared、11项目；UI选择核对5项目/7包/原saved.ncmascene第二代引用，非真实桌面人工或目标性能验收。

证据out/verification/m8-7/editor-services-repaired-first/final.json，SHA 367A329124C236244A00316C92E5E25DA9EFF92B128D47A0D2EC3123D63741F9；修复及文档核验out/verification/m8-7/ui-widget-identity-fix-first/post-documentation.json。原生源码未变，复用原129E产物并保留生产者身份；out/bin仅为私有夹具中的原环境资源支持包，不把旧包改标为B4AB正式候选。新测试实际加载新B4AB托管图。旧源码/日志/回执、历史SDK输入、清理归档、正式151文件/journal均不变。

矩阵按新捕获重新归属为3通过+24强制PS5.1阻塞+170未验收（153原入口+17补充）；旧104矩阵原样归档，加本批旧源2项确认得到106历史通过，不继承新源码通过数。既有SDK/AI发布候选尚非新源码输入。下一步新源码的剩余渲染/宿主/产品闭包；不得直接调用仍期待129E live hash的旧保护器，使用修复Common的精确三文件桥接并同时保留旧产物身份。无模型/密钥操作、策略调整、部署、提交推送；M8.7未关闭。

## 前一检查点：三个工作流宿主原入口通过（2026-12-02）

继续同一d55c8a0869454284b3b5b12acd965ffe／source129E8C2F／manifest6C9D75F6捕获，无产品、测试或构建源码修改。复用workflow-current-build的完整默认Services.Tests图（构建报告70E7A1B0），核对完整文件集和实际PE配置；没有新编译。60个Workflow测试／服务源码与历史用例清单来源逐文件相同，仅借用用例名称和顺序，不继承旧通过；另固定4个当前分派／夹具／聚合器源码。

| 原入口 | 内部用例／配置 | Debug | Release |
| --- | ---: | ---: | ---: |
| NcmaWorkflowTests.OriginalHost | 14 | 17.83秒，通过 | 17.79秒，通过 |
| NcmaWorkflowTests.ContinuationHost | 29 | 3.56秒，通过 | 3.65秒，通过 |
| NcmaWorkflowTests.DomainSourceHost | 12 | 5.81秒，通过 | 5.72秒，通过 |

全部6次入口执行均一次通过，每配置55个内部用例，入口耗时合计Debug27.19534秒、Release27.16450秒。保留原dotnet、每项180秒、RUN_SERIAL、标签与断言；绑定原197项清单，私有ctest -N／JSON各3项，未以缺依赖跳过。默认Editor保持无可选AI／Extensions产品依赖；测试宿主自己的依赖与产品变体分开核验。

每配置完整私有运行时、同图MCP与Gameplay.Sample、8个原辅助脚本、work／TEMP，原native操作数及字体不变。实际本地MCP管道／stdio子进程覆盖双重审批、精确票据、提交回执、排队取消、TTL、撤销、审计及单次Undo；领域UI文件与作者场景／历史隔离约束通过。任务续接中的执行器仍为模拟，未执行SDK构建任务链、真实源码捕获worker、远程模型或用户密钥操作。

OriginalHost保持原两帧纯UI DX11／ImGui路径，每配置保存一份1280×720 BMP（3,686,454字节），原验证错误／警告为0、场景／历史／Play状态不变断言通过。这不是完整渲染图像、人工桌面或目标机性能验收。完整日志核对55组BEGIN／PASS／END和3个汇总，非仅采信JUnit截断输出。每配置382个夹具文件保留，无相关测试子进程遗留。

测试报告 **3D75F869F7E4EF9AA87130E4BDBFAA10CB71DBA33722BF98B6F27634B7219361**，failure=null／protected=true。证据根out/verification/m8-7/workflow-hosts-current-first；原JUnit、完整日志、输入绑定、图像及输出文件集均固定哈希。当前SDK三组产物与原观察声明、前一SDK／模块证据、清理归档、正式151文件／journal、当前候选、固定／私有输入及8索引保持不变。

矩阵只将这三个原入口改为当前源码通过：每配置 **104通过＋24项PS5.1环境阻塞＋69项未验收（52原入口＋17补充）**；其他状态不变。下一步是当前EditorServices／UI包准备／UiSelection原门禁及后续渲染。未部署、提交或推送，24项PS5.1仍需全部通过才交付；M8.7未关闭。

## 前一检查点：同源 SDK 输入声明完成，整链未执行（2026-12-01 批次）

继续使用d55c8a0869454284b3b5b12acd965ffe／source129E8C2F／manifest6C9D75F6的5116文件捕获，未修改产品、测试或构建源码。原Scope sdk离线准备固定一个extensions宿主依赖图：Debug9.48秒、Release8.54秒，回执02956297／EA81CDDC，未联网或隐式restore。随后原Prepare-WorkflowSdkInputs分别构建完整图：Debug86.45秒、Release86.66秒，均0警告／0错误；不是全69项目或原生全构建。

原观察分支生成两份16字段声明：Debugf5520e60433544d1962c0e177549f60c、Releasee97dfbb0433c4eb3940927571abd52ff。每配置3组产物完整文件集、85个harness文件、7个MCP文件及7个选定原生工具指纹均核验，运行时依赖实际PE配置一致。观察分支只声明准备输入，不执行SDK任务、模型、原生构建或功能测试；完整SDK安装与离线缓存闭包仍未验收。

Debug生产者已经完成后，辅助脚本把空文本输出数组传给JSON写入器失败，原失败报告88A28D4BB29AD0C6AAEF16A794B24CA1A33988BA05EED15C82997CB8C0AF10A3及0字节辅助文件保留。接续脚本先核对原Debug回执／日志／完整文件集，再仅执行尚未开始的Release；未重跑Debug或修改原准备入口。接续报告7025E63BD885E5E6AE46C76183ECEC410708DFCE1CB631D8B526031C698C39E7，failure=null／protected=true。一次权限审核超时发生在创建进程前，允许的一次重试才实际执行，不计作构建重跑。

完整复核23个历史SDK依赖目录与21个旧输入声明目录不变；前一模块证据、清理归档、原候选／索引、当前捕获、正式151文件及journal保持不变。详见[同源SDK输入记录](M8_7_SCOPED_MODULE_SDK.md)。新引用为out/verification/m8-7/sdk-current-first/active-sdk-inputs.json，最终文档核验为同目录post-documentation.json；原失败及旧回执不改写。

矩阵仅新增currentSdkInputPreparation，不改原有字段：每配置101通过／24项PS5.1环境阻塞／72项未验收。本批0功能测试、0部署、0Git交付。下一步对当前图执行OriginalHost／ContinuationHost／DomainSourceHost三个原入口，SDK整链继续等待原PS5.1环境；不缩减门禁、不宣布整阶段通过。

## 前一资源维护：历史依赖缓存归档（2026-12-01）

用户批准“归档旧轮次并清理重复构建产物”。本次选择原准备成功、与当前129E／已安装8BB3源码不同、实际文件集与原回执逐项相符的114个packages缓存；package20、verification76、modules18，合计136,968文件／18,832,987,156逻辑字节。按完整文件集去重得到4份ZIP（303,015,690字节），逐项解压读取核对SHA后才按精确路径逐文件清理；12个非法路径拒绝检查通过，恢复入口仅运行校验模式，未实际恢复或修改权限。

原回执、失败证据、bin／obj／日志、全部SDK准备、14个当前／安装源码缓存、正式151文件、journal和回退备份均保留。删除记录failure=null／protected=true；最终复核及归档引用分别为out/verification/test-retention-2026-12-01/final-audit.json与active-retention.json。精确范围、哈希与恢复方式见[测试资源保留与恢复](TEST_RESOURCE_RETENTION.md)。历史回执不能据归档被认定为当前可用准备，原完整树校验不得跳过；后续构建使用新准备，或先明确恢复单个目标并重新执行原校验。

验收矩阵仅新增resourceRetention索引，原测试状态／政策不变：每配置101通过、24项PS5.1阻塞、72项未验收。本次0功能测试／0构建／0部署／0提交推送，不构成M8.7关闭。

## 当前执行：同源模块发布与迁移客户端通过（2026-12-01）

同源捕获仍为d55c8a0869454284b3b5b12acd965ffe / source **129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704** / manifest **6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF**。无产品/测试/构建源码修改。先对两个旧10AC模块索引、各22文件旧包完整核验及独立备份，再调用原 Scope modules 离线准备；每配置固定两个任务，没有联网、隐式还原或全Build捷径。

首轮Debug准备已成功生成原回执64D2A612，但辅助汇总未创建Debug证据目录而失败：**15CEDF6F062D089DE15749D4740B1F52EF9FD85E8988340226B24901F98B37D9**，0构建/0测试/索引未动，原件保留。另建PrepareRecovery，精确验证已生成回执/文件集/原日志，创建新证据子目录，仅执行尚未开始的Release准备（237811B3）；没有重跑Debug还原。接续报告 **16FF340D049B04D9C213DCAAEE0A5311FE231DFA6F106C50686A588D401B7DC8**。

原准备的完整模块测试依赖图Debug8.35s/Release8.35s均0警告、0错误；原Package-ModuleClient分别4.90s/4.53s完成。各22文件含7个运行时DLL，锁定NuGet原归档/选定运行资产/许可证来源保留，实际PE配置及完整manifest/file-set校验通过。新Debug包a26d86a686914c83841e83ae304591a4，Release包ffe9b4ae3b07427598e625965645eb4d；各绑定当前capture/source及独立离线回执。发布报告 **3EC0D4607F1DCDC072CA111B3C7CD10E76F888FEE9082E960CFFBFCF81EC8FC8**，failure=null/protected=true。

两个索引通过原File.Replace及previous.json备份切换，独立备份与发布器备份均逐字节等于原索引，旧包不变。**后续保护入口改用 modules-current-first/Common.ps1 的 CheckModuleProtected**：旧索引字节转由精确独立备份检查，并单独严格核验实时新索引及包；其余旧保护边界保持。不得继续直接调用仍要求旧模块索引的CheckProtected($base)，也不得省略这两个索引检查。

原 NcmaModuleTests.RelocatedClient：**Debug8.23247s、Release8.26774s，均一次通过**；原dotnet、180秒超时、RUN_SERIAL、工作目录、配置及Python回执不变。绑定原197清单与私有各1项ctest -N/JSON，使用同源实际发布库及测试图的私有运行闭包，无缺依赖跳过。

每配置1,174次检查（其中1,154次实际产品检查），7个程序集全部从独立迁移目录加载并核验路径/SHA。原发布包及Python输入共26个源文件在探测期间独占锁定，不能回退加载；7个DLL分别缺失/改字节，以及manifest改动、额外文件、未知程序集回退均被拒。真实复制Python worker完成3种负载各64次，共192次请求，逐次核验codePoints/UTF8字节数/SHA/只消费一次；正常退出并释放资源。原始延迟/分配报告保留，但包含轮询与测试开销，且分配只计owner线程，不是0B、吞吐或目标机性能验收。

原134个历史输出代次不变，本次每配置新增并保留1个owned-worker和1个relocated-client，共4个；全部负例和报告保留，无相关子进程遗留。原Python环境/输入回执、四个worker源文件、前一gRPC证据、其他6索引、既有/新候选、固定/私有输入、正式151文件及journal保持不变。仅两个已声明模块索引变更，没有正式安装、提交或推送。

测试报告 **8A34ADA1E50AD5F3E2A82D7FA3BB61183C6ABE6E1F023413DAE65C66461C6812**，failure=null/protected=true，证据目录out/verification/m8-7/modules-current-first；完整JUnit/日志/索引备份/包清单/原始探针报告均绑定哈希。

[验收矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅新增原迁移客户端：每配置 **101通过＋24项PS5.1环境阻塞＋72项未验收（55原入口＋17补充）**。下一步独立准备当前源码的SDK依赖与实际工具链输入，再验收真实SDK宿主及剩余渲染门禁；不得用本轮通过替代SDK执行验收。24项PS5.1仍须全部通过才交付，不更改安全策略、不换宿主、不重复未变环境的阻塞执行。M8.7未关闭，不进入M9。

## 前一检查点：真实 gRPC／Python worker 原入口通过（2026-12-01）

继续使用d55c8a0869454284b3b5b12acd965ffe / source **129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704** / manifest **6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF**。无产品/测试/构建源码修改。Ncma.Modules.Grpc.Tests 完整直接依赖图显式离线还原后无增量构建，Debug11.84s/Release11.74s均0警告、0错误；实际依赖程序集配置及运行闭包已核对。不是全解决方案/原生/发布包重建。

原 NcmaModuleTests.Grpc **Debug40.7353s、Release39.8442s，均一次通过**。保持原dotnet、300秒超时、RUN_SERIAL、工作目录、参数和断言，仅替换为当前同源私有运行闭包及独立TEMP/CTest注册目录。绑定原197清单，私有ctest -N与JSON各1项，无缺依赖跳过。每配置完整9个主用例＋6个嵌套契约用例的BEGIN/PASS/END与汇总已核对，16份捕获测试/辅助文件固定。

覆盖准备回执/参数/字节变更拒绝、真实loopback TLS认证及证书固定、协议负例后健康恢复、取消时保留工作、畸形回复、独立Python worker、精确审批后的崩溃/重启/保留回收、安装边界与实际启动超时。测试内既有精确进程故障注入与显式恢复不变；没有新增强制清理脚本，没有模型推理、用户密钥、真实编辑器审批或World修改。

Python环境回执 **B17D3FCC356D237B554A984C2ADD9E6558D5C68516F1045779F50B3581EF0108**、输入回执 **907417F875655C64B21DF2356EAD7370B134AE7D234C6F46BCCABEA975A05A7D** 的完整文件集合/字节前后不变；四个worker源文件与当前工作区核对一致。Python是独立回执约束的已复制输入，不在本次C#捕获集合中，不重标回执、不继承历史通过结论。

每配置新建并保留9个输出代次（2个owned-worker、1个install-refusals、6个python-routing-contracts），迁移客户端0个；原116个历史代次不变。负例生成的大文件、额外目录、私有硬链接等证据保留，不清理或改判。测试后未发现相关遗留子进程。

证据：out/verification/m8-7/grpc-current-first。构建报告 **A6C09F05D20E163B4554D233F9B0A9D50D8EFA950F9FC20AD702091C3758414B**；测试报告 **3B4EE5D39B5299C1E3C1644F0BDF0E2DD3653B605B621C2F9AEB17102A0CC2F7**，failure=null/protected=true。每配置完整JUnit/LastTest/bindings/outputs另存并绑定哈希；无失败测试重跑。

[验收矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅增加该原入口：每配置 **100通过＋24项PS5.1环境阻塞＋73项未验收（56原入口＋17补充）**。捕获源码、上一轮通信证据、既有/新候选、固定/私有输入、8索引、正式151文件及journal保持不变；无部署/提交/推送。

下一步：同源模块发布准备，先备份核验两个旧模块索引，再按原发布入口和受检转换切换，随后执行 NcmaModuleTests.RelocatedClient；实际SDK/宿主/渲染门禁另行推进。当前模块索引仍为旧10AC，不能据本次gRPC通过宣布它们或整阶段通过。24项原PS5.1仍是交付前置，不改安全策略、不换宿主、不重复未变环境下的阻塞执行；M8.7未关闭，不进入M9。

## 前一检查点：通信、模块与原生互操作三入口通过（2026-12-01）

同源捕获d55c8a0869454284b3b5b12acd965ffe / source **129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704** / manifest **6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF**。无产品/测试/构建源码修改。三个测试项目各自显式本地feed还原、无隐式还原/无增量构建完整直接依赖图，Debug/Release共6个图全部0警告/0错误，实际依赖程序集配置核对通过；不是全解决方案/原生/发布包重建。

| 原入口 | Debug / Release | 原超时 | 完整用例 |
| --- | --- | ---: | ---: |
| NcmaModuleTests | 0.88s / 0.87s，通过 | 60s | 18；另8408次成功断言，不当作用例数 |
| NcmaEditorTransportTests | 15.19s / 15.22s，通过 | 30s | 8 |
| NcmaInteropTests | 0.18s / 0.14s，通过 | 30s | 11 |

原dotnet宿主/参数/超时/断言不变，六次执行均一次通过。绑定原197清单及私有3项ctest -N/JSON，完整37个用例BEGIN/PASS/END顺序和总结核对，20个捕获测试/辅助/契约文件固定。未重新点数写入原生目录，无缺依赖跳过。各入口有独立运行/工作/TEMP目录；通信完整复制同一构建图的MCP闭包及两份契约，原生六个fixture DLL保留原路径及字节。

模块使用进程内假适配器；通信使用真实当前用户私有管道及独立MCP子进程，覆盖默认只读、精确审批、共享Undo/Redo、去重/取消、撤销及生产审计。测试配对只作用于隔离端点，不授予真实编辑器/AI权限。Interop覆盖ABI/布局/错误插件、依赖顺序、租约与失败释放，不是渲染验收。

每配置保留3份原始探针报告和9份audit文件，共12新文件/0链接。4个读取场景＋1个历史场景＋1个MCP场景保持8对象/1预热/2样本，分别核对16/17/31条审计请求；MCP子进程exit0正常关闭。32个弱端点全部释放，句柄Debug268→268、Release264→265，维持原+16门槛。原32样本读写/队列观测保留，不宣称整帧0B、E5-D或目标机性能；无真实模型/用户密钥/Python/gRPC调用。

构建报告SHA **8221A042B8C9A7D6758B52E981A300AECD9B370617F541B425F1DB86DFBF84FF**。首轮JUnit均通过，但附加核对误用部署work/out约束检查work/managed程序集，原报告 **EA4D66BB714E1504FE8C1F4B812757D0B38E376E6A08020A80F8D6B1DAF9C814** 保持failed/protected=true。独立communication-current-audit仅改为精确work边界/文件检查，保留canonical out和reparse拒绝；不改共享部署检查器、断言或旧报告，零测试重跑。

复核报告 **2055724B70FDF3439A43D5ADE7973EFC85B1A0B2BA91D0625B8F12062CEEEEC2** failure=null/protected=true；汇总嵌套触发JSON深度12警告，原件保留，不作为完整数值明细。完整Debug报告 **10AD25749271B1A24249AB3F038341FA969A3EC8C5FFD621369B20B6E2478BCB**、Release **E62D85C5CB4B03CD85E3902DCCC634C84D642F2508ED40EA8AB0A7F8444B0694** 与原始探针JSON/全日志为完整证据。文档后审计逐字段核对原文件，以紧凑post-documentation.json绑定完整报告哈希，不再内嵌深层数据。

[验收矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅新增这三项：每配置 **99通过＋24项PS5.1环境阻塞＋74项未验收（57原入口＋17补充）**。旧Gameplay证据、捕获源码、既有/新候选、固定/私有输入、8索引、正式151文件与journal保持原保护边界，无部署/提交/推送。

下一步继续实际模块/gRPC/SDK闭包及宿主/渲染入口。24项原PS5.1仍须全部通过后才交付；不在环境未变时重复阻塞执行、不改安全策略、不换宿主。M8.7未整体验收，不进入M9。

## 前一检查点：Gameplay 剩余22个入口通过（2026-12-01）

继续使用捕获 d55c8a0869454284b3b5b12acd965ffe / source **129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704** / manifest **6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF**。无产品/测试/构建源码修改；复用上一轮两个完整直接构建图（报告2B88C724...，均0警告/0错误），重新核对完整字节和实际配置，**没有本轮重建或全解决方案验收声明**。

| 本轮原入口（NcmaGameplayTests.） | 每配置数量 | 完整检查 |
| --- | ---: | --- |
| Baseline / BaselineV2 | 2 | 各11条运行/Behaviour/读写/替换场景 |
| ReadBaseline / ReadBaselineV2 | 2 | 各9条查询与编辑态读取场景 |
| MemoryV2 | 1 | 6个有符号内存读数分类；不构成内存验收 |
| DenseDiagnostics / ReadDiagnostics | 2 | 2条密集＋20条读取生命周期诊断场景 |
| Joint.100 / Joint.1000 / Joint.4096 | 15 | 每个规模覆盖none、sparse、full、membership、replace |

**Debug 22/22通过（22.52s），Release 22/22通过（24.99s），共44次，每项仅一次。** 原dotnet宿主、`--group`参数、30秒超时、断言、正常GC均未改变。每配置22个外层分组＋68条顺序基线/诊断场景＋15个联合负载完整到达；保留全部BEGIN/PASS/END、总结、联合初始化检查点和完成声明，未以JUnit截断输出代替完整日志。

基线/诊断保持原`measured=false`（小夹具功能模式）；联合负载真实覆盖100/1000/4096对象、原5步运行及值/查询/渲染视图/检查点和编辑文档隔离断言。上述“渲染视图”是托管状态，不是GPU输出；没有启用大规模计时模式、调整样本/预算、新增NoGCRegion或宣称配对性能、E5-D、目标机帧率、整帧零分配通过。

使用每入口私有完整运行目录、工作目录、TEMP/TMP。绑定原197清单及原注册属性，私有22项`ctest -N`/JSON点数和缺失依赖检查通过；未重新点数写入原生目录。29个捕获测试/辅助源码哈希保持，运行前后全部文件字节及目录身份一致，无临时输出和遗留辅助进程。此前Gameplay构建/测试/首轮审计失败/最终审计整树保留；旧失败不改判。

原始JUnit、LastTest、完整运行闭包/输出清单位于 `out/verification/m8-7/gameplay-baselines-current-first`。测试报告SHA **6E4B87980F3CAAC1A4138E3EF91D3D9348E017AB4C75F584C38052108273A7CF**，failure=null、protected=true。文档后审计另记post-documentation.json，不重跑测试或改写原报告。

[验收矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅新增本轮22项：每配置 **96通过＋24项PS5.1环境阻塞＋77项未验收（60原入口＋17补充）**。此前74项及其证据保留；完整捕获源码、既有/新候选、固定/私有输入、8份索引、正式151文件及journal保持原保护边界。未读取用户AI配置/密钥、未调用真实模型、未部署/提交/推送。

下一步继续通信、宿主、剩余渲染和模块/SDK闭包。24项原PS5.1仍须全部通过后才更新EXE及提交推送；不在环境未变时重复阻塞执行、不改安全策略、不替换宿主。M8.7未整体验收，不进入M9。

## 前一检查点：Gameplay 十个功能入口通过（2026-12-01）

同源捕获 d55c8a0869454284b3b5b12acd965ffe / source **129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704** / manifest **6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF**。无产品、测试或构建源码修改。

### 构建和原入口执行

当前捕获副本上的 Ncma.Gameplay.Tests 使用显式本地feed还原，再 `--no-restore --no-incremental` 构建完整直接引用图；独立输出/包缓存，实际依赖程序集配置核对通过。**Debug/Release 两个图均0警告、0错误**。不是全解决方案、原生或发布包重建，不借用历史来源成绩。

| 原入口后缀（NcmaGameplayTests.） | Debug / Release | 完整内部检查 |
| --- | --- | --- |
| Core | 0.52s / 0.51s，通过 | 53命名用例 |
| Schedule | 0.33s / 0.32s，通过 | 6命名用例 |
| Recovery | 4.80s / 4.78s，通过 | 2命名用例 |
| SimulationCosts | 0.21s / 0.20s，通过 | 22条顺序检查 |
| IncrementalGameplay | 0.75s / 0.74s，通过 | 3命名用例 |
| IncrementalCommit | 0.29s / 0.30s，通过 | 12命名用例 |
| StructuralBatch | 0.48s / 0.45s，通过 | 26命名用例 |
| Movement | 0.53s / 0.53s，通过 | 38命名用例，确定性假物理 |
| Ui | 0.27s / 0.27s，通过 | 18命名用例，合成输入 |
| Harness | 0.08s / 0.08s，通过 | 3路由用例＋原有失败汇总自检 |

各配置原197清单绑定、私有10项 `ctest -N` 与JSON命令/属性核对通过。使用原dotnet、`--group`参数、30秒超时和断言，只隔离完整运行目录、工作目录和TEMP/TMP；无原生插件、真实模型或用户密钥输入，无整条Build脚本执行，也不在原生目录重新点数。全部20次执行各一次通过，未重跑；10个外层分组＋161个内部命名用例＋22条顺序检查/config完整到达。29个捕获测试/公共辅助源文件固定，直接从源码导出名称；完整日志逐项核对BEGIN/PASS/END与顺序、19个总结，不以截断JUnit输出代替用例核对。

### 结论边界与证据

Recovery保留原500ms任务超时和15s worker等待上界，验证资源尚待回收时会话恢复、Stop/Reload仍受保护，以及耦合执行的fail-stop规则；没有修改超时或强制终止。Core保留64次清理循环/128个弱引用的原GC回收检查。SimulationCosts在正常GC下保留原128次预热/测量的分配相等性断言，未新增NoGCRegion；日志未输出原始分配值，**不声称0B或目标机性能通过**。Movement不是Jolt真实物理验收，Ui不是物理输入/真实桌面验收。

所有测试运行文件集合与字节未变；Harness仅在其私有TEMP下创建空的路由目录，目录身份保留，其余入口没有文件/目录变化。完整输入/输出清单、原始JUnit、LastTest和每入口结果位于 `out/verification/m8-7/gameplay-current-first`。构建报告SHA **2B88C7240AAB2C6AB39580995AA236A35DAB7B5271F99E0166A90C20FA4B859D**；测试报告SHA **573895EE658304D9D5E84E634893C31EB1944D470210C9C3AACE93C59CA7B9A6**，均failure=null、protected=true。文档后核对另记post-documentation.json，不重跑测试或改写证据。

[验收矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅新增本轮十项：**74通过＋24项PS5.1环境阻塞＋99项未验收/config（82原入口＋17补充）**。此前64项及其失败证据保留，不重跑；捕获源码、上轮核心证据、既有/新候选、固定/私有输入、八份索引、正式151文件与journal保持保护边界。正式EXE未更新，无提交推送。

文档后首轮审计在比较用例清单时拒绝：原辅助函数比较JSON文本，把哈希表字段排列当作数据含义。重新逐字段检查十条记录，字段集合、每字段值和用例数组顺序均一致；没有产品或测试失败。保留原post-documentation.json（SHA **1258C56C8D5DF99FA90AC2403BC1B8C13C49BE26B01FE482549160F3C3F5BA8D**，protected=false），新PostDocumentationSecond只对这类平面记录按完整字段集合逐字段精确比较，数组顺序仍严格，不修改共享比较器、产品断言或旧报告；实际核对结果单独写入post-documentation-second.json。两次审计均不执行产品测试。

下一步继续余下22个Gameplay基线/诊断/联合负载入口和通信、宿主、渲染与模块/SDK闭包。24项原PS5.1仍须全部通过才允许更新EXE及提交推送；不在环境未变时重复阻塞执行，不改安全策略、不替换宿主。M8.7尚未整体验收，不进入M9。

## 前一检查点：ECS、场景文档与编辑器核心通过（2026-12-01）

保持同一捕获 d55c8a0869454284b3b5b12acd965ffe / source **129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704** / manifest **6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF**。产品、测试和构建源码均未修改。

### 构建与完整执行

对 Ncma.Runtime.Tests、Ncma.Scene.Tests、Ncma.Editor.Core.Tests 分别显式离线还原，然后 `--no-restore --no-incremental` 构建完整直接引用图；独立输出和包缓存，实际程序集配置核对通过。**Debug/Release 六个构建图全部 0 警告、0 错误**，不代表全解决方案、原生或发布包重新验收。

| 原入口 | Debug / Release | 完整用例 |
| --- | --- | --- |
| NcmaManagedHeadlessTests | 6.95s / 6.44s，通过 | 208；基础90＋ECS子组118 |
| NcmaSceneDocumentTests | 3.47s / 3.76s，通过 | 94；场景70＋元数据11＋编辑态读取13 |
| NcmaEditorCoreTests | 1.35s / 1.28s，通过 | 55；事务/历史48＋能力读取7 |

原 dotnet 宿主、无附加 benchmark 参数、每入口30秒超时和断言不变；共 **6 次执行，各配置357用例全部通过**。绑定原197清单，私有3项 `ctest -N` 和 JSON 清单逐项核对命令/属性，无缺失依赖或跳过。每入口使用独立完整运行目录、工作目录和 TEMP/TMP。复制现有 Build.bat 仅作为测试向上定位根目录的标记，**从未执行**；逐项检查最近标记确为私有目录，避免历史夹具输出落入源码树。场景7个、编辑器6个生成文件/config及目录身份全部保留；ECS未产生临时文件。未在原生原目录重新点数或覆盖其日志。

完整用例名称和顺序直接从本次42个捕获测试/公共辅助源文件建立；当前与既有24文件 Runtime 规则表逐项哈希一致，既有通过成绩计入0。首轮辅助解析只匹配 lambda，遗漏 Prefab 中 `RetainedFixtureDirectory.VerifyIsolation` 方法引用，预检执行0测试即停止。失败报告 **F7381086906180BB81118266166C681A69BF99761892C499D6FFFEBA1D01B26B** 原样保留；新脚本仅增加该明确注册形态的解析，复用同一六个已验收构建图，不改源码/断言、不重新编译。第二轮执行全部通过，完整日志核对15个子组总结及357个PASS名称/顺序，没有用截断JUnit输出代替完整用例检查。

### 测量边界、证据与后续

原有 Find v2（workers=0/2、4096行、每模式3次回调）严格0B，并保留各自空区间0B/已知正分配80B对照；只在用户此前批准的测量区间使用受检NoGCRegion。其余功能测试保持正常GC。4096实体×20轮查询0B、冷查询/分页存储上界及复制读取的正分配记录均核对；两个调度诊断是实际观测，不改称整帧零分配、目标机或E5-D性能通过。

构建证据：`out/verification/m8-7/core-scene-current-first/build-result.json`，SHA **A6824A5881AE3092388B251F88D4C977CBCA85B717D777D1F2602E740E270873**。测试证据：`out/verification/m8-7/core-scene-current-second/test-result.json`，SHA **B44D731136E70E874EC35EAD434E0F35BE6D7F5F7FAAD68C9B24ADEB2C16ECF2**；均 failure=null、protected=true。各run目录保留原始JUnit、完整LastTest、绑定与完整输入/输出清单；文档后核对另存 post-documentation.json，不覆写旧证据。

[验收矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅将本轮3项升级为通过：**64 通过＋24 PS5.1环境阻塞＋109未验收/config（92原入口＋17补充）**。此前61项不重跑。当前源、历史失败、上一轮服务证据、既有/新候选、固定/私有输入、包索引、正式151文件与journal保持保护边界；无用户AI配置/密钥访问、真实模型调用或部署/Git写入。

下一步继续Gameplay/调度运行、通信和宿主/渲染入口，再补齐模块/SDK闭包。24项原PS5.1全部通过仍是更新EXE及提交推送的硬门禁；不在环境未变时重复阻塞执行，不修改策略或替换宿主。M8.7未整体验收，不进入M9。

## 前一检查点：四个托管服务入口双配置通过（2026-12-01）

使用同一捕获 d55c8a0869454284b3b5b12acd965ffe，source **129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704**、manifest **6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF**、5116 文件。本轮无产品、测试或构建源码修改。

### 构建与实际执行

此前当前源尚无这四个测试程序，因此对 Ncma.Application.Tests、Ncma.Extensions.Tests、Ncma.Assets.Tests、Ncma.Physics.Tests 分别执行显式本地 feed 还原，再以 `--no-restore --no-incremental` 构建完整直接引用图。每个图独立 artifacts 与包缓存，实际读取 Ncma 程序集的 AssemblyConfiguration 并核对输出配置，避免历史部分解决方案的 Release 依赖混入 Debug。**八个图全部 0 警告、0 错误**；不据此宣布全解决方案、原生或包重建通过。

原清单 197/config、私有清单 4/config 均核对。使用原 dotnet 宿主、参数含义、断言与超时；只将完整运行闭包、工作目录、TEMP 及生成输出绑定到新私有目录。Application 使用同一直接图的 Gameplay.Sample；Physics 保持既有同源 native 插件参数。缺依赖不跳过，不以旧测试成绩代替本次执行。

| 原入口 | Debug / Release | 原超时 | 完整用例核对 |
| --- | --- | --- | --- |
| NcmaApplicationServiceTests | 0.74s / 0.73s，通过 | 30s | 27 个顶层＋9 个嵌套场景 UI 用例 |
| NcmaExtensionTests | 0.37s / 0.41s，通过 | 30s | 元数据9、生命周期16、原聚合4、补丁模型10、真实捕获12，共51 |
| NcmaAssetTests | 9.41s / 9.33s，通过 | 180s | 41 个资产用例 |
| NcmaPhysicsTests | 8.45s / 0.99s，通过 | 120s | 原生工作流、高层服务、角色数值3组 |

共 **8 次原入口执行，全部通过、无重跑**；每配置 122 顶层＋9 嵌套用例。完整 LastTest 日志逐项核对 BEGIN/PASS/END 名称、顺序及总结，资产独立核对 41 个名称。27 个当前/历史夹具源文件集合与字节完全一致，仅据历史日志取得用例名单，历史通过成绩计入 0。原始 JUnit、完整日志、命令/属性、运行闭包及生成文件清单均保留。

物理每配置分别测量原生包装层8组、高层服务8组（2D/3D × 0/64/1024/4096对象），全部 `managedThreadBytes=0`。保持原正常 GC 和断言，没有新增 NoGCRegion 或提高配额；这不是目标机、代表性游戏负载、帧率或 E5-D 性能验收。原夹具创建的自有 junction 保留在私有工作目录内，不遍历、不递归清理。

### 证据、保护边界与下一步

证据目录 `out/verification/m8-7/services-current-first`：build-result.json SHA **DAEE71D6CBF1D3088582DC9E6B88D1BCD025C48A43DAC0165F043700D919FC4A**；test-result.json SHA **5729B6BCEE6E30D84DDAF779AFC082C75CE24C7BAD38B9FB7661AD4982007B88**，均 failure=null、protected=true。各配置 run 目录保存输入/输出清单、原入口绑定、JUnit、完整日志与物理测量。

文档后核对：第一次启动因终端仍在旧归档目录而被唯一工作区检查拒绝，0 测试，单独保留 invocation-failure 记录。随后 post-documentation.json 拒绝原生目录全树比较：精确差异只有两个 `Testing/Temporary/LastTest.log`，均为上轮 `ctest -N` 写入的142字节空测试日志，SHA **5D56818259F51C974E38E71AE9BD79313789E65D4AE01AB17FD9E64175CD0728**，时间对应上一轮点数。原生文件集合及其余全部字节未变，原始完整测试日志位于独立证据目录。保留失败报告，独立归因记录为 post-documentation-log-attribution.json；只允许该精确路径和哈希差异，不忽略其他日志变化。第二次核对不再对原目录执行点数，绑定原197清单、未变的注册字节及本轮私有4项点数。最终 **post-documentation-second.json failure=null、protected=true**，无测试重跑、无断言修改。最终说明的文档哈希另记 final-documentation.json，不重写前述核对结果。

[验收矩阵](M8_7_ACCEPTANCE_MATRIX.json) 更新为 **61 通过＋24 PS5.1 环境阻塞＋112 未验收/config（95 原入口＋17 补充）**，只新增上述四项通过；先前57项与失败证据不变。捕获源码、既有与新候选、固定/私有输入、包索引、正式151文件和 journal 均保持原边界。无真实模型/用户密钥访问，无正式 EXE 更新、提交或推送。

下一步继续当前源核心、场景、宿主及剩余渲染入口与模块/SDK 闭包。24 项原 PS5.1 仍受环境阻塞且全部是交付硬门禁，不重复未变的阻塞执行、不改安全策略、不替换宿主；M8.7 尚未整体验收，不进入 M9。

## 前一检查点：三个 CMake 构建合同入口通过（2026-12-01）

仍为捕获 d55c8a0869454284b3b5b12acd965ffe / source 129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704 / manifest 6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF。本轮无产品、测试、构建源码修改；只由原合同在新私有目录编译测试夹具，不新增全解决方案或发布产品重建结论。

### 结果与范围

原清单 **197/config**，首轮私有清单 **3/config**，定向重测私有清单 **1/config**；保留原 CMake、MSVC、Ninja、VC 环境入口、依赖前缀文件、工作目录、断言和超时。只把 WORK_ROOT 与 TEMP/CTest 日志绑定到新目录。DependencyTracking 仍是原 300 秒入口超时，两项着色器仍使用原脚本内部时限，不新增安全策略或宿主替代。

| 原入口 | Debug / Release | 核对的实际行为 |
| --- | --- | --- |
| NcmaDependencyTrackingTests | 通过 / 通过 | 10 个配置/构建/依赖步骤；错误前缀产生两条零依赖记录；正确前缀令 C/C++ 重编译且记录目标头；相同配置无工作；改头文件再次各编译一次 |
| NcmaGuiShaderBuildTests | 通过 / 通过 | 7 次调用退出码 0,0,1,1,1,1,1；两份有效字节相同；两个语法错误、空源、缺少父目录与目录输出均拒绝；不产生旧字体 blob |
| NcmaClosedShaderBuildTests | 通过 / 通过 | 6 次调用退出码 0,0,1,1,1,1；16 个固定 shader 引用确定；实际构建含非法 HLSL 的工具后验证失败不覆盖旧输出、不产生新输出 |

ClosedShaderBuild 的非法 HLSL 工具按原脚本在两个入口配置中均以 Release 编译，未修改该规则。预期失败的着色器调用不是产品编译错误或跳过；本轮不据此声称全解决方案 0 警告/错误。有效生成的 first.h/second.h 完整哈希相同，全部负例后仍相同，absent.h 和 missing-parent 未出现。

### 两轮执行与归因

首轮 build-contracts-current-first/final.json SHA **41F27DA8E192920667856AECDB196FDA5FF7FB5A92DBB3D5880C9D29E65CAE6E**：实际 6 次执行，四次着色器通过、两次依赖追踪失败。原因是本轮证据脚本重绑定 WORK_ROOT 时使用 Windows 反斜杠，原 CMake 入口的输出参数使用正斜杠；脚本将混合分隔符的预期路径与规范化后的实际路径直接比较，因此拒绝。原 correct-deps.stdout 已包含 C/C++ 各一条有效 tracked.h 记录；不将此失败归因于缺失依赖或权限。

仅将新私有 WORK_ROOT 参数恢复原来的正斜杠语法，未修改捕获脚本、前缀、断言或超时。build-contracts-current-second/final.json SHA **F47E608E17CDE55DFC3C518309753F2FAAD99711C72D6AE55F55FCDF2E5E8A44**：只重测依赖追踪，Debug 4.36 秒、Release 4.26 秒，均通过；10 个步骤的 exit/stdout/stderr 完整保留，全部步骤 exit=0。首次两次失败不改判，四个已通过着色器结果不重跑。

独立归因报告 build-contracts-current-audit/result.json SHA **55A7759C551841ACC6411984A92D161CFA5926EB5175283669B3CE2CC0A40C1A**，failure=null / protected=true：实际执行共 **8 次（含 2 次失败），最终接受 6 个结果、3 个原入口/config**。逐项核对原 JUnit、完整日志、命令/属性、负例退出序列、测试生成文件和源/产物哈希。归因审计自身执行 0 测试，没有重写任何原报告。

### 保护边界与下一步

完整原生文件树、13 个明确核对的捕获输入、原外部工具、此前原生九项与失败证据、46 个旧候选、26 个新候选、12 个固定目录、12 个私有可选输入、8 个索引，以及正式 151 文件/journal 均保持不变，无遗留测试进程或清理操作。工具链只声明被核对的工具和实际调用，不声称 hermetic SDK 环境。

[矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅增加上述三个入口：每配置 **57 通过＋24 必需 PS5.1 阻塞＋116 未验收（99 原入口＋17 补充）**。正式 EXE SHA F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182；journal SHA 6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399。不更新 EXE、不提交推送，不调用模型或访问密钥。

下一步继续同源核心/应用服务、资产、物理、宿主与剩余渲染原入口，再完成模块/SDK 闭包。24 项原 PS5.1 必须全部通过才能交付；环境未变化时不重复原阻塞、不改策略或替换宿主。M8.7、人工/长稳和 E5-D 均不因本轮子集通过而宣布完成。

## 前一检查点：九个原生运行入口通过（2026-12-01）

沿用 d55c8a0869454284b3b5b12acd965ffe / source 129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704 / manifest 6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF。本轮没有产品、测试或构建源码修改，也没有重新构建；不新增全解决方案 0 警告/错误结论。

### 原入口与受测范围

原注册表 **197/config**、私有注册表 **9/config** 均已点数；保留原二进制、工作目录、参数、属性、超时和断言。唯一命令参数重绑定是 NcmaFbxImportTests 的生成输出目录，避免写入不可变捕获源；源 FBX 仍来自同一捕获。每配置使用新 TEMP、输出和 CTest 日志目录，不修改固定测试输入。Release 的 TestAssertions.h 强制包含与取消 NDEBUG 已核对。

| 原入口 | Debug / Release | 验证范围 |
| --- | --- | --- |
| NcmaPoseKernelTests | 通过 / 通过 | 姿态 ABI、TRS、插值、批次、线程归属与释放 |
| NcmaImportKernelTests | 通过 / 通过 | ASCII/Binary 原始流、分页、取消和资源清理 |
| NcmaImportContractC | 通过 / 通过 | C 编译布局约束及运行期 ABI 主版本；原程序无输出 |
| NcmaPhysicsNativeTests | 通过 / 通过 | 物理 ABI、回滚、故障停止与生命周期 |
| NcmaCharacterNativeTests | 通过 / 通过 | 实际 Jolt 角色、地面/墙/坡/台阶、预算与 32 轮生命周期 |
| NcmaPlatformPixelWindowTests | 通过 / 通过 | 每配置 89 项窗口与关闭确认检查；不是人工/性能验收 |
| NcmaArchitectureTests | 通过 / 通过 | 原架构/RHI 合同、渲染图与 2D/3D 物理基础检查 |
| NcmaAnimationTests | 通过 / 通过 | 采样、蒙皮矩阵、遮罩、根运动、事件、转换、历史和 ABI |
| NcmaFbxImportTests | 通过 / 通过 | ASCII6100/Binary7400、骨骼/拓扑/权重、参考蒙皮、动画、UUID、Unicode 与拒绝分支 |

实际 **18 次执行，各入口每配置仅一次**，CTest 全通过，Debug 总耗时 4.89 秒、Release 1.41 秒；耗时仅为测试记录，不是性能达标数据。不推导未打印的内部用例总数，也不把静默 C 合同当作未执行。

### 验证脚本失败与独立核对

首次 native-contracts-current-first 在执行前把单项属性数组比较成字符串而停止，**0 测试**；报告 F030AFA3E6BF387ADB41D88FE0D3729C43B31661117E3FABFC1E34C149A4C8B2 保留。

修正证据脚本后，新目录 native-contracts-current-second 的 Debug/Release JUnit 均为 9 tests / 0 failures / 0 skipped。原汇总报告 **572E4FB34520035D3A6813C1E1BB2791B86961B8A0B1659789AF33D8F56994C9** 仍保留失败：它只从 JUnit 查找末尾标记，而 CTest 将 FBX 成功输出截断为 1024 字节；完整 LastTest.log 中两个导入报告与最终成功标记均在。该异常归因于汇总，不是产品测试失败。

第一次只读核对又因 NcmaImportContractC 原本无输出、解析器多要求一个换行而停止；native-contracts-current-audit/result.json **D7E4C5F3D4B1F978829F5691D3ED919E00B880523F71910EE30BF037BD05AA52** 保留，0 新测试。

最终 native-contracts-current-audit-second/result.json **A8F2900DAAB35C066BEBF1EEB9E8541953A737C92EF3840281C73A21BB985F2D**：failure=null、protected=true。逐项核对原 JUnit 终态、完整日志分段与全部成功标记、FBX 截断前缀与完整输出一致、两个导入报告、原命令/属性/程序哈希、原生完整文件树及两个测试生成文件。未重跑测试、未修改原失败或放宽任何断言。审计自身不计入测试执行数。

### 保护边界与后续

[矩阵](M8_7_ACCEPTANCE_MATRIX.json) 仅新增上述 9 项通过：每配置 **54 通过＋24 必需 PS5.1 阻塞＋119 未验收（102 原入口＋17 补充）**。原生完整输入、捕获源、此前工作流与失败证据、46 个旧候选、26 个新候选、12 个固定测试目录、12 个私有可选输入、8 个索引以及正式 151 文件/journal 保持不变。

正式 EXE SHA F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182；journal SHA 6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399。本轮未部署、提交、推送、调用真实模型或访问密钥。

下一步是 DependencyTracking、GuiShaderBuild、ClosedShaderBuild **3 个原 CMake 构建合同入口**，须先核对脚本写入/清理范围，仅使用新私有输出；随后核心/宿主/剩余渲染与模块/SDK 闭包。M8.7 尚未完成；24 项原 PS5.1 必须全部通过才能交付，环境未改变时不重试原阻塞，不改策略或替换宿主。人工、长稳与 E5-D 仍各自独立。

## 前一检查点：工作流十三个原合同入口通过（2026-12-01）

仍使用 d55c8a0869454284b3b5b12acd965ffe / source 129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704 / manifest 6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF。没有修改产品、测试或构建源码。

### 默认程序集缺口与补建

首轮助手误以为现有 Rendering.Tests 引用图包含默认 Editor.Services.Tests，实际目录不存在；在运行产品用例前停止，**0 测试**。workflow-current-first/final.json SHA CBD80C1093AD4D0D91264F55C01159B3841FBE31C97D6444E46D1FD1E5BC147B 保持失败，旧助手/输入不覆盖。

改为单独从捕获副本构建默认 Editor.Services.Tests 完整引用图：显式本地 feed 离线还原并保存结果，再执行 --no-restore / --no-incremental 编译；AI/扩展开关均为 false，输出和包缓存均为新目录。Debug 87.9043 秒、Release 86.7380 秒，均 **0 警告/0 错误**，实际程序集配置与完整文件集合已核对。不是全 69 项目、原生重建或发布包更新。

构建报告 workflow-current-build/result.json SHA **70E7A1B0A9B506739B282D3F13B9BB8F30A04F4CE6A1A0DBEF1AAD7738062EA3**，failure=null / protected=true。后续默认宿主测试可使用该目录 build-Debug/products.json、build-Release/products.json 中明确绑定的当前输入，不再从不含该程序集的渲染测试图推断。

### 原入口验证结果

原注册表仍为 197 项/config，本轮私有清单精确选中 13 项/config。保留原 dotnet 宿主、选择参数、标签、串行属性及 **30 秒超时**；只绑定新私有运行程序集、工作目录和 TEMP。原生插件参数不变且完整核对。测试不缺依赖跳过，不替换 PS5.1。

| NcmaWorkflowTests 原入口 | 内部用例/配置 | Debug / Release |
| --- | ---: | --- |
| Contracts | 8 | 通过 / 通过 |
| Lifecycle | 15 | 通过 / 通过 |
| Output | 10 | 通过 / 通过 |
| Restore | 15 | 通过 / 通过 |
| Toolchain | 11 | 通过 / 通过 |
| Offline | 11 | 通过 / 通过 |
| Observation | 8 | 通过 / 通过 |
| ManagedClosure | 5 | 通过 / 通过 |
| Staging | 5 | 通过 / 通过 |
| Native | 7 | 通过 / 通过 |
| CaptureContracts | 4 | 通过 / 通过 |
| SourceCreationContracts | 21 | 通过 / 通过 |
| SdkInputContracts | 5 | 通过 / 通过 |

每配置 13/13 原入口、125 次内部用例；实际执行 26 次，全部终态通过。CTest 单项耗时合计 Debug 3.748135 秒、Release 3.302441 秒，不含准备/审计。先核对当前与旧捕获的 60 个 Workflow 测试/目录规则/助手源码文件集合与字节相同，才复用旧报告的**用例名称清单**；旧通过结果计入 0。实际全量日志逐条核对 BEGIN/PASS/END 的名称、顺序和汇总，JUnit 无跳过。测试中的预期嵌套负例仍保留，不把其诊断当作外层测试失败。

报告 workflow-current-second/final.json SHA **3AE435D5C925713DE24C6D39760D762C7C01CF10EB28A0589C5DFA1A2C15340D**，failure=null / protected=true。精确绑定、原命令、完整日志、JUnit、文件快照和结果均在该目录；文档后独立复核见 post-documentation.json。

### 验收边界与下一步

本轮是原工作流合同入口验收：包含合成作业/工具链观测、输入与回执拒绝、真实文件持有与隔离目录检查；**不代表实际 SDK worker、PS5.1 脚本、独立发布 EXE、新候选包或真实模型验收**。实际 SDK 链另行执行。

新默认图、原生插件、旧/新候选、八份索引、12 固定测试目录、12 私有可选输入、前轮可选运行证据、正式 151 文件及 journal 均受保护；没有正式部署、提交或推送。

[矩阵](M8_7_ACCEPTANCE_MATRIX.json) 由 32 更新为 **45/197/config**；24 个原 PS5.1 继续阻塞，128 项当前来源未验收（111 原入口＋17 补充）。此前 32 项、默认 13 项不重跑、不改写归属。下一步推进其余原生/核心/宿主入口并准备当前模块/SDK 输入。PS5.1 仍须在受支持原环境全部通过后才交付，不改策略、不换宿主、不对未变化的阻塞条件盲目重试。人工、真实模型、长稳、E5-D 和 M8.7 整体验收仍独立未关闭，不进入 M9。

## 前一检查点：AI/扩展九个原运行入口通过（2026-12-01）

继续使用捕获 d55c8a0869454284b3b5b12acd965ffe / source 129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704 / manifest 6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF。复用已经验证的完整可选构建图；没有修改产品、测试、构建源码或重新编译。

### 原入口与实际范围

| 原入口 | Debug | Release | 内部用例/配置 |
| --- | --- | --- | ---: |
| NcmaAiEditorTests.Presenter | 通过 | 通过 | 8 |
| NcmaAiEditorTests.Credentials | 通过 | 通过 | 6 |
| NcmaAiEditorTests.HostLifetime | 通过 | 通过 | 9 |
| NcmaAiEditorTests.DomainPresenter | 通过 | 通过 | 9 |
| NcmaAiEditorTests.OfflineHost | 通过 | 通过 | 4 |
| NcmaExtensionTests.Editor.extensions | 通过 | 通过 | 16 |
| NcmaExtensionTests.Player.extensions | 通过 | 通过 | 1 |
| NcmaExtensionTests.Editor.ai-extensions | 通过 | 通过 | 23 |
| NcmaExtensionTests.Player.ai-extensions | 通过 | 通过 | 1 |

原 197 项注册表中精确选中九项，私有 CTest 清单每配置九项，命令形状、标签、串行属性、**原 60 秒超时**和全部断言不变。仅将运行程序集、可写夹具目录和 TEMP 绑定同源隔离输入；原插件参数仍指向当前捕获构建。完整复制/核对 runtime、Gameplay.Sample、MCP 闭包，并根据当前编译条件展开用例清单，逐项核对 BEGIN/PASS/END 与原汇总。

Credentials 使用模拟原生边界，不访问用户密钥或弹出真实凭据窗口。AI 测试使用确定性模拟回复，不调用真实服务。Player 两个入口调用原进程内 PlayerRunner，验证生成组件、无编辑器依赖、Null 渲染器、一个对象/一个 tick 和正常关闭；不是独立发布 EXE 或新发布候选验收。

### 两次失败与修复边界

1. optional-runtime-current-first 在执行前错误地以测试目录内存在 Ncma.AI.dll 判定产品启用 AI。测试项目无条件引用 Editor.Modules，而扩展产品自身的 NcmaEngine.deps.json 不含 AI。该次 **0 测试**，失败报告 SHA 14629E8CAFA8AAF82124B4707AAEE7B44FEB68C4C553F58BF606EE8FAA7568D4 保留。第二版分别校验测试依赖、产品依赖清单与编译变体，不删除依赖检查。
2. optional-runtime-current-second Debug 前三项通过；DomainPresenter 完整执行九个用例，六通过、三个动画用例失败。其隔离目录漏放 out/managed/editor-mcp/Ncma.Editor.Mcp.dll，原 GraphInspection 夹具启动后将非 JSON 输出读作 JSON。报告 SHA 8B45CA22B587068870ECB81232F9668EF216B7098C61A010ED62E7E75049F661 保持失败，日志与全部输入保留；只读核对无残留测试进程。
3. 第三版在全新目录补齐**同构建图 MCP 完整闭包**及实际配置检查，然后只运行 Debug 剩余六项、Release 九项，全部通过；先前三项通过结果经重新审计复用，没有重跑。原超时、断言、宿主和产品均未改。

本轮实际执行 **19 次＝18 次通过＋1 次失败**，不是“首次全绿”。最终认可九项/config、77 次内部用例/config；旧失败不改判、不删除。

### 证据、保护与下一步

第三轮 optional-runtime-current-third/final.json SHA AAA45E1FB42D345E62A909333B075BF78A16A5B676CB49928DDE297CD2C8857B。独立协调审计 reconciliation.json SHA **29E91E15056C925B6CA48DE41B9D9F548EB2185397DC20008B6E3543178689BE**，failure=null / protected=true；重新核对两轮被采用结果的原始 JUnit、完整日志、用例名称、输入集合/大小/哈希和先前失败目录。文档后审计另见同目录 post-documentation.json。

固定 12 个测试目录、12 个私有可选构建输入、八份索引、上轮新 26 个候选及旧 46 个候选、正式 151 文件与 journal 保持不变。仍使用 optional-products-current-first/CheckProtected + CheckIndexTransitions 保护边界；不是将新结果套给整个新发布包。

[当前矩阵](M8_7_ACCEPTANCE_MATRIX.json) 从 23 更新为 **32/197/config**；24 个原 PS5.1 阻塞、141 项当前来源未验收（124 原入口＋17 补充）。默认 13 项仍保留原证据。下一步继续其他原运行入口并补齐模块/SDK 输入；PS5.1 必须在受支持的原宿主环境通过全部 24 项，环境未变时不重复失败、不修改安全策略或换宿主。未更新正式 EXE、未提交推送；人工、真实模型、长稳、E5-D 和 M8.7 整体验收仍未关闭，不进入 M9。

## 前一检查点：同源可选候选打包与独立 AI EXE 预检（2026-12-01）

继续使用 `d55c8a0869454284b3b5b12acd965ffe` / source `129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704` / manifest `6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF`，5116 个捕获文件未改。未修改产品、测试、构建源码或正式安装。

### 依赖、候选与四份测试索引

原 `Prepare-PackageDependencies -Scope package -IncludeAI -IncludeExtensions` 每配置十个离线作业，回执绑定当前捕获、配置、私有输出和本地 feed；原 `Package-M2_7` 用这些回执执行 `--no-restore` 构建/发布、同捕获原生依赖刷新和 shader cook。没有整条 Build 捷径、联网还原或旧包混装；不是干净原生重建，也不是全 69 项目重验。

| 配置 | 新代次 | 候选数 | 原打包耗时 |
| --- | --- | ---: | ---: |
| Debug | `9d86897a804d441eaf780b17e5e2b9c9` | 13 | 353.2482 秒 |
| Release | `65bbae29a18a47df8f4490d08b2750e6` | 13 | 351.9381 秒 |

每代次包含五个默认候选、一个 AI Editor、五个 extensions 候选、AI＋extensions Editor 与其同构建上下文 Player，共 13 个。核验完整 manifest/文件集合/大小/字节、配置、来源、可选依赖和同上下文 Editor/Player 扩展 DLL 哈希。编译日志未发现警告或错误。

精确变化范围只有 `out/verification/{m2-7,m8-4}/{Debug,Release}/packages.json` 四份测试索引。切换前分别 CreateNew 备份，原生产者生成的 previous-default/previous-ai 备份再次逐字核对；两个 client-package 与两个 managed-inputs 索引不变。原 46 个候选、12 个固定测试树和 12 个新私有可选测试输入全部保留。未激活新的固定测试程序集。

**后续保护检查必须使用本轮 `Common.ps1` 的 `CheckProtected`＋`CheckIndexTransitions` 或 `active-products.json` 检查点。旧 `default-gates-current-first/ProtectCurrent` 固定期待旧四份索引，已不适用于这次明确记录的索引变更；不能靠删除它的断言继续。** 原报告与备份仍保留旧值。

### 独立 AI EXE 预检

只复制每配置 AI=true、extensions=false 的完整候选至新的独立目录，实际执行 `NcmaEngine.exe`，不换成 `dotnet DLL`、不加启动钩子。每次保持 30 秒上限；超时策略仅正常关闭并保留失败，不强制杀进程或自动重试。本轮四次均正常终止。

| 配置 | `--validate-package` | 打包项目 DX11 8 帧 |
| --- | --- | --- |
| Debug | exit 0，0.1291 秒 | exit 0，1.0382 秒 |
| Release | exit 0，0.1034 秒 | exit 0，0.8386 秒 |

两次烟测均报告 `candidate_dx11_scene frames=8; resources released`，完整独立副本与原候选字节前后未变。预检报告 `optional-products-current-first/apphost-preflight.json` SHA **`69A4A72338BBAF46863F75F22DFBA89C74922E773EE4CBDD0B609707B09D50F4`**。没有模型调用、用户配置/密钥访问、人工界面签收或性能结论。

这是四次**独立候选预检**，不是原 PS5.1 脚本的替代执行，不勾选它们，也不增加 197 项原矩阵的通过数。

### 审计修正与最终证据

首个最终审计误将 `tools/import-worker/NcmaImportKernel.dll` 当作托管程序集读取配置，产生 `PE image does not have metadata`；`final.json` SHA `F6926091F412FF184BB2C7E02CB524D61390A1C21A5B4942031A300FC13C8BEB` 保持失败。第二版只对这个精确原生文件核对同配置捕获原生产物 SHA 和无托管元数据，其他托管配置检查不变；没有重建或重跑 EXE。一次自动审批超时发生在执行前，确认未创建助手/结果后仅按允许次数重试，未更改权限策略。

最终 `optional-products-current-first/final-second.json` SHA **`A2847EC9B045E434421B7D47BEEE31F6DCC1DBB59C955165B20C83CFF7461D53`**，failure=null / protected=true。重新 `ctest -N` 与 JSON 点数 Debug/Release 各 197，名称集合一致；仅枚举，不宣称所有运行依赖已准备或执行通过。完整新产物/索引映射见同目录 `active-products.json`，文档后审计见 `post-documentation.json`。

Release AI 候选：
`F:\NcmaEngineRelease\source\out\package\m2-7\Release\65bbae29a18a47df8f4490d08b2750e6\editor-ai`。其 EXE SHA `77B5327CF5B101D81488C854ABAD2656940568E97C68D5C3DC519D297575C395`，manifest SHA `FD76D8E89856163528A5FE01938158BC182F73F5B093EEB5B3708FB3BD3AC5FA`。不能只凭 EXE 哈希代替完整候选身份。

### 验收边界与下一步

当前来源通过仍为 **23/197/config**，24 个原 PS5.1 仍阻塞、150 项未验收。23 项保留各自受测输入和产物归属；本轮新包没有因此获得原 197 项验收。候选“已构建、独立预检通过”与“可正式交付”分开。

下一步通过原备份/集合/哈希协议衔接同源 AI/扩展测试输入，运行其余非 PS5.1 原入口，并补齐当前模块/SDK 输入。PS5.1 必须在受支持原宿主环境通过全部 24 项；不改变策略、不换宿主、不对未变化的阻塞条件盲目重试。全部必需门禁通过前不更新正式 EXE、不提交推送。正式 151 文件、EXE `F60240AE...`、journal `6FD35018...` 不变；人工、真实模型、长稳和 E5-D 继续独立验收，不进入 M9。

## 前一检查点：可选模块测试输入补齐与原 AI 合同复验（2026-11-30）

本轮从同一 `d55c8a0869454284b3b5b12acd965ffe` 捕获构建，source `129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704` / manifest `6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF` 不变。未修改产品、测试或构建源码。

### 12 个完整引用图及中断记录

原 `Prepare-PackageDependencies -Scope verification` 分别准备 Debug/Release 六个固定作业，仅使用已核验本地 feed 和私有缓存；随后各图以原参数、`--no-restore --no-incremental` 编译。范围为 AI Editor.Services.Tests、AI.Tests、extensions 的 Editor.Services.Tests/Player.Tests、ai-extensions 的 Editor.Services.Tests/Player.Tests。最终 **12/12，全部 0 警告/0 错误**，不是全 69 项目、原生重建或产品发布。

首个助手的输出字符串语法错误在执行前被拦截，原 `Prepare-And-Build.parse-failed.ps1` 保留。真正构建会话后来失联，原进程不在，原总报告未生成：Debug 六项、Release 前四项有完整成功回执；第五项无终态，第六项未启动。没有推定失联原因，也不补写原总报告。`optional-current-inputs-second` 在全新依赖/输出代次只补建两个剩余 Release 图（91.7824 / 62.1502 秒），保留旧全部产物和日志。

其后保护审计发现原未终态 `build.binlog` 的旧长度记录为 0，而当前为 1,574,879 字节；两者 SHA 同为 `AC7BA4D57335F5B1FAB8A844501DE00970075C473FD36674FB14C96E9D9E8A1F`。`optional-current-inputs-second/result.json` 保持失败。独立协调报告进行两次流长度/哈希/刷新后 FileInfo 核对，并检查其余全部历史文件路径、大小与字节；仅此一个长度观测不一致。精确时序原因未证明，不将原失败改判，也不宣称所有历史元数据未变；原中断构建仍未被接受。

可用于后续测试的是十个已终态旧作业＋两个全新终态作业。`optional-current-inputs-reconciliation/result.json` SHA **`89377B4C833361ECD35706AF5A523C8AB1CF6DF975D102A5F117C96B7A8074CA`**，failure=null / protected=true；完整 12 个程序集输入集合在同目录 `outputs.json`。新图保持独立，原 12 个固定测试目录和八个索引未切换。

### 原 AI 合同入口复验

只运行原 `NcmaModuleTests.AIContracts`，原宿主为 dotnet，不是对 apphost 或 PS5.1 的替换。保留原无参数入口、60 秒超时及全部断言；仅将 DLL/工作目录/TEMP 绑定受检当前输入和新隔离目录。原 CTest 注册表每配置 197 项，私有选中清单每配置恰好 1 项，命令与属性逐项核验，最大一次/配置，失败停链。

旧用例名称清单只在当前 27 个测试源文件集合和字节全部一致后复用，旧通过结果计入 0。实际日志验证各 249 条 BEGIN/PASS/END、原总汇总与八条场景/UI 事务证据；没有漏依赖跳过或以子用例充当额外 CTest 入口。

| 原入口 | Debug | Release |
| --- | --- | --- |
| `NcmaModuleTests.AIContracts` | 249/249，5.75991 秒 | 249/249，5.77401 秒 |

运行范围是模拟回复、本机回环 HTTP、权限/撤销/生命周期以及原场景/UI 事务，不访问用户密钥、不调用 DeepSeek 或其他真实模型。报告 `ai-contracts-current-first/final.json` SHA **`F49E7569574F1A2E717FA746CB55B9DAF3E0DD6D8DE36D4F5388F12D4CAAC69C`**，failure=null / protected=true；完整绑定、JUnit、日志和八条原回执均留存。

### 当前验收与下一步

[矩阵](M8_7_ACCEPTANCE_MATRIX.json) 每配置从 22 项通过更新为 **23 项通过、24 项 PS5.1 阻塞、150 项当前来源未验收**（133 原入口＋17 补充入口）。旧 22 项来自已核验同源证据，没有重跑或重贴历史来源；默认产品仍 13/13。此次 498 个内部 case 只增加一个原入口/配置，不是增加 498 个注册入口。

新的测试程序集不等于新的 AI 发布候选；固定 AI/模块索引仍保留旧来源。下一步准备同源 AI/扩展产品闭包、核对其余原运行入口与依赖，再做相应自动验收。正式 151 文件、EXE `F60240AE...`、journal `6FD35018...` 保持不变。**24 项原 PS5.1 仍必须全部通过后才更新 EXE、提交和推送**，不修改安全策略、不替换宿主、不作环境无变化的重复失败测试。人工、真实模型、长稳、E5-D 与 M8.7 整体验收仍未关闭，不进入 M9。

本轮文档保护与最终证据校验另见 `ai-contracts-current-first/final-audit.json`；全程没有部署、Git 写入、模型调用或用户配置读取。

## 前一检查点：统一验收矩阵与交付条件核对（2026-11-30）

本轮未修改产品/测试/构建源码，也未构建、执行产品测试或部署。仅核对原 CTest 清单、已执行报告/JUnit/完整日志与来源绑定，更新当前矩阵和人工清单。当前捕获仍为 `d55c8a0869454284b3b5b12acd965ffe` / source `129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704` / manifest `6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF`。

### 用户交付条件及真实阻塞

用户明确要求 **24 项 Windows PowerShell 5.1 也必须全部通过，才更新正式 EXE、提交和推送**，不沿用历史延期。原 `C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe` 的只读查询返回 5.1.19041.6456 / Desktop / FullLanguage，有效执行策略 Restricted，五个作用域均 Undefined。查询不是测试通过，也不证明由组策略强制。首次查询审批超时未执行，随后一次只读查询成功；没有更改执行策略、ACL/MIC、宿主或测试命令。

历史 `environment-restored-first` 首个 InventoryContracts 在产品用例开始前遭策略拒绝（0 case）；后续依赖链未执行，原失败保留。环境条件未改变，不重复原失败入口、不使用 Bypass 或替换宿主。需要受支持的原 PS5.1 脚本执行环境后才能继续这 24 项；本轮无需再询问是否延期。

### 同源矩阵（不是新全量测试）

Debug/Release 原 `ctest -N` 和 JSON 均为 197 项，含 180 原入口和 17 补充入口。每配置可归入当前来源的原入口通过 22 项：默认产品 13，受影响托管 3，原生 5，KernelReferenceCapture 前置 1；共 44 个配置/入口结果。24 项 PS5.1 为环境阻塞，其中 21 直接调用，另 3 为 `NcmaWorkflowTests.CaptureHost`、`NcmaWorkflowTests.SourceCreationHost`、`NcmaWorkflowTests.SdkChain` 间接依赖。剩余 151 项＝134 原入口＋17 补充入口，状态为当前来源未验收，不把历史结果抹成“从未执行”。

`native-animation-fbx-second` 的历史 159 项跨来源汇总和 `ui-completion-second/report-addendum` 的源 `7AAF...`、475/475 均保留原归属，当前通过记账为 0；私有 Busy 每配置 72 项在 197 清单外。当前默认 13/13 仍有效，但不能扩成全部自动验收。补充入口不能替代原入口。

机器可读逐项表为 [M8_7_ACCEPTANCE_MATRIX.json](M8_7_ACCEPTANCE_MATRIX.json)。只读核对原报告 `out/verification/m8-7/acceptance-matrix-first/result.json` SHA `B249CF426BECC53896B079BF5DB532F03813E63A2C0C72B8CDFE3595E2971813`；原完整矩阵 `matrix.json` SHA `1A6ABEC759DB8E9B295FA356E8DAF84E7A9B5D3EC3FFA5CB9FB32C93745A7BA8`。该原始快照生成时用户决定尚未返回，保留其中待确认字段；最新文档/决策记录明确覆盖为“24 项全部必需”，不改写历史证据。只读策略报告 SHA `A98BD226CD5811A83B9F9CC3F80402FB37740952AFDC337D2DED3EABACBCCB4C`。

### 候选与交付版本不得混淆

正式 `out/bin` 为 Release、AI=true、extensions=false，绑定源 `8BB33BF03B571489DBD5928518957047D0275B6F57615F95D1F0F8CB4C60DED7`；151 文件未改，EXE SHA `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal SHA `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

当前同源十个新候选仅默认版，AI/extensions 均关闭；Release `f0a2623993154cf98e4460dd26cb7f3c/editor` 可以准备基础桌面/UI 检查，**不能替换正式 AI 版，也不能代替 AI 功能验收**。原 m8-4 packages/managed-inputs 与 m8-2 client-package 两配置六个索引仍属 `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`，不是当前 AI 构建证明。本轮没有新的可交付 AI 候选。

### 人工清单与下一步

已更新 [C3 清单](M8_7_C3_MANUAL_ACCEPTANCE.md) 和 [空白记录模板](M8_7_C3_RECORD_TEMPLATE.json)：固定当前默认候选的适用范围，补齐独立 UI 工具/图层/混合属性/草稿与正常关闭流程，区分 AI/扩展输入和正式安装。C3-01～08 仍全部未执行/未签收，模板不授予真实模型外发、费用、安装或审批权。

后续先补齐当前来源 AI/可选模块及测试依赖、核对剩余入口；取得受支持的原 PS5.1 环境后以原命令、超时和断言完成全部 24 项。缺依赖不得跳过后算通过；全解决方案 Debug/Release 0 警告/0 错误、精确清单和正式哈希等交付条件仍保留，不用整条 Build 代替无部署验证。所有必需自动门禁通过后，才按原受检发布/预检/备份/journal 安装链更新 **AI 版** EXE，再进行排除密钥和本地配置的 Git 提交推送；本轮没有执行这些动作。人工、真实模型、长稳、E5-D 仍各自验收，不因源码交付自动关闭 M8.7/M8。

原报告/清单、五份更新前文档、正式安装、候选与索引均留存。首次文档审计错误地将角色名称简化为 original/supplemental，未识别原清单单列的 prerequisite，报告 `final-audit.json` 保留为失败（0 产品测试）；第二版按实际 179 原入口＋1 原前置入口＋17 不可替代的补充入口精确校验，未改矩阵、产品或原测试。完成后的保护核验单独记录为 `acceptance-matrix-first/final-audit-second.json`。

## 前一检查点：剩余九个默认产品入口双配置全部通过（2026-11-30）

本轮未修改产品、测试或构建源码，未重新打包或部署。继续使用捕获 `d55c8a0869454284b3b5b12acd965ffe` / 源 `129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704` / manifest `6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF`，默认十个候选仍为 Debug `cda4c0df...` / Release `f0a26239...`。

### 缺失测试依赖先补齐

当前 Rendering.Tests 图中不存在 NoPython、Scene.Rendering.Tests 和 Player.Tests 三个测试程序，不能借用旧 4C44 测试程序或跳过后宣称通过。因此从上述同一物理捕获显式离线还原并构建三个完整测试引用图，使用独立输出和 `--no-restore` 编译；Debug/Release 六次构建均 **0 警告/0 错误**，不是全 69 项目重新构建。没有调用根 Build、联网下载、修改索引或正式安装。

每配置使用新私有夹具，复制受检捕获、当前程序集闭包、当前原生库/工具及五种默认候选。原生参考图生成器取自同源原生测试构建，不省略其依赖。原 `ctest -N` / JSON 各 197 项，私有清单为九个原入口加一个原参考图前置入口；原命令参数含义、超时、断言和实际 apphost 路径均保留，每主入口/配置最多一次，失败停链。

NoPython 保留原受信工作区与 Python 输入回执约束：两处解释器只作原独占锁检查，不执行 Python。测试输出仍为原 `out/verification/m8-2/no-python-products/<新 GUID>`，修改前后检查旧证据不变；没有移动或重签 Python 回执。其他测试输出位于各私有夹具。已有负例测试创建的私有 junction 仅按原允许目标检查，不遍历、不清理。

### 原入口结果

| 原入口 | Debug | Release |
| --- | --- | --- |
| `NcmaModuleTests.NoPythonProducts` | 通过，5.195 秒 | 通过，5.689 秒 |
| `NcmaSceneRenderingTests` | 通过，3.369 秒 | 通过，2.517 秒 |
| `NcmaPlayerTests` | 通过，62.502 秒 | 通过，60.779 秒 |
| `NcmaRenderingTests` | 通过，163.919 秒 | 通过，156.266 秒 |
| `NcmaRenderingTests.SceneUiHosts` | 通过，14.557 秒 | 通过，13.540 秒 |
| `NcmaRenderingTests.SceneUiPublicationProducts` | 通过，9.511 秒 | 通过，8.756 秒 |
| `NcmaRenderingTests.SceneUiJointProducts` | 通过，26.884 秒 | 通过，24.509 秒 |
| `NcmaRenderingTests.ShadowJointProducts` | 通过，30.537 秒 | 通过，28.498 秒 |
| `NcmaRenderingTests.SceneUiRelocatedInteraction` | 通过，5.930 秒 | 通过，7.798 秒 |

另外，`NcmaKernelReferenceCapture` 原前置测试 Debug/Release 均通过；它不计入九个主入口。合计 **18/18 主入口 + 2/2 前置入口**，无跳过、无未执行项。完整 Rendering 本体耗时 163.919 / 156.266 秒，仍在原 240 秒预算内。没有放宽超时、添加等待、宿主替换或重跑已通过的 High/Off/Low/Medium。

证据根 `out/verification/m8-7/default-gates-current-first/`：

- `build-result.json`：`DC961E7968F1D12A77F8DF0B0F5F31B2ACD7C61D38853F5F63F4C4E5C5DD8001`；每个构建有完整 restore/build 日志、binlog 和产物清单。
- `final.json`：`6172A75BB6546A4D45425F4A03EC548173D1F91E2FEE32AC38A124330AD7BEB8`；每个 `run-<配置>-<入口>` 保留 JUnit、完整日志、过程信息及结果；输入映射和新输出清单分别登记。
- `Run.ps1`：`5CF45E48F7F6B605914623F1BD7F9F815DEE92F3DA6DA901A2818246082B5C0F`，`Common.ps1`：`E2BADAECB472C29B1B7925B79E49AED161437B70997B253D7C79FFDC01F7BE9B`。
- `final-audit.json` 核对本轮文件、Python 输入、历史四档证据与夹具、当前十个和此前二十个候选、索引/备份及正式安装；文档修改前备份在 `documents-before`。

### 可合并结论与未完成范围

本轮九个原入口与此前同源四档恢复原入口具有相同捕获/源码/候选绑定，**当前默认产品 13 个主入口已在 Debug/Release 各 13/13 通过**。这是有明确来源的分次执行汇总，不是一次运行所有入口，也不包含历史旧来源的通过结果。旧 Medium 43.6711 秒失败、五次未复现等记录不改判，历史确切根因仍未证明。

下一步对 M8.7 总验收矩阵按来源对账，明确其余自动/可选模块门禁是否需要补建或复验，并准备当前候选的真实桌面/人工验收。不能将本轮结论扩为当前 197 项全通过或 M8.7/M8 整体通过。PS5.1 原脚本策略阻塞不变，需要受支持的原宿主环境；不作无变化重试、Bypass 或安全策略调整。真实模型调用仍需单独授权，长稳与 E5-D 另行验收。

正式 `out/bin` 151 文件和 journal 保持不变，EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。未部署、提交推送、访问密钥或调用模型，不进入 M9。

## 前一检查点：同源 High / Off / Low 联合复验全部通过（2026-11-30）

本轮继续 M8.7，未修改产品、测试或构建源码，也未重新编译、打包或部署。复用捕获 `d55c8a0869454284b3b5b12acd965ffe` / 源 `129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704` / manifest `6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF`，以及前一检查点生成的 Debug `cda4c0df...` / Release `f0a26239...` 默认候选，各五种产品。

### 入口、输入与执行边界

先逐文件核对原 Medium 私有夹具的输入与已有输出：文件集合、长度、SHA256 均需一致且无链接；再复用当前 Rendering.Tests 引用图、原生库、Shader.Cook / Gameplay 工具及候选闭包。保留所有旧输出，新输出仅追加到对应新档位目录。两配置原 `ctest -N` / JSON 清单仍各 197 项；每个私有注册表仅选择一个原入口。

- High：`NcmaRenderingTests.GraphicsRecoveryJoint`，使用原默认 High 参数。
- Off：`NcmaRenderingTests.GraphicsRecoveryJointOff`。
- Low：`NcmaRenderingTests.GraphicsRecoveryJointLow`。

全部保留原 300 秒超时、原帧数、断言及实际 apphost 步骤；预先限定每入口/配置一次，失败即停止后续链。没有额外 WaitIdle、重试、宿主替换、缺依赖跳过或安全策略调整；Medium 没有重复执行。

### 本轮六个原入口结果

| 档位 | Debug | Release | 每入口外层检查 |
| --- | --- | --- | --- |
| High | 通过，59.4238 秒 | 通过，53.6853 秒 | 1278 |
| Off | 通过，56.6910 秒 | 通过，52.4281 秒 | 1278 |
| Low | 通过，57.5147 秒 | 通过，52.7596 秒 | 1278 |

六个入口均 exit 0，每入口完成 ASCII/Binary × 四种产品共八个隔离探针及 24 次实际 EXE 调用（普通、成本观测和未授权 HUD 拒绝各八次，负例退出不计作启动通过）。每入口 48 个子过程/探针/实际加载程序集证据均有哈希；没有触发恢复失败诊断。1278 是外层检查数，不是独立测试用例数，也不是目标机性能验收。

证据位于 `out/verification/m8-7/`：

- `shadow-quality-current-first/final.json`：`A3B1FA0B4A3EE2B94FBC411F9DFE6B9286CA67573DB0BCF9E8AB849190AEFDCA`。
- `shadow-quality-runner-first/Run.ps1`：`5DFE2852F7B41D715BE4DCD35537FCD62DB3BC14DB3A15CD035B9B6643729B13`；每个 `run-<配置>-<档位>` 保留原入口绑定、JUnit、完整日志、过程信息、新增输出清单与结果。
- 前一同源 Medium 报告 `medium-current-runs-first/final.json`：`C31DBB704AB46C25A035AE06062C19BE6C30ADB08FE89B639ED4AC4A3BE08947`，本轮只核验、不重跑。
- 最终保护审计 `shadow-quality-current-first/final-audit.json` 核对完整夹具输入/输出并集、原 Medium 与本轮证据、当前十个及此前二十个候选、两份当前默认索引与备份、其他六份索引、正式安装和本轮进程。三份文档修改前的备份位于 `shadow-quality-runner-first/documents-before`。

### 当前结论与下一步

**当前源 129E 的四档图形恢复联合门禁均已在 Debug/Release 通过：本轮 High/Off/Low，加上前一同源 Medium；没有重跑 Medium。** 旧 43.6711 秒失败及五次未复现仍保留，不能据此证明历史失败的确切根因，也不能把旧来源其余结果拼为当前 13/13 或 197 项全通过。

下一步是在这批同源输入上执行剩余九个默认产品原门禁：NoPythonProducts、SceneRenderingTests、PlayerTests、RenderingTests、SceneUiHosts、SceneUiPublicationProducts、SceneUiJointProducts、ShadowJointProducts、SceneUiRelocatedInteraction。仍按原入口/超时/断言与依赖检查，失败停链并分析，不重复已通过四档以增加次数。

PS5.1 仍为原系统脚本策略阻塞，需受支持的原宿主环境；不 Bypass、不换宿主、不改安全设置。AI/扩展、真实桌面/人工、真实模型、长稳、E5-D 保持各自范围，M8.7 / M8 未整体验收，不进入 M9。正式 `out/bin` 151 文件与 journal 保持不变；EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。没有部署、提交推送、模型调用或密钥访问。

## 前一检查点：同源默认产品重建与原 Medium 双配置复验通过（2026-11-30）

本轮未修改产品或测试源码。沿用捕获 `d55c8a0869454284b3b5b12acd965ffe` / 源 `129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704` / manifest `6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF`，不把旧 4C44 产品当作当前候选。

### 产品与测试输入

独立离线依赖准备各完成 5 个固定任务，随后原 `Package-M2_7.ps1` 用受检 VS x64 环境、捕获源码和 `--no-restore` 构建。每配置原生 265 步及默认 Editor、Null/DX11 Player、两种物理 Player 生成成功；未调用整条 Build，也未执行部署。打包 168.5807 / 188.7846 秒，编译日志未发现 C#/MSVC 警告或错误；这不是全 69 项目重新构建。

| 配置 | 新候选根（`out/package/m2-7/<配置>/`） | 产品数 |
| --- | --- | --- |
| Debug | `cda4c0df6799417aa409762113ff84f7` | 5 |
| Release | `f0a2623993154cf98e4460dd26cb7f3c` | 5 |

两份默认包测试索引修改前已 CreateNew 备份并核验，原打包器的 `previous-default-packages.json` 再次与备份逐字节核对。旧候选保留，其他六份索引不变。新 Editor 候选 EXE SHA（两配置相同）`77B5327CF5B101D81488C854ABAD2656940568E97C68D5C3DC519D297575C395`；实际 Editor DLL Debug `2643C768BAFC0081D2F1CC3FBBB8CEB00E959C6130B590BCCDBE4155DD43C0F8`，Release `7E80B34F6A6564121679C1C577FA1C13259FFD6CD392A023AADA095A7054DC1C`。完整依赖以各产品清单为准，不只凭 EXE 哈希认定同源。

私有测试树使用当前完整 Rendering.Tests 引用图、当前候选及同源 Shader.Cook / Gameplay 工具、当前捕获的原生产物。实际子探针仍从受检 relocated 产品加载程序集并核对清单；后续实际 apphost 不换成 dotnet 主 DLL，不因缺依赖跳过。保留原入口 `NcmaRenderingTests.GraphicsRecoveryJointMedium`、原 300 秒超时、原帧数和断言；预先限定每配置一次，失败即停，没有随机重复直到通过。

### 原入口实际结果

| 配置 | 结果 | 时间 | 外层检查 | 子过程完整性 |
| --- | --- | --- | --- | --- |
| Debug | 通过，exit 0 | 57.4968 秒 | 1278 | ASCII/Binary × 4 产品探针及全部实际 EXE 步骤 |
| Release | 通过，exit 0 | 52.9028 秒 | 1278 | ASCII/Binary × 4 产品探针及全部实际 EXE 步骤 |

每配置核对 8 个隔离产品探针、24 次实际 apphost 调用（普通、成本观测、未授权 HUD 拒绝各 8 次），包括预期非零退出负例；48 个子过程/探针/加载程序集证据文件均登记哈希。没有触发 `restore-failure` 诊断，没有跳过 apphost。完整外层 1278 检查不冒称 1278 个独立用例，也不把该功能测试计为目标机性能验收。

证据根 `out/verification/m8-7/`：

- `medium-current-first/dependencies-result.json`：`20B2372A477139CE29567017D621CCF13A95BD8BDCCCA316D8D949174601511B`。
- `medium-current-first/Debug/products.json`：`5AAF700271CEFA09C3E77D70A6D08F6D815CA5A71A751CDE749CAAE9026D64C5`。
- `medium-current-first/Release/products.json`：`159B069ACAAE915E9B9D0DCD15908A3BD42CB9FEEABD2B3805FB49256B5704B6`。
- `medium-current-runs-first/final.json`：`C31DBB704AB46C25A035AE06062C19BE6C30ADB08FE89B639ED4AC4A3BE08947`；完整日志/JUnit、输入/输出清单和子过程哈希随各配置记录。
- 最终保护审计：`medium-current-first/final-audit.json`。文档备份首次工具审批超时、命令未执行；仅重试该备份成功，没有重跑测试。

**当前同源 Medium 功能复验已通过；旧 43.6711 秒失败及旧五次未复现记录不改判，仍未证明历史故障的确切根因。** 不能将旧 4C44 的其余 12 项通过与本次 129E 的 Medium 拼成“当前 13/13”或“当前 197 项全通过”。未重建 AI/扩展矩阵，没有真实模型、密钥、人工验收、长稳或 E5-D 操作。

下一步优先在这批同源候选上核对并执行其余三档图形恢复联合原入口（High / Off / Low），随后处理其余默认产品门禁；不重复已完成的 Medium 来增加次数。PS5.1 原策略阻塞继续保留，需受支持的原宿主环境，不 Bypass、不改安全设置、不换宿主。正式 `out/bin` 151 文件及 journal 不动；正式 EXE 仍为 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`。没有提交推送或安装更新，M8.7 / M8 尚未整体验收。

## 前一执行：Busy 视口保留修复与定向回归通过（2026-11-30）

生产已明确区分 `Submitted / NoCamera / Empty / Backpressure`，每次提交同时记录当前帧号；Editor 不再把所有 `false` 都当作清屏。只有暂时背压且场景、渲染器、目标、尺寸、文档/Play 身份、管线与配置一致时，才复用已成功提交的视口。没有首图、换目标/尺寸、无相机、空场景、切换 Play 或失败时失效；GUI/输入继续使用当前帧。未增加生产 WaitIdle、蒙皮重试、模拟步进或伪造动画提交。

新增独立原生 **query23 / TargetRetention v1**，不改变既有 query1–22 的布局：精确校验目标与代际、原图的真实提交帧、当前活动目标帧，再仅授权本帧 GUI 采样。`retainedFrame` 与真实 `lastFrame` 分开；不会把保留帧变成新的图像来源，授权不会泄漏到下一帧。原 GUI 校验仍拒绝未经显式授权的旧图。托管和原生“未知 query23”负例随新接口改为 query24，并保留拒绝断言、增加 query23 短表及协商检查。

### 当前捕获与构建

- 捕获 `d55c8a0869454284b3b5b12acd965ffe`，5116 文件；源码 `129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704`，manifest `6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF`。所有本轮最终托管与原生编译均来自该物理捕获副本。
- 完整 Rendering.Tests 引用图（含实际 Editor）Debug/Release 0 警告/0 错误；离线还原、编译、产物审计共 100.0463 / 132.7328 秒。**不是全 69 项目重新构建。**
- 原生 all 各 322 步，Debug 85.1372 秒、Release 110.0087 秒，均 0 警告/0 错误。`ctest -N` / JSON 各 197 项、名称不变，无禁用项；清单点数不等于全量验收。
- 私有控制使用当前托管和原生；旧 4C44 默认包仅提供受检资源/夹具支持文件，没有执行旧包 EXE，也没有把旧包来源重贴为 129E。未重新发布完整产品矩阵。

### 实际执行结果

| 范围 | Debug | Release | 边界 |
| --- | --- | --- | --- |
| Busy 保留 v2 私有控制 | 72/72，2.20613 秒 | 72/72，1.97733 秒 | 24 项 ABI + 48 项真实 Editor 控制；每配置一个 120 秒入口 |
| 原 ResourceLedger / WindowSurface / EditorGraphicsRecovery | 3/3 | 3/3 | 保留原 60 / 120 / 120 秒超时及断言 |
| 原 RendererNative / GraphicsReload / PresentationNative / PluginAbi / PluginContractC | 5/5 | 5/5 | 原命令与超时属性，不跳过缺依赖 |

v2 的普通显示与最小化/零宽恢复两种场景都确认：一次注入 Busy 不提交蒙皮，原始目标像素和最终 GUI 视口合成图精确等于上一成功帧；暂停模拟、作者字节、完整 Play 编辑历史不变；恢复真实原生回调后正常提交。尺寸变化、相机移除/恢复、空场景/恢复、切换 Play 均有负例；关闭后模块卸载。ABI 控制另验证错误句柄/代际/帧号、未渲染目标、未经授权旧图、已结束帧与跨帧授权、原图覆盖后旧来源失效，且保留不产生新帧/绘制/上传/资源计数。

只有新隔离控制的准备/恢复使用已有单次 2 秒 WaitIdle；没有放入生产 Busy 绘制，未扩展四个旧图像测试的 v2 批准到 Medium。Busy 来自精确一次测试委托注入，**不是原生槽位实际耗尽证据，也不是历史 Medium 根因证明**。各配置都完整输出 72 项控制与失败汇总。

### 证据、保留失败与下一步

证据根 `out/verification/m8-7/`：

- `busy-retention-fourth/build-result.json`：`A6C7A1E3CE699FC094CD871884F67C16FB7168DC66190E5DE8FA217B35C0E122`。
- `busy-retention-fourth/native-result.json`：`3648A0B8194AF36992F4040CFC684493C3A6DBC5A2DAA937053003AF2E99FD99`。
- `busy-retention-tests-fourth/final.json`：`3BBF7878C18255256FB9594D53BE2B54354B76412D6A23E0EDE3A4BC0B88C592`。
- `busy-retention-originals-first/final.json`：`7514F4E5E2A6AAE2FAF6F58A3C93A2062070BB5303276D81ED628F4551F1062E`。
- `busy-retention-native-tests-first/final.json`：`AE8361D314B623156176C118F78905BE14638360AE1A4ED8E882AC5337A21368`。

早期失败全部保留：第一捕获 6D7B 的测试局部变量重名 CS0136（未执行）；第二捕获 56EC 双配置仅托管保留实现的控制失败，日志被关闭时 DestroyScene 异常覆盖、没有完整控制报告（`08FC95DA...`），不能把它写成已捕获的 GUI 原始异常。代码检查显示旧 GUI 只允许本帧实际提交目标，故增设严格的显式保留协议而非全局放宽校验；最终新增负例直接证明未授权旧图仍被拒绝。第三捕获 EC80 托管双配置通过，但原生配置缺 MSVC 环境、尚未进入编译（`7D759CF2...`）。最终通过已安装 VS x64 开发环境正常构建，无策略/ACL/MIC 修改；未覆盖上述记录。

**下一步：从当前捕获重建同源默认产品与原 Medium 所需闭包，再按原帧数、断言、300 秒超时做有界的双配置原入口回归；若失败，保留首个故障证据再修复，不随机重复到通过。** 本轮没有执行原 Medium；旧 43.6711 秒失败及此前最多 5 次未复现仍保持原结论。PS5.1 原脚本策略阻塞不变，不重试、不 Bypass、不替换宿主。正式 EXE/151 文件、journal 与原候选/索引保持原安装；无部署、提交推送、模型或密钥访问。最终保护审计单独记录在 `busy-retention-fourth/final-audit.json`。

M8.7 / M8 仍未完成：这不是当前 197 项或全产品矩阵通过，真实桌面/人审、真实模型、长稳、E5-D 与 PS5.1 保留各自门禁。下面的 11/27 检查点是不可改判的历史，不代表当前生产仍未修复。

## 前一执行：独立 UI 完成自动回归，恢复环境入口（2026-11-27）

用户已明确批准受限 GPU 图像测试 v2，并恢复 **24 个 Windows PowerShell 5.1 + 13 个实际 apphost** 入口。取代前一检查点的“未批准 / 仍延期”安排，但不改判任何历史失败。当前阶段仍是 M8.7，不进入后续阶段。

### 实现与编译

- 独立 UI 工作区已接入专用布局、工具栏、全工作台输入、图层搜索/折叠、多选混合字段、输入归属、原文件菜单与草稿导航/原生关闭确认，复用原文档/权限/事务/Undo/预览/发布。范围与未验项见 [UI 系统设计](UI_SYSTEM_DESIGN.md)。
- 平台 ABI 1.3 追加显式 CancelClose；保留 1.0/1.1/1.2，Editor 要求 1.3，Player 原最低版本不提升。原测试将未知次版本改为 4，并补齐 1.3 的 C/C++/托管合同断言，不删除负例。
- GPU 测试 v2 只在原 4 个图像用例读帧前调用已有 WaitIdle，单次 2 秒；原 16/16/4/8 帧、图像断言与 180 秒入口保持。生产非阻塞渲染及其他异步/成本测试不改。
- UI 捕获 `a0add252c0324440b209859fd79648b5`：源 `7AAF214359CB34DAB0700CDCCE4A508C9DAC26446741EBAEC7378DFD2E7ED2B4`。后续捕获 `c9e7ba9c8b8746f28ff2189e560c424e`：源 `4C44DBBCD56D0D817BB6CCC4EA1632A17D571EDA5F856D8FF04370BFE4124741`，manifest `98A1C408E56F6595E1EBDB986B9A84F20F03BE5D58EA9A81B6F15F47FEF5C7B2`。两者只差 4 个 ABI 测试文件，生产与 GPU v2 不变；不重贴旧测试来源。
- 4C44 捕获全部 **69 个实际 C# 项目** Debug/Release 均 0 警告/0 错误；原生全部 322 构建步骤各通过。显式离线依赖准备后编译，没有调用整条 Build。CTest 原始清单各 197；点数不是完整运行就绪或全量通过。

### 自动结果与恢复状态

| 范围 | Debug | Release | 来源 / 边界 |
| --- | --- | --- | --- |
| 完整 EditorServices | 475/475，115.166 秒 | 475/475，112.844 秒 | 7AAF；原 461 + 导航 7 + 工作台 6 + 实际原生关闭 1 |
| 原生原入口 | 15/15 | 15/15 | 4C44；原命令、超时、断言，含 GUI/ABI/FBX |
| PresentationCosts | 通过 | 通过 | 4C44；不是目标机性能结论 |
| 13 个实际 apphost 组原入口 | 13/13 | 12/13，1 失败 | 当前 4C44 默认产品；原混合探针/EXE 流程不替换，失败入口未到达全部内部步骤 |
| PS5.1 原 24 项链 | 首入口环境拒绝，后续停止 | 未执行（同一环境阻塞） | 原 powershell.exe、30 秒；0 产品用例进入 |

PS5.1 实际尝试 `NcmaWorkflowTests.InventoryContracts`，0.348 秒终止、CTest exit 8，系统禁止脚本执行 / UnauthorizedAccess。没有 Bypass、策略/ACL/MIC 修改、换 PS7 或反复重试；需要能正常执行受信脚本的受支持环境。此处不是 PlayStation 5。

完整 EditorServices 的首次汇总器负例构造错误、原生首次旧 ABI 断言失败和后续空数组汇总错误均保留。新报告只重解析已有通过执行，Release 只补未执行部分；不是用重跑改变失败。apphost 准备目录、脚本生成、负例自有 junction 的汇总识别错误也保留；精确核对原路径/自有目标、不遍历链接。Debug 场景 147/147、Player 37/37 和完整渲染通过执行直接重解析，不重复运行来修报告。

### 证据与发布边界

证据根均为 `out/verification/m8-7/`：

- `ui-completion-second/report-addendum/final.json`：SHA `1A2BF086A4F451F827BDD5330A8A3276AF8A1CF30706B6B59605985C19F14EAC`，新增执行 0，核对既有两配置完整日志与原输入。
- `abi-contract-repair-first/all-managed-result.json`：SHA `E795C3A93232769FDE04CBB68D15E6B6E0F00E2AF1CA405AB50DFEF6278D7578`；`native-result.json`：SHA `854F19D34C96F0D646E4CFC6C4DD33185ED4ED51ACDDEBB1E60D8D8C8D512048`。
- `native-ui-current-third/final.json`：SHA `553F0107A0BC44D74954E4EC6B543BF83643B398EACC4915068FA71DB745F921`。
- `apphost-current-second/actual-tests-second/final.json`：SHA `5A64041ED989873B9EB7F79C78434B5F24B7BEA417C3E0EA8E4252568AC347C2`，NoPythonProducts 与 PresentationCosts 各双配置通过。NoPythonProducts 各真正执行 Editor 包校验、Editor 烟测、Null Player 两 tick。
- `apphost-remainder-fifth/final.json`：SHA `C68231BFF18624E9B2F76FAD9547442002786A758E2E9B89615DCBA7E719BCA1`。剩余 12 个原入口的记录引用第二/第四版成功执行，旧错误保留；Release Medium 断言失败后暂停最后一个独立入口。
- `apphost-relocated-completion/final.json`：SHA `8FA843D1BA9B1BD245C245CCB4E5B0B37163140D5B18817BA0D0E2A982A5C4D1`。只补未执行的 Release SceneUiRelocatedInteraction，通过；没有重跑 Medium 或改判其失败。
- `restored-gates-final/final.json`：SHA `BE5CF14BDD2A641114386065ADE351FAB189819D0A1D47394680F7B3A59BB8F4`。完整归因 Debug 13/13、Release 12/13、PS5.1 阻塞；0 遗留测试辅助进程，正式 151 文件、journal、当前 10 个默认候选与受检旧候选/其他索引不变。`allTestsPassed=false`、`stageAccepted=false`。
- `environment-restored-first/final.json`：SHA `A657952D5A52D22E08A05B68110044B8764B4B1B33BFE48094FBFE817739042D`，PS5.1 阻塞记录（7AAF 时点）；4C44 不改变脚本策略。

按原 Package-M2_7 流程从 4C44 新建默认 Editor、Null/DX11 Player 及两种物理 Player，各配置 5 产品。Debug `92fff9ed...`，Release `19eca297...`。仅切换两份默认包测试索引；切换前 CreateNew 完整备份并验证，旧 10 个候选及其他 6 份索引受检不变。未重建 AI/扩展全部产品矩阵，不宣布其新源码验收。

正式安装仍 151 文件；EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`（完整哈希以原基线和最终审计为准），journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。无部署、Git 提交推送、真实模型/密钥访问或安全配置操作；不声称重审全部历史证据树。

### 历史检查点：可控 Busy 路径对照通过，当时生产尚未修复（2026-11-27）

新增 `SkinBackpressureControlTests.cs` 与测试程序的 `--skin-backpressure-control-tests` 入口。使用私有 CTest 诊断注册、每配置 1 项 / 120 秒，未修改原 CMake 197 项清单、原 Medium 入口/断言/300 秒超时，也未改动产品代码。这是路径定性诊断，不冒充原验收入口、目标机性能或真实大世界负载。

真实 Editor / DX11 使用小型合成蒙皮场景，分别检查普通显示、最小化与零宽度后恢复。仅在测试进程内，暂时替换当前 Renderer 的蒙皮更新委托，精确返回一次 Busy；核对调用参数、次数和无原生蒙皮提交，`finally` 恢复原委托。其他渲染/窗口/目标/GUI/场景服务走产品路径。独立控制的准备/恢复/清理合计每场景 6 次已有 WaitIdle（单次原生上限 2 秒），不放入 Busy 绘制，不扩展四个图像测试的 v2 批准到 Medium，不改变生产非阻塞策略。

**当前结果：Debug 36/36，1.9332 秒；Release 36/36，1.76879 秒。** 每配置完成两种场景后汇总所有检查。实证为：

- 一次注入 Busy 时，摄像机/几何仍有效，场景未提交，背压增加 1，没有新蒙皮批次或 palette 上传。
- Editor 仍提交并 Present 一个兜底帧；视口原始像素精确等于独立原生清屏目标的参考像素，最终 GUI 合成画面也改变。两配置的“原图—Busy—恢复”记录及 6 张原始视口 PNG 各自保存。
- 暂停模拟、模拟样本、目标纹理身份、作者字节及完整 Play 中编辑状态不变；恢复原生回调后，原始与合成图均精确恢复，API 0 错误 / 0 警告，关闭后模块全部卸载。
- 明确检查 StartPlay 只改变编辑冻结标志，Busy 期间完整编辑状态相等，Stop 恢复原作者字节与完整编辑状态。记录各时点字段和哈希，不忽略历史或冻结字段。

**证明边界：** 证明的是“给定 Busy 返回，当前 Editor 清空有效场景画面”的产品处理路径；Busy 是测试注入，不能证明实际 GPU 三槽耗尽，也不能证明历史 Medium 失败当时发生了 Busy。原 43.6711 秒失败和随后最多 5 次未复现均继续保留，本轮未重跑原 Medium 或重新发布原 apphost 组结论。

当前捕获 `6559aaf438e04c46b28316272526a487`，源 `99CBBD0B6122F598A0A1E512B6BEC43DBB7C002C1C4C352B830743F16666CF61`，manifest `4FC052CD4F1592474F14D8D2AD4805744D282FA8DAADB602E154C9170F9F7994`，5113 文件。相对 40319 仅两项测试文件变化；相对 4C44 共三个测试文件变化。完整 Rendering.Tests 引用图 Debug/Release 均 0 警告/0 错误（含离线还原/编译/审计 85.3976 / 85.8847 秒），不是全 69 项目或原生/产品重建。原生及默认包资源沿用受检 4C44 字节，生产源码等价单独验证，不重贴来源或声称二进制身份相同。

证据根 `out/verification/m8-7/`：

- `skin-backpressure-control-third/build-result.json`，SHA `5F3984B05BF3B32E52861C6BBC98CBFFB2869B47E7DE71BC0881CE01E0A08D36`。
- `skin-backpressure-control-runs-second/final.json`，SHA `7BB0D126419F5A9F5E586DE2F8C88B014E9B2F60A41F0F24094A5CA56B611B44`。每配置私有 CTest -N / JSON 精确 1 项，源/运行依赖/日志/JUnit/图像均受检，`historicalFailureResolved=false`、`stageAccepted=false`。
- 首次编译因显式使用不可见 PluginError 类型失败，0 测试执行；`skin-backpressure-control-first/build-result.json` SHA `BC5F843A59C22B58E9AF5A6FCA1373627A49B11E94323C5E32E52982B5964282`。改为委托参数推导，没有扩大生产类型访问权限。
- 首个可编译捕获 87B1 / 39BD 的对照双配置各 30/32；“作者字节及历史不变”复合检查错误地比较 Play 前未冻结与 Play 中冻结状态。原代码 `StartPlay -> SetFrozen(true)` / `StopPlay -> SetFrozen(false)` 与完整字段结构明确该合同；修正版增加进入与退出精确断言，不删除字节/历史检查。原报告 `skin-backpressure-control-runs-first/final.json` SHA `EEA5EBBD56B07617F89BFD536552F6682C9699B330AF4BF4A0419BC604B5683B` 保持失败。

正式 151 文件、journal、当前/旧默认候选与测试索引保持不变；不声称重审全部旧历史。没有正式 EXE 替换、提交推送、模型/密钥访问、安全策略修改或 PS5.1 重试。生产修复尚未实施，下一步边界见下文。

### 前一诊断检查点（2026-11-27）

仅修改 `GraphicsRecoveryJointEditorProbe.cs`：捕获原图/恢复图的尺寸、哈希、首个不同像素、模拟状态哈希、场景提交成本、皮肤背压及原生帧/统计。原 Draw 仍执行一次；保留成功路径的原短路求值、原断言、帧数、300 秒超时和生产非阻塞行为。失败才输出有界 JSON，使用 CreateNew 保留证据；不新增 Draw、wait、Step、自动恢复或重试。当前未观察到失败分支的实际 GPU 触发，不将格式检查称为实际故障复现。

1. 首版捕获 `013584ffab9e4fe5b824291305577338`，源 `4E4900100D874E041305EF03E7A95FA559C170BD24F530C5106D725145637F41`，manifest `0551A3501D3F49AD9D5A0FC84C8CE8571518315D46736237D6BE86DB7AF4E046`。5112 个文件，与 4C44 仅差这一个测试文件。完整 Rendering.Tests 引用图 Debug/Release 均 0 警告/0 错误；不是全 69 项目、原生或产品重建。`medium-diagnostic-first/build-result.json` SHA `6FA94F3F2D2261EC0AE126E57505EE7075517B02E49E5ACC555CEE9FB6A9E46A`。
2. 预先限定最多 5 次、观察到目标或其他失败即停止的 Release 原 Medium 入口诊断运行，实际 5 次均通过，耗时 54.0432 / 54.2013 / 54.2584 / 54.22 / 54.2559 秒；没有目标失败 JSON，达到上限即停止。`medium-diagnostic-runs-first/final.json` SHA `D9F4A0BC5B0AE40E028E9EB57A4E9E6904E7FEC69C46521BE6E0D64BCF141535`，明确 `historicalFailureResolved=false`。这不是修复证明，不能替换原 Release 12/13 的失败结果。
3. 诊断复核发现原生结构用字段而非属性，默认 JSON 会丢失这些值。仅将它们显式投影为 12 个标量属性。当前捕获 `e560fa11a0254ee29f94404972ea9056`，源 `40319FAA3D139C5D831D671071B3A2CD8597C608058BFFF5D67576AF48B340C2`，manifest `476C655625506ECE69ADB62CE5519A4151D4473982BBD6FE5EEBC5BD68B195D1`。相对首版仍仅一个测试文件变化，生产不变。两配置完整 Rendering.Tests 引用图 0 警告/0 错误，含还原/编译/审计 85.9937 / 85.4032 秒；`medium-diagnostic-second/build-result.json` SHA `63CA2424C5373E0903043BA21D0D812812B1C85E8D7130391B222E7573B227FB`。
4. 纯数据工具反射调用当前 Debug、Release 实际编译的投影方法，各验证精确 12 标量字段、复制隔离，以及缺字段/错误值两个负例。未加载原生 DLL，未额外运行 GPU。`medium-diagnostic-second/projection-contract/result.json` SHA `E62E0B0C81D435C50306D1C70ACDAD652DE50F8899DA804A2BF13610DA205AF0`。这两个格式检查不是额外 CTest 入口，也不是场景恢复或性能验收。

5 次运行使用首版 4E49 诊断程序集；所需其他托管程序、原生库和 5 个默认 Release 产品沿用受检 4C44 字节，明确验证生产源码相同，但不把产品索引改贴为新捕获，也不声称二进制身份相同。40319 当前版本只有双配置编译及纯数据格式检查，没有追加 GPU 重测。正式 EXE、journal、旧失败与候选不变；无部署、提交推送、模型或密钥访问。PS5.1 仍沿用原系统策略拒绝记录，没有再次尝试或改变安全设置。

### 当前失败与下一步

历史 Release `NcmaRenderingTests.GraphicsRecoveryJointMedium` 在 43.6711 秒内按原 300 秒入口终止（CTest exit 8）。失败位于原 4C44 捕获的 `GraphicsRecoveryJointEditorProbe.cs:85`，断言 `full joint restore keeps exact paused image and simulation`；原始完整日志 SHA `3FFEB10ACCEE27CDDFEA65D8B53D99454B6FCA8D33105BAF6244EFED552A246D`，JUnit SHA `2E2019221F35D7EE3AB5910889B3C19875A16225F2E4F46D5050EC9C70010E90`。

位置为二进制 FBX / relocated-editor 的产品探针，发生在其后续实际 EXE 调用之前；不能声称该失败入口的全部内部 apphost 已运行，也不是已证明的 EXE 启动/权限失败。前序最小化/零宽度保持不提交、不推进状态断言已通过。失败表达式把像素逐字节相等与模拟状态相等放在同一短路条件中，现有日志没有分别保留两者值，因此根因尚未确认。

11/27 时点的修复安排（11/30 已完成上述定向修复与回归，原 Medium 同源产品复验仍待执行）：

1. 明确区分已提交、空/无效场景及暂时背压，不能仅用一个 false 推断应清屏，也不能仅凭旧统计误判本帧结果。
2. Busy 时只复用同一场景/资源/渲染器代际与尺寸下有效的旧视口；保持 GUI、输入及暂停/运行模拟语义，不重试蒙皮或加入生产等待。首次未成功提交、换源、资源切换、目标重建/尺寸变化不得显示不相干旧图。
3. 保留空场景、无摄像机及准备失败的清屏/错误语义。先验证 Busy、正常恢复、空/失效及切换负例，再做原 Medium 与受影响原入口双配置回归。新控制的当前清屏断言属于诊断基线，产品修复后必须明确版本化为“保留画面”验收，旧清屏记录不覆盖。

原 Medium 的根因仍未确认，不能把注入对照等同历史复现。原断言/帧数/超时保持，此前四个 EditorServices 图像测试的 WaitIdle v2 批准不自动扩展到此入口；不再随机重跑直到通过。

**M8.7/M8 尚未完成。** 历史 159/197 仍按各自来源登记，不冒充本次 197 同源全量回归。Medium 功能失败、PS5.1、真实桌面/人审、真实模型任务、确认后的长稳，以及独立 E5-D 目标机项目仍各自保留；自动或默认包结果不能代签人工、AI 产品或性能验收。

## 历史检查点：UI-W1-A 草稿导航确认，双配置编译通过（2026-11-27）

当前继续独立 UI 制作工作区，不把“下一步”视为 GPU 图像测试 v2 的批准。详细能力清单和后续分段见 [UI 系统设计第 7 节](UI_SYSTEM_DESIGN.md#7-落地与验收状态)。

- 本次 7 个 C# 文件变化（5 修改、2 新增）：Presenter 局部导航 review；Ui/主 Presenter/Program 输入路由；新增 UiNavigationTests、原测试入口注册和 UiWorkspaceTests 的同字段恢复检查。未新增第二套文档、权限、事务或 Undo；4 个动画 GPU 预览测试及原生代码未变。
- 有草稿的正常导航先捕获精确文档/草稿 stamp、原目的动作与路径，再由用户选择提交/放弃/留下。决定先消费再调用原命令；同帧剩余输入不得跟随执行，陈旧批准不能重放。菜单/留下/Esc 不通过 ViewGeneration 重置原生输入，从而避免间接清草稿；同字段可恢复输入。
- 提交失败沿用原 Confirm 的清理/回滚/重载策略，不承诺所有失败都保留草稿；不自动重试、切换目的地或保存到其他位置。焦点丢失、溢出、撤权、关闭生命周期等原安全取消没有取消。原生窗口关闭确认及独立布局尚未实现。
- 原捕获 `5d4c6a24f6614702a469cc8a8ac6a1a5` / `79F65F9A...` 与新捕获 `f017efc7309d465095da332a4826795f` 精确相差上述 7 文件，5109 文件无删除。新源码 **`0050DC087F7F6E1B60D4CD1D684536C30761DF6599A1DBDE3F149D7D4CC565CC`**，清单 **`AA25EDB792FB60C3D1C5CD0482ADE288C8BB524FEF78BD9A46F7160C6C7EDD33`**。只从该物理捕获编译，不给旧测试结果改贴新源码。
- 显式离线 restore，再 --no-restore/--no-incremental/warnaserror 构建 Services.Tests 完整引用图，包含实际 Editor；Debug、Release 各 **0 警告/0 错误**，restore＋构建＋产品检查分别 87.9229 / 86.5196 秒。默认 Editor 的 AI/extensions 关闭；测试自身引用 AI 不代表产品打开 AI。不是全解决方案、原生、SDK8/VS 或运行验收。
- 7 组新用例覆盖留下与排队/旧决定、放弃、一次 Undo 提交、过期 stamp、外部文件冲突、快捷键延迟 picker、菜单/Esc 与安全取消；原真实预览夹具补同字段恢复/一次事务/Undo。**全部尚未执行**，遵循整体 UI 改造收尾统一功能测试，不提前计通过或改变 CTest 计数。
- 证据根 `out/verification/m8-7/ui-navigation-first`；`build-result.json` SHA **`306A8EF6940A498B576E9E0DB243C6698752B26676CDC77BC072CD228FDBAB59`**，failure=null、testsExecuted=0、stageAccepted=false。两次 patch 上下文/顺序错误均在改源前失败（0 源码变化），保留原记录，随后同一精确计划成功应用。
- 正式 151 文件/EXE/journal 及上一轮原生验收与 UI 只读审计树受检不变。本轮不称重新核对全部更早历史或固定 25 测试树；无部署/Git/模型/密钥/安全配置操作。
- 后续先 UI-W1-B 独立布局与工具栏，再工作台输入、图层/属性、输入归属及原生关闭确认；统一功能/真实桌面验收另行执行。历史 159/197/config 只保留原来源，GPU v2 未批准未实施，37 延期、人工、E5-D、长稳及 M8.7/M8 整体门禁仍未关闭。

## 前一批：原生动画与 FBX 原入口双配置通过（2026-11-26）

原 `NcmaAnimationTests` 与 `NcmaFbxImportTests` 已完成 **Debug、Release 各 2/2**，共 4 次入口执行。覆盖动画采样、根运动、事件/过渡/历史/ABI，以及真实 ASCII/二进制 FBX、参考蒙皮、稳定身份和非法输入拒绝；原命令、断言与 CTest 超时属性均未改变。

原生产物仍来自 `10AC17A5...` 历史捕获；已与当前 `79F65F9A...` 捕获核对，8 项差异全是托管测试文件，相关原生源码未变。本轮没有重编原生、重新标记旧产物或替换正式 EXE。首次验证脚本因 EXE 路径斜杠表示不同在启动前拒绝（0 测试），证据保留；第二轮只修路径表示，两配置均通过完整日志与输出复核。

累计按各自来源记录 **159/197/config＝142 原入口＋17 补充入口**，不是全部在当前源码上重跑。剩余 **1 个非延期入口：EditorServices GPU 预览**；37 个延期入口仍不计通过。GPU 图像正确性测试 v2 仍待确认、未实施，不靠重复运行或放宽断言消除历史失败。

下一步需确认 GPU 测试 v2 的受限同步方案，再实施并验证；独立 Figma UI 实现、人工/E5-D/长稳与 M8.7/M8 整体验收仍待完成。本轮正式 151 文件、journal、固定输入与受检历史证据不变，无部署、提交推送、模型/密钥或安全配置操作。

### 本轮结果和证据范围

| 原入口 | Debug | Release |
| --- | ---: | ---: |
| NcmaAnimationTests | 通过，0.114023 秒 | 通过，0.0230312 秒 |
| NcmaFbxImportTests | 通过，1.1761 秒 | 通过，0.0862737 秒 |

- 两个 CTest 进程，每配置 `ctest -N` 精确登记 2 个入口，JUnit 与完整 LastTest.log 的命令、工作目录、输出和终止标记逐项核对。原注册没有显式 TIMEOUT 属性，本轮未增加或提高超时；不是新测试入口或重复覆盖。
- Animation 的原四段路径包括采样/蒙皮矩阵/遮罩、根运动与事件、过渡与历史、数值 ABI。FBX 对实际 ufbx 参考姿势/蒙皮、调用方缓冲区、Unicode 路径、资源容量/释放/旧句柄及非法文件进行原断言。两个原生 harness 内部仍是首错终止，本次最终成功标记位于全部检查之后；不伪报内部独立 case/断言数量。
- FBX 两份原始 JSON 均通过核对：6100 ASCII 为 6 骨骼/5 clips，7400 binary 为 7 骨骼/4 clips；各 1152 顶点、576 三角形，30 Hz、右手 Y-up、目标米制。不是任意用户 FBX、GPU 图像、零分配、帧率或 E5-D 目标机验收。
- 当前完整捕获 `5d4c6a24f6614702a469cc8a8ac6a1a5`，源码 SHA `79F65F9A85FA00D78A1580265F3C3779D599AAF753803D1AB4A78746D27F51DE`、清单 `93A03857264E8C11D36A983C65C9772DA1316A1EFAB1B4DDFDB538FF65A24E24`。旧原生源码 `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、清单 `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`，来源不合并；原生构建树 Debug650/Release414 文件按既有记录复核。只读核对 Ninja 命令图，不称新编译或全解决方案 0/0。
- 每配置私有输入 9 文件/3 目录：两个测试 EXE、NcmaNative.dll、5 个 FBX 与许可说明；输入保持只读，原测试只向全新 generated 目录写两个指定负例文件，最终字节逐项核验。输出 2 文件/2 目录，TEMP 0 文件/1 目录，均无链接；测试记录全部保留。
- 三个 PE 的本地导入引用各 2 项，外部导入引用 Debug15/Release33 项。实际解析后各 5 个 System32 文件；Release 的 21 个 API-set 引用涉及 8 个唯一名称，经系统加载器解析。枚举 OS 文件用标准只读句柄＋哈希/父目录守卫，允许系统组件库硬链接；源码/产品单链接规则未放宽，不宣称 OS/工具链全密封。
- 报告器缺失/重复动画标记、不完整 FBX 报告、截断输出四项负例拒绝，不计产品入口。首次路径表示失败 `native-animation-fbx-first/final.json` SHA `CE428EEAA0EF616987D0FD25D0873C25508773CF242D71CD916EDA54BE854632` 保留失败与 0 执行；第二轮只规范预期 EXE 路径，不改生产/测试源码。
- 最终 `out/verification/m8-7/native-animation-fbx-second/final.json` SHA **`5373554B9C76EBE91F5531FE2D0C46CADB826B5DC1413772D4B04972F42787CF`**：failure=null、allTestsPassed/protectedArtifactsUnchanged=true、2 CTest 进程/4 入口，stageAccepted=false。baseline `0C06695FE34C4A875C1B23F53BCDBEDBA1741DE264D2E1FC3E6E3ED19242EE8E`；source-and-controls `330A78B0B1B9E6D97CCE862AF1EEBEE7C73AEE622119A83BE8EAD3750E04C6D1`。
- 正式 EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`、journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`、固定25树/8索引、上一轮资产导入与受检历史保持不变，无遗留本轮辅助进程；不扩大为全部更早历史重审。

## 前一批：资产导入原入口双配置通过（2026-11-26）

原 `NcmaAssetImportTests` 完整入口已通过：**Debug 26/26（16.2271 秒），Release 26/26（12.4305 秒）**。保留原 120 秒上限、26 个用例及所有断言；两配置各执行一次，没有筛选或重试直到通过。

覆盖真实 FBX 导入 worker、ASCII/二进制与静态模型、重导入身份/拓扑确认、派生资源发布及冷重启、Play/Undo/Redo 版本隔离，以及崩溃、超时、内存限制、撤权、取消和损坏结果拒绝。成功不代表任意用户 FBX、长稳、零分配、目标机性能或实际编辑器界面验收。

测试依赖图从 `79F65F9A...` 捕获副本显式离线构建，两配置均 **0 警告/0 错误**。原生插件和打包工具沿用 `10AC17A5...` 历史产物，并核对生产源码一致；没有将旧包重贴为新构建，也未运行或部署正式 EXE。

三次测试前的验证脚本失败均为 **0 次执行**，保留不改判；真正执行后，旧汇总器缺少路径比较函数，两个原入口已经成功退出。新补充报告仅重解析既有完整日志/JUnit，核对全部 26 项顺序与输出，**新增测试执行为 0**。

累计按各自来源记录 **157/197/config＝140 原入口＋17 补充入口**，不是全部在当前源码上重跑。剩余 **3 个非延期入口**：原生 Animation、FbxImport 和 EditorServices GPU 预览；37 个延期入口不计通过。GPU 图像测试 v2 仍待确认、未实施。

下一步核对并运行两个原生动画/FBX 入口。独立 Figma UI 实现、人工/E5-D/长稳及 M8.7/M8 整体验收仍未完成。正式 151 文件、部署 journal、固定输入与受检历史证据未变；无提交推送、模型/密钥或安全配置操作。

### 输入、执行与边界

- 当前物理捕获 `5d4c6a24f6614702a469cc8a8ac6a1a5`，源 `79F65F9A85FA00D78A1580265F3C3779D599AAF753803D1AB4A78746D27F51DE`，清单 `93A03857264E8C11D36A983C65C9772DA1316A1EFAB1B4DDFDB538FF65A24E24`。没有新增产品/测试源码变更或新捕获。
- 原 `Ncma.Asset.Import.Tests` 完整引用图包含真实 ImportWorker，显式本地还原后 `--no-restore --no-incremental -warnaserror`；Debug/Release 各 0/0。还原＋构建耗时 96.8255/96.0481 秒（编译日志 90.41/89.88 秒），不是性能验收。
- 每配置产物 447 文件、180 个 Ncma PE 配置检查；测试运行目录 65 文件/29 DLL，worker 9 文件/3 DLL，与各自 deps 闭包一致。没有全解决方案、全原生或新产品包重编。
- 历史原生及包源 `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076` / 清单 `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`。当前捕获仅有 8 个明确托管测试文件差异，导入与原生生产输入不变；来源分开记录，不能称所有 157 项已按79F6重测。
- 每配置私有输入 584 文件/56 目录：测试、worker、两原生 DLL、5 个 FBX＋许可说明，以及 5 个完整支持包。支持包文件数为 Editor145、PlayerNull57、PlayerDx11114、PlayerNullPhysics68、PlayerDx11Physics117；原测试只使用 Editor、PlayerNull、PlayerDx11 三项。原包清单、每文件哈希、配置和来源核验后整包复制，只将私有索引路径重定位，不更改清单/来源。
- 实际 Editor 包校验后只运行包内导入 worker DLL；Player 包应被导入工具入口拒绝，没有运行 Editor/Player apphost。普通 worker 和负例子进程仍由原 ImportCoordinator 的身份/超时/取消逻辑管理，验证器未添加强制终止；不声称已逐个记录子 PID。
- 两原生 DLL 的直接依赖：Debug11项；Release24项，其中15个 API-set 引用对应8个唯一名称。系统加载器逐一解析到 System32/ucrtbase.dll，并核验哈希。系统组件库硬链接仅在已枚举的 System32 依赖中允许，以父目录守卫和标准只读句柄保持；源码/产品输入仍执行原单链接捕获规则。不是整个 OS 或间接依赖密封证明。
- 原197库存映射到每配置私有 `ctest -N` 1项，原三个位置参数及显式 verification-workspace 路由保持语义，仅换隔离路径；原120秒不改。完整命令、工作目录、JUnit、26个终态名称及顺序均一致。
- 原 harness 跑完所有 case 再汇总；长路径派生资源各1个871字节 .nca，TEMP 各294文件/354目录/0链接，3个独占临时叶目录。包括故障/损坏/压力夹具，全部保留；不把所有保留文件误称有效资产。输入外仅允许原长路径输出和独立TEMP。
- 正常 GC；不改预算、断言或等待。导入 responsiveness 的100次 pump/sample 与原5秒界限通过，不代表渲染帧率/零分配或 E5-D 通过。4个报告负控制仅检查报告器，不新增引擎入口。完成后无遗留测试/worker 进程。

### 失败保留与补充归因

1. `asset-import-first/prepare-result.json`：`B247F05B21077B5B6D2FD7FD029A03B201D31CA13E4224D55A907438ABAC1A71`，误把 Windows API-set 要求为实体 DLL，0次测试。两配置构建成功报告为 `0DE50C28679A557E500A08193D6AB53E40F9CDDA6F0446C4A9506FD3083F1AD0`，后续复用，没有重建。
2. `asset-import-second/final.json`：`24A282F761ACF6C873A40E972DDD2F33DFCE394A04FFDA1DF1B0F03282B14130`，执行器误读第二目录不存在的 readiness，0次测试。原准备报告 `6542688638E21BF90611D386390B845FA44BE8A43BA0022DA95F30076F0D1B7E` 已通过。
3. `asset-import-second/execution-addendum/final.json`：`6830FE5C8AC00957B3F8C656EEC5A6F4B170F6FE0944586C1EC4AE774CE0E205`，源码单链接约束误用于 Windows kernel32/ole32 系统组件，0次测试。只读核对哈希未变及 WinSxS 正常硬链接，不修改系统文件/ACL/策略。
4. `asset-import-second/execution-addendum-second/final.json`：`D3CD87143DEA45B57F28B9DFBB43E1277FD4A5C516FD631A67781779EEE095FB`，**实际执行2次**，两个 CTest exit0、原日志均26/26；报告缺少 BcSamePath 函数，旧 allTestsPassed=false 原样保留，不能删除或重贴为成功。
5. `asset-import-second/report-addendum/final.json`：`31271F0389B312507BF44CB9476F1D14CD4656FAEA500DE96D844FE4A89D1C54`，只读重解析以上两次结果，**newTestExecutions=0、originalTestExecutions=2、verified=true、failure=null**。新增接受1入口/config；不是重跑或改判原失败报告。

所有路径均位于 `out/verification/m8-7/`。正式 EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`、journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`、固定25树/8索引及受检历史证据保持；不宣称所有更早历史重新验收。

## 前一批执行：CodeGen 构建与发布合同双配置通过（2026-11-26）

原 `NcmaCodeGenTests.BuildContracts` 和 `PublishContracts` 已完成 **Debug、Release 各 2/2**。每配置实际执行构建序列 17 条命令（含 4 次预期拒绝）及 Editor/Player 两次发布，合计 38 条原始命令；原断言、3600 秒入口上限及 180 秒子命令上限均未修改。

构建验证覆盖无操作构建、增量/干净构建一致性、声明和引用移除/恢复、冲突失败保护，以及运行/发布目录拒绝编译器依赖泄漏。发布产物分别为 Editor 65 文件、Player 51 文件，逐项审计；**未启动这些 EXE，也未替换正式安装**。当前只验证本机 SDK 9.0.315，不代表 SDK 8 或 VS 宿主矩阵通过。

使用同一 `79F65F9A...` 捕获的完整源码副本与已验证测试运行时，四个独立目录分别使用显式本地还原源及私有缓存。首次准备脚本的条件字符串数组构造错误在测试前被拒绝（0 次执行）；失败证据保留，第二轮仅修验证助手，未修改产品/测试源码。

累计按各自来源记录 **156/197/config＝139 原入口＋17 补充入口**，不冒充全部在当前源码上重跑。剩余 **4 个非延期入口**：EditorServices GPU 预览、AssetImport、Animation、FbxImport；37 个延期入口不计通过。GPU 图像测试 v2 仍待确认，尚未添加等待。

下一步审核并执行剩余资产导入/动画入口。独立 Figma UI 实现、人工验收、E5-D、长稳和 M8.7/M8 整体验收仍未完成。本轮正式 151 文件、部署 journal、固定输入及历史证据不变，无部署、Git、模型或密钥操作。

### 原入口结果

| 原入口 | Debug | Release | 原合同 |
| --- | --- | --- | --- |
| BuildContracts | 通过，98.9188 秒 | 通过，100.751 秒 | 各 17 条命令、6 个汇总组、4 次预期拒绝 |
| PublishContracts | 通过，111.527 秒 | 通过，108.165 秒 | 各 2 次实际发布、2 个汇总组 |

- 原 197 项库存映射到四个私有 `ctest -N` 单入口；原完整命令、工作目录、完整日志/JUnit/回执逐项核对，无筛选内部 case。构建序列有前后依赖，失败时未到达步骤不能算通过；本次四个入口实际全部执行完毕。
- 物理捕获 `5d4c6a24f6614702a469cc8a8ac6a1a5`，源 `79F65F9A85FA00D78A1580265F3C3779D599AAF753803D1AB4A78746D27F51DE`，清单 `93A03857264E8C11D36A983C65C9772DA1316A1EFAB1B4DDFDB538FF65A24E24`；复用默认测试图构建 `BB41618D...`，不是本轮重编整个解决方案或原生插件。
- 每入口输入 5179 文件/504 目录＝5107 捕获源码＋72 运行文件；源码/配方在执行期间持有读取句柄。原 harness 只在自己的唯一 GUID 输出目录创建/修改动态夹具；这些动态源码另行记录，不声称它们包含在引擎捕获源哈希内。
- 原捕获配方仅重定位根路径，保留显式 Compile/无默认 glob；通过 `DirectoryBuildPropsPath` 使用。实际 `project.assets.json` 核对单一显式离线配置、本地源、私有缓存：构建各 13 份，发布各 32 份；每入口 17 个本地包归档与已有离线 feed 字节一致。无隐式联网兜底、签名放宽或整条 Build 脚本捷径；不是工具链完全密封证明。
- 正向子命令无编译警告/错误；反例分别拒绝本地/引用身份冲突（NCMA007）、运行泄漏（NCMADEP001）、发布泄漏（NCMADEP002）。验证器每入口 6 个负控制，共 24 个，仅验证报告拒绝逻辑，不新增引擎入口。
- 默认发布 AI/extensions 均关闭；Editor 65 文件、Player 51 文件与原审计逐项相同，无 Roslyn/生成器运行泄漏。每构建夹具发布 5 文件；所有 EXE 仅产物审计，未执行。隔离源码内正式 EXE 不存在，原内部检查为 null/null；真实正式 151 文件由外层独立审计，不混淆两者。
- 生成器实际目标 .NETStandard2.0 / Roslyn 引用 4.8.0.0；本机选择 SDK 9.0.315，仅是当前宿主实测，不恢复全仓 SDK 钉死，也不宣称 SDK 8/VS 已验证。

### 准备失败与证据

首次 `codegen-build-publish-first` 因 PowerShell 数组表达式形成单个合并字符串，合法条件引用被判未知；失败发生在测试前，0 次执行。报告 `CFF4651F087E6D434920818A0DE21D3365EDFB458B05A4CF1BF9500CA632D28A` 保留不改判；第二目录仅改为两个明确的字面字符串，未知条件和还原覆盖依然拒绝。

第二轮 `out/verification/m8-7/codegen-build-publish-second`：

- 准备报告：`5E5D02A05568F6B3B26F1794DA19A3D961786CE04342C58F02283D638FA8CC3B`。
- 最终报告：`898C89FE4D10BB2511502FE13DDAD0896CD6D69BC355105B6FABA7BBC67DBD60`，4 次实际执行、全部通过、failure=null、protectedArtifactsUnchanged=true。
- 原始命令 argv、子进程记录、stdout/stderr、binlog、回执、完整发布文件集与还原资产保存在各 `case-*/source/out/verification/ecs-e6/codegen-build-contracts/*`；外层结果在各 `record` 下。测试输出全部保留，无删除/强制清理。
- 正式 EXE SHA `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。固定 25 树/8 索引及受检历史证据未变，0 遗留测试/编译进程。不是全部更早历史重新验收。

## 前一批执行：CodeGen 默认入口双配置通过，GPU v2 仍待确认（2026-11-26）

原 `NcmaCodeGenTests` 无参数入口已完成：**Debug 26/26（10.4317 秒），Release 26/26（8.37866 秒）**，保留原 60 秒超时，无用例筛选、跳过或断言修改。五个源码分组的 26 个 case 名称/顺序及完整日志逐项核对。

覆盖组件生成与失效、数值 Export、跨程序集身份/聚合、生产组件字段元数据差分及原 19 类型组合注册。日志还核对 5 个畸形身份样本、14 个模块清单样本、10 对拒绝差分；这些内部样本不另算登记入口。两边各 7 个报告负控制也不算引擎测试。

从当前 `79F65F9A...` 捕获副本离线构建 CodeGen 测试完整依赖图，双配置均 0 警告/0 错误；不是全解决方案或原生重编译。首次准备因验证脚本无序属性的 JSON 顺序比较失败，实际 0 次测试；保留原记录，在新目录仅改为有序属性后复用已核验构建。

累计按各自来源保留 **154/197/config＝137 原入口＋17 补充入口**，不是所有 154 项都在新 `79F6` 源码上重跑。剩余 **6 个非延期入口**：EditorServices 预览问题、CodeGen BuildContracts/PublishContracts、AssetImport、Animation、FbxImport；37 个延期入口不计通过。GPU 图像正确性测试 v2 仍待用户确认，未添加等待或改写历史失败。

下一步先审核原 BuildContracts/PublishContracts 的离线还原、动态夹具、子编译进程和发布产物闭包，再执行原入口；本次默认入口不能替代它们。正式 EXE、部署日志、固定输入和历史证据未变；无提交推送、模型或密钥访问。独立 Figma UI、人工/E5-D/长稳和整阶段验收仍未完成。

### 实际执行与来源

- 同一物理捕获 `5d4c6a24f6614702a469cc8a8ac6a1a5` / 源 `79F65F9A85FA00D78A1580265F3C3779D599AAF753803D1AB4A78746D27F51DE` / 清单 `93A03857264E8C11D36A983C65C9772DA1316A1EFAB1B4DDFDB538FF65A24E24`。本轮无产品或测试源码变更，不是新的捕获版本。
- 显式离线还原后 `--no-restore --no-incremental -warnaserror` 构建 `Ncma.CodeGen.Tests` 的完整引用图，两配置均 0/0。编译耗时 Debug 52.50 秒、Release 53.16 秒；不含所有准备审计时间，不是性能验收。
- 每配置完整产物 265 文件，85 个 Ncma PE 配置检查；执行目录 72 文件，依赖清单准确映射 22 个主运行时 DLL＋26 个 Roslyn 本地化卫星 DLL。5 个无独立 runtime 资产的包项明确登记，不伪称丢失依赖被跳过；部分 API 由当前共享框架提供。
- 隔离执行输入每配置 5179 文件/499 目录：全部 5107 捕获源码＋72 运行文件。字段差分的 `Repository()` 定位到这份副本，不扫描活跃工作树。原生插件、GUI、真实模型及子构建路由均未用于默认 case；CodeGen 的内存 Roslyn 编译属于测试本身。
- 原 197 项库存及源 CMake 注册核对后，映射原 `NcmaCodeGenTests` 无参数入口，私有 `ctest -N` 各 1 项，工作目录仍为相应源码根，原 60 秒不改。完整日志核对 actual command/工作目录/26 个终态及 JUnit；0 TEMP 文件/1 TEMP 根目录，输入和构建产物未变，0 遗留测试进程。

### 结论限制

默认 26 case 通过证明此次生成器/字段/身份/组合语义测试通过，不证明 SDK 8/9/VS 宿主矩阵、真实 MSBuild 增量构建/发布泄漏门禁或产品 apphost 启动。原 `BuildContracts` 和 `PublishContracts` 是另外两个 3600 秒入口，尚未执行；它们的源代码已阅读，但子进程、离线还原和发布闭包还需专门审核。首个构建合同是依赖前一步产物的序列，若将来早退，不把未到达步骤计为通过；发布合同原有两个产品聚合失败逻辑保留。

本轮不改变 GPU 非阻塞背压契约，也不接受此前诊断全绿的一次完整 Editor 执行。16 个固定复现失败和四项测试 v2 待确认状态原样保留。已有 153 项来源留在各自历史记录，本次仅增加 CodeGen 默认 1 项/config；不能用默认 CodeGen 通过代替构建/发布模式或整引擎通过。

### 证据与首次准备失败

- 构建与首次准备目录 `out/verification/m8-7/codegen-default-first`。`build-result.json` SHA `BB41618DC9632F3F5461609F57D88EA36BCCB311FCD9C19DB8A4DAB1C003F53B`。
- 首次 `final.json` SHA `D179892B9D542D2D8CE864C17AD2A9E294EA28D5A46578BEA8463D54222FA330`，实际测试 0 次，验证脚本将 `{name,value}` 与无序 `{value,name}` 按 JSON 字面比较而失败。字段内容、命令、60 秒超时无差异；只读比较明确证明有序对象等于原 CTest 库存。
- 第二轮 `out/verification/m8-7/codegen-default-second/baseline.json` SHA `94AA7FCCC7848B6346D2FDA510D62C03962F35646A0BEC0F0D57F44AF3751666`；全部首轮 8873 文件及之前预览诊断 20637 文件作为不变证据保留。
- `prepare-result.json` SHA `F55EEE0971CE496CA2BE1D8F774609216174DF10C27544FC6E251018193D7652`。
- `final.json` SHA `40F85D1370E9DC31EF50B352C4F398EBD9ABFAD19E6C296433C2464F041676C3`：2 次原入口执行、双配置通过、无基础设施失败、保护核验通过，新增登记入口 1/config，`stageAccepted=false`。
- 完整日志：第二轮 `registry-Debug/Testing/Temporary/LastTest.log` 和 `registry-Release/Testing/Temporary/LastTest.log`；两边 JUnit、逐项报告与 14 个报告负控制均保留。

正式 151 文件、EXE `F60240AE...`、journal `6FD35018...`、25 固定输入树/8 索引、此前预览诊断与首次准备记录保持不变；未重跑所有更早历史递归链，不声称整历史重新验收。本轮无部署、Git、安全设置或真实 AI/密钥操作。

## 前一批执行：GPU 预览背压已定位，测试 v2 仍待确认（2026-11-26）

已完成失败分支诊断，但**尚未修复或接受完整 Editor 入口**。只在四处原断言失败后采集状态，原判断条件、帧数、超时及生产代码均未改变。

诊断版原完整入口 Debug/Release 本次各 461/461 通过（125.86/122.43 秒），随后预先固定的 10 轮 × 4 原用例 × 2 配置复现共 80 次：Debug 36 通过/4 失败，Release 28 通过/12 失败。不能用前一次偶然全绿覆盖后续失败。

16 个失败现场全部显示：动画快照有效、相机和几何存在，`SkinBackpressureFrames=1`、`GpuSubmitted=false`，渲染帧未故障、API 验证错误/警告为 0。实际命中三槽蒙皮上传的非阻塞 Busy 路径；不是本轮证据中的动画推进失败。隐藏窗口未刷新/驱动排队原因尚未单独证明，不能宣称已发现生产渲染缺陷。

建议四项图像正确性测试 v2 在每帧提交前使用既有、有 2 秒上限的 `WaitIdle`，保留原 16/16/4/8 帧、图像、动画与资源释放断言，原完整入口 180 秒不变；生产非阻塞路径和独立背压测试不改，不重试直到通过。**该测试同步策略已询问用户，尚未批准/实施。**

新增验收覆盖为 0，既有 153/197/config 不重新宣称为本次源码全量验证；7 个非延期入口仍未全部接受，37 个延期入口不计通过。独立 Figma UI、人工/E5-D/长稳及 M8.7/M8 整体验收仍未完成。正式 EXE、部署日志、固定输入及旧失败证据未变；未部署、提交推送或访问模型/密钥。

### 捕获、构建与执行归因

- 仅改变 4 个测试文件中的失败诊断包装并新增 `PreviewFailureDiagnostics.cs`；原条件完整保留。正常成功帧不读取诊断、不等待、不分配诊断对象。异常只记录观察异常类型，仍由原断言失败，不吞掉产品失败。
- 新物理捕获 `5d4c6a24f6614702a469cc8a8ac6a1a5`，源哈希 `79F65F9A85FA00D78A1580265F3C3779D599AAF753803D1AB4A78746D27F51DE`，清单哈希 `93A03857264E8C11D36A983C65C9772DA1316A1EFAB1B4DDFDB538FF65A24E24`。5107 文件中 5102 不变，准确 5 个测试诊断变化；不是生产修复。
- 从捕获副本、原离线源构建 Editor.Services.Tests 与 ImportWorker 两个完整依赖图，Debug/Release 四图全部 0 警告/0 错误。不是全解决方案重编译；既有原生字节未改、未重贴来源标识。
- 原 `NcmaEditorServiceTests` 保留完整 461 case 名称/顺序、默认两参数及 180 秒超时，两次均执行到底。报告负控制 10 项不计引擎覆盖；原内嵌故意失败 harness 仍需独立外层 PASS，不任意过滤 FAIL。
- 固定复现仅通过反射选取同一测试程序集内的原四个 Action；10 轮在执行前写入计划，无新增睡眠、GPU 等待、动作重试或测试断言修改。诊断驱动是独立 BCL-only 工具，非产品依赖。80 次完成，不替代登记入口、性能或长稳验收。

| 原用例 | Debug 失败/10 | Release 失败/10 |
| --- | ---: | ---: |
| 动画图画布 | 1 | 6 |
| 分层蒙皮预览 | 0 | 1 |
| Montage/Notify 预览 | 0 | 2 |
| AI 速度绑定预览 | 3 | 3 |

### 结论和后续边界

`GpuSkinning.cs` 已明确允许非阻塞背压跳过呈现但不跳过模拟；`SkinKernel::SelectSlot` 在三槽查询尚未完成时返回 Busy。四项原测试却把每次呈现成功作为无条件前提，未建立 GPU 完成前置条件。当前确证的是**测试前提与现有非阻塞合同不一致**；不能据此修改生产端为阻塞模式，也不能把 Busy 改判为成功。

待用户确认 v2 后，逐帧等待只用于图像正确性测试，等待超时/设备故障原样失败；每个逻辑步仍只 Advance 一次、Draw 一次，原图像、Tick、API 0/0、独立 World、作者数据隔离和释放断言不删。需新捕获构建，预设固定次数检查及完整双配置复测，保留历史 6817、当前 79F6 的所有成功/失败记录。现有非阻塞/背压合同测试保持原测量方式，不以此宣称 FPS/零分配/目标机性能。

### 证据

目录：`out/verification/m8-7/editor-preview-diagnostics-first`。

- `baseline.json`：`1ACBFF0DBE0DADFD3F14D2A6B6E3E45B4EEB5F6A0B78E41D3D2BBA3291558DBE`。
- `build-result.json`：`00A8097E134E492630B8D6B36838741F931A5F1554014217E29AA6316BEE0B05`；`prepare-result.json`：`4767C9B896DF81767B850F3BC26100B3667D587374A83918A4933CF181905EDD`。
- 原完整入口 `final.json`：`F2FC6F9F995FF23138E08EA5D7E0928ACD3A08232BFE425FF95C4D3EA1D6DD27`，本次双配置全绿仅属该次执行，`newlyAcceptedEntries=0`。
- 固定复现 `reproduction/final.json`：`B9B91E53BC4C4BBE175DBD146DC9C80CC6BFC6B525A70AE7053B1F5C04B71A00`，80 次完成、16 次失败、无基础设施失败；完整日志与逐次状态均保留。
- 原历史失败补充结论仍为 `C355152AB475F1F42E237DAA655C25021B6640C1EF3C570BADDB04FA29AE01E8`，不改判、不删除。

固定复现首次启动审批观察超时后，只读检查确认没有计划/结果文件和对应进程，才按原命令重试一次；不是测试失败重试。后续只读沙箱 CIM 查询拒绝访问不归因为引擎失败，实际受检 runner 已完成零遗留进程检查。正式 151 文件/EXE `F60240AE...`、journal `6FD35018...`、25 固定树/8 索引及前轮失败树均核验未变；本轮未重跑更早全部历史递归链，不扩大保护检查声称。

## 历史执行：首次完整编辑器服务测试失败（2026-11-26）

原 `NcmaEditorServiceTests` 完整入口已执行双配置，**未通过**。Debug 460/461，Release 457/461，耗时分别 126.050/127.984 秒；两边均跑完全部 461 个独立 case，保留原 180 秒超时，无筛选、跳过或断言修改。

失败集中在独立动画 GPU 预览：AI 速度绑定预览两配置均失败；Release 另有动画图画布、分层蒙皮、Montage/Notify 预览失败。当前只确认预览提交断言失败，尚未证实是 GPU 背压、场景提取还是其他原因，不把推测写成结论。

累计通过覆盖仍为 **153/197/config**（136 原入口＋17 补充）；剩余 7 个非延期入口中，1 个本次已测失败、6 个尚待执行。24 个 PowerShell 5.1＋13 个完整 apphost 仍延期，未计通过。独立 Figma 参考 UI 制作界面、人工/E5-D/长稳及 M8.7/M8 整体验收仍未完成。

下一步先给这 4 处预览断言补齐不改变行为的诊断，区分图快照、相机/几何、蒙皮上传背压与实际提交结果，再修复已证实问题并重跑完整双配置。不得靠放宽断言、增加超时、忽略 GPU Busy 或重复运行直到偶然通过来结案。

### 本轮结果与边界

| 配置 | 原 CTest 入口 | 内部 case | 原超时 | 实际耗时 |
| --- | --- | --- | --- | --- |
| Debug | 0/1，通过条件未满足 | 460 通过 / 1 失败 / 461 完整结束 | 180 秒 | 126.050 秒 |
| Release | 0/1，通过条件未满足 | 457 通过 / 4 失败 / 461 完整结束 | 180 秒 | 127.984 秒 |

两次实际执行的 case 名称和顺序完全一致。内部通过 case 不单独扩张登记入口覆盖数。原工作流 harness 的故意注入失败位于独立的“runs every case after first failure”正例内，原 8 子项/7通过/1注入失败及外层 PASS 均核对；不是额外产品失败，也不是任意忽略日志中的 FAIL。补充报告 2 次实际结果核对及 10 个报告负控制不是新增引擎测试。

失败位置（原源码未修改）：

- `AiAnimationWorkflowTests.JointGpu.cs:32`：Debug/Release 的 `preview.Draw(...)` 返回值断言。
- `GraphAuthoringTests.cs:100`：Release 的画布图预览提交断言。
- `LayerAuthoringTests.cs:75`：Release 的分层预览提交/控件联合断言。
- `MontageAuthoringTests.cs:69`：Release 的 Montage 预览提交/轨道联合断言。

后三项同一行包含多个条件，目前不能仅凭栈帧将失败精确归因到某个子条件。源码表明 `SceneRenderSession.Submit` 在无相机/几何或蒙皮上传背压时都可返回 false；尚无本轮计数/帧快照证明实际命中了哪一分支。未改生产 Busy 语义，未添加 GPU 等待或测试重试。

### 输入、构建与报告修正

复用 current `68176855…` / capture `22048789…` / manifest `BBAC56F6…` 的默认 Editor.Services.Tests 图：651 文件、271 个配置已核对托管 PE；不是本轮全解决方案重建。单独从该捕获副本离线构建 ImportWorker 图，第二轮 Debug/Release 均 0 警告/0 错误。原生旧 `10AC17A5…/A1E83F78…` 与当前捕获仅 3 个托管动画测试文件差异，继续用已核验的原生字节，不重贴旧回执为新源码。每配置私有输入 5,413 文件/519 目录，含完整 5,106 捕获源码文件、MCP/Gameplay/Worker 闭包、FBX、字体及原 145 文件支持包。未执行旧支持包 apphost。

1. `editor-full-first` 在测试前停止：验证助手误把原 deps 中 project/reference 两条 `NcmaEngine.dll` 别名当成两个物理运行库；原 Debug Worker 构建成功，测试执行 0。失败原目录完整保留。
2. `editor-full-second` 仅精确允许已核验的这对别名，共用同一受哈希保护的物理 PE，其他重复仍拒绝。Debug 真正跑完后，助手因漏列原 MCP 的 `out/sessions/audit-<instance>.jsonl` 持久审计而停止。原 final 的 `testsExecuted=0` 是在填入行之前中止造成的计数缺陷，**实际已执行 Debug 1 次**；原 final 保留不覆盖。
3. 新 `completion-addendum` 验证该文件恰好两条同请求审计：拒绝→人工批准提交（revision 0→1），没有遗留 session descriptor，也无其他未声明输入变动。Debug 只重新解析证据，不重跑；仅补跑尚未执行的 Release 1 次。原产品、原测试、超时均未变。

权威完整结果：`out/verification/m8-7/editor-full-second/completion-addendum/final.json`，SHA256 `C355152AB475F1F42E237DAA655C25021B6640C1EF3C570BADDB04FA29AE01E8`。旧失败 final `4F859B9A…` 和首轮准备失败 `DFC899D1…` 仍保留失败状态；补充报告仅纠正执行计数/输出归因，不改判产品失败。历史/固定25树8索引/正式151文件核验未变，EXE `F60240AE…`、journal `6FD35018…`，相关测试辅助进程 0。无部署、Git、真实模型/密钥、ACL/MIC/策略变更；构建仅使用既有离线本地源。

## 前一批：3个构建门禁通过（2026-11-26）

3个原始构建门禁已在隔离目录完成双配置验证：**Debug 3/3、Release 3/3通过**，第三轮共6次执行，原断言和超时保持不变。覆盖C/C++头文件依赖跟踪、GUI双着色器和16组封闭着色器的确定性生成及失败保护。

| 原入口 | 原外层超时 | Debug（秒） | Release（秒） |
| --- | --- | --- | --- |
| NcmaDependencyTrackingTests | 300秒 | 5.65836 | 4.93438 |
| NcmaGuiShaderBuildTests | 未显式设置 | 0.2488 | 0.202196 |
| NcmaClosedShaderBuildTests | 未显式设置 | 8.37642 | 7.91022 |

原CTest总耗时14.29/13.05秒，仅表示测试耗时。依赖测试worker280秒/单步90秒、着色器子进程30秒、坏HLSL夹具构建120秒均沿用原值；没有为了通过测试扩大超时。原197登记清单逐项比对后，私有CTest-N均准确为3，配置/参数语义/属性保持不变，仅重绑审核过的隔离输入输出路径。

### 实际验证与边界

- 依赖跟踪：真实C与C++探针，错误本地化前缀的零依赖负控制、修正前缀重编译和已知头文件依赖、未变更no-op、头文件17→29后重编译，10步完整执行。每配置6次目标编译调用和1次no-op，不包含工具链探测，不膨胀成10个独立用例或增量构建性能验收。
- GUI：真实生成器7次调用，退出码0/0/1/1/1/1/1；双着色器确定性字节、无旧字体blob、两个语法错误保持之前输出、空输入不生成输出、非法输出路径拒绝。每份生成头4497字节，SHA256 `E136B32C9406FF6942638C0D36FD2D3B752BD545B3E313C8541383877ECDE489`。
- 封闭着色器：真实生成器6次调用，退出码0/0/1/1/1/1；16组确定性字节、非法路径、真实编译的坏HLSL夹具拒绝并保留既有输出/不创建缺失输出。每份生成头193712字节，SHA256 `3208870114E05B3FD36EE23C9BDE6303F68B1B75EC4F47B438617926695B09FE`。该负例程序按原脚本在Debug/Release两轮中都以Release构建。
- 两套生成头分别等于原已封存生产生成头，证明本次确定性及编译失败保护，不等于独立图像正确性、GPU渲染、任意IO失败原子恢复、0B或E5-D性能验收。
- 完整LastTest逐块核对原命令/目录/终止状态/全部完成标志，并核对JUnit和磁盘中间产物。6项正向汇总及18项空/重复/截断日志负例通过；负例不是额外引擎测试。

### 来源与失败保留

第一轮按用户要求暂停，未执行测试。第二轮Debug/Release各2/3通过：隔离验证脚本把原CMake路径改成混合斜杠，使依赖测试比较同一个头文件路径时失败；当时尚未执行后续no-op/头文件变更检查。第三轮只把隔离入口路径恢复为原来的正斜杠格式，重新执行全部3项；未修改引擎源码、原测试源码、断言或超时。前两轮目录和失败原始记录完整保留，不改判，也不重复计入覆盖数。

复用原生10AC/A1E8构建的两个着色器工具：物理捕获与当前6817/BBAC逐项核验，5103文件相同，仅3个托管动画测试文件变化；当前4053非托管文件一致。原650个Debug/414个Release构建文件及后续已声明扩展均受历史核验保护，原0警告/0错误构建回执不重写为当前源码回执。13个输入源码、前缀文件和两个工具组成每配置16文件/16目录私有输入；所有文件和引用头都保持不变。实际新夹具输出Debug107/Release105文件，各31目录；TEMP均0文件/1目录。直接System32依赖与API-set分开记录，不宣称整个操作系统/SDK是封闭构建环境。

无引擎整图/全解决方案重编译；确实执行了原测试的C/C++探针和坏HLSL编译器夹具构建，后者依原脚本在两配置下均使用Release。正式151文件、部署日志、固定输入和历史证据未变，无部署、Git或模型/密钥访问。 最终检查无相关辅助进程残留，未执行正式NcmaEngine.exe或延期apphost入口。

证据目录：`out/verification/m8-7/build-guards-third`。baseline `1341375B3D4A9FA274C4B16A761C503D7934E9AA2A3A6698BCDFC5E89F7AB60A`；prepare `10440BF623CBD0EF9A8537DAD00FD48290C8A8DC8DF53A1C45DAA8B0C7D3CCFC`；final `1CC067596B1738EA444C0048F32088C36C8AF7A4EE5CC5C52CA2C4645F6EC100`，failure=null/protected=true。第二轮原失败final `3C769A1D92D79E48C2C8369B6206782565341E855CB38EAD79EF10F6A89D7132`及首轮用户暂停树均原样留存。

累计 **153/197个登记入口/config**（136个原入口＋17个补充入口），剩余 **7个非延期入口＋37个延期入口**（24个PowerShell 5.1＋13个完整apphost）；延期不计通过，M8.7/M8尚未整体验收。

下一步审核并执行原 `NcmaEditorServiceTests` 汇总入口（180秒），先核对实际Editor、原生动画参考、MCP子进程、资源与可写夹具闭包；随后继续CodeGen及Build/Publish合同、资产/动画/FBX入口。独立Figma参考UI操作界面的实现与人工验收、E5-D目标机性能、长稳验收仍单独保留。 原CodeGen及Build/Publish合同仍未执行，不由本批原生构建门禁替代。下一入口只完成登记/部分源码读取，尚不具备完整执行就绪证明。

## 前一批执行：图形/呈现6入口与完整日志复核（2026-11-25）

图形与呈现 6 个原入口已完成双配置验证：**Debug 6/6、Release 6/6 通过**，共12次实际执行。覆盖真实DX11、图形DLL卸载/重载、GUI呈现与像素窗口，以及原有 `dotnet` 候选DX11/CPU烟测；候选均8帧后正常释放资源，未替代独立apphost验收。

| 原入口 | 原超时（秒） | Debug（秒） | Release（秒） |
| --- | --- | --- | --- |
| NcmaRendererNativeTests | 30 | 6.30668 | 6.66109 |
| NcmaGraphicsReloadTests | 60 | 1.38143 | 1.87445 |
| NcmaPresentationNativeTests | 30 | 1.32167 | 1.04765 |
| NcmaPlatformPixelWindowTests | 30 | 0.0346681 | 0.0342079 |
| NcmaCandidateGraphicsSmoke | 60 | 1.36581 | 1.52262 |
| NcmaCandidatePresentationSmoke | 30 | 0.447362 | 0.366814 |

原CTest总耗时Debug10.87秒/Release11.52秒，仅表示测试耗时，不是游戏帧时。四项原生EXE与两项原有dotnet候选分别归因；未执行正式NcmaEngine.exe或延期的完整apphost门禁。

### 已验证范围与限制

- Renderer：真实DX11、封闭着色器16组字节/反射对照和64个键负例、资源/皮肤/UI/环境/后处理原断言；GPU completion/diagnostic/source timing/work timing/snapshot分别报告476/31/61/104/54项顺序检查，不膨胀为独立CaseHarness用例。快照日志的E5.D标签不是目标机性能验收。
- GraphicsReload：每配置3代真实Platform/Renderer/Gui/Text DLL卸载重载、旧句柄拒绝、清屏像素和健康路径API0/0；不是长稳或真实设备移除试验。
- Presentation：10,000合成回调事件、按钮/UTF-8草稿/取消、密钥输入隔离、11个HRESULT故障回滚及重试，GUI准备诊断22次/11失败后ready；32次precision-wait生命周期。Latin/CJK在100/150/200%下原R8/RGBA6次和独立旧着色器18次整幅GPU比较通过，75%仅指R8相对RGBA字体上传载荷，非显存/FPS结论。
- PixelWindow：原67项边界、线程、注入尺寸不匹配清理及1920×1080/853×479实际像素窗口检查；未作帧率验收。
- 候选：原默认Editor的DX11/CPU各8帧、正常清理。每配置仅产生2个独立日志、9个TEMP目录；各日志准确包含初始化与首帧事件，输入文件集和内容未变。CPU入口加载所需模块但不创建渲染设备，不能称独立纯headless产品验收。

这是功能回归，不是E5-D/0B/FPS或真实设备丢失验收。渲染故障含注入及故意触发的无效GPU调用，不能笼统宣称整套API诊断0/0；健康路径按原断言验收。GUI只使用合成输入与 `fake-input-token`，未读用户密钥。DWM readback mask=1/highContrast=0只反映本机已支持能力，不等于完整外观或人工输入/DPI验收。正式151文件、部署日志、固定输入与历史证据核验未变，无部署、Git或模型调用。

### 源码、产物与报告修正

无新构建/restore：核对当前6817捕获与原生10AC捕获的完整副本，差异仍仅3个托管动画测试文件，当前4,053个非托管输入一致；复用原0警告/0错误构建产物而重新运行本轮测试，不改写旧源码回执。当前默认Editor来自6817直接依赖图，完整651文件/271个托管PE核验，每套隔离输入78文件（11原生PE＋65个Editor文件＋2个资源）、11目录，Editor运行程序集30个，AI/扩展均关闭。

首轮准备因错误的“每目标1个编译单元”假设失败，0测试；第二轮修正为渲染目标11个、其余各1个，原始CTest双配置6/6通过，但JUnit默认1024字节截断呈现输出导致汇总失败。首轮与第二轮失败记录全部保持不变。第三份独立报告仅复核同次执行的完整 `LastTest.log`：逐项核对原命令、目录、JUnit终止状态和全部原标记，新增12个正向日志检查及48个汇总器负例；**没有重跑测试、扩大输出/超时限制、修改断言或把12次计成24次**。

完整日志的非英文时间戳只作为原始字节证据保留，核对使用原ASCII记录边界，不重写日志。第三份报告新增0次引擎测试，原12次实际执行仍归属于second；第一轮准备失败和第二轮汇总失败不改判、不覆盖。

证据：执行及完整日志位于 `out/verification/m8-7/native-graphics-second`，准备baseline `A2CFA53C375EA95E6BC998F25CC18D29297604AB1C83BBC33B34106C341F1541`、prepare `C9A72F5D2BE98150524519F70CA3BF12E00129B9FC19728D3905DFD3C324C619`；原失败汇总 `2D945E39BFFC6956F94D2F07B29885B592D85D7C5D39085234DFDF4097380067`。当前补充报告位于 `out/verification/m8-7/native-graphics-report-third`，baseline `BD85DA9EA79D65BEFF39DBCBB4FCEBF3986CC0AE76CAB824F5216DCC31063DCC`、final `BBA62B72E9138015F27A0709F0F93993B75A8C8E2E31C49DF3C91999CED8A7A0`，failure=null/protected=true；报告读取的原命令/输入/日志哈希均绑定不变。

累计 **150/197 个登记入口/config**（133个原入口＋17个补充入口）；剩余 **10个非延期入口**、**37个延期入口**（24个PowerShell 5.1＋13个完整apphost）。延期不计通过，M8.7/M8尚未整体验收。

下一步核对并执行3个构建门禁：`NcmaDependencyTrackingTests`、`NcmaGuiShaderBuildTests`、`NcmaClosedShaderBuildTests`；之后继续EditorServices汇总、CodeGen及其Build/Publish合同、资产/动画/FBX入口。独立Figma参考UI界面的实现与人工验收、E5-D目标机性能、长稳验收仍单独保留。

## 前一批执行：原生基础与 C ABI 双配置回归（2026-11-25）

原生基础与 C ABI 8 个原入口已完成双配置验证：**Debug 8/8、Release 8/8 通过**，共16次执行。Pose、ASCII/Binary FBX 导入、真实 Box2D/Jolt 物理与角色、插件 ABI、C 布局和基础架构检查均通过；保留各入口原超时设置及 Release 断言。

| 原入口 | 原超时（秒） | Debug（秒） | Release（秒） |
| --- | --- | --- | --- |
| NcmaPoseKernelTests | 未显式设置，保持原值 | 0.186310 | 0.0178967 |
| NcmaImportKernelTests | 60 | 0.229127 | 0.0500544 |
| NcmaImportContractC | 未显式设置，保持原值 | 0.0087332 | 0.0093171 |
| NcmaPhysicsNativeTests | 120 | 0.0777537 | 0.0173507 |
| NcmaCharacterNativeTests | 120 | 0.802024 | 0.0736366 |
| NcmaPluginAbiTests | 未显式设置，保持原值 | 0.0108911 | 0.0109767 |
| NcmaPluginContractC | 未显式设置，保持原值 | 0.0078677 | 0.0088661 |
| NcmaArchitectureTests | 30 | 0.0278614 | 0.0137782 |

CTest用例耗时合计1.3505681/0.2018765秒，仅是本批测试运行时间，不是游戏帧时。每配置8个登记入口；原生顺序断言不伪装为独立CaseHarness计数。两个C入口分别含6/68条编译期静态断言，运行时返回ABI版本检查结果；PluginAbi原程序同样无成功文本，以真实终止码、JUnit和源码/构建绑定核验，不虚构PASS日志。

### 捕获、编译配置与运行闭包

本次没有重新编译：旧原生捕获10AC与当前6817的物理副本共核验5,103个相同文件，差异仅3个托管动画测试文件；当前4,053个非托管输入也逐项一致。复用已通过0警告/0错误构建的原生二进制，并在新私有目录重新测试，不改写旧回执、不沿用旧测试成绩。

来源映射为旧捕获74727a19/source10AC/A1E8 → 当前捕获22048789/source6817/BBAC；`source-equivalence.json` SHA `E90F2F0E592F1195455086412DBAC71EE5E45F762D12ADF120732E18652C5EDA` 保存精确文件集合/哈希及3文件差异。只读Ninja命令核验所选原生依赖图没有托管构建/部署入口，Debug/Release配置、C11和强制TestAssertions.h保持；原构建工具6项哈希一致，不宣称Windows SDK/操作系统完全密闭。

每配置输入15文件/6目录：8个EXE、5个DLL（含2个测试fixture）及2个FBX；直接PE依赖区分私有DLL、System32文件和API-set，系统传递加载不作全闭包保证。原197清单精确绑定到私有CTest8条，缺依赖不跳过；两配置全部执行后汇总，TEMP均0文件/1目录，输入0链接且前后未变，无遗留测试进程。

### 实际覆盖与边界

- Pose覆盖插值、混合/分层、原子批次、owner线程、过期/外来句柄及资源归零；4096次采样不是0B或性能证明。
- FBX比较ASCII/Binary原始流、骨骼/权重/动画键值、分页及三个加载阶段取消；参考值来自同引擎FbxCharacterImporter，不宣称独立算法金标准。
- 物理/角色使用真实Box2D/Jolt；测试编译单元包含PhysicsPlugin.cpp，故障注入不导出到产品。覆盖预检、资源耗尽/回滚、滑墙/坡道/台阶/高速、查询/过滤、不可逆数值变化后的fail-stop、失败关闭保留及32生命周期。不是全部正式DLL加载路径、跨平台确定性、长期泄漏或目标机帧率验收。
- 架构入口使用Null RHI验证基础合同并实跑2D/3D物理；Vulkan仅加载System32的loader并查询导出，不执行Vulkan渲染。

首轮 `native-current-first` 在0引擎测试时因CTest把argv[0]的反斜杠规范化为正斜杠，触发预期命令比对失败。8个入口逐项证明仅该分隔符差异；第二轮只修正预期argv[0]，其余参数/超时/断言不变。首轮整个文件树冻结保留，`prior-failure.json` SHA `527157C0532E04EE796202BF0BA9AAE9513B8930883F4C8D0DB820DF2B1755A2`；旧失败不改判。

### 交付状态与后续

累计 **144/197 个登记入口/config**（127个原入口＋17个补充入口）；剩余 **16个非延期入口**、**37个延期入口**（24个PowerShell 5.1＋13个完整apphost），延期不计通过。

下一步审核并执行原生图形/呈现6入口：`NcmaRendererNativeTests`、`NcmaGraphicsReloadTests`、`NcmaPresentationNativeTests`、`NcmaPlatformPixelWindowTests`、`NcmaCandidateGraphicsSmoke`、`NcmaCandidatePresentationSmoke`；先核对源码、工具链、图形运行环境与依赖闭包，保留原超时及断言。它们不替代已延期的完整Editor/Player apphost门禁。

另外仍需DependencyTracking/GuiShaderBuild/ClosedShaderBuild三项、EditorServiceTests汇总、CodeGenTests、AssetImportTests、AnimationTests、FbxImportTests，以及CodeGen BuildContracts/PublishContracts两项。以上16项均须当前输入下独立验收，不以本批结果替代。

正式151文件、部署日志、固定输入与历史证据均未变，无部署或提交推送。这是功能回归，不是E5-D、0B、长稳或完整产品入口验收；Vulkan仅有加载器探测，不代表已实现渲染。M8.7/M8与独立Figma参考UI界面仍未整体验收。

证据目录：`out/verification/m8-7/native-current-second`。baseline `C8839C6C6CBB1290C082A13E9550FF89CB1B4450258DC4EB8B7393C18DBA2BDE`；prepare `39524DD85C9ABE8CDACD2FB5B52BDB4B1E5CCB1BA37F75CE16D737AD0D095CA6`；final `C4681A1B4740ABE9713E86C141844B15EDEBA80197D6CB4885205C21FF45578B`，failure=null、protected=true。

## 前一批：Gameplay 剩余功能诊断与联合场景（2026-11-25）

### 原入口双配置结果

本批剩余22个Gameplay原入口，Debug/Release均 **22/22通过**（44次执行），各原30秒不变。每配置7入口内68项顺序工作负载/检查及15个独立Joint入口分别记录；100/1000/4096对象的空写、稀疏、全量、成员变更和替换均通过。CTest用例耗时合计21.616634/24.876766秒，不是帧时或目标性能。

| 原入口（各30秒） | 内层计数口径 | Debug | Release |
| --- | --- | --- | --- |
| `Baseline` | 11顺序工作负载/检查 | 0.490222s | 0.311212s |
| `ReadBaseline` | 9顺序工作负载/检查 | 0.322737s | 0.302893s |
| `MemoryV2` | 6顺序工作负载/检查 | 0.105802s | 0.102706s |
| `BaselineV2` | 11顺序工作负载/检查 | 0.326631s | 0.305564s |
| `ReadBaselineV2` | 9顺序工作负载/检查 | 0.320389s | 0.318479s |
| `DenseDiagnostics` | 2顺序工作负载/检查 | 0.238129s | 0.225505s |
| `ReadDiagnostics` | 20顺序工作负载/检查 | 0.295655s | 0.272904s |
| `Joint.100.none` | 1独立入口 | 0.34132s | 0.316718s |
| `Joint.100.sparse` | 1独立入口 | 0.349567s | 0.328272s |
| `Joint.100.full` | 1独立入口 | 0.3564s | 0.349476s |
| `Joint.100.membership` | 1独立入口 | 0.352695s | 0.34809s |
| `Joint.100.replace` | 1独立入口 | 0.338867s | 0.34801s |
| `Joint.1000.none` | 1独立入口 | 1.02652s | 1.0962s |
| `Joint.1000.sparse` | 1独立入口 | 1.03015s | 0.996547s |
| `Joint.1000.full` | 1独立入口 | 1.10416s | 1.09825s |
| `Joint.1000.membership` | 1独立入口 | 1.03124s | 1.00194s |
| `Joint.1000.replace` | 1独立入口 | 1.03818s | 1.0248s |
| `Joint.4096.none` | 1独立入口 | 2.38586s | 3.03289s |
| `Joint.4096.sparse` | 1独立入口 | 2.44994s | 3.3082s |
| `Joint.4096.full` | 1独立入口 | 2.7669s | 3.41289s |
| `Joint.4096.membership` | 1独立入口 | 2.44695s | 3.10219s |
| `Joint.4096.replace` | 1独立入口 | 2.49832s | 3.27303s |

每配置22条外层BEGIN/PASS/END和22条SUMMARY，15个Joint各有authoring、baked/started两个检查点；所有完成标志按原入口逐条核对。7个顺序入口的68项不是68个独立CaseHarness用例；失败时不能推断剩余顺序工作负载已执行，本批均完整到达末尾。44次私有CTest-N/JSON各1，与原197清单命令/参数/属性严格绑定，未跳过缺失依赖、未修改原超时或断言。44次结果与完整日志/JUnit各自保存，不靠截断控制台判断通过。

### 验证内容及明确边界

- Baseline/v2各11种8对象工作负载：读取、World步进、Play稀疏/全量/成员变更、Behaviour全量写入及对象替换；原1次warmup＋2次samples保留。功能诊断使用原 `measured=false`：仍执行原少量计时/分配采样，但不输出正式样本、无性能阈值，不代表0B、E5-D、大世界帧率或历史配对合同通过。无产品/测试源码修改、新构建/restore、原生运行、正式EXE替换、提交推送、模型/密钥访问。
- ReadBaseline/v2各9种8对象工作负载：查询缓存/成员/恢复与编辑只读分页、单对象读取；检查Undo/Redo为0及编辑文档/运行模型互不变更。v2只增加原内存遥测，不据此宣称堆驻留准确。
- MemoryV2的6个有符号值（含long极值、负值、0及正值）验证raw JSON值不丢失、invalid-runtime-reading/valid-estimate分类及last-completed-gc-not-current-heap范围，不是内存预算通过。
- DenseDiagnostics按原计数2组：测试侧反射委托调用真实内部步骤，结果与公开WorldRunner的完整运行时编码逐字节一致；6个组件探针属于第二组，不额外计6个独立通过入口。不修改生产代码或加入生产探针。
- ReadDiagnostics为10种工作负载×0/8对象＝20：拷贝/值改动/成员/重建/恢复及多组件/排除/空池查询，与独立UUID参照一致。私有缓存字段允许不存在，measured=false未输出该观察状态；不据此证明实际缓存驻留字节或整堆内存。
- Joint为3规模×5工作负载＝15独立原入口。第一步后连续4步的全量World/Scene捕获计数保持；none/sparse/full编码增量精确匹配脏行数。成员变更/替换保留原事务检查，不扩大编码计数结论。World、查询、RenderView数据、分页/首尾组件检查、冷codec恢复及作者文档字节相互核对；冷检查允许快照，不宣称整次运行零快照、实际GPU渲染或持续帧率。

### 来源、失败保留与保护审计

复用原 `gameplay-ui-first/build-result.json` SHA `EAF7138A811B562837951FC22F156F778D1FD0FE5FB1ECCA024AF36DF5A0DDE6` 的0警告/0错误双配置图；本批未新构建。捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；每配置103产物/25实际PE/runtime18/41项直接源码项目pin一致，不是全解决方案重构建。

首次合成预检发现PowerShell字符串数组括号问题，两条Joint检查点合成一行，被报告器正确拒绝；当时0引擎测试/0构建/无baseline。旧Report SHA `8B8B0E3BEBB4ADA050BE51336EBF9AF2FE195138945294763820B08B8E746CF9` 及失败记录保留并纳入pin；只修正合成样本两项表达式括号，报告器判定和产品断言不变。修正Report SHA `1BDF1203A1613E2DD587672510EEF74A15E88070487315D021DD09D5B184C010`，22合成正例及110负例通过；不把它们算作引擎用例，旧失败不改判。

每次私有输入18文件/6目录，TEMP0文件/1目录，派生报告1文件/1目录；44次均0链接。最终全历史（含旧失败）、固定25树8索引、正式151文件与journal核验未变，0本批残留测试进程。EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。另一次只读计划字段观察exit1且无输出，原因未确认；后续同文件读取成功，不是测试失败/进程终态证据，未改变权限或重启测试。

证据：`out/verification/m8-7/gameplay-remainder-first`；baseline `915464A2AE2E4CE34371DF68E96425C53694BE3E77FF3AAF4DAD0485B8C9FCCA`；prepare `C990390F5256A9481975C773CC098F12663B1F723DDB7E02BA759748713269F6`；final `FA52ED4755286782CE9706F5C797027327ECCC1FB3B83E42DEE8D51AC6BE0C32`，failure=null/protected=true。全部44原结果、报告和原始日志保留。

### 剩余范围与下一步

累计 **136/197个登记入口/config** 已验证，其中含全部17个补充入口（原180入口中119个＋补充17个）；当前Gameplay登记的32个入口均已覆盖。剩余 **24个非延期入口**（22候选＋2独立CodeGen合同）仍需当前输入核验及执行，另有24个PowerShell 5.1和13个完整apphost入口按用户指示延期，不计通过。

`remaining-scope.json` 按原plans SHA `AD5164DCC91932B54A518D81E6104CEC2EB26384FAD2FAD48C971302101CF772` 只做范围归因，既不重标旧源码测试，也不授予后续执行就绪状态。未验收的24个非延期登记项为：

- `NcmaDependencyTrackingTests`
- `NcmaGuiShaderBuildTests`
- `NcmaClosedShaderBuildTests`
- `NcmaPoseKernelTests`
- `NcmaImportKernelTests`
- `NcmaImportContractC`
- `NcmaPhysicsNativeTests`
- `NcmaCharacterNativeTests`
- `NcmaRendererNativeTests`
- `NcmaGraphicsReloadTests`
- `NcmaPresentationNativeTests`
- `NcmaPlatformPixelWindowTests`
- `NcmaPluginAbiTests`
- `NcmaPluginContractC`
- `NcmaArchitectureTests`
- `NcmaCandidateGraphicsSmoke`
- `NcmaCandidatePresentationSmoke`
- `NcmaEditorServiceTests`
- `NcmaCodeGenTests`
- `NcmaCodeGenTests.BuildContracts`
- `NcmaCodeGenTests.PublishContracts`
- `NcmaAssetImportTests`
- `NcmaAnimationTests`
- `NcmaFbxImportTests`

下一步先核对原生基础/ABI的捕获源码差异、工具链及产物闭包，推进 `NcmaPoseKernelTests`、`NcmaImportKernelTests`、`NcmaImportContractC`、`NcmaPhysicsNativeTests`、`NcmaCharacterNativeTests`、`NcmaPluginAbiTests`、`NcmaPluginContractC`、`NcmaArchitectureTests` 双配置。仍需逐项启动条件审核，不把历史10AC通过记录直接并入当前6817；随后完成其余非延期构建/图形、EditorServices汇总、CodeGen、资产/动画/FBX入口。

延期37项、人工、E5-D、长稳及Figma参考独立UI操作界面仍待各自交付/验收；主编辑器风格不变。M8.7/M8不判整体完成，不进入M9，不部署或Git交付。

## 前一批执行：Gameplay 运动耦合与测试 Harness（2026-11-25）

### 原入口与结果

| 原入口（各30秒） | 内层命名用例 | Debug | Release |
| --- | --- | --- | --- |
| `NcmaGameplayTests.Movement` | 38 | 1/1，0.72106s | 1/1，0.524439s |
| `NcmaGameplayTests.Harness` | 3路由＋内部汇总自检 | 1/1，0.085879s | 1/1，0.0710638s |

原 `NcmaGameplayTests.Movement` 与 `NcmaGameplayTests.Harness`，各原30秒不变；每配置 Movement38＋路由3＝41个命名用例，另有 Harness 内部汇总自检。外层2分组/4条SUMMARY不计作额外独立用例。 双配置均全部通过。每次严格核对有序BEGIN/PASS/END、内层汇总和外层汇总；两组合成正控制及10个汇总器负控制均通过，但不是引擎用例。CTest原197清单逐项绑定命令/属性，私有`ctest -N`与JSON每次均为1，无缺依赖跳过、无超时或断言调整。

### 已验证边界

运动写入权限、stamp/容量/有限值校验、输入信号与World原子提交、提交前/后故障、Reload新身份、失败关闭资源保留及显式Stop重试均由原用例覆盖。数值替身已改变而World未提交时，快照失效并fail-stop，不宣称数值状态已回滚；成功提交后的观察者故障不回滚已提交状态。32轮生命周期检查不是原生泄漏或长稳验收。

Harness内部用StringWriter捕获故意注入的两次失败，断言后续用例与finally仍执行、失败汇总返回非零及空选择拒绝；这些内部负例不是CTest失败，也不另算5个独立通过用例。3个具名路由用例核对source/config/mode不变、7种非法参数和原argv保持；未声称覆盖链接竞态。

Movement仅使用托管`FakeNumerics`。关于authority未序列化的原断言是独立runtime实例可写与文本不含authority，不扩大成完整格式安全证明；owner-thread/reentry用例检查拒绝非法调用后合法步骤仍能推进，不等同原生调用计数证明。无真实Jolt/Box2D、GUI/apphost、外部资产、AI/MCP、网络、0B或目标性能验收。

### 输入与保护

复用 `gameplay-ui-first/build-result.json` SHA `EAF7138A811B562837951FC22F156F778D1FD0FE5FB1ECCA024AF36DF5A0DDE6` 的原0警告/0错误Debug/Release图；本批未新编译或restore。捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。每配置103产物、25实际PE、18运行文件和31项直接源码/项目pin精确一致；不是全解决方案或原生重构建。

四次执行各私有输入18文件/6目录，派生报告1文件/1目录；Movement TEMP为0文件/1目录，Harness为0文件/6目录，精确为原路由夹具的唯一GUID及两个空子目录；0链接，未删除夹具。最终保护审计成功、0残留测试进程。历史失败与既有证据、固定25树/8索引、正式151文件不变，EXE SHA `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`、journal SHA `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

证据目录：`out/verification/m8-7/gameplay-movement-first`。baseline `1EFA14396185E21A4F7CBF4635A96AE30D34093155E1975B8635F2F5020AA31A`；prepare `2BA6F0C4978AB04D683587FDAFB9D841DFBED88C976827D8D66921BD20A538EA`；final `2FBE289DFE0120AEE373FA8E8054E500435707857452F3C0F1C02AF1A5E33709`，`failure=null`/`protected=true`。一次额外只读进度查询在受限会话中Get-CimInstance被拒，未用于测试判断；随后授权只读查询成功，未改权限/策略或终止进程。

### 下一步与未验收项

累计 **114个不同入口/config（含补充）**，不是全部197。下一步原 `NcmaGameplayTests.Baseline`（30秒）：`--group Baseline`走未测量模式/8对象的11种顺序工作负载，先核对闭包与完成标志，再双配置执行；不进入E5-D目标机性能验收。

保留37项延期、人工、E5-D和长稳债务；M8.7/M8未整体验收，不进入M9。Figma参考独立UI操作界面仍待实现与真实桌面验收；主编辑器风格不变。本批无产品/测试源码修改、构建/restore、部署、提交推送、模型调用或密钥读取。

## 前一批执行：Gameplay 成本、增量提交与结构批次（2026-11-25）

### 原入口与计数

| 原入口（各30秒） | 内层口径 | Debug | Release |
| --- | --- | --- | --- |
| `SimulationCosts` | 22顺序检查 | 1/1，0.34378s | 1/1，0.206339s |
| `IncrementalGameplay` | 3命名用例 | 1/1，0.759996s | 1/1，0.739185s |
| `IncrementalCommit` | 12命名用例 | 1/1，0.297902s | 1/1，0.292703s |
| `StructuralBatch` | 26命名用例 | 1/1，0.462832s | 1/1，0.459758s |

四个原 `NcmaGameplayTests.*` 入口分别绑定197原清单和私有CTest-N/JSON各1，原参数/30秒不变。每配置4/4入口、41个命名内层用例（3＋12＋26）及22个成本顺序检查通过；4个外层分组、共7条SUMMARY，**不要合并成63或67个独立用例**。成本入口仅末尾输出22 checks；失败时不推断剩余顺序检查已执行。本次实际到达末尾且外层通过。四组合成正控制和20个拒绝控制只验证汇总器。

复用 `gameplay-ui-first` 同捕获 `22048789/source6817/BBAC` Gameplay.Tests图，原build `EAF7138A811B562837951FC22F156F778D1FD0FE5FB1ECCA024AF36DF5A0DDE6` 双配置0警告/0错误。**本批没有新构建/restore/原生或产品包构建**；每配置103文件、25实际Ncma PE配置、18运行文件闭包再次验证，26个直接源码/工程pin与捕获相同。

### 成本观测：22检查

默认关闭、只能Start前开启；startup不算模拟，单次推进覆盖其固定步和可选OnUpdate，预检拒绝不改计数，owner线程访问约束、零步/暂停/单步/Headless标志正确。Reload/Stop/Restart清除旧会话诊断，复制报告在Dispose后保留；第二步故障只报告已提交1步，Completed=false、不声称进入OnUpdate。

原分配断言保持正常GC：off/on各先执行原128次空推进预热，再各测128次，要求observed==baseline。通过只证明该测试中启用观测未增加测得的owner线程分配，**不是baseline=0、整帧/整引擎0B或目标机性能验收**。原成功日志不打印两个原始分配值，因此不新增或虚构数值报告；派生报告记录原断言通过。无新增NoGCRegion、预热重试或阈值放宽。测量排除输入准备、渲染、startup和observer设置，不覆盖worker线程分配。

### 增量 Gameplay：3用例

64对象夹具中，首次推进后10个无写固定步保持组件/绑定编码、验证快照和实例准备计数不变，检查点字节相同且Tick11。单对象6次稀疏写仅增加6次组件编码，最终X6；迟发回调异常不提交Tick或检查点。私有反射计数属于机制证据，不推断整帧无分配或吞吐。

### 增量提交：12用例

稳定20步复用实例/元数据/命令绑定根，不复制验证快照；值写/改名不重建实例。非规范UTF-16绑定名称保留当次工厂输入、下一边界归一化为替换字符；含负零Export的夹具在checkpoint恢复后检验Export顺序，后续无写步骤保持该基线字节；不是单独的负零位模式恢复证明。启停元数据、同UUID换类型、可信元数据发布和World恢复身份按原边界更新生命周期，旧实例不复活；工厂Export副本不能改已提交元数据。迟发工厂异常不安装元数据/实例/回执/插值，类型化插值覆盖可选Transform、创建/删除、pending解析和UUID工厂顺序。这里是托管RenderView数据，不是GPU图像验收。

### 结构批次：26用例

创建依赖、原pending句柄和提交后回执；非法组件/绑定晚到失败整步回滚，即使被回调捕获仍使事务失败。批内重复改名/组件/绑定、Destroy混用、前向/自身/非Create引用、空值/默认/外来/过期句柄、重复UUID/未知绑定和畸形载荷均拒绝。批间顺序允许原合法覆盖，同attempt pending可引用，旧attempt须解析为Entity；删除/槽位复用、Stop/Restart/World恢复不得复活旧句柄。

保留原安全边界生命周期、输入及回执回滚；单条与批量共用1024命令额度，第1025条拒绝，成功夹具发布1024对象，回执保留有界。组件JSON与Export数组复制隔离；原始/归一化60,000字符载荷累计负例在18轮上界内拒绝、无部分发布，未宣称测定精确字节临界点或极限性能。validator捕获的重入仍使事务失败，owner/只读回调/序号溢出保护通过。

### 证据、状态和后续

八次执行各有私有输入18文件/6目录，TEMP0文件/1目录，派生报告1文件/1目录；0links/0遗留测试辅助进程。无原生插件/资产/窗口/Editor或Player apphost/模型/MCP启动。历史原失败及本批所有输入/日志/JUnit/报告保留；固定25树/8索引、正式151文件（EXEF60240AE）和journal6FD35018未变。

证据 `out/verification/m8-7/gameplay-incremental-first`；baseline `14A23E2F272DDCF0590F231D2A70D674263E3A7BA99C430C6A626391E2CB5E45`、prepare `804669CC5A8BE5AEF0340BA6D49D5F176CC9B9075E2B562B73FDD5CFF7BD8C44`、final `08B51C4DF0F1642E06C3E32B54C3608D10ED735C64BAA4A0D082DE5AA8531B07`，failure=null/protected=true。未改产品或原测试代码，无部署/Git/模型密钥/安全配置操作。

**108＋4＝112个不同入口/config（含补充），不是全部197。** 37项延期、人工/E5-D/长稳保持，M8.7/M8未整体验收；Figma参考独立UI操作界面仍待实现/真实桌面验收，主编辑器风格不变。

下一步原 `NcmaGameplayTests.Movement`（30秒）：完整审核运动权威、耦合提交/故障与资源持有用例及依赖，再运行双配置。初读确认使用FakeNumerics，不能称为Jolt角色验收；该入口尚未执行，不进入M9。

## 前一批执行：Gameplay 调度集成与故障恢复（2026-11-25）

### 原入口、计数和输入

原 `NcmaGameplayTests.Schedule` / `--group Schedule`（6用例）与 `NcmaGameplayTests.Recovery` / `--group Recovery`（2用例），**各自30秒**不变，分别建立私有CTest-N/JSON各1入口并绑定原197清单。Debug两入口 **2/2**（0.487276s / 4.80682s），Release **2/2**（0.308569s / 4.78921s）。每配置完整8个内层用例通过、2个外层分组通过、共4条SUMMARY；不是10个独立用例。每组有序BEGIN/PASS/END逐名核对。两个合成正控制和每组5负控制（共10）只验证汇总器。

复用 `gameplay-ui-first` 的同捕获 `22048789/source6817/BBAC` Gameplay.Tests双配置图，原build `EAF7138A811B562837951FC22F156F778D1FD0FE5FB1ECCA024AF36DF5A0DDE6` 为0警告/0错误；本批**无新构建/restore**。每配置103产物文件、25实际Ncma PE配置、18运行文件完整核对；22直接源码/工程pin与捕获相同。四次原入口各有独立18文件/6目录输入、TEMP0文件/1目录及派生报告1文件/1目录；0links/0遗留测试辅助进程。

### Schedule 的6项

1. 真实Play将调度值提交到运行World，Tick推进、作者文档字节保持、状态committed；Stop后解绑。原用例标题虽含render，实际断言是World值/状态，不据此声称检查了RenderView或GPU结果。配置2 workers但只有1任务，不是并行吞吐验证。
2. Create/Add沿用原结构批次，两个原命令回执都为Tick1，pending创建UUID匹配；Stop清除上次submission。
3. 耦合预检抛错：Play故障、Tick0/Transform旧值/资源旧值1保持，调度aborted，参与者未执行。
4. 已提交回调抛错：Play故障，但Tick1/Transform新值/资源新值7与调度committed保持，不回滚已提交结果；参与者执行一次。
5. Reload先排空并解绑旧回调，保持Paused；随后手动步进不再调用旧任务。
6. 仅配置未Start的Play可以Dispose并释放借用绑定；原夹具没有额外线程计数断言，不扩大为线程泄漏证明。

### Recovery 的2项

1. 真实单worker在ManualResetEventSlim等待，原调度超时500ms，等待兜底上限15s不变。先验证worker已进入、Play故障且Tick0；显式Recover后新session epoch、Paused、Fault清除、任务图撤销，而资源收集仍未完成。恢复后Step可推进，Stop/Reload分别抛ScheduleCleanupPendingException且不改变恢复状态，另一次Step仍可推进并保持作者字节。显式放开gate后Stop成功且退休图数量归零；原finally同样放开gate并Stop，没有强杀线程/进程。
2. 使用耦合参与者时，即使任务在参与者执行前失败，仍维持fail-stop：通知Faulted、Executed0、CanRecover=false，显式Recover拒绝，保持Faulted后Stop。

耦合参与者为托管测试替身，不是实际物理/动画原生插件。恢复分离“会话可继续”与“资源仍保留”；不承诺任意永久卡死的可信回调可被安全终止，也不是脚本私有状态或IO回滚。没有新增NoGCRegion/GC操作、等待延长或原断言修改；本批不提供0B、worker吞吐、长期压力或目标机性能结论。没有运行其他Gameplay组、真实AI、MCP或独立Editor/Player apphost。

### 证据与下一步

证据 `out/verification/m8-7/gameplay-schedule-first`；baseline `46CBEC050D415D6C3C0F7F3772518B03D5A1764CA39C5A0B94ECA0602AD73F2B`、prepare `3E10DE9F9522869842D34CF952FB7AAE895B572E26DA1D5EF0DEBE859A99A0E5`、final `9586A7E67A35D130B41EF3162E3A1C1EF4063B2AED9FEB51352E36AB48EB5763`，failure=null/protected=true。历史原失败及本批输入/日志/JUnit/报告全部保留；固定25树/8索引、正式151文件（EXEF60240AE）和journal6FD35018未变。无产品/原测试代码修改、部署、Git写入、模型/密钥或安全配置操作。

**106＋2＝108个不同入口/config（含补充），不是全部197。** 37项延期、人工/E5-D/长稳保持，M8.7/M8未整体验收。Figma参考独立UI界面仍待实现/真实桌面验收，主编辑器风格不变。

下一步原 `NcmaGameplayTests.SimulationCosts`（30秒）：先审核成本计数、分配测量范围和原有断言，再执行双配置；不等于恢复E5-D目标机正式验收。该入口本批尚未运行，不进入M9。

## 前一批执行：Gameplay Core 生命周期与事务（2026-11-25）

### 原入口和输入复用

原 `NcmaGameplayTests.Core` / `--group Core`，**30 秒**不变。197 原清单绑定私有 CTest-N/JSON 各1入口；Debug **1/1（0.695352s）**、Release **1/1（0.515337s）**。每配置完整53个内层 BEGIN/PASS/END、SUMMARY Gameplay.Core 53/53/0，外层 Gameplay/Core 1/1/0，共2条汇总；不是54个独立用例或53个CTest入口。53名合成正控制和缺例/重复/错误汇总/显式失败/缺外层5负控制仅验证汇总器。

**本批没有新构建或restore。** 复用上一批 `gameplay-ui-first` 同捕获 `22048789/source6817/BBAC` 的 Gameplay.Tests Debug/Release 图，原build `EAF7138A811B562837951FC22F156F778D1FD0FE5FB1ECCA024AF36DF5A0DDE6` 为0警告/0错误。各103产物文件、25实际Ncma PE配置、18运行文件闭包再次核验；16个直接源码/工程pin与捕获相同。没有重建全解决方案、原生插件或产品包。

### 53项实际覆盖与边界

- Reload预检失败保留旧实例和已提交World并暂停；成功替换私有实例、清除输入/命令/系统而不重置World；激活失败进入Faulted，不复活旧实例。
- 原64轮Start/Stop/Dispose产生128个Play/Behaviour弱引用，使用原有至多10轮GC.Collect/WaitForPendingFinalizers/10ms等待检查释放。未新增GC干预，不是长期内存、原生句柄、零分配或性能验收。
- 创建/配置与待提交回执原子发布、存活Entity句柄保持；捕获的无效组件/命令仍使整步失败；重复创建/删除、删除后改名/加组件、移除后写入和Add已有组件拒绝。
- Spawn后同批Delete不发布对象/绑定/生命周期；挂载/启停/移除在安全边界生效；删除对象通过tombstone清理，存活对象继续执行。工厂准备失败保持检查点与信号消费状态。命令1024条通过、1025条拒绝；旧回执按原容量淘汰。不是1MiB载荷极限或全部StructuralBatch入口验收。
- 合成InputFrame保留无固定步期间的按下/抬起/位移，补偿步仅首步消费；session/sequence/数组/NaN/累计指针上限拒绝，焦点/暂停/单步/恢复重同步；失败固定步不消费输入。不是真实键鼠/IME/GUI端到端测试。
- RenderView位置/缩放/四元数插值不修改权威World，返回副本隔离；非空间对象不强加Transform。这里只测试托管视图，不运行GPU或实际渲染。
- 信号消费失败回滚，重启使用新epoch；空场景、禁用绑定、UUID稳定顺序、初始化无Tick提交及失败清理、Behaviours后Systems稳定顺序通过。
- 逻辑30/60/144帧切分都推进60个固定步/一秒模拟，零步帧只OnUpdate；固定写读旧已提交值，OnUpdate写入拒绝。交互模式至多8补偿步并记录丢时，Strict模式超预算在变更前拒绝。
- 暂停清债、单步不OnUpdate；失败第三步保留前两步提交；线程/重入/生命周期控制、至多一次Stop清理、作者文档/历史与运行World隔离、非法状态/时间/计数溢出/512字符故障摘要通过。
- “Pure managed gameplay dependency”是对PlaySession程序集直接引用与DllImport反射的原断言，不是任意传递依赖或任意扩展的安全沙箱证明。没有运行Schedule/Recovery/Movement/benchmark/E5入口。

### 证据与状态

私有输入18文件/6目录，TEMP0文件/1目录，派生报告1文件/1目录，0links/0遗留辅助进程。完整输入、原日志/JUnit/报告及历史失败保留；全历史、固定25树/8索引、正式151文件（EXE F60240AE）和journal6FD35018未变。

证据 `out/verification/m8-7/gameplay-core-first`；baseline `C8B4ED481EF28450A8A6BDC5BE381C6BE9E2C5EDE81BE214243B7605662E1CB7`、prepare `FAD7597ED79F29330849E7428441D233B159BEB1251D6290629B485D554DC2FE`、final `1D1404CA91942328147D180D5D0EBE339807E5729DF36302EDC0CC72C38F04B6`，failure=null/protected=true。未改变产品源码、原测试断言或安全配置，没有模型/密钥访问、部署或Git写入。

**105＋1＝106个不同入口/config（含补充），不是全部197。** 37项延期、人工/E5-D/长稳保持，M8.7/M8未整体验收。Figma参考的独立UI操作界面仍待实现和真实桌面验收，主编辑器风格不变。

下一步原 `NcmaGameplayTests.Schedule`（`--group Schedule`，30秒）：先审核完整任务图集成、声明依赖、提交/故障/生命周期用例与依赖，再执行双配置；本批尚未运行，不进入M9。

## 前一批执行：Gameplay UI 固定步输入（2026-11-24）

### 原入口与构建

原 `NcmaGameplayTests.Ui` / `--group Ui`，原 **30 秒**不变。197 原清单与私有 CTest-N/JSON 各 1 绑定；Debug **1/1（0.480129s）**、Release **1/1（0.264382s）**。每配置 18 个内层有序 BEGIN/PASS/END、SUMMARY Gameplay UI 18/18/0，外层 Ui 分组 1/1/0；**不是 19 个独立用例或 18 个 CTest 入口**。18 名合成正控制、缺例/重复/错误汇总/显式 FAIL/缺外层 5 个负控制只验证汇总器。

从 `22048789/source6817/BBAC` 捕获副本直接构建 Gameplay.Tests 图，显式离线 restore 后 `--no-restore --no-incremental`；Debug/Release 均 0 警告/0 错误，22.2508118/21.7241855s。每配置 103 产物文件/25 实际 Ncma PE 配置检查/18 文件运行闭包，13 个直接源码/工程 pin 与捕获相同。未构建全解决方案、原生或正式产品；没有选择其他 Gameplay 分组、benchmark、E5 性能入口。

### 实际覆盖

- C# 启动前精确 Action 名称/类型注册、重复/非法输入/128 上限、启动和 Stop 后不再注册；本组不等于批量 RegisterUiActions API 全覆盖。
- 无 UI 时默认空观察；提交复制调用者数组，不直接改 World；仅 FixedUpdate 暴露输入，行为通过原命令批次提交。保留快照不会随下一步或 Stop 变化。
- 零 delta 的帧不消费输入，3 个补偿固定步只在第一个收到动作；后续 sequence 必须单调，不能跨 tick 重放。这里的帧/固定步是逻辑推进，不是实际渲染/FPS。
- 畸形整批原子拒绝，不推进队列或 sequence；七维 stamp（session/world/revision/tick/instance/generation/admission）及跨会话错配拒绝。它是进程内生命周期保护，不是可信 C# 的安全沙箱。
- 跨批合计 128 动作（64＋64）、第 129 条拒绝；文本每条 16,384、合计 65,536 **UTF-16 code units，不是字节/Unicode code point 数量**。孤立代理项、NUL、超长文本拒绝，中文/emoji/组合字符往返；ValueChanged 仅接受有限 [0,1] 值和精确类型。
- 显式取消旋转 admission；无效绑定不破坏当前状态，新 generation 清除旧待消费动作。暂停/单步/恢复、成功/失败 reload、World 或绑定元数据 revision 变化都不复活旧输入。
- 回调内重入 API 调用被拒绝；捕获拒绝后原合法 step 仍可完成。owner 线程和 Dispose 保护适用于不可变输入访问。
- Gameplay 故障中止原场景命令，Tick/检查点字节不提交，旧 UI 绑定撤销；显式 Stop/新 Play 后仍拒绝旧输入。无 OnUpdate 的 headless FixedSteps 使用同样消费规则。

### 分配与证据边界

原用例在正常 GC 下执行 **64 次空 UiInput 读取**，检查同一空对象并严格断言当前线程分配增量为 0。通过只适用于这个窄区间；未新增 NoGCRegion、预热重试或阈值放宽。该测试没有独立原始分配样本 JSON，派生报告只记原断言通过，**不称整帧、完整进程或非空 SubmitUiActions 为 0B**。非空提交会复制动作数组；没有本批吞吐、长稳或目标机性能结论。

纯托管合成语义动作：不暂存原生插件/资产/字体、不启动窗口、Editor/Player apphost、模型或 MCP 子进程；不是物理输入、IME、可视 HUD 或 GUI→Gameplay 端到端验收。私有输入 18 文件/6 目录，TEMP 0/1，派生报告 1/1，0 links，输入及全部证据保留。

证据：`out/verification/m8-7/gameplay-ui-first`；baseline `E05D75B5F41C9CFD8EF55E89AD07209E2D9F6732445D47277853BBE5264CDB35`、build `EAF7138A811B562837951FC22F156F778D1FD0FE5FB1ECCA024AF36DF5A0DDE6`、final `844EA89905283FB0C6232D2E9BED13789C357852CEFDA8E7853751E9AD5A43AD`，failure=null/protected=true。全历史（包括原失败及未发布暂存证据）、固定 25 树/8 索引、正式 151 文件/journal 不变，0 遗留测试辅助进程。本批无产品/测试断言改动、密钥访问、部署或 Git 写入。

**104＋1＝105 个不同入口/config（含补充），不是全部 197。** Figma 参考的独立 UI 操作界面仍待实现/真实桌面验收；延期 37 项、人工/E5-D/长稳不变，M8.7/M8 未整体验收。

下一步原 `NcmaGameplayTests.Core`（`--group Core`，30 秒）：先完整审核行为生命周期、原命令提交/结构变化、固定步和故障隔离用例与依赖，再运行双配置；尚未执行该入口，不进入 M9。

## 前一批执行：UI 包准备与显式恢复（2026-11-24）

### 原入口和复用输入

原 `NcmaEditorServiceTests.UiPackagePreparation` / `--ui-package-preparation-tests`，保留 **60 秒**；197 原清单与私有 CTest-N/JSON 各 1 绑定，不跳过依赖。Debug **1/1（1.456s）**、Release **1/1（1.32388s）**，每配置完整 11 个 BEGIN/PASS/END＋SUMMARY 11/11/0。汇总器 11 名合成正控制、缺例/重复/错误汇总/显式失败 4 负控制，不计原功能用例。

本批 **没有新编译或 restore**。复用 `ui-selection-second` 的同捕获 `22048789/source6817/BBAC` Services.Tests 双配置依赖图，原构建回执 `CE4856D8C535F77F69E3C1F8B28CAFDB34DB8C08CE9B781E408ED4738239BBB7` 为 0 警告/0 错误。每配置完整 651 文件/271 实际 Ncma PE 配置检查、81 文件运行闭包重新核验；16 个直接源码/工程 pin 与捕获相同。私有输入 88 文件/7 目录，包含原历史 10AC/A1E8 的 7 个原生插件参数闭包；没有重建原生或正式产品。AI/扩展关闭，不改正式安装的产品配置。

### 11 用例实际覆盖

1. 审批精确匹配项目、根目录、指纹和用户确认；成功准备后文件不可写/移动、重复批准拒绝，场景原字节与历史计数不变。原首例检查进程未加载 NcmaRenderer/NcmaText。
2. 资源 revision、过期、作者磁盘内容冲突与撤权使审阅失效。
3. 第 1/2 代不可变包并存，重复 generation 的不同内容拒绝，撤权不删除既有包。
4. 畸形包、未授权、取消与非 owner 线程请求拒绝，拒绝后不产生包。
5. 写入后故障保留精确 `.prepared`，普通重做、撤权或错误暂存路径拒绝；显式授权恢复后才发布。
6. 重命名后故障保留已验证的包，显式重试复用该包，不再生成第二份。
7. 校验回调不能重入，并在最终授权撤销后拒绝发布。
8. 一个项目允许 32 个 generation，第 33 个拒绝，原 32 个文件保留。
9. 本地恢复必须重新审阅并精确确认；过期或未确认恢复拒绝，不新增历史。
10. 写入边界审批过期不能发布，留下暂存证据；字体/图像导出返回副本。
11. 含交互的 UI 必须匹配可信 Action 名称及类型；错误 ValueChanged 拒绝，正确 Activate 才准备成功。

过期由原 TimeProvider 手动推进 **61,000ms**，原审批期限仍为 60 秒，不是实际等待 61 秒或时钟精度验收。故障均由原夹具注入，不重试历史失败对象、不自动扫描恢复、不更改存储或安全策略。本批不验证 64MiB 单包/256MiB 保留总量的极限负载，也不是完整内存/0B 或目标机性能验收。

### 落盘复核与范围

每配置 11 个独立项目，共 **39 个已发布 NCU1 包＋1 个未发布暂存包＋11 个作者 UI＋11 个空 project.lock＝62 文件/68 目录**。全部 40 份 payload 的项目/文档/代际/文件名 SHA256、实际头部和作者字节一致；39 个正式包分布为 1/1/1/1/1/2/32，32 代连续。暂存文件哈希有效但对应正式路径不存在，**保留是原负例的预期结果，不是遗漏清理或批准发布**。唯一交互包含 Root＋Button，其余最小 Root HUD；没有字体/图像资源负载。原 UI 编辑事务的临时文件清理完成，未残留其他文件。

新运行输入与可变输出隔离；TEMP 0 文件/1 目录、派生报告 1/1、0 links，日志和夹具全部保留。报告 JSON 是本批派生报告，不冒充原 harness 输出。

证据：`out/verification/m8-7/ui-package-preparation-first`；baseline `DBFF397DC6C6E6B4B68F5ABE8BB9DABD63661CEDA78FF2C455ABF9CB03579C75`，final `A361B76ACDED32A121C35B2853D04B01AA37670FE2AF7451535117E50E2A0AFD`，failure=null/protected=true。全部历史（含上批预检失败）、固定 25 树/8 索引、正式 151 文件和 journal 不变，0 遗留辅助进程。

**103＋1＝104 个不同入口/config（含补充），不是全部 197。** 本批无产品/测试断言修改、真实模型/密钥访问、部署或 Git 写入；不代表真实窗口/GPU/独立 EXE、人工或 Figma 独立 UI 界面验收。UI 设计仍待实现，主编辑器风格不变。延期 37 项、人工/E5-D/长稳保留，M8.7/M8 未整体验收。

下一步：原 `NcmaGameplayTests.Ui`（`--group Ui`，30 秒），先审核 18 个用例、C# 行为/固定步输入及私有依赖，再运行双配置；尚未构建或运行该入口。本次不启动 M9。

## 前一批执行：UI 场景选择与 HUD 发布（2026-11-24）

### 原入口与构建

原 `NcmaEditorServiceTests.UiSelection`，保留 `--ui-selection-tests` 与 **60 秒**超时。197 原入口清单绑定私有 CTest-N/JSON 各 1；Debug **1/1（1.01381s）**、Release **1/1（0.808714s）**，每配置 6 个有序 BEGIN/PASS/END 和 SUMMARY 6/6/0。六名合成正控制及缺例、重复、错误汇总、显式失败四个负控制仅验证报告脚本。

从 `22048789/source6817/BBAC` 捕获副本构建 Services.Tests 完整依赖图；显式离线 restore 后 `--no-restore --no-incremental`，两配置均 0 警告/0 错误。耗时 89.4550044/88.049471s，每配置 651 个产物、271 个实际 Ncma PE 配置检查、运行闭包 81 文件，16 个直接源码/工程 pin 与捕获相同。默认 AI/扩展关闭；不是全解决方案、原生或正式包重建。7 个原生插件沿用受保护的历史 10AC/A1E8 输入，保留原插件参数，不伪造缺失依赖；这些用例不显式启动原生窗口或 GPU。

### 本批实际覆盖

1. 场景 New 后旧审阅与准备授权失效；重新打开 UI、批准新 generation 后可以发布，Undo 回到无选择。
2. 实际 `EditorPresenter` 的合成 GuiEvent 验证：准备包不改场景/历史；精确指纹批准后仅提交一次；错误指纹、切换选择后的旧 click、冻结和撤权后的旧 click 不提交。发布、Off、Undo/Redo 沿用原历史。
3. 默认项目 UI、显式 Off、显式包引用和严格“全场景最多一个选择组件”；无效 Off/越界路径拒绝，序列化往返保留引用。
4. 默认权限调用拒绝；本地批准生成一个原历史条目；两个不可变 generation 切换、Undo/Redo、Off 后撤销以及场景保存/重载保留正确包。Undo 不删除已准备文件。
5. 未确认、伪造目标、错误对象范围、多余 JSON 字段拒绝；准备授权撤销后 Undo 也拒绝，场景原字节不变。
6. 未准备包、过期场景审阅、另一对象上的第二选择、非 owner 线程请求拒绝。

五个独立项目保留 **7 个不可变 NCU1 包、5 个作者 UI 文件、5 个空 project.lock、1 个 saved.ncmascene**。每个包名的 project/document/generation/hash 与实际头部、SHA256、源 UI 字节逐一核对；均为单 Root Frame、零外部资源的最小 HUD，**不是复杂 UI/字体/图像负载**。保存场景的第二代引用与原包字节对应。输出共 18 文件/32 目录；TEMP 0 文件/1 目录，报告 1/1，0 links。新输出全部保留，与只读运行输入分开。

### 证据与边界

首轮仅因辅助脚本入口匹配漏掉逗号后空格，在编译前停止：`ui-selection-first/build-result.json`（8B1F0E4C）保持失败，0 构建/0 测试。第二轮只修正辅助核对脚本，在全新目录重跑；首轮 13 文件/3 目录原样受保护。未修改产品、原测试或断言。

证据：`out/verification/m8-7/ui-selection-second`。基线 `5FD5CF99C765FEFF4328B88C0027948CA0A1617FFE27D265D8524E684922C48F`；构建 `CE4856D8C535F77F69E3C1F8B28CAFDB34DB8C08CE9B781E408ED4738239BBB7`；最终 `EBFBA752CF859269B3DB511BD68F113DD13281AE814C5290AE1E3D8D68D314A8`，failure=null、protectedArtifactsUnchanged=true。Figma 设计文档增量通过 `ui-design-policy-first/documentation-change.json`（42B6A810）显式衔接，旧 Transport 回执未重写。全历史（含失败）、固定 25 树/8 索引、正式 151 文件及 journal 不变，无遗留测试辅助进程。

**102＋1＝103 个不同入口/config（含补充入口），不是全部 197。** 不代表 GPU/独立 EXE、性能/0B、人工审批或新 Figma 独立 UI 操作界面验收；本批没有产品或测试代码改动、真实模型调用、密钥访问、部署或 Git 写入。UI 设计要求仍待实现和真实桌面验收；主编辑器风格及原权限边界保持。

下一步原 `NcmaEditorServiceTests.UiPackagePreparation`（60 秒、11 用例），单独验证精确审批、不可变代际、取消/过期/撤权、失败保留与显式恢复、容量限制及可信 Action 类型；尚未运行该入口。延期 37 项、人工/E5-D/长稳不变，M8.7/M8 未整体验收，不进入 M9。

## 前一批执行：私有管道与真实 MCP stdio（2026-11-24）

### 原入口与构建

原 `NcmaEditorTransportTests` 无附加 selector、30 秒超时不变；从 197 原清单绑定私有 CTest-N/JSON 各 1，不跳过依赖，不选择 `--live` 或 `--*-measure`。Debug **1/1，15.4851 秒**，Release **1/1，15.2894 秒**；各 8/8 有序 BEGIN/PASS/END 和一条完整 SUMMARY。八组为 schema 负例、owner-thread/真实 stdio workflow、并发、生命周期、ECS 读取、pipe probe、history probe、MCP probe。安全检查的额外 PASS 行不是第九组。汇总器 8 名合成正控制与缺例/重复/错误汇总/显式 FAIL 四个负控制不计为功能测试。

同 `22048789/source6817/BBAC` 捕获副本直接构建 Transport.Tests 及 MCP 依赖；27 个直接源码/工程/契约 pin 匹配捕获。显式离线 restore 后 `--no-restore --no-incremental`，Debug/Release 均 0 警告、0 错误，耗时 20.9045628/20.251232 秒。每配置 98 个产物文件、22 个实际 Ncma PE 配置检查、测试运行闭包 20 文件和独立 MCP 运行闭包 7 文件。不是全解决方案或原生/正式产品构建。

### 验证范围

- 实际 Windows 管道：protected DACL 仅实际 User SID，owner 匹配 token owner/CurrentUserOnly。没有改环境 ACL/MIC 或放宽权限；本项不是异用户/远程攻击进程实测。
- 必须可信 TEST 配对才给临时会话凭据；默认读权限，精确提案批准写入，删除还需精确 UUID。UI 与远端共用原 EditSession/history；缓存重放不重复提交，撤权后重放/Undo 也拒绝；目录重载/Play 冻结撤权。审批仅在私有合成夹具，不启用真实编辑器或远程审批。
- 四客户端同 revision 写入仅一方成功；跨连接 request 所有权拒绝、用户编辑优先；64 队列饱和只拒绝额外一条、原每连接 16/每 Pump 4 保持。实际 5 秒 request_expired、取消/断连不提交、文档 generation 隔离；未提高 deadline 或 CTest timeout。
- 8 次预热后 32 次 connect/pair/disconnect/dispose：32 weak references 释放，句柄保留不超过原 warm baseline＋16。此夹具原有 GC.Collect 保留，**不是零分配或长稳证明**；未新增 NoGCRegion。
- ECS 131 对象的创建顺序、页边界、原独立 snapshot oracle、Undo/Redo/revision/撤权与冷/热读取不全量 capture 共 871 checks；MCP 包含实际 stdio 有界页面/输出 schema、unknown 参数/方法和并发取消。
- 每配置启动两个实际 `dotnet Ncma.Editor.Mcp.dll --descriptor <private>` 子进程，分别使用独立 helper 目录和测试运行目录中的同源 helper；原断言验证正常退出/空 stderr。cost probe 另记录 PID/创建时间/exit0，前一 workflow 仅断言退出、没有记录其 PID。原夹具既有 finally 对精确 owned 子进程的故障清理不改动；外层不增加强制结束或重试。

### 探针、文件及保护

原小型 probe 仅 8 对象、1 warmup＋2 samples：pipe 4 workloads；history 3；MCP 7。保留实际生产 audit IO，独立检查持久化 audit 顺序/身份/哈希：pipe 每项 4、history 17、MCP 31，共 64 条 probe 请求。三份原始 JSON 的 measured/targetBudgetAccepted/fullPerformanceAccepted/deployed 均 false，formalClosureVerified（存在处）false；分配仅父 owner thread，不含异步 worker/MCP 子进程，不能相加成模拟 CPU 或认作 0B/E5-D。原通用诊断还有单连接 read/write 各 32 样本、idle 32、四客户端 64 reads，原始数值全保留，不设新性能阈值。单连接 read/write owner+harness 分配中位数 Debug 33632/83232B、Release 33680/83280B，**不是 0B**；生命周期最终句柄两配置均回到 264，峰值分别 293/298。

私有测试 runtime、MCP helper 与两份契约分别受检；cwd 为独立项目根，TEMP 独立；未放 Build 标记或执行整条 Build。动态 session/probe 输出与程序集输入分离：顶层 sessions 3 个 audit，probe 3 JSON＋6 audit＝9 文件/10 目录；TEMP 0 文件/1 目录。所有 49 个私有 endpoint 的 owned descriptor 正常移除，无残留 descriptor、链接或测试子进程；audit/失败历史/所有新输出保留。

完整历史（含此前 reporter 失败）、固定 25 树/8 索引、正式 151 文件及 journal 前后相同。证据 `out/verification/m8-7/editor-transport-first`：baseline **2601B543C46971BC15647DEA4F24269A4CA1FCC10D2E87754EAC0CDDB0373988**、build **8016F2822D9481CF27A8FB512959EC47C1704F09F9E53C97F2C268FD691812AB**、final **16A4726DC1772E7C9ABC6F5D74F61DDCD241CAA94A78652074416F0A494D9219**，failure=null/protected=true。正式 EXE F60240AE…、journal 6FD35018… 不变；无部署、Git、模型调用、密钥/用户配置访问。

101＋1＝**102 个不同入口/config（含补充入口）**，非全 197。下一步原 `NcmaEditorServiceTests.UiSelection` 60 秒，先完成 6 用例、私有资产包与原历史/审批依赖审核，再构建运行；尚未执行。37 项延期、人工/E5-D/长稳保持，M8.7/M8 未整体验收，不进入 M9。

## 前一批：完整编辑器核心命令、事务和查询（2026-11-24）

### 构建与完整原入口

同22048789/source6817/BBAC固定捕获副本，直接构建 `Ncma.Editor.Core.Tests` 及依赖。显式离线restore后 `--no-restore --no-incremental`，Debug/Release均0警告、0错误，构建15.1590946/14.3321994秒（编译11.34/11.07秒）。每配置68产物文件、11个实际Ncma PE配置项、11个运行文件；16个直接源码/工程/注册输入匹配捕获。不是全解决方案、原生或正式产品重建。

原 `NcmaEditorCoreTests` 的无附加参数与30秒保留，私有CTest-N/JSON各1绑定197原清单，仅DLL/cwd/TEMP重绑，缺依赖不跳过。Debug **1/1，1.47766秒**；Release **1/1，1.29395秒**，每配置 **55/55独立case**。完整LastTest核对55个有序PASS及两条汇总：主组48＝Program36＋OriginalCommandBatch8＋ComponentMetadataConsumer4，后续E4-D capability reads7。没有BEGIN/END协议，不能只取主组48/48。

汇总器先核对55名合成正控制，缺case、重复case、错误汇总及显式FAIL四种控制均拒绝；这些不是新增功能case。case-report明确为日志派生证据，不冒充原results.json。

### 功能与明确边界

- 权限按capability、对象/创建/组件/绑定范围及精确删除UUID检查；多目标越界与选择越界不发布部分前缀。可信validator回调之后再次校验撤销；缓存成功、no-change和Undo重放都不能绕过当前授权。JSON网关不能自授写/文件权限，也不开放Python eval、文档替换或批量执行远程入口。这里是服务层受控权限夹具，不是真实AI或人工审批UI验收。
- 原事务/原批量统一完整候选验证、一步revision与单个Undo。拒绝规范化漂移、错误后缀、未知命令、隐藏删除及过大输入；多删除历史保存全部危险UUID，连“创建后删除、最终内容不变”的批次也保留其授权要求。原128操作/64KiB约束及无远程batch入口保留。
- Undo/Redo保留组件、绑定、全部Export、选择、文件关联和保存指纹；64条历史淘汰、128请求缓存淘汰、外部编辑失效、分支清空Redo、no-change保持历史等通过。10次预览只在最终提交时形成一条历史，取消、并发写排除、撤权/冲突、owner线程及编码重入均按原规则拒绝。
- New/Open与Undo/Redo恢复正确文档/选择/FilePath/Dirty；坏格式、旧扩展名、锁定文件、Play冻结时保留完整状态。锁用 `FileShare.None`，保存可能在读取现有目标时已拒绝，**不宣称本项证明File.Replace阶段失败**；旧历史场景错误不重试、不改判。
- Transform已声明元数据13字段按5项分页与原注册表逐项对齐，每行7键；不含默认值/场景值，usage不构成权限。默认组件只能经原授权事务安装，再做序列化往返与Undo/Redo；缺声明明确不可用，不猜字段或默认值。本项不是全CodeGen字段差分入口的替代，也没有执行绑定脚本。
- 查询140对象的冷/热页与完整snapshot oracle一致，未增加完整capture计数；缺对象错误优先级、session/revision、冻结可读但写拒绝、无效schema及不完整composition保持可检查。过大摘要拒绝；五个约60KiB组件的detail响应在256KiB内缩页，并用精确nextOffset完整读取余项，不能静默丢字段。
- 正常GC，没有新增NoGCRegion；本入口未测分配/0B、帧率或目标机性能，未启动GUI、GPU、模型服务或独立产品apphost。

### 输出、保护与下一步

11个测试运行文件（含未执行的测试apphost）和惰性Build.bat标记分别受检，标记仅用于原TestFolder定位、从未执行；可变 `out/tests/editor-core` 与程序集输入分离。四个独立GUID叶目录（含根5目录）共6文件：a/b保持文档A/B；失败组saved仍为对象A且corrupt仍为精确 `{bad}`；Dirty组保存对象B69；empty为Untitled空场景。原old.ncscene未生成，无.tmp或额外文件。TEMP0文件/1目录，派生结果1文件/1目录，0links；全部新夹具保留。随机UUID只要求各自原断言与往返一致，不要求跨配置文件哈希相同。

完整历史含前批汇总失败、固定25树8索引、正式151文件及journal前后相同，相关辅助0。证据 `out/verification/m8-7/editor-core-first`；baseline **634D182666B1AA53025FCFDB54CE1898C3B7B7E718E44AA3BD7DA79EAC1DDA50**、build **1F91ED84EF9A2CE1EFA55E1FE292F34A32C324D589A1FFB10120B480692C0B50**、final **8567A301007813D595AF69560B4663257234E630AFEAD66E62D0660F89B6A0E2**，failure=null/protected=true。正式EXE **F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182**、journal **6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399** 未变。

100＋一个新名称＝**101个不同入口/config（含补充入口）**，非全部197通过。下一步原 `NcmaEditorTransportTests` 30秒，审核全部私有NamedPipe/MCP真实stdio子进程、审批与配对、helper闭包及合同输入；尚未构建执行，不运行live或正式性能selector。37项延期、人工/E5-D/长稳不变，M8.7/M8未整体验收，不进入M9。本轮无产品/原测试改动、提交推送、部署、模型/凭据访问或安全配置修改。

## 前一批：完整场景文档、Prefab 与编辑／运行隔离（2026-11-23）

### 构建与原入口

同22048789/source6817/BBAC固定捕获副本，直接构建 `Ncma.Scene.Tests` 及依赖。显式离线restore后 `--no-restore --no-incremental`，Debug/Release均0警告、0错误，构建12.865445/12.1288481秒（编译9.03/8.87秒）。每配置59产物文件、7个实际Ncma PE配置项、9运行文件，16个直接源码/工程/harness输入匹配捕获；不是全解决方案、原生或正式产品重建。

原 `NcmaSceneDocumentTests` 的30秒及无附加参数保持。私有CTest-N/JSON各1绑定197原清单，仅重绑DLL和独立cwd/TEMP，缺依赖不跳过。Debug **1/1，3.96033秒**；Release **1/1，3.81141秒**。每配置 **94/94独立case**，完整LastTest有序PASS与3条汇总核对：主组70、Runtime metadata11、E6 authoring scene reads13。主组包括Program25、Prefab12、Bake10、运行状态8、运行检查8、作者存储7；Prefab中的方法组夹具隔离用例不能漏计。原入口逐case累积失败后汇总，没有BEGIN/END协议。

汇总器先以94个合成名称作正控制，缺case、重复case、错误汇总和显式FAIL四种控制均拒绝；这是报告逻辑自检，不增加原功能测试数量。派生case-report明确标识来源，不冒充原results.json。

### 功能与边界

- 场景JSON v1及完整组件/脚本绑定/Export往返，稳定字节与拷贝所有权；重复/未知/畸形字段、旧SceneSnapshot、旧.ncscene与旧语言/层级字段拒绝，不提供兼容转换。组件/schema/规范化/总字节边界失败不改变原文档、revision或session。
- 原子保存：真实新文件/已有文件保存加载；锁定目标时失败且原字节不变、无残留临时文件；已存在的坏格式不覆盖。测试只触及本轮新建随机场景，未重试或修改历史失败场景，不将本次通过当作历史80070497根因已解决。
- Prefab12用例：只读提取、显式对象/资产引用与完整清单、UUID命名空间、可信绑定策略、作用域/版本/线程/回调拒绝、平面展开及矩阵顺序、16对象/操作/放置预算、所有权与磁盘字节往返。真实Hero.ncprefab为测试夹具IO，不是新增公共保存入口、实际资产解析或脚本执行。
- 作者模型仅UUID与冻结序列化值，不暴露World/Entity。可变getter不会回写历史；候选/reentry/owner/read-only/revision防护、绑定删除与UUID重用保持原子性。Bake字节确定且不含作者session，副本/独立运行World隔离；失败组合不替换旧image，纯逻辑对象不强制注入Transform。
- 运行模型使用真实ECS prepared publication：绑定数组/负零/规范化、精确候选身份、拒绝后事务失效、检查点session/revision与旧句柄失效、结构元数据和代际同步。完整运行codec oracle核对元数据增量字节，包括**4MiB恰好接受、再加1字节拒绝**，不是旧作者模型的兼容门面。
- runtime inspection按128项/256KiB有界分页，拒绝整个超额响应而非截断，单页重试仍完整；全部stamp维度、异World、活动候选/外线程、编码回调重入拒绝。作者读取4096对象边界、顺序/UUID复用、完整codec一致性、页外无效数据拒绝及无额外全量capture计数通过。
- 正常GC；本入口不测分配量/0B/FPS或目标机性能。绑定仅元数据，不声称C#行为回调执行、AI推理、真实GPU、人工操作或独立产品apphost验收。

### 隔离输出、证据和下一步

每配置9个托管运行文件单独受检，另有只用于根定位的惰性 `Build.bat` 标记，**从未执行**；并非整条Build脚本的无部署捷径。可变 `out/tests` 与程序集输入分离，原测试仍定位到私有夹具根。

场景输出6文件、7个独立随机叶目录（含根共8目录）：成功更新Scene的health为7；锁定目标、Wrong.txt和大写扩展名场景health保持100；Invalid保留missing.component；Unsupported最后为空，原拒绝样本状态保留；Removed.ncscene不存在，无.tmp。独立TEMP含两个空assets叶目录和一个prefab叶目录（加根4目录），唯一Hero.ncprefab含3对象/1显式对象引用/1资产依赖；派生结果1文件1目录，0links，所有新输出留存。

完整历史（包括Headless/Presentation首轮汇总失败）、固定25树8索引、正式151文件/journal前后相同，相关辅助进程0。证据 `out/verification/m8-7/scene-document-first`；baseline **1B3B99E109DF8AD14E738756A0612D6FA45C836CAB6D6DD6E6B50FB24BB72D55**、build **6995DA8BC2B21026007A5650C4EADB3E3889B74561B908F543BA4D7FB6E5FA28**、final **8869B52EBBCE410E140B238A04666FB2346B4357ABF46E4050D7EA319CBEF4B3**，failure=null/protected=true。正式EXE **F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182**、journal **6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399** 未变。

99＋一个新名称＝**100个不同入口/config（含补充入口）**，非全部197通过。下一步原 `NcmaEditorCoreTests` 30秒，审核完整命令/权限/事务与UndoRedo、元数据消费、读取查询及隔离文件夹具，尚未构建执行。延期37、人工/E5-D/长稳保持；M8.7/M8未整体验收，不进入M9。本轮无产品/原测试改动、提交推送、部署、模型/凭据访问或安全配置修改。

## 前一批：完整 Runtime／ECS／调度原入口（2026-11-23）

### 构建、首轮失败与修正

同22048789/source6817/BBAC捕获副本，直接构建 `Ncma.Runtime.Tests` 及依赖。显式离线restore后 `--no-restore --no-incremental`，Debug/Release均0警告、0错误，11.0718104/10.3881448秒（编译7.31/7.14秒）。每配置52产物文件、4个实际Ncma PE配置项、7运行文件，30个源码/工程/注册输入pin匹配捕获；不是全解决方案、原生或正式产品重建。

首轮Debug原入口208/208通过、7.15536秒，但派生汇总器使用 `$copies.count`，读到了数组Count而非每条记录的count；终态明确失败，Release未执行。旧final **2C927781BA2A63B731A7F0CB055DFD20B6E8B3F3D2E130A0F97D0631656501C8**、全部2,615文件/863目录保持。新 `managed-headless-second` 仅修正汇总器为逐行字段读取；先只读复核原日志，缺case、错误copy数量、缺Find记录、错误汇总四个控制均拒绝，再以逐字节匹配的原构建图在全新目录重跑。没有改原断言、产品源码、GC口径或测试超时，旧失败不改判。

### 原入口完整结果

原 `NcmaManagedHeadlessTests` 参数为空、TIMEOUT30秒。私有CTest-N/JSON各1绑定197原清单，仅重绑托管DLL和独立cwd/TEMP，不增加可选benchmark selector。Debug **1/1，7.17016秒**；Release **1/1，6.50353秒**。每配置 **208/208独立case**；原入口不发BEGIN/END，证据是完整LastTest的208个有序PASS及以下10条汇总，不能只读首条90/90。

| 原组 | 每配置通过 |
| --- | ---: |
| 主Headless：Runtime、生成元数据、Composition、调度各组 | 90/90 |
| E1-A typed storage | 14/14 |
| E1-B identity | 15/15 |
| E2-A queries | 20/20 |
| Structural candidate | 8/8 |
| Paged storage | 10/10 |
| Incremental validation | 28/28 |
| Component schema plan | 6/6 |
| E4-B lookup | 8/8 |
| E5-C copied entity reads | 9/9 |

### 验证范围与分配边界

- 平面Entity身份/代际/失效与跨World句柄、可选Transform、owner线程/只读边界、typed pool、查询缓存/顺序、分页COW、结构候选原子提交、增量JSON/schema与复制隔离均通过。Runtime直接程序集引用和DllImport检查通过，不扩大为整个CLR/操作系统没有原生依赖。
- 128任务/16阶段仅15锚点254边；跨阶段组件读取明确拒绝，跨阶段值须Resource＋ReadOutput。权限预展开、共享完成视图截止序列、同帧新建对象写入的明确拒绝、worker-safe声明及失败不消费共享预算均保留原校验。
- 真实worker任务的超时、迟到回调、退役资源保留、显式清理、新图恢复及健康图免于误退役通过；原有gate/finally清理、内层期限均未变，不是强杀线程/任意代码沙箱。
- 4096行双bank复用/稀疏写、热Read/Write、Span资源/输出、查询等原局部严格0B断言通过。仅原Find v2及其控制使用已有受检NoGCRegion：serial/2workers各3次回调、每次4096查找严格0B，owner/worker空控制0B、已知分配80B，进入/退出失败仍失败。其他功能测试保持正常GC；没有为本次通过新增GC例外。
- 完整4096行×8步的进程总分配观察：Debug serial **89,632,552B**、worker **89,651,048B**；Release serial **89,655,136B**、worker **89,648,448B**。原日志 `historicalPerformanceAcceptance=false`；这含完整调度测量，**不是整帧0B或E5-D性能通过**。
- 两配置一致：冷查询0/100/1000实体为328/3,616/32,416B；4096实体×20轮热查询0B；100/4096行分页fork均144B。复制100/1000/4096个Entity每次3,224/32,024/131,096B，这是原上界内的输出分配，不应写成零分配。
- TaskReport的逻辑Bytes与真实callback AllocatedBytes、非零控制、失败/跳过任务诊断通过；不据此证明整个服务/帧零分配。未选择可选Pool/WorldRead测量，也未进行目标机、GPU、人工、模型服务或独立产品EXE验收。

### 证据与下一步

每配置仅7托管输入文件/6目录，TEMP0文件/1目录、派生结果1文件/1目录，无links/native fixture/资产/Build标记。case-report明确为日志派生物，不冒充原results.json；所有旧失败、固定25树8索引、正式151文件及journal前后相同，相关辅助进程0。

证据 `out/verification/m8-7/managed-headless-second`；first目录永久保留本轮初始失败。first build **CD7D71CFBD9420AF91045681426F18E861FFC0A578A02CAC4B71510244B69009**；second baseline **35FC34A6B998DF599BDEE208F948FA43B584982CCE760A46BACCD8E95250C21B**、prepare **A81D7E341629C5DD038ED0B43692423B19A6D0C7E2AE50D508DD0A6AC03D4847**、final **1511986FA750CD4F68208B95E0C238A7635C1F5A1F116809BF2F64CE1C00A1E7**，failure=null、protected=true。正式EXE **F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182**、journal **6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399** 未变。

98＋一个新名称＝**99个不同入口/config（含补充入口）**，不是全部197通过。下一步原 `NcmaSceneDocumentTests` 30秒，审核94个登记case、Prefab、编辑/运行模型分离、元数据和原子保存及私有输出隔离，尚未构建执行。37项延期、人工/E5-D/长稳保持；M8.7/M8未整体验收，不进入M9。本轮无提交、推送、部署、凭据访问或安全配置修改。

## 前一批：C# 与原生插件互操作边界（2026-11-23）

### 构建与原入口

从同22048789/source6817/BBAC捕获副本，新建 `Ncma.Interop.Tests` 及依赖的双配置构建图。显式离线restore后 `--no-restore --no-incremental` 编译，Debug/Release均0警告、0错误，构建步骤9.8476376/9.0826181秒（编译6.11/5.88秒）。每配置52产物文件、4个实际Ncma PE配置项、7个托管运行文件，逐项核对配置与哈希；不是全解决方案、原生或正式产品重建。12个直接源码/工程/harness/原生fixture路径匹配捕获，原生DLL复用受保护10AC/A1E8版本，不将源码检查当作重新编译证明。

原 `NcmaInteropTests` 的30秒、参数和全部断言保持。私有CTest-N/JSON各1绑定197原清单，只重绑托管DLL、六fixture目录与独立cwd。Debug **1/1，0.310687秒**；Release **1/1，0.137858秒**，每配置 **11/11独立case**，0失败。完整LastTest中的BEGIN/PASS/END及唯一SUMMARY11/11/0逐项核对；JUnit只用于终态，不使用截断的system-out冒充全量日志。原CaseHarness保留逐case汇总，不拆散内部依赖步骤。

### 功能与明确边界

- x64与CLR ABI布局：IntPtr8、ModuleApi56、PluginError528、ModuleStatus32字节；Initialize和Sequence偏移均24。
- 实际DLL租约：持有资源时模块/loader拒绝提前卸载，状态可继续读取；显式释放后重复Dispose安全，已释放模块Status拒绝。
- WrongMajor、Short、Missing-export、Fail-initialize四种原生负例均拒绝且Modules归零，同一loader随后可成功加载Good。Missing-export是存在但缺入口的DLL，与真正不存在的 `Missing.dll` 负例分开。
- owner线程检查：跨线程读取返回WrongThread，跨线程loader关闭拒绝；typed adapter以外的公共表/越界函数指针读取拒绝，不宣称任意未受信DLL获得沙箱隔离。
- 依赖拓扑：consumer优先输入仍先载入Good，依赖租约阻止先释放。Timeout fixture首次Shutdown确定性返回NCMA_SHUTDOWN_TIMEOUT，失败模块及依赖保留，第二次受控关闭成功；这是合成错误返回，**不是挂起线程或实际超时回收测试**。失败consumer初始化不留下模块，已加载依赖正常回收。
- 256项owner释放队列：worker排队、满队列拒绝第257项，调用者仍可显式释放该租约；排队中的租约不能直接Dispose，owner Drain恰256项后租约归零。回调失败保留动作和租约、阻止卸载，显式修复后Drain恰1项并正常关闭。
- 重复ID/路径、缺依赖、自环/两节点环/重复依赖，以及路径越界/绝对路径/文件名不匹配/ABI版本/kind/错误SHA/缺文件按原负例拒绝，未放宽白名单。
- 32轮独立context：每轮两个loader各载入Good，序列号不同，关闭一个不破坏另一个；共64个该循环内context生命周期，不能写成32个总context或整个进程加载数。

实际加载六种受控原生fixture：Good、WrongMajor、Short、Fail、Timeout、Missing。原生输入完整集合与私有六DLL均固定哈希；系统CRT/Kernel32依赖受检，不宣称Windows依赖完全封闭。没有窗口、渲染、Physics、GUI、Editor/Player、模型或外部服务。正常GC，原case没有分配量/0B/吞吐或目标机性能门禁，日志耗时只用于本次执行观察。通过不等于任意插件安全、热替换、进程隔离或崩溃恢复验收。

### 证据、保护与后续

每配置私有输入13文件/7目录（7托管＋6原生fixture），TEMP 0文件/1目录，派生结果1文件/1目录，均0reparse。`Missing.dll` 执行前后保持不存在；无字体、资产包、Build标记、图像输出或产品EXE。原harness只写日志，`case-report.json`明确标记derivedFromOriginalLog，不冒充原产品results.json。

完整历史含Presentation首批汇总失败、固定25树/8索引、正式151文件和journal保持不变，辅助进程0。正式EXE F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182，journal6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399。证据 `out/verification/m8-7/interop-tests-first`：baseline **E2318F916AE02510667F7288BFFFF0C2255D042A49FE848EB3C4F1C7375EB4F0**，build **AEDAB5D814B7F67A91360908F31452D13776E30B14FF06CE35EEA095774A0DE8**，final **1407F0DC1C71A1E00D27CDE04E13D9D87C7A1172CD9FC00023C27CAA28C02A70**，failure=null/protectedArtifactsUnchanged=true。

97＋1＝**98个不同入口/config（含已登记补充入口）**，不是197项全部通过。下一步原 `NcmaManagedHeadlessTests`（30秒），先审核Runtime/ECS、调度及元数据完整用例、既定分配测试边界和专用捕获构建；本批只预读入口，尚未构建执行。延期37（24项PowerShell5.1、13项完整/混合apphost）、人工/E5-D/长稳保持；M8.7/M8未验收，不进入M9。无产品/原测试修改、部署、提交推送或安全策略改动。

## 前一批：Platform 与 Dear ImGui 呈现边界（2026-11-23）

### 构建与原入口

同22048789/source6817/BBAC捕获副本，新建 `Ncma.Presentation.Tests` 及其依赖的双配置独立构建图。显式离线restore后 `--no-restore --no-incremental` 编译；Debug/Release均0警告、0错误，构建步骤22.8105038/22.4442535秒（编译18.89/18.90秒）。每配置106产物文件、28个实际Ncma PE配置项、19个托管运行文件，全部逐项核对配置与哈希。不是根Build、全解决方案、原生或产品发布重建。

原 `NcmaPresentationTests`，原60秒不变。私有CTest-N/JSON各1绑定197清单；仅重绑测试DLL、插件目录及独立cwd。Debug **1/1，0.458644秒**；Release **1/1，0.263176秒**，各 **11/11独立case**，0失败。完整日志的BEGIN/PASS/END顺序及唯一SUMMARY11/11/0核对通过；不是11个CTest入口或11个断言。保留原CaseHarness逐case汇总失败，不改变内部依赖步骤。

15个直接工程、harness、托管适配器及原生Platform/GUI源码路径匹配捕获；当前源码检查不等于声称本次重新编译了原生DLL。

### 功能范围与边界

- Platform ABI1.1显式精密等待句柄：资源/租约独立持有，重复创建、持有期间卸载、越界0/8001微秒、跨线程使用/释放及已释放使用拒绝；实际调用1/8000微秒等待，窗口销毁不销毁计时器。32轮创建/等待/销毁回到0资源/0租约；合计35次合法等待。ABI1.0不能隐式创建该资源，失败不增加租约。
- Native/CLR布局：WindowState136、InputEvent40、WindowDescription32、GuiItem96、GuiFrame48、GuiEvent72、GuiDescription56、GuiCapture16、GuiStats32字节。
- 合成输入：同一轮按下/释放保留两种边沿，下轮清除；溢出、焦点/输入重置、GUI捕获不泄漏瞬时游戏输入。非法序列和孤立代理字符原子拒绝，中文字符不是按键；跨线程更新拒绝。
- 隐藏GLFW窗口：尺寸、framebuffer及DPI scale为正、标题更新、CloseRequested、重复关闭；第二窗口、NaN等待、NUL标题、持有期间卸载及跨线程Poll按原断言拒绝。没有人工可见窗口/中文字体显示验收。
- 创建失败：无效尺寸、缺失字体、已释放窗口不能留下GUI或窗口租约。fresh cwd中的 `missing-font.ttf` 执行前后保持不存在，不以字体fallback让负例通过。
- CPU Dear ImGui绘制数据：捕获键鼠、窗口借用寿命、重复Begin、item数/重复key/label范围拒绝；实际产生非零顶点/索引、1个DrawList、EventOverflow0。旧frame/document generation拒绝，合法新generation仍可继续；正常关闭无GUI资源残留。
- 32轮隐藏窗口＋GUI创建/Begin/Draw/销毁，原模块LiveResources断言每轮回到0。程序集检查仅验证Platform/Gui直接引用名单不含指定Host/Scene等依赖，不扩大成全进程加载闭包或任意反射保证。

实际选择加载Platform/Renderer/Gui DLL，但没有创建显式RendererSession、AttachRenderer或执行GPU绘制；不能记为GPU API0/0或整图验收。默认嵌入Latin字体，不复制或读取本机中文字体。等待调用只验证合同/资源寿命，**不测等待精度、抖动、FPS、分配量或0B**；正常GC，没有NoGCRegion。原日志的case耗时不是目标机性能结果。

### 汇总器失败与重新验证

首批实际Debug原入口11/11通过、0.471737秒，随后临时汇总器把JUnit的 `testsuite` 拼写为 `testsptte`，导致PropertyNotFoundException；Release未执行，final **7A0E159C477E217D9ED5A3098535F2F3661DE3BAD7B247BF9E31640382929A09** 保持failure/protectedArtifactsUnchanged=false，不改判整批通过。

首批所有脚本、原日志、JUnit、构建与夹具完整保留。第二批在新目录修复JUnit属性，先只读核对首批完整11个case，再重跑Debug/Release；不修改产品、原case或60秒超时。两份已通过的构建图经完整文件/实际PE配置复核后复用，不虚构第二次编译；新批完整审计包含首批失败树。重复Debug不增加入口覆盖。

### 证据、保护与后续

每配置私有输入26文件/7目录（19托管＋7原生DLL），原生仍为受检10AC/A1E8来源，未重编译；保留7DLL不等于全部加载。无Editor包、FBX/ImportKernel、Cook、Build标记、模型调用或独立产品EXE。TEMP各0文件/1目录，结果各1文件/1目录，均0reparse；无图像输出。

原harness只写日志，`case-report.json`为明确标记derivedFromOriginalLog的派生报告，不冒充原产品results.json；完整JUnit/LastTest和输入/输出快照均固定哈希。

完整历史含旧失败树、固定25树/8索引、正式151文件及journal保持不变，辅助进程0。正式EXE F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182；journal6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399。证据 `out/verification/m8-7/presentation-tests-second`：baseline **336B22E28CFDF2E2ACE99C7E4DDA6809A6FDEB420CB4C2159FE17B7D3ABFE2B1**，build **E3F4889B9E89CCBEA82F8EC33B693A4AF66C23D8099930E6101FF98E1203F3F1**，final **EB3ADE564B069217366928D75846E3207106C5497233544FC924E3F070049C77**，failure=null/protectedArtifactsUnchanged=true。

96＋1＝**97个不同入口/config（含已登记补充入口）**，不是整197项全通过。下一步原 `NcmaInteropTests`（30秒），先绑定六种原生fixture、审查ABI/失败清理/租约/释放队列与专用捕获构建；本批仅预读原入口，尚未构建或执行。延期37（24项PowerShell5.1、13项完整/混合apphost）、人工/E5-D/长稳保持；M8.7/M8未验收，不进入M9。没有产品/原测试修改、部署、提交推送或安全策略改动。

## 前一批：完整 UI 合同、输入、文本与绘制入口（2026-11-23）

### 构建与原入口

同22048789/source6817/BBAC捕获副本下，新建 `Ncma.Ui.Tests` 及依赖的两个独立构建图，显式离线restore后 `--no-restore --no-incremental` 编译。Debug/Release均0警告、0错误，构建步骤总用时35.9508649/35.1097191秒（编译31.57/31.34秒）；不是根Build、全解决方案、原生或产品发布重建。每配置166产物文件、55个实际Ncma PE配置项、运行闭包31文件，逐项哈希与程序集配置核对。

原 `NcmaUiTests`，原60秒、DLL＋插件目录参数和断言保持，私有CTest-N/JSON各1绑定197清单。Debug **1/1，4.82214秒**；Release **1/1，4.39935秒**，每配置 **37/37独立case**，0失败。核对完整BEGIN/PASS/END顺序、唯一名称和SUMMARY；不是37个CTest入口或37个断言。原CaseHarness在独立case间汇总失败，内部有依赖的步骤不拆散。

37个case来自：入口4、CopyCost4、TestProjects1、Authoring5、Layout4、Graphics1、Text1、Runtime6、WindowInput9、Canvas1、DirtyCanvas1。4个Windows/插件条件用例实际执行，未被yield-break跳过。16个测试/工程/公共harness直接源码路径匹配捕获。

### 功能范围

- 严格UI v1 codec、独立数组所有权、不可变记录、Unicode/标量/类型/层级/预算拒绝；4MiB精确边界与多1字节拒绝；3075元素复制。
- 原UI权限与事务：无隐式文件授权的影响审查、完整文件提交、共享Undo/Redo、草稿隔离/取消、100次编辑合并、重放/过期拒绝、外部写入冲突保留；journal_created/backup:0/published:0三处故障恢复。10个随机临时项目留存，不写入不可变程序集树。
- 布局Flow/Fill/Hug、间距、裁剪、安全区、DPI、隐藏/禁用继承和循环拒绝；4096元素缓存布局。
- 指针捕获/释放、焦点、滑块、128项队列、重复/过期输入、生命周期撤销、Unicode字素删除与IME组合/提交/取消；窗口坐标/DPI映射、溢出整批取消、输入捕获屏蔽游戏键鼠边沿。事件为程序注入，不是人工Windows输入法/鼠标验收。
- 真实DX11纯UI：16轮窗口/渲染生命周期，采样像素验证红/蓝Alpha混合、顺序与裁剪；每轮64个重复提交不增加上传，资源释放断言保持。
- 真实NcmaText及本机msyh字体：16轮中文/组合字符/换行处理，缓存metrics不重复shape，缺字明确拒绝、无系统隐式fallback。字体SHA D79C55E68B1131EEA0CC1C47BE4F572D964F28C682E143DB2AD09C1E4CB07A3F，仅本机读，不复制发布。
- 实际保存HUD文本/按钮/输入控件、32次缓存Prepare/Submit、输入动作、尺寸交换、Undo；DirtyCanvas验证paint不重排字形、清空文字释放旧字形、恢复精确像素、失败DPI准备不能提交旧内容、显式恢复、16次文本/退格局部重塑、Builder.Reset不修改已发布列表及线程归属。

Graphics/Canvas/DirtyCanvas的原API错误/警告均0/0。部分像素断言、同次运行精确对照与资源释放由原case绑定，未保存像素图；不是独立整图oracle、完整编辑器/Player或独立EXE验收。

### 分配与观察口径

正常GC，未加NoGCRegion或放宽门槛。原4096次缓存Layout和256次纯Input/Layout/Drain均严格0B；日志只给case通过，不虚构逐次分配记录。

3075元素构造/捕获原上限分别<4MiB/≤50,224B。实际构造/捕获：Debug **1884720/24728B**，Release **1884720/24728B**。

64次热pointer input/drain/Prepare/Submit/Present原上限4,096B，实际Debug **2560B**、Release **2560B**；shape均0。16次text/backspace观察实际Debug **179648B**、Release **179648B**，均恰16次shape；这段未设0B门禁。上传字节和活跃耗时留在三个原始JSON日志记录中，不当作整帧、冷启动、物理带宽或目标机性能结论，fullPerformanceAccepted=false保持。

### 输入、证据与后续

输入每配置38文件/7目录，含31托管运行文件＋7个原生DLL；没有完整Editor支持包、字体复制、FBX/ImportKernel、Build标记或Cook子进程。实际选择加载Platform/Renderer/Text，保留全部7DLL不等于全部加载。原生仍受检10AC/A1E8来源，未重编译。TEMP每配置6文件/23目录、10个随机项目（8 authoring＋2 canvas），全部无reparse，原事务产生/清理仅发生在这些本批夹具内，最终树完整保留。

64次pointer观察上传159,744B、16次text观察上传162,816B，两配置相同；前者并非零上传。独立派生结果目录每配置1文件/1目录。

原harness输出日志＋3条JSON测量，不生成自己的results.json；本批case-report.json是从完整日志提取的派生报告，明确标记derivedFromOriginalLog，不冒充原产品报告。JUnit/LastTest与输入/输出哈希均留存，两配置报告含不同随机路径/计时，不做摘要相等门禁。

完整历史含旧失败树、固定25树/8索引、正式151文件和journal未变，辅助进程0。证据 `out/verification/m8-7/ui-tests-first`：baseline **C336874D6C5A7B5DDA604590DEA85D0BB93EE3D5F3F1597737E09AF599FC59EB**，build **4C04003B9B47C78ACBD379547CC06E9734A27A05F3D3B3C6FA59907A9D176B3B**，final **97C2012F71E79430399F76635BE58531C812C4E4EAEC5F139D24B70A6A73171C**，failure=null/protectedArtifactsUnchanged=true。95＋1＝**96个不同入口/config**。

下一步原 `NcmaPresentationTests`（60秒）：先审核完整case、Platform/GUI依赖及专用捕获构建，尚未执行。37项延期（24项PowerShell5.1、13项完整/混合apphost）、人工/E5-D/长稳保持，M8.7/M8未验收；没有产品/原测试修改、部署、提交推送、模型/密钥访问或安全策略修改，不进入M9。


## 前一批执行：独立阴影边界整图参考（2026-11-23）

### 原入口与结果

原 `NcmaRenderingTests.ShadowBoundaryImages`：Debug **1/1，1.76104秒**；Release **1/1，1.47913秒**，每配置 **81项检查**。原 `--shadow-boundary-tests`、120秒与整图误差≤2保持。私有CTest-N/JSON各1绑定原197清单，只重定向DLL、插件、结果与工作目录；无缺依赖跳过。81＝四档×十场景×两断言＋最后API0/0，四个Pass调用位置循环展开，不是81个CTest入口。

每配置40组128×128完整RGBA对照，所有场景最大字节误差均为 **1**。API错误/警告0/0由原末尾断言和完整终端绑定，原results.json没有独立API计数字段。

### 独立参考与覆盖边界

场景包括 opaque、alpha-half、alpha-empty、contact、self、slope-bias、border、outside-volume、near-clipped-caster、subpixel，分别执行Off/Low/Medium/High。

实际隐藏DX11窗口、静态矩形接收面/投影体与2×1透明纹理。Low/Medium使用512/1024深度图的3×3点比较，High使用2048深度图、9点遮挡搜索与49点四比较双线性滤波。CPU另行解析矩形深度、透明边界、投影范围、深度裁剪、常量/斜率偏置及滤波，再经独立C# PBR/ACES/sRGB公式生成整图；没有从GPU回读深度作为参考，也没有调用GPU滤波作为oracle。双方仍共享投影矩阵、质量预设和场景输入；这是有限静态正交夹具的独立深度/滤波参考，不是任意网格、透视、动画或完整画质证明。

每配置22个预期无阴影场景、18个预期有阴影场景通过。这里occluded是CPU参考中visibility<0.99的像素数，不是独立量测的GPU暗像素；GPU正确性由整图误差断言约束。outside-volume场景仍有中央阴影，不应误写成整个画面无阴影。

两配置记录一致：Low/Medium/High opaque计数3600/3025/5041，alpha-half为2100/1650/3195，contact为3600/3025/3022；border均1508，outside-volume均2704，subpixel为3600/3025/5111。Off全部为0；其余档的alpha-empty/self/slope-bias/near-clipped-caster为0。计数差异是各分辨率/滤波参考结果，不是性能或画质排名。

### 输入、图像与复核

复用同22048789/source6817/BBAC捕获下已受检Rendering构建：587文件、239实际Ncma PE配置项、运行闭包75；本批没有重编译。15个不同源码/工程路径逐项匹配捕获，包含独立PBR参考、PNG编码、原入口和shader合同。7插件与完整Editor145支持包保持10AC/A1E8历史来源；私有单键路由不改原索引/manifest，High库按原流程准入。只有Platform/Renderer实际选择加载，无FBX/ImportKernel/独立根AnimationKernel、Gameplay、GUI/字体、Cook子进程或独立产品EXE需求。保留全部7个原运行插件不等于全部被加载。惰性Build.bat标记未执行。

输入每配置272文件/30目录；结果121文件/2目录：80幅PNG（40实际＋40oracle）、40逐场景JSON、1摘要。TEMP0文件/3目录，全部无reparse。报告工具按原PNG格式解码80图像，重新逐字节比较2,621,440字节，核对最大误差、首个最大误差坐标/actual/expected与逐场景/汇总报告完全一致；PNG哈希和格式受检，不额外宣称独立CRC校验或跨配置逐像素等同门禁。

原摘要两配置SHA同为 **33E1BDDA70B9D33E10CBA120A99981B758989E1D88EC99B9F9F4647F70F19342**。这证明摘要字节一致，不替代分别执行的图像门禁。留存所有图像与原JUnit/LastTest日志。目视查看的High半透明/边界图仅为辅助检查，不是人工交互/目标画质验收。

正常GC；本入口没有分配计量、稳态0B、帧率或GPU时间验收。末尾WaitIdle后检查API，外层网格/目标/材质仍在using范围，随后正常退出释放；没有整个GPU归零断言，不借用前一批动画测试的0B结论。

### 保护与下一步

完整历史含旧失败树、固定25树/8索引、正式151文件及journal保持不变，辅助进程0。证据 `out/verification/m8-7/shadow-boundary-first`；baseline **03F2FFA9725D16B164AC503DFA28A226BFCFF8384B689A91BB21B3162E30F1A0**，final **DA86B9763F74F45FFE8A3D49CCF337C908C681A470B406F3692280D4F1663C24**，failure=null/protectedArtifactsUnchanged=true。94＋1＝**95个不同入口/config**，不是整个197或M8.7/M8验收。

下一步原 `NcmaUiTests`（60秒）：先核对全部case、文本/字体与原生依赖，再准备匹配捕获的双配置独立测试构建；尚未构建/执行该入口。当前Rendering测试清单余下的完整/混合apphost入口仍属延期范围，不自动恢复。37项延期（24项PowerShell5.1、13项完整/混合apphost）、人工/E5-D/长稳保持，无产品/原测试修改、新构建、部署、提交推送、模型/密钥访问或安全策略修改，不进入M9。


## 前一批执行：真实FBX动画阴影与CPU蒙皮图像参考（2026-11-23）

### 原入口与结果

原 `NcmaRenderingTests.ShadowAnimation`：Debug **1/1，3.60497秒，4056项**；Release **1/1，3.01074秒，4056项**。原 `--shadow-animation-tests`、240秒、整图误差≤2、正常GC严格0B及全部断言保持。私有CTest-N/JSON每配置各1绑定原197清单，无缺依赖跳过。

源码18个Pass调用位置加一处显式Reject计数，循环基础4056项，实际总数再加16行warmupDrains与busyAttempts之和。不是把动态检查次数当作CTest入口数；512次过期皮肤帧Submit均被拒绝且CopiedBytes不变。

### 真实输入与依赖

同22048789/source6817/BBAC捕获，复用Rendering587文件/239实际Ncma PE配置项/runtime75及原0警告/0错误构建，不宣称本批重编译。21个不同源码/工程/FBX路径匹配捕获，重复pin拒绝。

两份受检真实源文件：ASCII SHA `027A56DE80ABE7A6ADC873EE3B5BB306B127322EC5DBE742C284B17EC37071D9`；Binary SHA `D30ACC615D59A2DC6C68BA6794849CD9D968B1BEB883799C66C88A90525A9287`。原ImportKernel按30Hz导入，选择变化最多的一个实际clip，确认非bind pose；每份不是遍历全部clip或全部mesh。SkinFixture的model.fbx.ncmeta仍使用合成记录的占位源摘要/路径，不能用它冒充FBX身份；实际身份由输入pin和poses.json.sourceHash核对。

原7插件、独立根目录AnimationKernel/ImportKernel与完整Editor145仍10AC/A1E8历史来源；两内核按配置固定哈希，AnimationKernel根副本与插件版字节相同。完整包manifest/High库检查，新单键packages.json仅路由私有副本。系统CRT/D3DCompiler依赖受检，惰性Build.bat不执行。无NcmaNative参考模块、Gameplay/字体/GUI宿主、Shader.Cook子进程或独立产品EXE需求。

### 512组图像与画面外阴影

两FBX×Off/Low/Medium/High四档×64姿态＝512组完整RGBA CPU/GPU比较。每档pose0–31用128×128，pose32–63用160×160，时间为Duration×pose/63，覆盖端点；不是每个姿态都在两种尺寸重复。每份至少32个不同实际palette，实际两配置的ASCII/Binary均为64；所选clip分别为Default Take、Skeleton|Spin，时长均0.7916666666666666秒。

CPU参考独立计算加权位置、逆转置法线、正交化切线，再上传静态网格；与GPU路径共享导入数据、原生采样/绑定矩阵及同一已准入光栅/PBR/阴影程序。因此是独立蒙皮顶点结果的整图对照，不是独立动画采样或阴影滤波oracle。最大字节误差：Debug **1**、Release **1**，原容差2不变。

相机/光向随姿态变化。所有画面外投影体顶点均位于相机右平面之外；三种启用档每姿态分别检查其额外暗化像素>10、相对Off总暗化像素>10；Off暗化=0。每FBX三启用档共192姿态有可见阴影。384次画面外额外投影检查由原断言绑定，extra数值未写入poses.json，不能伪造逐项extra记录。

两个尺寸块各检查精确逻辑ResidentBytes增量 `2×size²×12＋816＋depthBytes`，退出块后资源计数/逻辑字节精确回到此前值；不是物理VRAM量测。原rows的qualityError/minShadow在同一质量两块间累积，第二行不是仅后32姿态统计；逐姿态error/dark/size/time保留在poses.json。

### 16组严格0B与受限背压

每行先8次成功预热，再要求64次成功Warm，16行共1024个成功测量帧。每次Warm是TryUpdateSkins＋Submit＋Present；原分支合同是每帧最多尝试2次，BUSY不推进frame、palette批次/字节或CopiedBytes，只有首个BUSY后允许原测试已有WaitIdle，然后必须成功。没有往生产路径添加等待，没有跳帧计为通过。

Debug测量BUSY **0**、预热drain **0**；Release分别 **0**、**0**。所有16行allocation=0，且无新pipeline创建/静态资源上传；geometry/caster计数、每行恰64个palette批次与palette字节增量通过。未使用NoGCRegion，未放宽0B。本次两配置的BUSY/drain均为0，未实际触发等待/重试分支，不将保留原分支等同于本次覆盖。

cpuMilliseconds只累加活跃提交尝试，明确排除诊断等待、导入、采样、CPU参考、图像回读/编码及完整帧工作；wallMillisecondsIncludingDiagnosticWait另存但仍不是目标机游戏路径。gpuLastValidMilliseconds无来源frame关联（gpuOriginFrameAvailable=false），不可用作本帧GPU时序或E5-D通过证据。性能/整帧0B门禁保持未验收。

每个64帧测量行palette增量32,768B；Off的sceneCopiedBytes/sceneUploadBytes为50,176/76,800，启用阴影为83,968/128,000，均为逻辑提交计数而非物理传输带宽。

最后SkinStats.Meshes和PipelineStats.Pipelines为0，API0/0由原断言及完整终端确认（原results.json不存API计数）；当时ground/material/cache仍在外层using范围，不能宣称整个GPU资源已归零。原退出继续正常释放外层资源与内核。

### 文件、保护与下一步

每配置结果71文件/18目录：64幅端点PNG（每FBX/质量的pose0/31/32/63各CPU/GPU一幅）、2份poses.json、2组NCA/元数据、原results.json。PNG签名/尺寸/哈希受检，512组比较不等于512组图像全部落盘。

输入276文件/33目录；TEMP 0文件/3目录，无reparse。原摘要SHA Debug **E4896374DCA8D95343A823B2E7FE24AE6826EF9705BB92E2E6DEA738727DDB8C**、Release **BB17C4BC82FFAFD6B0AA2BAC646989BB6E475520F79FA6331FEE68F358E9FC94**；包含实际计时/背压/资源观察，不把不同摘要当成失败或声称跨配置像素相同。

完整历史含旧失败树、固定25树/8索引、正式151文件及journal均未变，辅助0。证据 `out/verification/m8-7/shadow-animation-first`，baseline **3E49D88C46AE520868ACC385283D9D450CFD894311CE71EBB1432E1E4F2B17FA**，final **91924C051EA9C6A2DA0243BB96A2925175B8756A75069BBCE79CFF85C7BD8597**，failure=null/protectedArtifactsUnchanged=true。93＋1＝**94个不同入口/config**，不是整个197或M8.7/M8验收。

下一步原 `ShadowBoundaryImages`（120秒）：核对独立阴影边界/透明裁剪/偏置滤波图像参考及依赖后执行；尚未运行。37项延期（24项PowerShell5.1、13项原完整/混合apphost）、人工/E5-D/长稳保留，无产品/原测试修改、新构建、部署、提交推送、模型/密钥访问或安全策略修改，不进入M9。


## 前一批执行：Editor/Player阴影控制与Play隔离（2026-11-23）

### 原入口与结果

原 `NcmaRenderingTests.ShadowHosts`：Debug **1/1，3.34192秒**、Release **1/1，2.98985秒**，各39项检查。原 `--shadow-host-tests`、180秒及断言不变，私有CTest-N/JSON每配置各1绑定原197清单，无缺依赖跳过或独立EXE替代。

18个Pass调用位置展开为：6项Player、16次Editor Pump、7项Editor控制/权限、三轮Play各3项共9项、1项Editor API检查＝39；不是39个CTest入口。实际六次独立PlayerRunner执行和一个CandidatePresentation宿主，不是整个EditorApplication/ApplicationLifetime或Windows人工操作验收。

### 输入、隔离与计数

同22048789/source6817/BBAC捕获，复用Rendering587文件/239实际Ncma PE配置项/runtime75，Gameplay651文件/271实际配置项；原构建0警告/0错误回执受检，无本批新构建。31个不同直接源码/工程路径匹配捕获，重复pin拒绝。只复制真实Gameplay.Sample DLL/deps两文件并核对目标配置；合成场景没有Behaviour挂载，载入/重载程序集不证明Rotator固定更新已执行。

原7插件与Editor145文件仍10AC/A1E8历史来源，完整文件/manifest检查。新单键packages.json只路由私有完整Editor副本，原发布索引不变。msyh.ttc、D3DCompiler、对应Debug/Release CRT/系统依赖受检；惰性Build.bat仅作原夹具寻根标记，未执行。无需ImportKernel、真实FBX、Shader.Cook或额外dotnet子进程。

四对象合成静态网格场景加一个阴影配置对象，NCA与model.fbx.ncmeta均是原SceneGpuFixture生成数据；不存在的model.fbx路径不是导入证据。原入口复制9个普通Shader包、4个High包和High索引共14文件到新项目，逐字节等于受检包；另复制原Gameplay文件。原SceneDocumentFiles.Save只修改新项目夹具，旧失败文件和用户场景不碰。

### Player六条路径

High原生渲染成功并得到像素，Off成功且图像不同；两条原路径要求正常关闭。错误显式High索引返回exit3、Tick0、空Session、报告模块0，在原native/gameplay启动前拒绝，没有回落。该错误索引配置下Headless仍成功、精确Tick3、模块0/帧0，只要求实际模拟依赖。

显式High与自定义256分辨率不匹配时在游戏运行前拒绝，2048自定义管线通过。自定义不匹配可能已初始化图形呈现，不能由报告模块空列表推断“未加载原生DLL”。

保留六份原PlayerReport v2：三份图形成功、一份Headless成功、两份exit3/dependency_failed游戏启动前拒绝；所有reportError为空、shutdownErrors空、API字段0/0。报告文件名为随机UUID，没有路径角色标签，不把三份成功报告强行指定为High/Off/自定义中的某一份；具体分支断言由原固定源码与完整终端日志绑定。负例API默认0不代表完成渲染。

本轮成功Player均精确Tick3；三份图形帧数无角色排序为Debug [3,24,169]、Release [7,27,176]，并非同帧数门禁。配置是3个目标Tick、固定步长1/60、内部最大运行30秒；不是30fps上限，未启用性能/内存计数选项，不记录0B或帧率验收。

### Editor、原事务与Play

真实隐藏Editor/ImGui/DX11通过当前Frame/ViewGeneration/DocumentGeneration/Revision的原GuiEvent驱动阴影控件，不模拟物理鼠标。Off改变视口像素且只增加一个Undo项；Undo逐字节恢复High，Redo恢复Off，再选High恢复原图。像素只在同一运行内比较，未保存图像或使用独立画质oracle。

默认Agent请求不能改阴影；仅在原事务/Undo/Redo能力及确切object/component范围下允许Low修改。非法quality=4不改变状态。这是原本地权限事务测试，不连接模型、MCP远程审批或访问用户凭据。

三轮Play的World与Edit投影不同且保留High；Play期间编辑阴影按钮禁用。每轮Pause、原ReloadGameplay、Draw、Stop后Edit High像素和作者字节保持。最后Editor API0/0；只读访问实际宿主投影，不创建替代World或反射注入资源。

### 文件、历史保护与下一步

每配置输入274文件/31目录；结果30文件/14目录（六份Player报告、原摘要、新项目闭包和空project.lock）；TEMP 1日志/7目录，0reparse。日志事件3条（2 info＋1 imported_material_slots_only资产warning）是产品日志级别计数，不能混同GPU验证警告。

原摘要SHA **C9F9900FF692DA145F5B18A6337686B812906685AC91964B87B45327F614AA35**，两配置摘要相同只证明所存计数/API/范围字段一致，不证明像素、随机项目身份或Player帧数跨配置相同。完整历史含旧失败树、固定25树/8索引、正式151文件及journal均未变，辅助0。

证据 `out/verification/m8-7/shadow-hosts-first`，baseline **17873E3F7F8CAE2E4AD9957AE4482B37ACF03591732ED5589CD00ACDC580C386**，final **FE357E80103771EF9E16C85C0918F40D1384F0ED4EF02E80423944E66BBCE5F9**，failure=null/protectedArtifactsUnchanged=true。92＋1＝**93个不同入口/config**，不是整个197或M8.7/M8验收。

下一步原 `ShadowAnimation`（240秒）：先核对ASCII/Binary FBX、ImportKernel/AnimationKernel、High库与原CPU蒙皮参考，再验证动画阴影；尚未执行。37项延期（24项PowerShell5.1、13项原完整/混合apphost）、人工/E5-D/长稳保持，无产品/原测试修改、新构建、部署、提交推送、模型/密钥或安全策略变更，不进入M9。

## 前一批执行：场景阴影切换与运行模型集成（2026-11-23）

### 原入口与结果

原 `NcmaRenderingTests.ShadowScene`：Debug **1/1，1.48372秒**，Release **1/1，1.23837秒**，各52项检查＝37正向＋15预期拒绝。原 `--shadow-scene-tests`、120秒超时及全部断言不变；私有CTest-N/JSON各1，绑定原197项清单，无缺依赖跳过。源码19个Pass/11个Bad调用位置按循环展开，不是52个CTest入口。

### 输入闭包与场景范围

同一22048789/source6817/BBAC捕获，复用Rendering图587文件/239个实际Ncma PE配置项/runtime75及原0警告/0错误构建；本批无新构建。20个不同直接源码/工程路径匹配捕获，并显式拒绝重复pin。原7插件及Editor145文件仍保留10AC/A1E8来源，完整manifest/文件集合与High5文件索引受检。新单键packages.json仅路由至私有Editor副本，原发布索引不变。

原入口只加载平台与渲染插件，没有Cook/CPU子进程、产品apphost、Gameplay.Sample、GUI/字体或ImportKernel需求。SceneGpuFixture构造四顶点合成网格/NCA、材质、材质集和元数据，场景含地面、画面外投影体、正交相机和方向光；元数据中的model.fbx是不存在的占位路径，不是实际FBX导入。额外NCE/NCENV来自已检查的中性环境包。

原作者SceneDocument显式Bake为独立运行实例；阴影、几何可见性、后处理和环境变化只发生在运行World，结束时作者CaptureBytes逐字节不变。

### 四档质量、准备与权限边界

| 质量 | 阴影分辨率 | 深度纹理字节 | 原断言Pipeline ResidentBytes |
| --- | ---: | ---: | ---: |
| Off | 0 | 0 | 197,016 |
| Low | 512 | 1,048,576 | 1,245,592 |
| Medium | 1024 | 4,194,304 | 4,391,320 |
| High | 2048 | 16,777,216 | 16,974,232 |

ResidentBytes为128×128×12＋408＋深度纹理的管线逻辑计账，不是驱动物理显存。Off无投影绘制，其他档投影绘制>0；High必须具备明确准入的高质量库。

未准备/质量或尺寸变化后的直接Submit、单次Submit覆盖阴影、缺High库均拒绝；127/128尺寸经过离帧准备后恢复。撤销审批保留此前High图，三个审批回调重入（创建Entity、关闭session、关闭renderer）拒绝后可显式重试。全部几何隐藏时不会给旧Low图伪盖High状态；恢复几何仍需重新准备。

删除显式设置恢复默认Medium/1024但不制造“显式已选”状态。未选择预设时自定义256图保持用户策略；显式Medium与其不匹配时拒绝，旧自定义图不被覆盖。

### 严格零分配与组合

正常GC下两项原严格0B均通过，没有NoGCRegion或放宽断言。第一项先8轮Prepare＋Submit＋Present预热，再测64次High Submit＋Present，同时断言无新管线创建；不含Capture、PNG和Prepare。第二项8次默认Prepare预热后测64次Prepare，严格0B。均为当前线程托管分配，不能推广为整个帧、引擎、原生内存或目标机性能验收。

High＋Reinhard Tone＋两级Bloom，以及加入中性IBL后的高质量环境像素依赖通过；Off保留IBL/Bloom但没有阴影资源/投影绘制。关闭后pipeline数、post绑定、environment资源为0，API错误/警告0/0；测试当时仍持有独立view target，不将这些域的归零改写为整个GPU已归零。

四幅128×128 PNG（Off/Low/Medium/High）已保存并检查签名、尺寸与哈希。原入口没有独立图像数值oracle；不宣布阴影画质、跨配置像素一致、蒙皮/动画或FPS通过。

### 证据、历史更正与下一步

每配置输入272文件/30目录；结果11文件/10目录（4PNG＋原摘要＋6个合成场景/环境文件），TEMP 0文件/3目录，均无reparse链接。原摘要SHA **0F90897B90F8A810D0DC4DEFA68E732159E0863E7C0E998E52B61677F650A3C0**，相同仅证明所存计数/分配/范围字段一致；未设跨配置PNG等同或独立画质门禁。

完整历史、此前失败树、固定25树/8索引、正式151文件（EXE F60240AE…）及journal 6FD35018…均未变，辅助进程0。证据 `out/verification/m8-7/shadow-scene-first`，baseline **54CAA049C86EEFA4F209746A78646AE21D11949475A3B9B1B3E38A6B0F456701**，final **89FA661AB5832B3AA8536E10A26242FB24F3DE0F8B6D7368AFF69E1FA25F3CFB**，failure=null/protectedArtifactsUnchanged=true。91＋1＝**92个不同入口/config**，不是整个197入口或M8.7/M8验收。

历史文字更正：前一批ShadowLibrary称“19直接源码路径”，实际为19条记录、18个不同路径（ShadowLibraryCook重复一次）。原执行脚本/回执不改写；完整捕获与Cook产物本已受检，本批增加源pin去重断言，不改变此前180项结果或累计覆盖。

下一步原 `ShadowHosts`（180秒）：先核对Gameplay.Sample、Editor/Player源宿主、GUI/字体及High包闭包，再验证宿主阴影控制、原Agent事务权限和Play/Reload/Stop隔离；尚未执行。37项延期（24项PowerShell5.1、13项原完整/混合apphost）、人工/E5-D/长稳仍保留，无部署、提交推送、模型调用、密钥访问或安全策略修改，不进入M9。

## 前一批执行：High阴影库准入、组合与资产迁移（2026-11-23）

### 原入口与结果

原 `NcmaRenderingTests.ShadowLibrary`：Debug **1/1，16.8606秒**，Release **1/1，15.8909秒**。两配置各180项，12幅全图最大误差0、API错误/警告0/0。

原 `--shadow-library-tests`、整个入口180秒与全部断言保持；私有CTest-N/JSON每配置各1绑定原197项清单。每配置180项计数检查＝141正向＋39预期拒绝，源码23个Pass与23个Bad调用位置按循环展开，不是180个CTest入口。6个dotnet子进程（3个Cook、1个基础CPU预检、2个迁移库CPU预检）保持原60秒期限；没有缺依赖跳过或独立EXE替代。

### 捕获与产品依赖

沿用同一22048789/source6817/BBAC捕获。Rendering图587文件/239个实际Ncma PE配置项/runtime75，Shader.Cook图89文件/20项/runtime17均复用已验0警告/0错误构建，不宣称本批重编译。19个直接源码/工程路径匹配捕获副本，覆盖原测试、准入/组合/读锁/manifest实现和Cook；dotnet、D3DCompiler、原索引及惰性Build.bat绑定，标记未执行。

7个原生插件与三类包仍明确标注历史10AC/A1E8来源。完整Editor145、DX11 Player114、Null Player57文件全部在私有副本上验证，manifest逐文件/完整集合受检且不改写。新三键packages.json仅把原测试路径路由至私有副本，不是发布索引或产品更新。Null包没有assets/shadows与assets/shaders；所有产品EXE均未启动。

### CPU文件闭包与拒绝边界

独立Editor/Player Cook各43文件，其中High库为4变体＋索引5文件，两次烘焙逐字节相同；pureUI仅2个Flat2D闭包文件且没有High目录。High索引SHA固定C9049E7B9645DFF6148488EEA692B7A96EB77FB6CD26BDD0F2FA61D12AC0C6B7。基础CPU预检确认4个High变体、原列举的6个native/compiler模块及Ncma.Editor程序集未加载。

manifest模式固定6个文件，CPU元数据复制不构成GPU权限。父目录移动及跨线程关闭被拒绝；关闭释放读锁而复制包仍可读。错误hash/取消、7种索引、5种JSON、损坏文件、4类manifest、硬链接、缺失文件、互换profile均被拒绝，失败正确释放已获取读锁。所有变造与改名只发生在新私有夹具，10个夹具及硬链接保留；没有junction或删除操作。

### GPU反射、组合缓存与图像

实际GPU整组准入不预装scene/skin/post资源。拒绝Flat2D、profile/skin/shadow不匹配及非GeometryPixel变更。坏SV_TARGET1先触发作者元数据拒绝；随后原测试伪造正确作者摘要并重算包hash，使CPU预检通过，再由真实GPU反射拒绝错误输出，证明不能拿元数据当GPU准入证据。旧字节的两次变造是同一私有文件的原始测试流程，最终保留伪造版本。

四类缓存命中回调重入（关闭库、关闭renderer、再次Resolve、再次Prepare）被拒绝，随后同一库仍可正常使用。撤销授权、最终审批撤回、跨线程及Dispose后访问保持拒绝；16项有界缓存满后拒绝新元数据身份，不自动淘汰活跃借用者。pureUI不能准入High库。

12组High/Tone/Bloom组合各做确定性hash检查，合计78项字节码角色比较，确保仅GeometryPixel被High实现替换，其他阶段保持原字节。每组64×64完整RGBA图像对照独立Half→ACES/Reinhard/LinearClamp→sRGB标量计算，clear(.5,.25,.125)经Bloom预期(.6,.3,.15)，原允许最大误差1。关闭后原pipeline/post资源及API0/0断言通过。

全部图像均为空几何背景；12幅图像证明High组合保留Tone/Bloom，不证明真实阴影投射、角色动画、蒙皮数值或环境/PBR画质。animatedShadowOracle=false；无物理设备丢失、人工、0B或FPS验收。像素只在内存比较，不保存金图或宣称跨配置像素相同。

### 三产品与迁移子集

三种完整产品包先由原DeploymentManifest.Validate逐项验证。Editor、DX11 Player各复制High五文件与原完整manifest到新位置；原私有产品副本中的五个High文件被FileShare.None排他打开时，迁移库仍能独立加载，并各启动新的CPU子进程证明不依赖原位置或native/compiler/Editor模块。排他句柄随后由原finally释放。

迁移目录各只有6文件，是带原manifest的High资产子集，不是完整可运行产品；不能据此宣布产品EXE启动、安装、整个发布包迁移或宿主验收。原包、私有完整包与manifest均不变。

### 准备与审计脚本修复

首轮因准备脚本未创建私有packages.json父目录而失败，Debug/Release均未启动。首轮final **91805706B80478569C827DD5BF32D0E85468A4D8BD8417996E4296A2730D5BF0**保持失败；修复仅为新批次补建受检目录，完整旧树和已复制产物纳入前后不可变检查，不改产品/原测试/断言。

第二批Debug原测试180项通过（16.8117秒，maxError0/API0/0），但执行后审计直接比较含`/`的路由路径与含`\`的规范路径，误报Private product path differs；Release未执行。三个路径经GetFullPath均指向完全相同的预期目录。第二批final **83A6B5FE066FEC2C413F0E20BA75B7F1C31607683DB6BA3EECC3A6AF6A7FBF2F**维持失败，第三批在写入时使用规范化路径，验证时仍经过原out边界与reparse拒绝，再精确比较预期路径；不是取消路径检查。新校验及完整报告先对第二批实际结果只读复核，且第三批在原测试启动前后均检查绑定。两个失败树全部保留，重复Debug不增加入口覆盖。

### 证据与下一步

每配置输入460文件/46目录；输出163文件/54目录＝烘焙43＋43＋2、负例夹具56、两套迁移库各6、6个子日志、1份原摘要。输出10个私有夹具，1个硬链接原样保留，不是reparse点；快照0链接且不遍历链接。TEMP 0文件/3目录，0链接；无Editor日志、作者锁或用户配置访问。

原摘要SHA **9AE94E513E58AA162EB66BB9851DB0E94B0294D2C57CC7E8BAD5F65D2E80DFA3**。两配置摘要相同只证明数值与范围字段相同，原始像素没有落盘。完整历史（包括此前PostLibrary报告器失败）、固定25树/8索引、正式151文件及journal均核验未变，辅助进程0。

证据 `out/verification/m8-7/shadow-library-third`，baseline **109221570FFB418373D01223A6D1FF6855DBE4CD799F8ED8E8D25CAEFAB1887B**，final **EC94CC7897AC6F6BB06EF5E180846333C0206576698458A236230E750D8F60F7**，failure=null/protectedArtifactsUnchanged=true。累计90＋1＝**91个不同入口/config**，不是整个197入口或M8.7/M8验收。

下一步原 `ShadowScene`（120秒）：先核对Editor包High/Post/环境资产、SceneGpuFixture及原严格分配断言，再验证Off/Low/Medium/High切换、授权失败保留、运行与作者隔离和IBL/Bloom联动。尚未执行。37项延期（24项PowerShell5.1、13项原完整/混合apphost）、人工/E5-D/长稳保持；无产品/原测试修改、新构建、部署、提交推送、模型调用、密钥访问或安全策略修改，不进入M9。

## 前一批执行：后处理库只读闭包、GPU准入与Tone图像（2026-11-23）

### 原入口与结果

原 `NcmaRenderingTests.PostLibrary`：Debug **1/1，16.2783秒**，Release **1/1，15.1074秒**。两配置原摘要均为149项、maxError=0、API错误/警告0/0。

原 `--post-library-tests` 和整个入口120秒保留，私有CTest-N/JSON每配置各1绑定原197项清单。每配置149项计数检查＝109项正向＋40项预期拒绝，源码24个Pass位置、29个Bad位置按循环展开；不是149个CTest入口。原4个dotnet子进程为Editor/Player/UI烘焙及独立CPU预检，分别维持60秒期限，私有junction创建子进程维持10秒。没有缺依赖跳过、超时扩张、断言删改或独立EXE替代。

### 捕获与运行依赖

同一22048789/source6817/BBAC捕获：Rendering每配置587文件/239个实际Ncma PE配置项/runtime75；复用既有Shader.Cook图89文件/20配置项，完整17文件运行闭包单独暂存。两图构建记录均0警告/0错误，不声称本批重编译。7个原生插件与145文件支持包继续明确标注历史10AC/A1E8来源。13个直接源码/工程路径与捕获副本比对，原dotnet、cmd.exe、d3dcompiler及索引/惰性Build.bat均绑定；标记脚本未执行，支持包宿主不启动。

### 文件闭包与生命周期

Editor/Player各烘焙43个文件，其中后处理库严格26文件（24个Tone包、Bloom NPH1、索引），两者逐文件字节相同；各含5个High阴影库文件及2个中性环境文件，仅属原Cook闭包，不替代后续阴影验收。纯UI只有2个Flat2D文件，不获得后处理目录。CPU子进程验证24个Tone并确认原列举的6个原生/编译器模块与Ncma.Editor程序集未加载。

只读加载固定27文件（含manifest）、拒绝父目录移动和跨线程释放；正常关闭释放读锁，已复制包仍可读，连续8次重新打开通过。覆盖非法schema/缺失与重复项、未知JSON字段、坏hash/大小/大小写、损坏包、缺文件、8MiB+1超限、错误profile、取消、硬链接与junction等拒绝。所有负例只使用本批新建目录，原夹具和链接保留，无清理、原目录重试或权限改动。

### GPU准入与独立数值比较

整个库完成实际GPU准入，但不预装scene/post/skin资源。关闭与重入（包括最终审批回调）、撤销授权、未知id、跨线程、旧library及pureUI拒绝路径均按原断言通过，失败不发布半成品。

24个组合＝3种Tone曲线×2种Scene profile×2种shadow开关×2种skin开关；每个64×64完整RGBA图像与独立标量Half→ACES/Reinhard/LinearClamp→sRGB计算比较。固定clear(.5,.25,.125)经Bloom预期(.6,.3,.15)，允许最大字节误差1。另一个自定义BGR Tone沿同一公开准入路径比较全图；修改非Tone顶点与错误SV_TARGET1均被拒绝。合计25幅全图比较，API错误/警告0/0。

全部图像来自空几何背景；shadow/skin/environment只是包变体，不代表真实模型蒙皮、阴影投射、环境光场景或PBR画质。无实际Editor/Player宿主、物理设备丢失、人工验收、分配或FPS测量。原始像素仅在内存比对，不保存金图，不据摘要相同声称跨配置像素相同。

### 首轮报告错误与新批次

首轮Debug原测试已通过149项、maxError0/API0/0，但报告器误将输出总数写为479，导致汇总失败，Release未执行。正确推导为负例夹具376＋Editor43＋Player43＋UI2＋4个子日志与1份摘要＝469。新报告器先对旧结果只读核验，再在新目录完整重跑双配置；产品/原测试未修改。首轮final **106A3DD95C9CA98E308C9526DF6F10CD52BF0785650A61DBAD5AC50DEEB17B3C**维持失败，整个旧树（含输入、原JUnit、畸形文件及链接）纳入前后保护；重复Debug不增加覆盖名称。 首轮Debug耗时15.9764秒，不能改写为首轮整批通过。

### 证据与边界

每配置输入288文件/31目录/0链接；结果469文件/62目录/1个私有junction（不遍历），另一个硬链接按原测试验证创建、作为普通文件保留；TEMP为0文件/3目录/0链接。结果14个私有夹具、4个子日志、3套烘焙输出和原摘要全部保留。被拒绝的父目录移动不产生新位置，缺失文件负例通过同夹具内改名保留原内容，没有删除。

原摘要SHA两配置均 **C917151205E7EF796C6E4AA6BD7DF47CE54D6922FA9D4AF495D096DBBE4CB438**，只证明范围摘要相同，不包含像素数据。旧轮失败、完整历史、固定25树/8索引、正式151文件与部署journal均核验未变，辅助进程0。

本批证据 `out/verification/m8-7/post-library-second`，baseline **69E4F70E900B825E22D6C1A8C43AAD0FC66A0A4ECA86EBB95EC7FBE42E260904**，final **C56967E1815E259E5AB48E6CFCE9ABB4577B24565D7C53EBFF403B1FF47D5902**，failure=null/protectedArtifactsUnchanged=true。累计89＋1＝**90个不同入口/config**，仍不是整个197入口或M8.7/M8验收。

37项延期（PowerShell 5.1为24项、原完整/混合apphost为13项）、人工/E5-D/长稳门禁保留；M8.7/M8整体未验收，不进入M9。无产品或原测试修改、新构建、部署、提交推送、模型调用、密钥访问或安全策略修改。

### 下一步

原 `NcmaRenderingTests.ShadowLibrary`（180秒）：先核对 Shader.Cook、三个产品包的 manifest/High 库、CPU 子进程及迁移副本闭包；保留原读锁、负例和内部60秒期限，再验证 High 变体的准入、组合缓存与12幅 Tone/Bloom 图像。尚未执行。

## 前一批执行：动画、UI与Edit呈现状态保留（2026-11-23）

### 原入口与结果

原 `NcmaRenderingTests.PresentationState`：Debug **1/1，6.37963秒**，Release **1/1，5.7857秒**。保持原 `--presentation-state-tests`、整个入口120秒和全部断言；私有CTest-N/JSON各1绑定原197项清单，不跳过缺失依赖。没有产品/原测试/断言修改，没有新构建。

每配置**55项计数检查＝三种模型各14（42）＋UI 6＋Edit 7**。源码24个Pass位置展开，模型每次Draw内部也计一次；不是55个CTest入口。三次低层PlaySession不加载Behaviour，两个实际CandidatePresentation编辑器宿主不是完整ApplicationLifetime/共享运行循环；formalPlayRecovery=false。

### 动画与CPU所有权

- 模型分别为合成双骨骼四顶点网格、真实ASCII FBX、真实Binary FBX。两份文件经实际ImportKernel以30Hz加载，各从自己的片段中选一条变化较多的动画；不是遍历全部片段。SkinFixture内存规划生成NCA，metadata的占位源摘要不作为生产导入来源证明，真实文件来源由本批捕获副本/哈希绑定。
- 先提交初始姿态，推进36次再暂停，GPU顶点必须确实发生变化。原CPU动画对象转交宿主保留，拒绝提前Dispose、重复转交、旧呈现未关闭时再次借用，以及不同World借用。
- 完整关闭旧scene/target/cache/renderer后，源资产仍被CPU所有者持有，PlayStatus不变；新renderer必须不同代次。重新绑定保持同一动画对象、World、精确PlayStatus与运行检查点字节；完整视口像素、完整GPU蒙皮顶点均与同次恢复前逐字节一致。
- Step只推进一次，暂停状态保留，顶点再次变化，证明不是冻结画面。三模型均通过原API错误/警告0/0断言，正常finally清理原所有者。

这是同次恢复一致性检验，不是独立CPU数值参考、跨配置图像比较或物理设备丢失。原Draw中的WaitIdle保留，不据此得出性能/非阻塞结论；原始顶点/像素仅在内存比较，未落盘或序列化。

### UI运行态与Edit预览

UI内存包使用原ProggyClean字体、TextInput/Slider/Button。退役前一条已复制的输入提案存在；RetireGraphics后队列归零、代次递增、焦点清空。相同字节但不同对象的包不能接管原运行态，旧输入stamp被拒绝。新GPU保持同一UiRuntime、文本“Retained text”和滑块0.73，字形/控件整幅像素相同。原pureUi LiveGroups=0/API0/0通过；不是整个GPU资源归零，也没有实际游戏逻辑接收按钮动作或人工交互验收。

第一个实际Edit宿主将预览时钟推进两次0.2秒，连续恢复保留原动画对象和视口像素。创建对象后正常呈现替换过期动画，Undo/Redo保持对象增删；未等下一正常帧就再次恢复/Undo/恢复，也必须采用当前World的动画。第二个新宿主覆盖“首次恢复之前已Create+Undo、尚未转交CPU所有者”的分支，旧动画退役而非错误借出。两类过期拥有/借用对象均覆盖。

Edit比较通过内部受信Review/Rebuild驱动，字段只读观察真实owner，没有owner注入/反射清理。不是人工确认弹窗、正式Editor Play恢复或全应用故障循环。此入口单独的API0/0断言仅在三模型和pureUI分支，不能添加不存在的Editor API数值断言。

### 依赖与证据

同一22048789/source6817/BBAC捕获：Rendering图每配置587文件/239个实际Ncma PE配置项/runtime75，Gameplay图651文件/271配置项，实际Sample DLL/deps受检并暂存，不使用UiFixture替代。复用既有0警告/0错误构建记录，不宣称本批重编译。39个直接源码/资产路径匹配捕获副本，包含两份FBX和ProggyClean字体。

实际FBX SHA：ASCII **027A56DE80ABE7A6ADC873EE3B5BB306B127322EC5DBE742C284B17EC37071D9**；Binary **D30ACC615D59A2DC6C68BA6794849CD9D968B1BEB883799C66C88A90525A9287**。ProggyClean **527D2A443CE051F93F7E77B855609722B8CB220A9F104B4AA037BE5C90B71324**，Editor的系统msyh字体另行固定。7个插件、145文件支持包与根部ImportKernel仍为10AC/A1E8历史构建来源；PoseKernel使用插件目录原件，不增加旧NcmaNative或独立数值对照。惰性Build.bat未执行。

每配置输入277文件/36目录、结果14文件/30目录、TEMP 2日志/9目录，均0链接。结果为三套直接模型各2文件、一套Edit项目7文件及原摘要；UI包只驻内存。一个原空project.lock保留，两个私有Editor日志共6事件（4info、2材质槽资产警告），与GPU验证计数分开；不读取AI配置/密钥或调用模型。

两配置范围摘要SHA **C3234D44BF08AE6394DA9233EC4416B9C66B0150372522123EA24F2A4E2206CA**相同，仅说明55项范围标志一致，不证明完整图像/生成资源跨配置一致。无分配、帧率、目标机或长稳验收。

### 完整性与下一步

全部历史（含失败记录）、固定25树/8索引、正式151文件及journal保持不变，辅助进程0。正式EXE F60240AE/journal6FD35018未替换。证据 `out/verification/m8-7/presentation-state-first`：baseline **52951164C89DE1A0ED6B5E66DFACD1A49950FABBDBE4A1BCD930BF9DFA9BF182**；final **D50F031274F590F3C9580CBF31E615F76DAE685FEF11E36C7AAE1E019DEE4334**，failure=null/protectedArtifactsUnchanged=true。88＋一个新名称＝**89个不同入口/config**。

下一步原 `PostLibrary`（120秒）：先审查实际Shader.Cook/CPU子进程闭包、原内部期限，以及私有目录内的移动拒绝/junction负例和证据保留方式，再验证后处理库完整性、只读持有、GPU准入与色调映射。尚未执行，不借此运行延期整包入口。

37项延期、人工/E5-D/长稳保持，M8.7/M8未整体验收。不进入M9，不部署或提交推送，不修改安全设置。

## 前一批执行：Player同会话图形恢复（2026-11-22）

### 原入口与结果

原 `NcmaRenderingTests.PlayerGraphicsRecovery`：Debug **1/1，4.70623秒**，Release **1/1，4.60393秒**。保留原 `--player-graphics-recovery-tests`、整个入口120秒及全部断言；私有CTest-N/JSON各1绑定原197项清单，不跳过依赖。没有产品、原测试或断言修改，没有新构建。

每配置**39项计数检查＝直接PlayerPresentation 16＋成功Runner 8＋三种否决各5**；源码28个Pass位置按两次批准回调/三个否决模式展开，另有未计数的逐帧Check/Reject。五个实际隐藏Player呈现宿主，其中四个完整PlayerRunner执行；不是39个CTest入口。

### 直接呈现与完整Runner

- **直接恢复。** 合成蒙皮场景先推进36次再暂停。Step使旧审查失效；异线程重建、重复票据、准备中被捕获的Pause重入均拒绝。显式恢复保留同一CPU动画实例、World、精确PlayStatus和同次完整视口像素；原作者字节不变。
- **真实退役受阻。** 已提交帧的截图回调抛错，原设备保持活动帧。明确批准终止后，外部16×16目标仍阻挡退役；原动画/暂停状态被保留。显式释放目标后新审查重试，得到新设备与相同动画画面；Step继续一次。最后单独持有目标使终止关闭失败，禁止重新恢复，明确释放/关闭重试才完成。
- **首诊断。** 原数值诊断保持ExplicitAbandon、NativeCode=null、DeviceReason=0，跨设备代次及插件卸载仍可读取；这不是物理设备丢失证据。直接恢复的三份内存观察在原断言中验证，未单独序列化。
- **完整Runner。** 实际目录加载UiFixture.RecoveryProbe；逐帧检查同一Play引用、session/world、单调tick及私有计数的Position.X==Tick、Z==1、Scale.Y==2。外部目标阻挡第一次退役，两次受信确认保持精确PlayStatus，第二次释放后继续同一会话；正常关闭后Idle、CPU源资产解锁，累计API错误/警告0/0。
- **三类否决。** decline/throw/reenter各一次确认、一次截图故障后返回Retained，不继续呈现。随后显式AbandonFrameAndRetryShutdown只做关闭，返回Idle并释放CPU源；原ResourceMemory序列化结果不变、首数值诊断保留。

四份原PlayerReport v2均来自实际完整Runner：`runner.json` exit0/completed、tick18；Debug提交帧计数187、Release 181。三个否决报告各exit5、reason仍为通用gameplay_fault、ShutdownErrors=[presentation_shutdown_failed]，fault=null；不将该通用reason解释为脚本实际故障。负例报告tick0、renderedFrames0、API0/0是失败路径尚未汇总的默认值，不代表未发生真实Submit或图形验收通过。

原Runner目标是**18个tick，内部最多60秒**，负例各目标2tick/最多30秒；不是18帧，也没有设置60/30fps上限。外层整个入口仍120秒。没有新增目标机性能、0B或长稳验收。

### 内存诊断与边界

成功报告10条资源观察，覆盖两代renderer，含AfterGraphicsRebuild；末条AfterShutdown/NoRenderer表示宿主服务已关闭，不是进程退出或GPU物理内存归零。三个负例各3条，止于BeforeShutdown，没有伪造AfterShutdown；单独关闭重试不改写这份原报告。

正常GC下观察器原始owner分配读数：成功路径[0,384,256,256,256,256,384,256,256,0] B；各负例[0,384,256] B，两配置相同。仅观察区间，不含末尾样本分配/报告复制和序列化；不得扣除或标为0B。逻辑资源域有重叠，无总和或物理GPU内存证明，MemoryAccepted=false。

像素相等只覆盖直接暂停呈现的同次设备重建，不是完整Runner前后截图对照、独立金图或跨配置图像验收。确认由受信内部回调驱动，不是人工Windows弹窗或AI/MCP批准。没有Editor/GUI/HUD、Physics启用、独立NcmaPlayer.exe、真实设备丢失或推理服务。

### 输入、证据与下一步

同一22048789/source6817/BBAC Rendering图：每配置587文件/239个实际Ncma PE配置项/runtime75，直接包含UiFixture的8文件子集，只按原测试要求暂存dll/deps两个文件；不以Gameplay.Sample替代，不新增Player或Gameplay图构建。35个直接源码路径匹配捕获副本，实际程序集配置、系统依赖与整个输入集受检。7个原生DLL/145文件支持包仍属10AC/A1E8历史来源，不重标为当前构建；惰性Build.bat未执行。

一套合成四顶点、双骨骼、双片段SkinFixture生成NCA与metadata；直接场景3对象，Runner场景增加实际RecoveryProbe为4对象。名称model.fbx.ncmeta不表示读取真实FBX；实际NcmaAnimationKernel和DX11参与，不使用FBX导入器或独立CPU数值对照。

每配置输入273文件/31目录，结果11文件/9目录，TEMP 0文件/3目录，均0链接。结果含四份原Player报告、摘要及六个场景/资产/脚本文件；未启用Editor作者服务，因此没有project.lock或Editor日志。摘要SHA **0214469096AE38056CF8BFB454A1F7F6ADE87E06ED5FD9375122361CB8407DBE**相同仅说明39项范围摘要一致，不代表图像或完整报告跨配置相同。

完整历史链、固定25树/8索引、正式151文件及journal不变，辅助进程0。正式EXE F60240AE、journal6FD35018未替换。证据 `out/verification/m8-7/player-graphics-first`：baseline **8A7650711D83990653ECA692A06DB46BEA48BC0B0D401C2655B89B175C21DC32**；final **D156DFC0BAB49A70BA136E6EE18ECCA767E0A17A6B426357D0BE639E652551F0**，failure=null/protectedArtifactsUnchanged=true。87＋一个新名称＝**88个不同入口/config**。

下一步原 `PresentationState`（120秒）：先核对真实ASCII/Binary FBX、ImportKernel、Gameplay.Sample、UI字体与Editor依赖，再验证CPU动画/顶点/时钟、UI运行态以及Edit预览跨设备重建的所有权保留和失效边界。尚未执行。

37项延期、人工/E5-D/长稳保持，M8.7/M8尚未整体验收。不进入M9，不部署或提交推送，不修改安全设置。

## 前一批执行：运行与暂停Play的图形恢复（2026-11-22）

### 原入口与结果

原 `NcmaRenderingTests.PlayGraphicsRecovery`：Debug **1/1，3.64324秒**，Release **1/1，2.96345秒**。保持原 `--play-graphics-recovery-tests`、整个入口120秒和全部断言；私有CTest-N/JSON各1绑定原197项注册清单，不跳过依赖。没有产品、原测试或断言修改，没有新构建。

每配置29项计数检查＝运行分支12＋暂停分支16＋最终关闭1；源码16个Pass调用位置按两分支及三次确认展开。一个实际ApplicationLifetime/Editor/GUI宿主，顺序启动两个Play会话，不是29个CTest入口。

### 实际脚本、动画与恢复边界

- **真实SDK行为。** 使用 `Ncma.Gameplay.UiFixture.RecoveryProbe`，不是Sample替身。它的私有_ticks/_creates通过原生命周期方法写入Transform；两分支恢复前后均断言Position.X==Play.Tick、Position.Z==1、Scale.Y==2，验证本负载没有脚本私有进度重置或重复生命周期效果。
- **过期审查与重入。** 运行态AdvanceFrame(.005)改变精确状态；暂停态Resume/Pause之后再实际Step，使旧审查失效。pipelineFactory内部捕获了Pause拒绝，外层准备仍失败，PlayStatus和World保持；新审查显式重试后保留同一个SceneAnimationSession及精确PlayStatus（含累积时间）。
- **共享正式循环。** 真实提交后的截图回调抛错，EditorRunLoop在Run退出后调用脚本确认。运行态确认一次；暂停态因独立持有16×16GPU目标阻挡退役而确认两次，只有显式释放外部目标后才重试成功。每次确认/重试要求相同Play对象、精确Status和冻结Edit历史，固定说明包含“不重启脚本”。
- **模拟停顿与仿真。** 每次确认仅把测试时钟增加600秒，不实际等待。恢复返回4次帧尝试（包括故障帧），运行态相对首次批准时tick增量在0..4且TotalDroppedSeconds不增加；暂停态在故障与恢复呈现后完整PlayStatus完全相等。此处补充了上一批没有覆盖的活动Play计时断言，但不是逐帧精确delta记录、性能/帧率或任意负载长期验收。
- **动画和画面。** 保持原Play、World、作者文档和未变来源的编辑投影；暂停分支的新设备完整视口读回与故障帧捕获逐字节相同。运行态继续动画，不要求前后像素相等；没有跨配置图像证明、独立金图或落盘图片。随后Pause/Step只增加一个tick且脚本X与tick一致，两分支原API错误/警告0/0断言通过。
- **Stop与关闭。** 每个分支正常Stop后回到原EditState与作者字节，最终ApplicationLifetime关闭后RetainedServiceCount=0、CPU源资产不再被锁定。字段只观察真实owner，没有owner替换、反射清理、强制卸载或伪造设备丢失。

确认由受信测试回调驱动，不是人工Windows弹窗或AI/MCP审批。没有独立NcmaEngine.exe/Player进程、交互HUD或Physics验收；结果明确interactiveHud=false、physicalDeviceLoss=false、wholeStageAccepted=false。

### 依赖闭包与输入来源

使用合成SkinFixture：一个四顶点混合权重蒙皮网格、两根骨骼、两个合成片段，再加相机、灯光及RecoveryProbe对象。ModelImportPlanner将内存模型生成NCA/metadata，名称model.fbx.ncmeta不代表读取真实FBX；没有调用FBX ImportKernel或旧NcmaNative数值对照。实际 `NcmaAnimationKernel.dll` 提供姿态处理，实际DX11负责蒙皮/呈现；不是生产角色资源或独立数值金标准验收。

复用22048789/source6817/BBAC的Rendering.Tests图，每配置587文件/239个实际Ncma PE配置项/runtime75。该图本身包含UiFixture的8文件产品子集；按原测试预期只暂存其dll/deps两个文件，PE配置和哈希均核对，依赖由现有受检运行时提供。本批没有依赖或复制Gameplay.Sample，也没有新增651文件Gameplay图构建；历史既有图仍受保护。

实际UiFixture DLL：Debug **91E5986C00687A09D1BD884DABDDBF569C6847E027AE0FFC5E400EC3DD978042**，Release **8F78D911881C736806B702E6CC4A576B1DD1E4C862C8775957490035FD33B081**；deps共同 **14915DF8E419ED7752E6F4E3A163A4C9113A72C6545D69ED6529B9180ED1725C**。34个相关源码路径匹配捕获副本，实际字体msyh.ttc和系统依赖固定。7个原生DLL及145文件支持包仍属10AC/A1E8来源，不重标为当前源码构建；惰性Build.bat只作目录标记，从未执行。

每配置输入273文件/31目录、结果8文件/12目录、TEMP 1日志/7目录，均0链接。原空project.lock保持；日志3事件含2info及1条资产警告，与GPU API计数分开。本测试使用独立TEMP，不读取用户偏好、AI配置/密钥，不调用模型。

两配置原摘要SHA均为 **21BEF08B67CF35E446D6FE281A08BA5589EFB7C35D2B68F3A8C55A853978365A**，只表示29项范围摘要一致；原始tick/丢时/API/像素值未序列化，由原断言证明。没有分配、0B、帧率或长稳测量。

### 完整性与下一步

完整历史链（含失败记录）、固定25树/8索引、正式151文件及journal不变，辅助进程0。正式EXE F60240AE、journal6FD35018未替换。证据 `out/verification/m8-7/play-graphics-first`：baseline **62EE9ADDFD3E63200E01F79A4DEF126F1A485BD622B362FE8CB979DA8640360C**；final **44FDCAEAAD3B4E4B2BF4C9A37ED80AE8847B88145715AF10CE9705B1FD40C3E6**，failure=null/protectedArtifactsUnchanged=true。86＋一个新名称＝**87个不同入口/config**，精确列表见final.coverage。

下一步原 `PlayerGraphicsRecovery`（120秒）：先核对UiFixture/蒙皮动画及Player依赖，再覆盖直接PlayerPresentation恢复、完整PlayerRunner同会话恢复、拒绝/抛错/重入确认后的保留与单独关闭，以及原报告不被关闭重试改写。本批尚未执行。

37项延期、人工/E5-D/长稳保持；不代表原197项全部或M8.7/M8整阶段通过。不进入M9，不部署或提交推送，不修改安全设置。

## 前一批执行：共享编辑器恢复运行循环（2026-11-22）

### 原入口与结果

原 `NcmaRenderingTests.EditorRecoveryLoop`：Debug **1/1，3.7469秒**，Release **1/1，3.1178秒**。原 `--editor-recovery-loop-tests`、整个入口120秒和全部断言不变；私有CTest-N/JSON各1绑定原197项清单，不跳过缺失依赖。没有产品、原测试、断言修改或新构建。

每配置39项计数检查＝直接恢复13＋退役受阻后重试17＋三种拒绝策略各3。源码17个Pass位置，通过循环及三次正向确认回调展开；直接Refuse不是独立CTest用例。五个实际ApplicationLifetime/Editor/GUI宿主共享一份合成静态场景。

### 恢复与拒绝语义

- **正式共享循环。** 使用实际ApplicationLifetime与正式Editor入口也调用的EditorRunLoop。两次预热帧后，真实提交/截图回调在第3帧Present阶段抛错；确认只在Run退出后发生，应用为Failed、ShutdownAttempts=0。确认前未自动关闭或放弃活动帧，同一作者文档、运行World/current投影、历史和字节保持。
- **确认与明确重试。** 固定说明不回显测试异常中的private字符串，并说明未保存内容和丢弃图形帧的后果。普通路径确认一次；持有16×16外部目标使真实renderer退役受阻的路径确认两次，第二次必须有新审查Token、原renderer仍存活、RecoveryAttempts=1。回调显式释放该外部目标后才允许再次恢复；没有强制释放或自动批准。
- **帧预算。** 共享循环返回4次帧尝试，计入失败的第3帧和恢复后的第4/5/6帧；不是4个成功呈现帧。应用恢复Running，新设备代次不同、设备和应用FrameId均到6，原故障帧不重放。随后独立增加第7帧读回，与故障帧回调取得的完整视口像素精确相等。
- **原状态保留。** 原owner、文档、World、current投影、Undo历史和CPU资产租约保持；旧操作仍可Undo/Redo。两条正向路径保留同一个首故障对象，原DX11 API警告/错误0/0断言通过；正常应用关闭后Stopped并解锁CPU资产。
- **三种拒绝。** 没有确认回调、回调返回false、回调抛错，均不增加RecoveryAttempts、不放弃活动帧、不执行第4帧；确认调用次数分别0/1/1。原World/历史保持，应用停留Failed且LastFrameId=3。之后测试单独执行关闭尝试、显式AbandonFrameForShutdown、再次关闭，验证RetainedServiceCount=0但Failed保留；这只是关闭式清理，不是用户批准恢复，也未将负例改判为成功运行。
- 字段只读检查实际资源，无owner注入、反射清理或伪造设备丢失。确认是受信测试回调，**不是人工Windows对话框验收**，不是AI/MCP自主批准，也没有运行独立NcmaEngine.exe。

### 时钟、图像与测试边界

每次正向确认将测试时钟数值加600秒，未实际等待600秒。源码核对确认每次新的ApplicationLifetime.Run重新读取previous基线；本入口没有逐帧DeltaSeconds数值或活动Play步数/丢时断言，不能单靠此入口宣布精确仿真计时通过。结果明确playRecovery=false；后续PlayGraphicsRecovery将验证运行/暂停、tick、累积时间和脚本/动画状态。

图像只作同配置同次运行内存比较，无独立金图或落盘图片。只使用合成四对象static quad，model.fbx.ncmeta不代表真实FBX导入；Gameplay.Sample按实际程序集及依赖声明装载，夹具没有行为负载、角色动画或Physics。没有分配、帧率、长稳或物理设备丢失验收。正向路径API0/0不扩展为三条负例的独立GPU计数验收，原JSON不含API数值。

### 输入和完整性

复用22048789/source6817/BBAC Rendering.Tests图587文件/239个实际Ncma PE配置项/runtime75，及Gameplay图651文件/271配置项。实际Sample DLL/deps、GUI字体msyh.ttc、系统运行依赖和27个直接相关源码路径均绑定核对；7插件与145文件支持包仍归原10AC/A1E8来源，不重标为当前源码构建。惰性Build.bat仅是目录标记，从未执行。

每配置输入273文件/28目录、结果10文件/12目录、TEMP 5日志/15目录，均0链接，原空project.lock保留。五个日志共15事件，含10info及5条原材质槽降级资产警告，与GPU验证警告分开。smoke模式使用本批独立TEMP，无用户偏好、AI配置或密钥访问，无模型调用。

两配置schema2摘要SHA均为 **8EED872BFCA7B5C4B6CBACE03D6B5BDC19785554D3EFB08CF5E0AF39316AEC18**，仅说明范围摘要一致，不证明跨配置像素相等。完整历史链（含失败记录）、固定25树/8索引、正式151文件及journal不变，辅助进程0；正式EXE F60240AE与journal6FD35018未替换。

证据 `out/verification/m8-7/editor-recovery-loop-first`：baseline **A86394A4B1AFD9B9B8C2E73E7AF67F3D7A827595E4ED0B44DFD9DC88745720B1**，final **B2398FDCCD8E23185E68C21C2C387D8AE104540E2E2EEB0D11366A7DE20EA752**，failure=null/protectedArtifactsUnchanged=true。85＋一个新名称＝**86个不同入口/config**，精确去重列表见final.coverage。

### 下一步

原 `PlayGraphicsRecovery`（120秒）：先核对实际Gameplay.UiFixture/RecoveryProbe、合成SkinFixture及动画/姿态插件、GUI/字体/着色器依赖；再验证运行和暂停Play在正式共享循环恢复时的脚本生命周期、同一动画实例、累积时间与tick、重试及Stop返回Edit。不能复用Sample程序集代替UiFixture。本批尚未执行。

37项延期、人工/E5-D/长稳保持；不代表原197项全部或M8.7/M8整阶段通过。不进入M9、不部署、不提交推送、不修改安全设置。

## 前一批执行：编辑器同会话图形恢复（2026-11-22）

### 原入口与结果

原 `NcmaRenderingTests.EditorGraphicsRecovery`：Debug **1/1，5.07049秒**，Release **1/1，4.36718秒**。保持原 `--editor-graphics-recovery-tests`、整个入口120秒及全部断言；私有CTest-N/JSON各1项绑定原197项注册清单，不跳过缺失依赖。

每配置38项计数检查＝首个宿主25＋Edit/Play两个部分关闭宿主各5＋准备重入宿主3；源码33个Pass调用位置，Edit/Play循环多5项。四个真实隐藏Editor/GUI/DX11宿主，直接Reject不全部计数，不能当作38个CTest入口。

### 已验证行为与边界

- **精确审查与新设备。** 文档变化后的旧审查、错误线程及已消费审查重放均被拒绝。真实旧renderer关闭、新代次renderer在同一已加载插件中创建，三个原资源账本采样对应旧设备和重建后的新设备，不是三个新设备或物理显存测量。
- **编辑模型与运行投影。** Undo改变来源后，旧投影不再current，重建产生新投影；后续来源未变时保留原运行World和current投影。同一SceneDocument、EditSession、presenter、Undo/Redo、作者字节和CPU资产租约均保持，旧GPU目标/token不可再使用。原注册的profile handler直接读取新renderer，不另建命令系统。
- **Play保留。** 测试显式调用一次 `AdvanceFrame(.01)`，使旧审查失效；随后按新审查恢复时保持同一Play对象及精确Status，没有由重建操作重启或推进Play。这里记录的是一次AdvanceFrame调用，不能据此宣称发生固定仿真tick。夹具没有角色动画/游戏行为负载；完整运行/暂停动画恢复另属后续入口。
- **真实失败帧与显式终止。** 真实帧提交后截图回调抛错，原生帧仍活动；无显式放弃授权时拒绝重建。受信宿主重新取得允许放弃的审查，记录ExplicitAbandon/NativeCode=null/DeviceReason=0，再关闭旧设备并恢复相同视口像素。该诊断在后续失败、再次重建及插件关闭后仍为原复制值，不伪造物理设备丢失。
- **两类释放阻挡。** 独立持有的16×16目标阻挡renderer退役时，保留旧设备、外部目标、历史和CPU租约；显式释放该目标并重新审查后恢复，首个graphics_retirement_failed不被抹去。另在Edit、Play实际失败帧上调用原scene.Dispose，得到真正的PluginResult.Busy/Closing；宿主恢复继续关闭该owner而非读取Ready专用状态，随后新设备API0/0，业务和Play对象/状态不变。
- **准备回调重入。** pipelineFactory捕获了host.Dispose拒绝，外层重建仍失败、保留原文档/World/CPU租约并禁止继续帧；显式新审查重试关闭部分候选后恢复，graphics_preparation_failed首因保留。
- 测试用内部受信Review/Rebuild入口，不经过人工Windows弹窗，也不是MCP/AI审批。字段访问只观察实际owner，没有字段替换、反射清理或伪造原生故障。不是完整ApplicationLifetime/正式运行循环或独立EXE验收；下一批补共享循环。

### 输入、输出与证据

复用22048789/source6817/BBAC的Rendering.Tests图（587文件/239个实际Ncma PE配置项/runtime75）及Gameplay图（651文件/271配置项），本批没有产品/原测试/断言修改或新构建。实际Gameplay.Sample DLL/deps、7个原生运行DLL、145文件支持包仍按已核验来源绑定；原生/支持包来源仍为10AC/A1E8，不重新标成当前源码构建。26个直接源码路径逐一匹配捕获副本，固定实际字体msyh.ttc及系统运行依赖；惰性Build.bat标记从未执行。

一份合成四对象static quad夹具供四个宿主使用，元数据虽名model.fbx.ncmeta，但未读取真实FBX/importer/动画资产；Physics未启用。smoke模式使日志使用本批独立TEMP，不读取用户偏好、AI配置/密钥或调用模型。结果保留精确0字节project.lock，不删除锁文件。

每配置输入273文件/28目录，结果10文件/12目录，TEMP 4日志/13目录，均0链接。4个Editor日志合计9事件＝5info＋4个原 `render.asset.imported_material_slots_only` 资产警告，不等于GPU验证警告。原API0/0由断言证明，未序列化原计数；没有分配/帧率/长稳验收或独立金图。完整视口在同配置同次运行内存中比较，无落盘图片。

原schema2摘要两配置SHA均为 **5490E83FAF526716B9D0AB532C6DD95FB58AD30ACB0EC94470327C32DD79CA28**，只是38项范围摘要一致，不是跨配置像素相等证明。它明确physicalDeviceLoss=false、wholeStageAccepted=false。

完整历史链（含既有失败）、固定25树/8索引、正式151文件及journal前后不变，相关辅助进程0。正式EXE F60240AE、journal 6FD35018未替换。证据 `out/verification/m8-7/editor-graphics-first`：baseline **2DB2E0F4F68CB32BDABE27FB41181E27EA95E02C4A6C67802F6D4F5D2806E21D**；final **9EBFFFE5F7A08B15FFB5DDEBCF9E5664F816810153CBCF71A480D20B1ED724E2**，failure=null/protectedArtifactsUnchanged=true。上一批84加一个新名称＝**85个不同入口/config**，完整名称见final.coverage。

### 下一步

原 `EditorRecoveryLoop`（120秒）：绑定同样的Gameplay/GUI/字体/私有项目依赖，验证实际ApplicationLifetime与EditorRunLoop的恢复确认、拒绝/回调失败、帧预算、单调帧号和模态等待后的时钟恢复。其确认由测试回调驱动，不能当作人工Windows弹窗验收；本批尚未执行。

37项延期门禁、人工/E5-D/长稳保持；不代表原197项全部或M8.7/M8整阶段通过。不进入M9，不部署或提交推送，不修改安全设置。

## 前一批执行：资源更新与缓存所有权安全（2026-11-22）

### 原入口与结果

原 `NcmaRenderingTests.ResourceUpdateSafety`：Debug **1/1，0.72597秒**，Release **1/1，0.582248秒**。原 `--resource-update-safety-tests`、整个入口120秒和全部断言不变；私有CTest-N/JSON各1项绑定原197项注册清单，不跳过依赖。本批没有产品、原测试或断言修改，也没有新构建。

每配置34项计数检查，来源为30个Pass调用位置，加4种缓存变更循环额外3项、2次环境审批拒绝额外1项。直接Reject不全部计数，内部检查不是34个独立CTest入口。

### 验证边界

- **解析器与所有权。** Trim、Dispose、AcquireTexture、AcquireMaterial的重入即使被回调捕获，外层仍拒绝发布。材质、纹理、静态网格及环境的借用者不能直接释放缓存所有资源；跨线程拒绝不破坏原租约。纹理外部租约释放后，材质持有的依赖仍有效。解析器异常后的显式重试复用原对象。
- **不可变代次。** 同一代次不能替换材质内容；显式第2代材质产生不同像素，同时仍固定的第1代保持原64×64完整RGBA。材质集合遵循同样的回调边界，正常嵌套组合仍可使用。
- **实际原生Busy。** 真实SubmitStaticMeshes后，Trim精确遇到renderer/destroy_mesh/Busy；原对象、缓存项、GeometryBytes和LiveMeshes保持。Present后重新取得同一代次并重新绘制，完整像素与失败前相等且非空；显式帧后Trim再释放并使旧裸引用失效。不是伪造Busy或自动强制释放。
- **绑定姿态与环境。** 合成BindFixture保留数值源直至缓存退役，不涉及真实FBX或动画播放。中性HDR合成源经原生CPU cook（8/4/8/64）生成环境；初次/最终审批分别拒绝时无候选发布。GPU环境全部浮点纹素在借用者释放拒绝和命中审批拒绝后保持不变；没有将环境绑定场景，不是IBL照明画质验收。
- **释放口径。** 原断言确认缓存、环境live、材质及纹理计数归零、缓存几何字节归零，以及API警告/错误0/0。直接创建的资源仍允许正常Dispose。摘要写出时直接创建的测试mesh和viewtarget尚在using作用域，不能宣称整个renderer所有GPU资源已归零；最终作用域退出和进程成功退出单独保留。
- 只有隐藏64×64原生平台/DX11上下文；7个插件文件虽按既有配方暂存，入口只加载platform/renderer，没有GUI/Editor/Player、Gameplay.Sample、真实模型、密钥或AI配置。图像是同次运行内存比较，没有保存图片或独立金图；没有分配、帧率、长稳、实际设备丢失验收。

### 输入与完整性

复用捕获22048789/source6817/manifestBBAC的Rendering.Tests图：每配置587文件、239个实际Ncma PE配置项，runtime75文件；不是新编译。7个原生运行DLL及145文件支持包仍属原10AC/A1E8来源，不重新标为当前源码构建。15个直接相关源码路径与捕获副本逐一比对，另固定D3DCompiler和工具/包索引。惰性Build.bat只作既有私有目录标记，从未执行。

每配置输入271文件/27目录，结果1文件/2目录，TEMP 0文件/3目录，均0链接。原results.json记录cases34/API0/0/deviceLossRecovery=false/fullStageAccepted=false；两配置同摘要SHA E53AAACDC01A4A1887E96AE482CFC630FDA376D6B434C920D6AD28A521285B1D只证明摘要相等，不是跨配置图像相等证明。

前后完整历史链（含既有失败树）、固定25树/8索引、正式151文件及journal均不变，相关辅助进程0。正式EXE F60240AE、journal 6FD35018未替换。

证据：`out/verification/m8-7/resource-update-first`。baseline **5D0673DEEB8C8BE48FA02A78B1A94F9ED597649AAE381DE86D5C46FF5D57C00D**；final **93AECD2F32FA9DB6CE8798D53CFDBA63A7A65C178A2B862D346F27DFC0A82C8C**，failure=null/protectedArtifactsUnchanged=true。在上一批83个名称上新增一个，当前为**84个不同入口/config**，精确去重名称见final.coverage。

### 下一步与未验收项

下一步原 `EditorGraphicsRecovery`（120秒），先核对Gameplay.Sample、GUI/字体、shader、私有项目/用户数据闭包，再验证同会话DX11重建、文档/Undo/Play持有、真实帧失败及关闭Busy的显式审批与重试。不把显式放弃帧当作物理设备丢失，也不在本批提前运行。

37项延期门禁、人工/E5-D/长稳继续保留；本批不代表原197项全部或M8.7/M8整阶段通过。不进入M9，不部署、不提交推送，不改安全设置。

## 前一批执行：窗口表面暂停、恢复与尺寸变化（2026-11-22）

### 原入口与结果

原 `NcmaRenderingTests.WindowSurface`：Debug **1/1，2.5069秒**，Release **1/1，2.05075秒**。原 `--window-surface-tests`、整个入口120秒和全部断言不变；私有CTest-N/JSON各1项绑定原197项注册清单，不跳过缺失依赖。本批没有产品、原测试或断言修改。

每配置69项计数检查＝直接表面策略48＋实际Editor16＋Player5。源文件34个Pass调用位置，32次零尺寸循环多31项，5次Editor Draw多4项；直接Reject不全部计数，不能将内部检查当作独立CTest入口。

### 验证范围

- **共享策略与明确恢复边界。** 在64×64实际renderer上，32次零宽观察暂停展示，保持已提交尺寸，不Present或新建GPU资源；同尺寸恢复使用原代次。错误线程不能更改状态。实际resize4097返回InvalidArgument，保留64×64已提交尺寸及请求尺寸/首因；普通循环不能自动重试，活动帧恢复也拒绝。显式帧外Recover完成311×193实际resize和读回，不抹去旧故障。
- **终止代次。** 真实Submit后显式记录测试回调错误，随后Abandon使旧renderer不可恢复；关闭保留复制诊断，重新创建的renderer具有新代次。pureUi的初始化/暂停/恢复没有3D组、目标或提交帧；这不是纯2D绘制效率测试，也没有注入真实设备丢失。
- **实际Editor视口。** 合成最小化/零framebuffer状态，经实际Editor帧步骤运行，原视口对象与ImageToken不变，不增加GPU提交、Present或目标；恢复恰好继续Present，原作者文档字节不变。真实GuiSession.Draw引用旧视口，造成旧目标释放Busy，旧目标及新候选均继续持有；失败宿主不能覆盖候选或继续展示，原首因不变。正常关闭先释放GUI锁再释放两个目标，没有owner字段附着或反射恢复。
- **Player展示与输入。** 实际RuntimeSessionOwner启动Play、PlayerPresentation绑定场景，但本项没有推进仿真帧，也不是完整PlayerRunner。隐藏时强制焦点/held-W仍被抑制，截图回调不执行；同一代次恢复的完整像素与隐藏前相等。311×193真实读回尺寸与数组长度正确，原API0/0及renderer关闭后表面Closed断言通过。
- 测试辅助读取实际owner字段和传入合成WindowState；没有操作真实桌面最小化或移动到不同DPI显示器。GUI逻辑尺寸640×360、framebuffer960×540、scale1.5也是合成输入，不能当作人工DPI验收。Editor暂停时仍可执行CPU/UI逻辑，验证的是**无新增GPU帧/目标**，不是“暂停无任何工作”。

### 零分配口径

原测试在正常GC下预热32次同状态 `surface.Prepare`，然后用当前线程分配计数测量64次调用，严格断言 **0B**，两配置均通过。没有新增NoGCRegion、提高阈值、减少调用次数或改变测量区间。

仅该微区间成立：不包含构造、GUI、截图/报告数组、故障异常或完整Editor/Player循环，不能推导整个宿主0B或FPS达标。原JSON没有AllocatedBytes字段；0B来自原断言通过，不另造原始数值字段。

### 输入、输出与证据

同一捕获22048789，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；复用Rendering587文件/239个Ncma PE、运行闭包75，以及Gameplay651文件/271个PE。实际Gameplay.Sample DLL/deps副本逐项核对，没有新构建或全解决方案0/0声明。

7原生插件和145文件支持包仍10AC/A1E8来源，未冒充当前捕获产物；微软雅黑字体、运行库、D3DCompiler、图标/着色器依赖固定。22个相关源码路径与捕获字节一致，原入口SHA `E96DB61620ED9C35F0AEA6B54A4DEBA6BC38CE73A820453E08C6D48CCC269EA5`。

合成四对象静态Quad/NCA，不含真实FBX、动画或Physics求解器。Editor使用smoke私有TEMP，不读写用户偏好/布局、AI配置或密钥，没有模型调用。一个正常空资产锁哨兵保留，并严格核验精确路径、0字节和空内容SHA，不删除锁文件或跳过未知产物。

每配置输入273文件/28目录，结果10文件/12目录，TEMP 1日志/7目录，均0链接。每配置私有日志3条：2条info及1条原有imported_material_slots_only资产提示，后者不是GPU验证警告；不宣称全部日志0警告。两配置摘要SHA `53BDC5A6B78990E610749A826BAF25C57D619987DC46C507E9885E1D159DDE89`相同仅证明69项/范围标记一致；JSON不存像素/API/分配原始计数，没有保存截图、跨配置图像一致性或独立视觉参照。

证据根 `out/verification/m8-7/window-surface-first`：baseline `3AA6AE498938EBC150896EAA5A30557829AE02D297375E13929178C87619386E`；final `950916C886B0C23CDFD1399890318010C5E1341F9A45890BB66D533A71DF4613`，failure=null/protectedArtifactsUnchanged=true。保留原JUnit、完整日志、输入绑定和前后清单。全历史（含旧Editor报告器失败）、固定25树8索引、正式151文件/EXE F60240AE及journal 6FD35018未变，辅助进程0。文档更新后另存PostDocumentation完整核验，不覆盖运行final。

### 当前计数与下一步

82加一个新名称＝**83个不同入口/配置**，完整名称集合在final/post-documentation，不是197项整套通过或单次全仓冻结结论。

下一步原 `ResourceUpdateSafety`（120秒）：先核对缓存材质/纹理/网格/绑定姿态/环境依赖，再验证解析器重入、被捕获违规仍拒绝候选、借用者释放保护、native Busy退役保留及显式新旧代次图像一致性。尚未执行。

37项延期（24 PS5.1＋13全量/混合apphost）、人工/E5-D/长稳门禁保持；M8.7/M8未整体验收，不进入M9。本轮不更新正式EXE、不部署、不提交推送、不改安全策略。

## 前一批执行：完整Editor应用生命周期与失败关闭（2026-11-22）

### 原入口、第二轮结果与保留失败

原 `NcmaRenderingTests.EditorLifetime`：第二轮Debug **1/1，2.41174秒**，Release **1/1，2.23526秒**。原 `--editor-lifetime-tests`、整个入口120秒和全部断言不变；私有CTest-N/JSON各1项绑定原197项注册清单，不跳过缺失依赖。

每配置22项计数检查＝运行帧故障13项＋新宿主正常运行3项＋部分启动失败6项。20个Pass调用位置中，BusyClose辅助函数实际调用3次；直接Reject不全部计数。不是22个CTest入口。

第一轮Debug原22项已通过（2.45788秒），但新汇总器错误要求9个结果文件，漏算现有资产服务创建的空 `out/asset-authoring/project.lock`，因此汇总失败且Release未运行。原 `AssetProjectAuthoring`/WindowsAssetFile源码确认：构造时创建或打开锁文件，关闭释放句柄而不删除哨兵。没有产品缺陷修复、删除锁文件或扩大许可文件范围。

第二轮报告器严格要求**10文件、准确的一个锁文件路径、0字节与空内容SHA256 E3B0C442…B855**；先只读校验原Debug输出和JUnit，再从新目录重跑两配置。第一轮整个证据树保持不变，final `B97E4BA7FB34D5222141C40B4E66DA1DB5DA254856B13D6294D404ECA62EFC4D`仍失败，不能改判为整批通过或把两次Debug重复计数。

### 三个真实宿主的覆盖边界

1. **完整运行帧失败。** ApplicationLifetime拥有真实CandidatePresentation；截图验证回调在实际Editor GPU提交后抛错。外层记录application_frame_failed，窗口表面记录host_presentation_failed。关闭出现真正native Busy，保留整个应用服务及准确CPU资产代次锁；再次关闭仍失败，不覆盖两份首因。错误线程不能关闭/放弃帧，旧应用不能重新Run/Start或走图形恢复。
2. **显式终止关闭与新宿主。** 受信宿主内部 `AbandonFrameForShutdown` 将待提交帧置为失败且非活动状态，不Present；它不是公共Agent能力或编辑器命令。再显式Dispose按原顺序释放依赖，累计第3次关闭完成、资产锁释放，旧renderer不可访问，原主故障仍保留。另建ApplicationLifetime/Editor，运行两帧，新World身份与**同一配置内**原视口完整字节相等，API错误/警告均0；正常宿主关闭为Stopped。失败旧宿主不因此改判为正常运行。
3. **部分初始化失败。** 原可信pipelineFactory读取已拥有的RenderPipelineService，实际Configure/Submit后抛错；不是附着孤立测试owner或伪造Dispose异常。初始化主异常和native Busy同时被保留，自动清理不悄悄放弃活动帧；显式关闭再次Busy后，受信宿主终止帧、第三次关闭释放所有持有，不重新执行初始化工厂。

使用测试辅助反射读取实际renderer/surface/service等字段，但没有owner字段写入或反射恢复。三个宿主都是 `smoke=true、cpuOnly=false、preview=false` 的隐藏窗口、真实GUI/字体/DX11。项目非空，因此渲染实际合成静态场景而非无项目参考预览。

### 输入、用户数据与结果清单

- 同一捕获22048789，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。
- 复用Rendering587文件/239个Ncma PE、运行闭包75文件，以及Gameplay651文件/271个PE；实际复制 `Ncma.Gameplay.Sample.dll`/deps并由Editor加载catalog，不使用上一批Player.Tests。两套图均核对来源、完整字节及配置，**没有新构建或全解决方案编译结论**。
- 7个原生插件和145文件支持包仍10AC/A1E8来源，不冒充当前捕获产物。固定微软雅黑字体、原生直接运行库、D3DCompiler及图标/着色器资源；20个源码路径与捕获相同。原入口SHA `4041FCA8D594FD8EB744773B9E875D3A8821262CC3A6D57B256AB37F32820C74`。
- 合成四对象静态Quad/NCA，没有真实FBX/动画或Play启动；Physics配置未启用，目录中存在Physics DLL不等于启用求解器。旧NcmaNative预览入口没有被调用；没有AI推理/模型、密钥或用户配置访问。
- smoke用户数据使用本批私有TEMP下三个不同EditorRuns目录，禁用偏好和布局加载/保存。每配置三个日志共6条：3条presentation.dx11_scene、1条presentation.first_frame、2条原有imported_material_slots_only资产警告。**这两条不是GPU验证警告，也不能宣称全部日志无警告。**
- 每配置输入273文件/28目录，结果10文件/12目录＝8个场景/资产/游戏程序集夹具文件＋空资产锁哨兵＋摘要；TEMP3日志/11目录。均0链接；报告器校验实际游戏程序集副本与原图字节、准确私有日志路径及不泄漏测试私有异常文本。
- 两配置摘要SHA `43C15E1F7B148C2CE9CF6B9AE4EDACA001D5B98ED8FE6B9179E06A21E16C0578`相同，只说明22项/范围字段相同。精确视口相等与API0/0由原测试断言证明，JSON不存像素/API计数；没有保存图像、跨配置图像一致性或独立视觉参照。正常GC，没有零分配/FPS或目标机性能测量。

### 证据、计数与下一步

第二轮证据根 `out/verification/m8-7/editor-lifetime-second`：baseline `070DAE30BB8384C51194556798783544EB2D26E544E21A07338501E145EA2B71`；final `921DA557F27B6B15EF9009907C7FDA0BDDC682BD41173986568281405F4033B3`，failure=null/protectedArtifactsUnchanged=true。保留JUnit、完整日志、源/产品绑定、原报告、失败归因和前后文件清单；第一轮在 `editor-lifetime-first`，不覆盖。

全历史（含整个第一轮失败树）、固定25树8索引、正式151文件/EXE F60240AE和journal 6FD35018未变，相关辅助进程0。文档更新后再生成独立PostDocumentation完整核验回执，不改写运行final。

81加一个新名称＝**82个不同入口/配置**，完整名称集合在final/post-documentation。不是197项整套通过，也不是单次全仓冻结结论。

下一步原 `WindowSurface`（120秒）：核对共享窗口表面、GUI图像锁与Editor/Player依赖，验证最小化/零尺寸暂停、恢复与奇数尺寸、真实GUI锁下新旧候选保留、原正常GC稳态零分配断言。尚未执行；不把合成窗口状态当作人工窗口/DPI操作验收。

37项延期（24 PS5.1＋13全量/混合apphost）、人工/E5-D/长稳仍保留；M8.7/M8未整体验收，不进入M9。本轮没有产品/原测试修改、正式EXE更新、部署、提交推送或安全策略变化。

## 前一批执行：完整PlayerRunner生命周期与终止式关闭（2026-11-21）

### 原入口与结果

原 `NcmaRenderingTests.PlayerRunnerLifetime`：Debug **1/1，2.24104秒**，Release **1/1，2.07588秒**。原 `--player-runner-lifetime-tests`、整个入口120秒和全部断言不变；私有CTest-N/JSON各1项绑定原197项注册清单，不跳过缺失依赖。本批首次运行通过，没有新增产品、原测试或断言修改。

每配置46项计数检查＝Null/DX11普通Run各13项＋4种回调重入各2项＋待提交帧12项。27个Pass调用位置经循环展开；直接Reject不都计数，不将46项内部检查算作46个入口。

### 完整宿主与资源边界

- 使用真实 `Ncma.Player.Tests.dll` 中的PlayerProbe，OnDisable抛出原测试私有异常。完整Run返回exit6/runtime_shutdown_failed，runtime和Physics保留；图形模式还保留准确的CPU资产代次锁，Null无渲染资产锁但**仍加载Physics插件**。
- 未完成关闭时拒绝再次Run且不生成新报告；错误线程重试不改变状态。同owner显式RetryShutdown成功后释放整个依赖链，原报告对象与磁盘字节保持不变、无私有异常文本；随后正常Run才获得新World/session。Disposed owner不能重启。
- 四种回调控制重入（Run/Dispose/RetryShutdown/AbandonFrameAndRetryShutdown），即使回调自行捕获InvalidOperationException，也使外层Run在tick0失败；没有嵌套报告，关闭顺序仍干净。
- 完整图形Run的测试专用截图回调在真实Submit后抛错，native active-frame Busy使presentation/runtime/Physics/资产全部保留。普通RetryShutdown仍Busy；错误线程不能放弃帧。同owner公开 `AbandonFrameAndRetryShutdown` 将帧置为终止状态，**不Present**，然后正常顺序关闭；原主故障不被后续Busy替换。全新Run再创建新renderer/World并清除旧代次诊断。
- 本项没有测试专用owner字段附着或反射恢复；没有实际设备丢失、自动恢复、独立产品EXE、Editor/GUI会话或长期游玩验收。

### 十份原始报告的明确归因

| 原始结果 | 每配置份数 | 关键字段 |
| --- | ---: | --- |
| 正常运行/重启 | 3 | exit0，completed，无shutdownErrors；Null tick2，图形tick≥2/API0/0 |
| 游戏脚本关闭失败 | 2 | exit6，shutdown_failed，runtime_shutdown_failed |
| 被捕获的回调重入 | 4 | exit5，host_callback_reentry，tick0，无shutdownErrors |
| Submit后截图回调失败且关闭Busy | 1 | exit5，gameplay_fault，presentation_shutdown_failed |

十份报告均为原v2、独立session/World、同一项目，6份Null/4份DX11；默认未开启成本/内存采样。本批报告器检查原字节SHA、模块闭包及私有文本不外泄，不重写报告。七份预期故障仍是失败报告，不能作为七次正常游玩。

注意最后一份的顶层Reason仍沿用原实现通用 `gameplay_fault`，而原断言检查的首个展示诊断为 `host_presentation_failed`；本批没有修改该分类。异常发生后尚未走到最终帧计数复制，所以其序列化renderedFrames为0，API字段也保持默认0，**不能据此推断从未Submit或图形成功**。原测试通过活动帧Busy、代次/帧诊断及保留状态确认实际提交。其他普通图形运行帧数不固定，不作帧率比较。

### 输入、证据与不变性

- 同一捕获22048789，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。
- 复用Rendering图587文件/239个Ncma PE、运行闭包75文件；另核验Player图446文件/177个PE，原构建回执 `65589CA1D0F2E80DDF6EECFB3C618CF7AB38D8FF0339B23A3622602E4FBD5B31`。精确复制实际Player.Tests DLL/deps；不是Gameplay.Sample，也不执行其EXE。这里没有新构建或全解决方案0/0声明。
- 原生7插件和145文件支持包仍属于10AC/A1E8来源，未冒充新捕获产物；固定输入、原构建产品和副本均逐项校验。17个相关源码路径与捕获字节一致；原测试SHA `DC74DC5E79520B11FBFA26B604E2B73C4D386C7F53950572A206240515E1D00D`。
- 合成四对象静态Quad/NCA，没有真实FBX、动画、图像/顶点独立参照、保存截图或0B/FPS测量。正常GC、原断言不变；正式目标机性能不在本批范围。
- 每配置输入273文件/31目录，结果19文件/9目录＝10份运行报告＋8份夹具文件＋摘要；私有TEMP为0文件/3目录，均无链接。两个摘要SHA同为 `41E90CE7C397DFE93E8BBB7B575E9B1A2076E046F9E014D180A6A216CB6E9E14`，只说明46项/范围摘要相同，不代表十份动态报告、图像或性能相同。
- 新证据根：`out/verification/m8-7/player-runner-lifetime-first`。baseline `B40E1917BDF9B205639BD7D5C27BFABFB1ACA8E0A7B53B60E21A3A7CE7A0191C`；final `06B00ECE54EA7A1B22CB5B8F2FF47C48A03986D5B491C52FCBC33C7F194050AA`，failure=null/protectedArtifactsUnchanged=true；保留JUnit、完整日志、源/产品绑定、各报告SHA与输出清单。
- 全历史（包括旧汇总失败）、固定25树8索引、正式151文件和journal验前验后未变，相关辅助进程0；正式EXE仍F60240AE，journal仍6FD35018。文档更新后另执行PostDocumentation完整审计，结果独立记录，不覆盖本批final。

### 当前计数与下一步

80加一个全新名称＝**81个不同入口/配置**，完整名称集合在final及post-documentation中。不是197项整套通过，不跨批次合并成单次冻结/全回归结论。

下一步原 `EditorLifetime`（120秒）：先核对真正Gameplay.Sample、GUI/字体/图形资源和私有项目用户数据路径，再验证完整ApplicationLifetime运行帧失败及部分初始化失败、native Busy保留、主故障不变、公开终止式放弃帧/显式关闭重试与新宿主精确视口。当前尚未执行。

37项延期（24 PS5.1＋13全量/混合apphost）、人工/E5-D/长稳门禁不变；M8.7/M8未整体验收，不进入M9。没有更新正式EXE、部署、提交推送、真实模型调用、密钥/用户配置访问或安全策略修改。

## 前一批执行：蒙皮场景部分构造与关闭安全（2026-11-21）

### 原入口与结果

原 `NcmaRenderingTests.SceneConstructionSafety`：Debug **1/1，3.20134秒**，Release **1/1，3.19141秒**。原 `--scene-construction-safety-tests`、整个入口120秒和全部断言不变；私有CTest-N/JSON各1项绑定原197项注册清单，不跳过缺失依赖。本批首次完整运行即通过，没有新增产品/原测试修复。

每配置70项计数检查＝两种FBX各30项＋Player/Editor各5项。源文件14个Pass调用位置经循环展开；直接Reject/Check不都计数，不将70项内部检查当作70个CTest入口。

### 验证范围

- 原生Importer实际读取固定ASCII和Binary FBX，以30Hz复制数据并生成NCA；每套场景有两个蒙皮实例。动画owner先于Prepare，Empty阶段不能Evaluate，成功后不能重复Prepare。
- 两种FBX × 两种owner（SceneGpuResources/完整SceneRenderSession）× 三种故障＝12种部分构造场景。首个Skin已存在时，审批拒绝或回调中重新Prepare/Dispose，即使捕获InvalidOperationException也导致Failed；已取得的资源仍由原owner持有，不能覆盖或提交。
- 四条活动帧分支明确得到 `destroy_mesh/Busy`，状态转Closing并保留第一个Skin。Present结束活动帧后，显式同owner关闭及cache.Trim使Skin Meshes与cache.Count归零；无强制卸载或弱化原生帧边界。
- 新owner在错误线程Prepare被拒后仍为Empty，返回owner线程可成功准备并Submit。两种FBX分别核对原作者模型与运行检查点字节保持、Skin/Pipeline计数归零及API错误/警告0。
- 实际PlayerPresentation与CandidatePresentation分别使用两实例**合成模型**；仅向原本为空的Player `_scene` 或Editor `_pendingScene` 注入测试owner。原宿主Dispose在真实Busy处停止，保留scene及下游renderer；Present后显式重试才清空owner并卸载。两条宿主分支另有Busy检查，合计6条；不是生产反射恢复入口。
- 宿主API0/0在原断言中核对，原JSON没有API数值字段，报告不增造字段。关闭成功不扩展为驱动/整个进程内存归零。

没有运行完整PlayerRunner/Editor主循环、Gameplay.Sample、Play/Undo/Redo、用户项目保存或手工界面验收。原“fresh owner renders”只断言Submit成功，无像素读取/独立图像或顶点数值参照，不据此接受蒙皮画质。没有分配、FPS或目标机性能测量；真实Busy不是物理设备移除，deviceLossRecovery=false/fullStageAccepted=false。

### 依赖与证据

- 复用捕获22048789/source6817/manifestBBAC，5106文件受检；Rendering图每配置587文件/239个Ncma PE、runtime75文件。既有0警告/0错误回执属于复用构建，本批未重新编译产品。
- 22份源码/资产路径与捕获副本一致。两个FBX分别SHA256 `027A56DE80ABE7A6ADC873EE3B5BB306B127322EC5DBE742C284B17EC37071D9`、`D30ACC615D59A2DC6C68BA6794849CD9D968B1BEB883799C66C88A90525A9287`，从捕获副本复制。夹具AssetRecord.sourceHash仍是原固定A×64，不把它当作真实FBX源文件哈希；真实导入范围来自原LoadAndCopy路径和固定输入证据。
- 七插件DLL之外，在原生根目录单独复制并固定Import/Pose核：Debug `82EE5461/8148042E`，Release `675A7FEC/203E6D68`，完整哈希在bindings.json。原生与145文件支持包仍属历史source10AC/manifestA1E8，不改写来源；未调用旧NcmaNative入口。
- 原生运行依赖、D3DCompiler47、msyh字体、GUI/图标/Shader闭包均明确核对。测试内默认HLSL准备不等于新托管/原生产品构建；惰性Build.bat标记未执行，支持包EXE未运行。Editor为project=null/smoke=true，日志只写本批私有TEMP，不读取用户配置/密钥或调用模型。
- 每配置输入275文件/30目录；结果9文件/27目录＝4个NCA＋4个ncmeta＋1摘要；TEMP1日志/7目录；全部0重解析链接。四套数据分为两套真实导入、两套合成宿主夹具，不能将宿主两套也标作真实FBX。
- 两配置摘要SHA256均为 `B085B4DF0D7520C1AE285ECB36988FFF8942E4E1AA430B10D9D0A303DB11C010`，仅证明检查数和范围标记一致，不证明随机UUID/NCA字节或图像跨配置相等。

证据目录 `out/verification/m8-7/scene-construction-first`；baseline `96B032132FDA6A56C4D0BFE250024C1286AC9648CEAE73125DC113DB5D778310`；final `6255BD82B44CA74A52266298777AD990A1D08EFEF1B75256103B3A09A771BDFD`，failure=null/protectedArtifactsUnchanged=true。全历史（含上批两次汇总失败）、固定25目录/8索引、正式151文件及journal未变，相关helper=0。正式EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`、journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`；文档后另作完整保护复核。

79加一个新名称＝**80个不同入口/配置**，精确去重名单保留。不是197项整体通过；37项延期（24个PS5.1、13个完整/混合apphost）、人工/E5-D/长稳不变，M8.7/M8未整体验收，不进入M9。无部署、提交推送或安全策略修改。

### 下一步

原 `PlayerRunnerLifetime`（120秒）：先核对作为游戏逻辑夹具的Ncma.Player.Tests程序集/依赖与Physics原生闭包，再验证完整进程内Run的游戏逻辑关闭失败、图形/Null保留与显式RetryShutdown、回调重入、原报告不变，以及活动帧下公开终止式AbandonFrameAndRetryShutdown。该入口尚未执行，不把当前owner字段注入测试当作完整Runner通过。

## 前一批：场景资源交换与启动失败保留（2026-11-21）

### 原入口与五个子用例

原 `NcmaRenderingTests.SceneExchangeSafety`：Debug **1/1，5.58317秒**；Release **1/1，5.72631秒**。原 `--scene-exchange-safety-tests`、整个入口120秒和全部断言不变，私有CTest-N/JSON各1项绑定原197项清单，不跳过缺失依赖。

| 顺序子用例 | 每配置计数检查 | Pass调用位置＋循环额外次数 |
| --- | --- | --- |
| 环境交换 | 21 | 19＋2 |
| 环境启动 | 15 | 14＋1 |
| 环境启动宿主 | 17 | 9＋8 |
| 管线启动 | 22 | 15＋7 |
| 后处理交换 | 17 | 13＋4 |
| 合计 | **92** | **70＋22** |

五份原始JSON和五条终止摘要分别核对，不只依赖最后一个子用例；直接Reject/Check不都计入这92项，不将内部检查数量当作CTest入口数。宿主两组的API0/0由原断言保证，未伪造其JSON中不存在的API字段。

### 验证边界

- 环境交换准备失败叠加真实 `destroy_scene_pipeline/Busy`，原安装与失败候选同时保留；停止Submit/Prepare/Refresh，仍保留原Plan。活动帧拒绝恢复且不调用审批；拒绝、错误线程和被捕获的重入拒绝均不丢失所有权。
- 显式批准的帧外恢复先释放两个管线代次，再重新准备；同次运行内完整64×64 RGBA和运行模型检查点还原，原几何/材质/纹理代次不重新上传。普通场景升级环境失败时，新的环境GPU租约与CPU资产pin保持可达，旧Off选择不被提前发布。
- 关闭失败转为close-only，不能以Recover恢复运行；Present结束活动帧后显式关闭重试，按依赖顺序释放。没有自动强制卸载、吞掉Busy或放宽审批。
- EnvironmentPreflight空owner先于可失败工作存在；拒绝、重入、线程和帧边界受检。失败保留完整绑定/GPU/资产，健康新owner可正常准备；Off不查询可选环境API、不分配环境资源或调用审批。
- 普通Player公开启动路径的资产代次不匹配会保留Failed owner并拒绝覆盖。另有三条环境owner槽（Player、Editor、Editor Play）和两条管线owner槽（Player、Editor）使用**测试专用空字段注入**；原宿主Dispose在真实Busy处停止，保留owner及下游renderer，显式重试后清空并卸载。不是完整PlayerRunner/Editor主循环或真实Play会话恢复。
- 无后处理的启动探针覆盖两种阴影变体、创建前后被捕获的重入、错误线程和活动帧拒绝；创建后的审批/退休双失败仍保留探针，关闭前不允许新工作。
- 实际Bloom交换失败保留旧binding及失败候选，显式恢复排空Post绑定/目标后恢复原图；普通及自定义startup两条路径都验证探针保留、关闭重试和新owner准备。
- 原作者模型及运行检查点在明确断言边界保持；这不等于完整Undo/Redo历史、用户项目保存或任意C#沙箱验收。资源归零只指原断言中的具体资源计数，不泛化为驱动/整个进程内存归零。

### 图像、宿主及输入来源

真实DX11；静态四顶点网格、两个网格对象、材质/NCA由夹具生成，包含真实中性环境CPU烘焙与Bloom。元数据名称含model.fbx，但**没有读取或导入真实FBX**，没有姿态核/动画采样/Gameplay.Sample。图像在同次运行内完整字节比较，没有落盘图像、独立渲染参照或跨配置图像一致性证明。

实际进程内PlayerPresentation及CandidatePresentation.Start/Dispose使用当前托管图；Editor以project=null/smoke=true启动，读取固定msyh.ttc字体、GUI、图标和已准备Shader资产，并在本批私有TEMP中创建三个日志。不读取用户AI配置/密钥，不调用模型，不执行支持包中的apphost。启动的ReferencePreview不能当作目标项目或手工界面验收。

复用捕获22048789/source6817/manifestBBAC：5106文件受检，Rendering图每配置587文件/239个Ncma PE，runtime75文件。23份相关源码与字体/D3DCompiler47单独固定；历史七原生DLL及145文件默认支持包仍属source10AC/manifestA1E8。测试内默认HLSL/Bloom编译和环境烘焙不是新托管/原生产品构建；惰性Build.bat标记未执行。

每配置私有输入271文件/27目录；结果31文件/44目录＝5摘要＋五套静态夹具及三套环境资产；TEMP3日志/11目录；全部0重解析链接。对应原始摘要SHA相同只证明检查计数与范围字段一致，随机资产/路径及图像不因此成为跨配置等价证据。

本项无分配/FPS/目标机性能测量，deviceLossRecovery=false/fullStageAccepted=false；真实Busy并非物理设备移除。

### 汇总脚本失败与最终证据

第一轮Debug原92项通过（5.64643秒），随后汇总脚本的子用例定义被JUnit数组同名变量覆盖，final `50C8395C89B50D4A1CC259BEAFE08D01BE2DD5416308731B78DDB5447BBDA196` 保持失败，Release未执行。第二轮Debug再次通过（5.66491秒），汇总中一处旧JUnit变量引用未同步改名，final `C74CC7DFA0E15F84F0330BFE53847B2FB11ECD305AC31AF1B2D91232321B1EF5` 保持失败，Release仍未执行。两轮不是引擎断言失败，也不改写为完整批次通过。

第三轮仅修复验证变量，并先对前两轮真实输出只读执行完整JUnit→五份报告路径。新目录 `out/verification/m8-7/scene-exchange-third` 重新运行双配置；前两轮整个目录被纳入受检保护，产品/原测试/断言/超时/GC策略均未修改。

第三轮baseline `F60414BBC1371787325630EA432CBC0E68530EB9C69425D4454CF21F6C00CED9`；final `515C6CEFEA491DFD8F819FE86F848BB4CC0A535C232DA062529829682C3F4F97`，failure=null/protectedArtifactsUnchanged=true。全历史、两轮失败证据、固定25目录/8索引、正式151文件及journal不变，相关helper=0。正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。文档更新后另作完整保护复核，原回执保持不变。

78加一个此前未计入名称＝**79个不同入口/配置**，重复Debug不增加覆盖数；精确名单保留。不是197项整体通过。37项延期（24个PS5.1、13个完整/混合apphost）、人工/E5-D/长稳保留；M8.7/M8未整体验收，不进入M9，无部署/Git写入/用户配置密钥读取/模型调用/安全策略修改。

### 下一步

原 `SceneConstructionSafety`（120秒）：先绑定两种ASCII/Binary FBX、原生Import/Pose核及宿主GUI/Shader依赖，再验证多实例构造中拒绝或重入、真实destroy_mesh/Busy、部分构造owner保留和显式关闭顺序。此项未在本批运行，不能从当前静态夹具推断蒙皮构造或独立apphost验收。

## 前一批：场景候选替换安全（2026-11-21）

### 原入口与结果

原 `NcmaRenderingTests.SceneCandidateSafety`：Debug **1/1，1.03604秒**，Release **1/1，0.853122秒**，各35项计数检查。原 `--scene-candidate-safety-tests`、120秒与全部断言不变；两个私有CTest-N/JSON各1项绑定原197项注册清单，不跳过缺失依赖。

35项＝20个Pass调用位置＋构图8次循环额外7项＋Tone/完整着色器3次循环额外4项＋后处理3次循环额外4项。另有未单独计入的直接Reject，不将内部检查数量当作CTest入口数。源码、原测试、断言及GC策略均未修改。

### 验证的替换边界

- 构图Build内关闭自身被拒；随后8种动作（关闭、重新Configure、Submit、配置后处理、替换Tone/完整着色器/环境着色器、配置环境）即使捕获InvalidOperationException，也必须使当前候选作废。旧Plan引用与原GPU输出完整字节保持。
- 回调直接抛错后，显式有效曝光2配置确实改变输出，恢复原曝光后完整图像还原；不通过自动重试掩盖失败。
- 错误目标尺寸、在原lease中改变阴影分配被拒且不增加原管线创建计数；独立新建256阴影分辨率的完整lease允许并保持空场景输出。
- 错误线程在构造时Build调用前被拒；owner构图回调中的跨线程关闭拒绝不污染owner准备状态。活动帧也在用户Build前拒绝准备，没有把跨线程失败误当成合法owner重入。
- Tone与完整着色器组的三种修改回调拒绝后，已安装合同与像素保持；显式有效替换随后成功。环境着色器和环境Off绑定的回调不能关闭目标scene，显式批准重试恢复。
- 实际Bloom设置Levels2/Threshold0/Intensity1使图像变化。三种动作分别作用于禁用审批及program审批，拒绝后PostProcess引用、Publication计数和旧像素保持；合法禁用还原原图。
- 末尾原断言核对Scene Pipelines=0、Post Bindings=0、Post ResidentBytes=0、Targets=0及API错误/警告0。仅是这些明确计数，不扩展为驱动/整个进程内存归零。
- 这是受信C#回调的所有权约束测试，不是任意C#沙箱、AI远程授权或人工审批验收。

### 图像和宿主范围

真实DX11隐藏64×64窗口；每次Draw提交的geometry/caster列表为空，验证清屏、曝光、着色器合同与后处理管线。原16,384B RGBA在**同一次运行内**完整比较，合法曝光/Bloom变更提供非空效应对照，不是独立渲染参照、模型/PBR场景正确性或代表性游戏画面验收。

没有落盘图像，两配置仅各生成一份results.json。两份摘要SHA256均为 `D5927F38768F5776FC04C7EE13AFE682457B8E5DEED5EDE42A1EBAEC1A4A5669`，只证明35/0/0及范围标记等摘要字节一致，**不能推导跨配置图像相同**。

只加载Platform/Renderer；默认Tone、完整/环境着色器源来自原生模块，官方Bloom按原测试编译并安装。D3DCompiler47固定哈希；测试内HLSL编译不算新托管/原生产品构建。环境用Off/null绑定，未覆盖HDR环境资产烘焙。没有FBX、动画采样、游戏逻辑、World/作者模型历史验证、GUI字体、Editor/Player会话、独立apphost或模型服务调用；支持包仅作为私有输入闭包存在，未执行其中EXE。

本项没有分配、GPU时间或帧率测量，不能宣称0B或目标机性能通过。deviceLossRecovery=false/fullStageAccepted=false；没有物理设备移除。

### 输入、证据与保护

- 复用捕获 `22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`、manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`，5106文件完整核对并持有输入句柄。
- 原Rendering图各587文件/239个实际Ncma PE，runtime75文件；16份相关源码与D3DCompiler47单独固定。既有0警告/0错误回执属于复用构建，本批没有重新编译产品。
- 七原生DLL及145文件默认支持包仍属历史source10AC/manifestA1E8，不改写来源；惰性Build.bat marker不执行，不使用整条Build脚本。
- 每配置私有输入271文件/27目录，输出1JSON/2目录，TEMP0文件/3目录，全部0重解析链接。完整输入、输出和原JUnit/日志均受检保留。
- 全历史证据、固定25目录/8索引、正式151文件及journal不变；相关helper=0。正式EXE SHA256 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

证据目录 `out/verification/m8-7/scene-candidate-first`；baseline `CDB12BFE8BDDD9F3D156DBC31AC652A839136F1E658B897C2832C5E086CA76AB`；final `9E3ADA3D874BA79AF0D94687B7AF9E14C6E32692690575D10480F6533606A86D`，failure=null/protectedArtifactsUnchanged=true。文档更新后另作完整保护复核，不修改旧回执。

77加一个此前未计入名称＝**78个不同入口/配置**，精确列表保留。不是197项整体通过，37项延期（24个PS5.1、13个完整/混合apphost）及人工/E5-D/长稳保持；M8.7/M8未整体验收，不进入M9。无部署、Git写入、用户配置/密钥读取、模型调用或安全策略修改。

### 下一步

原 `SceneExchangeSafety`（120秒）。先完整核对其顺序执行的五个子用例：环境交换、环境启动、环境启动宿主、管线启动、后处理交换，以及真实进程内宿主/资产/Shader/字体依赖；不能只看最后一个子用例。随后验证真实Busy时原安装与失败候选共同保留、提交停止、显式恢复/关闭重试及释放顺序。该路线仍不等于物理设备丢失或独立apphost验收。

## 前一批：资源账本、内存观测与报告序列化（2026-11-21）

### 原入口结果

| 原入口 | Debug | Release | 每配置计数检查 |
| --- | --- | --- | --- |
| `NcmaRenderingTests.ResourceLedger` | 1/1，0.956483秒 | 1/1，0.766173秒 | 37 |
| `NcmaRenderingTests.RendererMemory` | 1/1，0.441201秒 | 1/1，0.400190秒 | 9 |
| `NcmaRenderingTests.MemoryOperationCosts` | 1/1，0.590342秒 | 1/1，0.506921秒 | 64 |
| `NcmaRenderingTests.ReportSerialization` | 1/1，0.363052秒 | 1/1，0.359339秒 | 24 |

Debug、Release各4/4，各134项计数检查。原selector、60秒/入口与全部断言不变；八个私有CTest-N/JSON各1项，绑定原197项注册清单。缺失依赖不跳过，不调用整条Build.ps1/Build.bat，无新构建或产品/原测试/阈值修改。

计数口径：ResourceLedger的22个调用位置展开两个8次循环，再计一次显式Reject，共37；RendererMemory本分支9（不含额外未计数Reject）；成本8轮×7共同检查＋4个LiveDx11嵌套副本检查＋4个总账检查＝64；序列化1个生成writer＋4×3字节/写入/已有文件检查＋2个默认字段＋5个Editor格式＋3个非有限数＋1个预算检查＝24。内部检查数不等于CTest入口数。

### 资源与内存状态

- 真实DX11隐藏64×64窗口，原query22/v1、24B表和152B快照、短缓冲不写、null/无效句柄、线程归属检查通过。观察器不提交GPU帧、不惰性绑定未使用的八类资源API。
- 五份逻辑账本：空、八域有资源、退役后空、新纯UI代次空、新纯UI图像。原副本修改隔离、同代次/新代次身份和释放检查保持。
- 八域实测逻辑字节在两配置一致，顺序为Meshes **216**、Skin **12,583,464**、TexturesMaterialsTargets **32,772**、ScenePipelines **49,560**、Environments **10,208**、UiImagesLists **4**、UiTargets **4,096**、PostBindings **76,176**。这些域有重叠，特别是Mesh/Skin，**禁止相加为VRAM**；TotalBytes=null，PhysicalGpuMemoryAvailable/CompleteNativeMemoryCoverage/MemoryAccepted均false。
- 合成蒙皮、纹理/目标、Scene pipeline、CPU环境烘焙、Bloom着色器编译和绑定均为原夹具真实路径。没有FBX导入、动画采样、游戏逻辑、GUI字体、Editor/Player会话、独立apphost或模型服务调用。
- RendererMemory按原顺序记录NoRenderer / Available / ReadFailed / NoRenderer；Available的纯UI逻辑图像恰4B，已关闭renderer得到ObjectDisposedException且Ledger=null，不能冒充成功0B。原副本嵌套数组隔离通过。
- 有界前缀观察35次，保留序号1..32、遗漏3，CompleteRawCoverage=false；未采样后缀不补造数据。实际“不支持原生query”的另一个分支本轮**未执行**，不从序列化合成Unsupported状态推导原生兼容通过。
- 退役后的逻辑资源归零不证明驱动、着色器、交换链、分配器或整个进程内存归零；不是内存泄漏/峰值/物理显存验收。

### 136条操作成本：保留实际分配

每配置8轮，每轮17个不重叠调用区间：构造2项、Observe8项、Capture2项、JSON3项、输出2项。共136条完成记录、8份memory-fragment、16行Editor JSON，顺序/唯一性/文件字节数全部对上；无替换样本。正常GC，不使用NoGCRegion、强制回收或背景分配扣减。

| 范围 | Debug raw owner分配 | Release raw owner分配 |
| --- | ---: | ---: |
| 首轮NoRenderer的17调用之和 | 785,568B | 745,200B |
| 后续NoRenderer每轮（1..3） | 41,296B | 41,296B |
| LiveDx11每轮（4..7） | 51,480B | 51,480B |
| 全部136个调用区间之和 | 1,115,376B | 1,075,008B |

对应136区间的Wall时间之和为215.5132/170.2857ms，首轮144.2972/112.5266ms；仅为观察值，没有通过性能门限的含义。全部原始行、GC前后计数与AllocationReadingValid字段保留，本次观察到无负分配读数、无区间GC计数变化；这不证明整个过程无GC，也不是GC暂停时间测量。

每个区间包含被调用API返回对象/数组的创建，JSON和输出单独记账；委托准备、采集器记录/list/report自身、区间外操作不计入，输出成本还受stdout接收端影响。因此不是整测试进程、整个宿主、冷启动或渲染热路径的0B/耗时口径。

**NoRenderer仅表示向资源观察器传null**：实际DX11设备及4B逻辑图像早已创建，在所有8轮保持。四种checkpoint名称只是本夹具的调用标签，不代表经历真实产品启动/退出；AfterShutdown标签不等于进程退出。进程工作集/Private/OS峰值包含运行时和观察开销，原GC数据为非原子顺序读取，不推算native-only内存。8份文件仅为Player内存片段，不是完整PlayerReport或真实Player会话报告。

### 报告字节契约

四份文件 `default-off / all-diagnostics / unknown-enums / bounded-prefix.json` 均是**合成schema1报告**，不是四次宿主运行。原反射writer仅作为独立测试参照，生成writer输出、实际Write/Flush落盘与参照UTF8逐字节一致；已有文件再次写入被拒且原字节不变。

默认诊断字段缺席，原null/字符串枚举/Unicode转义保留；完整诊断、未知枚举数值、极值、32项有界前缀/33总观察/1遗漏均按原契约输出。Editor内层PascalCase/数字枚举和Player camelCase/字符串枚举分别比较，不强行统一格式。NaN/±Infinity与原1MiB预算拒绝发生在输出前，精确文件集4项证明没有额外部分文件。传入历史报告文件的可选分支本轮未执行；合成exitCode=1/失败字段不是此次CTest失败。

### 输入保护与交付

- 复用捕获 `22048789b7394dfd9ae8232aa1fee297`：source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`、manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`，5106捕获文件核对并持有输入句柄。
- 原Rendering图每配置587文件/239个实际Ncma PE，runtime75文件；0警告/0错误属于复用构建回执，不宣称本轮重新编译。21份相关源码与D3DCompiler47单独固定哈希。
- 七原生DLL及145文件支持包仍属于历史source10AC/manifestA1E8，未改写来源。支持包只是受检夹具闭包，不执行其中EXE；序列化入口不加载原生插件，另三项实际DX11。
- 每入口私有输入271文件27目录；结果依次1/1/9/4文件、各2目录。TEMP全0文件，前三入口各3目录，序列化1目录；全部0重解析链接。
- 全历史证据、固定25目录/8索引、正式151文件和journal均未变化，末尾相关helper=0。正式EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

证据：`out/verification/m8-7/resource-memory-first`。baseline SHA256 `050712BE0423F191F7A7D588C1BEBBC3FF58B7A56E78B9A9F601A4AE046E0ADF`；final `17F5DC3AC23FECBB9FBE2F8C0461966B286558B7DFD1AA2D0190C0F63D6988AB`，failure=null/protectedArtifactsUnchanged=true。八条原JUnit、LastTest、原报告、绑定与文件清单保留，文档更新后另生成保护复核回执。

73加四个新名称＝**77个不同入口/配置**，精确列表保存，不重复增加旧已通过名称。不是197项整体通过；37项延期（24个PS5.1、13个完整/混合apphost）、人工/E5-D/长稳保持，M8.7/M8未验收，不进入M9。

下一步原 `SceneCandidateSafety`（120秒）：先核对原生与Shader闭包，再验证构图/着色器/后处理审批回调的重入拒绝、吞掉拒绝异常后候选仍无效、旧计划及GPU像素保留、显式有效重试和资源释放。不是物理设备丢失验收。

本批无部署、Git写入、模型调用、密钥/用户配置读取或安全策略修改。

## 前一批：GPU故障诊断与分域计时（2026-11-21）

### 原入口与终态

| 原入口 | Debug | Release | 每配置计数检查 |
| --- | --- | --- | --- |
| `NcmaRenderingTests.GpuDiagnostics` | 1/1，0.710105秒 | 1/1，0.537293秒 | 15 |
| `NcmaRenderingTests.GpuTiming` | 1/1，0.566909秒 | 1/1，0.522951秒 | 24 |
| `NcmaRenderingTests.GpuWorkTiming` | 1/1，0.589054秒 | 1/1，0.580846秒 | 21 |

合计Debug、Release各3/3、各60项计数检查。原selector、60秒/入口与全部断言保持，六个私有CTest-N/JSON均只有对应1项，绑定原197项注册清单；未跳过缺依赖入口。直接Reject/Check不是全部进入计数，不把内部检查数量冒充CTest入口数量。

辅助Run模板在**执行前静态解析**发现字符串替换拼接错误，修正后四个辅助脚本解析全部通过，未触发产品或测试失败；执行后脚本哈希固定。没有产品/测试断言/阈值/GC策略修改，无新构建。

### 故障、身份及生命周期

- 真实DX11隐藏64×64窗口，仅加载Platform/Renderer。ABI query18/v1的首次故障、query19主计时、query20工作域及query21快照原契约保留。
- 显式Abandon得到frame53首条故障；后续故障不覆盖首条记录，独立宿主frame61使用不同renderer generation。两份副本均保留到原生关闭/卸载后，NativeCode为null、DeviceReason为0，私有异常文本不泄露。**没有物理设备移除试验**。
- 主域复制样本OriginFrame57/Sequence2，蒙皮OriginFrame11/Sequence1，UI OriginFrame21/Sequence2/ContentRevision7；对应ObservedFrame均等于来源帧，State=Valid、SkippedSamples=0。UI非零资源句柄与蒙皮0资源字段语义保持，不把UI租约/主Present当作新的离屏生产。
- 当帧未解析、上一条已解析、资源退役、重建新代次和无工作状态分别按原断言处理；新设备Unavailable不伪造0毫秒成功值。退役后的历史解析副本仍保留。
- 蒙皮模型是内存构造的4顶点、2三角形、2骨骼数据及预制palette，不经过FBX导入/动画采样/游戏逻辑。纯UI原生路径不等于Dear ImGui；不加载GUI字体，也不运行Editor/Player会话或独立apphost。支持包只是原夹具目录闭包，并未执行其中EXE。
- 原验证含UI像素一致、API错误/警告为0、资源释放与副本隔离断言；不是整图独立参照或人工交互验收。

### 零分配和GPU时间口径

正常GC，保留原32次预热迭代及四个独立测量区间：

| 测量区间 | 实际API读取次数/配置 | 原断言 |
| --- | --- | --- |
| 主域 `ReadGpuTiming` | 128 | 0B |
| 主域 `ReadGpuTimingSnapshot` | 128 | 0B |
| Skin/UI两个工作域 `ReadGpuWorkTiming` | 256 | 0B |
| Skin/UI两个工作域快照 | 256 | 0B |

合计768次读取/配置，四区间全部通过。JSON中的 `warmAllocation` / `allocated` 原始值为0；两个快照区间由原测试严格0B断言证明，原JSON未单独记录其字节字段，辅助回执明确标记此区别。无NoGCRegion、强制GC或扣减背景分配。

原WaitIdle/readback在这些读取区间之外。这是已解析诊断读路径的分配验证，**不是无等待实时渲染、整宿主0B、全帧GPU时间或FPS**。原报告明确wholeFrameTiming=false/fullPerformanceAccepted=false。保留的单样本毫秒仅供诊断：

| 域 | Debug ms | Release ms | 来源帧/序列 |
| --- | --- | --- | --- |
| Main | 0.015360 | 0.015584 | 57/2 |
| Skin | 0.005728 | 0.006016 | 11/1 |
| UI | 0.008256 | 0.008576 | 21/2 |

跨域样本来源帧不同，禁止相加、折算FPS或作为E5-D目标硬件通过依据；没有平均/分位数/长稳结论。

### 构建与文件保护

- 复用捕获 `22048789b7394dfd9ae8232aa1fee297`：source SHA256 `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`、manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；5106文件捕获完整核对并持有输入句柄。
- 原Rendering双配置图各587文件，239个Ncma PE实际配置核对，runtime各75文件；原构建0警告/0错误回执是历史复用，**本批0次构建**。
- 七个原生DLL与145文件默认支持包仍属历史source10AC/manifestA1E8，未重新盖成当前托管来源；D3DCompiler47和18份相关源码均有单独哈希。惰性marker Build.bat从未执行，不调用整条Build脚本。
- 每条入口私有输入271文件/27目录，结果1个JSON/2目录，TEMP0文件/3目录，全部0重解析链接。六组都核对完整输入及输出文件集/字节，而非只检查EXE。
- 全部既有证据、固定25目录/8索引、正式151文件与journal保持；末尾相关helper=0。正式EXE SHA256 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

证据目录：`out/verification/m8-7/gpu-timing-first`。baseline SHA256 `3387BBF794C3E0CD7A25B272B093AAF6C0FABCFF4ACEDC19820ADDC99B7BAC6A`；final `090DC1266A706C9941A0D7C0B1A9D468584A2FB4108D26B08BBEBB275D060F2A`，failure=null/protectedArtifactsUnchanged=true。六条原JUnit、日志、输入绑定、原报告和输出清单均保留；文档更新后另生成post-documentation保护复核。

### 累计范围及下一步

先前70个不同入口加三个此前未执行名称＝**73个不同入口/配置**，Debug/Release精确名称列表随final保存，不误加重复入口或将旧来源全部回归算为当前通过。不是197项全通过，37项延期（24个PS5.1、13个完整/混合apphost）、人工/E5-D/长稳仍保留，M8.7/M8未整体验收，不进入M9。

下一步原 `ResourceLedger / RendererMemory / MemoryOperationCosts / ReportSerialization`，各60秒。已只读审阅四份原夹具：八域逻辑资源存在重叠，不可加总为VRAM；缺renderer/不支持/读取失败不等于零；32项前缀必须保留遗漏计数；8轮×17操作=136条成本记录包括返回对象分配，不能宣称全路径0B；序列化比较独立旧writer精确UTF8字节并拒绝已有文件、非有限数及超预算部分输出。下轮仍先绑定依赖和隔离路径再执行，不擅自替换正式EXE或提交推送。

本批无部署、Git写入、模型调用、密钥/用户配置读取或安全策略修改。

## 前一批：宿主成本观测与恢复（2026-11-21）

### 原入口与结果

原 `NcmaRenderingTests.PresentationCosts`：Debug **1/1，8.25192秒**，Release **1/1，8.18537秒**。原 `--presentation-cost-tests`、90秒与全部断言不变，私有CTest-N/JSON各1项绑定原197清单，不跳过缺失依赖。

每配置113项主检查＝68个main计数位置＋14次第二种Editor模式＋7次额外Editor pump＋16个窗口位置＋8次窗口循环展开；GPU快照账本另34项（7正例、27拒绝）。直接Reject/Check并非都进入主计数，实际只有2个CTest入口。两种配置的原始控制台、JUnit、报告与文件哈希均保留，产品和原测试源码未修改。

### 实际覆盖

- 进程内Player/Editor/Null和真实DX11/GUI；不启动独立产品EXE，不替代延期apphost。每配置9份Player schema v2报告：8个exit0、1个预期取消exit130，API/报告/关闭错误均0；Null恰3ticks/0帧/0模块，默认模式无成本观测字段。
- Player窗口/无边框模式的请求、初始/最后实际像素及Present次数一致记账。两配置Windowed请求1920×1080，实际**1920×1061**，明确标记不匹配，不能声称1080输出已达成；853×479窗口实测一致。BorderlessPixels实测精确1920×1080与853×479，原Platform1.2版本/非法尺寸/资源释放检查保留；没有推断差异的DPI或系统原因。
- 原30fps准入节流保证相邻准入时间不小于对应时间戳间隔，不等于物理显示30fps；Player取消在等待中产生1帧/0tick、2条循环记录，最后Stopped且无准入时间，原断言确认输入仅一次。
- Editor CPU与DX11各4次循环，分别0/4次Present；每份启动报告24阶段，每次呈现调用13阶段，各8次调用。阶段WallTicks与raw owner allocation精确加总至对应调用，不把嵌套阶段或CPU/GPU时间重复累加。
- 两份ncloop各header＋4samples＋sealed；逐样本与宿主循环报告对照，并要求宿主Stream为completed/CompleteRawCoverage/Written4，不能只看sealed就声称刷新关闭成功。
- GUI真实字体图集1024×2048、A8格式：DX11首次准备恰上传2,097,152B，CPU上传0；CPU Editor仍创建GUI并加载插件模块，不混同Player Null。显式重建后GUI身份更换，回到未准备，再仅准备一次。
- 缺失插件启动保留不完整阶段且不伪造后续窗口工作；受信捕获回调注入故障保留失败行且没有伪造Present。显式图形恢复保持像素，Editor Play/Pause/Step/Reload/Stop保留编辑字节并正确撤销旧会话样本。不是物理设备丢失、人工交互或图像独立参照验收。

### 分配与性能边界

原正常GC下32次预热＋128次观察器Begin/End调用**严格0B**，观察器不额外绘制/上传/创建3D资源；未使用NoGCRegion或修改阈值。完整宿主不是0B：

| 4次Editor循环的owner分配 | Debug | Release |
| --- | ---: | ---: |
| CPU | 238,696B | 239,952B |
| DX11 | 381,144B | 381,784B |

启动CPU为5,309,768/5,442,656B、DX11为12,361,192/12,088,072B，均为观察值而非门限。分账包含各自定义范围内的JIT/IO/观察开销，不覆盖进程/CLR入口前、调用外间隙或关闭；GUI创建阶段不是独占字体时间。GPU账本验证缺失/重复/冲突/序列空洞与窗口外来源，绝不将延迟历史样本算为完整当前GPU帧或由此推导目标机FPS。E5-D保持未验收。

### 来源、保护和证据

同一捕获 `22048789b7394dfd9ae8232aa1fee297` / source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。复用受检Rendering587文件/239实际PE和Gameplay651文件/271实际PE双配置构建，原0警告0错误；本轮无新构建。7原生DLL、145文件支持包保持10AC/A1E8历史来源，实际字体msyh哈希固定，不改写来源或发布包。

每配置输入273文件/28目录，结果36文件/18目录（其中顶层23份报告/流），TEMP3日志/13目录，无重解析点。全部受保护历史/固定25树8索引/正式151文件/journal保持，0残留helper；初期只读命令拼写/路径检查错误不属于产品失败，未改变任何产品或断言。

- 证据：`out/verification/m8-7/presentation-costs-first`；baseline SHA256 `F15D7270942AD06103EA6D266A489CFDBC572D6B2618A32E5722C5BD1FF58CDC`。
- final SHA256 `669CE77B9E787548CB8F45E1BD7ACE4217650B1238DBEB98E3AE7326304635AC`，`failure=null / protectedArtifactsUnchanged=true`；bindings/JUnit/原日志/详细结果/输入输出快照完整。
- 正式EXE SHA256 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。无部署、Git、真实模型、密钥访问或安全设置变更。

### 下一步

69加一个真正新名称＝**70个不同入口/config**，精确名称列表入bindings/final/post；不是整个197清单完成。下一步原 `GpuDiagnostics / GpuTiming / GpuWorkTiming` 三入口（各60秒）：先核对合成模型/原生闭包及间接范围，再做首次故障复制、主提交/蒙皮/UI计时身份、Current/LastResolved历史与退役、原128/256次零分配读取。不得放宽时间/断言或声称物理设备故障/完整游戏性能通过。

37项延期（24项PowerShell 5.1、13项独立/混合apphost）、人工/E5-D/长稳不变，M8.7/M8未整体验收，不进入M9。

## 前一批：四档3D成本与图像联合验证（2026-11-21）

### 原入口与实际结果

原 `NcmaRenderingTests.SceneCostJointOff / Low / Medium / High`，Debug **4/4**、Release **4/4**。原 `--scene-cost-joint-tests`、每项180秒、质量参数与全部断言保持；每项私有CTest-N/JSON精确1项，绑定原197清单，无缺失依赖跳过。

| 画质 | Debug（秒） | Release（秒） | 原报告计数检查/配置 | 整图比较/配置 |
| --- | ---: | ---: | ---: | ---: |
| Off | 12.7628 | 6.95958 | 806 | 180 |
| Low | 12.8756 | 7.34438 | 860 | 180 |
| Medium | 12.7721 | 7.37203 | 860 | 180 |
| High | 15.2595 | 9.54248 | 920 | 180 |

每配置报告合计3,446项计数检查；32次成本采样中的许多直接 `Check` 未进入该计数，不能将它称为全部断言数量。实际执行8个入口，而不是6,892个CTest。

### 图像与真实资产闭包

- 原3个FBX经受检导入器生成3个NCA并重开；ASCII5片段、binary4片段各取起点/半程/终点/终点前，共36组四权重CPU/GPU顶点与蒙皮阴影/IBL比较。顶点最大误差 `1.430511474609375e-6`（原≤1e-4），继承图像最大误差1（原≤3）。
- 静态FBX加9个动画标签，共10标签×2尺寸（256×256、255×193）×3管线（默认、几何阶段定制、完整定制）×3曝光（0.25/1/4）＝180整图/入口，全部最大通道误差1≤3；15项Half传输检查保留。
- High必须实际绑定指定像素着色器，不能仅凭画质名称通过；Bloom/IBL/阴影效果、默认与定制精确图像一致、拒绝候选后保留原发布均通过。
- 独立Bloom/Half/Tone/UI参照的输入是实测HDR，**不是独立全着色参照**。每入口保留70PNG、3NCA、2JSON共75文件；每轮导入生成不同clip UUID，未声明跨配置所有PNG文件名/哈希相同。

### 两类热态区间与busy口径

两类区间均使用原正常GC与严格0B，没有引入NoGCRegion、调整阈值或重试样本：

1. 每入口60组×16次原Submit尝试，共960次；全部窗口0B。Debug四档busy均0；Release Off有9次、High有1次，Low/Medium为0。
2. 每入口60组×32次完整Skin上传/派发＋scene＋Bloom＋direct HUD＋Present＋观察尝试，共1,920次；全窗口及逐帧owner-thread计数均0B。Debug Low提交1,919/busy1，其余三档1,920/0；Release High提交1,883/busy37，其余三档1,920/0。8入口合计15,360次尝试、15,322次提交、38次busy，未伪造成渲染帧。

每组先8次预热、一次区间外WaitIdle；区间内无等待/回读/准备/JSON。姿态和palette预计算，**不包含动画采样、游戏逻辑、启动、输入或资产准备**；零分配仅指所测owner线程区间，不是全引擎0B。busy无Main/Present/HUD/蒙皮/几何/阴影提交，原计数断言保留；热态不重传不可变资产、不增加驻留或发布，资源回收/API0错误0警告通过。不得用短窗口耗时反推实际游戏FPS或E5-D验收。

### GPU观察与归因

每个32次窗口保留六槽Main/MainResolved/Skin/SkinResolved/Ui/UiResolved及设备代、源帧、状态；原1,920帧明细保存在各入口原始JSON，辅助报告按槽/状态/归因/是否在窗口内汇总。每入口MainResolved有60条窗口外观测；SkinResolved有53或54条窗口外观测。它们是记录数而非去重GPU查询数；不得将预热/诊断旧帧算作当前负载，也不把Main与Skin等区间相加为整帧GPU成本。direct HUD未伪造离屏UI生产计时，静态场景未伪造Skin负载；异步Pending/无效不当作有效耗时，仍不声明完整GPU覆盖。

### 来源、完整性与证据

- 捕获 `22048789b7394dfd9ae8232aa1fee297` / source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。复用原Rendering构建，每配置587文件/239实际Ncma PE；原构建0警告0错误，不冒充本轮全解决方案重编译。
- 7原生插件、2根目录导入/姿态内核及145文件支持包保持历史10AC/A1E8来源；逐项哈希、实际PE配置、系统运行库/D3DCompiler47受检。支持包仅作输入，不运行独立Editor/Player EXE，也未重新发布或改写来源。测试内受信着色器/环境烘焙不是新产品构建。
- 每入口私有输入276文件/30目录、结果75文件/2目录、TEMP0文件/3目录，无重解析点；8项目录相互独立。输入/输出/先前历史、固定25树8索引、正式151文件及journal终检保持，0残留测试helper。
- `out/verification/m8-7/scene-cost-joint-first/baseline.json` SHA256：`A1F0D5A3BBF4F7F7E3A5AEA99C88C242714B4CA331AD84162A93E0F428DC51D4`。
- `final.json` SHA256：`D1B9934BC9866055E7AC7D20A333460C09638FCA8DE9057F0A51A65C9722C961`，`failure=null / protectedArtifactsUnchanged=true`；每项bindings、JUnit、原始控制台/报告及文件哈希留存。沙箱只读CIM查询曾拒绝访问，未修改安全策略；受批 runner 的最终进程核对成功。
- 正式EXE SHA256 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。本轮无产品/原测试修改，无新构建、部署、Git、模型/密钥调用或安全设置变更。

### 去重与下一步

上轮65加4个真正新名称＝**69个不同入口/配置**，bindings/final/post保留完整名称，不使用历史重复重测的错误累计值。下一步原 `NcmaRenderingTests.PresentationCosts`（90秒）：绑定Gameplay.Sample/GUI字体/原生闭包，验证进程内Player/Editor/Null、窗口尺寸、30fps准入节流、启动/循环/阶段分账、故障/图形恢复以及GPU快照账本；已定位直接辅助方法，执行前继续核对实际输入与完整间接范围。不把进程内验证替代独立apphost门禁，不把观察器自身0B泛化为整个宿主0B。

37项延期（24项PowerShell 5.1、13项独立/混合apphost）、人工/E5-D/长稳保持；本轮不是目标机性能验收，M8.7/M8未整体验收，不进入M9。

## 前一批：纯2D大UI成本与图像联合验证（2026-11-20）

### 原入口与结果

原 `NcmaRenderingTests.UiCostJoint`，Debug **1/1，0.999166秒**；Release **1/1，0.734161秒**。原 `--ui-cost-joint-tests`、90秒与全部断言保持，私有CTest-N/JSON各1项绑定原197清单，无缺失依赖跳过。产品和测试源码未修改，无新构建。

每配置**95项检查**：11个源码检查点展开为冷启动1＋29次重绘各2项上传/批次检查＋相同值1＋24次脏准备分配＋6组完整图像＋静态Prepare1＋末尾资源/纯2D/API/释放4。不是95个CTest入口。

### 图像、更新和分配

3,075元素＝3,072个矩形＋根＋滑块＋图像，真实DX11纯2D，无字体或GUI宿主。`initial / slider / hidden / dirty-final / dpi2 / restored` 六组实际图像逐通道对比独立整数网格参照，最大误差均**0**（原允许≤1）；512×400与DPI2的1024×800输出均正确。每配置12份RGBA，各组实际/预期以及跨配置对应哈希一致；恢复尺寸后与dirty-final字节相同。

| 测量范围 | Debug | Release | 原判定与限制 |
| --- | --- | --- | --- |
| 冷Create分配 | 6,677,960B | 6,602,128B | <12MiB；包含默认着色器准备，不是通用UI预算 |
| 冷Create时间 | 230.498ms | 219.7499ms | 仅本机观测，无目标性能阈值 |
| 32次预热后256次不变Prepare | 0B / 0.0796ms | 0B / 0.0476ms | 原严格0B、无新增准备/上传/提交；正常GC |
| 24次脏更新单次Prepare | 每次40B | 每次40B | 原≤64B，未减除；不是0B |
| 24次脏更新内提交测量 | 每次0B | 每次0B | Submit＋Present的owner-thread窗口，不包含前面的Prepare |
| 整个24次更新循环 | 38,712B / 127.7627ms | 38,712B / 45.7656ms | 含测试记录、Present与回收，不能称全路径零分配 |

脏更新每次完整上传959,400字节，滑块首次从0到0.5时为959,712字节；每次保持两个相邻有序批次（白色纹理与图像），相同值不重绘。当前**不是局部脏上传实现**。UI驻留959,408字节，Dispose后Images/Lists/ResidentBytes均0；原纯2D断言确认未创建3D管线、皮肤网格、环境、Post程序或场景目标，API警告/错误0。这里的0B均限定原owner-thread测量区间，不扩大到整个引擎/所有线程。

### GPU采样边界

每配置29份提交成本报告为v2且Completed。Main当前槽27条Pending、2条Valid；MainResolved共29条Valid记录，其中slider/host3来自诊断帧2，dpi2/host32来自诊断帧31。原 `gpuSourceIncludesReadback` 只描述Main当前槽；本轮辅助记录另外对Main/MainResolved/Skin/SkinResolved/Ui/UiResolved全部槽保留来源，避免将延迟诊断样本当成本窗口。Skin与离屏Ui槽均Unavailable，不虚构纯2D直接HUD的离屏成本。

诊断回读在成本窗口之外，但延迟GPU结果仍可能来自诊断帧；不能把29条快照相加、当作29个独立帧或计算整游戏GPU/FPS结论。原 `fullPerformanceAccepted=false`、`partialDirtyUploadImplemented=false` 保持，不是E5-D目标机、人工或长稳验收。

### 来源、完整性与证据

同一22048789/source6817/manifestBBAC捕获，复用Rendering587文件/239实际Ncma PE配置项和75文件运行库；原0警告/错误构建回执保留，不冒充本轮新构建。七个native DLL与145文件支持包保持历史10AC/A1E8，不重标来源；支持包复制不等于Editor/Player执行。默认UI着色器来自原生内嵌源码，在冷Create时经原受信编译路径准备，D3DCompiler47文件哈希独立钉住；没有Build脚本、独立产品EXE、模型/Python、用户配置或密钥访问。

每配置私有输入271文件/27目录，结果13文件/2目录（原报告＋12RGBA），TEMP0文件/3目录，0reparse。全部历史成功/失败证据、固定25树/8索引和正式151文件复核不变，相关辅助残留0，无权限/安全策略变更、部署/提交/推送。

- 根目录：`out/verification/m8-7/ui-cost-joint-first`。
- 基线SHA：`D970045FFA8CBBA7615D80BA3F8AD22EF491C8553F11DB6C285EED3D5D19B893`。
- 最终SHA：`9EA2BE3C02123BED6A3F3B65B31B4A5EBEFD646EE5799960C2CEC8DACF9B5BB3`，failure=null、protectedArtifactsUnchanged=true。
- `run-{Debug|Release}/result.json`保留95项依据、30个准备观察/1个汇总、6组图像哈希与逐槽GPU来源；原报告/JUnit/完整日志及全部输入输出均绑定哈希。`post-documentation.json`登记文档后完整复核。
- 正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

当前上轮64个不同入口加新UiCostJoint＝**65/config**，bindings/final/post均有精确名称清单；不是历史重复重测误计的65。下一步原 `SceneCostJointOff / Low / Medium / High` 四入口（各180秒）：先审实际FBX/导入器/着色器/环境闭包及间接宿主边界，再做三管线×四档阴影、图像与32次完整热态Skin+场景+Bloom+HUD+Present＋观察循环严格0B，区分busy与延迟GPU；姿态已预计算，不是实际游戏更新/动画采样性能。37项延期（24项PS5.1、13项独立/混合apphost）、人工/E5-D/长稳保持，M8.7/M8未整体验收，不进入M9。

## 前一批：源码 HUD 准备与发布（2026-11-20）

### 原入口与结果

原 `NcmaRenderingTests.SceneUiPublication` 双配置各1/1通过：Debug **3.05101秒**，Release **2.58228秒**。保留 `--scene-ui-publication-tests`、原120秒及全部断言；私有CTest-N/JSON各1项，精确绑定原197项清单。缺失依赖不跳过，不替代已经通过的Products.NonApphost补充入口。

每配置**26项原检查**＝22个源码字面标签＋Play/Stop三轮产生的4次额外检查；原控制台、报告及JUnit一致。测试验证真实进程内Editor／Player／Null，不是独立产品EXE或人工工具栏操作。

### 实际覆盖与边界

- 项目默认蓝色UI为代1；准备红色UI生成不可变代2包，但不会自动切换当前HUD。显式发布通过原场景命令，只产生一条历史记录，Undo恢复默认、Redo恢复发布画面；显式Off与Undo也恢复精确原像素。
- 显式图形重建保留同一作者、准备、发布服务及历史参与者，重建前后画面相同，原发布Undo/Redo继续有效；不是实际设备丢失测试。
- 16帧不变UI复用缓存，无额外上传、目标生产或租约；缺失包的受限负例清除旧HUD，Undo恢复；三轮Play/Stop保持选中的UI代。本入口不测分配量/帧率，不宣称0B或目标性能。
- 原 `SceneDocumentFiles.Save` 在新随机夹具内保存场景选择，项目默认仍为代1，保存场景精确引用代2的路径、文档ID及内容哈希；未重试、改写或重新归因历史失败场景。准备包、历史发布和场景保存仍是三种独立操作，不新增安装/写源权限。
- 作者UI文件以FileShare.None排他锁定时，Player、Null和新Editor均从运行包/保存场景读取所选UI。Gameplay.Sample DLL/deps作为原闭包精确复制；本夹具无行为脚本挂载，不借此宣称游戏脚本语义验收。

各配置两份schemaVersion=2的Player报告均exit0、2tick、API警告/错误/报告/关闭错误0。图形Player为Debug8帧、Release10帧；Null精确0帧/0模块，保持CPU路径。唯一落盘图 `published-editor.rgba` 各955,056字节，跨配置SHA均 `5F2AC19AAC6901354AFCCE890F5E6318A719FBF0BFB6A3865178C395C439924A`；Player像素断言在内存执行，不虚称额外图像文件或独立整图参照。

### 依赖、辅助失败与完整性

复用22048789/source6817/manifestBBAC捕获：Rendering完整图587文件/239实际Ncma PE配置项，Gameplay图651文件/271项；运行库75文件，Gameplay.Sample DLL/deps按原目录布局复制。原0警告/错误构建回执保持，本轮新构建0、产品/原断言改动0。7个native DLL与145文件支持包仍为历史10AC/A1E8，未重标为当前发布；系统msyh只读钉住，无独立apphost、模型/Python、密钥或用户配置访问。

首轮 `scene-ui-publication-first` 的Debug原测试1/1、26项检查、3.07873秒通过，但辅助脚本将JUnit的 `testsuite` 误写为 `testspute`，随后中断，Release未执行。首轮final SHA `7C027D52FC9BD5AD8995D514970235FDDF6A188C6ED22E0BACB88BD5ABBC73EB` 保持失败，不改写为成功；全部脚本、结果与输入原样保护。只在新 `scene-ui-publication-second` 修正读取字段，并重新执行两种配置；未提高超时或调整产品断言。

每配置私有输入273文件/28目录，结果17文件/15目录，TEMP2日志/9目录，0reparse。全部历史成功/失败证据（含首轮）、固定25树/8索引和正式151文件复核不变，相关辅助进程0。正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。没有权限/安全策略变更、部署、提交或推送。

### 证据、去重与下一步

- 根目录：`out/verification/m8-7/scene-ui-publication-second`；首轮独立保留。
- 基线SHA：`E56AF35DE76168823FFD067C14982C838739319E2C1CB8609AE6D3035DE7DFFA`。
- 最终SHA：`106C3F790AB47288B6936DBE1C042D0E2C11FA63233023942CDC2B6EDB2558AE`，failure=null、protectedArtifactsUnchanged=true。
- `run-{Debug|Release}/bindings.json`、`result.json`、`outputs.json`保留原入口、来源、26项展开依据、Player报告、包/图像/日志/JUnit哈希和全量输入输出。`post-documentation.json`登记文档后的完整复核。
- 沿用上轮统计更正附录 `3E08744F5BEDF1021F30288FA33D9734708073A7FA2739B1F5D2715F6591990F` 的63名称，拒绝重复后加入本入口，现为**64个不同入口/配置**；bindings/final/post均保留完整64名称。首轮重跑只计一次，历史错误的64/65不复用。

下一步原 `UiCostJoint`（90秒）：纯2D 3,075元素、独立整数网格全图参照、正常GC下256次热态Prepare严格0B、24次脏更新完整列表上传、DPI缩放及资源释放；先核对输入和诊断回读/GPU延迟样本归因，保持原阈值。该入口不是部分脏上传或E5-D目标机性能验收。37项延期（24项PS5.1、13项独立/混合apphost）、人工/E5-D/长稳保持，M8.7/M8未整体验收，不进入M9。

## 前一批：源码 HUD 交互与覆盖统计更正（2026-11-20）

### 原入口与结果

原 `NcmaRenderingTests.SceneUiInteraction` 双配置各1/1通过，Debug **3.9227秒**、Release **3.53757秒**。保留 `--scene-ui-interaction-tests`、原120秒和全部断言；私有CTest-N/JSON各1项，绑定原197清单，缺失依赖不跳过。不是迁移交互、独立apphost或Products补充入口。

每配置**97项检查**，42个不同源码标签展开：5项启动边界＋20次Player输入状态检查＋14项Player结果检查＋1项Editor路由一致性＋3项首次Text所有权检查＋三轮各18项Editor检查。辅助汇总逐标签核对重复次数，原控制台/报告/JUnit一致；不是97个CTest入口。

### 实际覆盖与限制

- 原公共SDK测试脚本HudProbe通过固定步消费按钮/Space、文本和滑块动作；物理鼠标/Space边沿被UI消费，不产生重复游戏动作，OnCreate/显示更新不接收泄漏UI事件。
- Player暂停/单步、失焦、最小化、零尺寸framebuffer以及图形重建均撤销旧的待处理输入；新输入恢复后只生效一次。图形重建保留原运行实例、文本A、滑块0.5、游戏时钟与重建前完整像素。
- Editor三轮Play各创建独立UI运行实例；点击/Space/文本到C#，Edit模型/UI字节不变。重建保持原Play、历史和HUD实例，恢复后像素逐字节相同；暂停/最小化/零尺寸/脚本重载撤销旧提案，Stop恢复原Edit画面、释放Play目标/租约。共享Text仅惰性创建1个context，活字体时关闭及更换插件根均拒绝。
- 默认无可信路由的Editor/Null在启动前拒绝；显式路由下Null保持CPU路径，图形Player加载原Platform/Renderer/Text。字体和合成模型源文件在宿主运行期间排他锁定，运行项目消费UI/场景包及测试脚本DLL，不读取原作者资源。合成Quad/NCA不是真实FBX导入验收。

每配置3份v2 Player报告完整：默认Null预期exit7，空session、0tick/0帧/0模块；授权Null exit0、精确2tick、0帧/模块；图形Player exit0、2帧，Debug3tick、Release2tick，符合原≥2tick而非强制固定帧步数。三份报告均API警告/错误、报告错误和关闭错误0。

每配置4份RGBA：3张Editor图各955,056字节，哈希均 `BDC1A571A6FF59DC3D58B1CC4B901DD2919A3AA217E1BBC49619622722591AF0`；Player图3,686,400字节，哈希 `D03A20960DB8A70109DC3E090A31DCBCEE14ED8A7FAAF6FE9954CBE6E6C50998`。对应文件跨配置相同。原恢复前后逐字节比较在测试内执行，并非全部中间帧都另存了文件。

输入通过原生产消费方法/受信验证入口注入，不是人工OS点击；显式RebuildGraphics不是实际GPU设备丢失。无分配量/帧率测量，不宣称0B、目标机性能、长稳或完整D3/人工验收。

### 来源和完整性

复用22048789/source6817/manifestBBAC的完整Rendering图587文件/239实际Ncma PE配置项，含UiFixture；运行库闭包75文件，另外将UiFixture DLL/deps放到原测试规定的私有路径。既有构建0警告/错误回执保留，本轮新构建0，无产品/原断言改动。

捕获ProggyClean SHA527D2A44...与Editor实际系统msyh分别钉住；七个native DLL和145文件Editor支持包保持历史10AC/A1E8来源，不重标为当前发布包。没有执行独立Editor/Player EXE、Build脚本、模型/Python或读取用户配置/密钥。

每配置私有输入274文件/36目录，结果19文件/15目录，TEMP1日志/7目录，0reparse。历史成功/失败证据、固定25树/8索引、正式151文件全量复核不变，相关辅助残留0；无权限/安全策略变更、部署/提交/推送。

正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

### 累计入口数更正（只改统计，不改旧证据）

本轮复核发现最新SceneUiHosts.NonApphost、SceneUiSurfaces均已在render-baseline-second执行，重跑不能新增不同入口。独立附录从29个选定当前源码批次的成功回执/单入口JUnit逐名取证，再与原197清单核对：每配置66条成功执行记录、**63个不同名称**，Debug/Release名称集合一致。

重复3项为KernelReferenceCapture、SceneUiHosts.NonApphost、SceneUiSurfaces；Kernel此前计数已扣除，后两项误加。因此上一轮64应为62，本轮新增SceneUiInteraction后应为63，而不是运行脚本继承写出的65。旧Player第二轮成功保留，台账选用第三轮同名两入口，不重复计数。

所有历史final/post及本轮已执行脚本/回执原样保留，其错误计数字段不再作为当前口径。`entry-count-reconciliation.json`仅覆盖统计，`handoff.json`绑定文档后审计与更正结果，后续应沿用63；不改判任何失败、延期或整阶段验收。

### 证据与下一步

- 根目录：`out/verification/m8-7/scene-ui-interaction-first`。
- 基线SHA：`905275472C8F60AFB1E0215759D2CFCD224A831B30B5DB24CEB1EDD48C47199B`。
- 最终SHA：`25C4FE2A42F74873BAA3C3665CB46C4C99BDA9D8F90CA92318B1C3BEEDB3BCE3`，failure=null、protectedArtifactsUnchanged=true；其中65是待更正原计数。
- 去重附录SHA：`3E08744F5BEDF1021F30288FA33D9734708073A7FA2739B1F5D2715F6591990F`，保留逐入口来源/哈希及重复批次；无新测试执行。
- `run-{Debug|Release}/result.json`保留97项标签频次、Player报告、RGBA和JUnit/日志哈希。`post-documentation.json`完成文档后完整核验；`handoff.json`作为本轮更正后交接回执。

下一步原 `SceneUiPublication`（120秒）：核对Gameplay.Sample/UI准备发布服务与运行包，验证准备不改变HUD、一次历史事务、Undo/Redo/Off、无效依赖清除旧画面、保存后Player/Null/Editor重开。已通过的Products.NonApphost不重复计为新入口。37项延期门禁（24项PS5.1、13项独立/混合apphost）、人工/E5-D/长稳均保持，M8.7/M8未整体验收，不进入M9。

## 前一批：透明 HUD 表面与 GUI 合成（2026-11-20）

### 原入口与结果

原 `NcmaRenderingTests.SceneUiSurfaces` 双配置通过，保留 `--scene-ui-surface-tests`、原60秒及所有断言。私有CTest-N/JSON各1项，精确绑定原197项清单；未跳过缺失依赖。未执行完整Build.ps1/Build.bat、独立产品EXE或迁移宿主。

| 配置 | 原入口 | 耗时 | 原检查数 | 正向 / 预期拒绝 |
| --- | --- | --- | --- | --- |
| Debug | 1/1通过 | 0.732854秒 | 24 | 10 / 14 |
| Release | 1/1通过 | 0.559434秒 | 24 | 10 / 14 |

24是原源码计数，不是24个CTest/CaseHarness用例。源码的Pass/Reject定义与调用展开、原控制台、原报告及JUnit均核对；未放宽类型、像素阈值或超时。

### 功能与像素证据

- 实际Platform/Renderer/GUI、128×128隐藏窗口和pureUi路径；不创建3D参考组。无字体HUD不加载Text，GUI使用原嵌入默认字体，无外部字体读取，ini/log文件名均为null。
- 未准备/未生产/零帧、错误线程、重复获取、租约期间Prepare、GUI仍持有时Release/Dispose等14项原拒绝通过，失败关闭不提前卸载依赖。
- 预乘Alpha缓存表面叠加蓝底正确；后续普通GUI恢复原straight-alpha混合，未覆盖区域仍透明或保持蓝色。
- 33帧循环中的后32帧无额外UI上传/表面生产；组件标志变更、直接视口缩放使旧表面与捕获失效。重建96×80目标后尺寸正确且只有1个目标；显式Dispose后Targets/Leases=0，LiveGroups=0，API警告/错误0。

两配置原始像素完全相同，辅助汇总按原通道断言和容差再次检查，没有新增更宽容差：

| 原采样点 | 实测RGBA | 原验收要点 |
| --- | --- | --- |
| 透明表面中心 | 127, 0, 0, 127 | R/A距128≤1，G/B=0 |
| 表面合成蓝底 | 127, 0, 128, 255 | R/B距128≤1，G=0 |
| 随后的普通GUI | 0, 128, 127, 255 | R=0，G距128≤1，B距127≤1 |
| 未覆盖透明区域 | 0, 0, 0, 0 | A=0 |
| 未覆盖蓝底 | 0, 0, 255, 255 | B=255 |

这是原选定像素检查，不是逐像素整图独立数值参照。每配置4文件：两份128×128 RGBA各65,536字节、pixel.json和surface-results.json，对应配置间SHA相同。透明图SHA `F49311602C5F05F4EE73A67D01B3B921C19F06EE2A22D677DA01629DC3B55A45`；合成图SHA `D16A62167FC8F522C150A5FE57B5D17EABD18D5B7DB9DB644727D40ABE34813B`。

本入口**没有分配量、CPU/GPU性能或帧率测量**；32帧缓存复用不代表0B，也不构成E5-D/目标机验收。wholeD3Accepted/formalEditorHudAccepted仍false，无人工交互验收。

### 来源、完整性与边界

复用捕获22048789/source6817/manifestBBAC的Rendering图587文件/239实际Ncma PE配置项；完整字节/配置再次核对，运行库闭包75文件。原构建回执 `39153C62...` 的0警告/错误保持原意，本轮新构建0，无产品/原测试/断言修改。

七个原生DLL及145文件Editor支持资产包仍为历史10AC/A1E8来源，源目录/包完整集合与字节受检；只做私有复制，不重标为当前源码发布包。为保持既有输入闭包而暂存Editor包，不表示本入口运行Editor或消费全部包资产；未加载Gameplay/Player/AI/Python。Build.bat只是未执行的定位标记。

每配置输入271文件/27目录，结果4文件/2目录，TEMP0文件/3目录，均0reparse。全部历史成功/失败证据、固定25树/8索引、正式151文件完整核验不变，相关辅助残留0。无ACL/MIC/策略修改、模型调用、用户配置/密钥访问、部署/提交/推送。

正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

### 证据与下一步

- 根目录：`out/verification/m8-7/scene-ui-surfaces-first`。
- 基线SHA：`C474A4D0BD727C252A35E3CB3DE18B7B256D12B843E7811FAB30F6FCDCB68569`。
- 最终SHA：`91F621772E20731C796973FC50F21A478D042A63D6848DAA663A546C295A5488`，failure=null、protectedArtifactsUnchanged=true。
- 两配置原报告SHA均 `26DE0D9E9249566FFCC8F6B5224772DF28B2A1AF4ABCD2EE7E117540A9795DF7`；报告内容没有配置/时间，配置由bindings、实际PE检查和各JUnit证明。
- `run-{Debug|Release}/result.json`记录实际像素、全部输出SHA、JUnit与日志SHA；文档后核验单独保存为 `post-documentation.json`。

当前累计**64个不同入口/配置**，不是全部197项或M8.7/M8整体验收。下一步 `SceneUiInteraction` 原120秒：先审查Gameplay.UiFixture构建、字体、运行UI/场景包，再验证源码Player/Editor的按钮/键盘/文本/滑块到C#逻辑、Edit/Play隔离、取消输入及图形恢复。该入口不是迁移交互/apphost验证，后者不隐式恢复。24项PowerShell5.1、13项独立/混合apphost继续延期，人工/E5-D/长稳保持未验收，不进入M9。

## 前一批：场景 UI 宿主补充验证（2026-11-20）

### 入口、结果与延期边界

运行已登记的 `NcmaRenderingTests.SceneUiHosts.NonApphost`，不是原完整SceneUiHosts，也不是sourceOnly替代入口。命令保留显式 `--non-apphost-tests SceneUiHosts --scene-ui-host-tests`、原180秒、子探针90秒和原补充标签；私有CTest-N/JSON各1项，绑定原197项清单。缺少依赖不跳过。

| 配置 | 补充入口 | 耗时 | 保留检查 | 源码/迁移探针 | Player报告 | RGBA文件 |
| --- | --- | --- | --- | --- | --- | --- |
| Debug | 1/1通过 | 11.5074秒 | 586 | 3 / 3 | 34 | 8 |
| Release | 1/1通过 | 10.8559秒 | 586 | 3 / 3 | 34 | 8 |

586＝406外层检查（313条产品复制路径＋93项其他检查）＋源码/迁移两轮各90项（Player23、Null16、Editor51）；不是586个CTest/CaseHarness用例。两个分区回执均exit0、originalSuiteAccepted=false，以下边界各出现且只出现一次：`ui-host.editor`、`ui-host.null`、`ui-host.player`，状态均为 `deferred(user)`，没有对应apphost输出文件。**这三项延期不算通过，原完整入口及37项总延期门禁状态不变。**

迁移子进程仍执行原dotnet隔离加载探针，Player／Null／Editor分别23/23/29个产品程序集，路径与精确manifest哈希匹配，没有产品程序集回退到工作区。它不等于独立NcmaEngine.exe/NcmaPlayer.exe启动或部署验收。

### 保留功能检查

- HUD包身份、复制所有权、线程/释放边界、截断/尾字节/40个头字段损坏、资源元数据、预算、路径/大小写、外部哈希与代次拒绝保持。测试内新建的硬链接负例按原合同拒绝，固定源数据未动。
- 实际纯2D 256×128输出检查显示域矩形颜色、RGBA图像和供给字体字形；无字体路径不探测Text DLL，Null无图形模块和帧。
- 作者模型/材质等文件与ProggyClean源字体在宿主运行期间排他锁定；运行项目包含打包场景与HUD，不含原始UI、字体、图片、模型或C#源码。不是用户资产/实际FBX导入验收。
- 真实源码及迁移Editor／Player宿主支持场景Tone后叠加HUD，未覆盖场景像素保持；定制场景管线不重新色调映射HUD。
- 原受限光源命令默认拒绝、精确授权后生效；Undo/Redo、托管splitter缩放、三轮Play/Reload/Stop保持最终场景/HUD一致，缓存目标无多余生产/上传/活跃租约，API0/0。
- 每配置34份v2 Player报告完整：14正常完成、16预期exit3拒绝、4预期exit7拒绝；拒绝均空session、0tick/0帧，报告/关闭/API错误0。Null成功运行精确4tick；图形帧允许完成多个固定步，未改为固定帧断言。随机报告名不虚构逐个负例的额外归因。

每配置8份RGBA原文件已登记大小/SHA；对应源码/迁移文件及两配置的哈希一致。Player文件各3,686,400字节，Editor文件各955,056字节；这是自动像素/原断言证据，不是人工视觉或完整交互验收。原 `interactionAccepted`／`wholeD3Accepted` 保持false。

### 稳态观测而非零分配验收

原纯2D测量在8帧预热后执行32帧PrepareView/Submit/Present；原断言只要求无reshape、上传或重建。Debug记录40B／4.1737毫秒，Release40B／3.2791毫秒；两者residentBytes=39,344。测量区包含 `Stopwatch.StartNew()`，本轮不扣除它、不做逐类型分配归因、不把40B改记为0B。缩放后只重新准备一次，显式释放HUD时资源计数归0/API0/0；CPU时间仅本机观测，fullPerformanceAccepted=false，不换算为目标机FPS结论。

### 来源与完整性

复用捕获22048789/source6817/manifestBBAC中的Rendering图587文件/239实际PE配置项，以及Gameplay支持图651文件/271实际PE配置项，完整字节与配置重验。本轮新构建0、无产品/原测试/断言修改，既有0警告/错误构建回执保持原意，不宣称全解决方案重建。

七个原生运行DLL及Editor145／图形Player114／Null Player57文件包仍为历史10AC/A1E8来源；完整源包与迁移副本集合、字节不变，不重标为当前源码发布包。ProggyClean来自受检捕获副本（SHA `527D2A443CE051F93F7E77B855609722B8CB220A9F104B4AA037BE5C90B71324`）；Editor实际系统字体msyh.ttc独立只读钉住，不以其中一种替代另一种。

每配置私有输入275文件/36目录，结果415文件/44目录，TEMP8日志/21目录，0reparse；结果中的受控硬链接对作为负例完整保留，0reparse不表示没有硬链接。旧证据、固定25树/8索引和正式151文件全量复核不变，相关辅助残留0。Build.bat只作定位标记，未执行；无真实模型/Python/用户密钥、ACL/MIC/策略修改。

EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`，无部署/提交/推送。

### 证据与下一步

- 根目录：`out/verification/m8-7/scene-ui-hosts-first`。
- 基线SHA：`90FCC2885D6F54644072A9317D057AB7E33DE776DFE000A4354B239DE61B439C`。
- 最终SHA：`4DF77925F977D387DCF1121F027D9E2C982BD7A5FD00A006777E493C4F652306`，failure=null、protectedArtifactsUnchanged=true。
- 两配置原主报告SHA均 `16F6FE99A241039855788E3BC5095C76D4229A311CBCE702CE3DCEC2711DBA58`；分区回执均 `A629E18E4FBF35950110D735CC5857161D272A257CE331B213834D7D24642CBD`。这些报告只含相同标签/固定检查/范围，不含配置及时间；配置由各自bindings、实际PE检查和JUnit独立证明。
- `run-{Debug|Release}/result.json`保存逐探针、Player报告、RGBA哈希和分区回执；原报告、日志、全部输入/输出与历史保持。文档后核验单独写入 `post-documentation.json`。

当前累计 **63个不同入口/配置**，不等于全部197项或M8.7/M8整体验收。下一步 `SceneUiSurfaces` 原60秒：核对原生/GUI依赖，验证纯2D透明缓存表面的预乘Alpha、普通GUI混合状态恢复、缓存租约/变更/缩放失效与回收。24项PowerShell5.1、13项独立/混合apphost继续延期，人工/E5-D/长稳未验收，不进入M9。

## 前一批：管线宿主与迁移包探针（2026-11-20）

### 原入口与结果

原 `NcmaRenderingTests.PipelineHosts` 完整入口双配置通过；没有使用sourceOnly替代，没有删除依赖或跳过缺失输入。两个私有CTest-N/JSON各1项，绑定原197项清单；原外层180秒、子进程90秒不变。JUnit、LastTest.log、原报告、输入/输出哈希均保留。

| 配置 | 原入口 | 耗时 | 原检查数 | 源码/迁移探针 | Player报告 | 图像记录 |
| --- | --- | --- | --- | --- | --- | --- |
| Debug | 1/1通过 | 23.2559秒 | 1,616 | 4 / 4 | 54 | 18 |
| Release | 1/1通过 | 22.4663秒 | 1,616 | 4 / 4 | 54 | 18 |

1,616＝23项启动边界＋22项外层检查＋313条包复制路径＋1,258项探针检查，不是1,616个CTest/CaseHarness用例。源码Editor563、迁移Editor565（额外原生来源检查）；4个图形Player探针各28，2个Null探针各9。四个迁移子进程分别加载29/22/22/22个产品程序集，全部路径与SHA匹配受检产品清单，无Ncma程序集回退到工作区。

### 覆盖与限制

- 启动factory/Build的权限撤销、owner线程、重入、World修改、renderer卸载和活动帧拒绝；空World不创建场景资源，运行世界恢复后旧绑定拒绝，作者场景字节保持。
- 真实进程内Editor／Player／Null：完整管线/几何阶段替换、自定义HDR增益与Bloom、默认/定制图像差异及阶段/完整管线精确图像一致性。
- 原权限命令、Undo/Redo、两轮Play/Reload/Stop、冷快照与ECS已提交查询一致、观察者禁止写入；重复配置诊断、无效factory/晚期图失败、明确恢复及托管splitter缩放。
- 每配置54份v2 Player报告：22正常完成，20启动拒绝（exit3、空session、0tick/0帧），12预期运行故障（exit5）；均无报告持久化、关闭或API校验错误。随机报告名不虚构细分故障角色的独立归因；原探针内断言保持。
- 新合成四边形、环境与后处理被打成运行包；原作者文件在全部宿主探针期间排他锁定，运行项目不含模型/环境/着色器/代码源文件。不是本轮真实FBX导入或用户资产验收。
- 迁移测试使用原独立dotnet子进程与隔离加载上下文，测试内显式设置资源根；不是独立NcmaEngine.exe/NcmaPlayer.exe启动、部署或人工UI验收。

### 分配与性能口径

两个Editor探针各测量两条定制路径：原8帧预热后16帧、不抓图。原断言要求无新增factory调用、管线重建、后处理发布、环境读回或不可变资源上传；**没有整帧0B断言**。本轮观察如下，完整资源计数存于原probe.json：

| 路径（16帧） | Debug分配 | Release分配 |
| --- | --- | --- |
| 源码Editor／阶段替换 | 977,024B | 973,952B |
| 源码Editor／完整替换 | 971,896B | 973,952B |
| 迁移Editor／阶段替换 | 974,464B | 973,952B |
| 迁移Editor／完整替换 | 982,528B | 973,952B |

CPU耗时保留为本机原始观测，全部GPU样本无效（GpuSampleValid=0、来源帧未知），不把0值当GPU耗时结论，不换算为正式FPS/目标机验收。这里的整帧分配不能冒充先前底层Submit热路径的严格0B；本轮不调整产品或测量口径来制造0B。

### 来源、失败保留与完整性

仍使用捕获22048789/source6817/manifestBBAC；复用Rendering图各587文件/239实际PE配置项，以及Gameplay支持图651文件/271实际PE配置项，逐项核验。既有构建0警告/错误回执39153C62、1C0F3008保持原意，本轮新构建0，不宣称全解决方案重建。

原生与三个包仍为历史10AC/A1E8来源：Editor145文件、图形Player114文件、Null Player57文件。原包、私有副本和迁移副本完整集合/字节不变，不改标为当前源码发布包。私有输入每配置274文件/31目录，结果449文件/50目录，TEMP6日志/17目录，均0reparse；真实系统字体msyh.ttc只读哈希受检。Build.bat仅定位标记，未执行；无模型/Python/用户密钥、ACL/MIC/策略改动。

首轮 `pipeline-hosts-first` 的Debug原入口已通过（23.2708秒、1,616项），但辅助Report.ps1误要求Player报告schemaVersion=1，源码PlayerRunner实际写2，汇总中断且Release未执行。首次final `E74619B116E2E28D342F8CF367CB7910E29D2E3B3DC389D5E5337E36E8211B2D` 仍为失败，不改判。只修辅助版本检查，在新second目录冻结首轮完整树后重新运行双配置；产品代码、原测试与断言未改。

完整旧证据、首轮失败、固定25树/8索引和正式151文件均复核不变，相关残留0。EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

### 证据与下一步

- 根目录：`out/verification/m8-7/pipeline-hosts-second`；`first`原失败完整保留。
- 基线SHA：`9CD5F6C340854CE978C7FEEDA7AEB32D82F40E0D2B245FD57F0452520D9F9996`。
- 最终SHA：`283EAA23A9E8B4FCC49C5595B8B91142DB9F09AEDC47F7B22CC6E517AB288199`，failure=null、protectedArtifactsUnchanged=true。
- 两配置原主报告SHA均为 `FC4AC586BE7C5ECA208212DE61AB3BA7522033BAB5EECA1B5A7B6E8A7F7A2192`（只含相同固定计数/标签，不含配置与时间；配置独立由bindings/JUnit证明）。
- `run-{Debug|Release}/result.json`保存逐探针、54份报告哈希、18条图像记录、程序集来源和分配观测；原报告、日志、bindings/outputs保持。文档后的完整核验单独写 `post-documentation.json`。

当前累计 **62个不同入口/配置**，不是全部197项或M8.7/M8整体验收，无部署/提交/推送。下一步 `SceneUiHosts.NonApphost` 原180秒补充入口：审查HUD/字体/资产和三类包，逐项核对三个子探针的显式延期回执，然后运行保留宿主/像素/交互检查。原完整SceneUiHosts仍延期，不能以sourceOnly替代或把补充成功改判为原入口成功。24项PowerShell5.1、13项独立/混合apphost继续延期，人工/E5-D/长稳未验收，不进入M9。

## 前一批：联合后处理图像（2026-11-20）

### 原入口与结果

原 `NcmaRenderingTests.JointPostImages` 双配置通过，原超时180秒保持，无依赖/fixture删减或缺失跳过。私有注册目录CTest-N/JSON各1项，来自原197项清单；完整JUnit、LastTest.log、原两份JSON报告、全部图像及输入/输出哈希保留。

| 配置 | 入口 | 耗时 | 检查数 | 联合整图 | 最大通道误差 | 热态尝试/提交/busy |
| --- | --- | --- | --- | --- | --- | --- |
| Debug | 1/1通过 | 9.27912秒 | 582 | 120 | 1 | 640 / 640 / 0 |
| Release | 1/1通过 | 5.48519秒 | 582 | 120 | 1 | 640 / 640 / 0 |

582项按原源码推导为60＋58×9片段，包含原EnvironmentJointImages的148项，**不是582个CTest或CaseHarness用例**。最大图像误差原断言仍≤3；没有因本次最大值1而调整阈值。

### 实际模型、数值与图像覆盖

- 从捕获副本复制并验证 `ncma_static_asymmetric_7400_ascii.fbx`（1785字节）、`blender_279_sausage_6100_ascii.fbx`（176079字节）、`blender_279_sausage_7400_binary.fbx`（101980字节）。原导入kernel真实导入并写出3个NCA，随后重新读取校验，不以合成元数据冒充导入；这些是测试资产，**不是用户角色资产验收**。
- ASCII包含5个片段，Binary包含4个；每片段检查起点、中点、终点、循环边界，共36条原动画观察。独立四权重CPU/GPU完整顶点最大误差均为1.430511474609375e-6（原≤1e-4）；CPU烘焙与GPU蒙皮的阴影/材质/IBL整图最大误差1（原≤3）。静态FBX解析内点IBL比较也通过原阈值；不虚构未记录的精确内点误差。
- 15组Half传输检查覆盖5个输入值×3通道，验证测试专用HDR读回保留精确Half位。后处理参照是独立CPU Bloom滤波、Half舍入、Tone和UI颜色/alpha顺序计算；其输入HDR来自实际GPU，**不是独立全光照算法参照**。
- 10个场景标签（静态1＋片段中点9）×2尺寸（256×256、255×193）×2管线（默认/完整自定义）×3曝光（.25/1/4）=120组整图比较。Bloom、IBL及有投影者时的阴影均实际影响图像；默认/自定义管线精确像素一致，但资源身份不同；拒绝后处理候选后保持旧像素和发布计数。
- 原释放断言验证后处理绑定/驻留字节、场景管线、蒙皮mesh及姿态rig/clip相应计数归0，API验证错误/警告0，进程正常退出。此处不扩大为所有中间资源的独立泄漏测量。

### 原稳态口径和输出

每配置40组测量：各8次预热，按原流程在测量外WaitIdle，再进行16次非阻塞提交尝试；当前线程托管分配每组严格0B、不可变资源上传/后处理发布/环境驻留计数不增加。实际640次提交全部成功、busy0；仍保留原TryUpdateSkins反压路径，**不承诺任意负载永不busy**。正常GC、测量区间、0B断言与原超时均未修改，没有NoGCRegion或容差；循环时间不是GPU计时、完整游戏FPS或E5-D目标机验收。

每配置50份PNG（40份联合图像＋10份IBL图像）、3份NCA和2份原JSON报告，共55文件/2目录。PNG文件名全集、签名、尺寸及哈希均核对；额外查看Release静态与蒙皮奇数尺寸图像，确认输出包含实际模型/阴影与UI叠加；**这不是人工UI验收**。私有输入276文件/30目录、TEMP0文件/3目录，均0reparse。

### 来源与保护范围

仍使用捕获 `22048789b7394dfd9ae8232aa1fee297`，源码SHA `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`、清单SHA `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。Rendering图每配置587文件/239实际PE配置项、75文件运行闭包完整校验；复用原0警告/错误回执 `39153C6256DB8D190E74298A7D15DB250E0207BFEB4F205572A292CFA2E2FAB4`，**本轮源码新构建0**，产品/测试/断言未修改。

七个插件DLL之外，显式补齐原生构建根目录NcmaImportKernel/NcmaAnimationKernel精确字节；导入器直接系统依赖及d3dcompiler_47.dll也在执行前后哈希核验，不宣称系统环境完全封闭。原生与145文件包仍属历史10AC来源，不改标为当前发布。原测试在受信准备阶段实际编译注册着色器、HDR读回及Bloom程序并烘焙合成环境贴图；这不同于重新构建引擎或发布包，没有任意AI代码执行权限。

Build.bat仅作定位标记，未执行。无独立产品EXE、真实模型推理、Python或用户密钥访问，无ACL/MIC/安全策略调整。完整旧证据、固定25树/8索引和正式151文件保持不变，相关辅助残留0；EXE仍为 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍为 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

### 证据与下一步

- 根目录：`out/verification/m8-7/joint-post-images-first`。
- 基线SHA：`FF030ECDD305E4EFED3D3FB70915FB9455A74A0C0D9E8A2C39ECCD97462A36DD`。
- 最终SHA：`08E3DB44D13880DE2A5BB1254E4122B19AB4F1A7666D44638253DE5AA6AF4007`，failure=null、protectedArtifactsUnchanged=true。
- Debug原主报告SHA：`604C81D4B4E047A374F0C712BF6DB41456B51BFB5AA2C7788E905168448EFDE6`；Release：`F44694BD896EC4CBB0CF2D9CC48A3A5ACEED0D55927B05FBA9429E980045CC9C`。
- 原继承报告SHA：Debug `A1132AD2F109045F16F416B011D9A19D371FEA1C217744194F9E3161392EA870`；Release `0609F5A97CA32A30DDCB5EE6FE5EFA6B5129768A920C6AF42B980B1DCAC4EE61`。
- `run-{Debug|Release}/result.json`汇总逐图/逐测量/PNG哈希；bindings/outputs、JUnit、原报告和日志保持。文档后的完整复核写入 `post-documentation.json`。

当前累计 **61个不同入口/配置**，不是全部197项或M8.7/M8整体验收，无部署/提交/推送。下一步 `PipelineHosts` 原180秒：核对Gameplay、三类完整产品包、源宿主、子进程和程序集来源，验证作者文件锁定时的纯运行包消费；不以sourceOnly替代原入口，不把dotnet隔离探针当作独立apphost验收。24项PowerShell5.1、13项独立/混合apphost继续延期，人工/E5-D/长稳未验收，不进入M9。

## 前一批：自定义渲染管线示例（2026-11-20）

### 结果与测量口径

原 `NcmaRenderingTests.CustomizationExamples` 双配置通过。原超时120秒不变，无新增/删除依赖或fixture，不跳过缺失输入；两个私有注册目录的CTest-N/JSON各1项，均绑定原197项清单。完整JUnit、LastTest.log、原报告与输入/输出哈希保留。

| 配置 | 原入口 | 耗时 | 检查 | 整图最大误差 | 阶段/完整管线64次提交分配 |
| --- | --- | --- | --- | --- | --- |
| Debug | 1/1通过 | 1.42140秒 | 99 | 0 | 0B / 0B |
| Release | 1/1通过 | 1.17344秒 | 99 | 0 | 0B / 0B |

99项来自源代码检查路径：场景前37项＋几何阶段路径29项＋完整管线路径30项＋收尾3项，**不是99个CTest或CaseHarness用例**。原像素允许误差仍为≤1，并未因本次观察为0而收紧或改写断言。

每条替换路径先8次预热，再测64次Submit/Present；当前线程托管分配严格0B，builds维持1，无新增管线创建、后处理发布或不可变资源上传。正常GC不变，没有使用NoGCRegion或容差。原观测耗时：Debug阶段/完整分别17.3524/16.3739毫秒，Release分别12.2834/10.9749毫秒；仅该循环本机观测，**不是GPU时间、整引擎0B、帧率承诺或E5-D目标机验收**。

### 已验证功能及边界

- CPU阶段检查1/63/128尺寸、开关阴影的独立图拓扑，完整替换不调用默认Scene3DPipeline.Build；非法尺寸/增益/参数及模块顺序拒绝，CPU构造不加载图形模块。
- 自定义增益模块在新私有索引/路径中显式复用受检Bloom NPH程序字节，不隐式编译源码或修改部署包。插入HDR线性链、位于Bloom之前，保留唯一最终Tone；零增益不创建额外增益资源。
- 实际DX11的13组64×64整图，逐通道比较独立scalar/Half舍入、ACES和sRGB计算，最大误差均0。包括初始RGB非等值，以及增益0/.25/3与输入0/.001/.25/1的12种组合；图像在内存比较，此入口不输出PNG。
- 共享场景验证几何阶段和完整图路径在关闭阴影时图像一致，IBL与注册后处理共同执行；开启阴影分别使用1024/512目标并实际改变图像，关闭恢复原图。奇数尺寸切换后精确恢复。
- 非法图、写World/释放/递归准备回调、活动帧准备、撤销准备许可及非owner线程均按原边界拒绝；失败候选保留旧绑定和原像素，随后可显式恢复。
- 关闭后PostBindings、ScenePipelines、EnvironmentLive均0，API验证警告/错误0；编辑模型捕获字节不变。只有合成quad/NCA和克隆的合成环境，不把模型元数据中的FBX路径当成真实FBX导入；真实FBX/UI联合、独立产品EXE、人工/性能验收均未执行。

### 输入与保护

仍使用捕获 `22048789b7394dfd9ae8232aa1fee297`，源码SHA `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`、清单SHA `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。复用Rendering双配置图各587文件/239实际PE配置项及75文件运行闭包，逐项重新核验；原0警告/错误构建回执 `39153C6256DB8D190E74298A7D15DB250E0207BFEB4F205572A292CFA2E2FAB4` 保留原含义，**本轮新构建0**，没有新全解决方案/发布构建的声明。产品、测试、断言和测量源码均未修改。

七个原生DLL和145文件Editor资产包仍属历史10AC来源，不改标为当前发布；完整原目录、包manifest和索引受保护。每配置私有输入271文件/27目录、结果34文件/13目录、TEMP0文件/3目录，均0reparse；结果含27个私有库文件、6个合成场景资产及1份原报告。Build.bat只作定位标记，未执行。无真实模型服务、Python、用户密钥或安全策略修改。

完整旧证据、固定25树/8索引与正式151文件核验未变，相关辅助残留0。正式EXE仍为 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍为 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。不操作历史失败场景，不改判任何历史失败。

### 证据与下一步

- 根目录：`out/verification/m8-7/customization-examples-first`。
- 基线SHA：`BC4E2960AFDEF0D8CA2D47387E82F67B89404E1629F587FB55E14C34F67EDFDD`。
- 最终SHA：`A9148A1A718804D6C8869CC2C24C905F4D96F63511F3FC112EBD8596504FBED8`，failure=null、protectedArtifactsUnchanged=true。
- Debug原报告SHA：`539EA5BEA5845539BDDC9324904058C61A193ADB338F0AB83F96EEE18DDD6BAC`；Release：`996C0983CC2C9E73644C92F1D05995755DEDC473FECC196958BFC2928FA23A01`。
- `run-{Debug|Release}/result.json`、bindings/outputs、JUnit和完整日志保留；文档更新后的完整复核写入 `post-documentation.json`。

当前累计 **60个不同入口/配置**，不是全部197项或M8.7/M8整体验收，无部署/提交/推送。下一步 `JointPostImages`（原180秒）：先审查实际FBX/蒙皮、导入插件和测试模型闭包，再验证阴影/IBL/HDR后处理/UI联合图像、Half传输及独立后处理参照，保持原16次热态提交0B。它也不等于独立全光照算法或目标机性能验收。24项PowerShell5.1和13项独立/混合apphost门禁继续延期，人工/E5-D/长稳未验收，不进入M9。

## 前一批：后处理宿主集成与编辑面板（2026-11-20）

### 结果

两个原入口均通过，原超时各120秒，无新增/删减依赖或fixture，不跳过缺失依赖。四个独立注册目录的CTest-N/JSON各1项，均来自原197项清单；完整JUnit、LastTest.log、原报告与输入/输出哈希保留。

| 配置 | 原入口 | 耗时 | 原总结检查数 | 固定部分＋逐帧回调 |
| --- | --- | --- | --- | --- |
| Debug | PostHosts | 4.38553秒 | 80 | 52＋28 |
| Debug | PostAuthorHosts | 4.83124秒 | 116 | 90＋26 |
| Release | PostHosts | 4.03208秒 | 80 | 52＋28 |
| Release | PostAuthorHosts | 4.69243秒 | 119 | 90＋29 |

检查计数包含NCP场景每次图像捕获的断言，受运行帧数影响，**不是固定CaseHarness用例数**。源代码静态核对50处Pass、Low辅助8处pass，并结合调用次数导出固定52/90项。原Player报告为随机文件名且无角色标签；辅助记录与逐帧计数相容的报告候选路径，**不假定哪个随机文件必然属于NCP运行**。原测试自身逐帧比较NCP与基线图像，原总结与日志完全一致；未修改产品、断言、执行/早退行为或超时。

### 功能与实际宿主边界

- 每次入口9份原Player报告，四次运行共36份。每组6项成功（2个Headless、4个图形运行），其余各1项预期exit2无效配置、exit3错误库哈希、exit5运行时故障；所有报告写入、关闭与API验证错误均0。错误配置/依赖在Gameplay前拒绝；Headless不消费仅用于呈现的后处理库。
- 实际进程内Player与CandidatePresentation完成后处理启停、打包场景、可信自定义模块、默认只读权限拒绝及显式范围命令、Undo/Redo、Play/Stop和脚本重载。原测试在实际GPU活动帧制造恢复阻断，验证旧候选保留、禁止隐式重试，只有新提交才能排空并恢复。
- AuthorHosts使用真实Presenter托管UI事件，验证面板参数和单次历史事务。Low将阴影从1024切到512，额外Post绑定/驻留资源归0并保留Tone/EV；Undo/Redo精确恢复文档和像素。
- 真实捕获回调故障保留活动GPU帧，原恢复流程重建图形后旧renderer关闭，文档和历史不变。两配置均输出591×404的Medium/Bloom、Low和恢复后PNG；Low与恢复PNG字节相同，Medium与Low不同。原raw图像SHA中，Low与恢复均为 `1C67602BC7DC55D79C58971264B82C272EEEDBAF6C764A443D9F488B740D78FB`。
- 仅合成场景、程序驱动面板事件；没有人工点击、真实模型/Python/密钥调用、独立Editor/Player EXE或目标机性能验收。报告 `physicalMouseTest/manualAccepted/performanceAccepted` 均false。

### 输入、保存与保护范围

仍使用捕获 `22048789b7394dfd9ae8232aa1fee297`，源码SHA `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`、清单SHA `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。复用并重新核验双配置Rendering图各587文件/239实际PE配置项，以及Gameplay支持图各651文件/271实际PE配置项。原0警告/错误构建回执分别为 `39153C6256DB8D190E74298A7D15DB250E0207BFEB4F205572A292CFA2E2FAB4`、`1C0F3008B08868EB4284D8D0DEDAF347B257D43B1A2F81D389E90122AF4F6815`；**本轮新构建0**，不是新全解决方案或发布构建。

七个原生DLL及145文件Editor资产包仍属10AC历史来源，不改标为当前发布；使用完整manifest与精确资产索引。实际GUI读取Windows的 `msyh.ttc`，文件哈希执行前后核验，没有字体替代或封闭系统环境的声明。Build.bat仅作仓库定位标记，未执行。

每个运行的私有输入273文件/28目录，前后不变。Hosts输出55文件/14目录，AuthorHosts输出59文件/14目录；各TEMP为2份日志/9目录，均0reparse。原子场景保存只操作新夹具中的场景，原File.Replace/错误传播规则未改；本轮新保存完成不改判历史0x80070497根因，也未重试或覆盖历史失败场景。

所有旧成功/失败证据、固定25树/8索引和正式151文件完整核验未变，相关残留进程0。正式EXE仍为 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍为 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

### 证据与下一步

- 根目录：`out/verification/m8-7/post-hosts-first`。
- 基线 `baseline.json`：`9AE1C22F01C1389EBF79BB2267AFEAEC48FDE17798C6C24C01DEBBFC55251FEB`。
- 最终 `final.json`：`A8054C46AE87BCD6081EA7283FA01DEA97718BD96746BEBF009C82CC09D8EA3E`，failure=null、protectedArtifactsUnchanged=true。
- 各 `run-{Debug|Release}-{Hosts|AuthorHosts}/result.json` 保存原总结、全部Player报告和Low证据；`bindings.json`、`outputs.json`、JUnit及完整日志的哈希在最终回执中。文档后的复核写入同根 `post-documentation.json`。

当前累计 **59个不同入口/配置**，不是全部197项或M8.7/M8整体验收，无部署/提交/推送。下一步 `CustomizationExamples` 原120秒：精确私有库、完整管线/几何阶段替换、自定义HDR增益＋Bloom、IBL/阴影、独立Half像素参照，以及原64次稳态提交严格0B和无重建/上传；先审查完整边界再运行，不改测量口径。24项PowerShell5.1和13项独立/混合apphost门禁继续延期，人工/E5-D/长稳未验收，不进入M9。

## 前一批：共享场景后处理（2026-11-19）

### 结果与原口径

原 `NcmaRenderingTests.PostScene`：Debug **1/1，1.27704秒**；Release **1/1，1.06675秒**。原120秒超时及197项清单来源不变，私有CTest-N/JSON各1项；无新增/删除依赖或fixture，缺依赖不跳过。每配置原报告和完整日志均为 **54项检查、allocated=0、API警告/错误0**，测试后完整保护审计通过。

54由源代码检查映射为23次直接Pass、19次Bad、12次Tick中的提交断言；辅助工具核对原源码的25/20/13处标记（扣除定义及Tick内部Pass）。这不是54个CTest或CaseHarness用例，没有改原测试的执行/早退行为，也没有新增产品源码或断言。

- 实际128×128 DX11场景：Off与原路径像素相同，Bloom改变像素，EV和Reinhard按原设置切换，奇数尺寸127提交及阴影变体接入通过。
- 相同准备不重建；未知模块、撤销授权、回调结构写入/重入Dispose、错误环境代次、失效运行服务等按原规则拒绝，已安装候选保留并在显式恢复后回到原像素。被剔除视图不发布未安装设置、不谎报ready。
- 原4次重复Prepare/Submit检查后，原64次热态 `Submit`＋`Present` 计量的**当前线程托管分配合计严格0B**，发布计数不增加。保持正常GC，没有NoGCRegion、容差、跳过或更换测量代码；不代表全引擎、全线程、原生/GPU零分配或E5-D性能通过。
- 真实IBL与Bloom共用候选，IBL关闭释放环境但保留后处理；Off恢复原着色器和像素。关闭后的Post绑定数、Scene管线数和API警告/错误均0；原using链终止正常。未扩张为“所有活资源统计均0”的额外结论。
- ECS运行时后处理变更不改变原编辑模型序列化字节。这里只使用合成四对象场景、直接编码的Quad/NCA及克隆的neutral-synthetic环境，不是实际FBX导入或真实HDR内容验收；没有独立Editor/Player EXE、Python、模型、用户配置/密钥调用。

### 构建、资产与输出

捕获仍为 `22048789b7394dfd9ae8232aa1fee297`，源码SHA `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，清单SHA `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。复用 `render-baseline-first` 的同源双配置Rendering图，**各587文件/239实际Ncma PE配置项**重新核对，75文件测试运行闭包复制到新私有目录；原0警告/错误构建回执 `39153C6256DB8D190E74298A7D15DB250E0207BFEB4F205572A292CFA2E2FAB4` 保持历史含义，**本轮新构建0**。

七个原生运行DLL及145文件Editor资产包保留原 `10AC17A5...`/`A1E83F78...` 来源，原生完整源目录Debug33文件、Release13文件均核验不变，不改标为当前捕获发布。Shader、PostProcess和Environment库通过完整部署manifest及原哈希/尺寸规则读取私有资产，没有fallback替代。`Build.bat`仅作仓库定位标记，未执行整条Build脚本。

每配置私有输入 **271文件/27目录**，测试前后不变；输出 **7文件/10目录**，即原数值报告＋6个合成资产文件；TEMP **0文件/3目录**，均0reparse。输出包含material、materialset、模型ncmeta/NCA、环境ncenv/NCE；没有截图文件，不把本入口的相对像素断言写成上一入口的独立scalar oracle。所有输出和各原路径/哈希、原注册及重绑定命令/属性，记录在 `bindings.json`、`outputs.json`、JUnit和LastTest.log。

### 证据和交付边界

根目录：`out/verification/m8-7/post-scene-first`。

- 基线 `baseline.json`：`4E019D8E80C4B47CA3EBBCA83BD98957ADEA7A6C80B522B27E80129F1491698E`。
- 最终 `final.json`：`98C4562241E9456CB12E87DA71DE946C0B79BDE0EFF10515B98853855F9104A3`；failure=null、protectedArtifactsUnchanged=true。
- Debug `run-Debug/result.json`：`118EA9B054EA778249D71C16E84F46A132B19D6A8C3F60F952107B68108C8B4D`；Release `run-Release/result.json`：`50E86790F8842A03118F11A8147B266384223BFC32C780ABD40E334C4F55DBF0`。
- 两份原数值报告的SHA均为 `33AC3A842DDB0A07A3DA4EDDD823B8530F43B88286C42A858513061B2E4F2B62`。原GUID路径、日志、JUnit、输入/输出索引哈希见最终回执；文档后的独立复核记录在同根 `post-documentation.json`。

既有成功/失败证据（包括上轮PostModules首次辅助失败）、固定25树/8索引及正式151文件全量核验未变，相关残留进程0。正式EXE SHA仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal SHA仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。当前 **57个不同入口/配置**，不是全部197项或M8.7/M8整体验收；无部署、提交或推送。

### 下一步

`PostHosts` 与 `PostAuthorHosts` 原各120秒：核对同源Gameplay.Sample、GUI/字体、完整着色器/后处理资产和间接回调，然后在新私有项目中验证实际进程内Editor／Player、Headless差异、打包资产、面板参数、Undo/Redo、Play/Stop、失败候选保留与恢复。原源码调用PlayerRunner/CandidatePresentation而不是启动独立EXE；仍需完整输入审查后才能执行。原子场景保存仅操作新夹具，不重试/覆盖历史失败场景，不降低文件或恢复规则。延期24项PowerShell5.1及13项独立/混合apphost门禁不恢复，人工/E5-D/长稳未验收，不进入M9。

## 前一批：后处理模块策略与DX11组合图（2026-11-19）

### 结果与覆盖

原入口 `NcmaRenderingTests.PostModules`：Debug **1/1，0.926643秒**；Release **1/1，0.691416秒**。原120秒超时保持，来自197项清单，私有CTest-N/JSON各1项，未增加或删除依赖/fixture、未跳过缺失依赖。每配置原报告与完整日志均为 **67项检查、maxError=0、API警告/错误0**。67是源代码逐项核对的断言计数，不是67个CTest入口，也不是新CaseHarness用例；没有修改原测试源码、断言或早退行为。

- 严格版本/字段/JSON/预算、参数归一化及调用者数组隔离；Off路径不解析资源；场景序列化和运行时读取一致，重复设置、错误World及读期间结构修改均拒绝。
- CPU加载部署后处理库，原断言确认此时尚未加载图形模块；随后验证程序去重/碰撞、尺寸/预算、模块顺序与依赖、回调重入和失败恢复。
- 实际平台/渲染插件执行两个自定义Bloom模块串联，第二模块消费第一模块HDR输出。64×64 RGBA共16,384通道逐一对比独立的Half舍入、ACES和sRGB数值参照；原容差仍为≤1，本次两配置均0。没有保存图像文件，原证据是数值报告和完整日志，不虚构截图或资源泄漏计数。
- 进程以0退出，原using清理完成；无独立Editor/Player EXE、Python、模型调用、用户配置或密钥访问。这是小夹具功能验证，不是目标机E5-D、人工UI或长稳验收。

### 构建与私有输入来源

继续使用捕获 `22048789b7394dfd9ae8232aa1fee297`：源码SHA `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，清单SHA `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。复用 `render-baseline-first` 的Rendering测试图，各587文件、239实际Ncma程序集PE配置项全部重新核对；75文件测试运行闭包单独复制。原构建回执 `39153C6256DB8D190E74298A7D15DB250E0207BFEB4F205572A292CFA2E2FAB4` 的双配置0警告/错误仍是历史构建结果，**本轮新构建0**，不是新的全解决方案/原生/发布构建。

原生插件与145文件Editor资产包仍是 `10AC17A5...` / 清单 `A1E83F78...` 的历史产物，不改标为当前源码包。原生源目录Debug33文件、Release13文件全部保留并核验；只复制明确的7个运行时DLL。完整部署manifest和资产复制到私有 `fixture-*/out/bin`，而不是正式 `out/bin`；运行目录也带原包assets。`Build.bat` SHA `C7246DCEF02C27939BFFA37C62D9428FD5F0E8F9A8A2B7FE62B0F8341044B9F3` 仅用作原测试的仓库定位标记，**从未执行**。

每配置私有只读输入271文件/27目录/0reparse，执行前后完全一致；结果1文件/2目录，TEMP0文件/3目录。每份 `bindings.json` 保存原注册、重绑定命令、属性、原生完整目录、包清单、输入快照和实际配置；JUnit及LastTest.log同时保留。首轮、以往全部测试证据、固定25树/8索引和正式151文件均不变；残留相关进程0。

### 首次辅助失败及证据

`post-modules-first` 的辅助预检错误地要求整个原生构建目录只有7个DLL，而该目录还合法包含原生测试EXE、PDB与ILK。它在启动CTest前拒绝，**测试执行0**；原结果 `1777CDC25E34F6F9FFB33AFC268E91F9B877487A0BE4E7FB566EB53DFCB15E1C` 保持失败、不覆盖。

`post-modules-second` 在新目录只修正辅助文件分类：核验完整原生源目录，另行精确检查并复制7DLL运行闭包；没有删除历史文件、放宽执行器/测试断言或重建产品。完整首轮目录纳入保护。第二轮及测试后完整复核通过：

- 基线：`out/verification/m8-7/post-modules-second/baseline.json`，SHA `C732618D613A2E451758EA89DF73CB9A1B518EABD55106A585C0379A7DDD6616`。
- 最终：`out/verification/m8-7/post-modules-second/final.json`，SHA `D7451E9A29C7983212EF528756993A04C4DC074802FE5D920FD9210B41B92F4F`；failure=null、protectedArtifactsUnchanged=true。
- Debug结果：`run-Debug/result.json`，SHA `BEEE8EAC5C26CEC5D47535DDA6BC3FDF548C8C0A0EBBCAF1889BC73823CE8A92`；Release结果：`run-Release/result.json`，SHA `56D1DF1652369E1C55C3C2455EFD86963F5E0F55908BD1ECB555982191A9B8DC`。
- 两份原数值报告的相同SHA：`1299687A822F8787DD4402EA32A91FFD68798471298B9C685F73CB7614E250FF`；确切GUID路径、JUnit、日志、绑定/输出清单的哈希见最终回执。文档更新后的独立复核写入同根 `post-documentation.json`。

正式EXE仍为 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍为 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。当前累计 **56个不同入口/配置**；不是全部197项、M8.7/M8或E5-D验收，无部署/提交/推送。

### 下一步

`NcmaRenderingTests.PostScene` 原120秒：先核对同源Rendering测试图、私有着色器/后处理/环境库和合成场景资产闭包，再验证Off/Bloom/Tone/IBL切换、候选失败恢复、授权/准备/提交边界、64次稳态提交严格0B、资源关闭及编辑模型字节隔离。未执行该入口，不改分配断言；24项PowerShell5.1与13项独立/混合apphost门禁继续延期，人工/E5-D/长稳未验收，不进入M9。

## 前一批：真实gRPC/Python与客户端迁移（2026-11-19）

### 最终结果

第五轮原入口`NcmaModuleTests.Grpc`、`NcmaModuleTests.RelocatedClient`：Debug **2/2，50.66秒**；Release **2/2，50.10秒**。保留原300/180秒、RUN_SERIAL与197项注册来源，私有CTest-N/JSON各2项；缺依赖不跳过后宣布通过。原CaseHarness逐组运行、末尾汇总，没有修改产品源码、测试断言或超时。

| 原入口 | Debug | Release | 完整覆盖/config |
| --- | --- | --- | --- |
| Grpc | 41.53秒 | 41.01秒 | 9组外层；其中准备契约含6项嵌套用例 |
| RelocatedClient | 9.12秒 | 9.08秒 | 1,174项检查，含1,154项实际产品探针检查 |

捕获源码登记清单与完整BEGIN/PASS/END/SUMMARY逐项核对；内层6项不是额外6个CTest入口，1,174是断言数而非CaseHarness用例数。

覆盖真实回环TLS、错误凭据/证书pin拒绝、严格协议及畸形回复、4096次生命周期预算、取消后仍保留的真实Python工作、Unicode结果、单次交付、owner/审批/撤权、实际崩溃与显式重启、未合作进程保留及精确回收、安装文件/字节/目录预算、启动超时、输出预算、伪造PID、断线与上下文失效。原负例仅终止夹具持有的确切进程句柄；没有代理侧额外清理、全局Python终止或权限修改。

迁移测试在26个原包/源文件排他锁定期间，从独立受检ALC加载7个DLL；完整22文件正例与发布包逐项一致，缺失/篡改/额外文件等负例拒绝。复制的Python实际完成3组各64次、合计192次串行请求并正常关闭。原worker-costs保留启动、轮询往返和owner线程分配诊断：包含测试/轮询成本，不是TLS线上字节、引擎0B口径、真实推理或目标机E5-D性能验收。

### 三条输入来源，不混称单一捕获

1. C#复用`no-python-products-first`已通过离线双配置构建的实际Modules.Grpc.Tests图，各64文件/7个实际Ncma PE配置项重新核验；原build-result `EA6C2659295B44F27ED5E961CED8D3BB856CA73C4BD9074E8227F3035AF8C753`，原构建0警告/错误。本轮未重建或restore，不冒充全解决方案/原生/包重建。C#捕获仍为`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。
2. Python执行独立回执绑定的复制输入：inputs receipt `907417F875655C64B21DF2356EAD7370B134AE7D234C6F46BCCABEA975A05A7D`，environment receipt `B17D3FCC356D237B554A984C2ADD9E6558D5C68516F1045779F50B3581EF0108`，input SHA `8EA81DE89EEDD2EAA6B7C65EB5236754C9180F4E346454DBDEE73EF295340D36`。C#捕获不包含worker；4个复制worker文件与当前工作区只读观察一致并前后重验，绝不从活跃源码目录启动worker。既有CPython3.12.8、grpcio1.84.0及typing-extensions4.16.0输入不重装、不联网、不重写回执。
3. 可选客户端包仍是10AC捕获下的Debug `d62aeeae0bca4e35aed38ce4ebaf4848`、Release `de5f8e9716b14287a695bf240415f587`，各22文件/7DLL，原manifest/index保持。两捕获的Modules6个和Grpc8个生产源码文件一致；这不是整个仓库来源相同或重新发布的证明。

全部网络仅本机回环TLS；引导凭据为测试生成，不读取用户AI配置/密钥，不调用模型，不启动Editor/Player独立EXE或GPU。

### 辅助编排失败保留

| 目录 | 原结果 | 原因及修正边界 |
| --- | --- | --- |
| grpc-worker-first | 准备失败，测试0 | 误认为C#捕获包含Python worker；改为独立输入回执，不伪造捕获内容。失败SHA `7BE349F2DA46EFB1D21A55C4FE13B9AAE3454C736C04BDA2B1C5012655F549F3`。 |
| grpc-worker-second | 准备失败，测试0 | 只读源码比对误用out-only部署路径守卫；新辅助检查限定4个worker路径并拒绝祖先reparse，原部署守卫未改。失败SHA `D6BDDB6551851E2D18F048E151F763C928B2C005DDB151FA3EC60E62440ADF61`。 |
| grpc-worker-third | Debug2/2、50.60秒；结果核对失败，Release未运行 | 新增目录计数存在数组Count和嵌套历史列表问题，原结果不改判通过。final SHA `AC85F4EB7933D4D42B0BCF245698B0C47321771F96CEE3894F896823F2699D39`。 |
| grpc-worker-fourth | Debug2/2、50.32秒；结果核对失败，Release未运行 | 修正成员Count读取后仍有嵌套列表；final SHA `45CF82EC858B89CE844212F95ABE99BB3F4800214589A7E37FFE8A2530C86201`。 |

第五轮同时明确展开历史路径并在测试前验证扁平/唯一字符串列表；按各成员读取计数。仅辅助编排变化，没有改产品断言、放宽原数量预期或覆盖失败文件。最终结果只登记第五轮完整双配置，不累计重复Debug入口。

### 文件保护及后续

第五轮基线完整保护94个旧夹具根（72历史＋第三/四轮各11个），每配置新建11根：3个owned-worker、1个安装拒绝、1个客户端迁移、6个Python路由契约。每配置4,952文件/4,392目录、0reparse，包含自有硬链接负例，不能写成“没有任何链接”；私有TEMP为0文件/1目录。新旧输出全部保留，Python准备树、实际构建、客户端包、此前失败/成功证据、固定25树/8索引、正式151文件与journal均未变，0残留相关测试进程。

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\grpc-worker-fifth`。

- baseline SHA `506FA8DC2007813EF86B97ECA6002AC689AAE180C3F55492765E654736371928`。
- final SHA `D7D2E3EEA69F2DC032A22EBFE8578AB14850B2962D37554E333EA53236B3D584`，failure=null、protectedArtifactsUnchanged=true。
- 正式EXE SHA `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal SHA `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

当前累计55个不同入口/config，非197项全部通过。下一步原120秒`NcmaRenderingTests.PostModules`：后处理策略/组合及实际DX11图像参照，先绑定当前Rendering图与私有后处理库/原生输入，Build.bat只作标记不执行。37项环境延期、人工/E5-D/长稳不变；M8.7/M8未整体验收，不进入M9，无部署/提交/推送。以下保留历史批次。

## 当前执行：扩展Player两种变体回归（2026-11-19）

### 原入口结果与范围

原`NcmaExtensionTests.Player.extensions`和`.ai-extensions`：Debug **2/2，0.96秒**；Release **2/2，0.82秒**。来自197项清单的原60秒、RUN_SERIAL与标签保持；私有CTest-N/JSON各2项。每入口完整BEGIN/PASS/END/SUMMARY确认1例，即每配置2例，没有将报告字段核对另计用例。

| 变体 | Debug | Release | 原用例/config |
| --- | --- | --- | --- |
| extensions | 0.54秒 | 0.41秒 | 1/1 |
| ai-extensions | 0.42秒 | 0.40秒 | 1/1 |

实际生成的Player组件聚合识别`ncma.extensions.sample-tag`，保存并读取Value=0.375；默认组件表拒绝未知组件，不静默丢失。原入口直接调用`PlayerRunner.Run`，Headless/Null运行1个逻辑步，观察到运行世界中的组件值，原作者场景字节不变，原Player程序集不得引用Editor的断言保留。

四份原report.json逐项核对：schemaVersion=2、exitCode=0、reason=completed、targetTicks=tick=1、objectCount=1，fault/reportError为空、shutdownErrors/modules为空、renderedFrames及验证错误/警告为0，均具有状态SHA256。报告state=Running是清理前采样，不能误报成退出失败。未执行GPU、原生物理插件、独立Player EXE、Python或真实模型；不将此结果冒充对应验收。

### 同源构建与依赖归属

同一捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；产品/测试源码未改。直接从捕获副本离线还原、独立ArtifactsPath、no-restore/no-incremental与warnings-as-errors构建Player.Tests和实际Player依赖图：

| 变体/配置 | 还原＋构建＋PE核验 | 编译本身 | 文件 / 实际Ncma PE配置项 |
| --- | --- | --- | --- |
| extensions Debug | 67.83秒 | 62.77秒 | 470 / 190 |
| extensions Release | 67.50秒 | 62.93秒 | 470 / 190 |
| ai-extensions Debug | 69.25秒 | 64.70秒 | 470 / 190 |
| ai-extensions Release | 67.45秒 | 62.89秒 | 470 / 190 |

四图均0警告/错误，实际PE项包括NcmaPlayer及复制件。正式Player都包含Extensions和Extensions.Hosting，不含Editor、AI、Gui、Managed.Host依赖；测试harness含既有Editor.Core支持库，两种harness均无AI。原`NcmaEnableAI=true`只标识组合构建请求，Player项目未因此接入AI，不能宣称Player推理能力。不是全解决方案、原生或发布包重建。

### 隔离、完整性与证据

当前捕获作为只读源码参数；测试DLL/验证workspace/cwd/TEMP绑定全新独立目录，原插件参数保留10AC来源、前后逐字节核对，本选定分支不加载插件。每变体/配置77文件、14目录，共用TEMP每配置0文件、1目录；均0reparse，复制输入文件不变。所有新报告与场景保留，全部继承的失败/成功证据、固定25树/8索引、正式151文件保持，0残留测试进程。

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\extension-player-first`。

- baseline SHA `74DBC5E4B6E035358DD44E4D9E8E0BC4D0C6D741B216B322250D1DA0449AA475`。
- build-result SHA `56B00DBF3B7CB3B152F0D4BC548AD896D0E5FFEC86322A357149D648D26F2B14`。
- final SHA `5F57F210E98335E39E4C9D36E5CE2F038B4A23F79F393098FF2E36D5AFBE7396`，failure=null/protectedArtifactsUnchanged=true。
- 正式EXE SHA `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal SHA `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`，均未更改。

累计当前源53个不同入口/config（含明确补充入口），不是197项全部通过。下一步先审查原Grpc/RelocatedClient的300/180秒、Python回执与真实自有worker、本机TLS及迁移包完整闭包；源码测试可更新，但旧包来源必须如实记录，不重贴为当前构建。37项延期门禁、人工/E5-D/长稳不变，M8.7/M8未整体验收，不进入M9，无部署/提交/推送、用户配置或密钥访问。以下保留历史批次，不改判原失败。

## 当前执行：扩展Editor独立及AI组合回归（2026-11-19）

### 最终结果

原`NcmaExtensionTests.Editor.extensions`及`.ai-extensions`：Debug **2/2，2.69秒**；Release **2/2，2.16秒**。保留原60秒、RUN_SERIAL、标签和197项注册来源，私有CTest-N/JSON各2项，未跳过缺失依赖或删减断言。

| 变体 | Debug | Release | 完整用例/config |
| --- | --- | --- | --- |
| extensions | 0.68秒 | 0.52秒 | 16/16：7个编辑器/生命周期、5个原命令、4个源码审阅 |
| ai-extensions | 2.01秒 | 1.63秒 | 23/23：上述16例＋7个实际组合宿主/测量边界 |

每配置39个用例完成；按当前编译标志展开捕获源码条件分支，组合版19个字面名称＋两个CPU/DX11循环展开4例。两段同名harness完整日志分别核对BEGIN/PASS/END、唯一性、SUMMARY及JUnit，不用截断输出代替用例记录。

覆盖只读摘要、owner/陈旧来源/草稿/关闭约束、原组件聚合与命令权限、完整页审阅后独立确认、单次Commit与Undo/Redo、外层持有与扩展持有分开诊断。四种源码场景只操作新建私有文件；每变体产生1份review.nccapture，验证候选文件事后修改仍导出已审阅字节，重复事件不覆盖。没有应用真实源码、构建用户扩展、DLL热加载或安装。

组合版运行真实进程内CPU/DX11宿主，仅HTTP使用测试处理器；每配置8条原D11记录与源语义逐项核对：CPU和DX11各3次ai_shutdown_draining，扩展inner=0/outer=true；最终显式排空关闭后outer=false、transportDisposals=1。关闭期间禁止恢复帧，原场景/历史不变；组合宿主拒绝AI-only场景测量组合，原测量封存/owner约束保留。短循环及合成测量身份不代表产品包、真实模型、人工或性能验收。不访问用户配置/密钥、不执行Python、MCP子进程或独立Editor/Player EXE。

### 首次辅助检查失败与构建

同一捕获22048789b7394dfd9ae8232aa1fee297，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；产品/测试源码未改。

首次extension-editor-first的扩展独立Debug编译84.99秒、0警告/错误，但辅助依赖检查错误地同时要求正式Editor和测试harness都不含AI。实际Editor.deps只含两个扩展库、没有AI；原Services.Tests.csproj无条件引用Editor.Modules，测试支持图包含AI是既有设计。首次build-result `77CA687B0B037981231C4B8134C715E08FD2A328EFA5D7DC6D894D9D3AA38D61`仍失败、testsExecuted=0，不改写为通过。

第二目录冻结首目录完整树，仅修正辅助检查区分正式产品与测试支持，然后从捕获副本全新离线还原/构建四个Editor.Services.Tests及实际Editor依赖图，独立ArtifactsPath、no-restore/no-incremental、warnings-as-errors：

| 变体/配置 | 还原＋构建＋PE核验 | 编译本身 | 文件 / 实际Ncma PE配置项 |
| --- | --- | --- | --- |
| extensions Debug | 90.96秒 | 85.64秒 | 675 / 284 |
| extensions Release | 91.86秒 | 86.81秒 | 675 / 284 |
| ai-extensions Debug | 90.88秒 | 85.69秒 | 681 / 287 |
| ai-extensions Release | 90.35秒 | 85.34秒 | 681 / 287 |

四图均0警告/错误，PE项包含实际NcmaEngine及复制件。正式Editor的AI依赖在独立/组合变体分别为false/true；harness两图均包含AI支持库，但启用的测试case按编译标志控制。不是全解决方案、Player、原生或发布包重建。

### 文件保护与证据

每配置扩展独立夹具96文件/25目录，组合夹具124文件/35目录，共用私有TEMP5文件/13目录；均0reparse。复制输入字节不变，新建源码样本、导出与日志全部保留；原10AC插件及系统字体前后hash一致，不重新标记原生来源。首次失败目录、全部旧历史、固定25树/8索引、正式151文件均不变，0残留测试进程。EXE `F60240AE…`、journal `6FD35018…`保持，无产品代码改动、部署/提交/推送。

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\extension-editor-second`。

- baseline SHA `319F344F6A3CF934F231C628001CF281CF66B873D2FC7C23AECEC7E771E7EA88`。
- build-result SHA `C70279F59F060BD524D3082522A94B1F584CF1E1E7C21DA5770B16D187B5A7EE`。
- final SHA `2AF636AA80ED2E240B4D14A70B67073CE119CDD53EBE79BE352A4D4973291AC7`，failure=null/protectedArtifactsUnchanged=true。
- run-{配置}记录源用例/编译标志、原注册trace/属性与绑定、JUnit/完整日志hash、8条组合保留记录、导出文件、前后快照；四图完整构建日志/binlog/产物集与正式产品/测试支持依赖检查保留。文档后复核独立出具回执。

当前累计51个不同入口/config，非197项或整阶段通过。下一步可选Player.extensions及.ai-extensions同源图：先审查原进程内启动分支、私有verification-workspace、生成组件读取及无Editor依赖边界；不拿Editor图代替Player，不隐式恢复独立EXE/SDK门禁。原37项延期、人工/E5-D/长稳未验收状态保持，不进入M9。

以下为历史执行记录。

## 当前执行：生产离线AI宿主回归（2026-11-19）

原`NcmaAiEditorTests.OfflineHost`：Debug **1/1，1.60秒**（进程1.593秒）；Release **1/1，1.36秒**（进程1.358秒）。原197项来源清单中的60秒、RUN_SERIAL、标签保留，私有CTest-N/JSON各1项；仅绑定当前测试DLL、新私有repository/cwd，原生参数保持原受检路径。没有抬高超时、跳过依赖或修改断言。

每配置 **4/4用例**全部完成：捕获源码中的CPU/DX11×未配置/配置未使用两个循环展开，与完整LastTest的BEGIN/PASS/END顺序、唯一性、SUMMARY和JUnit逐项一致。另读回4份原始JSON结果，四种组合各一次，每份确认：10帧、Play确实推进、原历史保持、实际宿主、受管网络事件0；relocatedApphost/humanUiAcceptance均false。

测试使用实际进程内CPU GUI与DX11宿主，以及**生产AI工作区，不替换传输工厂**。ConfigureLocal仅保存本地测试端点和模型名称，不探测、不发送；测试不调用远程服务、不读取用户配置/密钥、不执行Python/MCP子进程或独立Editor/Player EXE。验证创建/重命名、8帧Play推进、Stop、场景字节不变、两次Undo/Redo、无诊断/未连接状态、DX11验证错误0与关闭释放。HTTP/Socket/DNS的EventSource计数0仅是受管事件观察，不能宣称操作系统防火墙或全局抓包证明；40短帧/config也不属于性能/长稳/人工验收。

### 输入复用与证据

同一捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；产品/测试源码未改，**本轮未重建**。复用前批ai-editor-first的AI=true/extensions=false直接捕获构建，其双配置0警告/错误结果保留；本次重新核对完整657产物文件字节和276实际PE配置文件项（274个Ncma点前缀+2个NcmaEngine宿主/测试复制件），不将旧构建说成本轮新编译。原生插件仍为明确记录的旧10AC输入，系统字体前后hash一致，不更新旧回执来源。

每配置独立夹具103文件/18实体目录/0reparse，含83份原复制输入及20份本批项目/结果输出；TEMP4日志文件/11目录/0reparse。输入未变、输出保留，前后完整复核旧四入口批次/全部继承历史、固定25树/8索引和正式151文件，0残留测试进程。正式EXE `F60240AE…`、journal `6FD35018…`不变，无部署/提交/推送。

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\ai-offline-first`。

- baseline SHA `22C9A56767311E06F3FA8D9F16C2FBBFB1348274FAD7A15E19D0E3E054D62716`。
- 复用build-result SHA `676DA8F415B1B3F940A7EBCCDBCDAEAC6280EC82BBEF4975FC4ED1C2A4718551`。
- final SHA `0B0FD6F9D140E4307E3C69E7C4228C4B914CCF3DDD314AA77ABE7257FF867039`，failure=null/protectedArtifactsUnchanged=true。
- `run-{配置}`保留原注册trace/命令/属性、当前绑定/PE核验、4个源用例、输入输出快照、4份原宿主报告及JUnit/完整日志hash；文档后独立复核记录在post-documentation，不改写运行结果。

当前累计49个不同入口/config（含补充分区），不是原197项全通过。下一步可选扩展Editor的extensions-only、AI+extensions两个变体：先核对源码审阅/导出及宿主/IO/原生依赖，分别准备当前捕获图，再按原60秒/RUN_SERIAL执行；不能复用AI-only图冒充扩展组合。原37项环境门禁延期，人工/E5-D/长稳及M8.7/M8未整体通过，不进入M9。

以下为历史执行记录。

## 当前执行：可选AI编辑器四入口回归（2026-11-19）

### 结果与完整覆盖

Debug **4/4，6.39秒**；Release **4/4，5.67秒**。原197项注册来源中的`NcmaAiEditorTests.Presenter`、`Credentials`、`HostLifetime`、`DomainPresenter`保留60秒超时、RUN_SERIAL和标签；私有CTest的-N及JSON各4项。只重绑当前测试DLL、私有repository与cwd，原生插件参数保持受检的原10AC路径，未提高超时、跳过依赖或删减断言。

每配置用例为 **8+6+9+9=32**，全部完成。按NCMA_AI=true、NCMA_EXTENSIONS=false和实际DEBUG条件提取捕获源码中的启用名称；两个CPU/DX11循环明确展开4个动态名称。分别解析完整LastTest中的四段日志，逐项核对BEGIN/PASS/END、唯一性、SUMMARY及JUnit；凭据与宿主共用同一harness标签，因此必须分段，不能用截断JUnit或一个混合摘要代替。

| 原入口 | Debug / Release秒 | 原断言覆盖 |
| --- | --- | --- |
| Presenter | 0.71 / 0.53 | 配置不隐式探测、模态隔离、请求与差异独立审批、重复/陈旧事件、取消重开、原Undo |
| Credentials | 0.21 / 0.19 | 替代NativeApi的合成凭据、缓冲清零/释放、取消/错误、owner/reentry、配置替换；无真实密钥窗口 |
| HostLifetime | 1.99 / 1.53 | 实际进程内CPU/DX11宿主；不合作请求保留全部owner、禁止恢复帧、显式排空后释放；内存场景/历史/测量封存 |
| DomainPresenter | 3.46 / 3.39 | UI/元数据/动画完整外发与差异审批、独立资源授权、撤权/外部字节变更/取消、原Commit/Undo/Redo |

HTTP均注入测试处理器，凭据均为测试构造；不访问用户配置/密钥、不调用真实模型。动画的三个用例启动当前捕获构建的`dotnet Ncma.Editor.Mcp.dll`本地stdio子进程，显式使用测试端点配对与授权，按原退出/清理断言收尾；不启动独立Editor/Player apphost或Python。宿主确实运行原生GUI/DX11，不以模拟宿主代替；测量合成身份及短帧循环不是正式产品包来源、真实模型、E5-D或人工验收。

### 构建、输入和保护核对

同一捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；无产品/测试源码修改。直接从捕获副本离线还原并构建`Ncma.Editor.Services.Tests.csproj`及实际Editor、MCP、Gameplay依赖，AI=true/extensions=false，隔离ArtifactsPath、no-restore/no-incremental、warnings-as-errors。Debug87.07秒/Release86.62秒含还原/PE核验，编译81.50/81.65秒，均0警告/错误；各657文件、274个`Ncma.*.dll`实际PE配置文件项（含复制件）匹配。不是全解决方案、原生或发布包重建。

测试程序集闭包、当前MCP与Gameplay复制到每配置独立夹具；只读使用原10AC插件与系统字体，前后核对哈希，不将旧原生/包回执改标当前。每配置夹具185文件/105实体目录/0reparse，TEMP7文件/17目录/0reparse；新生成场景、资产和日志均保留，复制输入字节不变。构建完整文件集、原AIContracts及所有继承历史、固定25树/8索引、正式151文件均保持；正式EXE `F60240AE…`、journal `6FD35018…`不变，0残留测试进程。

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\ai-editor-first`。

- baseline SHA `D43074CABDB71C2C9FC411A85537765313C7E2CD5298E288F65D383D63737234`。
- build-result SHA `676DA8F415B1B3F940A7EBCCDBCDAEAC6280EC82BBEF4975FC4ED1C2A4718551`。
- final SHA `5743739314F4BA251962926C8D98FC747E47E7F37CB84E80A7976E09510CD7BB`，failure=null、protectedArtifactsUnchanged=true。
- `run-{配置}`记录原命令/属性/trace、当前绑定、源文件与动态用例清单、JUnit/完整日志哈希、输入与输出快照；构建日志、binlog和全部产物保留。文档后独立复核另记录回执，不改写运行结果。

当前累计48个不同入口/配置（含补充分区），不是旧10AC历史48项，也不是全197项通过。下一步`NcmaAiEditorTests.OfflineHost`原60秒/RUN_SERIAL：新夹具复用已核验当前可选构建，CPU/DX11×未配置/配置未使用，检查编辑/Play/原历史/关闭与0受管网络事件；不替换生产传输工厂，但不发送/探测，0事件不冒充操作系统防火墙证明。原37项环境门禁、人工/E5-D/长稳仍延期或未验收，M8.7/M8未整体通过，不进入M9，无部署/提交/推送。

以下为历史执行记录。

## 当前执行：AIContracts回归（2026-11-19）

### 结果与完整用例覆盖

原`NcmaModuleTests.AIContracts`：Debug **1/1，6.86秒**（测试进程6.848秒）；Release **1/1，6.53秒**（进程6.530秒）。保留原60秒超时及原197项注册来源，新CTest目录只绑定该原入口的当前DLL与私有工作目录；ctest-N和JSON各1项。没有增加超时、修改断言或跳过缺失依赖。

每配置 **249/249用例通过**。从捕获的测试源码提取230个字面名称，核对5个插值模板及原循环值，再展开19个名称；与完整LastTest的BEGIN/PASS/END顺序、唯一性、SUMMARY及JUnit交叉核验，不依赖JUnit的截断输出。原CaseHarness继续执行独立用例后汇总失败；本轮无失败用例。

覆盖连接配置/指纹、出站字节预览与单次审批、DeepSeek响应协议/预算、连接池和缓冲租约、busy/duplicate/lifetime/disposed诊断、异常类型脱敏、取消和晚到结果、场景/动画/UI提案及Commit/Undo/Redo、工作区生命周期、连接诊断、模块/进程观测、测量输入与证据。完整日志中的8份`M87-JOINT`原联合记录额外核对：场景Transform与UI布局各1次提交，具有原提交回执和变化字节；取消/选择/修改/撤权/外部文件等6次拒绝均无伪造回执且保护字节不变。不是额外8个CTest入口或真人审批验收。

### 网络、凭据与测量边界

- 大部分HTTP请求使用注入的模拟处理器；远程配置只使用明确的测试字符串凭据，未读用户配置、密钥存储或真实模型服务。
- 原生产HTTP处理器仅访问本次测试创建的`127.0.0.1`随机端口：两个顺序请求复用同一TCP连接、完整字节一致，另验证成功响应与307不跟随第二次请求；本机请求不携带Authorization。没有外网推理、Python、gRPC worker或产品EXE启动。
- 测量输入夹具的EXE/DLL/清单是明确写入的合成样本字节，**从未执行**；`BindCurrentEditor`对测试harness的拒绝断言保留，无dotnet替代正式EXE的验收。进程观测只采样测试进程自身。
- 合成测量身份中的Release/AI等标签仅用于合同正负例，不是本轮实际包来源或构建配置证明；实际测试图的Debug/Release另以PE元数据和完整字节校验。realServiceAccepted、humanAccepted、performance/memory等未验收标记保留，不据此关闭真实服务、人工、目标机E5-D或长稳门禁。

### 构建、输出与证据

同一捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；产品/测试源码未修改。从捕获副本独立离线restore并直接构建默认`Ncma.AI.Tests.csproj`及依赖，独立ArtifactsPath、no-restore/no-incremental、warnings-as-errors。Debug80.17秒/Release79.27秒含还原/PE核验，编译本身74.58/74.19秒，均0警告/错误。各513文件、214实际Ncma PE配置文件项（含复制件）匹配；不是全解决方案、可选Editor、原生或发布包重建。

每配置独立TEMP内667文件/405实体目录/0reparse，私有cwd无文件。硬链接拒绝用例保留1组仅指向本批自有样本的硬链接别名，不将0reparse误称为无任何链接；未清理旧失败或本轮样本。构建产物、捕获源、旧CPU两轮、NoPython输入/输出、所有继承历史和固定25树/8索引完整核对保持；正式151文件、EXE `F60240AE…`、journal `6FD35018…`不变，0残留测试进程。

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\ai-contracts-first`。

- baseline SHA `2251B0E3E9911C3E6E6FC44271615EBE1A25DF89ABB8F465BBD91DAE37213800`。
- build-result SHA `9C22800AE64FCE6F89FB0FD2775CDD326D38A36A15A01DECDB761B1A4180C345`。
- final SHA `D63797E998A6214DFCA0F6FF6F6F969FE07981D6F618F521354FB284FCE3EE88`，failure=null/protectedArtifactsUnchanged/loopbackCasesVerified均true。
- `run-{配置}`包含原命令/属性/来源、249项预期名称及展开绑定、JUnit、完整日志哈希、8份联合记录和输出快照；`build-{配置}`包含完整日志、产物集和PE配置核验。文档后复核由独立post-documentation回执记录。

当前累计44个不同入口/配置（含补充分区），旧10AC的48项仍属历史，不混计。下一步核对可选AI编辑器Presenter、Credentials、HostLifetime、DomainPresenter四入口：准备当前捕获的可选构建及隔离输入，保留原60秒/RUN_SERIAL，先检查合成凭据存储、文件/原生依赖，不能沿用旧AI回执改标来源。原37项环境门禁继续延期，人工/E5-D/长稳及M8.7/M8未整体验收，不进入M9；本批无部署、提交或推送。

以下为历史执行记录。

## 当前执行：CPU模块契约回归（2026-11-19）

### 最终结果与范围

原`NcmaModuleTests`：Debug **1/1，0.99秒**（测试进程0.978秒），Release **1/1，0.91秒**（进程0.899秒）。原60秒超时及原197项清单保持；新私有注册只重绑测试DLL和工作目录，ctest-N/JSON各确认1项，没有增加超时、删断言或跳过缺失依赖。

每配置18个用例全部通过，完整LastTest日志的BEGIN/PASS/END顺序、唯一性与SUMMARY逐项匹配当前捕获源码的登记名称，另核对8,408项成功断言摘要；断言数量不是用例数量，不与18相加。原CaseHarness在独立用例边界汇总，仍保留每个用例的失败与清理语义。

覆盖：有界JSON/payload与catalog、后台提案分发、回复身份/schema拒绝、故障脱敏、16个未交付请求的背压、重复ID、超时未合作worker继续占槽、取消回调不阻塞owner、revision/撤权/替换后的陈旧结果、乱序一次性交付、排队过期不分发、Stop/排空、线程归属和模块依赖边界、4096次生命周期请求预算、全部上下文字段/无符号计数、已完成未领取结果的预算、领取前过期，以及真正分发时扣除已等待时间。

适配器全部为进程内受控模拟对象；未启动Python、HTTP/gRPC、真实模型、产品EXE、GPU或修改World。不把本机短测当性能、真实传输、人工或长稳验收。两个配置的私有工作/TEMP目录均0文件、0链接，无清理操作。

### 构建与首次准备失败

- 同一捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；产品及测试源码均未修改。
- 首目录`module-cpu-first`使用现有离线feed显式restore，从捕获副本直接构建默认`Ncma.Modules.Tests.csproj`及依赖；独立ArtifactsPath、no-restore/no-incremental、warnings-as-errors。Debug10.03秒、Release9.62秒含还原和PE核验，编译本身6.30/6.29秒，均0警告/错误。各52产物文件、4实际Ncma PE配置项一致；不是全解决方案、原生或发布包重建。
- 首次Run辅助脚本的用例方法名正则仅接受字母，漏掉`AuthoringV2`，得到17而非18，完整性检查在CTest启动前拒绝；`rows=[]`，未执行功能测试。失败final SHA `587BE229159C63C863DB1DC1992823DA9D126336D1734747A05F1D832AFAC505`保持原失败，不改写。
- 新目录`module-cpu-second`只修正辅助正则允许方法名数字，冻结首次目录完整树，重新核对成功构建全部字节/实际PE配置并复用；未改生产/测试源码、断言、既有报告，也没有重复构建。运行仍持有原捕获输入，执行器/原注册来源/新绑定及精确18用例清单均记录。

### 证据、保护与后续

成功证据：`F:\NcmaEngineRelease\source\out\verification\m8-7\module-cpu-second`；原构建与首次准备失败在同级`module-cpu-first`。

- build-result SHA `2335DAA02FD031F50D0AC02D9E924CCC51CABEDA0F22473CBAA85BFF0228DAD6`。
- 第二批baseline SHA `2EA79609103B83DD89188BE62C2C3943AD305BBE941538FCD9CB6A273A978A0E`。
- 第二批final SHA `01DB4EF5A3946F16C65DA854943E8ABDC9C2DB8596DDDD729ED0D8E0165EDE39`，failure=null/protectedArtifactsUnchanged=true。
- 每配置`run-*`包含原绑定、库存/JUnit、完整LastTest哈希、18用例/断言统计和输出快照。首次失败、此前NoPython的旧5+新2输出/Python环境及输入、所有继承历史、固定25树/8索引和正式151文件/journal均未变；0残留测试进程。EXE仍`F60240AE…`，journal仍`6FD35018…`。

当前累计43个不同入口/配置（含补充分区），复测不重复计数，旧10AC的48项仍为历史而非当前源码验收。下一步准备`NcmaModuleTests.AIContracts`：核对捕获图、文件输出、进程与本地回环HTTP测试边界，再按原60秒运行；仅允许测试合成凭据，不读取用户密钥或调用真实模型。原37环境门禁、人工/E5-D/长稳仍延期或未验收，M8.7/M8未整体通过，不进入M9；本批无部署、提交或推送。

以下为历史执行记录。

## 当前执行：默认产品无Python依赖补充回归（2026-11-19）

### 结果与精确范围

| 原入口 | Debug | Release | 原超时 |
| --- | --- | --- | --- |
| NcmaModuleTests.ApphostPartitionContracts | 通过，0.077秒 | 通过，0.061秒 | 30秒 |
| NcmaModuleTests.NoPythonProducts.NonApphost | 通过，4.243秒 | 通过，4.134秒 | 180秒 |

CTest合计Debug2/2（4.33秒）、Release2/2（4.20秒）。从原197项注册逐项保留选择器、标签、RUN_SERIAL、超时与来源；新注册的ctest-N/JSON各确认2项。没有执行整条Build、提高期限、放宽断言或跳过缺失依赖后宣布通过。

每配置完整日志10个分区契约均BEGIN/PASS/END齐全，另609项默认包保留断言通过；后者按受检清单条目、实际文件及deps文件独立推导核对，不当作609个CaseHarness用例。验证两个默认包的路径包含关系、逐文件大小/SHA、Python/模块传输依赖缺省和迁移副本；额外核验迁移前后**完整文件集及全部字节**一致，不仅核对清单覆盖项。

两个`FileShare.None`排他锁实际成功取得：受检venv的`Scripts/python.exe`和pyvenv.cfg所指同任务复制的基础runtime/python.exe。测试没有运行解释器、Python worker、真实模型或访问用户密钥。分区回执严格为`editor.validate`、`editor.smoke`、`playerNull.ticks`三项`deferred(user)`；只延期原EXE回调及派生结果，`originalSuiteAccepted=false`，包结构检查通过不代表独立EXE运行通过。

### 捕获构建与真实输入绑定

- 源码仍为捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`，无产品/测试源码修改。
- 从捕获副本独立离线restore，直接编译默认`Ncma.Modules.Grpc.Tests.csproj`及依赖；保留锁文件模式，再`--no-restore --no-incremental`、warnings-as-errors。Debug11.76秒/Release11.78秒含还原/PE核验，编译本身8.03/8.17秒，各0警告/错误；64产物文件/7实际Ncma PE配置项各自一致。不是全解决方案、原生或发布包重建。
- `PreparedPythonInputs`要求环境/输入处于原工作区`out/verification/m8-6`对应32位GUID路径；包解析要求源包在原工作区`out/package`。因此保留原`--verification-workspace`、Python绝对根/回执SHA和包索引，只重绑当前测试DLL、捕获源码参数、工作目录和临时目录；不重写回执/索引，也不以缺Python的私有目录制造通过。
- 环境`65e54d5107ee4418b9b409b148a210e3`回执SHA `B17D3FCC356D237B554A984C2ADD9E6558D5C68516F1045779F50B3581EF0108`；输入`5ada437a298d46a5acc9937edb91433c`回执SHA `907417F875655C64B21DF2356EAD7370B134AE7D234C6F46BCCABEA975A05A7D`。前后完整树、回执和两个解释器字节保持；不执行用户全局Python。
- 默认Editor及Null Player复用明确未改的10AC包，原`out/verification/m2-7/{配置}/packages.json`及源包完整树前后核对，不重标为6817新发布。测试仅创建新GUID：Debug `out/verification/m8-2/no-python-products/71bebafc52c741679982f44591d5e5a0`；Release `24d900b0b10946da8481284dfa6487d0`。各203文件/14实体目录/0链接，私有temp为0文件。
- 原输出父目录的5个历史GUID完整保护，要求每配置恰好新增1个GUID；最终目录集精确为旧5+新2。未清理任何旧失败、输出或日志。

### 证据与下一步

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\no-python-products-first`。

- baseline SHA `A96BB23237C4BC82DF28B50229A8CF537661D323CE3AF18F816438A027D3567A`。
- run-baseline SHA `72B07A947357A604FF664F38D5E01F674D5CEA0D30844427F22CF846CDA4C5CF`。
- build-result SHA `EA6C2659295B44F27ED5E961CED8D3BB856CA73C4BD9074E8227F3035AF8C753`。
- final SHA `42656FFB35B9DD52A3491E57A7165F507624DFB39A713BF2E8D066CD253BC861`，failure=null/protectedArtifactsUnchanged=true。
- `run-{配置}`含原命令/属性与绑定、ctest-N/JSON、JUnit、完整LastTest日志哈希、分区回执及输出快照；`build-{配置}`含完整构建日志和产物/PE配置核验。此前Player三轮、继承历史/失败、固定输入、正式151文件与journal均未变；EXE仍`F60240AE…`，journal仍`6FD35018…`。

当前累计42个不同入口/配置（含补充分区），复测不重复计数；旧10AC的48项仍为历史，不混计。下一步准备`NcmaModuleTests`的CPU模块契约，核对当前捕获直接图与间接IO后，按原60秒执行队列、超时、取消、生命周期和回复归属原断言。原37项环境门禁仍延期，人工/E5-D/长稳未验收，M8.7/M8尚未整体验收，不进入M9；本批未部署、提交或推送。

以下为历史执行记录。

## 当前执行：Player补充回归（2026-11-19）

### 最终结果与边界

| 原入口 | Debug | Release | 原超时 |
| --- | --- | --- | --- |
| NcmaPlayerTests.ApphostPartitionContracts | 通过，0.073秒 | 通过，0.069秒 | 30秒 |
| NcmaPlayerTests.NonApphost | 通过，42.580秒 | 通过，40.233秒 | 120秒 |

第三轮CTest合计Debug2/2（42.66秒）、Release2/2（40.31秒），从原197项清单选择精确两个入口，标签/原超时/回溯保留；ctest-N各2项。没有执行整条Build入口、提高超时、替换断言或因依赖缺失宣布通过。

完整日志逐项核对：每配置10分区契约+38外层case全部BEGIN/PASS/END齐全，0失败。原results.json列出66条功能摘要，与外层case不是一一对应，不相加作为测试总量。保留真实DX11、Jolt碰撞/角色/跳跃、根运动、攻击/连击/伤害/回滚边界、模拟组合0/1/8/32角色、ASCII/二进制FBX导入与蒙皮、运行资产闭包、五类发布包检查、迁移/篡改拒绝和资源回收。两种FBX运行包分别完成32次进程内Play/Stop，场景字节和包租约释放断言通过。

分区回执精确记录以下12项deferred(user)：UnrelatedCwd、PhysicsNull/PhysicsDx11及各自Tamper、PackageNull/PackageEditor/PackageTamper、PackedAsciiNull/PackedAsciiDx11/PackedBinaryNull/PackedBinaryDx11。只延期实际EXE回调及派生进程结果，其他断言继续执行；originalSuiteAccepted=false，不把进程内调用算作独立EXE验收。

K7诊断保留synthetic=true、320×240、32预热/32样本/32生命周期，第三轮Debug/Release归因与PE配置一致；budgetAccepted/manualAccepted/longRunAccepted均false。不是GTX1060/RX580目标机E5-D、人工内容或长稳通过，也不宣称全域零分配。

### 构建、输入与两轮历史问题

- 源码仍为捕获`22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`，无产品/测试源码修改。
- 第一轮辅助脚本保留了旧`@srArgs`变量名，在实际restore调用前失败；无编译或测试。`player-regression-first/build-result.json` SHA `6BE69447E82063059803321D778D848CCB596C5F2F8925E770D5265C3FFDEFE8`原样保留。
- 第二轮修正脚本后，从捕获副本独立离线restore，直接编译默认`Ncma.Player.Tests.csproj`及依赖，`--no-restore --no-incremental`、warnings-as-errors；Debug66.97秒/Release66.04秒（含还原/PE核验），均0警告/错误。每配置446文件、177实际Ncma PE配置项一致，不是全解决方案/原生/包重建。构建回执SHA `65589CA1D0F2E80DDF6EECFB3C618CF7AB38D8FF0339B23A3622602E4FBD5B31`。
- 第二轮功能入口Debug2/2（42.08秒）、Release2/2（39.95秒）及完整保护审计通过，final SHA `019312A774841F77C48FC95E4EFC3701FAE978C24D25C96F2B62B6587A852CC6`保留。但后续读取原profile发现ActionJoint通过`windows-ninja-release`路径推断配置，私有`native`路径使Release报告误标Debug；实际程序集/原生字节核验仍为Release。**不接受第二轮报告的配置归因，不改写报告或原final。**
- 第三轮新建`player-regression-third`，冻结前两轮完整树、复用同一成功构建；改用`native/windows-ninja[-release]/m2/plugins`测试约定路径，并额外核验原profile配置和未验收标记。路径不是PE配置证明，完整文件哈希与程序集配置仍独立核验。
- 私有输入包含当前Player.Tests/Player.App图、当前Gameplay.Sample DLL/deps、两份捕获FBX、明确复用未改10AC的原生插件和五种发布包索引。索引不重盖来源SHA；完整包/源树只读核验，测试仅在新副本上构造篡改负例。`--verification-workspace`显式绑定私有根，所有生成内容限于该根的`out/verification/m2-7/{配置}/tests-*`和`out/package/m3-9/{配置}`，不写固定输入、捕获源或正式安装。
- 每配置最终夹具1121文件/184实体目录/0链接，950个新输出文件；temp目录0文件，未执行清理。

### 证据与下一步

最终证据：`F:\NcmaEngineRelease\source\out\verification\m8-7\player-regression-third`。

- baseline SHA `87A4F2DF5DAA4449AE4F87816A64D07D2C1CEDD78227AE99EC63C624D2660E43`。
- final SHA `64039E27251BFE24CA93F738A2C2754D403EF0C74170D5B28089BA004BC28A9F`，failure=null/protectedArtifactsUnchanged=true。
- 原注册绑定、ctest-N/JSON、JUnit、完整LastTest.log哈希、原分区/功能/profile报告和快照均在`run-{配置}`及`registry-{配置}`。两轮旧证据、此前SceneRendering及继承历史、固定输入、正式151文件和journal均未变，0残留测试进程；正式EXE仍`F60240AE…`，journal仍`6FD35018…`。

当前累计40个不同入口/配置（含补充分区），复测不增加不同入口数；旧10AC的48项仍是历史，不混计。下一步准备`NcmaModuleTests.NoPythonProducts.NonApphost`与`ApphostPartitionContracts`：先核对Python环境回执/解释器锁、私有包索引包含关系，保留原180/30秒及RUN_SERIAL；三个独立EXE边界继续延期。原37项延期门禁、人工/E5-D/长稳不变，M8.7/M8尚未整体验收，不进入M9；本批无模型/密钥访问、部署、提交或推送。

以下为历史执行记录。

## 当前执行：SceneRendering基础补充回归（2026-11-18）

### 最终结果与范围

| 原入口 | Debug | Release | 原超时 |
| --- | --- | --- | --- |
| NcmaSceneRenderingTests.ApphostPartitionContracts | 通过，0.071秒 | 通过，0.064秒 | 30秒 |
| NcmaSceneRenderingTests.NonApphost | 通过，2.455秒 | 通过，2.316秒 | 60秒 |

CTest合计Debug2/2（2.53秒）、Release2/2（2.38秒）。从原197项注册逐项保留选择器、标签、超时和原回溯，只重新绑定当前测试DLL与隔离工作目录；两份ctest-N均确认2项。没有增加超时、跳过缺失依赖后判通过，或执行整条Build入口。

完整LastTest.log而非被截断的JUnit输出核对：每配置10个分区契约、147个基础外层case均BEGIN/PASS/END齐全且0失败。覆盖生成元数据、场景严格schema/原子拒绝与保存、资产租约/显式闭包/运行包、环境配置与生命周期、Play/Stop隔离、ECS启动选择和组件查询、4096规模联合查询及缓存。**147是外层case数量，其中一个case只执行夹具准备，`editor.invalid-dependency`独立Editor调用仍明确`deferred(user)`；不将其外层PASS解释为该EXE检查通过。** 分区回执精确一项、originalSuiteAccepted=false。

原缓存测试保持正常GC及严格0B：256对象、4096次读取，Debug1.5766ms/Release0.9979ms，线程分配均0B；原报告gpuSceneRendering=false/g4Accepted=false。只是本机微测试，不是GPU、目标机E5-D或长稳验收。

### 构建、夹具与失败归因

- 仍使用捕获`22048789b7394dfd9ae8232aa1fee297`，源码SHA `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`；产品/测试源码未修改。
- 首批仅直接构建捕获副本的`Ncma.Scene.Rendering.Tests.csproj`及其依赖：独立离线restore，再`--no-restore --no-incremental`编译；Debug68.83秒/Release69.30秒（含还原和PE核验），各0警告/错误。每配置492产物文件、199实际Ncma PE配置检查，不混用Debug/Release。不是全解决方案、原生或发布包重建。
- 首次准备错误地假定捕获集含`Build.bat`，复制时失败，**未执行CTest**。`scene-rendering-first/final.json` SHA `4AC0EC4B1EA866E15782A28BCF2C959295A16F2166E711AA26644AD9CD20F7E5`保持原失败，未重写或改判。
- 第二批新建`scene-rendering-second`，冻结第一次完整树，复用成功图后再次核对全部字节和PE配置。`fixture-{配置}/managed/Ncma.Scene.Rendering.Tests/bin/{配置}/net8.0`保留原目录形态，所有生成内容写入各自`out/verification/m3-4`。定位标记取自受保护的`render-main-third/fixture-{配置}/Build.bat`（SHA `C7246DCEF02C27939BFFA37C62D9428FD5F0E8F9A8A2B7FE62B0F8341044B9F3`），**仅复制，不执行，不是编译输入**。
- 这些测试自行生成合成资产和包，不依赖真实模型或GPU插件；“缺插件”负例保留明确不存在的目录，没有伪造可用插件。每配置夹具共299文件/488实体目录/1个自身拥有的拒绝测试junction，其中230文件为新测试输出；链接只记录、不遍历、不清理，目标在同批夹具内部。temp目录0文件。

### 证据与后续

证据根：`F:\NcmaEngineRelease\source\out\verification\m8-7\scene-rendering-second`；首次失败与构建位于同级`scene-rendering-first`。

- 首批构建回执：`5AB6195C6C8AD999C35633AC20BBF9F962FF9E388B104F047CDA450B46C35780`。
- 第二批baseline：`376436B8FF25222B3749A5DC749B75899A611E9A45D603B24136F3D711F28E9A`。
- 第二批final：`EB9E3BFD2B2CB552D4CF3412EDFDD28BAE8CE9AE144B97137D677B07BD8FA69A`，failure=null/protectedArtifactsUnchanged=true。
- `run-{配置}`包含原注册绑定、ctest-N、JUnit、完整日志哈希、分区/缓存报告及输出快照；第一批树、之前Main与全部继承历史、固定输入、正式151文件和journal均保持不变，0残留测试进程。EXE仍`F60240AE…`，journal仍`6FD35018…`。

当前源码累计38个不同入口/配置（含补充分区）；旧10AC的48项为历史，不混计。下一步核对`NcmaPlayerTests.NonApphost`和分区契约的捕获构建、资产/原生/包依赖以及显式私有`--verification-workspace`，再按原120/30秒运行；其12个独立apphost调用边界仍延期。原37项延期门禁、人工/E5-D/长稳不变，不进入M9、不宣称整阶段通过；本批无模型/密钥访问、部署或Git写入。

以下为历史执行记录。

## 当前执行：Main主渲染补充回归（2026-11-18）

### 最终结果

| 原入口 | Debug | Release | 原超时 |
| --- | --- | --- | --- |
| NcmaKernelReferenceCapture | 通过，0.49秒 | 通过，0.67秒 | 30秒 |
| NcmaRenderingTests.NonApphost（Main） | 通过，149.01秒 | 通过，142.87秒 | 240秒 |

CTest总耗时Debug **2/2，149.51秒**，Release **2/2，143.56秒**。原197项清单不改，新注册每配置2项经 `ctest -N` 和JSON核对；保留原DEPENDS、kernel_reference_image的FIXTURES_SETUP/REQUIRED及标签，未用复制参考图或伪造通过替代前置测试。kernel输出根全新且运行前不存在输出文件，旧参考图和前两轮图不覆盖。两配置新RGBA均262144字节，SHA256 `9A4127CA4D39677096EC52DB0A571CE279C4CC0EDFC0948CA6E249AD31BD48A7`，与此前受保护参考一致。该kernel共享数值shader，不标为独立算法oracle。

Main原完整补充分支执行完成：图验证、实际shader编译/反射、Tone/Bloom、UI、材质、IBL、环境预设与编辑宿主、重定位程序集探针、静态/绑定姿态/计算蒙皮、动画图/混合/层/Montage/根运动/Jolt、自定义管线、缩放GUI及32次图形生命周期。保留原拒绝路径、资源归零与DX11 API0警告/0错误检查。主图对kernel和legacy的最大/平均通道误差均0；64帧缓存提交两配置线程/进程分配均0B，只说明该窗口，不是全引擎零分配声明。

真实ASCII/Binary FBX的CPU/GPU位置最大误差分别约1.12e-8、9.54e-7，最大法线角差约0.0396/0.0343度，保持原容差及无CPU蒙皮顶点上传检查。环境产品父报告606检查/config，8个隔离程序集探针单列原检查和哈希，不重复加总。内嵌M6报告128次服务生命周期、32次Reload、32次求解后fail-stop完成；其synthetic/manual/target/budget/longRun标志仍不代表正式验收。测试使用本机RTX 5060 Ti、256×256参考输出，**不是GTX1060/RX580、1080p大世界路径E5-D验收**。

原Main集合18个独立apphost调用边界/config全部明确 `deferred(user)`：2个环境宿主、2个Montage Player、14个环境产品正/负例。它们没有运行，不将该补充入口改称原完整门禁通过。原24项PowerShell5.1与13项完整apphost门禁仍延期。

### 输入闭包与构建

捕获仍为 `22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。无产品或测试源码改动，原Rendering.Tests直接图239个实际Ncma PE文件项/config完整字节与配置重新核验。

额外从捕获副本直接离线还原/构建Shader.Cook：Debug19.33秒、Release19.62秒（还原、构建及产物核验合计），均0警告/0错误、20个实际Ncma PE文件项/config、89产物文件。构建在第二轮完成，第三轮完整复核后复用，未再编译；不是全解决方案或全69项目重建。原生、导入器和发布包仍明确复用未改10AC，同配置原包索引不改签。

新夹具按原调用关系使用 `out/native/windows-ninja[-release]/m2/plugins`，原M6测试仍按该目录名判定配置；同时独立核验实际PE配置，未把Debug依赖冒充Release。额外绑定CPU对照NcmaNative、pose/import/physics库、四份捕获FBX、三份捕获JPEG、ProggyClean与Windows中文字库，以及完整Editor/Player构建输出、Gameplay和Shader.Cook。私有 `fixture-*/out/bin` 复制完整受检Editor包，包含原部署清单；不是正式安装目录。原包和输入运行前后字节相同。

### 两次失败及修正，不覆盖历史

1. `render-main-first`：辅助函数 `RmDir` 被PowerShell内置 `rmdir` 别名优先解析。在尚不存在的新 `fixture-Debug` 路径处以ItemNotFound拒绝，没有删除文件，构建与测试均未开始。改为 `MainNewDirectory` 并检查CommandType=Function，不移除别名或绕过保护。原final SHA256 `2671103080CDF945585AC69961B27427E4187DA55FE9964C66F1A235B4AD26D3` 保持失败，原脚本保留，不再执行。
2. `render-main-second`：双配置Shader.Cook编译与kernel前置通过；Main分别44.48/38.16秒在环境编辑宿主处因私有out/bin缺 `deployment-manifest.json` 失败。此前复制assets仅适合较小入口，不满足完整部署读取合同。余下用例未达到，不能记通过。原final SHA256 `2765F20D2EC271F3DA5F3D44DF94B18BA79FFF3B279F587261A975FC2B1A802E` 仍失败，protectedArtifactsUnchanged=true；388文件/160目录/1自有负例junction/config原样保留。
3. `render-main-third`：只修正新目录的完整包输入绑定，复用已核验cook图；没有放宽清单验证、断言、计时或apphost边界。重新跑完整两配置后通过，两轮失败及产物均纳入全量保护。

### 交付证据和下一步

最终证据根 `out/verification/m8-7/render-main-third`：

- baseline SHA256：`B00EB41E31F1727628CFA5073E6E58C816BDCBD5863F1D25CCC01AD4492DBDDC`。
- final SHA256：`7A16D7A90E1F1A2985AB48AFFE4D13054C59E46FD07B50C4C924E853F594D55B`；failure为空，protectedArtifactsUnchanged=true。
- 每配置run目录含命令/trace/原属性、完整输入与产品哈希、构建引用、JUnit/完整LastTest、主图/FBX/环境/M6及18个延期边界记录。结果1690文件、773物理目录、1个指向本批自有负例数据的junction/config；审计记录链接、不遍历、不清理。另有独立kernel根3文件/config。
- 六文档修改前完整备份；修改后收尾记录见同根 `post-documentation.json`。

全量审计确认旧冻结、前一批恢复及此前证据、两轮失败、固定输入、正式151文件与journal均未改，0残留测试进程。正式EXE仍F60240AE、journal仍6FD35018。当前定向 **36个不同入口/config**：本轮只净增Main，kernel重复不再计数；旧10AC48项仍作历史，不混计。无模型/密钥访问、部署或Git写入，M8.7未整体验收。

下一步优先核对 `NcmaSceneRenderingTests.NonApphost` 的当前捕获项目图、测试夹具写入根和唯一 `editor.invalid-dependency` 延期边界，准备独立输入后继续回归；随后核对Player补充入口。不提前进入M9，不自动恢复37项延期门禁，人工/E5-D/长稳仍未验收。以下为历史批次。

## 当前执行：四档图形恢复联合补充回归（2026-11-18）

### 结果和执行范围

| 补充入口 | 质量/阴影分辨率 | Debug | Release |
| --- | --- | --- | --- |
| GraphicsRecoveryJoint.NonApphost | High / 2048 | 通过，37.04秒 | 通过，32.91秒 |
| GraphicsRecoveryJointOff.NonApphost | Off / 0 | 通过，35.61秒 | 通过，31.97秒 |
| GraphicsRecoveryJointLow.NonApphost | Low / 512 | 通过，36.20秒 | 通过，32.27秒 |
| GraphicsRecoveryJointMedium.NonApphost | Medium / 1024 | 通过，35.94秒 | 通过，32.35秒 |

CTest总耗时Debug **4/4，144.79秒**，Release **4/4，129.51秒**。原注册TIMEOUT=300、原隔离子进程120秒均保留，未放宽断言或缺依赖跳过；原197项清单未改，新注册各4项经 `ctest -N` 与JSON逐项核对。四项各1218个父报告检查/config，不把子探针计数再盲目加到父报告。

每配置32个隔离产品程序集探针：四档×ASCII/Binary真实FBX×Editor、DX11+物理Player、Null+物理、纯Null。每个Editor探针2410项、Null+物理17项、纯Null5项；Player为1959至1968项，包含随实际帧变化的回调检查，不能当固定case总数。Null+物理只加载NcmaPhysics，纯Null不加载原生模块；Player保留无Editor/MCP/GUI隔离验证。所有探针的原模块哈希/卸载断言通过，图形探针API0警告/0错误。

原负载保留真实FBX模型/动画，同时明确增加**合成0.5m/s根运动伴随角色**，不是把合成角色称作真实FBX运动。三种默认/自定义管线检查：真实提交后的受控异常、GPU租约导致清理拒绝、替换准备失败、显式再次批准恢复、原World/图时钟/求解序号/私有C#进度/HUD实例与值保持、恢复前后精确画面和顶点、窗口暂停/尺寸变化及第二次恢复。Editor重复Play/Reload/Stop后恢复原Edit字节、历史和画面；缺资产闭包继续拒绝，不静默降级。

这些故障和窗口输入为受控测试观察，**不证明物理设备丢失或人工窗口操作验收**。每项ASCII/Binary×四种产品的8个独立apphost边界有唯一 `deferred(user)` 回执，共32/config；没有运行其独立EXE及CLI成本/拒绝分支，不能将原完整四项门禁改判通过。此32为调用边界数，不是另增32个延期测试入口。

### 开发成本观察，不是E5-D验收

每配置16个图形探针：Editor各9个、Player各6个非截图展示窗口，共120个窗口，每个8帧预热+16帧采样；各探针另有3个运行窗口，共48个窗口，每个12帧预热+100个真实提交的固定步样本。报告保存实际GPU来源帧/代次、CPU/分配与资源观察，原断言检查不重复上传、无资源数量增长及一步一次推进。

`ecs-e5-d-running-development-v3-gpu-snapshots`原始样本完整保留；时钟为合成输入，未测帧节奏，`formalCohort=false`、`targetPerformanceAccepted=false`、`memoryAcceptance=pending`。不把这4800个运行样本/config当作目标硬件、代表性大世界路径、30fps或零分配验收。

### 输入和证据保护

仍使用捕获 `22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。无产品/测试源码修改或新构建；复用既有默认Rendering.Tests图，完整字节与239个实际Ncma PE配置文件项/config重新核验。原生、导入器及四种同配置产品包明确复用未改10AC，不宣称新发布。UiFixture、两份捕获FBX、字体/assets和包索引均在新目录绑定；直接系统DLL哈希前后相同，Windows API-set仍是外部系统依赖。

证据目录：`out/verification/m8-7/render-recovery-first`。

- `baseline.json` SHA256：`94C55E01A3402D928AE6F263334E33C28571BBD1A9296B5E98666D79DD6B1B37`。
- `final.json` SHA256：`85632E7C66F3A3A5AE13306E1FF19841818BBF52D8AAB0CEC3890220E3A2F8F5`，failure为空，protectedArtifactsUnchanged=true。
- `run-{Debug,Release}`保存原命令/trace/属性、改绑输入与DLL配置、JUnit/完整LastTest哈希、父子报告及延期边界；输出各4640文件、569物理目录、0链接。
- 文档更新前六文件完整备份；收尾哈希与审计见同根 `post-documentation.json`。

完整保护确认前一批Joint/HUD/渲染与失败证据、固定输入、旧参考图、正式151文件及journal未变，0残留测试进程。EXE仍F60240AE、journal仍6FD35018。当前定向覆盖 **35个不同入口/config**（含补充分区）；旧10AC48项仍仅作历史，不混计。无模型/密钥访问、部署、提交或推送。

**下一步**：核对 `NcmaRenderingTests.NonApphost`（Main）原kernel reference fixture/DEPENDS、legacy参考、导入器与静态/动画资产绑定，使用受保护的新参考图准备独立输入，再进行主渲染补充回归；不重跑固定输出、不覆盖参考图、不删fixture要求。原37延期门禁、人工/E5-D/长稳边界不变，M8.7未整体验收，不进入M9。以下均为历史批次。

## 当前执行：FBX/HUD与阴影联合补充回归（2026-11-18）

### 范围与结果

| 补充入口 | Debug | Release | 每配置父报告 |
| --- | --- | --- | --- |
| SceneUiJointProducts.NonApphost | 通过，20.15秒 | 通过，18.68秒 | 856项检查 |
| ShadowJointProducts.NonApphost | 通过，23.46秒 | 通过，21.24秒 | 904项检查 |

CTest总耗时Debug **2/2，43.62秒**；Release **2/2，39.93秒**。每项原注册TIMEOUT=300，本轮未修改原超时，也未从30秒提高到300秒；原m87-supplemental/non-apphost标签、数值和生命周期断言均保留。父/子报告分别保存，不盲目相加。

ASCII与Binary FBX均通过实际导入和非静态动画检查。每配置12个隔离产品程序集探针覆盖Editor/Player/Null，执行真实FBX蒙皮、IBL、Bloom、HUD与默认/几何替换/整管线替换三种模式。Editor按原测试提交64步真实动画并检查画面变化，保留精确Undo/Redo、HUD换代只影响自身像素、Play/Reload/Stop、视口调整、资产闭包负例、DX11 API0/0和原生模块卸载。ShadowJoint另有每配置6份High/Off切换记录，Off不新增阴影绘制且画面改变，原历史恢复检查通过。

子探针计数按实际输出登记：Joint的Editor/Null每种FBX为115/18；ShadowJoint为137/21。Player检查包含逐渲染帧回调，本轮计数56至61，不据此宣称缺失固定用例，也不把它们当固定case总数。每个Editor探针保留三个模式各16帧的成本观察与不重复上传/创建检查，`fullPerformanceAccepted=false`、`gpuOriginFrameKnown=false`；这些不是目标机E5-D性能验收。

两项各有ASCII/Binary×Editor/Player/Null六个apphost边界，总计12个/config，均有完整且唯一的 `deferred(user)` 回执。未启动独立产品EXE，未生成其日志；**补充范围通过不等于原完整两项门禁、人工或整阶段通过**。

### 输入与保护

同一捕获 `22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。复用之前0警告/错误的默认Rendering.Tests直接图，完整字节和239个实际Ncma DLL文件项/config的编译配置重新核对；无新构建、产品或测试源码修改。

在全新 `render-joint-first/fixture-{Debug,Release}` 根内绑定两份捕获FBX：`blender_279_sausage_6100_ascii.fbx`、`blender_279_sausage_7400_binary.fbx`，以及原测试按相对关系定位的根目录 `NcmaImportKernel.dll`。导入DLL对应Debug哈希82EE5461、Release哈希675A7FEC；直接系统DLL运行依赖已核对前后哈希，Windows API-set解析仍由系统负责，不宣称密闭系统依赖。字体、Gameplay、shader/assets、原包索引与三个产品仍按既定方式隔离；Build.bat/CMakeLists只作定位标记，不执行。

原生插件与包明确为未改的10AC同配置产物，未冒充新源码发布；新CTest注册仅改绑测试DLL、插件、输出与cwd，`ctest -N`和JSON各2项，原197清单未改。复制输入运行前后完全一致。输出每配置1770文件、205物理目录、0链接；旧kernel参考图未运行、未覆盖。

### 证据与后续

证据根：`out/verification/m8-7/render-joint-first`。

- `baseline.json` SHA256：`616B819B01CF1231417B5DF18795BC05ABCE8955FF703B6C38FD6EE154F47773`。
- `final.json` SHA256：`524D0F34F83CC921BF7C71D8A272436ED9B430F90CE825B07EFD9FE5777F275E`；failure为空、protectedArtifactsUnchanged=true。
- 每配置run目录记录原命令/改绑、产物与输入哈希、原始LastTest/JUnit、父/子报告、12个延期边界、成本观察和阴影切换哈希；文档收尾见 `post-documentation.json`。

完整保护审计确认此前HUD/渲染及失败证据、固定输入、正式151文件和journal保持，无残留测试进程。正式EXE仍F60240AE、journal仍6FD35018。当前累计 **31个不同入口/配置**（含补充分区），旧10AC48项仍为历史，不混计。下一步核对GraphicsRecoveryJoint各质量档位及其额外物理/根运动/发布包依赖，再运行新的补充回归；37项延期门禁及人工/E5-D/长稳边界不变。无模型/密钥访问、部署、提交或推送，M8.7未整体验收，不进入M9。

## 当前执行：最新修改复核与HUD重定位/发布（2026-11-18）

### 检查结论与边界

用户要求先检查最新修改再推进。已复核最新工作流宿主、DX11基线的权威结果与哈希、相关CMake补充入口、显式apphost分区、交互/发布及其隔离子探针、动画报告防覆盖规则。所审范围没有发现新的阻断缺陷；这不是全仓库穷尽审计。当前源码与捕获22048789/source6817保持一致，本轮不修改产品或测试源码，不新增构建。

关键确认：分区只包住原独立EXE启动代码，默认null分区仍执行原断言；补充入口必须交付完整且不重复的延期边界回执。保留原像素、Undo/Redo、Play/Stop、游戏逻辑交互、原生释放与Player程序集隔离检查。UiFixture虽在Rendering.Tests依赖图内，但未作为主运行目录依赖复制，因此本轮明确另外绑定同配置的 `Ncma.Gameplay.UiFixture.dll` 与 `.deps.json`，没有使用缺依赖跳过策略。

### 实测结果

| 补充入口 | Debug | Release | 每配置报告 |
| --- | --- | --- | --- |
| SceneUiRelocatedInteraction.NonApphost | 通过，5.03秒 | 通过，4.72秒 | 父报告417项；Editor/Player/Null子探针48/26/4项 |
| SceneUiPublicationProducts.NonApphost | 通过，6.50秒 | 通过，6.05秒 | 父报告398项；Editor/Player/Null子探针18/8/4项 |

CTest总耗时Debug **2/2，11.54秒**；Release **2/2，10.78秒**。原180秒、m87-supplemental/non-apphost标签和全部原断言保持。父报告与子探针计数分别登记，不直接相加（交互父报告已经纳入子检查）。每配置各6个隔离产品程序集探针均有完整回执，Player/Null不加载Editor/MCP/GUI，Null无原生模块；有图形的探针保持原DX11 API0/0及卸载断言。

六个独立EXE边界/config分别为interaction.editor/player/null和products.publication.editor/player/null，均准确记录 `deferred(user)`；没有独立EXE日志或启动。**这两项是补充范围通过，不是原完整宿主、独立产品EXE或人工验收通过。** 交互使用合成平台事件，不代表真人交互或目标机性能验收。

### 输入、输出与证据

复用render-baseline-first默认Rendering.Tests直接图，之前两配置0警告/错误的结果保持；本轮重新核对完整产物和每配置239个实际Ncma DLL文件项（含复制件）的PE编译配置。源捕获仍为 `22048789b7394dfd9ae8232aa1fee297` / `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7` / manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。

原生插件、editor/playerDx11/playerNull包与索引明确复用未改的10AC同配置产物，不冒充本轮重新发布；私有根绑定字体、shader/assets、Gameplay.Sample及UiFixture。Build.bat/CMakeLists仅定位标记，不执行。原197清单保持，新 `ctest -N` 和JSON各登记2个补充入口，仅重绑测试DLL、插件路径、输出及cwd。所有复制到夹具的输入运行前后完整一致。

证据目录 `out/verification/m8-7/render-hud-first`：

- `baseline.json` SHA256：`2D9D78116E954DBEA5551A1972BF86B64080AC480C353D89964A7C5AA6D4DFA0`，含检查范围、逐文件源码绑定、旧渲染快照及六份文档备份。
- `final.json` SHA256：`F2AE5C3D1C7D37779A098CDEE3B0D047EB4F2337E87C9961E0272FD5564DCE89`，failure为空、protectedArtifactsUnchanged=true。
- 每配置run目录保留原命令/改绑、实际配置、完整LastTest/JUnit哈希、父/子探针及边界回执；输出各741文件、101目录、0链接。文档收尾记录见 `post-documentation.json`。

旧render-baseline-first注册失败18D21及构建39153、整个render-baseline-second、此前工作流/服务证据、固定输入、正式151文件与journal全部保持，无残留测试进程。正式EXE仍F60240AE、journal仍6FD35018；两份kernel参考未重跑或覆盖。

当前累计 **29个不同入口/配置**（含补充分区），旧10AC48项保持历史、不得混计。下一步先核对FBX/HUD Joint与ShadowJoint的导入/资产/脚本及产品依赖，再在新根执行；24项PowerShell5.1、13项完整apphost及人工/E5-D/长稳边界不变。未访问模型/密钥，无部署、提交或推送，M8.7仍未整体结束，不进入M9。

## 当前执行：首批 DX11 渲染与 HUD 宿主分区（2026-11-18）

Debug **6/6，16.97 秒**；Release **6/6，16.00 秒**。无跳过，原超时分别为 30/30/60/120/120/180 秒；不提高超时、不修改测试断言。

| 入口 | 每配置验证内容 |
| --- | --- |
| ApphostPartitionContracts（补充） | 12 个用例，包括未知/重复边界、子探针回执和失败后继续执行 |
| NcmaKernelReferenceCapture | 在新根生成 256×256 RGBA，各 262,144 字节；DX11 校验 0 错误/警告，活动资源计数为 0 |
| SceneUiSurfaces | 24 项透明 HUD、像素合成、缓存及释放检查 |
| ShadowPresets | 91 项阴影预设检查 |
| ShadowFilterImages | 38 项检查，含 12 张整图与解析深度参考的比较 |
| SceneUiHosts.NonApphost（补充） | 586 项检查；保留原 HWND/GPU 与隔离程序集探针。Editor、Player、Null 三个独立 apphost 边界各记延期 |

**两种参考不要混淆。** Kernel-only 参考图两配置 SHA256 均为 `9A4127CA4D39677096EC52DB0A571CE279C4CC0EDFC0948CA6E249AD31BD48A7`。它与渲染器共享数值 shader，并非独立的算法基准；阴影滤波测试才使用独立解析深度参考。本批没有运行 Main 综合比较。

**输入与隔离。** 从 22048789/source6817 捕获副本显式本地还原并构建默认 Rendering.Tests 直接项目图。Debug 78.93 秒、Release 77.99 秒，均 0 警告/错误；实际检查各 239 个 Ncma DLL 文件项的程序集配置。原生 kernel/插件及 editor、playerDx11、playerNull 发布包显式复用先前 10AC 同配置产物；两份捕获的源码差异只涉及三份动画测试文件。未重建这些原生/发布产物，未将旧回执改标。配置独立的测试根绑定字体、Gameplay DLL/deps、插件、程序集旁及私有 out/bin 的资源和原包索引。CMakeLists.txt、Build.bat 仅作定位标记，均未作为构建入口执行。

**证据。** 首次注册文件的 `set_property(TEST …)` 在 `ctest -N` 失败，未执行用例；初始产物和失败 `18D21B58` 保留于 `out/verification/m8-7/render-baseline-first`。第二批改用生成注册文件的 `set_tests_properties`，重新核对原 197 清单中的命令、属性，在新根执行并保存完整日志、JUnit、产品/输入哈希和输出。参考图位于 `out/verification/m8-7/render-baseline-second/fixture-{Debug,Release}/out/verification/m2-8/kernel-{Debug,Release}/reference.rgba`（配置同名配对）。每配置渲染输出清单 462 个文件。最终 `render-baseline-second/final.json` SHA256 `EAC257BBD3166E1DE639E456B7661A7CD95ED0077C43C9B24B4C5F901878E5C8`，failure 为空、保护审计通过。正式 151 文件、journal、固定支持树及旧证据均保持。

当前定向累计 **27 个不同入口/配置**（前 21 + 本批 4 原入口及 2 补充入口），不等于 27 个完整产品门禁或 M8.7 整体验收。下一批核对 HUD RelocatedInteraction、Publication 的原始夹具、脚本和产品依赖后，在新目录运行对应 NonApphost 入口；后续综合比较保留 kernel fixture 的预期语义，不能覆盖本批结果或历史目标。24 项 PS5.1、13 项完整 apphost 继续延期，人工、E5-D 与长稳仍未验收。没有更新正式 EXE、提交或推送。

## 当前执行：工作流宿主双配置回归（2026-11-18）

| 原入口 | Debug | Release | 实际覆盖 |
| --- | ---: | ---: | --- |
| OriginalHost | 14/14 | 14/14 | 本机 MCP/命名管道、独立审批、回执、撤销，以及原 GUI 两帧绘制与读回 |
| ContinuationHost | 29/29 | 29/29 | 实际账本与 presenter、来源失效、租约停止与关闭重试；作业执行是合成的 |
| DomainSourceHost | 12/12 | 12/12 | 场景/资产来源区分、UI 外部编辑冲突、重新审批与 Undo 保留 |

CTest 耗时 Debug **27.20 秒**、Release **27.43 秒**，保留原 180 秒、串行及各自标签。两配置完整日志中的 55 个 BEGIN/PASS/END 与 JUnit 终态互证，无跳过。每配置保留一份 3,686,454 字节的工作流界面读回 BMP；不以这两帧评定目标机性能。

同一 22048789/source6817 捕获，复用默认 Editor.Services.Tests 依赖图；启动前核对完整产物及每配置 271 个 Ncma DLL 文件项的实际配置，无新增构建。测试程序集、真实 MCP 运行目录、Gameplay.Sample 的 DLL/deps 及审阅所需的八个脚本分别绑定至全新的配置夹具；脚本用于字节核验，不作为本批 worker 执行。原始平台/渲染/GUI/GLFW 插件和系统字体在运行前后核对。只重绑测试 DLL、夹具根及 cwd，不修改共享输入。每配置输出快照 382 文件、256 目录、0 链接。

证据：`out/verification/m8-7/workflow-hosts-first/final.json`，SHA256 `C34A889EB27D94E2C9C57B24E2BDB6FEAE77AE17E1AC4B745E281C7365BE6D73`；同目录保留两份完整 LastTest、JUnit、启动参数、原输入及新输出清单。旧证据、正式安装 151 文件和 journal 保持。无产品/测试源码修改、部署、提交或推送。当前累计 21 个不同入口/配置（原 18 + 本批 3），不与旧源码的 48 项混计。

**下一批绑定依据：** SceneUiHosts 从插件目录向上查找 `Build.bat`，据此读取 ProggyClean 字体、Gameplay、`out/bin` shader 选择与包数据；迁移输出目录不能隔离这些读依赖。需核对来源并准备独立根、对应配置的包索引/受测产物和渲染测试程序集。Main 还声明 `kernel_reference_image` 前置夹具，需要新的参考图路径，不能覆盖历史结果。本轮只核查这些入口，未运行渲染分区；不恢复 PowerShell 5.1 和完整 apphost 延期门禁，未验收 M8.7/M8/E5-D。

## 当前执行：还原、离线准备与SDK输入三入口回归（2026-11-18）

本轮不修改产品、测试或注册源码。捕获仍为 `22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。

### 范围与实测结果

| 原入口 NcmaWorkflowTests.* | Debug用例 | Release用例 | 主要边界 |
| --- | --- | --- | --- |
| Restore | 15/15 | 15/15 | assets/生成导入/包闭包的精确字节、声明、只读持有和失效拒绝 |
| Offline | 11/11 | 11/11 | 合成SDK观察生成回执；真实目录/日志所有权；缺失与陈旧输入拒绝 |
| SdkInputContracts | 5/5 | 5/5 | 诊断脱敏、输入声明绑定、重复/未知/超预算及外来工作区拒绝 |

- Debug CTest **3/3**，总耗时 **1.46秒**；Release **3/3**，总耗时 **1.35秒**（各入口计时之和1.34秒）。两配置各31个外层用例全部通过。
- 完整LastTest逐项核对准确的外层harness、SUMMARY、BEGIN/PASS/END顺序及唯一性，再与JUnit三项终态交叉核验。不依赖JUnit原1024B截断后的输出，不调整截断限制；上一批报告器失败C6B及独立复核4A67均原样保留。
- 15个Restore用例的包字节是明确的合成样本，不是有效签名NuGet包；Offline生产者使用合成SDK观察。真实文件句柄、路径闭包和回执测试通过，**不代表实际还原/SDK/IPC工作流已验收**。

### 输入复用、隔离与保护

复用 `workflow-contracts-second` 的同一捕获、默认变体Editor.Services.Tests直接项目依赖图。此前Debug/Release构建各0警告/错误，本轮无新增构建/restore。启动前重新核对两配置完整产物集合及字节、每配置271个Ncma DLL文件项（含复制件）的实际PE编译配置；不以路径名代替程序集配置检查。该复用不等于全69项目、可选变体、原生或发布包重新构建。

原197项清单保持。新CTest目录只登记上述三个原入口，`ctest -N` 和JSON各为3；保留原30秒、RUN_SERIAL和contracts/m8.6/workflow-new标签。只显式重绑命令中的测试DLL、夹具根和工作目录；原原生插件操作数保持且目录存在，但所选范围不执行插件。缺少依赖直接失败，不跳过后宣告通过。

新建独立Debug/Release测试副本、TEMP/TMP和报告根；各264文件、428物理目录、0链接。未改共享测试入口，仍为Debug，未进行Release共享激活。最终完整审计确认旧冻结、113旧夹具、两批服务回归目录、整个上一批工作流目录、固定25树/8索引和正式151文件/journal保持。正式EXE仍为 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍为 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`；本轮测试辅助进程无残留。

### 证据与后续

本轮证据目录：`out/verification/m8-7/workflow-preparation-first`。

- `baseline.json` SHA256：`6EB66CF764E9D102BF9CBE2FACF194066885BF0A58B6175ADB405C3331161A0B`，包含上一批工作流完整快照、文档原件备份、工具/编排绑定与来源。
- `final.json` SHA256：`E04E447BCD41D51E632A312D80F3D340D335AB9A136290610BFDA7A94E085FA4`；failure为空、allSelectedPassed/protectedArtifactsUnchanged均true。
- 每配置 `run-*/launch.json`、`outputs.json`、`tests.junit.xml`、`registry-*/Testing/Temporary/LastTest.log` 记录原命令、显式改绑、原超时、实际配置及完整用例证据；文档收尾见 `post-documentation.json`。

当前6817定向累计 **18个不同入口/config**（Pose1+服务4+工作流13）。旧10AC的48个/config仍为历史结论，不混计为当前源码整体验收。下一步先核对剩余工作流宿主及非apphost渲染等入口的依赖和写入边界，再继续可执行回归；不隐式恢复24项PowerShell5.1或13项完整apphost延期门禁。人工、目标机E5-D、长稳等验收仍未完成；本轮无真实模型/密钥访问、网络下载、正式部署、提交推送，M8.7未整体结束，不进入M9。

## 当前执行：工作流合同与生命周期十入口回归（2026-11-17）

当前捕获仍为 `22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`、manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。本轮产品、测试与注册源码均未修改。

### 范围与结果

| 原入口 NcmaWorkflowTests.* | Debug用例 | Release用例 |
| --- | --- | --- |
| Contracts | 8/8 | 8/8 |
| Lifecycle | 15/15 | 15/15 |
| Output | 10/10 | 10/10 |
| Toolchain | 11/11 | 11/11 |
| Observation | 8/8 | 8/8 |
| ManagedClosure | 5/5 | 5/5 |
| Staging | 5/5 | 5/5 |
| Native | 7/7 | 7/7 |
| CaptureContracts | 4/4 | 4/4 |
| SourceCreationContracts | 21/21 | 21/21 |

两配置CTest均10/10通过，总耗时2.11/1.99秒；每配置94个外层case。原30秒、RUN_SERIAL和contracts/m8.6/workflow-new标签保持，原聚合harness完整执行，不增加超时或跳过依赖。

该范围只证明确定性合同、合成lease生命周期、实际自有文件/日志所有权、工具链文件观察、依赖闭包和源码输入拒绝。工具链使用夹具假文件，源码捕获负例在真实进程启动前失败，Native只检查命令/数据配方。没有执行真实SDK链、PowerShell 5.1、原生编译、Editor/Player、模型或用户源码修改；不作为这些门禁的替代验收。

### 构建与输出绑定

从捕获直接构建默认 `Ncma.Editor.Services.Tests.csproj` 的完整依赖图，明确离线本地feed还原、no-restore/no-incremental、独立ArtifactsPath；不生成小解决方案，不修改SDK或包验证策略。

- Debug编译82.69秒、Release83.05秒，两者0警告/0错误；包含还原及配置核验总计87.68/88.02秒。
- 每配置271个Ncma DLL文件项（含依赖副本）的实际PE AssemblyConfigurationAttribute与请求配置一致。不是271个唯一程序集，也不是全69、可选图、原生或完整产品包刷新。
- 保留197项原注册清单，独立注册本批10项；原命令仅重绑定测试DLL及root参数，工作目录显式改为新夹具根。原插件目录操作数保持，该分支不使用插件；完整CTest JSON/`-N`/命令/属性匹配，无缺失依赖跳过。
- 按标准 `managed/Ncma.Editor.Services.Tests/bin/<Config>/net8.0` 保存完整运行依赖，每配置独立root/temp/output。最终各387文件、264物理目录身份、0链接；两配置间和既有输出均不覆盖、不清理。

### 两次辅助问题与独立复核

首次 `workflow-contracts-first/Common.ps1` 有多余右括号，解析失败，尚未构建/测试或生成baseline。原两个脚本保留在首轮目录，第二轮修正后先做语法检查，原文件哈希纳入baseline。原错误只存在原工具输出，不伪造为捕获到的独立日志。

第二轮实际CTest双配置均exit0、十项通过，完整保护审计也通过，但报告器从JUnit读取case汇总，十项成功输出都被CTest默认1024B阈值截断，末尾summary缺失。因此原 `test-result.json` 保留 `failure!=null`、`allSelectedPassed=false`、每项summaryCount=0，不能直接称该报告通过。

新 `Reconcile.ps1` 不修改原报告、JUnit、LastTest或测试，不重新运行测试；逐配置从原哈希固定的完整LastTest拆出10个精确测试段，并交叉核对JUnit的run/无failure/无skipped与LastTest终态。对每个指定外层harness严格检查唯一summary、正数总数、通过/失败计数，核对每个case的BEGIN/PASS/END名称、顺序、唯一性，共94个case/config。

Observation中的原用例有意让内层8个case首个失败，验证其余7个继续执行，所以完整日志含 `total=8, passed=7, failed=1`。复核保留该预期负例，不将它改成通过、也不计为额外验收case；对应外层“observed harness runs every case after first failure”已通过。没有扩大JUnit阈值、放宽断言或将失败随机重试。

### 证据、保护和下一步

- 第二轮baseline：`59D5052035F492900AC13FEC8B64BF20562179672F10D67F8A0B215747E2A167`。
- 双配置直接构建：`1C0F3008B08868EB4284D8D0DEDAF347B257D43B1A2F81D389E90122AF4F6815`。
- 原汇总失败及完整保护审计：`C6B12E86EBA0580C4A2B710AB02EE86027C5123DDE50ACFB896415786F3D016E`，`protectedArtifactsUnchanged=true`，原failure保留。
- 独立完整日志复核：`out/verification/m8-7/workflow-contracts-second/final.json`，SHA `4A671C6A6A017D243FFD7519F06CDA49630E70801DFE2EE02F403B015078A78A`，failure=null，两配置94/94。后续应同时引用这个复核结论与原C6B审计，不能覆盖/重标原报告。

旧5C762冻结、core/native/pose证据、113旧场景/编辑器夹具、两批服务回归完整文件/物理目录、正式151文件及journal、固定25树/8索引及备份均保持；本批测试进程均终态、无辅助进程残留。正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

当前6817定向累计15个原入口/config（Pose1+服务4+工作流10），旧10AC48项另列历史，不重标为当前全197通过。下一步核对Restore/Offline/SdkInput等剩余非延期合同的实际依赖与输出边界，再继续其他非延期回归。

共享支持仍Debug，未进行Release共享切换。24PS5.1+13完整apphost继续延期，人工/真实模型、E5-D、长稳仍未验收；未访问密钥、未部署或Git提交推送，不宣称M8.7完成，不进入M9。

## 当前执行：应用、扩展、资产、物理服务回归（2026-11-17）

继续修复后的同一捕获 `22048789b7394dfd9ae8232aa1fee297`，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。本轮没有修改产品、测试或注册源码，只新增隔离验证辅助与结果、更新交付文档。

### 原完整入口结果

| 入口 | Debug | Release | 原超时 |
| --- | --- | --- | --- |
| NcmaApplicationServiceTests | 27/27，0.73秒 | 27/27，0.78秒 | 30秒 |
| NcmaExtensionTests | 51/51，0.39秒 | 51/51，0.40秒 | 30秒 |
| NcmaAssetTests | 41/41，9.31秒 | 41/41，9.32秒 | 180秒 |
| NcmaPhysicsTests | 3/3，8.61秒 | 3/3，0.88秒 | 120秒 |

CTest各4/4，总耗时19.05/11.39秒；每配置122组顶层用例。应用内嵌Scene UI另9/9，不能再次当作独立CTest入口计数。扩展五个分组为9/16/4/10/12，均到达并汇总；资产41个case完整执行。没有stop-on-first、跳过依赖、提高超时或修改GC/0B断言。

物理执行真实Box2D/Jolt和高层服务，包含布局/拒绝/生命周期、角色地面/墙/查询/溢出路径；低层包装与高层服务各8个负载，维度2/3、数量0/64/1024/4096，每配置16项报告均managedThreadBytes=0。该值只覆盖原测量区间和调用线程，不涵盖原生分配、整个引擎或E5-D目标机性能。时间数据不作为游戏帧率/Hitch验收。

### 构建辅助问题、修复和配置证据

1. 首轮生成仅含4个测试项目的临时解决方案。Debug依赖图73.72秒、0警告/错误并通过四项测试。首轮Release编译也报0/0，但MSBuild对解决方案外ProjectReference默认清除父配置，导致测试入口为Release、依赖/Gameplay.Sample为Debug。运行器在缺少样例release目录时拒绝，Release测试未启动；不能将该次编译计为匹配的Release图。
2. 首轮 `services-regression-first/test-result.json` 的失败保留为A846DFCA，全部脚本、混合产物、Debug输出和Release部分准备目录由第二轮prior.json逐文件/目录身份固定；没有覆盖或重跑Debug，没有将失败改判为通过。
3. 第二轮在全新目录直接还原/构建四个Release csproj，不经过小解决方案；每次独立离线本地feed、显式no-restore构建。编译依次63.80、16.24、21.60、7.70秒，全部0警告/错误。36个项目输出只含release，生成配置与实际DLL字节登记。
4. 最终直接用PE元数据读取器检查Debug/Release各206个Ncma DLL文件项的AssemblyConfigurationAttribute，全部精确匹配；含依赖副本，不能称206个唯一程序集。读取不加载/执行这些程序集。不是全69项目、原生或候选包刷新。

新旧捕获差异再次核对，仍仅前批3个动画测试文件，原生源码未变；物理明确绑定旧10AC对应配置的受检插件，不宣称新原生构建。错误类型Renderer插件在ABI种类校验处拒绝、未初始化渲染器；本轮不涉及实际GPU绘制。

### 输入和输出隔离

原197入口清单保留，独立CTest只登记本批4项。保留原参数形状及所有超时，显式记录新DLL、应用夹具根、物理报告根和工作目录的重绑定；`ctest -N`各4项与实际JSON/JUnit逐项核对，未用缺少依赖作为跳过后通过。

应用测试依赖标准 `managed/<project>/bin/<Config>/net8.0` 结构，因此按该结构逐字节复制完整测试依赖及Gameplay.Sample，不直接从ArtifactsPath猜配置。每配置私有工作/临时/报告目录，临时目录位于程序集目录外。扩展/资产只在新自有夹具创建链接负例，不链接用户数据。

每配置保留16706文件、370物理目录身份和2个自有junction；审计记录链接目标但不遍历，未清理任何夹具。资产原用例包含16384文件边界，所以采用有界65536项的独立输出审计；没有提高产品或原测试预算。已生成的Debug、旧Pose18输出及之前113个Scene/Editor目录身份和字节保持。

最终完整保护审计覆盖旧5C762冻结、core/native/pose各轮证据、正式151文件及journal、固定25树/8索引及备份。正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。测试进程终态、无本批辅助进程残留，不执行自动终止。

### 证据与下一步

- 首轮baseline：`FDDCD30250A7FC48440D0AE59AD87C8C3BFACE0CD860638020ED77221DBD7EFB`。
- 首轮测试及准备失败：`A846DFCAFD49962C7DE681B6F1E62C3F230CCF1FBC1BEC49B0DC6BD95E0612CF`；Debug4/4保留，首轮整体不是通过。
- 第二轮原证据快照prior.json：`115C4F9DF9BF0AEE8C756DB87664BFB4DF6931036F8596A9DA11BDF6D19E05A7`。
- 直接Release构建：`013B793EE3D0D8F8C9B21DF5B7EFFF436B964A11CAF46E64D544B265B0D30556`。
- Release完整测试/冻结审计：`7F085EFACE5FE273EA81F1CE741C19626674C66995A354B28390164B7FFEF558`，failure=null、protectedArtifactsUnchanged=true。
- 最终双配置汇总：`out/verification/m8-7/services-regression-second/final.json`，SHA `EC717CE95C60BE4CBF4D40BD9B83249A2A37CE46698DA16338964C4C85958DAD`，failure=null。

当前6817明确完成Pose+本批四服务，即5个原完整入口/config。旧10AC48项证据独立保留，不直接重标成当前全197验收。下一步继续剩余非延期入口的依赖/输出边界绑定与回归；共享支持仍Debug，Release本批使用独立输入，未进行Release共享切换。

24项PS5.1、13项完整apphost继续延期；人工/真实模型、E5-D与长稳未验收。本轮没有实际Editor/Player、Python worker、模型调用、密钥访问、部署或Git提交推送，不宣称M8.7完成，不进入M9。

## 当前执行：托管姿态报告配置缺陷修复与完整入口验证（2026-11-17）

用户要求修复前轮发现的报告同名问题。本次仅改动 `managed/Ncma.Animation.Tests/Program.cs`、`BlendSpaceTests.cs`，新增测试辅助及回归文件 `AnimationReportPaths.cs`；引擎产品、原生插件、CTest注册和构建源码不改。

### 修复内容

- Program采用原入口显式Debug/Release参数，并与程序集 `AssemblyConfigurationAttribute` 做大小写敏感的精确校验；缺少、非法或不匹配的编译配置明确拒绝。原单参数模式从编译元数据取值，不再读取/猜测程序集路径。
- BlendSpace权重报告接收这个已验证配置，输出 `weights-Debug.json` / `weights-Release.json`。其他姿态报告/夹具的配置路径也使用同一值，避免未验证参数流入目录。
- 权重报告使用 `FileMode.CreateNew`；重复运行必须换新证据根，不覆盖旧报告。JSON原字段、32点、4096预热、16384查询和严格0B断言均保持；报告序列化/IO仍在测量区间之外。
- 新增3个CaseHarness用例：编译元数据回退/配置一致性/非法配置；父目录含NcmaEngineRelease、Debug等时两配置仍分离；实际写入两个文件、逐字节核对并验证两次覆盖均被拒绝。原全部118用例保留，合计121。

### 构建、测试与源码边界

新捕获 `22048789b7394dfd9ae8232aa1fee297`、5106文件，source `6817685529E4F3D8BF4376DDF03B32B0B3F3FE24672CBED951D7C8D281BFD9D7`，manifest `BBAC56F6F70803026CCB82E23AF013BB93B6B29AB41FE6B53BB02728C6E9EF4F`。与旧10AC逐文件比较，差异严格仅上述3个测试文件；捕获外源码不用于编译。

| 项目 | Debug | Release |
| --- | --- | --- |
| Animation.Tests完整依赖图编译 | 0警告/0错误，21.07秒 | 0警告/0错误，21.22秒 |
| 原完整NcmaPoseManagedTests | 121/121，42.43秒 | 121/121，1.71秒 |
| 新3组回归 | 3/3 | 3/3 |
| 原权重分配报告 | allocation=0，queries=16384 | allocation=0，queries=16384 |

先独立离线还原，仅使用已核验本地包；编译显式no-restore/no-incremental和隔离ArtifactsPath。不是全69项目、原生或所有候选包刷新。原生源码完全未变，明确复用并核验旧10AC对应Debug/Release的原生DLL；没有把它们称作新捕获原生构建结果。

独立CTest仅登记/执行原完整Pose一个入口/config；原命令只重绑定托管测试DLL及repository两个操作数到新构建/新捕获，其余参数、工作目录和原60秒TIMEOUT逐项保持。原CaseHarness跑完所有用例后汇总，未增加超时、跳过旧用例、改变GC模式或放宽零分配断言。无实际Editor/Player、GPU、Python worker或模型调用。

新捕获 `source/out/verification` 在测试前不存在。Debug生成9个文件，Release新增9个并保留此前全部字节，最终18个文件：两份独立权重报告、配置内姿态/FBX报告、两组独立硬链接负例夹具与新防覆盖用例报告。硬链接仅由原负例在自有GUID夹具内生成，未链接用户数据；没有清理任何报告。旧规范工作区和旧捕获中的16个报告目标的存在性/字节保持，113个旧Scene/Editor夹具身份及字节保持。

### 证据与结论

本轮目录 `out/verification/m8-7/pose-report-fix-first`：

- 修复前基线 `baseline.json` SHA `C4908C12A71FE6F693B3025641FAAD75A254D1C2A970A616CA816E0FFC88A637`，源文件/6份文档原件及旧报告指纹保留。
- 构建结果 `build-result.json` SHA `AFBB4AB835904A3B34887D99840E34B87BA8CEF0B7D115A505117F5C407C656F`，failure=null，两个完整依赖图成功；原日志/binlog/产物清单保留。
- 测试结果 `test-result.json` SHA `8A1BC79733D5BCC78F02C189C4FA3F2EB329076F7C6C62443876E0D01C8464A6`，failure=null、protectedArtifactsUnchanged=true；完整LastTest.log、JUnit、原命令与新绑定、输出清单保留，所选测试进程全部终结。
- 首次准备辅助器的通用previous变量被导入旧脚本覆盖，错误地把另一份03DF报告与92190预期比较，发生在源文件修改/测试之前。实际旧报告哈希未变；原Prepare.ps1保留，PrepareSecond仅改用独立变量名。没有因此更改旧证据或降低校验。

完整旧5C762文件/树、核心/原生历史结果、当前25固定树/8索引及旧备份、正式151文件/EXE F60240AE/journal6FD35018全部保持。共享仍Debug，未切换Release共享目录；未部署、提交或推送。

**当前结论：报告配置缺陷已修复，原完整姿态入口双配置通过。** 当前LIVE源码是6817，旧10AC的48/config结果仍保留为旧来源证据，不把它们加成新源码49/197全局结论。本次不是完整M8.7或E5-D性能验收；下一步继续回归前须准备匹配当前来源的输入，或逐项明确未变产物绑定。24项PS5.1、13项完整apphost及人工/E5D/长稳维持延期，不进入M9。

## 历史10AC：原生与互操作10/10双配置通过（2026-11-17）

继续使用捕获74727a1932534a7dad07226d90150daf、5105文件、source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`。没有修改产品、测试、注册、构建源码，没有重建产品；仅新增独立验证辅助脚本、原始日志和本记录。

### 本批范围与结果

| 原CTest入口 | 验证范围 | Debug / Release |
| --- | --- | --- |
| NcmaPoseKernelTests | 姿态ABI、TRS/插值、原子批次、线程与清理 | 通过 / 通过 |
| NcmaImportKernelTests | ASCII/二进制FBX原始流、分页/预算、取消与清理 | 通过 / 通过 |
| NcmaImportContractC | 导入C ABI布局 | 通过 / 通过 |
| NcmaPhysicsNativeTests | 原生物理ABI、回滚、故障停止、生命周期 | 通过 / 通过 |
| NcmaCharacterNativeTests | 实际Jolt角色、台阶/坡面/查询、预算、32次生命周期 | 通过 / 通过 |
| NcmaPluginAbiTests | DLL契约、句柄、线程、释放 | 通过 / 通过 |
| NcmaPluginContractC | C侧插件表布局 | 通过 / 通过 |
| NcmaArchitectureTests | 空后端、架构契约、2D/3D物理 | 通过 / 通过 |
| NcmaAnimationTests | 采样、蒙皮矩阵、遮罩、根运动、事件/过渡/历史 | 通过 / 通过 |
| NcmaInteropTests | 托管/原生布局、租约、依赖与释放边界 | 11/11用例 / 11/11用例 |

CTest双配置各10/10，Debug总3.33秒、Release总0.33秒；这些是本批测试耗时，不是游戏帧率或目标机性能结论。原超时及未设置超时的原状态均保持；Release所需assert仍来自原TestAssertions强制包含，其他原Check/异常断言未改。CTest未设置遇首错停止，Interop保持原CaseHarness汇总。C契约和部分原生程序成功时无详细stdout，以原退出码和CTest结果为准，不臆造内部case数量。

### 输入、隔离和证据

原生/互操作依赖配置内产物，不需切换当前Debug共享支持。每配置检查20个本地PE（9个测试EXE及原生依赖/6个夹具DLL）和Interop的2个声明运行程序集；直接System32导入核验、Windows API-set仍由系统解析，不声称OS/SDK完全密封。架构测试仅使用空后端，并LoadLibraryEx探测System32 Vulkan加载器后释放；不是GPU渲染或Vulkan实现验收。没有启动实际Editor/Player、Python worker、推理服务或PS5.1。

独立CTest注册副本中全部197个名称、命令、配置、属性及解析后来源逐项相等；原生构建树/原LastTest.log保持。精确只选择上表10项，不把其余187项清单查询计为测试。继承环境清空后仅保留受检Windows运行键，未读取AI配置或密钥。

- 本轮根：`out/verification/m8-7/native-core-second`。
- 基线 `baseline.json`：SHA `83DE466F164C35A854284412BE6BE7EDA8DD1CFA5F978A3150F8764E030CAE29`；包含精确启动参数、绑定依赖、旧结果完整文件集、6份文档原件和注册缺省状态。
- 双配置 `run-Debug` / `run-Release`：原JUnit、stdout/stderr、原进程身份和前后审计；完整内部输出另见各自 `registry-*/Testing/Temporary/LastTest.log`，不以JUnit的截断stdout统计内部用例。
- 权威 `final.json`：SHA `92190CB0402E1E98E15BBF8BE5E172A7EACB9769D7B3A8F9D4BE176B522CF59F`，failure=null、inputsUnchanged=true，selected test helpers为0。完整5C762冻结、核心47CE附加树、53CA活动输入及113个实际旧夹具目录身份和全部文件均保持。
- 首次辅助准备误报在测试前发生：来源追踪数组被额外包一层，比较时得到数组字段而非逐节点标量。完整14文件保留在native-core-first；清单独立核对相同，第二轮仅修正辅助比较，仍严格核对197项原字段和每个来源节点。旧失败快照SHA `5A57E578342CF2D0841FC9950FC733F7052ED65723DAA92BF70A884159463878`；未修改原注册、断言或超时。

正式151文件、EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`、journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`、25固定树/8索引及旧备份不变。共享仍Debug，Release这10项通过不代表Release共享输入已激活。无部署、提交或推送。

### 新发现与下一步

静态检查 `managed/Ncma.Animation.Tests/BlendSpaceTests.cs:55` 发现：报告配置取自 `typeof(Program).Assembly.Location.Contains("Release")`。唯一工作区名为NcmaEngineRelease，两配置路径都满足该判断，因此都会选中 `out/verification/m6-6/weights-Release.json`。这是已确认的路径判断缺陷，不是本轮测试失败；NcmaPoseManagedTests尚未运行，也未在当前10AC源码中修复。运行前应使用显式配置参数/独立输出绑定，在新的匹配捕获和构建证据下验证；不能覆盖旧报告或把旧结果重标为新源码通过。

本轮同样未选择会写固定out/tests/fbx的NcmaFbxImportTests，以及产出DX11参考图的NcmaKernelReferenceCapture；后续需先绑定/保护真实输出再运行。

累计每配置通过48/197个不同入口：此前2个CodeGen合同＋36托管核心＋本批10原生/互操作。剩余112项非延期候选尚未执行，24项PS5.1和13项完整apphost继续延期；此前4次夹具重复复测不再计入不同入口数。下一步继续核对剩余候选的间接调用、依赖与写入边界；涉及共享支持的Release入口须先独立受检切换。人工/E5D/长稳及M8.7整体仍未验收，stageAccepted=false，不进入M9。

## 历史：托管核心36/36双配置通过，夹具输出审计补正（2026-11-17）

同一捕获74727a1932534a7dad07226d90150daf，5105文件，source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`。没有修改产品、测试、注册或构建源码；仅新增独立验证辅助器及更新记录。

### 范围与实际结果

原197项/config命令、全部属性和解析来源保持，精确选择32个Gameplay分组，加NcmaManagedHeadlessTests、NcmaSceneDocumentTests、NcmaEditorCoreTests、NcmaCodeGenTests，共36项/config。五个配置内harness及声明依赖逐字节核对；不选择构建合同参数、额外benchmark入口、实际Editor/Player、远程模型、Python worker或延期PowerShell入口。既有NoGCRegion v2/严格0B断言及原超时不变，CTest跑完选中入口再汇总。

| 执行范围 | Debug | Release | 计数含义 |
| --- | --- | --- | --- |
| 本轮托管核心 | 36/36，48.80秒 | 36/36，50.99秒 | 各36个不同CTest入口 |
| SceneDocument、EditorCore输出边界复测 | 2/2，3.77+1.31秒 | 2/2，3.79+1.28秒 | 重复入口，不增加不同入口数 |
| 此前CodeGen构建/发布合同 | 2/2 | 2/2 | 保留此前当前10AC结果 |

因此当前每配置已通过38/197个不同入口；另122项候选尚未运行、24项PowerShell5.1和13项完整apphost继续延期。测试夹具的成本/分配断言通过，不等于E5-D目标硬件、代表性游玩路线或长稳验收。

### 输出边界发现与修复记录

首次核心准备把SceneDocument/EditorCore输出位置预计为捕获副本的out/tests；实际捕获没有Build.bat，这两个原测试从程序集目录向上查找标记，最终定位 `F:\NcmaEngineRelease\source`，在该工作区的out/tests创建GUID夹具。原72项功能测试和已冻结INPUT保护均通过，但首次fixtureFiles=0没有覆盖实际OUTPUT，不能追记为完整夹具审计。

补充审计先确认实际91个已有目录（63个scene-document GUID、28个editor-core GUID）的集合、物理身份和全部文件字节，再用原两项CTest命令复测。Debug新增11个GUID目录，Release再新增11个；每轮旧目录及所有旧文件保持，最终113目录。Prefab及VerificationRouting继续使用原独立OS临时夹具，没有将写入移入程序集目录，没有清理旧证据，也没有更改测试源码或默认行为。

两项辅助问题均发生在测试进程启动前并完整保留：核心首轮JUnit路径斜杠拼写导致精确启动比较拒绝（25文件证据）；补充首轮使用跨进程JSON字段顺序比较目录集合，误报变化，独立复核91目录身份/字节实际0变化（9文件证据）。后者改为精确目录集合、逐目录身份和逐文件path/size/SHA256比较；未放宽断言、超时或字节不变要求。

### 证据及后续基线

- 核心结果：`out/verification/m8-7/core-regression-second`，baseline `47CEFAA13CC41273416C6B34EFB57BCAF9B6D50F712464084863A34E4B395452`。双配置原JUnit、完整CTest LastTest.log、启动记录及前后冻结审计保留。JUnit有默认1024字节输出截断，内部case明细看完整LastTest.log，不用截断文本推算总case数。
- 实际夹具审计：`out/verification/m8-7/core-fixture-audit-second`，baseline `1450AEA6377F935773DADA38BBE895D09CC1D2EABF0A20873B79810AEE467364`。两轮原入口、旧目录身份、完整文件集和补充结果均保留。
- 最终权威汇总：该目录 `final.json`，SHA `9FAFE63A35C3E7CF07A9958A26930CF4D5D43E38DC485CE8D49B9151BFF7A879`，failure=null、inputsUnchanged=true、focusedActualFixtureAuditPassed=true；originalFixtureCoverageIncompletePreserved=true。原core-regression-second/Finish.ps1未执行，后续不要调用它继续假定捕获out/tests为实际输出根。
- `core-regression-first`和`core-fixture-audit-first`的拒绝记录保持原样；旧5C762冻结、53CA固定输入及全部旧CodeGen输出继续保护，没有改写旧冻结或把预先未审计项改判通过。

最终所有测试进程终结，正式151文件/EXE F60240AE、journal6FD35018、25固定树/8索引未变。共享仍Debug；本组Release依赖自身配置输出，不代表其他Release共享支持已激活。无部署、提交、推送或密钥访问。

**下一步：** 核对剩余122项候选的启动依赖、间接调用和实际写入目标，再推进合格范围回归；涉及共享支持的Release入口须先独立受检切换。延期门禁、人工/E5D/长稳不恢复、不计通过，stageAccepted=false，不进入M9。

## 历史：10AC CodeGen双配置4/4通过（2026-11-17）

同74727a19/5105/source10AC，没有修改产品、测试、注册或构建源码。实际197项/config逐项核对后，仅两项原CodeGen合同绑定到独立离线执行器；158项其他候选未执行、24项PS5.1与13项完整apphost继续延期。四处已知路由修复已重新查验，不据此声称全部158项间接调用已隔离。

Debug BuildContracts/PublishContracts分别70.54/77.32秒、Release分别72.25/77.36秒，全部通过。双配置38条命令包括8个预期编译拒绝；六组发布文件集与字节均核验。原180秒子命令、3600秒CTest门限及断言保留，没有实际启动发布的Editor/Player。[本轮详细证据](M8_7_CODEGEN_SCOPE_AUDIT.md)。

为保护已冻结原生树的LastTest.log，使用独立CTest注册副本；197项命令、属性、配置及解析后的来源追踪逐项相等，162项原隐式工作目录仅改为显式指定同一原路径。新冻结5C762FFF、最终323BFFA2通过；919树/54042树内条目与10639独立文件（可能重叠）保持，正式151文件/journal、当前53CA固定输入与8索引不变。前三次辅助准备错误均在测试前停止并完整保留。

**下一步：** 绑定并核对剩余158项候选启动条件及预期写入目标，再执行合格Debug回归；Release共享支持仍须独立受检切换，当前仍Debug。CodeGen4/4不替代剩余功能/GPU、SDK链、实际apphost、PS5.1、人工/E5D/长稳验收；stageAccepted=false，无部署/Git，不进入M9。

## 历史：10AC固定切换与原编译回执完成（2026-11-17）

同74727a19/5105/source10AC，无产品/测试/注册/构建源码修改。23个固定目录旧1357/新1357文件经精确计划、独立备份、物理身份及无重解析点检查、dry-run后切换。原目录移入保留区，旧文件同时保留独立副本；8索引备份、92条不可覆盖移动事件核验通过。三轮占用检查各0冲突/1357独占读通过，不是无竞态锁保证；无删除、Force、合并或自动重试，不是跨文件原子事务。

原AI和扩展编译生产者按Debug、Release顺序执行，各6图共12日志均0警告/错误；配置生产与复核耗时353.32/357.46秒。原离线回执重开、重新编译字节与本轮切换输入一致；只有2个AI编译索引由原File.Replace更新，原生产者和独立备份均正确，其余6索引未改。现8/8索引及23活动目录同源10AC；共享Debug，另外2棵历史支持和正式151文件/journal保持。[完整证据](M8_7_SCOPED_CUTOVER.md)。

新活动检查点53CA8863、最终C82C09E3为failure=null/outsideApprovedTargetsUnchanged=true，并保留DA4C准备、D8FBC原生及F351完整原生树保护。历史冻结仅对精确23目录/2编译索引改为核验旧备份，其他文件继续原检查；未修改或覆盖旧冻结记录。不要未适配就重跑旧428B/2E7固定输入及索引不变断言。

**下一步：** 审计197项实际命令的合格范围和间接调用，将CodeGen离线环境装配到最终执行器，准备新参考/输出位置及完整冻结；先Debug配对回归，Release前独立受检切换共享支持。fixedActivated=true，testsExecuted=0、runtimeReady/stageAccepted=false；无功能/GPU、SDK链、实际Editor/Player、PS5.1、worker/模型、部署/Git。延期、人工、E5D和长稳独立保留，不进入M9。

## 历史：10AC运行绑定与CodeGen离线输入完成（2026-11-17）

同74727a19/5105/source10AC，无产品/测试/注册/构建源码修改，也未重新编译。按原CreateNew流程准备148棵运行目录3790文件，追加双配置共享快照及捕获Debug支持共256文件；总152棵生成树4046文件。双配置197项命令/属性不变，各158个直接托管入口存在，原157处DLL引用/28路径缺口均归零。原生目录只允许精确10个可选harness子树新增，原Debug650/Release414文件及原生EXE字节保留。

58个宿主deps/runtimeconfig声明缺失0、未解析RID 0；4原默认/AI包上下文通过。CodeGen复制17个已核验本地包，分别使用私有缓存完成10个Restore-only任务，128实际项目绑定/34归档及SHA512元数据核验；原两条合同命令/配置与离线环境已形成绑定计划，尚未装入最终执行器。独立Python回执及4外部文件重开核验，未执行worker。[完整范围与证据](M8_7_SCOPED_RUNTIME.md)。

新准备检查点DA4C4304保护152生成树和CodeGen完整3087文件，并引用428B索引/产品与D8FBC原生记录；最终EC915DED为failure=null/protectedUnchanged=true。先前“157缺失”是绑定前历史，不能原样重跑该预期；新原生完整树另由文档后审计登记。正式151文件/journal、25固定树、8索引及历史输入未变；当前6/8索引10AC、2AI编译/固定E9DD、共享Debug、正式8BB。

**下一步：** 列出并备份核验精确固定切换目标，原流程切换及生成同源编译回执；配对共享支持、新参考输出和新冻结，再将CodeGen离线环境绑定执行器并核对合格范围。195个其他注册入口不自动等于合格范围。testsExecuted=0，fullRuntimeClosureVerified/runtimeReady/fixedActivated/stageAccepted=false；无功能/GPU、实际Editor/Player、SDK链、PS5.1、worker/模型、部署/Git。延期、人工、E5D和长稳不自动恢复，不进入M9。

## 历史：10AC原生测试目标与197项清单完成（2026-11-16）

同74727a19/5105/source10AC，无产品/测试/注册/构建源码修改。第二轮新目录Debug322步102.90秒、Release322步98.51秒，编译链接诊断为零；实际ctest-N/JSON各197项（180原项＋17补充），完整原命令/属性/超时及每配置15个原生EXE指纹核验通过。独立Python原lease/4外部文件一致，未执行worker。

首次Debug构建成功后，辅助比较遗漏NoPythonProducts补充入口的原可选Python参数而失败；671文件及失败结论保留。新辅助适配仅插入精确3参数，并要求除选择器外与原入口完全一致；原产品/测试/超时不变。一次终检提前调用因总回执未生成拒绝，等待构建终检exit0后原Audit通过。成功审计D8FBC202，索引基线仍428B42CE，新原生运行树/EXE/完整构建树需另加保护。[证据与失败归因](M8_7_SCOPED_NATIVE.md)。

**下一步：** 每配置仍157处直接DLL引用缺失、28个路径，先补受检运行绑定/传递依赖及CodeGen离线与执行环境；之后固定/共享切换、新冻结及合格回归。当前6/8索引10AC、2AI编译/固定E9DD、共享Debug、正式8BB，均未在本轮切换。testsExecuted=0，无功能/GPU、SDK链、模型/worker、实际Editor/Player、PS5.1、部署/Git；人工/E5D/长稳仍未验收，不进入M9。

## 历史：10AC模块客户端与SDK输入刷新完成（2026-11-16）

同74727a19/5105/source10AC，无产品/测试/注册/构建源码修改。复用modules/sdk原离线回执，双配置Grpc依赖图8.25/8.19秒、SDK图及输入观察88.85/88.68秒，全部0警告/错误；客户端各22文件、SDK各16字段/3组产物/85harness＋7MCP＋7选定原生工具文件均核验。这是编译和输入准备，不是模块通信或SDK工作流验收。

独立备份后，仅由原File.Replace更新两个模块客户端索引，生产者备份亦逐字节核验；不是跨文件原子事务。正式151文件/journal、固定25树、其他6索引和新旧候选/SDK保持不变。新当前检查点428B42CE、最终787241AC；旧7987冻结仅允许已记录的4包＋2模块精确转换，其余保护完整。后续不可调用旧“模块索引不变”保护。[证据及当前状态](M8_7_SCOPED_MODULE_SDK.md)。

**下一步：** 当前10AC原生tests-ON／实际197项清单、独立Python复核及运行/CodeGen绑定；备份核验后再切换固定目录与配对共享支持，建立新冻结并执行合格回归。当前6/8索引10AC、2AI编译/固定E9DD、共享Debug、正式8BB；本轮没有功能/GPU、SDK链、worker/模型、实际Editor/Player、PS5.1、部署/Git。延期、人工、E5D和长稳不自动恢复，不进入M9。

## 历史：10AC候选包与可选图刷新完成（2026-11-16）

同74727a19/5105/source10AC，无产品/测试/注册/构建源码修改。复核并使用原8份离线准备回执，原Package-M2_7完成Debug465.35秒、Release423.83秒，每配置13个候选/1389文件；原生各265步，TESTS/MANAGED均OFF。原12个可选测试图全部编译0警告/错误，22棵产物树与依赖/Editor-Player共享扩展DLL字节核验通过。这不是原生tests-ON、功能/GPU或安装验收。

独立备份后，仅按原生产者更新m2-7/m8-4两配置的4个包索引，生产者备份亦逐字节核验；不是跨4文件原子事务。其他4索引、正式151文件/journal、固定25树、58历史候选及前序产物均未改。新当前检查点C072E4EA、最终03DF775F；旧7987冻结仅允许这4个精确索引转换，其余保护仍完整。后续不得直接调用旧“所有8索引不变”检查。[证据及当前状态](M8_7_SCOPED_PRODUCTS.md)。

**下一步：** 复核尚未消费的10AC modules/sdk回执，准备模块客户端及SDK声明；继续原生tests-ON/实际197项清单、运行/Python/CodeGen依赖和精确启动绑定。备份核验后再切换固定目录与配对共享支持、建立新冻结并执行合格回归。当前4/8索引10AC、其余4/固定E9DD、共享Debug、正式8BB；无实际Editor/Player、worker、模型、PS5.1、功能测试、部署/Git，延期/人工/E5D/长稳不自动恢复，不进入M9。

## 历史：10AC完整输入刷新第一批完成（2026-11-16）

保持74727a19/5105文件/source10AC捕获不变；本批无产品/测试/注册/构建源码修改。全部69个托管csproj加入私有AllManaged.sln，Debug169.37秒、Release158.80秒，均0警告/错误，各1508产物文件与69输出目录核验。仅使用22个已核验本地nupkg，独立离线restore后no-restore编译，默认Editor/Player依赖未泄漏可选AI/扩展/Grpc。

原Prepare-PackageDependencies生成8份新10AC准备回执：package10、verification6、modules2、sdk1任务/配置，总38任务；原Open-OfflinePackageDependencies在准备后与最终审计重开，来源/配置/完整文件集/字节均通过。回执仍compiled=false/tested=false。结果位于refresh-inputs-first，最终SHA5292F733；不重写旧回执、不切换固定输入、无整条Build捷径。[详细证据与首次辅助脚本失败记录](M8_7_SCOPED_INPUT_PREPARATION.md)。

**下一步：** 用本轮8份回执构建候选包及可选验证图，随后准备模块客户端/SDK、原生tests-ON、运行与CodeGen/Python绑定；受检备份切换、配对共享支持、新冻结及间接调用审计后，才运行合格功能/GPU回归。原固定23目录/8索引仍E9DD、共享Debug、正式8BB；全部旧输入/控制图/正式151文件与journal保持不变。此轮没有功能测试、CTest点数重测、native或候选发布，不宣布M8.7/M8通过，不恢复延期门禁或进入M9。

## 历史：四处隔离补齐，等待新同源完整回归（2026-11-16）

新捕获74727a19/5105文件/source10AC17A5，17个现有测试/注册文件改动和2个新增测试文件；没有产品实现变更。新增NoPythonProducts、SceneUiRelocatedInteraction、SceneRendering补充入口，深层Skin→Animator→Montage→M6传递原Rendering隔离参数。九个新增实际EXE边界显式标为deferred(user)，默认完整路径仍执行原启动与断言，非apphost资源/场景/包检查不整体跳过。

渲染、场景渲染、gRPC三个完整测试依赖图分别Debug/Release离线还原后no-restore编译，六次均0警告/错误；控制测试各3/3入口、32/32用例通过，原416行断言及进程块保全审计通过。实际四份CTest清单默认180/开启197，原属性/超时和可用命令核对通过；15个未构建原生目标的command缺失已明确记录，不能据此宣布依赖就绪。原完整功能/GPU测试、全69/native构建未在本批执行。[完整记录](M8_7_CODEGEN_SCOPE_AUDIT.md)。

下一步须使用10AC新输入/原回执/原生和运行支持，按受检备份流程准备固定绑定及配对共享配置，重新冻结并审计间接调用后回归。旧E9DD输入、4/4 CodeGen结果和当前2E7检查点保留，不重标；正式151文件/EXE/journal未改。PS5.1/实际apphost和人工、模型、E5D、长稳延期不计通过；无部署/Git发布，不进入M9。

## 历史：CodeGen合同回归通过，发现补充隔离缺口（2026-11-16）

同一c9887754/sourceE9DD，实际192项清单命令/属性/原超时保持。新冻结79871E59绑定独立CodeGen启动器和原离线环境；Debug两入口70.80/75.67秒，Release71.31/76.94秒，合计4/4。实际38命令包含8个预期编译拒绝，六组发布文件审计通过。终检C784C433核验冻结输入、正式151文件/journal、当前固定目录与索引未改，无合同辅助残留进程。

**审计修正：** NoPythonProducts、SceneUiRelocatedInteraction、SceneRendering三个此前候选原入口仍启动实际Editor/Player；既有Rendering.NonApphost/Main还有SkinnedScenes→Animator→Montage→M6FinalAcceptance两次实际Player启动未隔离。既有分区控制通过不证明完整调用链已封闭，历史记录保留，不能执行该补充入口后声称没有apphost。

当前192=已测试CodeGen2＋其他未执行候选152＋延期PS5.1 24＋延期原完整apphost10＋待隔离原入口3＋隔离不完整补充入口1。只有CodeGen启动器已绑定；整体回归未就绪，不将缺失覆盖或延期计PASS。共享保持Debug；Release CodeGen独立产物不消费共享支持，不能外推为其余Release运行条件已满足。[完整证据与调用链](M8_7_CODEGEN_SCOPE_AUDIT.md)。

**下一步：** 按原显式测试分区方式补齐四处缺口，保留所有非apphost断言与原完整入口/超时；测试/注册源码改变后建立新捕获及匹配产物/回执、核对共享支持与冻结，再执行合格范围。现有4/4只属于E9DD，不自动重标为新源码结果。无正式更新、提交/推送、模型/人工/E5D/长稳验收，不进入M9。

## 历史：固定输入切换与原编译回执完成（2026-11-16）

同一c9887754/sourceE9DD捕获，按已授权可恢复流程切换23固定目录、1357文件。8索引原字节独立备份；旧1357文件同时保留独立备份和原目录移动副本。备份、dry-run、执行的路径/身份/占用检查及92条事件通过；没有删除、Force、合并、权限修改或自动重试，不是跨文件原子事务。另外2棵历史捕获支持树未切换。

切换后顺序调用原Prepare-AiVerification与Prepare-ExtensionVerification生产者，Debug268.72秒、Release266.42秒，合计12个编译图全部0警告/错误。重编译文件与已切换输入及此前可选图逐字节一致；两个AI编译索引按原File.Replace更新，原流程备份与本轮独立备份一致，另6索引未改。当前8/8索引同源；这是编译回执，不是功能测试或部署许可。[完整切换证据](M8_7_SCOPED_CUTOVER.md)。

最新活动检查点2E7C2589包含23当前固定目录＋2历史支持、旧文件/目录身份和两个索引转换，并引用B6CCD679准备与53C9791B原生审计。最终D807BF00审计failure=null、授权范围外保持不变；正式151文件/journal/source8BB未改。后续不得未适配就重跑D747或更早固定目录/索引不变断言，历史证据不重写。

**下一步：** 核对192项合格范围及间接依赖，在最终执行器绑定CodeGen离线环境，使用新参考/输出位置建立完整冻结；先配套Debug共享支持回归，Release执行前再独立受检切换对应共享支持。fixedActivated=true、runtimeReady/stageAccepted=false；功能/GPU/SDK链/实际Editor-Player/worker/模型/PS5.1本批均未执行，无部署/提交/推送。延期/人工/E5D/长稳保持独立，不进入M9。

## 历史：托管运行绑定与CodeGen离线输入完成（2026-11-16）

同一c9887754/sourceE9DD，仅新建138个默认项目输出及10个可选宿主目录，共148树3790文件；双配置192项注册不变，各153个直接托管入口存在，上批152处直接DLL参数/28路径缺口均归零。新建双配置37文件共享快照及捕获Debug支持145＋37文件，合计256支持复制，Release支持尚未切换。58宿主deps/runtimeconfig声明缺失0、4原包上下文核验通过，不是实际加载或完整运行验收。

原CodeGen五种Restore-only任务双配置共10次成功，17个本地归档、128项目还原绑定、34还原归档逐项核验，无联网/编译/测试。原两条合同命令的离线环境与缓存绑定计划9CA0D5DA已生成，但actualTestLauncherBound仍false，须在最终执行器中装配后才可测试。[完整证据](M8_7_SCOPED_RUNTIME.md)。

正式151文件/journal、25固定树、既有候选/图/模块/SDK及8索引未改。新准备检查点B6CCD679登记152新目录4046文件及3087 CodeGen输入文件；最终43102B8B核验通过。未来在D747索引及53C原生基线上增加此检查点，旧原生“152缺失”比较已成为绑定前历史，不可原样重跑。

**下一步：** 精确列出并备份固定切换目标，按原可恢复流程切换固定输入及生成原回执；配对Debug/Release共享支持，使用新参考输出冻结，绑定CodeGen离线环境后统一执行合格范围。当前6/8索引E9DD、2编译索引旧源/固定63edRelease/正式8BB状态保持；testsExecuted=0、runtimeReady/fixedActivated/stageAccepted=false，无部署/提交/推送。延期门禁不恢复，不进入M9。

## 历史：原生测试目标与192项清单准备完成（2026-11-16）

同一c9887754/sourceE9DD捕获，新scoped-native-first独立目录完成Debug103.87秒/Release99.02秒各322步原生构建，均0编译/链接警告错误。原配方精确重绑来源、输出和第三批SDK声明，开启12项补充注册；实际ctest-N/JSON均192项，原180与12补充的完整命令、属性、超时、fixture核验。Ninja执行计划未纳入dotnet/PowerShell/Build/部署；没有执行任何功能用例或实际Editor/Player。

独立Python原环境/输入回执及4外部源码逐字节重验，未启动worker或模型；不把外部Python冒充引擎捕获输入。双配置各3棵运行产物树共56/22文件核验，正式151文件/journal、固定输入、8索引及既有候选/图/模块/SDK输出未改。新审计53C9791B、构建结果EB6DD18C；索引基线仍D747，未来保护还须加入新原生产物清单。[完整证据与边界](M8_7_SCOPED_NATIVE.md)。

**下一步：** 每配置仍缺28个直接托管DLL路径、涉及152处参数引用；补受检运行绑定/传递依赖和CodeGen离线执行准备，再切换固定输入及原回执、新参考输出冻结后统一回归。CTest无missing-executable警告不证明DLL参数或闭包就绪。testsExecuted=0，fixedActivated/runtimeReady/stageAccepted=false，6/8索引E9DD/固定63edRelease/正式8BB状态保持；延期门禁不恢复，不进入M9，无部署/提交/推送。

## 历史：同源模块客户端与SDK输入声明准备完成（2026-11-16）

同一c9887754/sourceE9DD捕获及原modules/sdk离线回执，完成Debug/Release模块测试宿主编译9.46/9.25秒、原客户端发布5.27/4.92秒，各22文件；SDK宿主编译92.99/85.31秒，原只读准备入口生成双配置16字段声明。共4次宿主编译均0警告/错误，原7DLL闭包/锁定依赖、SDK产品及选定工具字节核验通过；没有运行功能用例、SDK工作流或Editor/Player实际EXE。

精确2个客户端索引先独立备份再原File.Replace更新，原生产者备份也核验一致；非跨文件原子事务。正式151文件/journal、25固定树、58既有候选、22可选图、all69/分区/原生运行输出、2旧客户端及4旧SDK声明产物未改。最终结果F7D69514、新输入检查点D74701FE；旧E904的两个客户端索引哈希已成为历史，不可直接复用其全8索引不变检查。[完整证据与边界](M8_7_SCOPED_MODULE_SDK.md)。

**下一步：** 使用新声明准备原生tests-ON双配置/精确CTest清单，补运行支持及独立Python/CodeGen闭包，再受检切换固定输入、新参考位置与冻结，才执行合格范围完整回归。目前6/8索引同源E9DD，2个AI编译索引与固定63edRelease输入仍未切换，正式8BB不变；fixedActivated/runtimeReady/stageAccepted均false。延期门禁不恢复，不进入M9；无部署/提交/推送。

## 历史：26个同源候选与12个可选图准备完成（2026-11-16）

沿用c9887754/sourceE9DD及上批8份离线回执，原包生产流程完成Debug460.26秒/Release453.87秒、各13产品/1389文件；原生各265步完成但TESTS=OFF。全部候选manifest、依赖闭包、捕获及文件字节核验通过，未成为正式安装或运行验收。

原6任务/配置的可选图共12次编译均0警告/错误，扩展Editor先Player后、同一输出上下文，共享扩展DLL逐字节一致；共22棵harness/实际宿主构建输出核验。没有启动Editor/Player实际EXE、worker、模型或功能测试。

4个默认/AI包索引经精确独立备份后按原生产流程更新，两套备份核验一致，不是跨文件原子事务。其余4索引、正式151文件/journal、25固定树、32个历史候选及all69/分区输出未改。新索引/产品检查点E904CBCB、最终报告2C450CD3，均在scoped-products-first；后续不得未适配就使用旧8索引不变检查。[完整证据与边界](M8_7_SCOPED_PRODUCTS.md)。

**下一步：** 复核未消费的modules/sdk准备回执并生成同源客户端及SDK声明，补原生tests-ON/运行支持/Python/CodeGen闭包，再受检切换固定输入、使用新参考位置并冻结回归。当前4包索引为E9DD，其余输入仍未全部同源；完整功能/GPU回归未开始。延期门禁不自动恢复，不进入M9；无部署/提交/推送。

## 历史：同源全69项目及离线依赖准备完成（2026-11-16）

沿用c9887754/sourceE9DD捕获，未改产品/测试/注册源码。从清单枚举69项目、独立生成完整解决方案；离线准备后Debug165.19秒/Release159.63秒编译，均0警告/错误，各1508产物文件和69项目输出目录核验通过。默认宿主可选依赖边界保持；不是可选组合图或功能测试通过。

原依赖准备入口完成双配置package10＋verification6＋modules2＋sdk1，共38任务、8份回执，全部重新打开核对绑定与字节。正式151文件/journal、25固定树、8索引、6旧候选及此前分区产物未改；没有部署/提交/推送或实际EXE/worker/模型/测试执行。首次尾部审计路径混用误报保留，第二脚本规范化路径后同源同产物严格复核通过，结果F7A2ED94。[完整证据](M8_7_SCOPED_INPUT_PREPARATION.md)。

**下一步：** 复核并使用本轮8份离线回执构建完整候选包/可选Editor-Player配对图/模块SDK，继续原生tests-ON、运行支持、Python/CodeGen闭包；精确备份后切换固定输入，再以新参考位置/冻结执行合格范围。已完成全69编译不意味着现有固定输入可用。PS5.1/完整apphost及人工/E5-D/长稳延期或未验收状态保留，不进入M9。

## 历史：10组分区代码完成，完整保留功能回归待准备（2026-11-16）

补齐9个Rendering混合入口，连同Player合计10/10组代码路由。66个渲染封闭边界块仅延期实际EXE及其派生报告；保留原dotnet探针、像素/Undo/Redo、包闭包/隔离/恢复检查。SceneUiHosts子探针的内部EXE分支使用精确令牌与父级回执检查，未用dotnet结果冒充实际EXE通过。原完整入口及原超时保持默认行为。

新捕获c9887754/sourceE9DD，5103文件，精确15个测试/注册输入变化。默认Rendering依赖图Debug77.87秒/Release77.18秒均0警告/错误，控制各10/10；四份全新configure-only清单默认OFF180/ON192，原180属性及补充命令/超时/fixture核对。未构建原生目标，缺失EXE提示保留，不代表执行就绪；未执行10组完整保留功能/GPU回归或全69项目矩阵。

正式151文件/journal、25固定树、8索引、6候选及独立编译产物核验未改。正式版仍8BB，固定输入63edRelease/索引不绑定E9DD，历史8BB范围JSON不重盖。首次/第二次核验脚本路径处理失败留档，均未进入控制测试；第三次只修辅助路径处理，同源同断言通过。编译结果SHA038326F5，最终核验SHA0FED2D9F；[完整映射与证据](M8_7_RENDER_PARTITION.md)。

**下一步：** 当前同源全部69项目、原生tests-ON双配置、可选产品/原回执、运行支持和Python/CodeGen依赖闭包 → 新参考/输出位置与冻结 → 合格范围完整回归。缺依赖不能跳过后宣称通过。原24项PS5.1及完整apphost门禁继续延期；人工/模型/E5-D/长稳保持独立未验收，不进入M9。本轮无部署/提交/推送。

## 历史：Player混合入口隔离已实现，控制验证通过（2026-11-15）

本轮处理10组中的Player 1组，递归纳入 `SkinnedHostChecks → RuntimePackageChecks` 的实际启动，形成12个封闭apphost边界。原完整入口默认仍执行全部原断言；新显式补充入口保留非进程检查，记录延期/not-reached，要求12边界覆盖完整，不能将延期或上游遗漏记作通过。剩余9个渲染混合入口尚未实施。

新capturefd0e684a/sourceE675：默认Player完整测试依赖图Debug/Release编译0警告/错误；新分区控制各10/10。四个新CMake配置实际清单OFF180/ON182，原入口/属性不变；只配置、未构建原生目标，缺少EXE提示保留，不能声明运行就绪。完整 `Player.NonApphost` 尚未执行，不是功能/GPU/阶段验收通过。

正式151文件/journal、固定输入/8索引/6候选未改，正式仍8BB；原范围JSON保留为8BB历史审计快照。下一步继续拆分9个渲染入口，再统一准备新同源输入/回执/冻结并回归。无实际apphost、PS5.1、模型、部署、提交或推送。[详细映射和证据](M8_7_PLAYER_PARTITION.md)。

## 当前执行：非延期回归范围审计完成（2026-11-15）

用户在正式安装成功后要求“下一步”。本轮只核对覆盖范围、输入就绪度并更新文档；未改产品/测试/构建源码，未执行新产品测试、部署或Git发布，不进入M9。

完整机器可读清单见 [M8_7_REGRESSION_SCOPE.json](M8_7_REGRESSION_SCOPE.json)。它绑定当前source8BB33BF0/capture74777630和安装检查点435804C1，保留每个原入口名称、原超时、分类、既有定向证据以及执行未就绪状态。

| 范围（每配置） | 数量 | 本轮结论 |
| --- | ---: | --- |
| 非延期候选 | 146 | 未完成全部间接依赖审计，不能直接视为可执行或已通过 |
| 混合入口 | 10 | 需拆分实际apphost步骤与其余断言；不得整组延期或跳过 |
| 原Windows PowerShell 5.1 | 24 | 保持用户延期；不换宿主、不改策略、不标通过 |
| 原注册总数 | 180 | 名称完整、无重复、无禁用；未删原测试 |

### 混合入口的覆盖缺口

10项映射为5类：Rendering主入口1项、SceneUiHosts 1项、UI Publication Products 1项、Joint/Shadow/Recovery Products 6项、Player 1项。JSON记录精确名称、来源文件哈希、须保留断言及待延期步骤；本轮没有实现新的隔离入口。

已发现实际apphost失败可能截断后续普通功能断言，例如空场景渲染、包篡改/路径拒绝、后续FBX与物理检查。既有source-only选择器只覆盖部分分支，不能当作完整父入口通过；历史Player 36个通过也不是“36个全为非apphost”的证明。仅推迟依赖实际进程的步骤，其他断言须独立可达并逐项对照；未知间接依赖保留待审，不自动归入环境延期。

### 同源输入尚未就绪

- 从当前捕获完整列出69个托管项目，不能只验证根解决方案已有成员。
- 8个索引仅2个Release包索引匹配8BB源码；25个固定运行/支持目录仍为63ed/Release。不得重盖旧回执或混用旧源替新源验收。
- 当前7477原生Release目录为打包构建，`NCMA_BUILD_TESTS=OFF`；需要原生tests ON的双配置全量准备。
- 本轮引用原Debug/Release 180项清单，并确认当前注册源码与旧捕获逐文件相同；没有新配置原生目录或宣称新`ctest -N`结果。
- 当前定向14入口/配置、374主case/配置证据独立保留，不代表146项、混合父入口或全阶段通过。原历史360项290通过/24失败/46未执行不改判。

### 审计结果与证据

清单保护校验10/10：正常180项、缺失、重复、未知、禁用、笼统环境分类、混合覆盖遗漏、普通功能过度延期、超时上调、提前宣称执行就绪。它们是审计工具控制，不计入产品CTest通过数。

首次辅助脚本在调用apply_patch生成大清单时触发Windows命令行长度限制，尚未创建文档；原脚本和恢复日志保留在 `out/verification/m8-7/nondeferred-scope-first`。第二份仅改为有界分批patch，原分类/控制/保护条件不变。最终证据：

- `out/verification/m8-7/nondeferred-scope-second/result.json` SHA `5134AA234D4B878EEC36D8DA5629E1AD4681CD30A1F1815C6E8B2A6C47C0C6F5`。
- 范围清单SHA `B646C32615ED752FABA8CA558C9DAF6F8C1826C1BCADE2527ED60BF6320F2F4B`。
- 当前正式151文件/journal、25固定目录、8索引、6当前候选和8BB源码复核未改；`newProductTestsExecuted=0`、`executionReady=false`、`stageAccepted=false`。

### 下一步实施顺序

1. 实现明确的混合case隔离，保留原入口行为与断言；如增加补充入口，显式登记并核对覆盖，不隐藏原失败。
2. 按新源码捕获准备69项目/原生tests ON双配置，以及原可选产品、编译/包回执、Python/CodeGen离线闭包；不得用整条Build脚本绕过无部署边界。
3. 原固定参考输出已存在，先列出精确新输出/参考位置与受检输入切换方案，完成匹配冻结后再执行合格范围回归。
4. 原PS5.1/完整apphost环境延期、实际模型/人工、E5-D及长稳各自保留；安装烟测通过不自动恢复这些门禁，不据此宣布M8.7/M8完成或进入M9。

## 最新正式安装：再次替换成功（2026-11-15）

用户明确再次要求替换正式 `out/bin`。上一次 `install-current-2026-11-15` 的包验证通过、启动烟测exit4/access-denied仍保留，不修改原失败。此次使用全新 `install-retry-2026-11-15` 副本与日志，候选151文件身份和旧安装151文件均先核验；未调整ACL/MIC/执行策略/日志目录，未替换宿主或绕过验证。

1. 前置实际apphost `--validate-package` 通过；原30秒限时DX11烟测通过，8帧并释放资源。
2. 调用原 `Invoke-EditorDeployment`：暂存apphost校验、旧安装完整备份、正式交换、正式安装后DX11烟测全部通过；后者同为8帧且释放资源。四个测试进程均已退出。
3. 正式目录 `F:\NcmaEngineRelease\source\out\bin` 现有151文件，Release、AI开启、扩展关闭。source `8BB33BF03B571489DBD5928518957047D0275B6F57615F95D1F0F8CB4C60DED7`，capture74777630，源码交付提交d7e5885。
4. 正式EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；DLL `E03AF7A64F9782AEFE424D175B4E8C1D64878B660C98DFF794918F0FF4694106`；生产manifest `85418BD01B45166FE58F9FD74A3A1938A8128F8E5411A5D092E98B5CB09B87FD`。
5. 旧151文件精确保留并核验于 `out/deployment/24edd4cb7b394e7a8408a3bbcf9df57f/backup`。journal为Complete，SHA `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

本次result SHA `CA2FBA65260ECA020108E2DADC22108C42CCB32214C162ACDD102165B77BC337`；新 `out/verification/m8-7/install-retry-2026-11-15/installed-checkpoint.json` SHA `435804C13885D6EEF2B02952E88DA9CD2F5C9F9ADA14E02341656782B85503C0` 是当前正式安装/部署日志基线。原E025检查点及379AA113/F5BDC19D正式安装预期均转为历史，不得直接调用旧CheckProtected误判；历史数据不改写。固定25运行/支持树、8索引和6当前候选均核验未改；固定运行输入仍63edRelease，候选/正式为7477，不是全量同源输入验收。

这次只恢复安装必需的apphost检查，不说明环境根因已永久修复，不替代全部apphost回归或整阶段验收。PS5.1、人工/E5-D/长稳等独立延期项不变。本次安装后仅同步状态文档，没有新增源码提交或推送。

## 最新交付：已纳入19项变化、重建和定向测试（2026-11-15）

用户明确要求将18改1新全部纳入，重新构建后提交推送。此前文件数保护失败和旧候选全部保留，不改判。

- 新捕获 `747776306c4a488b87ee5f22ec6062b3`，5096文件；source `8BB33BF03B571489DBD5928518957047D0275B6F57615F95D1F0F8CB4C60DED7`；manifest `46F4048B9C013E64AFE1FE28046B7179095B53D65B9864F76F40F7CC5C366C00`。
- 原六任务离线准备，原生265步、原六产品Release发布成功384.79秒，完整文件闭包核验通过。AI候选 `out/package/m2-7/Release/0aabbefb5fc84e5f94e9ad7ee7c214f0/editor-ai`，151文件，AI开启、扩展关闭。
- EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`；DLL `E03AF7A64F9782AEFE424D175B4E8C1D64878B660C98DFF794918F0FF4694106`；部署manifest `C75AB6322D29AB1FDE56C44C83D84EAFE814E3A503249439AE4E3D33F43F61EA`。引导apphost同哈希是正常的，不能只看EXE哈希判断托管逻辑是否更新；不得只复制单个EXE脱离包闭包。
- 独立原六图离线verification准备；实际Services.Tests（包括实际Editor）及AI.Tests图：Debug85.80/101.18秒、Release94.18/77.33秒，均0警告/错误。不是全解决方案或全部可选变体构建。
- 私有CTest仅绑定原13个workflow contracts入口和原AIContracts入口，保留30/60秒超时；`ctest -N`和JSON各14项，Debug14/14（9.31秒）、Release14/14（8.86秒）。每配置374个主用例通过；嵌套8用例7通过1故意失败属于原观测harness负控制，父用例验证完整执行和失败保留，不计为额外产品失败或额外374用例。
- 新证据目录 `out/verification/m8-7/delivery-current-2026-11-15`；compile-result SHA `5E7226A4A5D2A984987B418461E0E63F09A2BF3CD407C4083D534FCB58AEC8A6`，test-result SHA `A32A5EE06670F0C80F395213892626399CA9CCCCDEC95EAF1A219497D4BF76ED`。完整LastTest.log与JUnit分别固定，不能仅以截断stdout推断case覆盖。
- 当前混合输入checkpoint SHA `E025CB6046DC0DAB44075794DB6FB5A0CA228658AC84801E314F6BF708D996A2`：固定25运行/支持树仍63ed/Release，只有两个Release包索引推进7477（m2-7 `63B166E0...`，m8-4 `E3717B57...`）。8索引均预先独立备份，旧567874六产品仍完整。不能把旧全量输入/回执改签为当前全量通过。
- 正式151文件、EXE379AA113、journalF5BDC19D保持；未启动实际EXE、PS5.1或真实模型，未部署。两类环境门禁仍延期；本次定向通过不是M8.7/M8/E5-D/人工/长稳验收。
- Git范围224项源码/测试/构建脚本/文档，排除AI配置、密钥、IDE及out；提交/远端结果以本目录git-commit.json、git-push.json及Git为准，不提前宣布成功。包Git元数据仍是构建时4fac检查点，精确源码以本次捕获指纹为准，不重写manifest。

以下为历史交付与暂停记录，由上述最新授权和证据更新当前状态。

> 最新交付暂停（2026-11-15）：Publish.ps1 在任何 staging 之前因文件数不符停止（实际 224，初始记录 223）。随后确认 18 个已捕获源码修改、新增 WorkflowOfflinePreparationTests.Receipts.cs，当前 source8BB33BF0 与候选 source3855A93E 不同。全部在途修改保留，HEAD4fac2dd、索引空、未提交/推送/安装。候选567874b9仅为保留的旧捕获产物；原 git-publish.log 失败不改判，后续只读核验见 delivery-2026-11-15/source-drift.json。需先确认统一源码范围，不得只增加计数或改签旧回执；此前223计数和准备交付措辞由本段更新，历史记录保留。

## 1. 当前入口与结论边界（2026-11-15）

### 最新：源码交付与Release AI候选重建，正式安装未更新

用户要求“提交推送 更新exe”。源码交付限源码、测试、构建脚本和文档，共223个待提交文件；不包含本地AI配置、密钥、IDE状态或out产物。Git main起点与远端核对均为 `4fac2ddfa05bc18a3db810d00c810a64540d2843`；交付按**开发检查点**记录，不能称完整验收通过。具体提交与推送结果以Git和本次 `git-commit.json` / `git-push.json` 为准，未完成前不预先宣称远端成功。

待交付内容检查包括路径/类型/大小白名单、JSON解析、差异空白检查和凭据模式扫描。首次宽泛 `sk-...` 匹配位于历史task证据路径内部，人工核对前后文本确认不是密钥；改用凭据前缀边界后0项命中。没有读取机器AI设置或密钥库；模式扫描不等于任意隐私内容不存在的数学证明。

#### EXE构建结果与安装边界

复用已核验的5a899捕获（source `3855A93E5CDF4FE9D822B468F3C4DCFDC45139C6778F2687D468556F2298C5FC`），原6-job独立离线依赖准备后，以VS2022/MSVC14.44.35207执行原打包器。新原生265步构建及托管发布成功，日志未发现编译警告/错误；574.50秒含校验，不作为性能数据。生成原默认Editor、4种Player和AI Editor共6产品、652文件，清单/哈希/同捕获绑定及依赖检查通过；不是全69工程或完整测试矩阵验收。

新AI候选完整目录：`F:\NcmaEngineRelease\source\out\package\m2-7\Release\567874b99c35469c952b36408b8dfb05\editor-ai`。Release / Windows x64 / framework-dependent，AI启用、扩展关闭，151文件。

| 文件 | SHA256 |
| --- | --- |
| `NcmaEngine.exe` | `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182` |
| `NcmaEngine.dll` | `7ABFB62CEEDD5A16FB693D94B48EA4A0C312A87AEEC30CC89B3552D77EF71C39` |
| `deployment-manifest.json` | `D763BEF61A5C784DABC18BE6930F51EDF03C353CC16BD3BD4DAC9CEF4830EAA6` |

**正式 `out/bin/NcmaEngine.exe` 未替换。** 用户延期两类环境门禁没有豁免原部署流程中的实际apphost验证和安装烟测。本次不重新尝试已知受阻门禁、不启动候选、不调用部署、不通过dotnet替代/日志回退/改ACL或策略制造通过。正式151文件、EXE379AA113及journalF5BDC19D保持原值；候选不可标已安装、已运行或已验收。正式安装须恢复并通过原门禁后另行完成。

包清单保留构建时的提交前Git元数据，以捕获SHA绑定真实编译输入；不在后续提交后重写清单冒充其Git提交ID。

#### 两个包索引变化与后续验证

先独立备份全部8索引，再由原打包器更新以下两项，原流程生成的旧索引备份也已核验；其余6索引和25固定运行/捕获支持目录均未变。这是两个独立写入，不是跨文件原子事务。

| 索引 | 更新后SHA256 |
| --- | --- |
| `out/verification/m2-7/Release/packages.json` | `26E8E4C19DDC53811B47CC57C5AE4114FA01AADEBB48D27D17E5A1F97BC456D5` |
| `out/verification/m8-4/Release/packages.json` | `EDE9898F76068A33D04489A2FB2C9708956BC5BCD32DD440DA576341D72DD37E` |

当前受保护输入检查点：`out/verification/m8-7/delivery-2026-11-15/protected-inputs.json`，SHA `F5E405F446A10EF52C5E89C3370D552AE1F05F36D12A4D2FFBA568C45E909C5B`。固定运行/其他编译回执仍63ed/Release，两个Release包索引为新5a899；**当前是明确混合的准备状态，不可跑旧完整绑定并当作新源验证，也不可继续使用原03EA全索引检查而不处理这两项变化。** 原完整冻结和失败记录保留，不修改旧回执或宣称历史所有路径仍原样。

本次证据目录 `out/verification/m8-7/delivery-2026-11-15/` 包含baseline、独立索引备份、offline preparation、toolchain、package.log、products、package-result和candidate记录。`candidate.json` SHA `5051EEC8D42C051D497E616897C6E5CB50EDA446FE710CF5F3CBB4D7B1A61ABB`。新测试0；先前动画定向20/20保留，M8.7/M8整体、人工/模型/目标机/长稳门禁不因此完成。

### 最新用户决定：两类环境门禁延期（2026-11-15）

用户明确指示：**“延期这两类环境门禁”**。这项决定只改变以下两类门禁的执行时间，替代之前“等待环境后才能继续”的安排，以及自动“F主体结束后立即运行原PS5.1组”的顺序；不改变原测试结论、测试实现、发布或安全校验。

| 延期类别 | 范围 | 当前安排 |
| --- | --- | --- |
| 实际apphost执行环境 | 当前Low标签/外部用户日志访问拒绝相关的实际EXE宿主环境门禁；已有每配置10个受影响入口的证据 | `deferred(user)`，不反复重试已知环境失败；原失败日志保留 |
| Windows PowerShell 5.1脚本环境 | 原24项/配置专项及其间接PS5.1依赖（含SDK链），当前有效Restricted | `deferred(user)`，不立即追加原宿主测试，不以PS7/内联脚本/Bypass替代 |

未指定恢复日期。后续用户明确恢复时，先确认受支持环境、当前源码捕获及匹配运行输入/回执，再执行原命令、宿主、超时和断言。延期期间不重复询问同一环境前提，不因此自动更换唯一工作区或修改ACL/MIC/执行策略。

#### 保留的证据与非延期范围

- 原360项账本仍是 **290通过、24失败、46未执行**。本次没有执行新测试；不把旧apphost失败或PS5.1启动失败改写为通过、跳过或未执行。
- 动画契约修复仅证明5a899捕获的双配置各20/20；旧固定运行输入/索引仍63ed/Release，不能把不同源码的结果合并成完整通过。
- 这两类是**环境门禁范围**，不是整组禁用测试的许可。`NcmaRenderingTests`、`NcmaPlayerTests` 等混合入口中的非环境用例仍须验证；后续执行前需列明精确延期步骤、保留用例及覆盖对应关系，不能简单排除整条入口后宣称其余全覆盖。
- 新功能失败、动画回归、权限与安全合同、资产闭包、ABI/格式、代码生成等不因环境延期而免测。人工客户端/真实模型、E5-D目标机、性能与长稳仍按各自原状态处理，不能扩大本次延期范围。
- 不删除原CTest条目或缩小原清单；未来报告分别记执行结果与用户延期范围。延期不是正式安装许可，也不自动使M8.7/M8完成或授权进入M9。

#### 下一步顺序

1. 核对M8.7剩余**非延期**范围，特别是受影响混合入口中的功能覆盖；保存显式分类，未知依赖不得默认归入环境延期。
2. 按当前源码补齐同一捕获的构建、运行依赖及原回执；恢复必要的原始完整清单，不复用旧63ed验收或覆盖已有固定参考输出。
3. 执行可运行范围的Debug/Release回归，失败仍定位修复；阶段报告保留两类用户延期和其他独立债务，不能标“完整验收通过”。
4. 待用户明确恢复这两类门禁后，在受支持环境按原门禁补验；正式部署和Git交付仍是独立授权动作。

本次仅更新协作记录、README和路线图/阶段计划，没有产品或测试源码变化、构建、测试、部署或Git发布。下文环境诊断及失败记录属于历史事实，继续保留。

### 历史：只读环境诊断完成，宿主门禁等待外部前提

动画修复后的5a899捕获/source3855A93E未变。此次不启动引擎、测试或模型，不修改产品、测试、生产脚本、安全设置或部署；只读查询并将结果写入新的证据目录。正式151文件、EXE379AA113、journalF5BDC19D及当前捕获已重新核对。

#### 已观察事实与归因限制

| 对象 | 本次只读结果 |
| --- | --- |
| `F:\` | icacls输出未显示Low完整性标签或拒绝项 |
| `F:\NcmaEngineRelease` | **显式** `Low Mandatory Level:(OI)(CI)(NW)`；`Everyone:(CI)(DENY)(S,DC)` |
| 唯一工作区 `F:\NcmaEngineRelease\source` | 继承上述Low和目录拒绝项 |
| 正式EXE、63ed失败Release候选EXE | 均继承Low标签；字节不变 |
| `%LOCALAPPDATA%\Temp\NcmaEngine\EditorRuns` | 未显示完整性标签；其DACL不继承F盘根目录拒绝项 |
| 本次诊断调用者 | whoami观察High完整性组；**不是失败apphost令牌测量** |
| Windows PowerShell 5.1 | 5.1.19041.6456；有效策略Restricted，MachinePolicy/UserPolicy/Process/CurrentUser/LocalMachine均Undefined，进程策略变量null |

Windows MIC规定未标记对象按Medium处理；普通进程创建完整性取用户与可执行文件两者较低值，Low进程不能向更高完整性对象写入。这与此前实际apphost外部日志目录拒绝相符，且解释了为何单看管理员身份不够。[Microsoft MIC文档](https://learn.microsoft.com/en-us/windows/win32/secauthz/mandatory-integrity-control)。**这是当前标签和系统规则支持的环境机制判断；本次未启动失败apphost、未重新测量其令牌，不能作为新启动验证、设置者归因或所有失败的统一根因证明。** 根目录的DACL拒绝项另行记录，不能据此声称它直接导致了C盘外部日志目录创建失败。

PS5.1在Windows客户端所有作用域均Undefined时，有效策略仍为Restricted；该策略允许单条命令查询但不允许运行脚本。[Microsoft PowerShell 5.1文档](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.core/about/about_execution_policies?view=powershell-5.1)。本次只运行GetExecutionPolicy查询，**没有执行.ps1测试case**，也没有设置或清除进程策略。此前两条原入口的策略拒绝及46条未执行保持原记录。

2026-10-28最初独立目录“无Low/拒绝项”的历史观察不被改写；但**当前**该环境前提已不成立。标签/ACE设置者和发生时间未知，不归咎防护软件或某工具。仅改子目录名称、重新构建或从高权限调用者启动不能据此视为已排除继承标签影响。

#### 证据与恢复条件

证据：`out/verification/m8-7/f-environment-audit-first/Inspect.ps1`、`acl-0.json`至`acl-5.json`、`diagnostic-caller-groups.json`、`policy.json`、`result.json`。结果SHA256：`066DBB1EA0B6CC5B0CB3F976F0B8E00552B49585351F63066FA22EED9B28ED98`。新增测试0，未启动引擎，未改ACL/MIC/执行策略/令牌，未启用Bypass、PS7替代、日志回退、强制清理、部署或Git发布。

剩余宿主门禁在这里停止，等待用户管理的受支持执行环境或明确延期方向。不能自行删拒绝项、重置标签、换日志根目录、把EXE换成dotnet启动来制造通过；唯一工作区仍是 `F:\NcmaEngineRelease\source`，未经用户确认不自动迁移。

恢复时先核对环境、正式安装/历史证据及当前源码；准备同一新捕获匹配的全量产物、运行输入和原回执后执行原apphost与PS5.1门禁。延期若获确认，只登记未执行和范围变化，不算通过。动画双配置20/20是已完成的定向结果；原360项290/24/46账本、M8.7/M8未验收及人工/性能/长稳债务均保留。

### 最新：动画外部文件冲突测试已修复，双配置定向通过（2026-11-15）

本次只修改 `managed/Ncma.Editor.Services.Tests/Program.cs` 和 `AiAnimationWorkflowTests.Joint.cs`；产品、权限、文件冲突校验及生产脚本不改。正式EXE未更新，没有Git发布、真实模型调用、密钥访问或安全策略变更。

#### 先观测，再修正断言

保留原 `Reject(...)` 和0回执断言，仅在返回路径打印诊断，并增加仅测试使用的 `--ai-animation-workflow-tests` 分组入口，仍由原CaseHarness跑完所有case再汇总，原全量登记不删除。首次诊断图Debug编译0警告/错误、79.66秒；产物收集辅助脚本误以项目名寻找编辑器DLL，实际入口是 `NcmaEngine.dll`，因此在测试前失败。原脚本、捕获6996b9ca和 `compile-result.json` 保留；新BuildSecond脚本只改产物名及证据目录，没有放宽验证。

第二次诊断捕获 `a6499fe8db3c4dfa99fde2eba930bd53` / source `14E8C8171F39440915E632691BB85988D243DBB507BEF88F022132CF9DA721D6`，Debug编译0/0；原19例全部到达，18通过、1失败，11.23秒。实际记录明确：

- `Status=conflict`、`Code=graph_file_conflict`、`Changed=false`、`Replayed=false`，当前与执行Revision均0。
- 原领域服务记录一条相同ProposalId/Fingerprint的失败回执，`RecoveryRequired=false`。
- 文件与场景字节不变，Undo/Redo均0，Play不存在；没有成功提交或越权写入的证据。

原因是原AnimationGraphCommands抛出 `EditCommandRejectedException`，原EditSession把它转成结构化冲突结果，原DomainProposals记录已经尝试执行的失败回执。取消/撤权则在命令执行前被拒，仍应抛异常且无回执。旧夹具把不同层级的拒绝混为同一断言。

#### 最终修复与验证范围

外部文件冲突分支现在逐项核对结果、UUID/会话、Revision、完整回执；确认票被消耗，重复确认必须以 `proposal_confirmation_required` 拒绝且不能增加回执。另新增真实AiAuthoringWorkspace UI确认路径用例，得到相同冲突结果。取消/撤权原异常和0回执要求不变；原文件/场景字节、固定资源CPU播放、Undo/Redo验证均保留，并加强为完整EditState前后一致，取消清理后再检查一次。

新捕获 `5a899c55caeb42fab7547e5fce6db285`，5095输入；source `3855A93E5CDF4FE9D822B468F3C4DCFDC45139C6778F2687D468556F2298C5FC`，manifest `F836FB09564FA6C2569ACEB7DE27215403B946CE5F05CF6CE01D0486B69B4C90`。与63ed逐文件对比只有上述两个测试文件变化。

| 本次验证 | Debug | Release |
| --- | --- | --- |
| 原AI Services.Tests及实际Editor依赖图编译 | 0警告/0错误，79.51秒 | 0警告/0错误，79.90秒 |
| 动画工作流完整分组 | 20/20通过，11.48秒 | 20/20通过，11.66秒 |

两配置先走原独立离线依赖准备，再从捕获副本 `--no-restore --no-incremental` 编译。每配置的Gameplay/MCP依赖从同一编译图复制到新私有运行目录，未替换固定目录；原180秒上限不变。所有19个既有动画工作流用例加1个新UI用例均执行，既有取消/撤权、资源审批、CPU速度、Undo/Redo和原图校验负例均通过。没有执行DX11动画图像门禁、全69工程、全可选矩阵或完整F，因此不据此宣称这些通过。

CTest对通过项的JUnit标准输出默认截断到1024字节；完整逐例证据取自两配置 `Testing/Temporary/LastTest.log`，最终报告固定其SHA并逐项核对20条PASS及两种外部冲突记录，不仅依靠CTest的1/1入口汇总。

证据路径相对 `out/verification/m8-7/`：

| 记录 | SHA256 |
| --- | --- |
| `f-animation-diagnostic-second/test-result.json`（原失败） | `E363314201E1056C95B7158C7B084539D30E13901EC9829EE12C3D9D1A1882B9` |
| `f-animation-repair-second/compile-result.json` | `D8EBF14EF147F33C8C958FCFEDEFA36904ECDF8B78A1727C408868CCB32B6A56` |
| `f-animation-repair-second/test-result.json` | `2766D7D45CC138678C4E0F6B65B1EA309CDBC15323793FF477DA641388F34306` |
| `f-animation-repair-second/final.json` | `122E26E2914548EF092781D2BFE278F12EA9E67B0A1FB852D2E7998192AC77DD` |

最终核对历史Release冻结的10586独立文件、813棵产物树均未变；活动23目录及2捕获支持目录、8索引、正式151文件与部署日志不变，本次路径/名称范围辅助进程0。这里指历史产物与证据完整，**不是旧live-source stamp仍匹配当前代码**。正式EXE仍379AA113，journal仍F5BDC19D；固定/共享输入仍63ed/Release，没有新安装权限或全量验收结论。

**后续：** 动画夹具问题已在新捕获定向关闭；10项实际apphost访问拒绝和PS5.1原宿主策略阻断仍是独立未解决项。历史360项290通过/24失败/46未执行保持原结论，不把其中两条旧动画失败改判。继续门禁前需要受支持环境，以及新源码匹配的全量构建/运行输入/原回执；禁止复用旧63ed回执、策略绕过或盲目覆盖两配置KernelReferenceCapture。M8.7/M8及人工、模型、性能、长稳验收仍未通过。

### 历史：双配置F主体完成；PS5.1原宿主被策略阻断，整体验收未通过

本轮延续同一63ed捕获、5095输入、source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`、manifest `CAA33938EADCA22D8A199038A6A4E6E2D1F196F0FFF51DEE589CE727C71DE0CA`。产品、测试及生产脚本源码没有修改；没有新构建、部署、Git发布、真实模型调用或用户密钥访问。

#### Release受检切换与冻结

仅切换规范 `out/managed`（37文件）、捕获副本 `source/out/bin`（145文件）和 `source/out/managed`（37文件）。先独立备份219旧文件、暂存219新文件并备份8索引；检查精确路径、物理身份、重解析点、完整集合与哈希及219次独占读取，再只读演练和成对移动。三处旧原目录另保留于 `f-release-switch-first/retired/`，不是删除或跨目录原子事务。12条事件、双份旧文件及新文件全部核验；8索引不变，正式 `out/bin` 不在切换范围内。

首次准备脚本筛选共享目录的PowerShell表达式触发ParameterBindingException，复制/移动均0。原 `Prepare.ps1`（SHA `210C97CAAE4FB83738137444E2055C8105BD9F0EBAAF943EE3E59CD1DE4424F0`）和 `prepare-result.json`（SHA `B1D947D2A78A4C1AB869F5C2D884730866FD22623D9137B164006602EC241F01`）保留；`PrepareSecond.ps1` 只改该表达式与新证据文件名，校验规则不变。自动审批曾在启动前拒绝隐式演练请求；只读核实 `[switch]Execute` 与false分支提前return后，显式 `-Execute:$false` 请求获准并通过，随后独立申请实际 `-Execute` 切换。没有另换移动手段绕过拒绝。

原Debug冻结的10,553独立文件均未变，805棵树仅这三处配置变化，原内容在保留位置和独立备份中完整。新Release冻结10,586独立文件、813棵树/39,402树内文件，包含完整Debug证据和新保留文件；运行器精确绑定。原双配置清单仍180项，命令/宿主/超时/断言不改。**当前权威活动输入为 `f-release-switch-first/active-inputs.json`，规范共享与捕获内支持均已是Release；不要再调用默认要求Debug的CheckCurrent/CheckSupport。**

#### 测试总账

| 原清单范围 | 配置 | 通过 | 失败 | 未执行 |
| --- | --- | ---: | ---: | ---: |
| F主体156项 | Debug | 145 | 11 | 0 |
| F主体156项 | Release | 145 | 11 | 0 |
| 后置原PS5.1 24项 | Debug | 0 | 1（入口启动受阻） | 23 |
| 后置原PS5.1 24项 | Release | 0 | 1（入口启动受阻） | 23 |
| 两配置原360项合计 | — | 290 | 24 | 46 |

Release原CodeGen构建/两产品隔离发布2项均通过，144.73秒；其余154项143通过/11失败，660.63秒。运行器全程1016.81秒包含完整哈希审计，不是性能验收。全部156项有终态且无主入口not-run；早退legacy harness不能据此证明内部全部case到达。Editor Services两配置均430=429通过/1失败，Player均37=36通过/1失败。

Release失败名单与Debug逐项相同：10项实际apphost日志目录访问被拒（包括独立固定哈希的SceneUiHosts子日志），1项动画external-file夹具期待异常而原命令返回conflict并记录回执的问题。当前规范工作区与Release捕获EXE仍观察到继承Low标签，目录拒绝项仍存在；未修改ACL/MIC/防护，不把所有失败或标签设置者归因于同一未知原因。动画失败未修复、实际返回值仍待单独记录，不因此声称发生越权写入；原嵌套injected-assertion负控制不另算失败。详细原失败分析见下节Debug记录。

#### 主体之后的原Windows PowerShell 5.1检查

严格在两配置主体终态及独立报告落盘后执行，不要求主测试先全通过。将原 `NcmaWorkflowTests.InventoryContracts` 的两行CTest定义逐字复制到新私有日志目录，重新对比原命令/属性，保留实际 `C:/Windows/System32/WindowsPowerShell/v1.0/powershell.exe -NoLogo -NoProfile -File .../Test-M8_6Inventory.ps1` 和30秒超时；不覆盖原native Testing日志。这个入口不消费共享运行产物，因此两配置均可在当前共享Release下做原宿主检查，不能据此混跑依赖Debug共享支持的其他入口。

宿主版本5.1.19041.6456。两配置原入口均返回CTest exit8，原日志明确 `running scripts is disabled on this system` / `UnauthorizedAccess`；**case体0启动**，不是10条断言失败或测试通过。未设置或清除策略，未用Bypass，未换PS7。每配置其余23项记 `not-executed(environment-host-policy)`，合计46项没有尝试；包括间接依赖PS5.1的SDK链。要继续这些门禁，需要用户管理的受支持脚本执行环境，不能通过更换宿主或放宽规则制造通过。

#### 精确检查点与后续

以下路径相对 `out/verification/m8-7/`：

| 记录 | SHA256 |
| --- | --- |
| `f-release-switch-first/plan.json` | `DD424087FA5CE66E675E3F4B3F4ECE47864D781DEB77F65D124F7F40261ACF61` |
| `f-release-switch-first/activate-result.json` | `290637A9EF4898C199A47F8D4FF796BD1879BB3C4F91409952AE4FF4171F714A` |
| `f-release-switch-first/active-inputs.json` | `03EAED86107139E22CA271D2B22FE593363EE318FED988A46FBED2EB9D53BBBB` |
| `f-release-first/freeze.json` | `B2042217DFFFF7B6765C405F89C1A29DC1AD79FED8971AFFCF5F92E71C3DD364` |
| `f-release-first/audit.json` | `11CDE8E4DB1B1894D4D0DC990159EBC31A5ABF9F0F0BA2D7ADB0BEDB3219C338` |
| `f-release-first/result.json` | `9AC3B481B034966D04652301866AD73A0BC9990F575904C0B7DD5EBA8F02D64A` |
| `f-release-first/after-all-audit.json` | `E5E291F363165BBE8963D912340F6A3F18B576869EE7318D604845DD4B148DB7` |
| `f-release-first/inspection.json` | `F36990DC20DE157553D665E265F0C71E617DDF9DBE4AF53B673BD3F41402048A` |
| `f-post-ps51-first/result.json` | `73ADB26165C2EE34B0328CAB01CED3255FDA638289E51AB8B09CAD33733C0D89` |
| `f-post-ps51-first/after-audit.json` | `0EFD5ABDF0B71079EA25A15FDE86B5781D4AB886F6CDEE7F712FA1A9B791CD46` |

Release测试前/CodeGen后/全部测试后/独立收尾、PS5.1探测前后完整冻结均未变；旧Debug报告与全部证据保留。正式151文件、EXE `379AA113435A8E7F44CC02120BDE9DF95AA5129E1DD154005712694A1E9B1C3F`、journal `F5BDC19D5269B3253489FC0D0E36B73FC8B89E08E14FA2A898B0E6E0FCFEBEF1` 未变。原Release两个CTest均退出，收尾时受检名称/时间/路径范围内残留辅助进程0，不作为全系统孤儿进程证明。本次受控切换只改变测试运行配置，未更新正式EXE。

**下一步分开处理：** 先单独记录动画冲突的实际CapabilityResult与失败回执，依原契约修复夹具，保留文件字节、播放、Undo/历史、权限和二次确认断言；任何源码改动均需新捕获/匹配验证，不重标本轮结果。实际apphost与PS5.1需要受支持执行环境，原失败不改判。两配置KernelReferenceCapture固定输出现均已生成，禁止盲目重跑覆盖。M8.7/M8仍未验收，不进入下一个正式里程碑；人工、模型预算、长稳、代表性大世界/E5-D性能门禁保持独立未验收。

以下为历史记录。

### 最新：Debug F 主体终态，145通过／11失败，阶段未验收

本轮未修改产品、测试或生产脚本源码，继续使用63ed捕获、5095输入、source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`、manifest `CAA33938EADCA22D8A199038A6A4E6E2D1F196F0FFF51DEE589CE727C71DE0CA`。先补齐上一轮文档，再建立当前完整运行绑定与新冻结；所有测试由捕获副本的原入口执行，未使用整条Build、替换宿主、提高超时或联网还原。

#### 输入与执行结果

- 双配置原 `ctest -N` / JSON均180项，命令及属性逐项相等，分组保持2项CodeGen＋154项其余F＋24项后置Windows PowerShell 5.1。当前共享配置仍Debug，未切换Release。
- 冻结覆盖10,553独立文件、805棵目录树（38,923树内文件），包含当前输入、精确保留的历史输入、新旧备份、选定工具和独立Python；不声称完整已安装SDK hermetic。新Debug运行器路径及SHA绑定到冻结，不再是“准备但未绑定”。
- 原CodeGen构建合同和Editor/Player两种隔离发布已真正执行，**2/2通过，143.20秒**。预期编译拒绝仍按原断言检查，不把其中非零编译退出误算失败；两种产品发布没有启动应用。CodeGen内部 `formalBefore/After` 指捕获内运行支持EXE，正式安装另由整体冻结核验。

| Debug范围 | 已执行 | 通过 | 失败 | 未执行 |
| --- | ---: | ---: | ---: | ---: |
| 原CodeGen入口 | 2 | 2 | 0 | 0 |
| 其余F主体 | 154 | 143 | 11 | 0 |
| F主体合计 | 156 | 145 | 11 | 0 |
| 原后置Windows PowerShell 5.1 | 0 | 0 | 0 | 24 |

其余F主体原CTest耗时760.39秒；运行器全程1113.30秒，含完整哈希审计，均不是性能验收数据。CTest未遇首个失败即停，全部156项有终态；原早退harness不能因此推断内部每个case均执行。Editor Services明确汇总430=429通过/1失败；Player37=36通过/1失败。Release180项本轮均未执行。

#### 失败逐项归因边界

10个实际apphost相关失败入口：`NcmaRenderingTests`、`.SceneUiHosts`、`.SceneUiPublicationProducts`、`.SceneUiJointProducts`、`.ShadowJointProducts`、`.GraphicsRecoveryJoint`、`.GraphicsRecoveryJointOff`、`.GraphicsRecoveryJointLow`、`.GraphicsRecoveryJointMedium`，以及 `NcmaPlayerTests` 的Package case。前缀省略项均为 `NcmaRenderingTests`。均有 `editor_user_data_access_denied / UnauthorizedAccessException / 0x80070005` 原证据；SceneUiHosts的诊断来自另行固定哈希的 `scene-ui-host-Debug/7489d2c1c77a4336a2f7fc5140a9a963/relocated-editor/editor-apphost.log`，不是凭相似栈猜测。

只读icacls显示：**当前规范工作区及失败捕获EXE带继承Low标签，工作区有DENY(S,DC)**。本轮没有识别标签设置者或读取失败瞬间的进程令牌，不能将这一观察扩大为所有失败的唯一根因。正式安装标签也单独留证；没有ACL/MIC、执行策略或防护修改，没有dotnet替代apphost、日志目录回退、自动重试。原历史“独立目录无Low”的观察不代表当前状态。

独立的第11项是 `NcmaEditorServiceTests` 中 **M8.7-C2 animation speed binding external-file keeps original playback**，失败于 `AiAnimationWorkflowTests.Joint.cs:136` 的 `Reject()`。静态核对原链路：`AnimationGraphCommands.Prepare` 对外部字节变化抛 `graph_file_conflict`，原 `EditSession.Invoke` 将其转成 `CapabilityResult(Status=conflict, Changed=false)`，`EditorDomainProposals.Confirm` 随后记录尝试回执；新夹具却要求直接抛异常且0回执。**失败夹具未记录实际返回值，暂不把静态分析当动态通过证明，也没有证据表明发生越权覆盖。** 下一轮须记录精确返回值/回执，保留文件字节、播放、Undo/历史、权限和二次确认断言，按原契约修复并重新捕获测试；不改生产拒绝语义来迎合夹具。

日志中的 `M8.6 fixed workflow-contracts-v1 ... injected assertion` 是原汇总harness负控制，所属外层case通过，不是额外失败；不得通过搜索所有FAIL字样重算分母。旧失败记录、完整JUnit与stdout/stderr不改判。

#### 证据与下一步

| 记录 | SHA256 |
| --- | --- |
| `f-inputs-first/readiness.json` | `6475302C39DE6E249557510CD916D26F1CCC1D43EE07D3359E61E3302655E647` |
| `f-inputs-first/freeze.json` | `6E4446082976FB5AFCF2F13B5626010FD7059177942C38793A6E3FF4E807BB18` |
| `f-inputs-first/audit.json` | `99DD4C344648223E25E5B76C64F630B3D75C9823410D8E311E93FB4A0F0C8C14` |
| `f-debug-first/Run.ps1` | `D76DC24F7F29A77A1CFC79382305EB81FFAD9BA7CAB69E01FFB79432270B52F4` |
| `f-debug-first/result.json` | `2D98AF64242FBE1044C126DC7033ED12F990C2E7839DCBE6F8D31C79B35A2EC7` |
| `f-debug-first/after-all-audit.json` | `914417123C7DBC783F832845B984F2800FEFB0C1A2815BA9A87EA7E8F202E239` |
| `f-debug-first/inspection.json` | `B2F5596DC89339DAE5630F9B8694AF449F91D4EC907F6313E61668B5742E4352` |

以上路径均相对 `out/verification/m8-7/`。测试前、CodeGen后、全部测试后及独立收尾检查均确认完整冻结未变。正式151文件、EXE `379AA113435A8E7F44CC02120BDE9DF95AA5129E1DD154005712694A1E9B1C3F`、journal `F5BDC19D5269B3253489FC0D0E36B73FC8B89E08E14FA2A898B0E6E0FCFEBEF1` 未变；本轮没有部署、Git提交推送、真实模型调用或密钥访问。原两个CTest进程均退出，受检时间/路径/已知名称范围内残留辅助进程0，不扩大为全系统孤儿进程证明。

**下一步：** 按已授权流程备份核验并切换三处Release共享运行支持（规范out/managed、捕获内out/bin与out/managed），重新绑定Release运行器/冻结，再执行同源156项F主体。两配置主体终态报告后执行原24项Windows PowerShell 5.1/配置，不要求主体先全通过；环境不支持则明确记录阻断，不Bypass、不换PS7。动画失败和宿主环境分别修复，任何源码改动需新捕获/回执/相应门禁，不能重标63ed证据。当前Debug固定KernelReferenceCapture输出已经生成，**禁止直接重跑覆盖旧输出**。

本轮不是M8.7或M8整体验收通过。实际人工界面、模型预算、代表性大世界/E5-D性能与长稳门禁仍独立未验收。上一条 `e-fixed-input-cutover-first/post-documentation.json` 固定的是此前文档版本，不作为本次新增测试记录的文档哈希证明。

以下为历史记录。

### 最新补录：固定23目录切换与原回执已完成

本节补录11月14日已完成的工作。上次两次文档写入请求均在进程启动前因审批超时/连接故障未执行；11月15日用户要求继续，先核对原最终记录与活动检查点哈希，再补录。没有重新执行切换或重标旧证据。

仍使用 `63edb4c3d5934fd3986751844f8edafc`、5095输入、source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`、manifest `CAA33938EADCA22D8A199038A6A4E6E2D1F196F0FFF51DEE589CE727C71DE0CA`；产品/测试/生产脚本源码未改。证据根 `out/verification/m8-7/e-fixed-input-cutover-first/`。

- 精确23目录/1357旧文件独立备份、1357新文件暂存、8索引完整备份；进程检查与1357次独占读取、物理目录身份/重解析点/完整集合/字节检查及只读演练通过。占用检查是时点观察，不保证消除并发竞争。
- 原生PowerShell精确成对移动：先保留原目录到 `retired/`，再移入暂存；23项完成、92条事件留证，旧原目录和独立备份各1357文件完整。无删除、Force、合并覆盖、自动重试，不是跨23目录原子事务。计划SHA `009A32A04BD683943FE9A5D47E22BBDDADD0395134960B88BB62A5E074FB9590`；切换结果SHA `E1CB0C83E597498E37F63EB863DAD50DDEC6400439C7E2334576DADB5C4C8523`。
- 原AI入口每配置完整AI/合同图 `--no-restore --no-incremental`，原扩展入口按Editor→Player顺序及原 `--no-restore`。共12图编译0警告/错误，产物与激活输入字节一致；Debug/Release调用全程224.71/224.30秒（含核验，不是性能结果）。四组离线准备上下文重新打开核验，没有功能测试或整条Build捷径。

| 配置 | AI原回执代次 | AI索引SHA256 | 扩展原回执代次 |
| --- | --- | --- | --- |
| Debug | `dd742197c0d8448c965e551d9766db05` | `5E653D692717048B98D3FC929426D05B948181F2245C81D5C5BC31E0CD3CB902` | `eae7c15ccfcb4ef895b825490f3235b5` |
| Release | `1216d37d92b6438d86acaa92eb8727c0` | `D1A5AC0E5CF9F9A53003ACE10CF4338A1D5D7C39B86FB14A82AACA0D8DDC2095` | `352722760f76460fb81a28af026f59c8` |

AI使用原AI上下文，扩展使用原配对上下文，不要求不同输出根DLL相等。两AI索引由原File.Replace更新，原previous-receipt和独立备份均与旧字节一致；六包索引不变。扩展在 `out/verification/m8-5/managed-inputs/<代次>/receipt.json` 新建原回执，不改旧回执/索引，不手写或重标编译回执。

权威活动输入 `active-inputs.json` SHA `4982CE6DE60F7D4EB390F2DAC89F643812AC493C2C0BC4F2F72AD30D31936355`；最终审计 `final-audit.json` SHA `CEE70ACE5533429DDC77AFD9D5F256371BD8C402C9CE3EAAED8D93E7CD25E251`。**固定输入已是63ed，不再是b69；Shared仍Debug。** 旧冻结405树中382原位未变、23旧树在精确保留位置和备份中完整；5171独立文件中5161未变、8项已知索引变化、1项已知签名Git变化、1项旧AI测试DLL随目录搬移且两份旧副本与原哈希相等。当前产物另按新检查点核验，不称旧冻结整体未变。旧CheckPrepared/CheckHistorical默认检查b69路径，后续须使用新活动检查点及精确变动映射，不能直接调用。

当前原生/148生成目录/产品/CodeGen/运行支持、独立Python、双份旧文件及新原回执已核验；正式151文件、EXE `379AA113435A8E7F44CC02120BDE9DF95AA5129E1DD154005712694A1E9B1C3F`、journal `F5BDC19D5269B3253489FC0D0E36B73FC8B89E08E14FA2A898B0E6E0FCFEBEF1` 未变。没有功能测试、实际apphost、模型、worker、SDK链、PS5.1、部署或Git写入；177新case＋3加强case体未运行，executionReady/stageAccepted仍false。

接下来接通当前完整启动绑定和CodeGen离线环境、建立新完整冻结，再每配置156项F主体；Release前受检切换共享运行配置。主体终态报告后原24项Windows PowerShell 5.1/配置，不等主体全通过。原KernelReferenceCapture输出不盲目覆盖；人工、模型预算、长稳与E5-D代表性内容保持独立未验收。

以下为历史记录。

### 最新：CodeGen 离线输入、共享运行支持及只读切换计划

本轮继续使用同一 `63edb4c3d5934fd3986751844f8edafc`、5095项输入、source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`、manifest `CAA33938EADCA22D8A199038A6A4E6E2D1F196F0FFF51DEE589CE727C71DE0CA`。未改产品、测试或生产脚本源码；新增准备证据在 `out/verification/m8-7/e-support-inputs-first/`，不是新产品入口。

- **CodeGen：** 原五种项目形态/配置共10项显式离线Restore完成；仅使用17份已固定本地NuGet归档和私有缓存，没有联网还原或隐式构建。复核128项实际 `project.assets.json` 项目绑定、唯一源/配置/缓存路径，以及34份还原归档的SHA256和SHA512元数据。原两个CTest命令、属性和harness字节绑定于 `codegen/test-environment-bindings.json`，SHA `3E648A19B387DFE7DDE0AC3AD4F07F3C0931BABF6EFD38A61639A56F6F7FFC2D`。**原16条构建＋2种发布测试没有执行**，环境尚未接入统一测试启动器；不把依赖准备算测试通过。
- **共享支持：** Debug/Release分别新建37文件完整快照；仅新捕获副本的 `source/out/bin` 放入同源默认Debug候选145文件、`source/out/managed` 放入37文件，合计复制256文件。均新建、不覆盖旧目录；两个配置的候选43份渲染资产与正式资产字节相等。正式 `out/bin` 和规范固定共享目录未改，Release捕获内共享支持尚未切换。
- **文件就绪：** 58个不同直接托管harness的原deps/runtimeconfig声明逐项核对，缺失声明资产0、未解析RID目标0，所需框架主/次版本存在；4个原默认/AI候选清单及捕获上下文通过原校验。没有加载宿主、执行apphost或证明完整运行时闭包；旧编译回执尚未匹配，明确不将其标为已验证。

只读切换清单 `cutover-plan.json`，SHA `4F523177FE57ADA3B9DEF45255FB9812EA2FDE8BD800871820A97CA9D929049B`：

| 范围 | 数量 | 本轮结论 |
| --- | --- | --- |
| 可选AI/合同/扩展/组合测试目录 | 12 | 精确原目标与当前完整产物绑定 |
| 规范默认Editor/Player/工具测试目录 | 10 | 仅五类项目×双配置的明确白名单 |
| 固定共享运行目录 | 1 | 首次计划Debug；Release快照独立保留 |
| 上述新旧文件 | 1357＋1357 | 各自完整集合/字节已核对，未复制到固定目标 |
| 索引 | 8 | 六当前包索引保持；两旧编译索引只能由原生产入口更新 |
| 原回执生成入口绑定 | 4 | 双配置AI及扩展各一组，仅核验依赖/捕获/脚本身份，未执行 |

拟用 `out/verification/m8-7/e-fixed-input-cutover-first/` 保存独立备份、暂存、保留的原目录；该目录本轮仍不存在，清单不是备份完成或移动许可令牌。执行前必须重新检查精确路径/类型/身份/重解析点、源/旧集合、完整备份与当前进程使用情况，不能仅凭清单移动。遇锁定或身份/字节变化停止，不强删、不扩大目标、不重试覆盖。

**原回执顺序明确：** 受检固定输入切换之后，再执行原 `Prepare-AiVerification.ps1` / `Prepare-ExtensionVerification.ps1`。AI使用 `e-scene-candidate-third` 的同上下文离线准备，扩展使用 `pairs-third/player-<配置>` 的Editor→Player配对上下文；两者同捕获但不是同一个输出根。重编译若改变预期字节，停止并重新审查计划，不手写回执、不重标旧索引、不把跨输出根DLL相等当作前提。上述目录/索引切换不是跨文件原子事务，正式部署不在其范围内。

本轮首次 `CutoverPlan.ps1`（SHA `FCBDB29A4D50C3105869672C6A230BB33A467A7E66675B84AC7486436BB43DD7`）错误地用out专用部署路径校验器检查规范managed测试目录，返回 `Deployment path outside out.`；清单生成、备份、暂存、切换、测试均未发生。原脚本/失败说明保留。第二版只将这一处适配改为原 `Get-OfflinePackagePath`，精确目标白名单、完整文件集合和重解析检查不变；未修改生产校验器。

最终审计 `e-support-inputs-first/final.json`，SHA `9865F400DE0EF22BC5877343239514EA5E3DC88A765292DC55C6FA4543584099`。复核本轮离线输入/共享支持/切换清单、当前原生/148暂存树、既有产品与独立Python输入、正式151文件/journal、旧23固定目录及旧405树/5164其他独立文件。六索引已登记变化和已知签名Git差异仍单列，不能称整个旧冻结未变。正式EXE仍 `379AA113435A8E7F44CC02120BDE9DF95AA5129E1DD154005712694A1E9B1C3F`。

本轮会话均已结束，功能测试、模型、worker、PS5.1、实际候选、部署和Git写入均未执行；177新case＋3加强case仍待F。固定输入仍b69/共享Debug，`executionReady=false`、`stageAccepted=false`。下一步按已有授权备份核验并切换23目录，再原回执/新完整冻结/每配置156项F主体；主体终态报告之后执行原24项Windows PowerShell 5.1/配置。人工、真实模型预算、长稳、E5-D代表性内容与既有失败不由本轮准备关闭。

以下为历史记录。

### 最新：原生测试构建、原清单与生成目录暂存

本轮复用同一 `63edb4c3d5934fd3986751844f8edafc` 捕获、5095文件、source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`、manifest `CAA33938EADCA22D8A199038A6A4E6E2D1F196F0FFF51DEE589CE727C71DE0CA`，未改产品、测试或生产配方源码。证据位于 `out/verification/m8-7/e-native-runtime-second/`。

- 新目录原生 `tests ON`：Debug 102.08秒、Release 96.77秒，各322步，无编译或CMake警告/错误。原VS环境从首次configure即生效；构建前检查all目标不包含托管还原、整条Build或部署。动画插件与GLFW的原CMake运行时复制逐字节核对。时间仅为构建记录，不是性能验收。
- 原 `ctest -N` 和JSON各180项，无缺少可执行文件提示；原全部命令与属性仅允许明确的捕获、输出、Git和SDK路径重绑定后逐项相等，未提高超时、删用例、禁用入口或替换宿主。该提示检查不证明运行依赖完整。
- 原布局新建138个默认＋10个可选生成目录，全部采用CreateNew，合计3790文件，与已绑定的完整托管/配对图产物逐项相等；源产物未变。各141个直接dotnet DLL入口存在且登记哈希，不等于资源、共享runtime、CodeGen动态编译或独立apphost全闭包已就绪。
- 原独立Python输入2443文件及准备环境回执重新打开验证，4份当前worker/lock文件另行比较并持有只读句柄。**Python不属于引擎5095项捕获**，身份单列，不借用引擎source哈希；未运行解释器、pip或worker。环境回执仍 `B17D3FCC356D237B554A984C2ADD9E6558D5C68516F1045779F50B3581EF0108`。
- 原分组仍为每配置156项F主体＋24项后置Windows PowerShell 5.1。21直接脚本＋3间接宿主名单未变，原三个dispatch块完全一致；8个间接来源中6个未变，另2个的新增用例登记/SDK只读回执断言已复核并登记新哈希。只执行CTest显示/选择清单，没有启动测试。后置组必须在F主体终态及报告之后执行，不能算跳过通过。

本轮辅助脚本失败均保留：

1. `e-native-runtime-first` 预检错误地到引擎捕获中查Python，原生configure尚未开始即失败；原结果SHA `2F4D6023D016752C32502C3B339D92DC212010ADC6B81C0D6DF2B401F8798034`。第二轮改为原独立Python合同和外部worker句柄核验，未修改捕获、解释器或历史回执。
2. 首次 `Stage.ps1` 把AI汇总中的文件数量当作详细清单，复制前失败，创建目录/复制文件均0；原结果SHA `3958126FE0C93C0FF00F5EAAE2B8647E33544858D4D12727074713140B9A9F7B`。`StageSecond.ps1` 改为读取汇总所绑定哈希的原详细产物清单；保留完整集合/字节检查，不覆盖首轮记录。

最终审计 `e-native-runtime-second/final.json`，SHA `0E55CD1CDB85D60701C994B5E346DA52EBEB177B92A87AE2BAA09A1A5923D749`。当前原生及暂存产物、既有69项目/配对图/26候选/模块/SDK/六索引核验；正式151文件及journal、旧23固定输入、旧405树与5164其他独立文件未变。六索引已登记变化与已知签名Git差异仍单列，不能称整个旧冻结未变。正式EXE仍 `379AA113435A8E7F44CC02120BDE9DF95AA5129E1DD154005712694A1E9B1C3F`。

全部本轮会话终态，无功能测试/模型/SDK链/PS5.1/部署/提交推送。177新case＋3加强case仍待F；固定输入仍b69/共享Debug，`executionReady=false`、`stageAccepted=false`。下一步补CodeGen离线绑定、共享运行支持与原验证回执，然后受检备份切换固定输入、建立新完整冻结，再统一F。当前捕获参考图尚未生成，不可盲目重跑会覆盖旧输出的固定KernelReferenceCapture。人工、模型预算、长稳与E5-D代表性内容仍独立未验收。

以下为历史记录。

### 最新：同源独立模块与 SDK 声明准备完成

继续使用 `63edb4c3d5934fd3986751844f8edafc` 的5095项捕获，source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`；本轮不改产品、测试或生产脚本源码。原本地离线依赖准备与捕获副本 `--no-restore --no-incremental` 编译不变。

- 独立gRPC客户端：原两项依赖准备/配置，完整测试工程依赖图编译Debug 8.77秒、Release 9.15秒，均0警告/错误。原包生产者生成各22文件；代次分别 `86b9cae399bc4081884fcec894bbe931`、`9b36467452a443d2a804bc434917607a`，位于 `out/package/modules/<配置>/<代次>/client`。核验运行DLL、NuGet归档与实际条目字节，不代表worker/Python或RPC功能已运行。
- 两模块索引生产前精确备份，原 `File.Replace` 及其备份保留并核验。加上上一批四个产品索引，六索引现均匹配同源产物；不是六文件原子事务。固定23测试目录仍b69/共享Debug，原编译回执尚未切换。
- SDK：原单图离线依赖准备、完整依赖图编译和只读输入观察完成。新Debug准备87.24秒（编译83.48秒）、Release准备86.76秒（编译83.19秒），均0警告/错误；各原16字段声明、85文件harness/7文件MCP及三个产物树和七个原生工具身份均核验。没有运行SDK链、原生工具构建或PS5.1；单份可执行文件观察不等于整个工具链/运行时闭包或执行证明。

首轮SDK Debug编译91.97秒、0/0，随后原观察器报 `sdk_input_preparation_failed:tools:IOException:workflow_file_identity`，未生成成功声明。只读诊断确认 `C:\Program Files\Git\cmd\git.exe` 有两条硬链接，触发原 `Links != 1` 拒绝；同安装的 `C:\Program Files\Git\bin\git.exe` 只有一条链接，字节SHA均为 `FEC691D80FCCC35FCC309FBC9F720536C1D795B8A562EC169F28C9923DA9600F`、签名有效、版本2.49.0.windows.1及exec-path相同。新一轮显式选择后者，不改任何链接、ACL/MIC、工具文件或验证器，不使用更新后的应用附带Git。首轮目录 `out/verification/m8-6/sdk-inputs/b39ca85d121f4904963f56acb8f5de46`、失败回执/日志及三个编译产物树全部保留且最终复核未变。

新SDK声明目录为 `out/verification/m8-6/sdk-inputs/d36523fbcdc7484ebdce5e6055b289ed`（Debug）、`6f5280f620f841f681076187cdc5fcd3`（Release）；只执行原准备分支，**功能测试和SDK链均未执行**。新依赖/声明/产品回执不覆盖旧b69声明，原失败不改判通过。

最终审计：`out/verification/m8-7/e-module-sdk-first/final.json`，SHA `2AF1373BE3FBBE16EC157CCC5E58E6A78DF1D58CA3C51FAB0B8935D93EE63D75`。核对当前26候选、上一批全69产物与配对图、新旧模块/SDK、精确备份、捕获与依赖。正式151文件/journal、23固定目录不变；旧405目录和5164其他独立文件不变，六索引变化及已知签名Git变化独立记录，不能称整份旧冻结未变。正式EXE仍 `379AA113435A8E7F44CC02120BDE9DF95AA5129E1DD154005712694A1E9B1C3F`。全部本轮会话终态；未部署、提交推送、调用模型或读取密钥。

下一步是同源native tests ON构建/原180项清单与运行时、CodeGen、Python准备，再完整备份核验切换固定输入、建立新冻结后统一F。177新case＋3加强case仍未运行，`executionReady=false`、`stageAccepted=false`；F主体终态及报告后才执行原24项/配置Windows PowerShell 5.1。人工、真实模型、长稳和E5-D代表性负载保持独立未验收。

以下为历史记录。

### 最新：同源独立候选与 F 输入准备第一批

本轮未修改产品/测试源码，复用原捕获 `63edb4c3d5934fd3986751844f8edafc`，5095文件，source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`，manifest `CAA33938EADCA22D8A199038A6A4E6E2D1F196F0FFF51DEE589CE727C71DE0CA`。仅在唯一工作区的新证据/构建目录准备，不改正式安装、旧源码归档、用户配置或密钥。

| 本轮准备 | Debug | Release |
| --- | ---: | ---: |
| 枚举全69托管项目：独立本地离线还原＋无还原完整编译 | 158.51秒，0警告/错误 | 176.91秒，0警告/错误 |
| 原十项包依赖准备＋原候选生产入口 | 13产品，407.06秒 | 13产品，441.72秒 |
| 新捕获目录原生候选构建（tests OFF） | 265步骤，无编译诊断 | 265步骤，无编译诊断 |
| 扩展Editor→Player同上下文编译 | 83.19 / 9.88秒，均0/0 | 82.97 / 9.52秒，均0/0 |
| 组合Editor→Player同上下文编译 | 82.91 / 9.62秒，均0/0 | 83.59 / 9.60秒，均0/0 |

时间仅构建记录，不是性能指标；部分准备并行执行。配对图遵循原六项离线准备，Editor完整依赖先编译，Player只复用同一捕获/配置/变体/输出上下文的依赖。两份共享扩展DLL在每对实际Editor/Player中逐字节相等，Player无AI/Editor测试/gRPC依赖。结合前片同捕获AI与合同图，当前12项可选图均有编译证据；不是单一输出根，也不承诺不同输出目录的DLL可复现相同哈希。

新产品代次：Debug `b425ded5f6534aa289249985a0fa5b7c`、Release `4712c327f754449895e08acdb6deeab1`，均在 `out/package/m2-7/<配置>/<代次>/`，各13种原矩阵产品、合计26产品/2778文件。AI候选为各目录的 `editor-ai/NcmaEngine.exe`。完整清单、文件哈希、来源和依赖开关已核验，**候选实际EXE未运行、未部署、未获人工验收**；EXE哈希本身不是整个托管产品身份，必须连同manifest和全文件集使用。

生产前独立备份六个固定包索引，原生产者仅更新双配置的 `m2-7/packages.json` 和 `m8-4/packages.json` 四项，并保留原备份；两个模块包索引仍旧。原默认索引copy-before/write及AI索引File.Replace均未改，不声称跨文件原子提交。固定23目录/1357文件仍属b69/共享Debug，原编译回执也未切换；**不可拿新包配旧测试输入开始F**。

失败原样保留于 `out/verification/m8-7/e-candidate-packages-first/`：

- 首次内联cmd引号错误，VS/构建均未启动；固定路径批处理按原方式初始化VS后成功，无策略变更。
- `FullManaged.ps1` 在 `dotnet --info` 的Workload Installer枚举处TypeInitialization/NullReference失败，尚未还原/编译。独立 `managed-second` 使用版本/SDK/运行时清单命令后执行不变的69项目门禁；原workload信息查询仍记失败，未修复/安装SDK。
- 初次Player编译0/0，随后错误地把不同私有输出目录与旧Editor进行字节等同比较而失败；PE中实际观察到不同绝对PDB路径/调试标识，不声称已穷举所有差异。包内同上下文组件一致。恢复原Editor→Player配对范围后仍严格要求字节相等，没有改源码、PathMap/确定性设置或放松原产品约束。
- 第二轮配对包装参数被PowerShell解包成字符串，MSB1001在编译前拒绝；`pairs-third` 改为显式字符串数组，独立新目录8次编译通过。原两轮输出/回执/日志保留。
- 原Audit语法检查失败，未执行/无final；`AuditSecond.ps1` 修正括号后完成。另一次自动审批服务Bad Request在执行前失败，确认目录不存在后经同一审批机制原样重试，未绕过审批。

最终审计 `out/verification/m8-7/e-candidate-packages-first/final.json`，SHA `36119592FFED3CCFD3D06004A5FAEB64741C5290C5921A334ACB660520503C4B`：当前26候选、旧26候选、全69产物、配对图、前片8图、捕获/依赖/备份、正式151文件及journal均核验。旧405目录与5166其他独立文件不变；四索引变化与已知签名Git工具变化分别记录，不能称整个旧冻结未变。正式EXE仍 `379AA113435A8E7F44CC02120BDE9DF95AA5129E1DD154005712694A1E9B1C3F`；journal仍 `F5BDC19D5269B3253489FC0D0E36B73FC8B89E08E14FA2A898B0E6E0FCFEBEF1`。

本轮未运行功能测试、实际Editor/Player、模型、测量、PS5.1，未提交推送；177新case＋3加强case仍待F，executionReady/stageAccepted均false。下一步依次补齐同源独立模块/SDK、native测试配置与原180项清单、运行时/CodeGen/Python输入，再经完整备份核验切换固定输入并建立新冻结。F主体终态及报告后执行原24项PS5.1/配置；实际模型/人工/长稳预算、E5-D大世界内容和历史缺陷保持独立未验收。

以下为历史记录。

### 最新 E2-E 第八片：显式候选、内存场景与联合关闭记录

Ai-only产品新增 `--measure-ai-scene` 四参数入口，原apphost/候选/输入核对后，经原WindowsConfirmation默认“否”逐项展示场景/接收方/预算/输出，再复核同一租约。可见原CPU GUI、非preview，在原SceneDocument内装载副本并接入原领域提案；不载入项目/游戏脚本/资产/扩展，不读写用户布局/偏好。会话composition持续限制无脚本、仅Transform；模式专属UI/分发/快捷键限制阻止文件保存/打开、Play、导入、MCP/jobs，普通模式不变。AI从未配置状态开始，原逐次外发/应用人审仍必须完成，不自动调用服务。详细边界及CLI见[E计划第20节](M8_7_E_MEASUREMENT_PLAN.md)。

原驱动结束与有序关闭不改，失败不能跳过清理或隐式重试；失败持有同时保留宿主和输入。原宿主封存工作区时记录初终态场景SHA，新增56MiB闭合证据保留原联合字节、输入/入口/预算/关闭状态及类型名错误。严格原消费者/规范解码/独立预期，原CreateNew输出，无原场景保存、覆盖或自动重试。退出0只说明诊断循环/关闭/写入正常，不表示AI请求覆盖、模型结果、采样完整、长稳或目标机性能通过。

最终捕获 `63edb4c3d5934fd3986751844f8edafc`，5095文件，source `EB1F43A1BFC11609855FB69A785C1649569A6C9DC8BB0B09A2953B6294ED79FB`，manifest `CAA33938EADCA22D8A199038A6A4E6E2D1F196F0FFF51DEE589CE727C71DE0CA`；相对e104共13文件（7新6改）、6原备份。原六图离线依赖准备、捕获副本no-restore/no-incremental；本轮扩展为以下8次编译，均0警告/错误：

| 原图 | Debug秒 | Release秒 |
| --- | ---: | ---: |
| AIContracts | 65.67 | 65.77 |
| AI Services.Tests（含实际Editor） | 79.70 | 79.82 |
| Extensions Services.Tests（含实际Editor） | 82.32 | 83.35 |
| AI+Extensions Services.Tests（含实际Editor） | 82.93 | 83.34 |

不是全解决方案、default-only独立图、native/worker/完整包或实际运行验收。只读检查Debug实际Editor deps：AI版含AI而无扩展、扩展版无AI、组合版同时含二者；不拿测试harness的依赖集合当产品集合。

首轮 `91739e62` / `CF9770E9` Debug合同在新case第42行CS8602失败（0警告/1错误）；第二轮 `379c6b5a` / `0FDBC493` 合同通过、AI服务harness在新宿主case第47行CS0119失败（0警告/1错误，实际Editor已编过）。只修测试的显式非空副本及枚举全名，三个捕获的产品源码相同、原断言不改。两份失败捕获/日志/binlog/结果和第二轮成功合同产物均保留，不改判通过。准备脚本和宿主case补丁各遇一次执行前权限审查超时，分别按工具许可原样重试成功，无安全策略修改，见 `e-scene-candidate-third/PREPARATION_NOTES.md`。

最终 `out/verification/m8-7/e-scene-candidate-third/final.json` SHA `45B06A2886BFE31341B3A7D26C1923BC85815766E1FD9D1783A9902509A8398F` 核验当前8产物/回执/源码/6备份、原Program/Presenter/观测/旧case逐字重建、失败捕获及精确两处修复、用例登记、旧180清单原超时；前22片44主产物目录＋16 Editor目录、正式151文件/journal、旧405目录和5170其他独立文件未变，已知签名Git变化单列。

新增5合同＋2入口/UI＋3 AI宿主＋1互斥组合拒绝，共11个独立新case体，AI主路径10组；累计177新case＋3加强既有case，**全部留F未执行**。构建/审计已终态，无输入准备API/候选/宿主/模型/采样/导出/worker/PS5.1运行，无部署/提交推送/固定输入切换。下一步匹配独立候选及完整F输入就绪检查；实测仍需独立用户工作负载/模型预算批准。E5-D内容延期保持，F主体终态及报告后原24项PS5.1/配置，不能由本轮编译宣布E/M8.7通过。

以下为历史记录。

### 最新 E2-E 第七片：候选请求与受检单场景输入

已实现规范16KiB请求、原计划/实际租约目录绑定、受检单文件场景副本及显式模型限制。原CPU请求读取块复用，原输入/包验证不改；场景通过原CopyObserved保留句柄复制，不重开路径或累积pin。仅Ai变体、controlled-fixture、唯一scene.ncmascene、最多4MiB/4096对象、Transformv1且无脚本；不隐式注册提供商或加载其他组件/资产/项目。请求无密钥/凭据引用/审批位，准备对象无租约所有权或执行权限。原因是普通项目保存/导入与不可变输入锁冲突，下一片接入原内存文档副本，不放松原文件保护。详见[E计划第19节](M8_7_E_MEASUREMENT_PLAN.md)。

捕获 `e104a1fdf37140eba2eb615a6ac8800f`，5088文件，source `7F046323B6DD0BBAE1F874C91932B4685F4007B99297C77C0B9DAA83DB324047`，manifest `90793B070B0AECE1E142E63D3588B674B0482E6CAE4935735750D8BF57CCCEE1`。相对59a6共5文件（2新3改），3份原文件独立备份。原六图离线准备、捕获副本no-restore/no-incremental：合同Debug66.46秒/Release65.95秒，含实际Editor的AI服务图Debug79.79秒/Release79.98秒，四次均0警告/错误；不是全解决方案/其他变体/native/worker/包或独立宿主验收。

最终 `out/verification/m8-7/e-scene-inputs-first/final.json` SHA `2B94EAFDA1359F323CBF65DBCDE6598F19CB504BE3671FD1EFF4B625244D7B82`：当前捕获/四产物/回执/3备份、原CPU读取/租约方法/旧case体逐字重建、10用例登记及旧180清单原超时核对；前21片42目录＋14个Editor目录、正式151文件/journal、旧405目录及5170其他独立文件未变，已知签名Git变化单列。静态审计不等于功能测试，旧失败不改判。

10组新用例全部待F，累计166新case＋3加强既有case。全部构建/审计进程已终态；没有输入准备API、候选、宿主、模型、采样、导出、worker或PS5.1执行，没有部署/Git/固定输入切换。**AI测量CLI、本地确认、实际内存装载及联合关闭输出仍待下一片**，默认启动不变。当前只提供可组合的请求与输入服务，不能据此开始人工验收。全套同源输入后F，主体终态及报告后原24项PS5.1/配置；E5-D内容继续延后。

以下为历史记录。

### 最新 E2-E 第六片：实际宿主生命周期与受限观测

实际CandidatePresentation新增启动前单次内部配置接口，校验owner/编译配置/AI变体/Stopwatch频率并拒绝preview；默认关闭，未新增CLI/Presenter/MCP入口。原Start在实际工作区创建后挂接；原Dispose仅在AI TryClose成功后、清空引用前封存，失败关闭仍保留原资源及错误，不自动重试。可信调用者可帧外显式封存未排空前缀，报告副本在工作区释放后仍可读取；状态明确区分外层持有、证据失败和预算，读取无清理/IO副作用。

限制由原受检profile的目标与输出token/超时上限、1..32尝试组成；策略指纹不含配置/凭据UUID，更不读取密钥。Send及连接诊断共享保守计数，匹配的失败/人审拒绝尝试不退款、重配不续额，原人审仍执行；目标不符或额度耗尽拒绝。SealMeasuredObservation停止后续工作区发送，不取消或排空当前请求，不改原纯被动Seal合同。限制不是费用/全局网络配额或可信插件沙箱；诊断消耗预算但不进入authoring证据。完整边界见[E计划第18节](M8_7_E_MEASUREMENT_PLAN.md)。实际候选命令、本地运行确认、输入/输出隔离和联合关闭记录绑定仍待下一片。

捕获 `59a6ebbfa31a4ed39c3312bb37482654`，5086文件，source `AA1875297433260CFF35F66325846C855EEE2389B56EFBD1A9514661AC9AEFF0`，manifest `498E00FE7469BFD7B38E7131469C384EA9CD35B01B1E3544E585F1DBDCD966A6`。相对ef6714共8文件（4新4改），4份原文件独立备份。原六图离线准备＋捕获副本no-restore/no-incremental编译：合同图Debug66.13秒/Release66.31秒，含实际Editor的AI服务图Debug80.17秒/Release80.62秒，均0警告/错误；不是全解决方案、默认/组合变体、原生/worker/包或实际宿主验收。

最终 `out/verification/m8-7/e-host-observation-first/final.json` SHA `81E018236D59800B443CC6724BF3CCB492F51CA2B56C77E8A37B93F6195F7D9E`：当前捕获/四产物/回执/4原备份、去除挂接与限额行后原Program/工作区逐字重建、原case体仅登记/partial标记、6合同＋4宿主case及旧180清单原60/180/HostLifetime60秒入口核对。前20片40目录＋12个Editor目录、正式151文件/journal、旧405目录及5170其他独立文件未变；已知签名Git差异单列。首次Audit.ps1因第45行误用PowerShell只读Host变量退出1，未生成final；原脚本和失败记录保留，Audit-retry仅换专用局部变量，核验范围完全相同，重跑通过不抹去首次失败。

新增6合同＋4实际宿主用例待F，累计156新case＋3加强既有case；宿主夹具包含CPU GUI/DX11原循环8帧和未排空关闭，但本轮未执行，不能当独立apphost或人工验收。所有会话终态，无功能测试、原生宿主、模型、测量、导出、候选启动、输入准备、worker或PS5.1执行；无部署/提交/推送。固定b69/共享Debug未切换，无新全阶段冻结。**下一步独立候选入口、本地确认、实际负载/收件人/输入绑定与输出隔离**；E5-D手动内容确认继续延后，全套同源输入/F后再原24项PS5.1/配置，人工/apphost/M8.6/长稳与预算门禁不混结论。以下为历史记录。

### 最新 E2-E 第五片：进程＋多工作流联合证据

新增 `AiWorkspaceProcessEvidence` v1离线有界容器，保留原工作区/进程规范字节与外部独立SHA、完整身份、原输入计划和回执。复用原两个严格消费者，抽取原WorkflowProcessAssociation标签规则共用；包括空工作区，也检查run/source/workload/configuration/AI变体/Editor宿主。采样时长/间隔/容量和完成帧数须匹配计划，声明负载必须非空且非CPUidle；这只是数据合同，不能证明该负载实际执行、租约仍有效或模型调用已批准。

外层最多40MiB，预检深度8/512token/无数组与分字段base64限额，规范字节核对；工作区12MiB、进程16MiB及内部预算不扩大。Inspect仅一次解析进程，按原配置UUID/intent/序号保留工作流摘要、丢弃/失败/未排空和进程缺采；不跨配置平均，不跨报告时间戳相减。共同时间、来源、性能、负载执行和授权标志保持false。原CreateNew/Flush/同句柄回读只由可信调用者显式导出，尚未有实际候选宿主、输出隔离/审批接入；原CPU空闲入口不修改。完整合同见[E计划第17节](M8_7_E_MEASUREMENT_PLAN.md)。

捕获 `ef6714a547d040018bdf30c760b017ea`，5082文件，source `CA4A8D220AB03996A7404F84B97E9F630210E8034234A8E7C3AF32F005FEE75D`，manifest `460748229935A5870BD4EC5B99C4BD09E3E9C0D3CB3DFC2677E1A64ADE0068CA`。相对8696共4文件（2新2改），2份原文件独立备份。原六图离线依赖准备＋捕获副本no-restore/no-incremental编译：合同图Debug66.33秒/Release66.20秒，包含实际Editor的AI服务图Debug79.68秒/Release80.37秒，四次均0警告/错误；不是全解决方案/全部变体/原生/worker/包或运行验收。

最终 `out/verification/m8-7/e-joint-evidence-first/final.json` SHA `D4009D6BD101AB7938720DFB1C5EE9C0C14B53791B782418DA3CA5E03DC8C4EB`：当前源码/四产物/回执、2原备份、原标签规则块逐字复用、原case体仅新增登记、10组case及旧180清单60/180秒入口核对。前19片38目录＋10个Editor目录、正式151文件/journal、旧405目录及5170其他独立文件未变；已知签名Git工具差异单列，不冒称全部旧冻结一致。固定b69/共享Debug未切换，无新全阶段冻结。

10新组原AIContracts全部待F，累计146新case＋3加强既有case；所有会话终态，无功能测试、真实模型、测量、导出、候选启动、输入准备、worker或PS5.1执行，无部署/提交/推送。**下一步可信候选宿主接线、独立负载/模型预算及输出隔离**；联合字节记录不代替实际运行证明。E5-D人工内容确认继续延后，完整匹配输入后F，主体终态报告后原24项PS5.1/配置；apphost/M8.6/人工/长稳及预算门禁仍独立。以下为历史记录。

### 最新 E2-E 第四片：原AI工作区生命周期观测与多工作流证据

原 `AiAuthoringWorkspace` 可由可信宿主单次显式启用被动观测：创建工作流后挂接原观测API；替换/重配/关闭时仅在原TryUnregister成功后封存。主动封存可保留活跃或未排空前缀，不取消/发送/Pump/重试原业务，关闭责任仍属于原owner。默认关闭，Program/Presenter/MCP尚未启用；连接诊断及绕过包装器的领域提交不在范围内，原发送、资源批准、最终应用的人审均保留。

最多前32工作流、1MiB/条、8MiB总嵌套证据，完整预留下一条预算；丢弃和采集失败显式计数。配置UUID分别保留，不回显模型/endpoint/key，不把不同配置混算延迟；丢失条目仍可能隐藏更多变更。新v1多工作流规范JSON最多12MiB，预检结构/字节预算、原单工作流严格重放、计数/序号/窗口/跨条请求与会话去重；输出是脱离数据而不是执行证明或授权。原CreateNew/Flush/同句柄回读导出仅由可信调用者显式触发，宿主接入仍须输入/输出隔离。退休时编码与分配有观测开销，不承诺0B或无扰动。详见[E计划第16节](M8_7_E_MEASUREMENT_PLAN.md)。进程＋多工作流联合容器及产品启用仍待下一片，不能复用CPU空闲记录冒充游戏/AI验收。

捕获 `8696a6d2e97f4508b0a84855d621c89d`，5080文件，source `FAD0BC30E96F3326C2E1256FB5E8681E0ABA1210FC774B223421D7D8466D3AC0`，manifest `96B7C43B0BBB7D37D9DFBED01CE2EBA77C651D694875F79E55DB2CBEFA99D51D`。相对5d14共5文件（3新2改），2份编辑前原文件独立备份；原六图离线依赖准备，捕获副本no-restore/no-incremental编译：合同图Debug66.21秒/Release67.29秒，包含实际Editor的AI服务图Debug80.36秒/Release80.47秒，四次均0警告/错误。不是全解决方案/全部产品变体/原生/worker/包或实际运行验收。

最终 `out/verification/m8-7/e-workspace-observation-first/final.json` SHA `91E59B30F9CBF79779718D7039762988517E69AC6CB18161844D6A3A978EF669`：当前捕获/四产物/回执、2份备份、去除partial及三处状态/挂接行后原owner逐字一致、原case体仅新增登记、12组case数及旧180清单原60/180秒入口核对。前18片36目录＋8个Editor目录、正式151文件/journal、旧405目录及5170其他独立文件未变；已登记签名Git差异单列，不能称全部旧冻结字节一致。审计助手首次内存CRLF查找失败，未创建或执行审计；保留失败记录后统一LF匹配，源码/测试断言不改。固定b69/共享Debug未切换，无新全阶段冻结。

新12组原AIContracts全部待F，累计136新case＋3加强既有case；本片只完成编译和静态核对。所有会话终态，无功能测试、工作区采集、导出、真实模型、候选启动、输入准备、worker或PS5.1执行，无部署/提交/推送。**下一步进程＋多工作流联合证据与独立负载接入**；E5-D内容确认仍延后，模型调用/长稳预算与人工验收没有被本轮批准。之后匹配全套输入/F，主体终态汇总后原24项PS5.1/配置；既有apphost/M8.6/人工/性能债务保持独立。以下为历史记录。

### 最新 E2-E 第三片：独立候选 CPU 空闲诊断入口

原Main新增独立显式 `--measure-cpu-idle` 四参数分支及保留资源守卫，普通默认入口不启用采样。规范请求最多16KiB，外部SHA/原输入固定、包校验、编译配置/变体一致；只接受editor-idle空负载。当前EXE、EntryAssembly与AppContext目录须匹配租约中的候选路径，拒绝dotnet或测试宿主替代；仅路径和保留磁盘字节核对，不声明加载内存、全部模块/系统运行时或源码构建证明。

原WindowsConfirmation默认否，显示运行/路径/预算后才允许继续，等待后复核输入。沿现有CPU preview启动可关闭的可见诊断窗口、独立临时日志、固定30fps上限，不创建项目/authoring presenter/AI工作区/密钥输入/扩展启动组/偏好布局；原CandidatePresentation实现未改。原Start/Run已失败关闭不在finally自动重试，保留资源阻止同进程再次Main。CPU证据封装最多24MiB，沿原严格进程消费者核对数值、计划、PID与完成帧，缺失/失败明确保留；输出无请求路径或秘密，并复用原CreateNew/Flush/回读校验，无覆盖/删除/自动重试。详见[E计划第15节](M8_7_E_MEASUREMENT_PLAN.md)。本片不是AI工作流联合输出或真实游玩负载执行器。

捕获 `5d14cd54d0d14acb870c5799724bf03a`，5077文件，source `38EE5C212941EF0B257C364A0132D4DF0914F2D0E1A270E2F572D2AB8D5475A4`，manifest `35AE17577ADF4BAB023682F138C7D27B4B31D58472C848D060016EA62EA687A9`。相对fc8016共10文件（5新5改）；3份编辑前备份＋2份从已核验旧捕获复制的额外原文件，均独立保留。原六图离线准备后，合同图Debug66.13秒/Release66.60秒、含实际Editor的AI服务图Debug80.29秒/Release80.53秒均0警告/错误；不是全解决方案/全部产品变体/原生/worker/包或实际运行验收。

最终 `out/verification/m8-7/e-candidate-idle-first/final.json` SHA `6215E7244E86DC5B4EEB816E87DEECACB19F5FE6D608AAAE4F21749CADD17F3A`：当前源码/四产物/回执、5份原备份、去除独立分支/守卫/partial标记后原Main逐字一致、原测试体仅两处新增登记、12组新用例及旧180清单的原60/180秒入口核对。前17片34目录＋6个Editor目录、正式151文件/journal、旧405目录和5170其他独立文件未变；已知签名Git差异单列。固定b69/共享Debug未切换，无新整阶段冻结。

新增10组AIContracts＋2组EditorService待F，累计124新case＋3加强既有case；真实Main新用例只覆盖早期参数拒绝，合成证据/测试宿主拒绝不是独立apphost正向验收。所有会话结束，未执行候选、输入准备、确认窗口、功能测试、采样、导出、模型、worker或PS5.1；未部署/提交/推送。**下一步经独立确认的真实负载与原AI工作流观测/联合输出**，CPU预览不替代完整编辑器、大世界或AI性能负载。随后匹配全套输入/F、主体终态汇总后原PS5.1 24项/配置；E5-D手动内容确认仍延后，人工/apphost/M8.6/长稳和预算门禁保持独立。以下为历史记录。

### 最新 E2-E 第二片：受控原循环驱动和失败关闭保留

`ApplicationRunWindow` 为原循环增加默认null的显式时长/停止控制，检查在帧间，不改pipeline身份、每帧时钟基线或默认入口。`MeasurementRunDriver.RunAndClose` 接收已启动的可信宿主和已准备租约，先检查原宿主owner/回调重入与输入计划/身份，再承担关闭责任；预检拒绝不接管。原Run退出后封存进程证据、复核输入、调用原Dispose，只有应用成功释放后才释放租约。业务原异常保留，附加失败按序聚合；关闭失败保留应用与输入，只有显式RetryClose重试，诊断读取无副作用。原故障帧不算完成帧，Closed不是业务/性能成功。

不是看门狗、独立候选启动器、真实负载执行器或自动审批；帧/pacer/IO/关闭可能超时，窗口与采样起点也不是精确同步。正式Program/Editor恢复入口不启用，未调用模型、装载负载或写证据文件。固定产品文件不证明当前进程已加载它们，报告仍明确ExecutedProductVerified/WorkloadApproved/PerformanceAccepted=false。完整边界见[E计划第14节](M8_7_E_MEASUREMENT_PLAN.md)。

首捕获 `18ebe0c496cc4846b02ccbd3f043470f` 四图编译0警告/错误；静态复核发现宿主回调中另一驱动可能在Run拒绝重入之前接管关闭责任，改为沿原CanRecoverPresentation getter执行Verify。修正两文件并加强新用例，原捕获/产物/日志、两份pre-fix备份和STATIC_REVIEW.md完整保留，不把静态发现写成已运行测试失败。

最终捕获 `fc80164e0e644b2bb531d0cb695fda0b`，5072文件，source `4E4D19E8B9C8B7C21F7FAC23AAB3C4B5E90EFF3C4507B2FE987F542CEA3BC0B4`，manifest `B68DFD3A9EE61EAFE7BF0EBFE98A15270069B56C643158C4B8CED534A4F0B997`。相对16bc共6文件（3新增3修改），相对首版仅2文件。原六图离线准备后，合同图Debug66.27秒/Release66.30秒、含实际Editor的AI服务测试图Debug80.42秒/Release80.93秒，全部0警告/错误；不是全解决方案、全部变体/原生/worker/包或运行时验收。

`out/verification/m8-7/e-measurement-driver-second/final.json` SHA `C0BFD0621E82D02C5E66BB6EDDDEB1A6EE7560C4D0F1F9DF8D1BDA3DF92A1CB3` 核对四个新产物目录/回执、两版捕获/精确修正差异、原循环去除可选窗口后逐字一致、原用例体仅夹具可见性/登记变更、10组新登记、旧180清单/原60秒。前16片32目录＋4个Editor目录、正式151文件/journal及旧405目录/5170其他独立文件未变；已知签名Git差异仍单列，非整个旧冻结无差异。固定b69/共享Debug未切换，无新整阶段冻结。

全部会话结束；新增10组待F，累计112新case＋3加强既有case。测试、输入准备、驱动运行、采样、模型、worker及PS5.1均未执行，未部署/提交/推送。**下一步独立候选测量入口、实际装载/负载/审批绑定及完整受检证据输出**，再匹配全套输入/F、主体终态汇总后原PS5.1 24项/配置。人工/apphost/M8.6/E5-D/长稳和预算审批保持独立待验，E/M8.7不改判通过。以下为历史记录。

### 最新 E2-E 首片：可信本地只读测量输入准备

新增 `MeasurementInputsPlan` / `MeasurementInputLease`：绑定独立提供的capture/product/workload清单SHA、原身份和有界采样计划，读取产品与负载清单、固定声明载荷并核对实际文件集合；强制调用原 `DeploymentManifest.Validate`。原 `WorkflowPhysicalPins` 仅增加同句柄复核方法，路径/链接/共享模式/数量及释放规则不变。owner限定、单次Prepare、失败保持Faulted，显式Dispose；没有启动/审批/重试/删除能力。

产品最多1024文件、负载512文件、每载荷64MiB、载荷合计512MiB、单manifest4MiB，仍受原2048文件/4096目录句柄总预算约束。负载schema1严格字段与场景分类，仅editor-idle允许空列表。计划限定1小时、100ms至60秒间隔、8192样本，容量须覆盖计划，不能预设截尾。捕获仅验证manifest，不重验全部捕获源码；目录集合仅在检查点有效，不能阻止之后新增文件；载荷一致也不证明实际加载/执行或模型/负载审批。详见[E计划第13节](M8_7_E_MEASUREMENT_PLAN.md)。本轮没有实际调用准备入口。

捕获 `16bc41d58b58417e8c443dcd43f3af31`，5069文件，source `9C941F9BB62CC7EA447D3C20987136BC409FDD5F6867E0F239EE705AF66A1A95`，manifest `EF1EB8B6BF1EE76814CB9788AC87E42C597D3B591F96EDD25342FD8BE3E4BCE6`。相对5056共5文件：3新增、2修改，2原文件备份。原六图离线依赖准备后，仅verify-contracts AI.Tests依赖图 Debug66.35秒/Release66.51秒均0警告/错误；不是全解决方案、实际Editor宿主图、原生/worker、包或运行时验收。

最终 `out/verification/m8-7/e-measurement-inputs-first/final.json` SHA `5F7C6D82007EE4288C3EFC4D4EF09CC0DE45CC3E84947AA5402FA95333280256`：捕获/回执/产物、原pin规则（剔除新增方法后逐字一致）、原用例体与10组登记、原180清单/60秒、前14片28目录＋2个Editor目录、正式151文件/journal核对通过。旧405目录和5170其他独立文件未变，已知签名Git差异单列。固定b69/共享Debug未切换，无新整阶段冻结。

10组新增用例覆盖计划/身份、同句柄持有、载荷变更、额外文件/目录、清单与原包校验、畸形/预算、owner/状态、空负载及私有夹具硬链接；仅登记、未执行。累计102新case＋3加强既有case待F。测试、输入准备、采样、模型、worker和PS5.1执行均0，未部署/提交/推送。**下一步在显式保留的输入租约和原宿主循环上完成受控测量驱动**，再匹配全套输入/F、主体终态汇总后原PS5.1 24项/配置。负载/模型预算、实际apphost/人工/M8.6/E5-D/长稳仍独立待验，不称E或M8.7通过。以下为历史记录。

### 最新 E2-D：领域联合字节消费者及进程证据标签关联

AiWorkflowObservationEvidence输出与读取共用原领域/模块/传输数值验证器。运行时报告独有的RequestId/ElapsedMilliseconds验证后省略；Decode不捏造丢失的Code/异常类型/耗时，不构造可执行报告或回执。公开Document仍是脱离副本，再编码须重验。schema1输出形状保持，新增显式旧数值投影的字节相等用例；**该兼容性用例尚未运行**。

Decode对输入有界快照先做深度/字段/标量及各级数组预算检查，再反序列化、原模块重放、摘要重算与规范字节比较；重复/未知字段、派生值或摘要篡改拒绝，pending/丢失不改判完整。DecodeExpected绑定完整ObservationIdentity和intent。WorkflowProcessAssociation核对两份独立预期SHA与身份，再核对run/source/workload/config/variant/Editorhost；不读取磁盘、不相减跨报告时间戳，CommonClockVerified/ProvenanceVerified/PerformanceAccepted均false。完整预算和覆盖边界见[E计划第12节](M8_7_E_MEASUREMENT_PLAN.md)。没有路径读取、运行驱动、Program启用或新增依赖。

捕获 `50562164808d440983683cbabe2aa46d`，5066文件，source `2629158306AF764915257E22CBDC37AEBDD447DDF4AD9F4FB3C32EC5961066B4`，manifest `3076CD80C6D06A30F374BD50676C670A761B94542B6D05AC97A1DD58D6942D97`。相对4f72共5文件：3新增、2修改，2个原文件独立备份。原六图离线依赖准备后，仅verify-contracts AI.Tests依赖图 Debug65.87秒/Release65.97秒均0警告/错误；不是新实际Editor、全解决方案、原生/worker、包或功能验收。

最终 `out/verification/m8-7/e-workflow-consumer-first/final.json` SHA `F2C6946AD67961F0985F5D539285208F8906CB4EF02A0A434EBE778F5D058F00`：捕获/回执/产物、原用例体及10组登记、原180清单/60秒、前13片26目录＋上片2个Editor目录、正式151文件/journal核对通过。旧405目录与5170其他独立文件未变，已知签名Git差异单列。初次审计辅助生成命令引号解析失败、任何语句执行前终止，记录于Audit-preparation-failure.md；用literal here-string修正后通过，不改产品/断言，不是功能测试失败。固定b69/共享Debug未切换，无新整阶段冻结。

所有会话结束；测试/采样/导出/模型/worker/PS5.1执行均0，未部署/提交/推送。新增10组用例含v1形状/往返、身份、原模块重放、传输数值、畸形与预算、pending/截断、标签关联与字节/产品记录错配；累计92新case＋3加强既有case待F。**下一步独立固定产品/工作负载输入和受控测量编排与驱动**，随后匹配全套输入/F、主体终态汇总后原PS5.1 24项/配置；真实负载/模型/长稳预算及实际apphost/人工/M8.6/E5-D门禁不改判。字节消费者实现不等于E/M8.7或性能验收。以下为历史记录。

### 最新 E2-C 第二片：显式可选原循环接线及进程字节消费者

新增 `ProcessMeasurement` / `ProcessMeasurementEvidence`，原ApplicationLifetime.Run新增末尾可选参数、EditorRunLoop仅透传；正式Program不启用，不新增CLI/Presenter/MCP、线程/进程或业务执行器。每轮原finally在LoopCostCapture.End之后最多Poll一次，保留完成/停止/故障标记；初始化时钟或Begin失败、恢复等待、启动及关闭未被观察。采样开销不进入同轮LoopCost，却可影响下一帧delta/Present间隔/进程统计，不是无扰动或后台观察器。

要求同owner、同应用和pipeline，仅弱引用核对身份；Seal须在Run外一次执行，不能Stop/Dispose业务。非OOM观察异常只标记并停止Poll，不替换原业务结果；计数器/时钟故障沿原序列保留。源码/捕获manifest/产品manifest/负载SHA及配置、变体、宿主类型只是调用方提供的标签；DecodeExpected逐项核对独立固定的预期身份，不访问磁盘或证明真实执行/审批。只提供进程报告纯字节消费者，尚非领域联合报告完整消费者或可执行测量驱动。

原series Decode与新envelope Decode均先检查16MiB、深度8、每对象32属性、8192样本等边界，再反序列化/重验/规范字节对比，拒绝重复未知字段、计数和派生值篡改；不回显输入，不新增文件读取/导出调用。原AIContracts新增8组边界/原顺序/生命周期/身份/往返/篡改/预算用例，全部待F，原60秒不变。

捕获 `4f72e1cf016d466798cc21516b170746`，5063文件，source `703826DB2C4261E6C5570E1373BF3C7F307777466783B0AC69058A892BFE702F`，manifest `66400DF341CD8B050795FE262DFC8F6CE15819E55A8A786EAC8ADCEF545AA7BF`。相对74ed共7文件：3新增、4修改，4个原文件独立备份。原六图离线准备后，verify-contracts Debug66.33秒/Release67.42秒，verify-ai Services.Tests（含实际Editor）Debug80.15秒/Release80.34秒，全部0警告/错误。不是全解决方案、各产品变体、原生/worker/包或运行时验证。

最终 `out/verification/m8-7/e-process-host-first/final.json` SHA `2A85372E5502474DB3EFF8C535A66EE1D265B5BA2567740CF99972B4D549CACB`：四个新产物目录/回执/捕获源码、反向去除可选观测后原生命周期/恢复文件逐字一致、原测试体及8组登记、180清单/60秒、前12片24个私有目录、正式151文件/journal核对通过。405旧目录和5170其他独立文件未变，已知签名Git差异单列，非整个旧冻结无差异。固定b69/共享Debug未切换，无新整阶段冻结。

全部会话结束；测试、采样、导出、模型、worker及PS5.1执行均0，未部署/提交/推送，累计82个新case＋3个加强既有case待F。**下一步领域联合报告离线消费与独立固定产品/负载输入的受控测量编排**。之后匹配全套输入/F，主体终态汇总后原PS5.1 24项/配置。真实模型/负载/长稳预算须确认；apphost/人工/M8.6/E5-D债务保留，不称E/M8.7或性能通过。详见[E计划第11节](M8_7_E_MEASUREMENT_PLAN.md)。以下为历史记录。

### 最新 E2-C 首片：当前进程有界时序核心已实现，尚未接入宿主

新增 `Ncma.Application/ProcessSeriesCapture.cs`、`ProcessSeriesCounters.cs`、`ProcessSeriesEvidence.cs`。由owner显式Poll，构造不读取计数器、不创建线程/进程/定时器。只读当前进程；采样间隔100ms至60秒、窗口至多1小时、最多8192条（默认4096）及36000时隙。半开窗口、一次Poll最多一条、没有追赶补造或滚动覆盖；漏掉的到期时隙与未来未观察尾段分开，容量停止和时钟故障保留已有前缀。

CPU是累计100ns而非百分比；工作集/私有内存/句柄/线程及近似进程分配、原始托管堆、最近GC指标按组记录。不可用组为null和枚举失败，不泄露异常文本，不强制GC。owner分配差值保留负值并标无效，不钳成0；数据包含观察者开销，连续读取不是原子快照。owner阻塞会漏采、系统读取可能扰动被测进程；本步不是独立后台采样器或泄漏证明，不改原四检查点和生命周期。

纯校验复制报告并生成至多16MiB字节，核对时隙/时间/计数守恒/终止原因/计数器形状；没有任意JSON读取器、文件导出调用、源码/产品/工作负载绑定或完整离线消费工具。增加命名测试程序集内部可见性，不向产品增加AI依赖；原AIContracts登记11组计划/边界/慢读取/漏采/失败/篡改/当前进程用例，保留原60秒，全部待F执行。

捕获 `74ed87c6f8aa4beaab8771cee20fe681`，5060文件；source `F7FFAD2A64DD8A0D101640EE7FA13B10841D9DB671FE450F7F79DAD57EC09D2C`，manifest `0A4CB32E9C15E31BC64DF0B7296D98D4254504E8452AD11196F0A83DBC7B0053`。对0709共6文件变化：5新增、Program仅测试登记，原文件独立备份。原六图离线依赖准备，仅verify-contracts AI.Tests依赖图 Debug65.62秒/Release65.84秒均0警告/错误；不是全解决方案、实际Editor、原生、worker或包验证。

收尾 `out/verification/m8-7/e-process-series-first/final.json` SHA `C1071320E9B2C463B5E7AFBBF5FC819269997A586152E76E2C676BEA6F47EB34`：当前捕获/回执/产品、原登记/180清单60秒、前11片22个私有目录、正式151文件/journal核对通过。旧405目录和5170其他独立文件未变，已知签名Git差异单列；固定b69/共享Debug不切换，没有新整阶段冻结。全部执行会话结束，测试/采样/文件导出/模型/worker/PS5.1执行均0，未部署或提交推送。累计74个新case＋3个加强既有case待F。

**下一步受控宿主测量接线与完整离线消费/来源绑定**，然后匹配全套输入/F，主体终态汇总后原PS5.1 24项/配置。真实负载与长稳预算仍需确认；实际apphost/人工/M8.6/E5-D等独立门禁不改判。详见[E测量计划第10节](M8_7_E_MEASUREMENT_PLAN.md)。以下为历史记录。

### 最新 E2-B2 工作流关联及数值联合输出已实现并编译

可选 `AiDomainWorkflow` 在首次桥接Begin前显式开启观测，默认关闭，复用原owner/配置边界。DomainModuleBridge对每个真实ModuleSession接入32事件捕获，在实际排空释放前封存独立报告，后续请求不覆盖旧会话。最多256请求/4096领域事件，可收紧，超限保留前缀并声明缺口；Seal不Stop/Pump/Cancel，不改变正在进行的业务。没有新增默认产品依赖、Presenter/MCP入口、模型调用或审批权限。

领域记录资源/完整审阅就绪，以及通过包装器检查后实际调用原Confirm服务的返回/抛错。拒绝的人审尝试与成功尝试分开计时，时长是整个原确认调用而非纯命令。即时匹配原回执ID/fingerprint/status/code/changed/revision，只将ok、原回执匹配、非recovery/replay算作观测成功；Changed另计。通用领域面板或可信C#直接调用原服务不在范围内，报告固定标注该限制；0条观测确认不意味着没有业务提交。

新增 `AiWorkflowObservationEvidence` 重验脱离副本：模块沿原v2重放，统一运行/源码/负载/频率，核对唯一session/request、适配器调用/完成序号与计数、窗口/阶段/指纹；合法线程池提前执行不被错误拒绝。丢失造成未关联传输显式保留、不伪报完整。联合输出schema1只投影传输数值，排除code/异常类型等任意文本，默认64MiB且可收紧，沿原受检CreateNew/同句柄回读出口；没有任意JSON导入器或完整离线消费工具。内部一致性和文件SHA不是真实宿主、源码新鲜、人工审批或性能证明。

新增10组原AIContracts用例（标签E2B3仅是片标识）：owner/默认关闭、审阅/被拒确认/原回执/Undo、pending封存、迟到取消排空、连续请求、错配篡改、事件/请求预算、直接领域调用覆盖边界、数值导出禁止覆盖。保留原60秒和旧case体，全部待F；新用例覆盖场景链，动画资源二次人审仅接线编译，不能称动画/人工门禁通过。

当前捕获 `0709b712e0fa4af295dc3d676f3e44af`，5055文件，source `5D26C06915B7873ED64783D4AD9498083CCF76E2701E9F842ACD4A956FD1E42C`，manifest `1CA96C9B43D46F405A7A7410D2EC3957E04A4F2A7ADE91AD67904B6A84BE6EDB`；对03f7为6文件（3修改、3新增），3个原文件已独立备份。原六图离线依赖准备后，仅verify-contracts AI.Tests依赖图 Debug65.18秒/Release65.63秒编译均0警告/错误；不是全工程、实际Editor、原生/worker或包验收。

收尾 `out/verification/m8-7/e-workflow-observation-first/final.json` SHA `65F0C142059328593AB31C9A1D087129A317ACC2D48678374408C96559214AEB`：当前捕获/产物/依赖回执、旧case体与10组登记、原180清单/超时、前10片20个私有目录、正式151文件/journal核对通过；旧405目录与5170其他独立文件未变，已知签名Git差异单列。固定b69/共享Debug不切换，没有新整阶段冻结。

测试/文件导出/测量/模型/worker/PS5.1执行均0，未部署或提交推送。累计63个新case＋3个加强既有case待F。**下一步持续进程采样与受控测量/完整离线消费准备**，完成后匹配全套新输入和冻结/F，主体终态汇总后原PS5.1 24项/配置。实际apphost/人工/M8.6/E5-D/长稳门禁保留；E2-B2实现进度不是E/M8.7功能或性能验收。详细边界见[E计划第9节](M8_7_E_MEASUREMENT_PLAN.md)。以下为历史记录。

### 最新 E2-B2 首片：适配器历史与模块报告文件输出

补齐 `DeepSeekChatAdapter` 显式默认关闭的逐调用观测：原gate内登记和完成，不改变active/LastDiagnostic/审批/传输策略。最多4096条完成前缀，保留调用序号、完成序号、session/request和原安全诊断；重复/忙碌/关闭后拒绝也分别保留。封存pending不取消请求、不等IO，晚到结果不改写报告；窗口开启前已进入方法的并发调用记BoundaryOverlaps，不声称完整覆盖。传输报告仍是可变脱离副本，尚无受检联合编码导出，不能冒充完整编辑事务或性能通过。

新增 `ModuleObservationFiles.ExportNew`，只导出现有v2模块报告，先沿原Encode重放验证，再由可信 `DiagnosticEvidenceFiles.WriteNew` 写入。底层复用原WorkflowPhysicalPins固定现有父目录、拒绝非本地固定盘/别名/链接；受限`.ncobserve`单文件名，CreateNew独占写入、Flush(true)、同句柄长度/SHA回读及正常关闭后返回receipt。没有自动建目录、覆盖、删除失败文件、重试、换目录或Presenter/MCP入口；底层仅可信字节存储，不是schema/模型审批器，Services不增加AI/Modules依赖。同步导出须在测量后显式调用，不当逐帧采样器。

新增7组适配器历史＋4组文件输出用例，登记原AIContracts；原两个适配器专项分支也含前7组。**均未运行**，不新增CTest、不提高原60秒。原适配器既有用例体和主登记的其他case核对未变。当前捕获 `03f7171f84844187b97bdf5e10dfdd54`，5052文件，source `E158CE1EAE2BB38E381B4DC650006BC8CD90EA5F85F0458AA697D79186C31F01`，manifest `8AF068D7B5CCDBA03DD522BF0CB91EAAE724BF13F262DB3BF8EA5AE53DECDB5C`；对54c7为8文件（3修改、5新增），修改前3文件独立备份保留。

原六图离线依赖准备后，仅verify-contracts AI.Tests依赖图 Debug65.96秒/Release65.97秒编译，均0警告/错误；不是所有工程、Editor变体、原生/worker、包或实际客户端通过。收尾 `out/verification/m8-7/e-adapter-export-first/final.json` SHA `B1C5760F6C3FB42F8F3323491A5DB6866AB779B18344F084BA306AFEBB6E5AC5`：当前捕获/产物/回执、11组登记、原180清单与入口超时、前9片18个私有目录、正式151文件/journal核对通过；旧405目录与5170其他独立文件未变，已知签名Git差异单列，不称旧全冻结未变。固定b69/共享Debug未切换。

测试/文件导出/测量/模型/worker/PS5.1执行均0，未部署或提交推送。累计53个新case＋3个加强既有case待F。**下一步继续 E2-B2 领域/模块/适配器身份及阶段关联、受检联合证据导出**，持续进程采样仍待补；本片不是完整E2-B2/E/M8.7验收。完成准备后匹配全套输入和新冻结/F，主体终态及报告后原PS5.1 24项/配置，实际apphost/人工/M8.6/E5-D/长稳门禁独立保留。详细边界见[E计划第8节](M8_7_E_MEASUREMENT_PLAN.md)。以下为历史记录。

### 最新 E2-B1 模块会话被动观测与证据字节已实现并编译

原 `ModuleSession` 增加显式 `BeginObservation` / `SealObservation`，默认关闭、首次请求前一次性开启、owner 与时钟频率检查；不发起请求、不授予审批、不因封存报告停止业务。记录接纳/拒绝、owner 线程池交接、最终交付或关闭丢弃结果、取消意图及实际排空。尚未交付的 Proposal 可被原超时覆盖，不提前算成功终态；队列交接不是适配器实际开始时间。ModuleSession 范围没有领域提交或传输诊断，相关值不可用，不能伪报0或完整链路。

新增 `ModuleObservationEvidence` v2，仅生成/读取自有 UTF-8 字节，最大64MiB且调用者只能收紧；没有路径、外部流或文件写入。报告先复制原事件并重放，逐项核对计数、分位数和数值哈希；读取先做结构/标量/数组预算及重复字段检查，再拒绝未知字段、版本及非规范表示。SHA不是签名或宿主事实证明，声明的丢失计数无法从缺失事件重建；字节上限不代表堆峰值或0B保证。版本域升级v2，旧证据保留、不做兼容读取。

原 AIContracts 入口新增10组正反例（默认关闭/边界、真实交付排空、未领取回复超时、取消晚排空、溢出与观测故障隔离、待处理封存、字节边界、报告篡改、JSON负例、范围约束），**均未执行**，原60秒及逐例汇总不变。初版 `bdb8ec6967bd4e8487054d26c93ee398` 双配置编译成功后，静态检查发现 stopped+empty-ID 原拒绝路径无可关联身份，已保留原返回并标记观测不完整；初版捕获/编译证据和两个修改前副本全部保留，不把静态发现误记为功能测试失败。

最终捕获 `54c7090a3aa2457eabe1d67ba8efd451`，5047文件，source `B9B0EB0D27BAC75AB461CB3605128E4FCB1F38B52FE1CB200CF435FF6C95C1F8`，manifest `161B6BBDA7784891D3E189CBCA650095EF3F1DFCA332492DDDC7C6007A06079D`；对b620为6文件变化，对初版仅2文件。原六图离线依赖准备后，**仅 verify-contracts AI.Tests 依赖图** Debug65.88秒/Release66.16秒编译均0警告/错误；不是全工程、Editor、原生、worker或包验收。

收尾 `out/verification/m8-7/e-session-evidence-second/final.json` SHA `4446273A285C314DA48C5B2EA56D38F0ADF7FC878EBC9F1911AF560258FAC94B`：捕获与副本/私有产物和依赖回执、原两配置180清单与60秒入口、前8片16个私有目录、正式151文件/journal核对通过；旧405目录与5170其他独立文件未变，已知签名Git变化单独列出，不称旧整套冻结未变。固定b69/共享Debug没有切换，没有新整体验收冻结。

**测试/测量/模型/worker/PS5.1执行均为0，未部署或提交推送。** 累计42个新case＋3个加强既有case待F。下一步 **E2-B2 编辑器领域/适配器事件接线与可信 CreateNew 文件输出**，持续进程观察器仍待补。E2-B/E/M8.7尚未完成；随后匹配全套输入/F，主体终态及报告后原PS5.1 24项/配置，实际apphost/人工/M8.6/E5-D/长稳各自门禁仍保留。以下为历史记录。

### 最新 E2-A 被动数据合同已实现并编译

`Ncma.Modules` 新增无执行权限的 `ModuleObservationCapture` 与数值类型：固定运行身份、session/request关联、owner顺序、窗口遗留/接纳/拒绝/终态/提交/取消/排空分类，65536事件和4096请求硬上限。超限保留前缀、持续计丢失；无效观测使覆盖不完整；不完整吞吐及未测延迟为null。nearest-rank按结果分类，原始版本化数值哈希绑定上下文与窗口，不作为签名或业务授权。数据尚未接到真实宿主、没有导出或持续进程观察器，measurementReady仍为false。

沿原 `NcmaModuleTests.AIContracts` 增加11组独立用例，保留原60秒与逐例汇总。新增3个文件、仅修改原Program登记；新捕获 `b620b1a3cddf4da387e825dbb0e71918`，5045文件，source `2B9AC292CCF9F1BB86173AABA46DB7EA012F0ED0A762DDE27AAB9632A5DD75F7`、manifest `C34A87501B70AEAEDAAC4480C8FFC1E524D16B65D440778130EFBFCC483A0ED8`。原六图离线依赖准备后，仅 verify-contracts 完整图 Debug65.32秒/Release65.51秒编译，均0警告/错误；不是所有工程、Editor各变体、原生/worker或运行通过。

收尾证据 `out/verification/m8-7/e-observation-contract-first/final.json` SHA `A3B2B9D70749606F370645B700A69AF94A34BD0FCB8A0F3106145724E4154D14`：新捕获/私有产物、原180清单双配置中入口及超时、前六片12个私有目录、正式151文件/journal核对一致；旧405目录/5170其他独立文件未变，已知签名Git差异单独保留。没有新整体输入冻结或固定目录切换，仍b69/共享Debug。

**测试/测量/模型/worker/PS5.1执行均为0，未部署或提交推送。** 累计32个新case＋3个加强既有case待 F，不宣称功能验收。下一步 **E2-B 原请求生命周期被动接线、有界证据输出与报告一致性校验**；持续进程采样和人工预算确认仍待补。不能信任被调用者修改的报告对象或据SHA声称完整宿主事实。之后新同源全套输入/F，主体终态汇总后原PS5.1组；E1旧静态报告仍属旧文档版，捕获外Python校验器须另绑定完整工具闭包。以下为历史记录。

### 最新 E1 测量口径与采集缺口已整理

新增 [测量与长稳计划](M8_7_E_MEASUREMENT_PLAN.md)、[8 类指标映射](M8_7_E_METRICS.json) 和 [空白运行模板](M8_7_E_RECORD_TEMPLATE.json)。明确请求计数守恒、各阶段与状态分桶、nearest-rank 分位数、缺失/截尾、观察器开销和独立变体/轮次。60秒预热、600秒诊断、3轮、3600秒长稳与采样节奏均是待确认草案，不是运行/外发/自动批准许可。没有擅定性能/泄漏通过线，E5-D 代表性内容继续等待用户手动确认。

E1 静态检查核对 7 个 c7c3 捕获内托管源码锚点和 1 个捕获外 Python 完整流校验器；首次检查错把后者视为编译输入而失败，原脚本和失败保留。修正为单独源码哈希绑定后成功，执行前仍须准备 Python 运行时和导入依赖闭包，不能称完整工具链已冻结。旧两配置 180 清单仅核对名称/哈希，不是新 CTest 枚举。

证据 `out/verification/m8-7/e-measurement-plan-first/result.json`，SHA `5F41D11B33E17E1C7A16830343C19821A07067328CAA460C05E0529FC488ADEE`。重开 c7c3 的5042文件捕获，selected live source不变；前六片12个私有目录、正式151文件/journal核对未变。本片没有重核整个405目录历史冻结，没有新捕获/构建/采样/测试/worker/模型/PS5.1/部署/Git，所有会话终态。

**下一步 E2：补齐有界被动观察记录与统计合同及其拒绝用例**，不新增业务执行器、AI发送/批准或任意进程控制。LastDiagnostic 不是历史、四内存检查点不是连续长稳采样；这些缺口补齐前 measurementReady=false。E 准备完成后匹配当前完整输入/新冻结，再统一 F；F 主体终态汇总后原 PS5.1 24项/配置。E1 不代表性能、长稳或阶段验收，固定输入仍 b69/共享 Debug。以下为历史记录。

### 最新 D2：实际组合宿主与变体归因已准备

两个既有 `AiHostLifetimeTests`（CPU GUI、DX11）在组合开关下检查同一实际扩展实例由 Running 到 Closed、早于 AI 排空撤权/脱离、inner=0 与 outer=true，以及原 presenter 分开显示、无新帧/历史/字节变化；明确排空并成功关闭后 outer=false、transport 只释放一次。通过原 `NcmaExtensionTests.Editor.ai-extensions` / `--extension-editor-tests` 登记，原 60 秒、RUN_SERIAL、CaseHarness 全部逐例汇总不变。仅新增内部 owner-thread 只读观察点，无生命周期行为修改/故障注入工厂/新权限。

新捕获 `c7c3ac605a78490aa537df02a09c68bd`，5042 文件、相对 e696 精确 3 个源码文件修改；source `98E86FD611D9ECDF59410FCD0768F74E3865903CE6B8CA6FCB14C239EB761A91`。仅 **verify-ai-extensions** 服务测试＋实际 Editor/MCP/Gameplay 依赖图：Debug **83.14 秒**、Release **83.02 秒**，均 0 警告/错误；不是全工程、其他变体、原生/worker/包或运行通过。

11 组源码锚点、原历史 180 清单/配置中三个变体的命令和属性、当前组合产品依赖静态核对通过。最终记录 `out/verification/m8-7/d-combined-first/final.json` SHA `40BC29CF68C3163D582881380A18E97CD5B304E9D8B1CC92C1C71834190B8136`；两次报告脚本准备/解析失败原样保留，未运行到核验或测试，修正 Audit2 后终态成功。旧冻结目录/其他独立文件、前五片 10 个私有输出、正式 151 文件/journal 未变，已知 Git 差异单独保留。

**功能测试 0，尚未验收。** D2 是健康扩展关闭＋AI 保留的实际组合路径，不冒充实际组合宿主中的扩展关闭失败注入；该故障仍由 D07/D08 原更窄层级检查及人工项分别归因。累计 21 个新 case＋SDK 1/宿主 2 个加强既有 case 待运行；组合入口多执行两项宿主用例，不能重复计为两个全新 case。固定输入仍 b69/共享 Debug、无新整体冻结/部署/Git。

下一步 **E 有界测量与长稳准备**，再匹配全套当前输入/新冻结、统一 F；F 主体终态并汇总后原 PS5.1 24 项/配置。保留实际 apphost、人工、M8.6、E5-D 与长稳待验边界。[D 详细记录](M8_7_D_FAULT_PREPARATION.md)。以下为历史记录。

### 最新 D1 故障映射与迟到响应联合用例已准备

新增 [故障与生命周期准备](M8_7_D_FAULT_PREPARATION.md) 和 [10 类故障来源映射](M8_7_D_FAULT_MATRIX.json)，明确不同证据层级；新增 **2 个**原 AIContracts 联合用例，检查旧请求在取消/配置失效后迟到返回、明确排空，再建立新工作流，旧批准不得复用、只有新请求可产生一次原提交。原审批、队列、超时和注册入口不变。

新捕获 `e696ac95`，source `8B4781BD8A0AE0BD7755A0FEA8D007EAA5BA4F9309C94BE3BAE34E8FD4240D0D`；AI 合同完整依赖图 Debug **65.19 秒**、Release **65.31 秒**，均 **0 警告/0 错误**。本片不是全工程、Editor 可选图或原生验证，**功能测试未执行**。累计 C2 19＋D1 2＝21 个新 case，加 1 个加强既有 SDK case 均待运行。

最终记录 `out/verification/m8-7/d-late-reply-first/final.json`，SHA `0C67F1E7B1AB2A6122A2EF158C1331F16D905D0CA672743213AEDF6C67286C8F`。原冻结目录/其他独立文件、前三类及资源片私有产物和正式安装未变；已知 Git 工具差异单独记录。固定输入仍 b69，不能混入新 DLL 直接跑完整 F。无模型/worker/PS5.1/部署/提交推送。

下一步 **D2 组合生命周期覆盖与原清单/变体失败归因**，之后 E 测量准备；不把独立 AI 与扩展用例合起来说成组合关闭已通过。F 主体终态报告后再运行原 PS5.1 组，实际 apphost/人工/长稳/E5-D/M8.6 债务保留。D/M8.7 尚未完成或验收。以下为历史记录。

### 最新 C3 人工操作与记录方案已准备

新增 [实际编辑器与人工验收清单](M8_7_C3_MANUAL_ACCEPTANCE.md) 和 [空白记录模板](M8_7_C3_RECORD_TEMPLATE.json)，C 场景 JSON 已关联。8 项覆盖实际 apphost/桌面、会话模型配置与连接、场景、动画、UI、资源、扩展 SDK、取消关闭；均为 **待执行**。记录模板不是运行入口、审批票据或人工签字。

已按现有 UI 核对操作名称及边界：连接保存不联网；外发与写入分开；动画摘要/重命名默认模板不等于全图参数编辑；AI settings 不授予导入；源码审阅/交接不批准构建/安装。实际 UI 缺口如实登记，不能用直接服务调用代替鼠标操作后称人工通过。真实模型内容范围、次数/费用或本地预算、接收方和停止条件在执行前另行确认，不读取或记录密钥。

本次为 **文档与静态检查**：8 项空白状态、12 个界面文字锚点、来源链接通过核对；原 `ff9af4a6` 捕获 5041 文件及 live selected source 未变，前四片共 8 个私有编译目录、正式 151 文件/journal 未变。未重新核对整个历史 405 目录冻结，也未运行 CTest 或构建。记录 `out/verification/m8-7/c3-manual-first/result.json`，SHA `4EE4831C614C0ADFD9A0F8B9917BEF1C301DD12C3AFFEE32C35D3685EF129E4F`。

**测试/人工操作/worker/模型/PS5.1 执行均为 0；无部署或提交推送。** C2 的 19 个新 case＋1 个加强 SDK case 尚未运行；固定输入仍 b69/共享 Debug。下一步 **D 故障与生命周期**、再 E 测量准备；匹配新全套输入和冻结后统一 F，F 主体终态报告后原 PS5.1 24 项/配置。人工待办不妨碍主体终态汇总，但不能因此宣称完整验收通过。以下为历史记录。

### 最新 C2：资源设置→独立导入→运行时闭包用例已补，尚未执行

新增 **3 个**用例，登记在原完整 `NcmaEditorServiceTests`，不塞入短 metadata-only 入口，不新增 CTest，不调整原 180 秒超时。原用例保留。此次只修改 2 个测试文件并新增 `AiMetadataWorkflowTests.Joint.cs`，没有修改产品或审批策略。

1. 使用固定 FBX 测试资产和确定性 HTTP，原 AI 设置提案经外发确认、完整 review、最终提交，关联原 request/source/receipt；证明这一步**没有导入权限**。
2. 可信宿主单独授权精确 FBX 后，走原 worker/coordinator、candidate、prepared ticket 和原 import command；检查请求重放不重复写历史，派生 manifest 的 settings/source 与 AI 设置结果相同。
3. 逐项核对角色、网格、骨架、动画、材质槽的运行时资源闭包和哈希，执行运行时 NCP 编解码/重新打开；只含 metadata/派生数据、没有 FBX 的冷副本须得到相同包。两条原历史分别 Undo/Redo，文件字节准确，已保留运行时资源不因作者数据 Undo 而改变。
4. 单列导入授权缺失和 `source_changed` 拒绝用例；正向用例内另含 6 项控制：缺失派生代次、损坏代次、缺失外部依赖、损坏包、错误 project、错误 required kind。负例只改新建测试副本，不改源资产或历史产物。

`M87-JOINT-ASSET-SETTINGS/REJECT/CLOSURE` 输出必要身份和哈希，不输出密钥、原始响应或任意源码内容。最终结果仍以整个 harness case（包括关闭与 drain）的 PASS/FAIL 为准。运行时 NCP **不是完整 Player 发布包、实际 apphost、图形/性能或人工验收**。

新捕获 `ff9af4a6bad44bf78d2925f583e089fd`，**5041 文件**；source SHA `32F194DFDF586301FA17FAB5D460715B26924EAEC0E7CD4DFDD84491EA612BED`，manifest SHA `28AB0B471D04351C77359BA517626EB68EEF975D25FFDB79D5A8ECF118F3A785`。相对 aced 仅 3 个 Services.Tests 路径变化。原六图离线依赖准备后，仅编译 **AI-enabled Services.Tests＋实际 Editor/MCP/Gameplay 依赖图**：Debug **78.51 秒**、Release **79.33 秒**，均 **0 警告/0 错误**。不是全 69 项、其他变体、原生、worker、包或功能验收。worker 沿原完整入口路径取同配置输入，F 前必须从匹配新捕获准备；缺失即失败，不跳过。

最终记录 `out/verification/m8-7/c2-asset-first/final.json`，SHA `EA10FDB2FE061D4460BC96529252CA3FBB245A3984EB8C3F8869890CA87FEACE`。旧 405 冻结目录、5170 其他独立文件、前三片私有编译产物、正式 151 文件/journal 未变；已知签名 Git 工具差异单独保留，不能称旧冻结整体未变。新输出仅私有目录，固定输入仍 b69/共享 Debug。

累计 **19 个新增 case＋1 个加强既有 SDK case** 已准备、未执行。C2 确定性用例缺口准备完成，**不代表 C2/C/M8.7 功能验收通过**。下一步 **C3：实际编辑器、真实模型及人工确认操作清单与证据关联**，然后 D/E；匹配全套新输入并冻结后统一 F，F 主体终态/汇总之后原 PS5.1 24 项/配置（含 SDK）。本片测试/worker/模型/PS5.1 执行均为 0，无部署/提交推送；原 apphost/长稳/E5-D/M8.6 债务保留。以下为历史记录。

### C2 上一片：扩展 SDK 原回执关联已补，尚未执行

本片只增强 `WorkflowSdkChainTests.cs` 中原有真实 SDK 联合用例，**没有新增 case、CTest 入口、执行器、审批通道或产品账本**；累计新增 case 仍为场景/UI/动画的 **16 个**。本片增加的是 1 个既有 case 内的断言：

- 原审批绑定精确 job/session/assets、捕获配方；实际 manifest 绑定已审阅 bundle、源码及配方字节。
- 构建、契约测试、原生准备、宿主测试四类原回执逐项关联批准任务与原审计，检查输入集、任务/回执指纹、来源/资产、计划、配置、变体、配方、结论与完整性。
- 每类回执增加 **19 个错误关联控制**，只构造测试用副本，不改原审计；反复读取已封存回执必须使原审计序列化字节保持一致。
- 执行时额外保存最小身份/哈希关联 `joint-receipts.json`，不保存源码内容、密钥或模型输出；原 reviewed-marker、原始源码未变、场景/历史隔离和逆序关闭断言保留。该关联文件不替代整个 case（包括关闭阶段）的成功结果。

新捕获 `aced30b0ded24a628b1a1d42152c2c85`，**5040 文件**，source SHA `612045A3F3FD707F11403E1B7CE20C3EDA0B2B9C61130C9F63002AFC58F6D19B`，manifest SHA `38B39782C8158E9385AE6738A3F0A7C80A659D6805BBE7085E18BFA93E9992B0`。相对 bfd9 只改 **1 个测试文件**。原六图离线依赖准备后，仅编译 **extensions-enabled Services.Tests＋实际 Editor/MCP/Gameplay 完整依赖图**：Debug **82.77 秒**、Release **82.85 秒**，均 **0 警告/0 错误**。不是全 69 项、默认/AI 图、原生、发布包或 SDK 链路执行验收。

独立记录 `out/verification/m8-7/c2-extension-first/final.json`，SHA `C10DD0FDB50DB9BB38979CD955BB55987B66D68408F647194086F7FC9B62E6B7`。原 405 冻结目录、5170 个其他独立文件、前两片私有编译产物及正式 151 文件/journal 前后核验一致；已知外部签名 Git 工具变化继续单独登记，不称旧冻结整体未变。新产物仅在私有目录，固定 23 目录/1357 文件仍 b69、共享 Debug。

**功能测试 0；无真实模型/PS5.1/部署/提交推送。** 原 `NcmaWorkflowTests.SdkChain` 有间接 PS5.1 依赖，仍在 **F 主体终态和结果报告后**按原宿主执行；不以 F 主体先全绿为前提，也不绕过宿主策略。Editor/Player 包与模块闭包、安装/重启、人工、实际 apphost、长稳、E5-D、M8.6 等门禁仍独立待验收。

下一步 **C2 资源导入/依赖闭包联合路径**，再 C3/D/E；源码准备完成后匹配全套输入和新冻结，统一 F。C2/C/M8.7 尚未完成或验收。以下为历史记录。

### C2 上一片：动画参数连线到播放/预览联合用例已补，尚未执行

本片新增 **8 个动画 case**：7 个通过原 `AiAnimationWorkflowTests.Cases` 登记，1 个 DX11 用例只登记到已有完整 `NcmaEditorServiceTests`，使用该入口显式传入的插件目录。没有新增 CTest 入口或修改超时，原用例保留。

- 向已有图添加 Float 参数并连到 Clip 的 speed 输入，使用确定性 HTTP 回包、实际可选工作区和原读取审批。精确外发字节、完整资源清单/代次哈希、资源审批、最终 Commit 分开检查；未批准不写文件/历史，不改变原图的播放结果。
- 提交后从持久化图及实际保留的骨架/Clip 载荷准备原动画程序，检查默认速度 2、取消一个 prepared quantum 后时间不推进、连续提交的时钟结果，以及 Undo 回到速度 1、Redo 恢复速度 2。关联请求/source、原资源 proposal、领域 review 和真实原提交回执，不制造第二套权限或账本。
- 完整入口的 DX11 用例走同一 AI→审批→提交链，再调用原 `EditorAnimationGraphPreview`、PoseKernel 与 Renderer：16 帧独立预览、参数/Clip 时间、首尾像素变化、零验证告警/错误、关闭后释放资源。它是**待运行的独立预览用例**，不是已通过的 GPU 测试，不代表 World Play、编辑器面板合成、人审、目标机性能或真实模型质量。原 GPU 画布合成测试继续单独保留。
- 拒绝用例覆盖取消、撤销读取许可、外部文件修改，以及错误输出端口、类型不匹配、循环；结构负例要求原验证器对应 `output_pin` / `link_type` / `pose_cycle`，不能把其他异常当作预期通过。

新捕获 `bfd9c063d204406787a7a41bac71a332`，**5040 文件**，source SHA `B4ECD32E1FD936D30AE4B61BEE0364A47DC4CFE8C3CEBA921AC285B5B3369C42`，manifest SHA `2FADE305E5037C84149BDC23888A3164A78BD9D19C58F3863AED42E0F69C9C57`。相对上一片 aaaa 仅 4 个 Services.Tests 文件变化（2 改/2 新），之前 5 个 AI.Tests 文件保留。本片原六图离线依赖准备后，仅编译 **AI-enabled Services.Tests＋实际 Editor/MCP/Gameplay 完整依赖图**，Debug **78.67 秒**、Release **78.92 秒**，均 **0 警告/0 错误**；不是默认全 69 工程、其他可选图、原生或包验收。

最终审计 `out/verification/m8-7/c2-animation-first/final.json`，SHA `07428A7420C73CFB451E17E05E3AE524866C359BEAFBE08E8EC5B4F449FED1A0`。旧 405 目录、除已记录 Git 差异外的 5170 独立文件、上一片私有编译产物、正式 151 文件/journal 均未变。固定输入仍 b69/共享 Debug，未激活新输出；**不能混用本片编译与旧包/回执作完整验收**。

累计 **16 个 C2 新 case（场景/UI 8＋动画 8）已实现、未执行**。本片功能测试/模型调用/PS5.1 均为 0，无部署/提交推送。下一步 **C2 资源导入/依赖闭包、扩展回执关联**，然后 C3/D/E，准备匹配输入和新冻结后 F 统一运行；F 主体执行终态并汇总后再执行原 PS5.1 专项。C2/C/M8.7 尚未完成或验收。

### C2 上一片：场景组件与 UI 布局/样式用例已补，尚未执行

本片只补联合用例，不修改产品服务、权限或命令执行器。通过原 `NcmaModuleTests.AIContracts` 内的 `All()` 登记 **8 个 case**，没有新增 CTest 入口、修改超时或删除原用例：

- 场景：精确选中对象的 Transform 位置/缩放修改，审批前字节/历史不变，单次提交、重复确认拒绝、完整 Undo/Redo；另有取消、选择变化、用户先修改三个拒绝用例。
- UI：修改已有矩形节点的布局、颜色、透明度与圆角，保持画布和节点身份；持久化文件与工作区一致，原 Undo/Redo 精确恢复，原 CPU 布局引擎在 scale 1/2 下核对几何与透明度；另有取消、撤权、外部文件修改三个拒绝用例。**CPU 几何不是 GPU 像素/实际编辑器人工视觉验收。**
- 回执：关联实际请求/source、原 review 的 ProposalId/Fingerprint 和原提交回执全部字段，输出 diff/wire/before/after 哈希；提交前拒绝断言无回执。只增加测试输出，不增加产品账本，不输出原始响应、密钥或本地配置。`M87-JOINT` 是分步证据，含清理的最终用例结果仍以原 CaseHarness 为准。

旧输入完整保留，新捕获 `aaaa86257c3548609ce44e255ef0eeea`，5038 文件，source SHA `3B0463178825EFF30BF8E6D8F571AF9647E969729ABF835FFDE9184F46F463A8`，manifest SHA `FEDB7BAA87526AD2393B47264289905656F85EBF952A14FD8AE29B07C4F24427`；相对 b69 仅 **5 个 AI.Tests 文件变化（2 改、3 新）**。原离线 verification 六图依赖准备完成，但本片只编译 **AIContracts 完整依赖图**：Debug 63.52 秒、Release 63.35 秒，均 0 警告/0 错误。不是全 69 工程、其他可选图、原生、包或功能验收。

正式 151 文件、journal、原 405 个冻结目录未变；固定 23 目录/1357 文件仍属 **b69**，新编译输出仅在私有目录，未激活。后续全阶段测试必须准备匹配新源码的成套输入和新冻结，不能改签 B3 旧回执。

首次预检在修改/备份测试源码前失败：冻结清单中的应用附带 `git.exe` 从 `54BDA91C…` 变为 `20D0DDE3…`，当前版本 2.56.0.windows.4、签名有效，更新原因未归因。失败保留在 `c2-scene-ui-first`；第二轮显式登记这一个外部工具差异，其他 5170 个独立文件及全部旧目录在前后审计均未变。**旧冻结整体不再相同**，不能称全快照未变；未重写历史记录，也未修改工具或安全策略。捕获/准备使用已安装的 Program Files Git 2.49.0（`FEC691D8…`），不是用新工具伪造旧运行证据。

最终证据 `out/verification/m8-7/c2-scene-ui-second/final.json`，SHA `DAB096A3F88D27567D3BE50A9BA86E2B875B984201EFC74AF5A41881091FB7EB`。本片功能测试 **0**、模型调用 **0**、无部署/提交/推送；C2/C/M8.7 尚未完成或验收。下一步继续 **C2 动画参数/连线到播放联合路径、资源依赖闭包及扩展回执关联**，然后 C3/D/E；统一 F 测试，F 主体终态与报告落盘后再开始原 24 项/配置 PS5.1 专项。以下是历史片段，不覆盖本段。

### 最新顺序与 C1 交付：F 主体执行结束后开始 PS5.1

用户明确要求“F 执行完成后开始 PS5.1 测试”。执行顺序为 **C–E 准备 → F 主体统一测试及结果汇总 → 原 Windows PowerShell 5.1 专项 → 完整门禁汇总**。F 主体原清单为每配置 156 项，另 24 项原 PS5.1 入口（含间接依赖）随后执行；不是等 180 项全通过才启动这 24 项，也不把 F 主体结束写成整阶段验收通过。F 主体的失败保留并登记，不能通过调整分母或删项宣称通过。

届时先核对原 PS5.1 宿主是否具备受支持环境；不修改执行策略、不使用 Bypass、不改用 PS7。若仍受阻，记录该组未执行及具体阻断，保留 F 主体结果，并请求用户提供受支持环境。PlayStation 5 主机平台延期与此无关。

本次完成 **C1 五领域验收映射**，计划文件 [M8_7_C_SCENARIOS.json](M8_7_C_SCENARIOS.json) 是验收计划，不是新执行器、命令注册表或审批凭据。只读检查将五类场景绑定到 11 个现有源码用例、每配置 7 个既有 CTest 入口和 10 处调用登记，记录原命令/属性与源码哈希；未新增 CTest 项，原 180 项不变。

| 领域 | 已有自动用例入口 | 本次明确保留的联合验收缺口 |
| --- | --- | --- |
| 场景 | `NcmaModuleTests.AIContracts` | 现有正例主要为对象重命名；仍需选定对象组件/属性修改及实际编辑器确认 |
| 动画 | `NcmaEditorServiceTests` | AI 图重命名与既有 GPU 画布测试是两条路径，不等于参数/连线修改到实际播放的完整证明 |
| UI | `NcmaModuleTests.AIContracts`、`NcmaWorkflowTests.DomainSourceHost` | 名称/持久化字节断言不证明布局样式视觉效果，需单独画布视口验收 |
| 资源 | `NcmaEditorServiceTests` | metadata settings 的提交与 Undo/Redo 不等于导入/重建后的依赖闭包通过 |
| 托管扩展 | `NcmaExtensionTests.Editor.extensions` / `.ai-extensions`、`NcmaWorkflowTests.ContinuationHost`、`NcmaWorkflowTests.SdkChain` | 前两类不替代真实 SDK 链；`SdkChain` 属间接 PS5.1 依赖，明确在 F 主体后执行 |

回执关联采用现有 `DomainObservationReview` / `DomainProposalReview` / `DomainProposalReceipt` 及 `WorkflowAudit`，保存实际 request/source/review/receipt 的 ID、指纹和执行 revision，不按显示名称拼接。`DomainProposalReceipt` 是 64 条有界队列，不是完整持久审计；最终提交前的拒绝/取消可能没有回执，须记录真实缺席与字节/历史不变，不能伪造成功回执。原工作流的 JobId/CaptureId、任务/回执指纹和审批范围继续使用现有结构，不新增产品日志系统或赋予模型审批能力。

证据：`out/verification/m8-7/c1-scenario-map-first/result.json`，SHA `165ABBBA1D8D63965798CBC8E45E9AB11C71C04E7C251FF1B08581D7A709DFEC`；映射 `scenario-bindings.json` SHA `E7945524F0B3AFA50CE0EFDE370431765976B367ECEF536A83A3C8E238DF88E4`。重新核对 B3 的 405 目录/5,171 独立文件快照，未变化；选定源码仍为 `32DEBF68`。这是静态来源检查，不是已执行用例或覆盖率证明。

下一步 **C2**：按上述缺口补齐最小确定性联合用例与回执断言，保留全部原断言；若修改测试/产品源码，先保留旧输入，重新捕获和准备，不把 B3 冻结改签成新源码。C3 整理人工实际视口、真实模型及 SDK 结果关联步骤；随后 D/E 准备，测试统一到 F。没有本次编译、功能测试、模型调用、配置/密钥读取、EXE 更新、提交或推送，C 阶段尚未验收。

### 最新 B3 收尾：输入切换、离线依赖与准备快照完成

仍使用 `b69a0d52` 同一捕获，未修改产品或测试源码。本次完成剩余 10 个 canonical 运行目录、410 文件的独立备份、预检和逐目录切换；旧目录与独立备份均保留，不删除、不强制覆盖、不重试失败移动。上轮 13 个目录及两个 AI Contracts 可选构建保持不变；八个索引未改动，正式 151 文件与 journal 未变。

新的权威活动输入为 `out/verification/m8-7/b3-canonical-cutover-second/active-inputs.json`，SHA `3CC676BAB282C2805F7D844C8549324826441408F5DAE307B75A890637C59EBF`，共 **23 个目录、1357 文件**。原两批 947+410 文件的独立备份及保留原目录再次核验通过。共享支持仍为 **Debug**，Release 尚未切换，不可直接混跑完整 Release 测试。

| 准备项 | 实际结果 | 未包含 |
| --- | --- | --- |
| CodeGen 离线还原 | 双配置共 10 次 restore-only；17 个复制的本地包、34 份还原包；128 个实际项目绑定均指向指定本地源/配置/私有缓存，每配置缓存 1177 文件 | 无网络下载；未执行原编译/发布测试用例 |
| 原测试分组 | 各 180 = 2 CodeGen + 154 其他待测 + 24 PS5.1 延后；原命令、属性和间接宿主来源核验不变 | 延后不是通过；未替换宿主或放宽超时 |
| Python 输入 | 原 worker 输入/环境回执只读重开通过，并核对三个相关入口的参数绑定 | 未执行 Python worker、模型或测试 |
| 启动计划 | 两配置计划及离线环境已绑定；`launchEnabled=false` | 未授权或启动测试进程 |
| 准备输入快照 | 405 目录、19,286 个目录内文件、5,171 个独立文件，独立重读核验未变化 | 非功能、实际 apphost、人工、模型或性能验收；不是密闭工具链证明 |

快照：`out/verification/m8-7/b3-input-freeze-first/freeze.json`，SHA `70FEC6A4B2D8C73A2F058A9A155B28F3C1613550DCFC96725F188DB88E5AFD2F`。独立审计：同目录 `audit.json`，SHA `1A22E041FDE698FA4EE4F2136757836FF35E9C68C9C5E844DB6309AC07858413`。范围包含当前捕获、23 活动树、双配置产品、SDK 产物、新旧备份、本地 CodeGen 缓存、Python 输入与选定工具；已安装 SDK 仍作为受信工具链，不扩大为 hermetic 保证。

首份 canonical 准备脚本因生成字符串拼接导致第 75 行语法错误，在执行前被解析检查拒绝，复制/移动均为 0；保留于 `b3-canonical-cutover-first`，修正版 `second` 才实际运行。一次脚本创建的权限审批超时未执行，确认目标不存在后按工具允许重试一次成功。以上不是产品或功能测试失败，原证据保留。

**B3 输入准备已收尾，不等于 B/M8.7 功能验收。** 下一步推进 C–E 的五领域任务、故障矩阵与测量场景准备，复用原服务/命令/审批边界。功能测试仍统一在 F：届时重验快照，任何源码/输入变化必须重新捕获或冻结；绑定受检启动器，Release 共享支持按备份流程切换。PS5.1 原 24 项/配置继续延后，实际 apphost、人工、长稳、目标机 E5-D 与 M8.6 未关闭项分别保留。所有本次会话已结束，`testsExecuted=0`、`stageAccepted=false`；没有部署、提交、推送、配置/密钥读取或安全策略修改。

### B3 上轮进展：固定验证输入已切换，运行依赖准备尚未结束

仍使用 `b69a0d52` / source `32DEBF68` / manifest `2E64BBF1`；本次没有修改产品或测试源码，也没有执行功能测试。汇总记录：`out/verification/m8-7/b3-progress-second/result.json`，SHA `C8F17D98EA07264969C6A745182EE18DF0BB9F2CAF452BAB94AC6A069AC8ECA0`。

| 范围 | 实际结果 | 结论边界 |
| --- | --- | --- |
| 当前捕获的原生测试构建 | Debug/Release 各 322 步，111.33/101.31 秒，未检出编译警告/错误 | 仅构建，不是运行通过 |
| 原 `ctest -N` / JSON 清单 | 各 180 项，原名称、超时、依赖和串行约束不变；SDK 声明已绑定，无未配置项 | 未运行测试，PS5.1 原 24 项/配置仍延后 |
| 固定输入切换 | 精确 13 个目录、947 个新文件；947 个旧文件同时保留原目录与独立备份 | 不删除，不强制覆盖；逐目录切换，不是跨目录原子事务 |
| 原 AI/扩展回执 | 双配置各六个验证图编译，0 警告/0 错误；原索引备份核验通过 | 原生产者重建并签发，不将旧回执改签为新源码 |
| 新测试运行目录 | 138 默认 + 10 可选树，共 3790 文件；另补捕获副本内 Debug 支持两树、182 文件 | 全部新建，正式安装未替换 |
| 托管依赖预检 | 每配置 141 个直接托管入口存在；58 个独立宿主声明依赖 0 缺件、0 未解析 RID；原四组包上下文校验通过 | 文件/元数据核验，不证明实际宿主启动或完整运行闭包 |

当前权威活动输入：`out/verification/m8-7/b3-input-cutover-first/active-inputs.json`，SHA `4A1A4699BEC220BDF0D9F4DC1B1AFAF8BA77160897C7E261ED0E781E9D788043`。共享配置已经由旧 Release 切换为 **Debug**；捕获副本的 `out/bin` 与 `out/managed` 也为 Debug。不能直接运行依赖共享 Release 支持的测试。B2 六个包索引未再改动；本次原工具更新两个 AI 编译索引并生成两个扩展回执代次，旧索引、备份和历史失败均保留。

**B3 尚未完成：** `b3-progress-second/canonical-runtime-inventory.json` 列出工作区中 10 个仍属旧代次的运行目录、410 个文件：Editor.App、Player.App、Player.Tests、Gameplay.UiFixture、Shader.Cook 的 Debug/Release。它们与当前构建不一致，尚未覆盖。另两个 `Ncma.AI.Tests` 目录已通过本次原可选构建回执切换；不得用默认构建替代它们。

下一步先独立备份、核验并可恢复地切换上述精确 10 个目录，再核对 CodeGen 离线还原、Python 与间接运行依赖、原 PS5.1 延后名单，生成完整新冻结后才进入统一测试。旧完整冻结已有明确的输入/索引变化，不能声称未变或覆盖原记录。

收尾审计重查新运行目录、活动输入、947 文件的两份旧证据、正式 151 文件与 journal；正式 EXE `379AA113...`、journal `F5BDC19D...` 未变，全部会话结束。第一次收尾脚本误把仅适用于 `out` 的路径校验器用于 `managed`，在只读检查时拒绝，原脚本及失败记录保留于 `b3-progress-first`；第二份报告使用精确 managed 边界和原文件校验，不修改产品校验器。没有实际 Editor/Player/Python/模型执行、部署、提交或推送。`runtimeReady=false`、`testsExecuted=0`、`stageAccepted=false`；M8.6、实际 apphost、人工、长稳与 E5-D 仍独立待验收。

### B2 历史交付：原生、产品候选、独立模块与 SDK 准备完成

同一捕获 `b69a0d52`，本次未修改产品源码。总记录 `out/verification/m8-7/b2-completion-first/result.json`，SHA `88305ACF2BB2274AC0B2F37F76490922CFA7152FC87649BE93377C3B0E3442BD`。

| 准备范围 | Debug | Release |
| --- | --- | --- |
| 离线发布/模块依赖 | 原 10+2 个任务，回执重新打开核验通过 | 原 10+2 个任务，回执重新打开核验通过 |
| 模块验证图编译 | 0 警告/0 错误 | 0 警告/0 错误 |
| 原生构建及 13 产品候选生成 | 265 步完成、485.19 秒，未检出编译警告/错误 | 265 步完成、480.47 秒，未检出编译警告/错误 |
| 独立模块客户端 | 22 文件，4.39 秒 | 22 文件，4.12 秒 |
| SDK 声明准备 | 0 警告/0 错误，95.92 秒 | 0 警告/0 错误，88.49 秒 |

耗时仅是本次构建/准备记录，不是引擎性能测量。SDK 复用原入口生成 16 字段声明并只读观察工具链、MCP 与 harness；各自 1297 个依赖文件的回执重开通过，未执行 SDK 链功能测试或 PS5.1。

实际候选代次：

- 产品 Debug：`out/package/m2-7/Debug/cdb908a78edb415ca5212d59df2af0f0`；Release：`out/package/m2-7/Release/87b87166c46f4e49b109308a9d127948`。
- 模块 Debug：`out/package/modules/Debug/44b00fa8d51e4951a91b7ce72cdaf1b7/client`；Release：`out/package/modules/Release/7cee904c9e7f4fef9fe67fdb80fdc247/client`。
- SDK Debug：`out/verification/m8-6/sdk-inputs/9cc29651252d4d9584e5668ad5d4834b/inputs.json`；Release：`out/verification/m8-6/sdk-inputs/bd96d41826664658bc26845ddca6bdd2/inputs.json`。沿用原工具目录，不代表恢复 M8.6 测试。

生产者执行前独立备份精确六个包索引；执行后核对原工具的备份及独立备份。默认索引沿用原先校验/备份后写入，AI 与模块索引沿用 `File.Replace`；六文件更新不是跨文件原子事务，不能扩大恢复保证。新 26 候选共 2778 文件、新两个模块共 44 文件已逐集合/大小/SHA 核验，旧 26 候选及两个模块字节保留。源码捕获、离线依赖回执、B1 私有 12 树和 SDK 三类输出/配置均再次核验。

正式 151 文件、EXE `379AA113...`、journal `F5BDC19D...` 未变，14 个固定验证树及 12 个 canonical 托管运行目录未变。所有构建/准备会话已结束；本次没有功能测试、实际 Editor/Player/Python/模型运行、部署或 Git 发布。

**当前不能直接运行整套 CTest：** 六个包索引已更新到 `b69a0d52`，但固定 harness 与原 AI 编译回执仍属 `fe553502`，共享输入仍为 Release。原完整冻结具有预期的六索引差异，不再宣称整份旧冻结“未变”，不得回写旧冻结或把旧回执重签为新源码。原包构建关闭 tests，没有生成新的原生测试夹具；本次也没有重新登记完整 180 项清单。

**下一步 B3：** 准备当前捕获对应的测试清单/原生夹具，列出精确切换目标并按原备份校验流程成套切换固定验证输入和编译回执，补齐运行闭包后才进入阶段末统一测试。PS5.1 的 24 项/配置继续后置；真实 apphost、人工、长稳和 E5-D 门禁保持独立。B2 准备完成不等于整个 B/M8.7 通过，`runtimeReady=false`、`testsExecuted=0`、`stageAccepted=false`。

### 用户最新顺序：PS5.1 延后，M8.7 继续

用户明确要求“PS5.1 测试延后，开始 M8.7 阶段”，覆盖此前暂停 M8.7 的顺序安排。A 准备成果沿用，当前推进 **B1：同源码离线依赖与可选图编译**；PS5.1 原 24 项/配置保持后置、未通过，不再重复已知策略拒绝的入口。M8.6 的旧失败、实际 Editor 环境与其他人工/性能门禁保留，但不阻止无关的独立编译与实现准备。

本次 Debug/Release 各六个可选验证图从 `b69a0d52` 捕获编译，复用原离线依赖工具，缺缓存即失败，不联网补包。输出位于新的私有目录；既有固定测试树、原包索引、正式安装、用户配置与密钥不改。B1 编译不包含 B 的原生/发布包/搬移验收，正式功能测试仍在阶段末统一执行。

### B1 实际交付：双配置离线准备与可选图编译完成

证据：`out/verification/m8-7/b-optional-first/final.json`，SHA `E78CA2EFDBEAD65D275B8900A325E40D467958D89947A5304B6996B7F54911D7`。

| 范围 | Debug | Release |
| --- | --- | --- |
| 原六个可选验证图：AI Services、AI Contracts、Extensions Services/Player、AI+Extensions Services/Player | 6/6 编译完成，0 警告/0 错误 | 6/6 编译完成，0 警告/0 错误 |
| 编译耗时合计（不含准备/审计，不是性能基准） | 371.30 秒 | 369.62 秒 |
| 私有离线依赖代次 | `cc91aff2ea71462b9b780268f2aff242` | `34ec85f470e14acaaa7cf05625364db8` |
| 编译结果记录 SHA | `25C5D104519FE293866374E380F457664105C7593F98BB617B5771B519084F0E` | `2FC2E1DF823FDE92F9D9BC6FF36EF847F131B45F0A299280C7191573C0A43F93` |

原工具将依赖产物写入 `out/verification/m8-6/verification-dependencies/<代次>`；这是沿用工具的存储位置，不是重用旧输入或把 M8.7 改名成 M8.6。每次准备只用本地缓存，回执绑定同一 `b69a0d52` 捕获和配置；构建使用 `--no-restore`，未启动 PS5.1。

收尾核验重开捕获与两套依赖回执，核对 12 个私有 harness 文件集合；另检查 10 个实际编译 Editor/Player 依赖视图：AI 仅在启用的 Editor 中出现，Player 不带入 AI/测试/Grpc 传输依赖，扩展按开关出现。两配置各两个扩展构建上下文中，Editor/Player 的 `Ncma.Extensions.dll` 与 `Ncma.Extensions.Hosting.dll` 均逐 SHA 相等。这是静态托管依赖检查，不是原生/资源完整运行闭包或真实 EXE 搬移通过。

正式 151 文件集合/字节、journal、14 个固定输入树及八个旧包索引均未变；全部会话已结束。未激活私有输入、未重签原 AI 编译索引、未运行功能测试、未生成新发布包、未部署/提交/推送/调用模型。`testsExecuted=0`、`stageAccepted=false`。

**下一步 B2：** 为同一捕获准备原生、产品发布、独立模块和 SDK 输入；再按原备份核验流程切换完整固定输入，阶段末统一测试。B1 完成不代表整个 B 或 M8.7 验收。

用户要求开始下一阶段，本阶段先启动 **M8.7-A 验收准备**。这不代表 M8.6 已完成，也不把 Find 专项通过替代整阶段验收。B–E 可先整理清单/用例，真实执行受下列前置条件约束；各小阶段的正式功能测试统一在 F 执行，失败保留、修复后按受影响范围重新冻结与验证。

- 当前源码捕获：`b69a0d5224a4412d932e680143b41910`，5035 个输入，source SHA `32DEBF68137E573953ACAE725531721B4B434393657E61D44F59815934FD1BD6`。
- 已有证据仅覆盖该捕获的全 69 托管默认项目 Debug/Release 编译零警告/错误，以及完整 Headless 专项：各主组 90/90、其他 ECS 118/118。原 4096 次 Find、worker 0/2、三回调、严格 0B 与受检区域边界不变。
- 固定整阶段输入仍为 `fe553502`，共享输入当前为 Release。旧完整测试 Debug 144/12、Release 145/11 的结果不改判，不与新专项拼成一个完整通过率。
- Windows PowerShell 5.1 的 24 项/配置在 M8.6 主体工作完成后补测；原清单仍为 180 项/配置，不删除、不换宿主、不放宽超时，不把暂缓算通过。
- 实际 Editor apphost 环境、历史人工验收、原子保存问题及 E5-D 目标性能分别保留。PlayStation 5 主机平台延期与 PowerShell 5.1 无关。

唯一执行工作区为 `F:\NcmaEngineRelease\source`；`F:\NcmaEngine` 只作证据归档。正式安装、用户配置和密钥不在本次修改范围。

## 2. 目标与不做的事情

目标是证明现有 C# 主引擎、ECS/GameObject 门面、C++ 性能插件、可选 AI/Python 专长模块与人工审批工作流能组合交付，而不是继续创建新的通用执行器。

- 复用 `CompositionRegistry`、现有生命周期、领域命令、workflow ledger、精确审批与原构建/部署入口。
- 默认 Editor/Player 无 Python、推理服务或可选扩展的隐性依赖。Player 的可选运行适配按真实产品依赖验收，不因与 AI Editor 同包生成就声称有 AI 能力。
- 本版只验 Windows/DX11；Null 后端用于无图形验证。Vulkan/OpenGL 和其他发布平台不在当前实现范围。
- 不增加任意 shell、DLL 热加载、模型自批、静默下载、自动安装或新兼容旧格式。
- 只从受检捕获副本编译；独立离线依赖准备与原生准备先有匹配回执，再构建。源码有变化必须新捕获，不重签旧结果。

## 3. 分阶段交付

| 小阶段 | 工作与交付 | 进入/完成条件 |
| --- | --- | --- |
| A 验收准备 | 当前源码、产品矩阵、原测试清单、历史证据和缺口表；领域任务设计 | 准备完成与执行就绪分开记；不能用文档关闭 M8.6 |
| B 产品与依赖闭包 | 同源码默认/AI/扩展/组合产品及独立模块客户端；搬移和缺件/篡改用例 | 每配置精确包集合、编译/依赖回执及清单哈希一致；默认路径无可选依赖 |
| C 五类领域闭环 | 场景、动画、UI、资源、托管扩展各一个真实任务的完整验收步骤 | 原始人工审批、原命令与最终产物可追踪；取消/拒绝不产生未授权修改 |
| D 生命周期与失败矩阵 | worker/服务故障、背压、撤销、停止、保留资源与显式恢复 | 不强退非本任务进程，不以隐藏残留或自动重试制造通过 |
| E 测量与长稳准备 | 指标、测量边界、负载/时长确认、日志与终止条件 | 真实负载经确认；性能、功能、人工与目标机结论分开 |
| F 统一测试与交付 | 完整双配置、领域人工验收、长稳/性能、审计；另行授权部署/Git | 未执行/失败/阻断逐项保留，全部必需门禁有同源证据才验收 |

### A：先消除证据代次混淆

1. 重开当前捕获并校验输入字节/配方，核对 live selected source；不以 Git 提交号替代源码内容标识。
2. 核验已有包索引身份，列出每个产品配置、来源与是否匹配当前捕获。旧包仍可作历史证据，不是当前源码交付物。
3. 原 `ctest -N` 与 JSON 清单一起核对：180 项、无重复/禁用/遗漏；原分类器检查工作流宿主、参数和超时。仅点数不证明依赖齐备或测试通过。
4. 以原报告文件集合核对正式安装及 journal，确认准备阶段无修改；输出独立新证据，旧结果不覆盖。
5. 对 M8.6 未关闭项逐项标记：源码匹配产物、PS5.1 后置测试、实际 apphost 环境、人工任务/历史缺陷。不要把所有失败归为环境问题。

### B：产品矩阵与受检搬移

既有每配置 13 个候选产品为基线，不新造排列组合：

| 产品组 | 每配置产品 |
| --- | --- |
| 默认 | Editor；Player Null、DX11、Null+Physics、DX11+Physics（5） |
| AI | Editor AI（1） |
| 扩展 | Editor Extensions；上述四种 Player Extensions（5） |
| AI+扩展构建上下文 | Editor AI Extensions；Player Null AI Extensions 同上下文伙伴（2，后者不含 AI 运行依赖） |
| 独立模块 | 每配置独立 gRPC 客户端包，另行核对 worker/离线 Python 依赖闭包，不计入上述 13 |

沿用 `CapturedBuild.ps1`、`Prepare-PackageDependencies.ps1`、`Prepare-AiVerification.ps1`、`Prepare-ExtensionVerification.ps1`、`Package-M2_7.ps1` 与 `Package-ModuleClient.ps1`。先审查原入口的精确写入目标，使用原备份/核验流程切换固定输入，不直接覆盖。

搬移验证必须执行实际 apphost，不用 `dotnet DLL` 替代失败的 EXE。保留默认产品已知 Python 路径锁定、独立客户端、缺件/篡改/额外文件/错误版本拒绝、插件与资源闭包断言。当前候选为 framework-dependent，不宣称干净目标机或 self-contained 已验收。

### C：真实任务与回执

以下是待执行验收场景，不是已完成的真实模型结果。先用确定性适配器验证协议与命令边界，真实服务/外发/费用与本地模型执行必须按现有连接和人工授权。

| 领域 | 任务 | 必须保留的判据 |
| --- | --- | --- |
| 场景 | 对选定 Entity/GameObject 提出受限组件/属性修改 | 精确对象、revision、完整 diff；提交一次、Undo/Redo；切换文档或用户先修改后旧提案失效 |
| 动画 | 对已有动画图提出合法参数/连线调整 | 端口/类型/循环校验；未审批不改变播放图；实际播放与取消路径分别记录 |
| UI | 修改既有画布布局/样式 | 目标画布与 UI 元素集合精确；视口结果、历史与持久化一致；UI 独立操作界面与 Figma 参考按 [UI 系统设计](UI_SYSTEM_DESIGN.md) 单独验收，不从业务用例通过推断新界面完成 |
| 资源 | 检查引用/导入依赖并提出明确修复 | 缺失/修改源资产与过期代次拒绝；产物依赖闭包；不让模型任意读盘或下载资产 |
| 托管扩展 | 已有示例组件的捕获审查→离线准备→编译→测试 | 编译输入就是批准的捕获字节；Editor/Player 模块一致；测试通过也不自动安装/重启 |

每条关联 request/session/document/revision、审批及命令 ID、before/after、构建输入/产物哈希、测试回执、终态。只采集必要元数据，不记录密钥、未授权提示内容或原始响应体。跨领域操作明确部分成功边界，不伪装成一个可全回滚事务。

### D：故障与生命周期

- 验证无服务、慢响应、超时、取消、队列饱和、重复请求、过期会话、撤销许可、响应格式错误；保留原预算与拒绝码。
- 分别覆盖请求前/执行中/完成后取消、文档切换、关闭过程中回调，验证旧结果不可应用。
- 真实 worker 启动失败、异常退出、人工允许的重新启动与资源关闭，记录精确所属进程；卡住不自动扩大终止权限。
- 外层持有与扩展持有分开呈现；关闭失败不得释放依赖、隐藏残留或自动重复关闭。只在明确批准后按原恢复入口继续。
- 记录每个失败的归属和已到达用例；harness 跑完全部安全可运行 case 汇总，依赖缺失明确未执行，不跳过后宣布全绿。

### E：性能与长稳

在批准的同一负载、机器、配置、预热条件下分别测无模块基线、本地 worker、远程适配器。指标包括：请求/响应字节、成功/失败/取消数、队列深度/背压、端到端 p50/p95/p99、吞吐、CPU、托管分配、内存/句柄/线程与游戏帧影响。

端到端包含排队/序列化/传输/模型/应用；驱动轮询不可命名为纯 RPC。分配明确线程与区间，不把单个 Find 的受检 NoGCRegion 0B 扩展成全引擎稳态 0B。没有样本不得写 0；失败/取消样本分桶并给总数。

长稳时长、真实模型预算和代表性场景待确认后才执行，采用有界日志与停止条件；与现有 E5-D 大世界探索目标机验收独立。不能以四对象夹具、编辑器八帧烟测替代目标游戏性能。

### F：统一验收与交付边界

1. 固定同一源码捕获、依赖/工具链身份和实际产品矩阵。全托管项目（现有 69，最终按实际枚举）与原生双配置编译零警告/错误。
2. 完整清单核对后运行原 CTest、ABI/格式拒绝、MCP、Python inspect、原 M6–M7 图形回归及新增联合场景。新增入口必须显式登记并解释总数变化，不静默削减原 180。
3. **2026-11-15用户延期实际apphost与原24项/配置Windows PowerShell 5.1环境门禁**（包括间接PS5.1的SDK链），暂停自动“F后立即PS5.1”安排。保留原命令/宿主/超时与全部登记，非延期范围独立验证；混合入口不得整组豁免。恢复须用户明确安排及环境/输入就绪，不用PS7/Bypass替代。延期结果不计通过，F可执行范围完成不等于M8.6/M8.7/M8完整验收。
4. 原测试超时不抬高；失败留原日志/JUnit/源与输出，定位修复后新捕获重验，严禁原样重复直到偶然通过。
5. 人工实际客户端、模型外发、目标机、长稳与原子保存等分别结论；自动用例不能代签人工确认。
6. Git 提交推送与正式安装是独立授权动作。安装必须沿原校验、正常关闭、备份、journal、原子替换与恢复流程，不用整条 Build 作为“无部署验证”。

## 4. 本次准备证据与下一动作

准备结果：`out/verification/m8-7/a-readiness-second/result.json`，SHA `6D9E180693515FEAA34173205E11399DC9C277B051147E2ECC39D7B5332E500D`。实际核对结果如下：

- 当前捕获 5035 个输入及配方通过原工具重开校验，选定 live source 与 `32DEBF68` 一致；Find 专项报告身份核验通过。
- 六个固定包索引及两个代次扩展索引身份未变，全部仍属 `fe553502` / source `D8FD5BBD`，匹配当前源码的索引为 **0**。
- 每配置 13 个候选、共 26 个产品清单存在并登记哈希；本次不重验所有候选 payload，不执行候选 EXE，不据此宣布包通过。
- 原 `ctest -N` 与 JSON 每配置 180 项，原分类器校验通过；精确后置名单各 24，其余各 156，均无本次测试执行结果。
- 正式安装精确 151 文件集合/字节与 journal 均未变；本次未重新核对整个历史 368 树冻结，不能扩大结论。

首轮准备脚本错误地从直接 PowerShell 宿主推算后置清单，漏掉间接依赖 PS5.1 的入口；在点数断言处失败，脚本和失败记录保留于 `a-readiness-first/`。第二轮改为核验原冻结与执行计划哈希并使用其精确 24 项名单，未修改测试或原分类器。

准备脚本只使用原输入/清单工具执行只读核对，输出新证据，不提供新的产品 API 或替代验收器。`testsExecuted=0`、`executionReady=false`、`accepted=false`；准备记录完成不等于功能测试通过。

下一执行动作是为当前捕获补齐匹配的可选托管、原生、包与统一测试依赖准备；先核对离线缓存、精确输出路径和原索引更新边界，不回写旧捕获或更改正式安装。实际 apphost 环境未满足前，不重复已知失败的部署预检，也不修改 ACL/MIC/策略来绕过。
