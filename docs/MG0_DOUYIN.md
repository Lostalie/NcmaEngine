# MG.0 · 抖音小游戏验证记录

**2026-12-31，构建 MG0-IDE。** 《灯塔控制台》已在抖音开发者工具 4.5.7 的官方模拟器中通过 C# WASM 启动、触控、关卡重试、关窗续玩和通关恢复。基础库 4.33.0，平台 `devtools`。本轮只验证本机小游戏工程，未设置正式 AppID、上传、生成云端预览码或提交审核。Android 和 iOS 抖音客户端仍待验收。

## 官方模拟器实测

工程为 `out/mg0/MG0-IDE/douyin`，以 `microgame` 类型打开。先确认窗口对应的路径和工程类型，再根据当前画面换算坐标。每次点击后立即截图，核对控制台新增的 `[MG0] state`。以下三个窗口为同一工程先后打开的实例，每次重开或刷新都重新获取起始状态，全程保留存储。

| 本机窗口 | 测试操作 | 画面、C# 状态与文件记录 |
| --- | --- | --- |
| 6 | 加载旧档，选择薄荷绿、天蓝、发送，再刷新 | 从 1 / 3 恢复，旧档迁移为第 1 版。顺序推进到 2 / 3、3 / 3、已通关。通关写入第 2 版，刷新后 `completed=true` |
| 7 | 关闭工程再打开，选择再玩一次、琥珀、天蓝、重试本关 | 重开仍已通关，两个文件的版本为 `[2,1]`。重玩后为 0 / 3。琥珀写入检查点 `amber` 和状态字节 `[1]`，误选天蓝进入 `menu.pause`。重试回到 1 / 3，版本为 `[4,3]` |
| 8 | 在检查点关窗再开，继续选择薄荷绿、天蓝、发送，再刷新 | 仍为 `[4,3]`，恢复到 1 / 3。完成后版本为 `[4,5]`，刷新后仍为已通关，文件版本未回退 |

本轮截图和视口均为 852 × 393，缩放比例为 1。操作点的 CSS 横坐标依次为 179、342、506、671，纵坐标均为 242。重玩、琥珀与重试各用当时画面的第一个按钮。10 次点击各产生一条新状态。15 次取证均读到 `module=true`、`managed=true`、`storage=true` 和 `backend=file`，控制台未见 error。Mono 提示 MIME 类型不符并回退到 ArrayBuffer 实例化，随后正常进入 `ready`。

窗口 8 从 JS 入口到 `canvas` 用时 6 ms，到 `byte-test` 用时 66 ms，到 `ready` 用时 2,228 ms。刷新后到 `ready` 用时 1,897 ms。这两次观察均不包括平台启动或分包下载前的准备时间，不能据此推算真机冷启动。

## 本次复现和修复

| 检查 | 旧版现象 | 本次结果 |
| --- | --- | --- |
| 抖音触控事件 | 测试曾向两端都传 `clientX/clientY`。改用抖音 `screenX/screenY` 后，分包中断时无法点击重试 | 抖音优先读屏幕坐标，微信沿用原字段。重试成功，跨按钮松手、触控取消和不同触点抬手都不会触发动作 |
| 官方模拟器点击 | 同一触点在同一按钮上出现两次按下、一次抬起，原逻辑取消了本次点击 | 忽略同触点对同一按钮的重复按下，抬起只派发一次。另一触点介入或换按钮仍取消 |
| 关窗后读到旧进度 | 使用键值存储时，曾在通关后重新开窗读到旧的 1 / 3，未稳定复现，原因未确定 | 有用户数据目录时改为两份存档文件轮流写入并读回核对。官方模拟器分别通过通关和中途关窗重开 |
| 横屏安全区 | 窗口 844 × 390、像素比 3，安全区按竖屏传入 `left=0, top=47, width=390, height=763` 时，按钮落在屏幕下方，点击后没有 `amber` | 确认安全区仍为竖向时，按左右两种旋转保留较大的边距。显示与命中共用坐标变换。屏幕坐标 `(175,240)`、`(340,240)`、`(500,240)`、`(665,240)` 依次完成游戏 |

字段对照抖音小游戏的 [tt.onTouchStart](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/api/javascript-api/foundation/system/click-event/tt-on-touch-start)、[tt.onTouchEnd](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/api/javascript-api/foundation/system/click-event/tt-on-touch-end) 和 [系统信息](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/api/system/system-information/tt-get-system-info/)。该尺寸与安全区为可复现测试输入，真实设备仍需检查横屏旋转和胶囊按钮遮挡。

