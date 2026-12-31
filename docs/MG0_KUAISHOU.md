# MG.0 · 快手小游戏

**2026-12-31 · 快手小游戏开发者工具 2.0.6 已成功导入工程。** 工具识别测试号和本地代码 4,252.89 KB，确认「自动适配微信小游戏」未勾选。快手、微信和抖音共用《灯塔控制台》的 C# 脚本、关卡、固定步和存档格式。快手使用原生 `ks` 入口。工程导入与客户端玩法运行分开验收。

## 工具实测与修复

**客户端实测延期。** 保留 2.0.6 的工程导入和离线运行记录，未上传、生成真机预览码或提交审核。后续 [MG.1](MG1_MINIGAME.md) 只在本机模拟宿主复验，未改动已导入的 MG.0 副本。

首次导入 `MG0-KS1` 时，工具明确提示根目录缺少 `project.config.json` 并拒绝导入。即使已指定测试 AppID 和 `game.js`，此版本仍要求项目配置。旧离线测试曾反向断言文件不存在，现已改为校验文件清单、项目名、测试号、`compileType=game` 和 `engine_type=frog`。

补齐文件后，工具打开工程并列出 `engine/`、`bytes.wasm`、`game.js`、`game.json`、`host.js` 和 `project.config.json`。导出器按工具实际回写的字段及格式生成配置。在本机测试副本同步最新托管程序集后，全部 11 个文件均与重新构建的 `MG0-KS3` 一致。导入结果与本地配置见交付包 `ide/project-import.jpg`、`ide/local-options.jpg`。

本机项目工具栏显示「上传」「真机预览」「真机调试」。工具的本地配置页仅有微信适配选项，未找到桌面模拟器入口。编辑器打开、文件大小和离线测试都不能证明快手客户端执行了 WASM。

## 导入测试工程

