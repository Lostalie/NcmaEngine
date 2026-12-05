# M8.7：同源模块客户端与 SDK 输入声明

## 当前129E：SDK输入已准备，整链未执行（2026-12-01 批次）

唯一工作区F:\NcmaEngineRelease\source；当前捕获d55c8a0869454284b3b5b12acd965ffe，5116文件，source129E8C2F01C5F979C92EA3FC36EB9F04F895F6DC4DB2A552CBE290F54C36D704，manifest6C9D75F61EDC31E3E819F9E66D17DA978C21D19F15D30712B9611E36A5184CEF。当前模块发布及迁移客户端已独立通过，见M8_7_IMPLEMENTATION_PLAN中的模块检查点；本文旧10AC／E9DD均为历史，不得当作当前输入。

原Scope sdk在既有封闭本地feed中各准备一个extensions Services.Tests完整依赖图，再以原Prepare-WorkflowSdkInputs从捕获副本构建，无隐式restore、无Build.ps1／Build.bat总入口。

| 配置 | 新依赖准备代次 | 新SDK输入代次 | 原编译耗时 | 编译结果 |
| --- | --- | --- | ---: | --- |
| Debug | e10e368045f9408f9d2f23993ef381eb | f5520e60433544d1962c0e177549f60c | 86.45秒 | 0警告／0错误 |
| Release | a315c787f0f24a2f97d23e17f4c1cc7d | e97dfbb0433c4eb3940927571abd52ff | 86.66秒 | 0警告／0错误 |

依赖根为out/verification/m8-6/sdk-dependencies/代次；输入根为out/verification/m8-6/sdk-inputs/代次。原准备观察分支输出16字段，不增加审批字段。每配置核对3组产物完整路径／大小／SHA集合、85个harness文件、7个MCP文件，以及7个选定原生工具指纹；实际Ncma运行时程序集配置逐项验证。选定MSVC14.44.35207、Windows SDK10.0.26100.0，dotnet和Git执行文件指纹固定。

**输入观察不是SDK任务链验收。** 只观察选定工具文件和离线缓存目录，未证明整个SDK／缓存闭包，也没有启动SDK工作流、原生编译、模型或原Editor／Player功能入口。testsExecuted、sdkChainExecuted、installationAuthorized、executionAuthorized保持false。

### 辅助失败与接续

Debug原生产者已经成功，但辅助脚本序列化空文本输出时失败。原build-result.json（88A28D4BB29AD0C6AAEF16A794B24CA1A33988BA05EED15C82997CB8C0AF10A3）和Debug/build-output.json的0字节原件保留，不改判。BuildRecovery首先验证Debug原生产者回执、完整产物与编译日志，随后只构建Release；未重跑Debug构建／还原／观察。Release辅助记录改用包含lines数组的对象，允许无文本而不修改产品写入器。

### 当前引用与保留边界

证据根：out/verification/m8-7/sdk-current-first。

| 记录 | SHA256 |
| --- | --- |
| preparation-result.json | 19D7B16AADF339DF425C34A43D6DA7147065280AE4775FF6EFCB8FD917258BF2 |
| build-recovery-result.json | 7025E63BD885E5E6AE46C76183ECEC410708DFCE1CB631D8B526031C698C39E7 |
| Debug原输入声明 | 67EA28381F94CEF503AD6310F02CE3EF1614DEBF06F57E4182DD674B425C609D |
| Release原输入声明 | 706FD2F6964D838A3F68C7DBE5407D38FF6575592F2CAB5C4217BC7B35B0D989 |
| Debug原生产者回执 | 4CC043A953534BDA4D643334EC0F6B24CA3AD4BF5D115D2FDC1F762DFE37AC01 |
| Release原生产者回执 | 43E373D6F9CEDCBB423A821D9CCCFEDFC5619CE36197A18F817CF0E1C4582F74 |

接续报告failure=null／protected=true。构建完成时完整重查23个历史SDK准备树和21个旧输入声明树，保持文件集／字节／目录身份不变；两类目录只各增加本批2个新代次。清理归档、上一轮模块证据、固定／私有输入、8索引、候选及正式151文件／journal保持不变。没有部署、提交或推送。

