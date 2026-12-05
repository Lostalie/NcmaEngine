# M8.7：同源原生测试目标与197项清单、10AC刷新（2026-11-16）

## 最新：10AC输入刷新第四批完成

唯一工作区为 `F:\NcmaEngineRelease\source`。保持capture `74727a1932534a7dad07226d90150daf`、5105源码文件、source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`、manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4` 不变。无产品、测试、注册或构建源码修改，无回执重标。

双配置原生tests-ON构建及实际清单核验完成；**这是编译和输入审计，不是功能/GPU测试通过，也不是整阶段验收。** 正式151文件、部署journal、固定测试输入和当前8索引均未改变。

| 配置 | 原生构建 | 编译/链接诊断 | 实际CTest清单 | 运行产物树 | 原生测试EXE指纹 |
| --- | --- | --- | --- | --- | --- |
| Debug | 322步／102.90秒 | 0警告/错误 | 197＝180原项＋17补充 | 3树／56文件 | 15项 |
| Release | 322步／98.51秒 | 0警告/错误 | 197＝180原项＋17补充 | 3树／22文件 | 15项 |

成功输出位于`out/verification/m8-7/refresh-native-second/inventory-Debug`、`inventory-Release`。三棵运行树为bin、m2/plugins、m2/fixtures；15个原生测试EXE另外逐文件登记hash，没有运行这些EXE。当前8索引仍为6个10AC／2个AI编译E9DD，固定输入E9DD、共享Debug、正式安装8BB。

### 原配方与精确注册核验

原b3-native配方只显式重绑当前capture/manifest、独立输出、Git路径及第三批SDK输入声明/宿主，开启`NCMA_BUILD_M87_SCOPED_TESTS=ON`。TESTS、MANAGED、VERIFY_MODULE_WORKER保持ON；后两者用于注册入口，不代表执行托管全仓构建或Python worker。

原vcvars64初始化MSVC14.44.35207 x64，先检查Ninja all完整dry-run没有dotnet、pwsh、powershell、整条Build或安装/部署命令，再执行原生all、parallel=4。没有使用整条Build.ps1/Build.bat。AnimationKernel/GLFW原运行副本逐字节一致。

真实`ctest -N`及JSON双配置各197项，均无missing-executable警告。180原项的完整命令/属性与原b3-native清单按精确绑定核对；17补充项与同源scoped-gaps-third清单核对，原超时、依赖、fixture、禁用状态未放宽。原分类器确认180原项及显式输入已配置；这不证明所有运行依赖就绪。

唯一补充参数差异是`NcmaModuleTests.NoPythonProducts.NonApphost`：旧configure-only参考没有提供Python环境，本次原配方明确提供已核验环境。辅助核验只允许在原7参数的确切位置插入`--python-environment`、精确环境路径及receipt SHA，变为10参数；同时独立断言只把选择器恢复后，与已核验的原`NcmaModuleTests.NoPythonProducts`完整命令逐项一致。其余16补充项仍执行原精确比较，不通过剥离参数或忽略差异来验收。

### 首次失败及修正范围

首次`refresh-native-first`的Debug构建322步成功（103.37秒），但辅助清单核验漏掉上述原可选Python参数，在该补充入口处拒绝；Release未开始，未执行测试。首次`native-result.json` SHA `5628EC6BE0F0560EDA72CF6F690E85145D5E6BFBDE976B075E99FBF16607FCE5`保持失败。完整671文件清单保存在第二轮`prior-failure.json`，SHA `CB14FA26F5B1C986AB6A459CB5437C2D22EE8676FF68983570CE5B3B5F36B29E`，重跑前后均核验未变。

只修正新辅助脚本的参数适配，产品/测试/注册代码和断言未变；第二轮使用全新目录重新构建两配置，不改写首次日志/产物。另外一次Audit调用早于构建进程最后的保护扫描结束，因native-result.json尚未生成而拒绝，未写审计结果/运行测试；记录在`audit-prerequisite-failure.json`（SHA `3569505B8ECA8148190EEBE369D3B921D0E36F058D8D4B96CD70018F48CAE073`）。等待原构建进程正常exit0后，原终检入口成功执行。两次辅助入口失败不改判为通过。

### 尚缺运行绑定

**每配置157处直接DLL参数引用仍缺失，涉及28个唯一路径：23个捕获managed路径＋5个新原生输出下的可选宿主路径。** 对应产物已在同源all69/可选图/模块独立目录构建，尚未按原注册路径绑定。精确清单为`missing-direct-inputs-Debug.json`、`missing-direct-inputs-Release.json`。

