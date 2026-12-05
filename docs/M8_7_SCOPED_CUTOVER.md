# M8.7：固定测试输入切换与原编译回执（2026-11-17）

## 后续进展：当前CodeGen回归已通过

53CA活动输入在后续独立CodeGen Debug2/2、Release2/2测试及最终审计后保持不变；正式151文件/journal、25固定树、8索引和旧备份均未改变。新冻结5C762FFF/最终323BFFA2见[CodeGen与范围报告](M8_7_CODEGEN_SCOPE_AUDIT.md)。共享仍Debug，Release CodeGen独立执行不表示Release共享切换完成。剩余158项候选及24/13两类延期入口未执行；下文固定切换记录继续作为有效基线，不表示整体M8.7验收通过。

## 当前10AC输入：第六批完成

唯一工作区 `F:\NcmaEngineRelease\source`；同一捕获 `74727a1932534a7dad07226d90150daf`、5105文件，source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`。没有修改产品、测试、注册或构建源码。

**23个固定测试目录已可恢复切换；双配置原生产者12个编译图全部0警告/错误。** 这是同源输入与编译回执准备，不是功能/GPU或整阶段验收。正式安装未更新。

### 精确切换与旧输入保留

双配置各6个可选验证目录、各5个canonical项目输出，加共享 `out/managed`，共23目录。5个canonical项目限定为Editor.App、Gameplay.UiFixture、Player.App、Player.Tests、Shader.Cook的bin输出；没有移动源码或工作区根。旧输入E9DD、新输入10AC，共享均为Debug。另2棵历史捕获支持目录保持原样。

先验证精确新旧集合与字节、目录物理身份、路径边界及无重解析点；备份前、dry-run前、执行前三轮均0进程冲突/1357文件独占读通过。这不是无竞态锁证明，每次移动前后仍重新核对身份和完整文件集。

- 旧1357文件独立备份到 `refresh-cutover-first/backup/trees`，新1357文件暂存并逐字节核验。
- 原23目录完整移动到同轮 `retired`，暂存目录再移动到原精确位置；旧目录与独立备份两份均保留。
- 8个索引原字节备份到 `backup/indices`；92条不可覆盖事件核对通过。
- 只用受检原生PowerShell Move-Item，没有删除、Force、合并、权限/标签修改或自动重试；不是23目录的跨文件原子事务。

历史冻结与原保护规则没有重写。仅对精确23目录和2个允许更新的编译索引，将历史字节检查绑定到已核验旧备份；其他冻结文件/树仍按原规则检查。切换前，完整旧live检查和备份绑定检查都已通过；当前活动目录另在每次操作、生产者及终检处独立核验，不以备份校验代替新输入校验。

### 原生产者回执

调用原 `Prepare-AiVerification.ps1` 再 `Prepare-ExtensionVerification.ps1`，顺序Debug、Release；复用已批准verification离线依赖，同一捕获副本、原no-restore与Editor先Player后的约束。没有整条Build捷径、隐式restore或手写回执。

| 配置 | 原生产与复核总耗时 | AI代次 | 扩展代次 |
| --- | ---: | --- | --- |
| Debug | 353.32秒 | 785cd5b6bdf246158a5d06d5317f744d | 37bf4e337652463a91afdac601efd7b6 |
| Release | 357.46秒 | d61c7db74ca84059a3d55e1dca2431c9 | 6e9f3aa482434a39a44f50e96ffb8fbb |

每配置2个AI图＋4个扩展组合图，12份日志全部0警告/错误。重新编译后的完整文件集与切换输入及当前10AC可选图逐字节一致；不是本批重新构建全部69项目，也没有执行测试用例。

仅两个AI编译索引由原File.Replace更新：Debug `C41BF0E4`→`AFBCDF02`，Release `46E5F4AE`→`18EC6CB4`；完整hash在结果记录中。原生产者previous-receipt与本轮独立备份均匹配旧字节，其余6个包/模块索引未变。当前8/8索引同源10AC；新扩展回执使用新代次，历史回执不覆盖。

### 终检、边界与证据

终检重新打开4份原依赖上下文，核对12份编译日志、23活动目录、新旧文件与物理身份、8索引转换和92事件；独立Python环境/输入回执及4外部文件重开核验，但未启动worker。前序准备152生成树/CodeGen3087文件、原生完整树、当前和历史候选/图/模块/SDK/失败证据保持。

正式151文件不变，EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`；安装仍source8BB。没有正式部署、Git提交/推送、真实模型或密钥访问。

辅助文件首次合并保存超过Windows命令行长度，codex进程未启动、补丁未应用，也未执行备份/移动/编译；改用较小Add File补丁后成功。`helper-write-failure.txt`保留并绑定到最终记录，不改写历史失败。目录移动和原编译生产过程没有失败。