active-sdk-inputs.json记录两份当前声明／harness／依赖回执及原失败引用，post-documentation.json记录新产物与文档核验；历史树的全量复核引用构建报告，不声称文档核验再次执行全量历史哈希。后续仍使用CheckModuleProtected，并核对本批声明与回执，不能直接使用以下旧10AC／E9DD检查点，也不能把已归档缓存视作活准备。

验收矩阵仅新增currentSdkInputPreparation；原计数仍为101通过／24项必须通过的PS5.1阻塞／72项未验收。下一步为剩余3个非PS5.1工作流宿主入口；SDK整链仍需要原PowerShell5.1环境，不换宿主、不跳过、不借输入准备宣告功能通过。

## 历史：10AC输入刷新第三批完成（2026-11-16）

唯一工作区为 `F:\NcmaEngineRelease\source`。保持capture `74727a1932534a7dad07226d90150daf`、5105源码文件、source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4` 不变。本批无产品、测试、注册或构建源码修改，没有重标旧回执。

复用refresh-inputs-first原modules/sdk离线准备回执，使用捕获副本及原参数、`--no-restore`构建；没有重新restore、联网或调用整条Build.ps1/Build.bat。已完成双配置模块客户端和SDK输入声明，**这是编译及输入准备，不是模块通信、SDK工作流或功能验收。**

### 模块客户端

| 配置 | 新客户端代次 | 文件数 | harness构建 | 原发布流程 |
| --- | --- | ---: | ---: | ---: |
| Debug | d62aeeae0bca4e35aed38ce4ebaf4848 | 22 | 8.25秒 | 4.49秒 |
| Release | de5f8e9716b14287a695bf240415f587 | 22 | 8.19秒 | 4.35秒 |

产物路径为`out/package/modules/<配置>/<代次>/client`。两次Grpc测试依赖图构建均0警告/错误，输出各14文件；未运行测试。原Package-ModuleClient严格核验7个DLL集合、NuGet归档锁及实际runtime字节、完整manifest/source/capture绑定，未安装解释器、启动worker或接入默认Editor/Player。

仅以下两个索引先独立CreateNew备份，再由原File.Replace流程更新；原生产者previous备份与独立备份均逐字节核验。旧客户端包保留，没有删除或强制覆盖，亦不是跨两文件原子事务：

- `out/verification/m8-2/Debug/client-package.json`
- `out/verification/m8-2/Release/client-package.json`

独立备份位于`out/verification/m8-7/refresh-module-sdk-first/<配置>/client-package.before.json`。另外6个索引未变；当前6/8索引绑定10AC，两个AI编译回执仍E9DD。

### SDK输入声明

| 配置 | 新声明代次 | 原流程耗时 | 编译结果 |
| --- | --- | ---: | --- |
| Debug | 22fbd8c5d72840debb4684030139a8e6 | 88.85秒 | 0警告/0错误 |
| Release | 81f388cfd3504f43a83bcddd6df43d1d | 88.68秒 | 0警告/0错误 |

声明根为`out/verification/m8-6/sdk-inputs/<代次>`。原Prepare-WorkflowSdkInputs构建后，仅执行原harness的`--workflow-sdk-prepare-inputs`观察分支；该分支位于测试分派之前。每配置保留原16字段，绑定3组产物、85个harness文件、7个MCP文件及7个选定原生工具文件；dotnet/Git及原生工具文件已重新hash核验。没有执行实际Editor/Player、SDK任务链、模型或Python worker，也不声称完整SDK安装/离线缓存闭包已验收。

四次依赖图构建全部0警告/错误。四份modules/sdk原离线租约在准备和终检重开核验；六份历史SDK声明及其产物、两个旧客户端与备份保持不变。

### 保护边界与新检查点

最终核验`failure=null`、`protectedUnchanged=true`。正式151文件、journal、固定25树（23活动＋2历史）、58历史候选、26个当前候选、22棵可选图，以及907B控制图、5292全69构建与旧冻结其他输入均未改变。旧7987冻结仅按已记录的4个包索引＋本批2个模块索引转换，旧字节由已核验备份保护；其余494棵树/独立文件继续原逐项核验，不修改旧冻结或放宽产品校验。

**后续使用新current-inputs检查点428B42CE**，结合本批baseline、前批C072/CAF8/03DF、原7987/907B/5292链。不能直接重跑仍期待两个旧模块索引不变的检查。当前固定输入仍E9DD、共享Debug，正式安装仍8BB；`fixedActivated/runtimeReady/stageAccepted=false`，不能混源直接全测。

证据根：`out/verification/m8-7/refresh-module-sdk-first`。

| 记录 | SHA256 |
| --- | --- |
| baseline.json | AEB9BFD7EB690375559106B0F48EA6A95A97A071AF7D94FA932F2A21A0C3C5E6 |
| module-result.json | 42E1EB84F12044AFBE0133D234429D48720D16A3B5EF8DCE94CB09E0D7B3805A |
| sdk/sdk-result.json | D52A44D532D9873C987C173B6165C3378B0EEAFF5B4769B3AEC9E21B51F0FC5F |
| final.json | 787241AC9DAD8844B6CB524BACE30497E22AE8C1DE188BCEBE1705ECA510B387 |
| current-inputs.json | 428B42CE354102D3ECA9AEAAFE8784EFAFF6A0A243AB350BB91C4F82E2756039 |

正式EXE SHA仍`F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，DLL仍`E03AF7A64F9782AEFE424D175B4E8C1D64878B660C98DFF794918F0FF4694106`，journal仍`6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。未读取AI配置或密钥，无部署、提交或推送。

下一步：当前10AC原生tests-ON构建、实际197项清单核对及独立Python输入复核，再补运行/CodeGen绑定、受检固定/共享切换与新冻结，最后执行合格范围双配置回归。本批没有功能/GPU测试或CTest点数重跑，不恢复PS5.1/完整apphost延期门禁；人工/模型/E5D/长稳仍未验收，不宣布M8.7/M8整体通过，不进入M9。

## 以下为E9DD第三批及后续进展历史

> 后续进展：第四批已完成双配置原生tests-ON构建及192项清单核验，独立Python输入重新核对；尚缺运行绑定/CodeGen准备。本文D747仍是当前索引基线，新原生目录另由53C9791B审计及products清单保护；未执行功能回归。[第四批结果](M8_7_SCOPED_NATIVE.md)。

## 本批结果

继续在唯一工作区 `F:\NcmaEngineRelease\source`，复用同一捕获 `c9887754ab284416989730d1756e6c19`（5103文件），source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`，manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。没有修改产品、测试、注册或构建源码，没有重新捕获或重标回执。

