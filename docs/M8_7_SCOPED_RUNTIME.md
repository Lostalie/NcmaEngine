# M8.7：托管运行绑定与CodeGen离线输入（2026-11-17）

> 后续（2026-11-17）：当前10AC第六批已完成23固定目录及两个原AI编译索引切换，双配置12图0警告/错误。固定输入/索引基线改用53CA8863，同时保留本批DA4C4304准备检查点；本页“固定目录/索引未变”仅指第五批结束时。共享Debug，Release尚未激活，功能回归尚未运行。[最新切换记录](M8_7_SCOPED_CUTOVER.md)。

## 历史10AC输入：第五批完成

唯一工作区为 `F:\NcmaEngineRelease\source`。继续使用捕获 `74727a1932534a7dad07226d90150daf`、5105文件，source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`。没有修改产品/测试/注册/构建源码，没有重新编译或重标历史回执。

**本批只完成运行输入准备、离线还原和文件审计；不代表功能回归、实际宿主加载或M8.7整体验收。** 正式安装、固定测试目录和8个索引未改动。下面的E9DD记录保留为历史，不用作当前10AC验收。

### 运行目录与声明依赖

沿用原受检CreateNew复制，事先确认精确目标不存在，逐项核对源/目标集合与字节；没有覆盖、删除或合并旧树。

- 69项目双配置138个默认输出，加10个可选AI/扩展harness目录，共148树3790文件；来源为当前已核验all69及可选图产物。
- 双配置各197项注册（180原项＋17补充），完整命令/属性/原超时未变；各158个直接托管入口文件存在。原157处缺失DLL引用、28个唯一路径现均为0。
- 新共享快照各37文件，捕获生成支持 `source/out/bin` 为Debug默认145文件、`source/out/managed` 为Debug37文件，共256支持文件。仅准备快照，不切换canonical固定目录或激活Release共享支持。
- 原生构建树原Debug650/Release414文件与每配置15个原生EXEhash保持；只增加计划内10棵可选harness子树，没有通过排除整目录来忽略其他变化。

58个宿主的deps/runtimeconfig声明检查：runtime/native/resources缺失0、未解析RID 0；4个默认/AI包上下文通过原manifest和捕获绑定校验。两配置默认候选的43项渲染资源与正式资源逐字节相同。`dotnet --list-runtimes`仅用于清点框架，未启动Editor/Player或测试宿主；这些检查不证明实际加载或完整传递闭包，`fullRuntimeClosureVerified=false`。

独立Python原环境/输入回执和4个外部worker文件再次核验；没有运行解释器、worker或模型，捕获中的Python源码项仍为0，不将外部文件冒称为引擎捕获。

### CodeGen本地输入

复用当前Debug package依赖回执，复制17个已核验nupkg到新私有feed；清空其他源及fallback，Debug/Release使用独立私有缓存。每配置仅执行5个Restore任务：clean、runtime-leak、publish-leak、Ncma.Editor.App、Ncma.Player.App，合计10个成功。实际project.assets的128条项目绑定及两缓存34个归档均核验；归档SHA256和SHA512元数据一致，无联网、编译、发布或合同测试。

原 `BuildContractTests.cs` SHA `52B15E118EF8CBA4A905C31106EF0374E21C4345EEF864C3B31DE8E34BD704B5`，未改测试断言。双配置各2条原CodeGen命令、全部属性、准确harness hash、离线环境及缓存清单形成 `codegen/test-environment-bindings.json`，但 `actualTestLauncherBound=false`。需在固定切换和新冻结后装配真实执行器，不能把还原成功当作两项合同通过，也不使用旧E9DD的4/4替代当前测试。

197项中除2条CodeGen外的195项只是注册余数，不是已批准的回归范围。PS5.1等延期维持原状态；必须重新审计间接调用后选择合格入口，不将缺依赖、环境延期或未执行记PASS。

### 新检查点与保护

本批152棵生成树共4046文件（148运行目录＋2共享快照＋2捕获支持），CodeGen完整输入目录3087文件，已纳入新的 `prepared-inputs.json`。它引用428B42CE当前索引/产品检查点及D8FBC202原生审计；文档后审计还记录精确新增后的完整原生构建树。未来必须同时保护这些新输入，不能只使用旧428B或A5EB，也不能原样重跑绑定前“157处缺失”的历史预期。

正式151文件、EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`、journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`、25固定树、8索引、当前及历史候选/编译图/模块/SDK/回执均核验未改。原8份离线依赖lease再次重开，源集仍10AC。当前仍6/8索引10AC、2个AI编译索引和固定输入E9DD、共享Debug、正式安装8BB；旧失败和历史记录不改判。

证据根：`out/verification/m8-7/refresh-runtime-first`。

| 证据 | SHA256 |
| --- | --- |
| baseline.json | DA47B86BF09FD208906A14504E3F49E6D4A7CE1D446EAEA9FC27B9F92ADF1794 |
| staging-plan.json | 611EB71C4632B6AD81B742D5352A61E82C625429CA484B693D17F19B176CC309 |
| staging-result.json | AA1EE58CD4D76526DA7D80A40975BCDF072E0B4962F98786B7455F417973A19F |
| runtime-audit.json | 4B2B3C79B99A30FEDD1447CF9A5F6EBDE4C0030C819C40847235D19572CDA68F |
| codegen/audit.json | A457F1D4A3A8C33FACF20BC2E2D6D97984B464DA6B2E2FCFA9199802CB03F79C |
| CodeGen绑定计划 | 4B7890C96BA2E2E2CFBB3CE25300AEF6E67E4FDB2EDC3C2109EFDFCA53D0E960 |
| prepared-inputs.json | DA4C4304718619D15A4E702EFDC5797A4B7BE8D33F0B8C97910EC1B4B85ED448 |
| final.json | EC915DED84A4059AAFDB96AF561B0E93F9E95CF65C4E1C6A6DC7BDDAE8159C1E |

终检 `failure=null`、`protectedUnchanged=true`；`testsExecuted=0`，`compileExecuted=false`，`fullRuntimeClosureVerified/runtimeReady/fixedActivated/stageAccepted=false`。没有正式部署、Git写入、真实模型或密钥访问。

### 下一步

列出精确固定切换目标与原编译回执/索引，完整备份并核验后按原可恢复流程切换；重新核对原生产者回执与配对共享支持，准备新参考/输出位置和冻结。随后将CodeGen环境绑定最终执行器，按最新非延期范围统一回归。实际Editor/Player、PS5.1、SDK链、worker/模型、功能/GPU本批均未执行；延期、人工/E5-D/长稳保持独立，不宣布M8.7/M8通过，不进入M9。

## 历史：E9DD输入（2026-11-16）

> 后续进度：第六批已完成23固定目录切换及两个原AI编译索引更新，双配置12个编译图0警告/错误。当前固定目录/索引基线改用2E7C2589，并保留本批B6CCD679准备检查点；下文“固定目录/索引未变”仅描述第五批结束时状态。共享支持现为Debug，Release仍需配对切换；功能测试尚未开始。[最新切换记录](M8_7_SCOPED_CUTOVER.md)。

## 本批结论

继续在唯一工作区 `F:\NcmaEngineRelease\source`，使用同一捕获 `c9887754ab284416989730d1756e6c19`、source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`、manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。未修改产品、测试、注册或构建源码，未重新捕获或重标旧回执。

