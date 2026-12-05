# M8.7：非延期回归输入准备与10AC刷新（2026-11-16）

## 最新：10AC完整输入刷新第一批完成

四处隔离缺口修复后，沿用同一个新捕获 `74727a1932534a7dad07226d90150daf`，5105源码文件；source `10AC17A5C5B2EA69DB6439EE77CE0092BE0D87739290794791ACC60D7F9F3076`，manifest `A1E83F7896BD9C477F838BF79CCFE16DA51B38E9AA65BD72C9DEB6792DF5EBA4`。本批没有改动产品、测试、注册或构建源码，没有新建或重标捕获。

唯一构建/验证工作区为 `F:\NcmaEngineRelease\source`，新证据根为 `out/verification/m8-7/refresh-inputs-first`。正式安装、固定输入和既有索引未切换，没有运行完整Build.ps1/Build.bat、实际Editor/Player、Python worker、PS5.1、模型或功能测试。

### 全69项目双配置构建

从捕获清单显式枚举69个托管csproj并加入独立AllManaged.sln，不仅构建根解决方案已有成员。所有编译来源都是捕获副本，原捕获参数/只读持有保留。复用此前复制核验的22个本地nupkg，明确清空其他源和fallback；每配置私有缓存，离线restore后`--no-restore --no-incremental`编译，warnings-as-errors，关闭共享构建服务器。没有联网、忽略缺包或调整签名检查。

| 配置 | 项目数 | 编译耗时 | 含准备及产物登记 | 警告/错误 | 产物文件 |
| --- | ---: | ---: | ---: | --- | ---: |
| Debug | 69 | 169.37秒 | 177.13秒 | 0 / 0 | 1508 |
| Release | 69 | 158.80秒 | 166.29秒 | 0 / 0 | 1508 |

两套完整bin文件集和69个项目输出目录已独立复核；默认Editor/Player的deps没有AI、Editor.Modules、Extensions、测试或Grpc可选依赖泄漏。这是默认编译图，不是可选宿主组合、原生构建、候选发布或运行验收。实际SDK9.0.315已登记version/SDK/runtime列表及工具hash，未新增SDK钉死要求，不代表SDK8或全外部工具链兼容验收。

### 8份新的10AC离线回执

全托管构建与离线准备使用独立输出并行执行。准备过程仍调用原`Prepare-PackageDependencies.ps1`，没有自造第二套准备或授权流程。

| Scope | 每配置任务数 | Debug | Release |
| --- | ---: | ---: | ---: |
| package | 10 | 26.83秒 | 27.86秒 |
| verification | 6 | 22.70秒 | 22.37秒 |
| modules | 2 | 10.18秒 | 10.67秒 |
| sdk | 1 | 9.84秒 | 9.62秒 |

共8份回执、38个任务；每份在生成后及最后再次经原`Open-OfflinePackageDependencies`核验源码捕获/配置/任务集合/完整文件集/字节。回执仍明确compiled=false/tested=false/installed=false，没有编译这些可选准备任务。精确根与hash见本批`dependencies-result.json`及8个`dependencies-<配置>-<scope>.json`。新回执不是对现有8个产品/验证索引的替换；后者仍为E9DD，不能拿旧索引冒充10AC。

### 失败保留与保护结果

首次Prepare辅助脚本把只读文档源路径传给原out-only部署路径校验器，被明确拒绝`Deployment path outside out.`，发生在备份/构建/依赖准备之前。原Prepare.ps1和`prepare-first-failure.json`保留为失败。PrepareSecond仅把精确文档源路径改为工作区内普通文件校验，备份目标继续使用原out-only guard；没有修改生产校验器或放宽部署范围。六份文档原件随后成功备份并核验。

| 本批记录 | SHA256 |
| --- | --- |
| managed-first/managed-result.json | FE933B6A6A76319C8221CA7A42EBC80397CA4322ABC560A58EB564651A75C469 |
| dependencies-result.json | 43D573E905FABE6E5D40AF15AE1BBEECE2ED247FBF5AE236F90F4B61C812CCC5 |
| final.json | 5292F73307AE5F3AB2AEF32CCEFB3BD3CE03CF83984699CE501C6CBACE3AFCD4 |

