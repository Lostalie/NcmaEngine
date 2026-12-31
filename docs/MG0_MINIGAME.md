# MG.0 · 微信、抖音与快手小游戏 WASM 验证

**2026-12-31 · 微信优先，抖音与快手同步验证。** 三端分包工程在 Node 模拟宿主中运行同一份 C#《灯塔控制台》。[抖音官方模拟器](MG0_DOUYIN.md)已在 MG0-IDE 版通过玩法与存档复测，[快手工具 2.0.6](MG0_KUAISHOU.md)已通过工程导入验证，客户端运行另验。M15 的 Android 2D 首发计划不变。

[路线图](ROADMAP.md) · [M15](M15_IMPLEMENTATION_PLAN.md) · [构建入口](../scripts/Build-MG0.ps1) · [分包器](../scripts/Build-MG0.mjs) · [三端测试](../tests/MG0/minigame.test.mjs)

## 复建和验收

在仓库根目录使用 PowerShell。本次使用 .NET SDK 9.0.315、Mono browser-wasm 8.0.28、Node 24.13.0 和 npm。首次运行需能还原 NuGet 与 npm 依赖。缓存位于 `out/mg0`，再次离线构建可加 `-Offline`。每次选择一个新目录。脚本只做本机发布、组包和测试，不启动 IDE 或上传。

```powershell
.\scripts\Build-MG0.ps1 -BuildName local01
.\scripts\Build-MG0.ps1 -Offline -BuildName local02
node tests/MG0/minigame.test.mjs out/mg0/local02
.\scripts\Build-MG0.ps1 -Offline -Platform kuaishou -BuildName ks-local
node tests/MG0/minigame.test.mjs out/mg0/ks-local kuaishou
```

输出位于 `out/mg0/<构建名>`。`-Platform` 默认值 `all` 同时生成 `wechat/`、`douyin/`、`kuaishou/` 三个工程，也可指定其中一个平台单独构建和测试。各自的子目录就是导入根目录。`build.json` 记录体积和各文件 SHA-256，`reference.log` 与 `test.log` 留在工程外。