已生成并核验双配置模块客户端包与SDK输入声明。原生tests-ON、固定运行支持切换及完整功能回归仍未完成；本批是输入准备，**不等于模块通信/SDK工作流/功能测试通过**。

## 模块客户端

直接复用第一批modules离线回执，重新打开验证，不重复restore、不联网下载。先编译原Grpc测试宿主（不运行），再调用原 `Package-ModuleClient.ps1` 发布实际可选库，保持默认Editor/Player无Grpc/Python依赖。

| 配置 | 测试宿主编译 | 客户端发布 | 产品代次 | 文件 |
| --- | ---: | ---: | --- | ---: |
| Debug | 9.46秒 | 5.27秒 | 566e1a4217464095a970f72708d0e112 | 22 |
| Release | 9.25秒 | 4.92秒 | fe9f165edae846d2966bab9630a44393 | 22 |

宿主双配置均0警告/0错误，每个宿主保留14文件清单。客户端根为 `out/package/modules/<配置>/<代次>/client`。原发布者核对精确7个运行DLL、NuGet锁文件/原始nupkg SHA512和实际运行资产SHA256，保存原依赖通知文件；最终对22文件完整集合、manifest、配置、捕获/源码及离线依赖绑定再次核验。没有安装解释器、执行Python worker、调用推理服务或把可选客户端部署到默认产品。

仅更新 `out/verification/m8-2/Debug/client-package.json` 与对应Release索引。更新前分别核对精确目标，以CreateNew保存独立原字节；原生产者使用File.Replace另存 `client-<新代次>.previous.json`。两套备份及旧客户端包全文件集均核验一致。两个索引各自更新，不是跨文件原子事务；未改原发布者。

