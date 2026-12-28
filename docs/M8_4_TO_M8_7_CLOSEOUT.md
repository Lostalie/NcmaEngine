# M8.4–M8.6 遗留事项复核与 M8.7 收尾

> **12 月 26 日更新**　修复版双配置自动回归已通过。最新结论和适用范围见[第六节](#六修复版完整回归)。第一至五节保留 12 月 25 日复核时的状态。

2026-12-25 · F:\Ncmaeng

**旧版自动测试缺口已在验收基线上补齐。新场景保存修复通过双配置专项测试，尚未全量回归或部署。** 本轮没有重新执行 394 个入口，也没有改写旧报告。人工跳过、性能暂缓和历史故障根因分开记录。

## 一、按版本归因

| 输入 | 有效结论 | 不覆盖 |
| --- | --- | --- |
| 验收基线 `6a6d607167324ff996e03529a8ac93ff`，5,116 项，源码 `4DCBF6DF…` | Debug、Release 各 197/197；本次重新核对原始回执 | 后续工作树与新修复 |
| 专项捕获 `eb34157f36ea409786df7974f17e5a7e`，5,124 项，源码 `AA94CB3F…` | 新托管构建，Debug、Release 各 3/3 | 全量 197 项、重新编译原生 GUI、正式产品、真实模型与性能 |

两次捕获相差 32 个新增或变更文件，其中 2 个是本轮场景代码与测试，其余为此前的编辑器等改动。以实际捕获为准，不能根据相同 Git 提交转移结果。

## 二、原入口逐名复核

以[原分组](../scripts/M8_5-TestGroups.psd1)和[工作流清单](../scripts/M8_6-TestGroups.psd1)生成 180 项区分大小写的名称集合，对照同源矩阵以及每配置 13 份 JUnit。核对文件哈希、用例名、所属批次、实际运行状态和失败/跳过节点。每配置实跑记录 198 条，`NcmaKernelReferenceCapture` 仅计一次。17 个补充入口不替代原入口。

| 归属 | 每配置通过 | 处理结果 |
| --- | ---: | --- |
| M8.4 之前及当期的原回归 | 141 | 包含搬移产品、配置、验证输入等。下方历史 F6 的 152 项不等同于本组。 |
| M8.5 历史受阻 | 10 | 实际 apphost、渲染、Player 与隔离部署入口已有通过回执，不再作为这份基线的环境阻断。 |
| M8.5 新扩展 | 8 | 6 个扩展入口、CodeGen 差分、CapturedBuild。[归因规则](M8_5_D_ATTRIBUTION.md)不变。 |
| M8.6 新工作流 | 21 | 合同、准备、真实宿主、离线构建与 SDK 链均匹配。 |
| M8.7 补充 | 17 | 单独计数。 |

- **M8.4**：[F6](M8_4_F6_TEST_REPORT_2026_10_26.md) 的 15 个双配置失败入口及 Release 另一个 PostHosts 在两个配置中都逐名通过。原 152 个入口为 141 + 10 + 1 个原有 CodeGen；CodeGen 因扩展集成问题在 M8.5 归入新扩展，不重复计数。独立产品烟测与 [C3-02](M8_7_C3_MANUAL_ACCEPTANCE.md) 的远程连接仅覆盖各自范围。
- **M8.5**：历史 158 项加捕获构建 1 项，共 159 项。此前 D 专项的 8/8 没有被扩大成整体验收。人工扩展安装、重启及实际关闭恢复未验收。
- **M8.6**：原 180 项齐全。Windows PowerShell 5.1 子集每配置 24 项（21 直接、3 间接），不是再加 24 项。SDK 链每配置 11 步、5 个任务，最终未持有所有者。旧捕获的签名、运行环境和输入失败保留，不用其结果拼接本轮。

## 三、场景保存专项

[F7](M8_4_F7_REPAIR_REPORT_2026_10_26.md) 的历史错误 `0x80070497` 在本次专项中未复现，无法仅凭旧目录 ACL 判断根因。未操作原失败文件。

- [SceneDocumentFiles](../managed/Ncma.Scene/SceneDocumentFiles.cs) 允许快照读者共享删除，仍拒绝原地写入。一次保存只选择一次创建或替换，不因写临时文件期间出现同名目标就转为覆盖。这不是多写者版本仲裁。
- 保留单次原子替换，失败区分阶段、原始 HRESULT、临时文件清理状态和父目录 DELETE_CHILD 拒绝规则。规则存在不是当前用户有效权限结论；不记录账号。遇到目标不可见或替换中途丢失原名称的情况，保留可恢复副本，不自动重试。参考 [Windows ReplaceFileW 返回值](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-replacefilew)。
- [回归测试](../managed/Ncma.Scene.Tests/Program.cs) 覆盖保存后旧快照可读、新文件内容正确、锁定目标拒绝及失败诊断。未注入系统级 1176/1177 故障，不声称覆盖全部文件系统异常。

每配置三个托管测试图离线还原后编译，均 0 警告、0 错误。沿用核过哈希的原生插件和本机游戏样例，独立 CTest 目录；不把专项记为全部同源产品重建。

| 入口 | 原超时 | Debug / Release 结果（各） |
| --- | ---: | --- |
| NcmaSceneDocumentTests | 30 秒 | 主组 71/71，元数据 11/11，场景读取 13/13 |
| NcmaEditorCoreTests | 30 秒 | 主组 48/48，能力读取 7/7，含失败保存后历史与状态不变 |
| NcmaRenderingTests.PostHosts | 120 秒 | 84 项检查通过，API 错误及警告均为 0 |

## 四、保留项与下一步

1. 按用户要求跳过 C3-03～08，已签收 2/8；不再安排人工测试。单次 DeepSeek 授权已用完。性能与长稳暂缓，E5-D 独立延期。
2. 当前修复要进入正式版本，须对最终工作树重新捕获并完成托管、原生、可选产品和双配置完整回归；核对 UI 烟测前后输入，保留历史失败证据。正式安装 151 文件、EXE 和部署日志已复核，本轮未部署。
3. 不以自动通过或跳过项宣布 M8.7/M8 整体验收完成。若要带保留项进入 M9.1-A，需明确调整原阶段顺序；[项目身份与插件清单](M9_IMPLEMENTATION_PLAN.md)仍为设计。

## 五、本机证据索引

- `out/verification/m8-7/regression-20261225/automatic-matrix.json`：SHA-256 `17E1A22F2FCA406157E2221633B44C76F70641076181013BF543A108EFE13C9F`；原矩阵中的人工字段仅代表自动回归当时，人工结论另见清单。
- 专项目录 `out/captured-build/eb34157f36ea409786df7974f17e5a7e/focus-01/`：
  - `baseline-reconciliation.json`：180 个原入口逐名映射及双配置归属，SHA-256 `6B543BD4E72A2A9BD2142F662A6FCD9E2DFE5463011D90B6FD499067C9EDCD0D`。
  - `results.xml`：6 项专项，SHA-256 `8F77F6CB923F4645C218CCD3FE2C4F5E0F55680178E7397977A03DE7C2CE4341`。
  - `Testing/Temporary/LastTest.log`：逐用例输出，SHA-256 `44D1C335299E759C5E88FBF237A1C77AD15F93A467C75AC65D3E715BB1E01C13`。

## 六、修复版完整回归

2026-12-26，修复版 Debug、Release 各 **197/197**，共 **394** 个按配置区分的自动结果，未跳过、未漏跑。按用户决定保留烟测后的测试目录。M8.7 和 M8 均未结项，修复版尚未部署。

本轮捕获 `ad93143798454164ad490d0ee37f1ff7` 与场景保存专项捕获 `eb34157f…`的 5,124 项输入逐项相同，源码摘要均为 `AA94CB3F…`。两份捕获各有自己的回执。本节只统计完整回归批次，专项的 6 个结果未加入。

| 检查点（每配置累计） | 原入口 | 补充入口 | 尚未计入 |
| --- | ---: | ---: | ---: |
| `pending-by-entry.json` | 102 | 7 | 88 |
| `render-a-checkpoint.json` | 120 | 7 | 70 |
| `render-b-checkpoint.json` | 133 | 8 | 56 |
| `render-c-checkpoint.json` | 154 | 16 | 27 |
| `render-main-checkpoint.json` | 156 | 17 | 24 |
| `win-gates-checkpoint.json` | 179 | 17 | 1 |
| `sdk-iso-checkpoint.json` | 180 | 17 | 0 |

**核对范围。** 逐名核对两份各 197 项的 CTest 注册清单、分组和执行回执。Debug 有 17 份 JUnit，记录 201 次执行。Release 有 14 份 JUnit，记录 198 次执行。共执行 399 次。多出的 5 次来自 3 次复测和双配置各 1 次重复前置。`NcmaKernelReferenceCapture` 属于原入口，在主渲染批次再次执行仅作前置，累计只计一次。

**保留首次失败。** 以下 3 个 Debug 入口均已单独复测通过。首轮与复测各留回执。

| 入口 | 首轮观察和后续判断 |
| --- | --- |
| `NcmaImportKernelTests` | [导入取消断言](../tests/plugins/ImportKernelTests.cpp)第 147 行首次未满足。复测成功，触发条件仍待查明 |
| `NcmaCodeGenTests.PublishContracts` | 首次运行期间捕获副本的测试 `out/bin` 出现了文件。与正式安装目录分开核对 |
| `NcmaWorkflowTests.CaptureHost` | 外层持有的捕获文件句柄影响独占重开。首轮 Windows 批次退出码为 8，释放外部句柄后单项复测退出码为 0 |

**执行前检查。** `render-c-doc-recheck.json` 记录了文档清单变化后的输入复核，`win-gates-preflight-v1.json` 记录了路径预检中止。这两次预检都发生在相应测试启动前。

**离线 SDK 链。** 两个配置的 `NcmaWorkflowTests.SdkChain` 都通过 11 步，各有 37 个证据文件。每个配置的 5 项作业全部关闭，捕获已释放。作业完成不授予安装许可。

**测试目录不恢复。** 3 个共享支持目录的 219 个文件已切回 Debug。16 个 Shader Cook 相关目录保留 UI 烟测后的内容，80 个 DLL/PDB 文件有变化。烟测前后两套备份各 178 个文件均已逐文件核对。差异见 `cook-observed-Debug.json` 和 `cook-observed-Release.json`。`inputsRestored` 与 `cookBaselineRestored` 均保持 `false`。正式安装的 151 个文件及部署日志未变。

**本轮结项复核。** 5,124 个构建输入与捕获副本一致。重新比对 31 份 JUnit、执行回执、注册表与 SDK 关闭记录，确认原自动结果；未重跑整套测试。人工只签收旧基线 2/8，性能和长稳没有验收结果，因此 M8.7 和 M8 均保持未结项。

**下一阶段只读预检。** 在 PowerShell 7.7 / .NET 11 进程内调用现有 Debug、Release 的 `ProjectContext.Load`，两份 DX11 Player 包内的 v1 样例均可读取，ProjectId、启动场景、物理默认值和空插件列表一致。两套读取器对工作树和捕获副本中缺少 `Ncma.Gameplay.Sample.dll` 的样例均按预期拒绝（4 次）。没有加载游戏代码或插件，也没有启动 Player、写回项目或生成发布目录。该检查不计入 394 项，不代替 M9.1-A 的作者项目、插件清单或 Release/Demo 配置验收。

**如何读总表。** 本机 `automatic-matrix.json` 按配置和入口名记录每次执行，`M8.7-AUTOMATIC-REGRESSION.md` 解释故障和恢复范围。每配置 24 个 Windows PowerShell 5.1 入口已包含在 180 个原入口中。人工 C3-01、02 沿用旧基线，C3-03～08 跳过，性能和长稳暂缓。

**如何追溯。** 上述报告同在 `out/verification/m8-7/full-1225-01/`。从 `input-switch-checkpoint.json` 沿上表顺序复核前一份报告的摘要。捕获清单在 `out/captured-build/ad93143798454164ad490d0ee37f1ff7/capture.json`。各阶段后续工作见[验收顺序](ROADMAP.md#接下来的验收顺序)。

| 证据 | SHA-256 |
| --- | --- |
| `capture.json` | `15E403F1AF34A64D06C34E7D7E70EA3ADA8C18C49C3BED1B1BC69CD52CD96408` |
| `render-b-checkpoint.json` | `0DE3981B2D30EFF6F9904D1BF95855660F1292916CC5F098BC9E03424C24E2EC` |
| `render-c-checkpoint.json` | `DE04B5FF8DBF67F036D166D26430FC218E4E46874BD2CCD76CFD6A94570F0A6E` |
| `render-main-checkpoint.json` | `CB508ECA4D0D5B37E7A0AFFAE79DCFCE515C3B017723C9AE8BC96A3F7EC188FA` |
| `win-gates-checkpoint.json` | `957AC72A868445F89F8BF6DA23640D3D98E1BB009CC09AD7069C6A695274D40F` |
| `sdk-iso-checkpoint.json` | `09DB3EB2ECF25F9889A2F5FC0715A23F50CE5DBD9ACB33383666E49256CFB9CE` |
| `automatic-matrix.json` | `6D755806B6D0DBE3CC46EE619872D55B7B937FE72E8541DBDEA4358443D07691` |
| `retain-smoke-check.json` | `139F78EE619877B25534A4D5F46FD3F08A7F7EBB66CDCA37C621E706CA1A9195` |
| `stage-gate-review.json` | `D579AE2C7528E3AF9FCBCE1A288CCB9C3C75F9F61B3DE09153538EB386B9BDE9` |
| `v1-project-precheck.json` | `3201D8F2C105343D792660F2CE719F3B0754069E815310D2C1D9D4CDEE60A501` |