微信默认使用 `touristappid`，抖音不填写正式 AppID。可分别设置 `NCMA_WECHAT_APPID`、`NCMA_DOUYIN_APPID`。快手工程根目录自带 `project.config.json`，在[官方工具导入](https://open.kuaishou.com/miniGameDocs/gameDev/start/devtool.html)时沿用测试号 `kwai_game_test_appid`。只向获授权的目标提供正式标识。不要加入密钥或开发工具私有文件。

| 验证环境 | 本次证据 | 尚待确认 |
| --- | --- | --- |
| 直接运行 .NET WASM | 非对称 Transform 编解码、原行为、暂停、续玩、通关、坏档拒绝通过 | 反射裁剪仍报告 IL2026、IL2070，当前只覆盖固定样例 |
| 微信模拟宿主 | Node VM 执行微信工程，能用路径接口加载分包并读回 `amber`、`[1]`。微信官方工具 2.01.2510290 已用游客模式打开工程 | 官方模拟器运行、触控与性能需单独取证 |
| 抖音模拟宿主 | 回归屏幕坐标、横屏安全区、重复按下、旧档迁移、中断写入和坏档保护 | 设备异常与系统中断另测 |
| [快手工具和模拟宿主](MG0_KUAISHOU.md) | 2.0.6 已导入测试工程，显示 4,252.89 KB。离线回归通过两种加载方式、横屏触控和存档隔离 | 客户端 WASM、系统随机数、编译体积与设备恢复 |
| [抖音官方模拟器](MG0_DOUYIN.md) | 开发者工具 4.5.7、基础库 4.33.0 加载引擎分包和 C#，通过重玩、选错重试、关窗恢复 1 / 3、通关及重开 | 实际编译体积、峰值内存、客户端兼容性 |
| Android / iOS 客户端 | 均未进行小游戏真机验收 | 按平台分别记录客户端、系统、机型、基础库、启动、内存和存档 |

微信工具实测中，重新开启服务端口后，官方 CLI 的 `open` 返回成功，活动窗口标题与工程一致。`auto` 在打开窗口时报告 `d.on is not a function`，自动化 SDK 连接时没有取得 `SDKVersion`。独立调试副本也未收到本机启动回调，无法据此判断游戏是否已经执行。临时自动化端口和诊断接收器已关闭，交付工程不含回传代码。未进行上传、预览码生成或提交审核。

三套工程都通过了模拟分包中断重试、后台取消触控、跨按钮松手、检查点恢复、通关重启与重玩测试。负向用例覆盖坏档保留、缺少系统随机数和 SIMD 不可用。原 `Ncma.Mobile.Tests` 的 51 项本机回归通过。当前诊断构建依赖 .NET 反射元数据，尚未在安装 `wasm-tools` 的环境下做原生重链接和尺寸对比。

### 在官方工具中复核

1. 导入对应的小游戏目录，编译并查看控制台 `[MG0]`。依次检查 `canvas`、`byte-test`、`state`、`ready`。最后一项须有 `managed=true` 和 `storage=true`。若出现 `failure`，保留阶段、原因和基础库版本。仅画出首屏不能证明 C# 已运行。
2. 按住琥珀灯，切后台再回来并松手，确认不会误触。点击琥珀灯，检查 `checkpoint=amber`、`data=[1]` 与进度 1 / 3。点击天蓝灯触发失败，再点重试，确认仍为 1 / 3。
3. 保留本机存储，结束本次游戏再打开。确认 1 / 3，依次点薄荷绿、天蓝、发送信号。通关后再次打开，应保留通关状态。点击「再玩一次」才创建新局。
4. 分别记录首帧、首个可操作状态、加载失败重试、主包及分包编译尺寸、峰值内存。诊断日志的 `ms` 从 JS 入口计时，不含平台下载与启动。当前 Node 测试替代了画布、触控、文件、存储与平台 WASM 加载接口，不能测出真实宿主开销、中文显示或触控手感。

## 构建与运行时

- [CocosBuilder 发布器](https://github.com/cocos2d/CocosBuilder/blob/v3.5.0/CocosBuilder/ccBuilder/CCBPublisher.m)提供按发布目标组织输出、复用已有产物的思路。微信原生代码分包与 Brotli 选项见 [Cocos Creator 微信发布文档](https://docs.cocos.com/creator/3.8/manual/zh/editor/publish/publish-wechatgame.html)。本实现保留 NcmaEngine 的 World、脚本和关卡，不依赖 Cocos 运行时。
- 主包包括 [Canvas 2D 诊断界面](../platforms/MiniGame/probe/host.js)、触控、生命周期、存档、分包重试及 [84 字节的 WASM 探针](../platforms/MiniGame/probe/bytes.wat)。先对一批字节求和，再加载 `engine` 分包。微信使用 `wx` / `WXWebAssembly`，抖音使用 `tt` / `TTWebAssembly`。工程布局参考[微信小游戏示例](https://github.com/wechat-miniprogram/minigame-demo/blob/master/miniprogram/game.json)和[抖音分包说明](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/framework/subpackages/basic)。
- [快手入口](../platforms/MiniGame/probe/kuaishou.js)使用 `ks` 和[原生分包](https://ks-game-docs.kuaishou.com/minigame/guide/basic-function/subpackages.html)。检测到 `KSWebAssembly.instantiate` 时按路径加载，否则通过标准 WebAssembly 接口实例化包内字节。两种方式共用一份原始 `.wasm`。
- [运行时适配](../platforms/MiniGame/probe/runtime.js)将 .NET JS 模块静态打包。托管程序集按清单合并后压缩，解压一次并用视图分段。微信与抖音的原生 WASM 使用 Brotli，先校验还原结果，再复用较小的有效 SDK 产物或按内容摘要缓存的版本。仅构建快手时，分包器跳过 Brotli 处理。Mono 的 MIME 提示源于本地路径加载，当前没有 HTTP 流式加载。
- 在仅支持文件路径的宿主上，直接实例化从 SDK 提取的异常处理和 SIMD 检测模块。缺少所需能力或系统随机数接口时，界面报错并停止启动。离线测试覆盖标准接口与受限接口两条路径。抖音文档注明 `TTWebAssembly` 从基础库 3.7.0.0 支持包内 `.wasm.br`，同时注明 iOS 暂不支持 SIMD，见[抖音性能优化](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/guide/minigame/optimization)。当前候选依赖 SIMD，抖音 iOS 需另验兼容构建。
- [C# 入口](../tests/MG0/Managed/Probe.cs)复用 [原脚本](../tests/M12/Console.cs)、MobileGame、FlatContent 和 M15 A 版 32,250 字节的 [固定关卡](../tests/MG0/Managed/Relay-A.ncma)，启动时校验原文件摘要。WASM 解释器曾在反射构造 TransformData 时读错旋转，浏览器目标改为显式读取向量与四元数，保留形状检查、值验证和规范化回写。其他目标沿用原路径。
- JS 只提交动作，C# 经原触控入口和固定步处理。存档沿用 C# 外层格式，JS 按平台、项目和槽位隔离并读回校验。微信与快手使用各自的键值存储。抖音提供用户数据目录时交替写入两份文件，首次迁移须先经 C# 校验旧档。重启区分刚开局、已达检查点和已通关。当前使用系统字体，未接入原字体、音频、完整 UI、远程资源、联网插件或通用编辑器导出。

## 本机体积记录

下表为 `MG0-Three-KS` 的本地目录大小，包括许可证和工程配置。快手单独构建 `MG0-KS3` 与三端构建的快手目录逐文件 SHA-256 一致。官方编译大小及下载量须另测。先前的抖音模拟器结果仅对应 [MG0-IDE 版](MG0_DOUYIN.md)。

| 项目 | 原始字节 | 组包字节 | 变化 |
| --- | ---: | ---: | ---: |
| Mono 原生 WASM（微信、抖音） | 2,920,688 | 951,407 | −67.4% |
| Mono 原生 WASM（快手） | 2,920,688 | 2,920,688 | 0% |
| 24 份托管程序集 | 2,506,232 | 981,779 | −60.8% |

| 目标 | 主包字节 | 引擎分包字节 | 总字节 |
| --- | ---: | ---: | ---: |
| 微信 | 12,304 | 2,372,549 | 2,384,853 |
| 抖音 | 12,248 | 2,372,549 | 2,384,797 |
| 快手 | 13,130 | 4,341,830 | 4,354,960 |

### 可选的本机画面检查

通过本机 Canvas 2D 画出启动、失败、续玩、通关和重启五种状态，抖音与快手各额外绘制一张横屏安全区用例，写入 `frames/`。这些离线画面与官方模拟器截图分开记录。本次使用 Windows 微软雅黑，仅供本机绘制，字体和测试绘图库均未随游戏分发。

```powershell
npm.cmd install --prefix out/mg0/canvas --ignore-scripts --no-audit --no-fund --save-exact @napi-rs/canvas@0.1.80
$env:MG0_RENDER = '1'
$env:MG0_FONT = 'C:\Windows\Fonts\msyh.ttc'
node tests/MG0/minigame.test.mjs out/mg0/local02
```

后续进入 [MG.1 项目构建](MG1_MINIGAME.md)，沿用本机已验证的 .NET 8 WASM 目标。快手客户端验收延期。微信官方模拟器实测、各端真机、缺少 SIMD 或异常处理时的兼容运行时继续单列。