## SDK输入声明

复用第一批sdk离线回执，通过原 `Prepare-WorkflowSdkInputs.ps1` 构建扩展验证宿主，并运行其原有 `--workflow-sdk-prepare-inputs` 分支。该分支在测试派发之前，只观察输入并写入声明，不执行SDK任务、外部工具、MCP服务、Editor/Player实际EXE或功能用例。

| 配置 | 编译耗时 | 含观察准备 | SDK输入代次 |
| --- | ---: | ---: | --- |
| Debug | 92.99秒 | 97.21秒 | 4c4d2cd8802c4d8bbaf7c4411ccab00f |
| Release | 85.31秒 | 89.24秒 | a0a99eadf6394812a3e798bc011927d9 |

两次编译均0警告/0错误。输入根为 `out/verification/m8-6/sdk-inputs/<代次>`，保留原16字段声明及实际hash，没有添加授权字段。每配置核对3类产品（Editor.Services.Tests、Editor.Mcp、Gameplay.Sample）、85个宿主文件、7个MCP文件，以及选定的7个原生工具执行文件指纹；dotnet与Git可执行文件另行核验。选定MSVC14.44.35207/Windows SDK10.0.26100.0，Git明确使用 `C:\Program Files\Git\bin\git.exe`。

这些是选定文件的观察，不代表完整SDK/离线缓存闭包或工具链实际执行。原字段 `testsExecuted`、`sdkChainExecuted`、`installationAuthorized`、`executionAuthorized` 均false；没有修改ACL/MIC/策略、使用Bypass或更换宿主来制造通过。

## 终检与当前基线

复用原严格模块/SDK审计逻辑，终检两个新客户端及宿主文件集、四份已使用的modules/sdk离线回执、两份SDK声明/观察记录/编译日志、产品字节和选定工具指纹，核对精确两个索引转换。所有本轮构建与观察进程均正常结束；没有重试或改判历史失败。

保留并核验：正式151文件/journal、25固定运行/支持树、58个既有候选、22棵可选图产物、all69及分区产物、上批原生运行输出、2个旧客户端包、4份历史SDK声明及产物。上批4个包索引和2个AI编译索引未变。

现有8索引中，4个引擎包索引＋2个客户端索引已同源E9DD；2个AI编译索引和固定测试输入仍未切换，仍不能启动混源全量回归。新 `current-inputs.json` 记录全部当前索引、新客户端/SDK以及旧输入清单，仍明确fixedActivated/runtimeReady/stageAccepted=false。**后续使用本批D74701FE检查点；旧E904CBCB中两个客户端索引的预期已被本批受检转换替代，不能未适配就调用旧索引保护函数。** 正式安装435804C1基线继续有效，正式仍source8BB、EXE F60240AE、DLL E03AF7A6。

证据根：`out/verification/m8-7/scoped-module-sdk-first`。

- `baseline.json` SHA `04405096B590C95838E27D513F8A4F591E6BFAD6A45FAEA5F880E8D8C54DF0D3`。
- `module-result.json` SHA `0EF76207DF13C6847FF39197E50C5F70E5F7E99623970B5FF45B6B973F7A9D35`。
- `sdk/sdk-result.json` SHA `6348F31D546E2D46EDFDAA68F91A3E019A2E47E217469B1C2A559425700BF3AB`。
- `final.json` SHA `F7D6951417C69639C381AA56F94E64F5E4004604DA6D0EBD8CF92F31E555300B`：failure=null、保护核验通过。
- `current-inputs.json` SHA `D74701FE11D15F484232036E173A0116F9B3ACD31C02382A3E893D453689AE31`。

## 下一步

使用新客户端/SDK声明和既有同源候选，准备原生tests-ON双配置及精确CTest注册，再补运行支持、独立Python/CodeGen闭包。随后备份核验并切换固定输入、使用新参考/输出位置冻结，才执行合格非延期范围与10个混合入口的保留断言。

本批没有功能/GPU测试、部署、提交或推送。原24项PS5.1、完整实际apphost门禁继续延期，人工/模型/E5-D/长稳仍独立未验收；M8.7/M8未整体通过，不进入M9。
