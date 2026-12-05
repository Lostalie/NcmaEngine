# M8.7：渲染混合入口隔离（2026-11-16）

> 后续审计纠正：Main的NonApphost补充入口仍通过SkinnedScenes→Animator→Montage→M6FinalAcceptance间接启动两次实际Player，当前禁止把它当作完全隔离入口执行。下面控制10/10及既有边界的历史结果保留，但“10/10组完整隔离”尚不成立；另有SceneUiRelocatedInteraction等原入口需要补充覆盖。[调用链与下一步](M8_7_CODEGEN_SCOPE_AUDIT.md)。

## 结论与边界

补齐剩余9个Rendering混合入口；连同此前Player，10/10组已完成显式分区代码。仅测试及注册变更，原完整入口、原超时、原断言仍保留，默认行为不变。**完成的是分区控制验证，不是10组保留功能/GPU回归，也不是M8.7整体验收。**

新增 `RenderingApphostPartition`、`RenderingNonApphostEntry` 与控制测试。显式参数为 `--non-apphost-tests <Profile> <原参数>`；未传参数仍走原完整流程，不提供环境变量自动跳过。9个补充入口和1个控制入口登记于 `engine/build/cmake/NcmaM87ScopedRenderingTests.cmake`，沿用默认OFF的 `NCMA_BUILD_M87_SCOPED_TESTS`。精确政策见 `scripts/M8_7-ScopedTestGroups.psd1`：当前12个补充项＝Player 2项＋Rendering 10项，默认180项、显式ON为192项。

不能对ON目录无过滤执行整个CTest：原完整入口仍存在，且延期门禁未自动恢复。旧180项范围JSON继续是source8BB历史审计快照，不改写其hash或验收状态。

## 9组与66个边界块

以下原名称均以 `NcmaRenderingTests` 开头；补充名称在原名后加 `.NonApphost`。

| 原入口后缀 | Profile | 原超时（秒） | 延期边界块 | 保留范围 |
| --- | --- | ---: | ---: | --- |
| 无 | Main | 240 | 16 | 2个宿主＋14个环境包apphost边界外的包校验、环境生成、dotnet探针、GPU/资源与原后续检查 |
| SceneUiHosts | SceneUiHosts | 180 | 3 | 原隔离程序集探针，HUD像素、Undo/Redo、resize、Play/Reload、无效资产及回收检查 |
| SceneUiPublicationProducts | Publication | 180 | 3 | 原Editor/Player/Null dotnet探针、包闭包与程序集隔离 |
| SceneUiJointProducts | Joint | 300 | 6 | ASCII/二进制各3产品，原联合场景探针及包断言 |
| ShadowJointProducts | ShadowJoint | 300 | 6 | ASCII/二进制各3产品，原阴影联合探针及包断言 |
| GraphicsRecoveryJoint | Recovery | 300 | 8 | ASCII/二进制各4产品，含Null物理变体，原进程内恢复探针 |
| GraphicsRecoveryJointOff | RecoveryOff | 300 | 8 | 原Off质量参数及对应探针 |
| GraphicsRecoveryJointLow | RecoveryLow | 300 | 8 | 原Low质量参数及对应探针 |
| GraphicsRecoveryJointMedium | RecoveryMedium | 300 | 8 | 原Medium质量参数及对应探针 |

“边界块”不是进程数：恢复组的每个产品块包含普通启动、测量启动、未注册UI拒绝启动及这3次实际EXE的派生报告。延期这些进程相关断言，不将包复制、manifest、dotnet探针和后续隔离检查整组跳过。主入口的坏包进程报告只在实际执行时检查；原坏包构造、恢复、独立包验证仍保留。未替换EXE宿主，也未声称进程内成功等于实际EXE成功。

`SceneUiHosts` 中原dotnet子探针自身还会启动实际EXE。父入口仅在relocated请求上添加封闭令牌 `m87-scene-ui-hosts.v1`；子探针只延期内部EXE分支，仍运行原隔离/像素等检查。父入口验证回执中的精确边界ID、`deferred(user)`、relocated及正数checks；缺失、外来、错误profile或重复回执均失败。其他原dotnet探针没有替换或跳过。

每组封闭边界清单拒绝未知/重复ID，成功结束前要求清单全部登记；遗漏或普通断言失败不能宣称完整覆盖。输出 `DEFERRED(user)`，独立唯一文件 `apphost-partition-{guid}.json` 逐项写deferred/not-reached，固定 `originalSuiteAccepted=false`。默认null分区执行原回调并保留原异常。没有改写原完整入口的顺序或原失败记录。