已补齐上批每配置28个直接托管DLL路径缺口，完成新测试运行目录、共享资源及CodeGen离线输入准备。**这是输入绑定与文件审计，不是功能回归、实际宿主加载或整阶段验收。** 正式安装、固定运行目录及8个索引均未改动。

## 运行绑定

沿用原受检复制流程，所有目标先确认不存在、路径及文件集合合法，再用CreateNew复制，逐项核对字节；没有覆盖、删除或合并旧目录。只写捕获副本的生成输出目录及本轮独立原生测试输出，不修改捕获清单中的源码文件。

- 全部69项目双配置共138个生成目录，加10个可选AI/扩展宿主目录，合计148目录、3790文件。
- 双配置各192项注册及完整命令/属性保持原样，各153个直接托管入口均存在。
- 原152处缺失直接DLL参数引用/28个唯一路径，双配置均降为0；旧缺失清单及旧审计保留为绑定前证据。

生成计划及精确源/目标文件清单位于 `out/verification/m8-7/scoped-runtime-first/staging-plan.json`。默认产物来自此前all69同源编译，可选产物来自已核验可选图；没有重新编译或用不同来源替换宿主。

## 共享支持与声明依赖审计

新建Debug、Release各37文件的共享快照。捕获副本的 `source/out/bin` 与 `source/out/managed` 仅准备Debug支持，共145＋37文件；连同两份快照，本批支持复制256文件。Release快照已准备，但捕获共享支持尚未切换为Release。两配置默认候选中的43项渲染资源与正式资源字节一致，仅说明资源一致，不是代码或运行等价。