证据根：`out/verification/m8-7/refresh-cutover-first`。

| 证据 | SHA256 |
| --- | --- |
| readonly-plan.json | EC5AE6312DCF404264E5DD06C8A5EDFB9B733F288D3149327515136FD3F89A5D |
| plan.json | E454C1DEEF6EB898F5EAA9002A9C076E80CF9EEFD96CB65869197526500A28C9 |
| backup-verified.json | F62585A53A11CC782EE78CD0AAE86BF2846F9F41FBC9015AF8B3E5CBDEF1381A |
| guard-check.json | D767E6702DC0996254D1895E18509B8915BF93498C18D1FBD0D50C3A2E5812EB |
| dry-run.json | 26C6BAE89CC2AC34684BF26B99499D43AE52FAAA8388E9E972D4679C33475E2F |
| activate-result.json | 419F8491AF549E86306C9471434B6ABFAE4C34C71B9C1BD5D2B8EDBEC84B6A81 |
| active-inputs.json | 53CA886366D2BA46749409A1E05DEE12BC318C60BE2E47FD9C6B20381036AB9F |
| final-audit.json | C82C09E3EEDE257757C85E2B82D50C28DE796930B711B8A1517C380F3A95022B |

终检 `failure=null`、`outsideApprovedTargetsUnchanged=true`。新53CA活动检查点保存23当前目录＋2历史支持、旧备份/目录身份、索引转换及证据指纹，并引用DA4C准备、D8FBC原生记录；完整新增后原生树继续由F351记录保护。**后续不能原样调用旧428B/2E7的“23固定目录/2编译索引不变”检查，应使用新活动检查点并保留所有历史字节证据。**

### 下一步

核对当前197项合格执行范围与间接调用，最终装配CodeGen离线执行环境，准备新参考/输出路径及完整冻结；先Debug配套共享支持回归，Release前再独立受检切换共享支持。当前共享Debug，Release快照未激活；`fixedActivated=true`，`testsExecuted=0`、`runtimeReady/stageAccepted=false`。

本批未执行功能/GPU/SDK链、实际Editor/Player、PS5.1、worker/模型；延期、人工/E5-D/长稳不计通过，M8.7/M8未整体验收，不进入M9。

## 历史：E9DD固定切换（2026-11-16）

> 后续：原CodeGen合同已完成双配置4/4，输入冻结/终检通过；当前2E7活动检查点及正式安装不变。间接调用审计另发现四处隔离缺口，整体回归尚未就绪，须先补齐后重新准备同源输入。[最新结果](M8_7_CODEGEN_SCOPE_AUDIT.md)。下文为切换批次原记录。

## 本批结果