以上failure=null/protectedUnchanged=true。旧7987冻结（494树、5285独立文件）、最新907B的六个编译图/控制结果/报告、正式151文件/journal、现有固定目录与8索引、历史候选和备份均核验未变。正式EXE SHA `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，DLL `E03AF7A64F9782AEFE424D175B4E8C1D64878B660C98DFF794918F0FF4694106`，journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

后续保护集合须在907B/旧7987之上增加本轮5292引用的双配置产品清单和8份新依赖租约；旧检查点本身不包含这些新输出。

### 接下来的工作

1. 重新核验并使用本批8份10AC回执，通过原生产者构建完整候选包及可选AI/扩展/组合宿主验证图。Editor先Player后，同一上下文共享扩展DLL仍须逐字节一致；任何索引更新前先精确备份和核验。
2. 继续同源模块客户端/SDK、原生tests-ON双配置和实际CTest点数，补运行、Python、CodeGen依赖及精确参数。此前197项是配置登记，不是当前新全量依赖就绪，本批没有重跑CTest点数或功能入口。
3. 按原受检备份流程准备固定目录切换和配对共享支持，再以新的参考输出和完整冻结运行合格范围回归。缺依赖不得跳过后宣布通过；延期项不计PASS。

本批testsExecuted=0，nativeBuilt/optionalGraphsCompiled/productsPackaged/fixedActivated/stageAccepted均false。此前10AC隔离控制各32/32保持其原范围，E9DD CodeGen4/4仍是旧源码结果；人工、模型、E5-D、长稳及PS5.1/完整实际apphost门禁不自动恢复。没有部署、提交或推送，不进入M9。

## 以下为E9DD输入准备历史

> 后续第二批已完成：同一E9DD捕获的双配置26候选包、12个可选图已构建核验；4个包索引已按备份后的受检流程更新，固定输入/正式安装仍未改。本文“8索引不变”等是第一批历史状态，后续保护预期请采用[新检查点及完整记录](M8_7_SCOPED_PRODUCTS.md)。

## 第一批已完成：全部托管项目＋离线依赖准备

继续使用渲染分区的同一捕获 `c9887754ab284416989730d1756e6c19`，5103文件；source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`，manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。本轮没有修改产品、测试、注册或构建源码，未新建/重盖源码捕获。

唯一执行工作区为 `F:\NcmaEngineRelease\source`。产物均在全新独立输出；没有调用整条Build.ps1/Build.bat，没有修改正式安装、既有索引或固定输入，没有启动实际Editor/Player、Python worker、模型或功能测试。

### 全69项目编译

从捕获清单枚举全部69个managed csproj，生成证据目录中的独立AllManaged.sln；不是仅构建根解决方案的部分成员。先独立离线restore，再 `--no-restore --no-incremental`、warnings-as-errors、关闭共享构建服务器完成双配置编译。所有编译输入来自捕获副本，使用原捕获参数和只读持有。

| 配置 | 项目数 | 编译耗时 | 含准备记录 | 警告/错误 | 产物清单 |
| --- | ---: | ---: | ---: | --- | ---: |
| Debug | 69 | 165.19秒 | 172.04秒 | 0 / 0 | 1508文件 |
| Release | 69 | 159.63秒 | 167.26秒 | 0 / 0 | 1508文件 |

默认Editor/Player的deps再次检查无AI、Editor.Modules、Extensions、测试或Grpc可选依赖泄漏。这里是全项目默认构建，不等于AI/扩展组合宿主图全部编译，也不等于打包或运行验收。两个产品清单均核验字节不变，69个项目都有对应输出目录。

实际dotnet SDK为9.0.315，已登记版本/SDK列表/运行时列表与工具hash；没有新增仓库SDK锁定，不声称SDK8/全框架兼容测试或完整外部工具链认证。

### 8份离线准备回执