独立检查58个宿主目录的deps/runtimeconfig声明，runtime/native/resources文件缺失0、未解析RID目标0；4个默认/AI包上下文通过原manifest及捕获绑定校验。dotnet只执行 `--list-runtimes` 清点声明框架，不启动测试宿主。未验证实际加载、传递进程行为或新固定编译回执，因此 `fullRuntimeClosureVerified=false`、`runtimeReady=false`。

原生根输出另登记文件清单，原生三棵运行目录及192项清单未变。独立Python环境/输入回执及4个外部worker文件再次重开核验；没有运行解释器、worker或模型，也不将外部Python计入引擎源码捕获。

## CodeGen离线准备

复用已核验Debug package依赖回执，复制17个原始nupkg到本批独立只读来源。显式清空其他源及fallback，采用Debug/Release分别隔离的私有包缓存；实际project.assets中的来源、配置、缓存和输出路径逐项核验，没有联网下载。

每配置5个Restore-only任务：clean、runtime-leak、publish-leak、Ncma.Editor.App、Ncma.Player.App，合计10任务全部exit0。clean/leak夹具只用于还原依赖形状，没有运行预期失败构建或发布。实际记录128个项目还原绑定、双缓存共34个包归档，原始SHA256及还原SHA512元数据均核验；CodeGen输入目录完整清单3087文件。

保留原 `NcmaCodeGenTests.BuildContracts` / `PublishContracts` 命令与属性，双配置生成原命令、准确宿主hash、离线环境和包清单的绑定计划 `codegen/test-environment-bindings.json`。**尚未把环境装入最终测试执行器，也未运行两项合同测试**：`actualTestLauncherBound=false`。最终执行须在固定输入切换/新冻结后按原入口装配；不使用旧156项选择或原阶段通过结论替代当前非延期范围审核。

## 检查点与保护范围

所有本批进程正常结束。正式151文件/journal、25固定树、58既有候选、22可选图、原all69/分区/原生输出、模块/SDK、8索引均复核未变。旧失败和旧清单不改判。

本批生成152棵目录（148绑定＋2共享快照＋2捕获支持），共4046文件；另登记CodeGen完整3087文件。新的 `prepared-inputs.json` 保存这些文件清单、证据hash，并引用D747索引基线和53C原生审计。**后续须使用本批B6CCD679准备检查点保护新目录；D747/53C单独不足以覆盖本批新文件。旧原生审计里“152缺失”的预期已经成为历史，不能在绑定完成后原样重跑该缺失比较。**

证据根：`out/verification/m8-7/scoped-runtime-first`。

- `staging-plan.json` SHA `2F8CAFF71E53CAAE29AA97D3499FD08864977699196D5C5780984449F201A75E`。
- `staging-result.json` SHA `45FA521DEBEB969960492B92B7270996BDE62F55FCDA29A9651146BAD7080F79`。
- `runtime-audit.json` SHA `E013A7E52793B05FB4F0083F7A96FE0FFC4FC1AE89E399CD1319191E2C38070E`。
- `codegen/audit.json` SHA `8D67955D2FE9112A47A82E25BB6DE88905496F9CAA163CA99118BD9B77C74B19`。
- CodeGen绑定计划 SHA `9CA0D5DA0E3605E7801E54EB91B0958ACF236FC7A6F4FDE52AC5D5EF02C93563`。
- `prepared-inputs.json` SHA `B6CCD6799F270D6DD4BE033E502BD53BE80DF3A88CAF7A551CC47699E9FA27F0`。
- `final.json` SHA `43102B8BF97FB0FD10826371BDD00F74F84A8701120290B9DCBA49FC454CED38`：failure=null、protectedUnchanged=true。

## 下一步

列出固定输入及原编译回执/索引的精确切换目标，完整备份并核验后按原可恢复流程切换；核对双配置共享支持与原生产者回执，再准备新参考/输出位置和全量冻结。在受检执行器中绑定CodeGen离线环境，按最新非延期范围统一测试。

当前6/8索引同源E9DD，2个AI编译索引及固定63edRelease输入尚未切换；正式安装仍source8BB。未执行功能/GPU/SDK链、PS5.1、真实apphost、模型或worker；无部署、提交、推送。延期门禁、人工/E5-D/长稳独立保留，M8.7/M8未整体通过，不进入M9。