这些是尚未完成的准备工作，不能把缺依赖的入口跳过后宣布通过。清点仅覆盖直接DLL/EXE/PS1参数，不是完整传递依赖闭包。此批没有复制或切换固定目录，没有运行任何功能、GPU或SDK链测试。

### 独立Python与保护状态

重开原Python环境`65e54d5107ee4418b9b409b148a210e3`及原输入lease，receipt `B17D3FCC356D237B554A984C2ADD9E6558D5C68516F1045779F50B3581EF0108`、input receipt `907417F875655C64B21DF2356EAD7370B134AE7D234C6F46BCCABEA975A05A7D`；另外4个外部worker/探针/锁文件与准备副本精确一致。引擎capture包含0个python成员，因此只声明独立来源一致，未启动解释器/worker或下载依赖。

终检`failure=null`、`protectedUnchanged=true`。正式151文件/EXE F60240AE/journal6FD35018、固定25树、8索引、58历史＋26当前候选、22可选图、all69/控制图、模块/SDK和原冻结其他输入保持不变。旧7987的4包＋2模块索引仍按已核验备份记录保护，本轮无新索引变化。

当前索引基线仍为第三批428B42CE，新原生输出需另加本批D8FBC202审计、products/native-executables清单及文档后完整构建树快照；不能仅凭428B声称新目录已保护。后续运行绑定只能按精确新增目录清单扩展，保留本轮原生文件；不得覆盖原证据或把有意新增目录误当作旧产物被改写。

### 证据与下一步

成功证据根：`out/verification/m8-7/refresh-native-second`。

| 记录 | SHA256 |
| --- | --- |
| baseline.json | E6D49551196471408994BFE456E856465588A0F0843D7B304B29175DB762F64D |
| native-result.json | 1E13DB3CEE51B55BA21E3E4E4A4A6CEE9616EAF0324635724238DD003B71DF43 |
| input-audit.json | D8FBC202C0DDEE12EE8869BB8A953E0ECF7CBEFF71F249E788ED31F446E8A187 |
| inventory-Debug.json | 260C81DC79D14A9A0A09A88141C86E1D43ACEDB4F3552AC9BF385A6D31F3973C |
| inventory-Release.json | 153A172A7FF4CD10BE01C7C36B68106A758D35639A14FD7F13A432C9953B6AF0 |

下一步补齐每配置28个直接托管路径及传递运行依赖、CodeGen离线/执行绑定；之后受检固定/共享切换、新参考输出与冻结，再运行合格范围双配置回归。原PS5.1、完整apphost、人工/模型/E5D/长稳延期门禁不自动恢复。本批testsExecuted=0、fixedActivated/runtimeReady/stageAccepted=false，无正式部署/提交/推送，不宣布M8.7/M8整体通过，不进入M9。

## 以下为E9DD原生构建与192项清单历史

> 后续进展：第五批已通过只新建复制补齐每配置28个托管DLL路径，152处缺失引用现为0；CodeGen离线输入准备完成但未执行测试。本文保留绑定前缺失状态及原生证据，不能原样重跑旧审计中的“152缺失”比较。新目录须另用B6CCD679准备检查点保护；正式及固定输入未改。[第五批结果](M8_7_SCOPED_RUNTIME.md)。

## 本批结果