唯一工作区 `F:\NcmaEngineRelease\source`，沿用捕获 `c9887754ab284416989730d1756e6c19`、source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`、manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。产品、测试、注册和构建源码未变。

已按此前明确授权完成23个固定测试目录的可恢复切换，双配置原生产者的12个编译图全部0警告/0错误，并生成真实同源回执。**这不是功能回归、整阶段验收或正式安装更新。** 正式151文件和部署journal始终未变。

## 精确范围与旧输入保留

23目录为双配置各6个可选验证输入、各5个canonical运行输入，加 `out/managed` 共享目录。旧源为63ed捕获、共享Release；新输入为E9DD捕获，共享首先切到Debug。每配置的5个canonical项目明确限定为Editor.App、Gameplay.UiFixture、Player.App、Player.Tests、Shader.Cook的bin输出，不移动源码目录或工作区根。

先核对完整新旧文件集、路径边界、无重解析点的物理目录身份及进程占用；备份、dry-run、执行前三轮分别记录0目标进程冲突、1357文件独占读检查通过。此检查不是无竞态锁保证；每次移动前后仍核对身份和完整文件集。

- 旧1357文件完整独立备份到 `out/verification/m8-7/scoped-cutover-first/backup/trees`。
- 原23目录完整移动并保留在同轮 `retired` 下，再将暂存的新1357文件移动到精确原位置。
- 8个索引原字节单独备份到同轮 `backup/indices`。
- 每目录4条不可覆盖事件，共92条；原目录身份和两份旧文件集复核通过。

只使用原受检Move-Item，无删除、Force、合并、权限/完整性标签修改或自动重试。每对移动分别验证，**不是23目录/8索引的跨文件原子事务**。没有发生移动失败；旧数据可用于后续独立受检恢复，未触发自动回滚。

原保护范围中的另外2棵历史捕获支持目录未切换；“23目录切换成功”不能写成25棵目录全部换源。当前与历史捕获支持分开登记。

## 原生产者回执

切换后顺序运行原 `Prepare-AiVerification.ps1` 与 `Prepare-ExtensionVerification.ps1`，使用同一捕获和既有verification离线回执。保持原无隐式restore合同、Editor先Player后及相同输出上下文；没有手工生成或重标编译回执。

| 配置 | 六图生产与复核耗时 | AI回执代次 | 扩展回执代次 |
| --- | ---: | --- | --- |
| Debug | 268.72秒 | 1d1b80aa66d24ffa9b98b06312e65c62 | 601082f5435243c698001d9b760107cc |
| Release | 266.42秒 | f76831050d534d108ac9755f7fd30732 | 9ad46f05a431449aad0a5e26a1c6a7b8 |

每配置2个AI图＋4个扩展组合图，全部日志0警告/0错误。重新编译后的文件集与已切换输入及此前可选产物逐字节一致；不是本轮重新构建所有69项目。

只有两个AI编译索引由原生产者File.Replace更新，其余6个包/模块索引未变。每个旧AI索引同时保留原生产者previous-receipt与本轮独立备份，均与旧hash一致。

- Debug：`5E653D692717048B98D3FC929426D05B948181F2245C81D5C5BC31E0CD3CB902` → `C41BF0E45FB0D8B65963739260BC2E13CDC2021BB8695E9B11F2E39D6E15C0D8`。
- Release：`D1A5AC0E5CF9F9A53003ACE10CF4338A1D5D7C39B86FB14A82AACA0D8DDC2095` → `46E5F4AEEB49DFD8ECC54D7630FF8AAD7F29FC8F37B4011A545137C09BE8FBC6`。

新扩展回执是独立新文件，不覆盖历史代次。所有回执仍为compile-only、testsExecuted=false，不提供部署或人工审批权限。

## 终检与当前检查点

本批终检重新打开4份原依赖上下文、核对12份编译日志、当前目录与两套旧文件保留、8索引精确变化和92条事件；独立Python环境/输入重新核验但未启动worker。授权目标以外的正式安装、2棵历史支持、候选/可选图、all69/分区、原生、模块/SDK及第五批152新目录/CodeGen输入均复核保持。

当前8/8包、模块、AI编译索引均同源E9DD；23个固定输入已切换，共享为Debug。Release共享快照已准备但尚未激活；新全量冻结和最终CodeGen执行器环境绑定尚未建立。

**后续使用本批 `active-inputs.json`（2E7C2589）作为当前固定目录/索引基线。** 它保留当前23目录、2棵历史支持、旧目录/备份身份及文件清单，并引用第五批B6CCD679准备检查点和53C9791B原生审计。D747及更早“固定目录/编译索引未变”的断言已经成为历史，不得未适配就重跑。旧记录不改写、不重盖为当前结果。

证据根：`out/verification/m8-7/scoped-cutover-first`。

- 只读计划 SHA `6AD0FAF874017FCA17B56BE96B85B7115DA03AD9F392949818BF17C3476838AF`。
- 执行计划 SHA `83F0F8BA90EA1686CD623EE3BC4FAF310A9C1A951BAF3908469C99DDC9E587AF`。
- 备份核验 SHA `3C34C80CA1BA109921D62B8412473CDC4878DCD2D4D0DAA5017C9107BEB72B88`；dry-run SHA `A8BF75A5DFE0900908AB064C0F97153054A8D936188147EEC04457ADDA55ADED`。
- 切换结果 SHA `891F2D2BB2BD06C6E621601F5598335E6D58A364C4B7DE04F470EC125A7014BF`。
- 活动检查点 SHA `2E7C2589A61AF87922C0C0D7D059DB29AE666E1C4ABFE221272FCF43716510BD`。
- 最终审计 SHA `D807BF001AF99A0C45F14504231FCC29D22CA359629A9162295444E69EE229DC`：failure=null、outsideApprovedTargetsUnchanged=true。

正式EXE仍 `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，journal仍 `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`，安装source8BB未变。

## 下一步

核对当前192项中的合格执行范围与间接依赖，在原执行器中绑定CodeGen离线环境，使用新的参考/输出位置建立完整冻结；先以Debug配套共享支持回归，Release执行前再独立受检切换对应共享支持。保留所有原断言与超时，不因依赖缺失跳过后宣称通过。

本批未执行功能/GPU/SDK链、实际Editor/Player、模型、Python worker或PS5.1测试；无正式部署、提交、推送。两类环境门禁继续延期，人工/E5-D/长稳独立未验收。runtimeReady/stageAccepted仍false，M8.7/M8未整体通过，不进入M9。