1. 使用修正后的 `MG0-Kuaishou-IDE.zip`，解压后选择内层 `kuaishou/` 目录。已导入的本机副本位于 `out/mg0/MG0-KS-IDE/kuaishou/`。根目录须直接包含 `game.js`、`game.json` 和 `project.config.json`。
2. 在[快手小游戏开发者工具](https://open.kuaishou.com/miniGameDocs/gameDev/start/devtool.html)中登录并导入工程。没有正式 AppID 时，可在导入框填写官方测试号 `kwai_game_test_appid`。保留原生快手入口，无须开启「自动适配微信小游戏」。本次构建未写入账号、正式 AppID 或工具私有配置。
3. 获授权后使用「真机调试」，用手机快手扫码运行。查看控制台中 `[MG0]` 的 `canvas → byte-test → state → ready`。记录 `wasmMode`，确认 `platform=kuaishou` 且 `module`、`managed`、`storage` 均为 `true`。出现 `failure` 时保留最早的 `reason`、工具版本和设备信息。
4. 点击琥珀，检查 `amber`、`[1]` 与 1 / 3。选错天蓝后重试，保留存储关闭工程并重开。恢复到 1 / 3 后，依次点击薄荷绿、天蓝、发送信号。再次重开应保留「已通关」，点击「再玩一次」回到 0 / 3。

## 独立构建

在引擎仓库根目录运行以下命令。每次用新的构建名。已有 MG.0 构建缓存时可加 `-Offline`。省略 `-Platform` 会生成并测试三个平台。

```powershell
.\scripts\Build-MG0.ps1 -Platform kuaishou -BuildName ks-local
node tests/MG0/minigame.test.mjs out/mg0/ks-local kuaishou
```

## 运行时选择

| 可用接口 | 日志 `wasmMode` | 行为 |
| --- | --- | --- |
| `KSWebAssembly.instantiate` | `ks-path` | 使用包内路径，分别实例化 84 字节探针、异常处理与 SIMD 检测模块、Mono 运行时 |
| 仅有标准 `WebAssembly.instantiate` | `standard-bytes` | 用 [readFileSync](https://open.kuaishou.com/miniGameDocs/gameDev/api/file/FileSystemManager.readFileSync.html) 读取包内二进制，再实例化 |
| 两者均不可用 | `unavailable` | 停止启动并显示错误，保留重试按钮 |

`KSWebAssembly` 的适配参考 [Cocos 社区的快手实践](https://forum.cocos.org/t/topic/161510)。两种加载方式均为待实机确认的候选。运行时按实际接口选择，同一次启动中保持一致。检测失败时不会用另一套接口的检测结果掩盖错误。当前依赖系统随机数、WASM 异常处理和 SIMD，缺少任何一项都会阻止进入 C# 玩法。

主包使用横屏 [game.json](https://ks-game-docs.kuaishou.com/minigame/guide/framework/config.html) 和小写 `subpackages`。探针通过后调用 [ks.loadSubpackage](https://open.kuaishou.com/miniGameDocs/gameDev/api/subpackage/ks.loadSubpackage.html)，由平台执行 `engine/game.js`。快手分包只带一份原始 `dotnet.native.wasm`，避免依赖尚未核实的 `.wasm.br` 支持。24 份托管程序集仍压缩为 `assemblies.bin`。

触点使用 [clientX 和 clientY](https://open.kuaishou.com/miniGameDocs/gameDev/api/base/touch/Touch.html)。横屏收到[竖屏安全区](https://open.kuaishou.com/miniGameDocs/gameDev/api/base/system/ks.getSystemInfo.html)时，显示与命中检测共用同一坐标变换。进度写入[快手本地缓存](https://open.kuaishou.com/miniGameDocs/gameDev/basic-function/storage.html)，键以前缀 `ncma.mg0.kuaishou.` 隔离，写后立即读回校验。

## 浏览器补测

交付包中的 `browser/MG0-Kuaishou-Local.html` 可在本机浏览器中试跑。它使用快手工程的 `game.js`、`host.js`、引擎脚本、原生 WASM 和托管程序集，外层用浏览器画布、指针事件、本地存储和包内文件模拟 `ks`。测试页与正式工程分开存放，导入快手时只选 `kuaishou/`。

本次在本机回环地址运行，确认 `standard-bytes` 加载方式下 `module`、`managed`、`storage` 均为 `true`。点击琥珀后进入 `amber` 检查点，误选天蓝触发 `menu.pause`。重试并重载后恢复 1 / 3 和状态字节 `[1]`。再选择薄荷绿、天蓝、发送，进度依次为 2 / 3、3 / 3、已通关。再次重载仍为 `menu.title` 且 `completed=true`。该结果不涵盖快手客户端文件系统、`KSWebAssembly` 和真实分包下载。

## 本机结果与边界

- 快手单独构建 `MG0-KS3` 和三端构建 `MG0-Three-KS` 的 11 个快手工程文件 SHA-256 逐一相同。主包 13,130 字节，引擎分包 4,341,830 字节，合计 4,354,960 字节。按[快手代码包说明](https://open.kuaishou.com/miniGameDocs/gameDev/framework/code-package)的主包 6 M、总包 30 M 规则做目录预检。工具显示的本地代码大小与目录字节数按 1,024 换算后吻合。实际下载、启动耗时及峰值内存另测。
- `reference.log` 记录 .NET WASM 对照。`test.log` 与 `kuaishou-test.log` 记录普通测试和绘图复测。Node VM 执行真实 WASM 和 C#，模拟平台 API、分包、触控及缓存。`frames/` 中的 6 张 PNG 由本机 Canvas 绘制。
- 已覆盖分包中断重试、跨按钮松手、切后台取消、错误触点、横屏安全区、选错重试、关卡续玩、通关重开、重玩、两种加载方式间的进度兼容和三端存档隔离。坏档、写入失败、回读不符、空模块及能力缺失均未误报启动成功。
- 本机 Mono 提示 MIME 类型不匹配，回退到 ArrayBuffer 实例化。客户端还需核对接口可用性、横屏遮挡、中文字体、前后台恢复及跨版本存档。