## 捕获编译与验证证据

唯一执行工作区仍为 `F:\NcmaEngineRelease\source`。新捕获 `c9887754ab284416989730d1756e6c19`，5103文件，source `E9DD07AB925EB98DF179CDB16ED3AA013DE9EEA9753A22385ADD0FB4AFB358FC`，manifest `47F5DCDD7F9CD3AF375E7001943F8BC8EE931B6DF326284A6997BDFDC0ABCFF1`。相对前一Player捕获fd0e，精确15个新增/修改输入：CMake根及新cmake文件、9个原Rendering测试文件、3个新分区文件、补充清单；无引擎产品实现改动。

- 从捕获副本离线本地缓存准备，显式 `--no-restore --no-incremental` 编译默认Rendering完整依赖图。Debug 77.87秒、Release 77.18秒，均0警告/0错误；含准备记录82.17/81.42秒。包含引用的实际Editor/Player项目，不是全69项目、可选矩阵或全原生编译。
- 最终四个全新CMake目录：Debug/Release各OFF180、ON192，实际执行 `ctest -N` 和JSON清单。原180分类、超时/依赖/禁用/标签等属性不变；12个补充入口精确名称/超时/开关匹配。9个Rendering入口移除新增参数后逐项匹配原命令，仅独立输出目录与对应构建根不同；Main保留原kernel参考fixture依赖。
- 只配置未构建原生目标，未构建EXE提示保留，**不代表依赖齐备**。
- 双配置各运行1个Rendering分区控制入口，各内部10/10通过，原30秒限制不变。覆盖9个封闭profile、错误CLI、默认回调/原异常、显式延期无回调、失败后独立case可达、未知/外来/重复/遗漏拒绝、子请求与回执、快照/实例隔离及全case汇总。仅把原dotnet控制入口的DLL绑定到同源独立编译产物。
- 正式151文件/journal、25个固定运行/支持目录、8索引、6当前候选及本轮编译产物前后完整性核验未改。未启动实际Editor/Player apphost、PS5.1、GPU集成回归或模型；无部署、提交、推送。

证据（均保留，不覆盖失败）：

- `out/verification/m8-7/render-partition-first/compile-result.json` SHA `038326F53AE4655BEB616B1D0ADCC82C172FA73AE22C343B3D6949F94ABF5C31`。
- first/second的核验辅助脚本先后因空路径分隔符、混用分隔符造成比较失败，均在控制测试之前终止，tests为空。两个原结果SHA分别 `A81C8BA1D7086A2734A3D9B05E672B4963F8D6D673CAF1D49F5C9678E2A8C96E`、`933232CC9E0EBB26743D0FE5E4A16776E855312B62A0CFE67308943A73CBF041`；更早的一次脚本生成表达式失败尚未创建文件。仅修正辅助路径处理，未改编译源码、回调、断言或判定标准。
- 最终 `out/verification/m8-7/render-partition-third/verify-result.json` SHA `0FED2D9FA303A95D295531BA2A9C2AEB78C55662F1F1FFF61658684742F9E027`，failure=null，两配置控制通过，四份清单齐全；仍明确runtimeReady=false、retainedNonApphostExecuted=false、stageAccepted=false。

## 下一步

后续进度（2026-11-16）：同一E9DD捕获已完成全69项目双配置0警告/错误及8份/38任务离线准备回执；正式和固定输入仍未切换，功能回归未执行。接下来使用这些回执准备候选包、可选图及其余原生/运行支持；[第一批输入准备证据](M8_7_SCOPED_INPUT_PREPARATION.md)。下段为分区完成时的原始后续要求。

准备当前同源的全部69项目、原生tests-ON双配置、可选产品/原回执、运行支持与Python/CodeGen依赖闭包，使用新的参考/输出位置及冻结后，才运行合格范围的完整保留断言。当前固定输入仍63edRelease，8个现有索引均不绑定E9DD，不能用旧回执验收新源码。

正式安装仍source8BB、EXE F60240AE、DLL E03AF7A6；本轮不更新安装。原24项PS5.1与完整实际apphost门禁继续延期，人工/模型/E5-D/长稳仍独立未验收；历史360项290PASS/24FAIL/46未执行不改判。不进入M9。