调用原 `Prepare-PackageDependencies.ps1`，唯一源为本地NuGet缓存；关闭其他source/fallback，缺包失败，不联网下载、不忽略restore错误。每份回执都重新通过原 `Open-OfflinePackageDependencies` 校验源码、捕获、配置、任务集合及文件字节，最终再次全部重开验证。

| Scope | 每配置任务数 | 内容 |
| --- | ---: | --- |
| package | 10 | 默认/AI/扩展/AI＋扩展产品及原构建工具 |
| verification | 6 | AI/契约/扩展/组合Editor及Player测试图 |
| modules | 2 | Grpc客户端库及其测试图 |
| sdk | 1 | 工作流SDK验证宿主图 |

每配置19个任务，共38个任务、8份回执；这些仅为依赖准备，回执仍明确compiled=false/tested=false。各独立根及精确hash见 `out/verification/m8-7/scoped-inputs-first/dependencies-result.json`。后续生产步骤应复核并使用这些回执，不能用旧63ed/8BB回执或擅自重标源码。原生产脚本仍负责后续编译、产品闭包及受检索引更新；本轮没有调用会切换固定目录/索引的入口。

## 证据与保护核验

证据根：`out/verification/m8-7/scoped-inputs-first`。

- `managed-first/managed-result.json` SHA `193743333E00CFE49682722D1B60A10E72B85F3D2FFDB92C9B938949E344D038`：双配置all69、failure=null。
- `dependencies-result.json` SHA `8DDDFD7F35D5D84828F112A1995BE32DF7D6C4C3F50F5D532938771773420F01`：8份/38任务、failure=null。
- `final-second.json` SHA `F7A2ED94537F739ACAFA4891BAD5DC10166C01F3F5631E094FC05F3345B56C53`：双配置产品文件集、69项目输出、全部依赖租约、当前源码及保护对象复核通过。
- 首次 `final.json` SHA `AEB10E06C6A48CE718EBCB6132287E17FC705A7213A9008605829D0CCC94FB9D` 保留失败：辅助报告使用混合斜杠路径，直接字符串比较误报Mixed source preparation。实际两份报告的源码hash及manifest hash一致；第二核验脚本仅先对路径执行GetFullPath，原哈希/文件集/原租约校验全部保留，未修改或重跑构建/依赖产物，未改判原失败。

前后核验正式151文件/journal、25个固定运行/支持树、8个索引、6个当前候选及前两轮分区编译产物均未改。正式安装仍为source8BB：EXE `F60240AE65E0C8D0D1F9671DB369EEBC85FFF3F059D194AA4C291FEF1E938182`，DLL `E03AF7A64F9782AEFE424D175B4E8C1D64878B660C98DFF794918F0FF4694106`；journal `6FD35018DA409CF9D2B23AA988F2E0209B99EBD1D1DE308E127F4E5A480B2399`。

## 未完成项与后续顺序

1. 复核本轮8份准备回执，构建同源完整候选产品和可选测试图；扩展Editor/Player采用同一输出上下文、Editor先Player后，保留共享扩展DLL逐字节相等检查。用原生产流程更新索引前先精确备份/核验；不能未经此步骤切换旧输入。
2. 补齐同源模块客户端、SDK声明、原生tests-ON双配置，以及运行支持、Python/CodeGen依赖闭包与精确测试参数。原生或独立worker尚未在本轮准备完成。
3. 备份核验后切换固定测试输入；使用新的参考/输出位置、核对实际CTest清单及所有非延期依赖，形成新冻结。之前的OFF180/ON192仅为注册验证，不是当前依赖就绪证明。
4. 仅对合格非延期范围及10个混合入口的保留断言执行完整回归；缺依赖不能跳过后宣布通过，延期步骤不得计作PASS。

本轮testsExecuted=0，nativeBuilt/optionalGraphsCompiled/productsPackaged/fixedActivated/stageAccepted均false。原24项PS5.1及完整实际apphost门禁继续延期；人工/模型/E5-D/长稳仍独立未验收，原360项290PASS/24FAIL/46未执行记录保留。没有部署、提交、推送，不进入M9。
