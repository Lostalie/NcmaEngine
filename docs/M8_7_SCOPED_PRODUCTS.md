# M8.7：同源候选包与可选测试图、10AC刷新（2026-11-16）

## 最新：10AC输入刷新第二批完成

唯一工作区仍是 `F:\NcmaEngineRelease\source`。保持capture `74727a1932534a7dad07226d90150daf`、5105源码文件、source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4` 不变。本批未修改产品、测试、注册或构建源码，未重标旧回执。

复用并重开上一批refresh-inputs-first的8份离线回执。原Package-M2_7在匹配的VS2022/MSVC14.44开发环境中执行捕获源码原生构建、`--no-restore`托管编译/发布和原Shader Cook；不调用整条Build.ps1/Build.bat。可选验证图使用独立verification上下文与原任务/参数，没有调用会切换固定目录的准备入口。没有联网、读取AI配置/密钥、启动Editor/Player实际EXE、Python worker或模型。

### 26个候选产品

| 配置 | 新候选代次 | 产品数 | 完整文件数 | 原流程耗时 |
| --- | --- | ---: | ---: | ---: |
| Debug | 8cbad7cc6e9c4532bbe0a4f44108c6ce | 13 | 1389 | 465.35秒 |
| Release | 26175bf86af54f4592375fa1b3ea9e10 | 13 | 1389 | 423.83秒 |

产品根为`out/package/m2-7/<配置>/<代次>`。每配置包括默认Editor、Null/DX11/物理Player共5种，AI Editor 1种，扩展5种，以及AI＋扩展Editor/同上下文Player 2种。全部manifest的配置、source/capture、完整文件集及依赖边界校验通过，production/manualAcceptance仍false。

原生两配置各265/265步骤完成，无编译/链接诊断；配置明确`NCMA_BUILD_TESTS=OFF`、`NCMA_BUILD_MANAGED=OFF`。这些原生产物只供候选使用，不代表原生测试或DX11功能/GPU验收通过；Shader Cook的构建工具执行也不替代功能测试。

### 12个可选验证图

| 原任务 | Debug秒 | Release秒 | 结果 |
| --- | ---: | ---: | --- |
| verify-ai / Editor.Services.Tests | 99.13 | 90.09 | 均0警告/0错误 |
| verify-contracts / AI.Tests | 76.05 | 68.86 | 均0警告/0错误 |
| verify-extensions / Editor.Services.Tests | 96.95 | 84.58 | 均0警告/0错误 |
| verify-extensions / Player.Tests | 11.14 | 9.56 | 均0警告/0错误 |
| verify-ai-extensions / Editor.Services.Tests | 95.91 | 85.41 | 均0警告/0错误 |
| verify-ai-extensions / Player.Tests | 11.13 | 9.90 | 均0警告/0错误 |

Editor在同一上下文先构建，配对Player随后构建；保留原增量边界，避免不同上下文PDB差异产生错误归因。每配置6个harness、3个实际Editor程序集、2个实际Player程序集，共22棵产物树。候选与验证图中的配对Ncma.Extensions.dll/Ncma.Extensions.Hosting.dll逐字节一致，Player未引入AI/Editor/Grpc依赖。这里“实际程序集”仅指构建产物，不表示宿主进程已启动。

### 精确4个包索引转换

以下4个索引先通过原保护/身份与hash核验，再独立CreateNew备份；原生产者又保存previous-default/previous-ai备份，最终两套备份均与旧字节一致：

- `out/verification/m2-7/Debug/packages.json`
- `out/verification/m2-7/Release/packages.json`
- `out/verification/m8-4/Debug/packages.json`
- `out/verification/m8-4/Release/packages.json`

保留原默认索引“备份后写入”、AI索引File.Replace流程，没有生产者修改或强制覆盖；这不是跨4文件原子事务。Debug包完整结束后才构建Release包，避免并发配置索引转换相互混淆。独立备份位于`out/verification/m8-7/refresh-products-first/*.before.json`。

旧7987冻结中只有上述4个精确独立文件允许转换，原冻结本身不改。其余494棵树及独立文件继续逐项校验；4个旧索引的hash/大小转由已核验独立备份保护，当前新值由受检转换记录核验。另2个模块客户端索引和2个AI编译索引未变，仍属于E9DD；固定25树（23活动＋2历史）和共享Debug也未切换。正式151文件、58历史候选、907B控制编译图及5292全69双配置产物和8份离线租约均保持完整。

**新输入检查点C072E4EA是后续索引预期。** 当前4/8索引绑定10AC，其余4和固定输入E9DD、正式安装8BB；runtimeReady/fixedActivated/stageAccepted仍false。不能混源直接全测，也不能未经适配重新调用旧“8索引全部不变”保护；只能按新记录精确重绑这4处，其他保护不减少。

### 证据与下一步

证据根：`out/verification/m8-7/refresh-products-first`。

| 记录 | SHA256 |
| --- | --- |
| baseline.json | CAF8EE019D9883F5F066306F360A5A8C4C27574BF8B1C2937847D4BC111B3BBB |
| optional-result.json | 626ED889789AE2E3B45B77CBF1B180A98A705E61B68CB99D9D8DC6272E7A4DDD |
| final.json | 03DF775FFF5A42DE42F39086D085232DA1EFB75AF09CFB168DEF4A3C4A5821E6 |
| current-inputs.json | C072E4EA323E3AB9D3954ADAF2A322C294E525EEBCB8400BAB2BD929575872FF |

终检failure=null、protectedUnchanged=true（精确4个授权索引转换除外），26新候选/22图输出/全部原离线租约复核通过。正式EXE SHA仍`F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，DLL仍`E03AF7A64F9782AEFE424D175B4E8C1D64878B660C98DFF794918F0FF4694106`，journal仍`6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

下一步复核并使用10AC modules/sdk准备回执，生成模块客户端与SDK输入声明；继续原生tests-ON、实际197项清单和运行/Python/CodeGen绑定，再受检固定/共享切换、新冻结及合格范围双配置回归。本批没有功能/GPU测试或CTest点数重跑，未恢复PS5.1/完整apphost门禁，人工/模型/E5D/长稳未验收；没有正式部署、提交或推送，不宣布M8.7/M8整体通过，不进入M9。

## 以下为E9DD候选及检查点历史

> 后续进展：第三批已受检更新精确2个模块客户端索引，并生成同源双配置SDK声明。本文第二批E904检查点及4/8同源计数保留为历史；当前为6/8同源，后续使用D74701FE检查点，不可未适配就调用旧全部索引不变保护。正式安装与固定输入仍未改变。[第三批结果](M8_7_SCOPED_MODULE_SDK.md)。

## 本批结论

在唯一工作区 `F:\NcmaEngineRelease\source`，复用捕获 `c9887754ab284416989730d1756e6c19`（5103文件）、source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`、manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。未修改产品、测试、注册或构建源码，未重新捕获/重标输入。

双配置完整候选包和12个可选测试图已构建并核验；**这是编译与输入准备，不是功能测试或安装验收**。正式EXE/固定测试输入保持不变；精确4个包索引按原生产流程更新，旧索引独立备份及生产者备份均逐字节核验。

## 26个候选产品

先重开上批8份离线依赖回执，再调用原 `Package-M2_7.ps1`，使用捕获副本的新原生输出和原离线参数；托管构建/发布均无隐式restore。原Shader Cook作为构建工具执行，没有启动Editor/Player实际EXE、测试、Python worker或模型。未调用整条Build.ps1/Build.bat。

| 配置 | 候选代次 | 产品数 | 文件数 | 原生产流程耗时 |
| --- | --- | ---: | ---: | ---: |
| Debug | 94cd6c5aaa624279aab309bf00432525 | 13 | 1389 | 460.26秒 |
| Release | bdf08585cc084fe0a2da87a56da42045 | 13 | 1389 | 453.87秒 |

各代根为 `out/package/m2-7/<配置>/<代次>`。每配置13产品＝默认5（Editor、Null/DX11 Player及两类物理Player）＋AI Editor 1＋扩展5＋AI/扩展组合Editor及同上下文Player 2。每个manifest的配置、源码/捕获、完整文件集及依赖边界均核验；production/manualAcceptance仍false。

两个新原生构建均完成265/265步骤，编译诊断检查通过；本次配置是 `NCMA_BUILD_TESTS=OFF`、`NCMA_BUILD_MANAGED=OFF`，只提供候选所需原生产品。**原生tests-ON图尚未构建，不能从265步成功推断原生测试通过。**

## 12个可选测试图

复用同一捕获的双配置verification离线准备回执，保留原6任务及参数；AI/契约/Editor图使用no-restore/no-incremental，配对Player在同一输出上下文随后构建，避免把不同构建根的PDB差异误判成组件漂移。没有调用会复制到固定运行目录的Prepare-AiVerification/Prepare-ExtensionVerification入口。

| 原任务 | Debug（秒） | Release（秒） | 编译结果 |
| --- | ---: | ---: | --- |
| verify-ai / Editor.Services.Tests | 91.86 | 83.90 | 0警告/0错误 |
| verify-contracts / AI.Tests | 75.61 | 68.26 | 0警告/0错误 |
| verify-extensions / Editor.Services.Tests | 96.67 | 118.10 | 0警告/0错误 |
| verify-extensions / Player.Tests | 11.06 | 15.25 | 0警告/0错误 |
| verify-ai-extensions / Editor.Services.Tests | 96.22 | 96.88 | 0警告/0错误 |
| verify-ai-extensions / Player.Tests | 10.84 | 10.93 | 0警告/0错误 |

每配置保存6个harness＋3个实际Editor＋2个实际Player输出清单，共22棵产物树。实际宿主依赖由原校验函数检查；扩展及组合Editor/Player的 `Ncma.Extensions.dll` 与 `Ncma.Extensions.Hosting.dll` 在同一上下文逐字节一致，候选包对应配对也通过。Player没有因与AI Editor配对而引入AI/编辑器/Grpc依赖。此处“实际宿主”是构建的宿主程序集，不表示进程已运行。

## 索引变更及保护边界

本轮精确更新以下4个已有索引：

- `out/verification/m2-7/Debug/packages.json`
- `out/verification/m2-7/Release/packages.json`
- `out/verification/m8-4/Debug/packages.json`
- `out/verification/m8-4/Release/packages.json`

全部先枚举/校验精确目标，再以CreateNew独立保存原字节；原生产者又分别保存previous-default/previous-ai备份，终检比对两套备份及前后hash。独立备份在 `out/verification/m8-7/scoped-products-first/*.before.json`。这是原生产流程的4个独立索引变化，**不是跨4文件原子事务**；默认索引沿用原备份后写入，AI索引沿用原File.Replace，没有改生产者或降低部署约束。

其余2个模块客户端索引＋2个AI编译回执未改。正式151文件/journal、25固定运行/支持树、32个历史候选、上批all69双配置产物及之前Player/Rendering分区产物全部核验未改。新的26个候选、22棵可选图产物树与8份原离线回执也在终检中复核。源码未改，正式仍source8BB，EXE F60240AE、DLL E03AF7A6。

当前8索引中，4个包索引已绑定E9DD；其余4个及固定输入仍未完成同源切换。新 `current-inputs.json` 仅记录当前输入状态，明确fixedActivated/runtimeReady/stageAccepted=false；不能据此执行混源全量回归。**后续不得直接调用旧“8索引全部不变”保护函数：正式安装检查点435804C1仍有效，但索引预期须采用本轮受检转换。**

## 可复核证据

证据根：`out/verification/m8-7/scoped-products-first`。

- `baseline.json` SHA `C3C5D6BDDFABF30D0F35630B7009C13F490E46B0FD6C314637B1E81E451146C6`。
- `Debug/result.json` SHA `658B5D61358C544352B4806840659B3F852AE12A962493CB33D56D89D68AF38F`。
- `Release/result.json` SHA `C8624A79CA9CA676981BA258D074F96995A72E3468A1C90606B249E3361484C1`。
- `optional-result.json` SHA `569736BFB621CCA138011E9F795C2AB245116E91725F50550C4D29AC393C8101`。
- `final.json` SHA `2C450CD3B1A86C1E4109D9585B02AE955A7011BEF2D97D6144C4D684DF43B407`：failure=null、保护核验通过、4个索引转换、26个新候选、22棵图产物树。
- `current-inputs.json` SHA `E904CBCBA5C38E98535C5A0FC03CC99E995CC5BDB311927737AE93D5F06FCDFA`：包含全部当前索引hash、固定树/正式文件、新旧候选及可选图字节清单。

所有本轮构建/核验进程均正常结束，未强制终止或修改安全策略。没有部署、提交或推送，没有重新解释历史失败或延期门禁。

## 下一步

复核尚未消费的modules/sdk准备回执，完成同源模块客户端与SDK声明；再完成原生tests-ON、运行支持及独立Python/CodeGen闭包。之后才备份核验并切换固定输入，使用新参考/输出位置形成冻结，执行合格非延期范围和10个混合入口的保留断言。

当前完整功能/GPU回归仍未运行；原24项PS5.1与完整实际apphost门禁继续延期，人工/模型/E5-D/长稳仍独立未验收。M8.7/M8未整体通过，不进入M9。
