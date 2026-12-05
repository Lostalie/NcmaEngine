# M8.7：Player 混合入口隔离（2026-11-15）

> 2026-11-16后续：余下9个Rendering分区代码已完成，当前补充清单为12项、默认OFF180/ON192；新Rendering控制双配置各10/10。本文E675/182项及“余下9组”属于当时历史记录，不重写旧证据。两类完整保留功能回归仍未运行；下一步统一准备新同源输入。[后续记录](M8_7_RENDER_PARTITION.md)。

## 交付范围

完成10个混合入口中的 **Player 1组**；其余9个渲染入口尚未隔离。本轮仅修改测试、补充测试注册与文档，未改引擎产品实现。

原 `NcmaPlayerTests`、超时120秒、原CaseHarness及全部原断言保留。未传新参数时，所有实际EXE检查照常执行；没有环境变量开关、宿主替换或自动降级。原失败不改判。

新增显式入口：

- `NcmaPlayerTests.NonApphost`：`--non-apphost-tests`，120秒，仅保留非apphost范围，**尚未运行**。
- `NcmaPlayerTests.ApphostPartitionContracts`：`--apphost-partition-contract-tests`，30秒，验证分区控制本身。

两个入口由默认OFF的 `NCMA_BUILD_M87_SCOPED_TESTS` 登记，精确清单为 `scripts/M8_7-ScopedTestGroups.psd1`。开关只增加条目，不删除/禁用原测试。后续启动脚本必须显式选择合格范围，不能对ON目录无过滤运行整个CTest；默认180项、显式ON为180+2项。

## 12个延期边界与保留覆盖

| 边界ID | 数量 | 延期内容 | 仍保留的检查 |
| --- | ---: | --- | --- |
| UnrelatedCwd | 1 | 实际Player启动、退出码与报告存在 | 同一apphost的deps不含Editor/GUI/旧桥接依赖 |
| PhysicsNull / PhysicsDx11 | 2 | 实际物理Player启动及其模块/tick报告 | 物理ABI/能力、共享字节、默认包不带物理、无Editor/GUI/FBX、移动后包校验 |
| PhysicsNullTamper / PhysicsDx11Tamper | 2 | 实际进程对损坏物理插件的退出码 | 精确副本插件损坏后的manifest拒绝检查（新增独立断言） |
| PackageNull / PackageEditor / PackageTamper | 3 | 实际Null/Editor启动、执行后场景未改、损坏包启动退出码 | 包/路径/哈希、独立进程内DX11与回收、移动FBX ABI采样、资源存在、篡改/路径穿越拒绝、显式物理服务 |
| PackedAsciiNull / PackedAsciiDx11 / PackedBinaryNull / PackedBinaryDx11 | 4 | ASCII/二进制FBX包的实际Player启动与其报告 | 源资产闭包、32次进程内Play/Stop、GPU/回收、包损坏拒绝、被动Null未使用视觉包、后续耦合角色/RootMotion/物理断言 |

本轮递归检查又发现 `SkinnedHostChecks → RuntimePackageChecks` 的4个实际apphost步骤；已纳入同一显式分区，未把后续FBX/耦合功能断言遗漏为环境延期。

补充入口输出 `DEFERRED(user)`，不将这些步骤写成PASS；`apphost-partition.json`逐项记录deferred或not-reached，并固定 `originalSuiteAccepted=false`。封闭枚举拒绝未知/重复边界，末尾要求12项全被登记；缺失或上游失败不能宣称完整覆盖。普通断言依然抛错，由原CaseHarness跑完其余独立case后汇总。延期的是实际进程及其派生结果，不是整个Package或FBX用例；不存在用进程内运行替代“实际EXE通过”的声明。

## 已执行验证

新捕获 `fd0e684a0aa4411c950a5d8e369d7033`，5099文件，source `E675CC91ED373144E2440F52B47B28E6C1F4924C7E08CED60A9F8EA12B52E7ED`，manifest `7AA3E165A548D0DB815694EA9F04ED9AB6AE63545A17D5FA4CF741BE61F3ECFC`。对原7477捕获精确9项变化：CMake、5个原Player测试文件、2个分区文件、1个补充清单；没有其他产品源码变化。

- 从捕获副本、显式本地缓存离线准备、`--no-restore --no-incremental`编译完整默认Player测试依赖图。Debug 58.03秒、Release 58.54秒，均0警告/0错误（含准备的记录分别62.17/62.67秒）。不是全69项目或可选矩阵编译。
- 四个全新CMake配置目录：Debug/Release各OFF与ON；实际`ctest -N`和JSON分别180/182项。原分类器检查原180项，原超时/依赖/禁用/标签等属性保持，补充命令和超时与清单一致。
- 只配置未构建原生目标，清单有未构建EXE提示；这不是运行依赖齐备、更不是完整测试通过。
- 双配置各执行1个分区控制入口，内部10/10通过：封闭12边界、默认执行/原异常传递、显式延期不执行回调、普通失败和后续case可达、未知/重复/遗漏拒绝、快照/实例隔离、全case汇总。测试宿主沿用该入口声明的dotnet，仅DLL重绑定至同源独立编译输出，原30秒限制保留。
- 正式151文件/journal、25固定运行/支持目录、8索引、6当前候选和编译产物前后核验未改。无实际apphost、PS5.1、GPU集成回归、模型调用、部署、提交或推送。

证据目录：`out/verification/m8-7/player-partition-first`。

- `compile-result.json` SHA `4D5DFF3DF9E3DE5095C25F842D2D347A0FBBAF93336EDEC12E5971D545E5AE63`。
- `verify-result.json` SHA `2A6CD3A98239A5463B5FB33F5D3C06E6F4F7033853A044C67FFD713A1B5B3AF7`。

## 尚未验收与下一步

完整 `Player.NonApphost` 尚未运行，不能从控制10/10推断真实保留断言全通过。固定运行输入仍63edRelease；现有索引也不绑定新E675捕获，不能使用旧回执验收新源码。正式安装仍为8BB版本；旧8BB范围JSON保留为历史审计快照，不重盖其source/hash。

下一步拆分9个渲染混合入口，保留source-only未涵盖的断言，逐一处理子进程探针及其派生报告；随后统一准备新同源69项目/原生双配置、可选产品与原回执、新参考位置/冻结，再运行合格范围。原180完整入口、24项PS5.1延期及完整apphost、人工/模型/E5-D/长稳门禁均不删不改判；M8.7/M8尚未整体验收，不进入M9。
