# 测试资源保留与恢复

## 2026-12-01 用户批准的清理范围

唯一工作区为 F:\NcmaEngineRelease\source；旧 F:\NcmaEngine 保持只读证据归档。用户批准“归档旧轮次并清理重复构建产物”，并要求保留当前验收输入、失败证据、正式安装及回退备份。

本轮只移除明确清单中的旧成功准备轮次的 packages 子目录，不清理父轮次目录：

| 准备类别 | 缓存目录数 |
| --- | ---: |
| out/verification/m8-6/package-dependencies | 20 |
| out/verification/m8-6/verification-dependencies | 76 |
| out/verification/m8-6/modules-dependencies | 18 |
| 合计 | 114 |

合计136,968个文件／18,832,987,156逻辑字节（约17.54 GiB）。114个完整文件集只有4种，去重归档为4份ZIP，共303,015,690字节（约289 MiB）；另保留每个目标的文件／目录清单、原回执副本与清理证据。净节省空间应扣除这些元数据与证据，不能把删除字节数直接称为净节省；实际卷空闲量还可能受其他进程影响。

删除前逐项对照原回执中的路径、大小、SHA-256，拒绝链接、越界、只读文件或失败准备。四份ZIP均完成全部条目的解压读取与SHA-256核验，114个源目录在归档后再次完整核验；随后逐文件校验并删除，再移除精确的空目录，无递归删除、无Force、无失败重试。删除记录failure=null、protected=true，114个目标全部完成。12个不合法路径拒绝控制通过；恢复脚本只运行过校验模式，未宣称实际恢复测试通过。

## 保留边界

- 当前源码129E8C2F与正式安装源码8BB33BF0对应的14个依赖缓存。
- 全部SDK准备目录、离线源包、捕获源码、编译产物bin／obj、日志、原始回执及失败证据。
- 当前测试输入、历史候选发布包、正式out/bin的151文件、部署journal与回退备份。
- 旧工作区、用户配置、AI连接配置和密钥。

本次只改变精确114个缓存的保留形式，不改变历史测试结论或任何原回执。其他历史路径的“完整保留”要求仍适用。未运行功能测试／构建，未部署／提交／推送。

## 权威清单与后续校验引用

所有以下路径均相对于 F:\NcmaEngineRelease\source：

| 文件 | 用途 |
| --- | --- |
| out/verification/test-retention-2026-12-01/plan.json | 精确114个目标、源回执SHA、文件／目录清单、归档映射及保留项 |
| 同目录/manifests/001.json 至114.json | 每个目标的完整文件集、字节哈希及原目录身份 |
| 同目录/archive-result.json | 完整归档校验结果；是删除前的不可改写记录 |
| 同目录/deletion-result.json | 删除完成项、数量与保护核验结果 |
| 同目录/active-retention.json | 当前归档引用、恢复入口、空间核算及保护规则 |
| 同目录/final-audit.json | 清理后14个保留缓存、保护集合与验收矩阵不变的最终核验 |
| out/test-archives/2026-12-01/archive-index.json | 四份ZIP的SHA、完整文件集映射；创建时的deleted=false不是当前删除状态 |
| out/test-archives/2026-12-01/manifests 和 receipts | 每个目标的清单与原回执副本 |

计划SHA-256：289FD12A4D69D89302C2E683D2C6CFE8DD6B9E35E67F96CD799D6D4E715EB79F。

归档结果SHA-256：6C9F8B8CFE6583B7D54D6214D6221AEB9E60FD8A76F3E0C28B059EF8D90045B4。

验收矩阵新增resourceRetention引用，不修改此前的状态、计数或策略。当前每配置仍为101通过／24项必须通过的PS5.1环境阻塞／72项未验收；M8.7没有关闭。

后续维护先读取active-retention及原删除结果，按计划SHA检查原回执与归档清单；归档可使用下面的只读校验命令逐项核验。当前产品保护仍调用out/verification/m8-7/modules-current-first/Common.ps1的CheckModuleProtected，不使用期待旧模块索引的CheckProtected($base)直接调用。

**归档不是可直接使用的依赖准备，也不是有效构建许可。** 历史完整树校验需要packages存在时，必须明确报告“已归档，需恢复”，不能忽略缺失文件、修改旧回执或把ZIP当作活目录。新源码构建应执行独立的新离线准备；若确需复查旧轮次，应明确恢复对应目标，再运行其原始完整校验。恢复只保证路径与字节，不能恢复原目录标识、ACL或时间戳；要求这些身份的旧合同仍需重新准备，不得降级校验。

## 只读校验与按目标恢复

在可信PowerShell 7会话中执行，工作目录使用唯一工作区；不调整ExecutionPolicy／ACL。下述默认命令仅验证四份归档，不恢复文件：

~~~powershell
Set-Location -LiteralPath 'F:\NcmaEngineRelease\source'
& '.\out\verification\test-retention-2026-12-01\Restore.ps1' -ExpectedPlanHash '289FD12A4D69D89302C2E683D2C6CFE8DD6B9E35E67F96CD799D6D4E715EB79F'
~~~

确需恢复时，先根据plan.json的ordinal核对精确目标、磁盘空间、父路径和当前用途；在同一命令上添加对应的 -Ordinal N -Restore。N必须是已核对的单个目标编号，不能省略编号批量恢复。脚本只创建缺失文件，已有文件必须字节相同，不覆盖不同内容，不修改权限。

若恢复或后续原校验失败，保留证据并停止，不重写旧回执、不以更强删除／覆盖方式重试。实际恢复会改变“114个目标均已移除”的状态，应追加新的维护记录并更新当前引用，不能重跑或覆盖本次plan、archive-result、deletion-result、final-audit。