唯一工作区 `F:\NcmaEngineRelease\source`，沿用捕获 `c9887754ab284416989730d1756e6c19`（5103文件）、source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`、manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。没有修改产品、测试、注册或构建源码，没有新捕获或重标回执。

双配置原生tests-ON构建和清单核验完成，**不是功能测试通过或整阶段验收**。正式151文件、部署journal、固定测试输入及当前8索引均未改变。

| 配置 | 原生构建 | 编译/链接诊断 | CTest清单 | 已清点运行产物 |
| --- | ---: | --- | ---: | ---: |
| Debug | 322步，103.87秒 | 0警告/错误 | 192＝180原项＋12补充 | 3树/56文件 |
| Release | 322步，99.02秒 | 0警告/错误 | 192＝180原项＋12补充 | 3树/22文件 |

输出分别为 `out/verification/m8-7/scoped-native-first/inventory-Debug`、`inventory-Release`。三个运行产物树是bin、m2/plugins、m2/fixtures；文件数不是整个构建目录或所有中间产物数量。

## 构建与注册边界

保留原b3-native配方，只显式重绑捕获、manifest、独立输出、Git路径及本轮SDK声明/宿主，增加 `NCMA_BUILD_M87_SCOPED_TESTS=ON`。保持TESTS、MANAGED、VERIFY_MODULE_WORKER为ON；后两者用于注册原入口，不代表执行托管全仓构建或Python worker。

先通过原vcvars64初始化MSVC14.44.35207 x64，再检查Ninja all的完整dry-run；未出现dotnet、pwsh、powershell、整条Build、安装或部署命令。实际构建只执行原生all目标，parallel=4；没有运行Build.ps1/Build.bat。原AnimationKernel/GLFW运行副本字节一致。

真实 `ctest -N` 和JSON清单双配置均192，均无missing-executable警告。原180项与已固定历史清单逐项比较完整命令、属性，只允许上述精确路径重绑；原超时、依赖、fixture及禁用状态未放宽。12项补充入口与同源render-partition-third的192项清单逐项核对命令及完整属性；没有替换或禁用任何原入口。原分类器确认180原项及显式输入声明已配置。

## 仍缺的运行绑定

**每配置仍有152处直接DLL参数缺失，涉及28个唯一路径。** 其中23个是捕获源码下的默认managed运行目录，5个是本次原生输出下的可选AI/扩展宿主目录。对应构建产物已在此前独立all69、可选图及模块目录准备，但尚未按原测试合同绑定到注册路径。

因此，CTest找到dotnet/native可执行文件、192项点数正确及原生构建成功，都不代表托管DLL参数、传递运行依赖或完整测试可以执行。本批未复制、切换这些目录；保留精确缺失项文件 `missing-direct-inputs-Debug.json`、`missing-direct-inputs-Release.json`。这份清点只覆盖直接DLL/EXE/PS1参数，不是完整依赖闭包。

## 独立Python与SDK声明

重开原Python环境 `65e54d5107ee4418b9b409b148a210e3`，receipt `B17D3FCC356D237B554A984C2ADD9E6558D5C68516F1045779F50B3581EF0108`，input receipt `907417F875655C64B21DF2356EAD7370B134AE7D234C6F46BCCABEA975A05A7D`。原环境及输入lease通过；另外持有并比对当前4个外部worker/探针/锁文件与准备副本，保持精确字节。

引擎捕获不包含python目录，因此只声明独立Python来源一致，不将其冒充引擎捕获成员。没有启动解释器、worker、模型或网络下载；只读依赖检查不是Python功能验收。

原生注册使用第三批新Debug/Release SDK输入声明及85文件宿主，核对声明/receipt/hash和宿主路径。没有运行SDK链、MCP服务、模型或Editor/Player实际EXE。

## 终检与后续检查点

正式151文件/journal、25固定树、58既有候选、22可选图、all69及分区输出、上批原生运行输出、当前及历史模块/SDK产物、8索引全部复核未变。新原生运行产物三树/配置及构建日志、dry-run、清单再次核验；构建和审计进程正常结束，无失败改判或证据覆盖。

索引/产品基线仍为第三批 `current-inputs.json` SHA `D74701FE11D15F484232036E173A0116F9B3ACD31C02382A3E893D453689AE31`。本批新原生输出另外使用下列审计与products文件保护；D747自身不包含新原生目录，不应据其单独宣称新目录已受检。6/8索引同源E9DD、2个AI编译索引仍旧源，固定输入仍63edRelease，正式安装仍source8BB。

证据根：`out/verification/m8-7/scoped-native-first`。

- `baseline.json` SHA `B8AAB2224C007A2A4C8F84E7A4ED93F4D75EA361B080A438234A003D393C95FA`。
- `native-result.json` SHA `EB6DD18CCE3E76770022A09FE845DA5A90AF7316ADE34923950FEE060DC865FD`。
- `input-audit.json` SHA `53C9791B870F71A9F8641686C7D1808CA84E19860DBA3117D115A5E14F64B7E3`：failure=null，protectedUnchanged=true。
- Debug清单 SHA `309EF034A314B1476F64CDF4D954EFB00C2AD1401BAB7F21324D800909B2205B`；Release清单 SHA `481DE70FC1FC21D62C9B1AECD4FE2E4A894F7CA03DA0CA22C98737567F1ADA20`。
- Debug运行产物清单 SHA `4334228C3C15DA9DCB19A76C5F56D9C0F7302982E2BCAB56B8475C0E80DD1909`；Release SHA `892DBC68C7B6A4482AAEA6C2A73B59A4E1139E206672FA71B330CE439B77DACF`。

## 下一步

补齐28个直接托管路径/配置的受检运行绑定及传递依赖，完成CodeGen离线依赖与执行绑定；复用独立Python输入时仍须重新开lease核对。之后按已有授权精确备份、切换固定输入/原回执，使用新的参考与输出位置冻结，再执行合格非延期范围及10个混合入口的保留断言。

本批testsExecuted=0，fixedActivated/runtimeReady/stageAccepted=false；没有部署、提交或推送。原24项PS5.1、完整实际apphost门禁继续延期，人工/模型/E5-D/长稳仍独立未验收。M8.7/M8未整体通过，不进入M9。