抖音宿主通过 [FileSystemManager](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/api/javascript-api/file/file-system-manager/file-system-manager) 交替写入 `.0.dat` 与 `.1.dat`，文件记录包含版本和原 C# 存档。启动时按版本选择最新的完整记录。新文件被截断时，仍可从上一份完整记录恢复。文件读取失败、两份都不完整或 C# 拒绝存档时，报告错误并保留原件。仅在两个文件均不存在时读取旧键值，C# 校验后迁移，保留旧键。没有用户数据目录的宿主沿用键值存储。微信存储路径不变。

## 证据与边界

- `MG0-Douyin-IDE.zip` 中的 `ide-verification.json` 记录上述三个窗口的操作顺序、截图文件名与摘要、坐标、命令结果、控制台状态、存档版本和工程文件摘要。15 张官方截图另存于本机临时证据包，未放入小游戏工程。离线复建 `MG0-DY-Verified` 后，11 个抖音工程文件与受测目录逐一比对 SHA-256，全部一致。
- `reference.log` 记录 .NET WASM 对照运行。原脚本点击琥珀后产生 `amber`、`[1]` 和进度 1 / 3。`test.log` 包含抖音和微信的共同回归，`douyin-test.log` 包含抖音独立复测。`frames/` 为本机 Canvas 2D 离线绘制的 6 张画面。测试使用 Node VM、真实 WASM 和 C#，以测试实现替代 `tt`、`TTWebAssembly`、存储和系统事件。
- 模拟分包中断、恢复、隐藏、触控、选错信号、关卡重试、重建 VM 后续玩、保存通关和重玩。损坏存档保留原值。写入空间不足、读回不一致、缺少随机数接口、TTWebAssembly、异常处理或 SIMD 均应停止启动并报告原因。
- 目录主包 12,083 字节，`engine` 分包 2,372,510 字节，共 2,384,593 字节。按[官方代码包规则](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/basic-function/subpackages/introduction)的默认 4 MB 主包和 20 MB 分包及总包上限进行目录预检。实际编译体积、客户端首次可操作时间和峰值内存另测。
- 运行时依赖包内 `.wasm.br`、SIMD、异常处理与系统随机数。抖音[性能优化说明](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/guide/minigame/optimization)列出 TTWebAssembly 的路径加载能力，并注明 iOS 暂不支持 SIMD。当前构建不承诺 iOS 可运行。

## 复建与官方验收

游戏脚本上下文提供只读诊断接口 `(typeof GameGlobal !== 'undefined' ? GameGlobal : globalThis).__ncmaMG0.snapshot()`。它返回进度、检查点、脚本状态字节的副本、固定步编号和加载标记，不推进固定步，不返回完整存档。启动后若写档失败，`storage` 和 `ready` 都会变为 `false`，离线测试覆盖了这条路径。本机 CLI 的 `miniapp-execute-js` 未读到该全局对象，官方模拟器验收采用游戏实际输出的 `[MG0]` 日志配合画面，另通过文件接口读取版本号。

按[抖音官方调试说明](https://developer.open-douyin.com/docs/resource/zh-CN/mini-app/develop/dev-tools/developer-instrument/ai/ide-skill)使用 `microgame` 类型。每轮固定同一个项目窗口，保留操作前后截图、截图缩放比例、换算后的触控坐标和状态变化。单独看到界面或命令成功都不足以判定玩法通过。

在引擎仓库运行以下命令。首次构建会还原依赖，已有缓存时可加 `-Offline`。构建名需使用新目录。

```powershell
.\scripts\Build-MG0.ps1 -BuildName dy-local
node tests/MG0/minigame.test.mjs out/mg0/dy-local douyin
```

使用[官方抖音开发者工具](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/dev-tools/developer-instrument-update-and-download)按小游戏类型导入 `douyin/`，选择测试号。本机验证只需要编译与模拟器。记录 IDE 与基础库版本、项目编译结果和 `[MG0]` 日志中的 `canvas → byte-test → state → ready`。确认 `managed=true`、`storage=true`。依次验证点击琥珀、误点天蓝、重试、保留缓存并重启、恢复 1 / 3、点击薄荷绿与天蓝、发送、再次重启仍已通关。若失败，保留首条错误、阶段与版本，分别跟踪官方模拟器和真机。
