# M15 · Android Vulkan 窗口与呈现

**构建实际项目请看 [《路灯守卫》A/B](M15_ANDROID_GUARD.md)。** 本页保留离屏回读与窗口重建的独立诊断步骤，便于分别定位设备、表面和关卡问题。

**2026-12-31 · 两条路径通过本机验证。** [可见窗口与深度](#可见窗口与深度)使用可旋转、可缩放的《落日灯塔》样例。[离屏测试](#复用范围)检查两个尺寸、六帧和 54 个采样点。两者均独立于 [Android 2D 开发版](M15_ANDROID.md)，不替换《灯塔控制台》或读取其存档。

## 复用范围

- [共享设备层](../engine/source/plugins/portable/vulkan/Device.cpp)处理设备选择、纹理、绘制通道、交换链和呈现。[Android 窗口适配](../platforms/Android/Vulkan/AndroidSurface.cpp)对接 `ANativeWindow` 和 `VK_KHR_android_surface`。Win32 保留原来的窗口类型和不透明合成要求。
- 本机首次创建交换链时收到 `Opaque surface required.`。Android 路径现在优先选择 `OPAQUE`，仅在表面明确支持时才回退到 `INHERIT`，由原生窗口决定合成。NDK r23 使用兼容的函数指针转换和版本宏。
- [独立测试](../tests/M15/AndroidVulkan.cpp)在 NativeActivity 进程内使用两个先后创建和释放的 `AImageReader` 窗口，各自创建引擎设备。每个窗口按不同红色分量清屏三次，逐帧从消费者端获取 RGBA。按实际行跨度检查四角、四边中点和中心，每个通道允许相差 1。测试窗口独立于 Activity 的可见窗口。
- 诊断包 `org.ncma.m15.vulkan` 链接 `vkResetQueryPool`，构建目标和最低版本为 API 31，编译清单使用平台 34。保留 2D 游戏的最低 API 26。两个包的应用标识、进度和安装目录独立。

## 本机复测

在源码根目录用 PowerShell 7.2 以上执行。准备 Android SDK、Build Tools 35.0.0、NDK 23.1.7779620、JBR 和 [2D 本机构建](M15_ANDROID.md#从编辑器生成-apk)生成的开发密钥及构建记录。构建脚本只写新目录。复测脚本要求使用名为 `M15` 的专用模拟器，拒绝真机序列号。

```powershell
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
$env:JAVA_HOME = 'F:\AndroidStudio\jbr'
$probe = "out\m15\gpu-$(Get-Date -Format yyyyMMdd-HHmmss)"
./scripts/Build-AndroidVulkanProbe.ps1 -Ndk "$env:ANDROID_HOME\ndk\23.1.7779620" -Output $probe
```

本机已有 API 35 的 M15 AVD。用单独的 PowerShell 窗口启动它。若宿主找不到 Vulkan 加载器，在该窗口临时加入已核验的本机 SDK 目录。以下命令不修改系统环境。

```powershell
$env:ANDROID_AVD_HOME = "$PWD\out\m15\devices"
$env:PATH = "$PWD\out\m14\tools\vk\Bin;$env:PATH"
& "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe" -avd M15 -port 5580 -no-window -no-audio -no-snapshot -no-boot-anim -gpu host -feature Vulkan -camera-front none -camera-back none
```

等开机完成后回到构建窗口。`-GameDirectory` 指向可信的本地 2D 输出目录，用其中的 `build.json` 比对签名。只安装和停止诊断应用，保留游戏与存档。

```powershell
./scripts/Test-AndroidVulkanProbe.ps1 -Serial emulator-5580 -ProbeDirectory $probe -GameDirectory out/m15/editor-C
```

[构建脚本](../scripts/Build-AndroidVulkanProbe.ps1)分别编译 x86_64、arm64-v8a。[复测脚本](../scripts/Test-AndroidVulkanProbe.ps1)检查包名和签名，限定本次启动时间、进程和日志标签，再核对两个尺寸、六个有序帧以及最终通过标记。超时、崩溃或缺帧均按失败处理。

## 实测与后续

- 两轮使用同一包，SHA-256 为 `c4a7abbf371e87fd0a8fb1ecc754c420f74f5299eef51f942ae295b0419dc056`。本机日志为 `out/m15/gpu7-sdk.log` 和 `out/m15/gpu7-repeat.log`。宿主 GPU 为 NVIDIA GeForce RTX 5060 Ti，报告 Vulkan 1.3.0。模拟器记录过打开 rendernode 失败，随后两轮都完成了呈现和回读。
- 每轮依次验证 192 × 108 和 256 × 144，两个尺寸的前三帧首像素依次为 `(64,127,223,255)`、`(127,127,223,255)`、`(191,127,223,255)`。Windows 侧用 MSVC 对 Device、Resources、Pipeline 和 Win32Surface 做了 `/Zs /W4 /WX` 编译检查。此次未重新验收 Windows Vulkan 运行画面。
- 窗口适配完成后重新编译并运行了上述回归。`out/m15/gpu8/probe.apk` 的 SHA-256 为 `ac9b85114cc24fb9c90827e4a4e96fd1748a7f3ec007f640a2c66ec8093e283b`。两个尺寸和六帧回读仍通过，见 `out/m15/gpu8-regression.log`。

## 可见窗口与深度

[《落日灯塔》](../tests/M15/Window/WindowActivity.cs)为独立的 .NET Android 开发测试应用。包名 `org.ncma.m15.window`，最低 API 31，使用本地开发密钥，包含 arm64-v8a 和 x86_64。安装后打开 Ncma Lighthouse，单指横向拖动旋转，双指捏合拉远。切后台再返回可继续观察原视角。测试不需要网络或存储权限。

[窗口宿主](../platforms/Android/Vulkan/VulkanSurfaceView.cs)在前台取得有效 Surface 后启动渲染线程，用 Choreographer 驱动，合并过期的帧请求。暂停、尺寸变化或 Surface 销毁时停止帧回调，等渲染线程归还原生窗口，再按需创建下一代设备。视角和活动时间独立保存。该逻辑覆盖同进程恢复。

[场景数据](../tests/M15/Window/Island.cs)在 C# 中一次性生成，通过测试专用 v1 接口批量上传 14,856 个顶点。每帧只提交相机与时间。[绘制代码](../tests/M15/Window/WindowScene.cpp)复用引擎的 Geometry、Tone 和 Ui 管线。网格写入 HDR 颜色和 D32 深度，天空及海面合成后再绘制带中文的 HUD。Android 字形仅在创建 HUD 纹理时栅格化。没有引入第二套游戏 World。

### 构建与复现

沿用前文 PowerShell、M15 AVD、开发签名和 SDK 设置。`glslc` 与 `spirv-val` 来自本机 M14 工具目录。以下路径按本工作区给出。先启动专用 M15 模拟器，再运行最后一条命令。其他设备不参与。

```powershell
$env:DOTNET_CLI_HOME = "$PWD\out\m15\dotnet-home"
$env:NUGET_PACKAGES = "$env:DOTNET_CLI_HOME\.nuget\packages"
$env:DOTNETSDK_WORKLOAD_PACK_ROOTS = "$PWD\out\m15\tools;$env:ProgramFiles\dotnet"
$window = "out\m15\window-$(Get-Date -Format yyyyMMdd-HHmmss)"
./scripts/Build-AndroidVulkanWindow.ps1 -Ndk "$env:ANDROID_HOME\ndk\23.1.7779620" -ShaderTools out/m14/tools/vk/Bin -OfflineSource out/m15/feed -Output $window
./scripts/Test-AndroidVulkanWindow.ps1 -Serial emulator-5580 -WindowDirectory $window -GameDirectory out/m15/editor-C -Pinch -Cycles 5
```

[构建脚本](../scripts/Build-AndroidVulkanWindow.ps1)验证六个 SPIR-V 模块、两套原生库、包名、权限和签名。[回归脚本](../scripts/Test-AndroidVulkanWindow.ps1)在 `run-<id>` 下写入原始截图、进程日志和结果。`-Pinch` 使用本机 AVD 的多点触控槽位和坐标范围，其他输入配置可省略这个参数。运行前核实测试包来自可信本地构建。

### 2026-12-31 窗口结果

- **成品**　`out/m15/window6/window.apk`，28,624,963 字节，SHA-256 为 `9E9B0A93CE56CEB0A7BFF6A3725DF8E3FE70D20FEEC3E85E9E384A8EBF874C98`。Android 15 x86_64 模拟器使用宿主 RTX 5060 Ti。`run-4b5bea9f81b04950be047bf80843dab7` 保留本轮结果。
- **深度与 HUD**　独立 64 × 64 目标先画近红三角再画远蓝三角，中心保持红色，深度 0.989537，背景为 1。实际场景同时检查有效深度覆盖面积和最终颜色图的 HUD 标记。首次启动和 5 次恢复均通过。系统截图再独立检查左上角标记与画面中央的红色塔身。
- **横屏与交换链**　修复了 GPU 回读正确但屏幕画面旋转 90° 的错误。最终图按窗口坐标输出，由系统合成器处理旋转。只有支持 `IDENTITY` 的表面可用。该模拟器仍在横屏逐帧报告 `SUBOPTIMAL`。在系统负责旋转且窗口尺寸未变时继续复用交换链，`OUT_OF_DATE` 与实际尺寸变化仍重建。通过测试链接器包装统计真实调用，稳定窗口前 60 帧创建次数从 60 降到 1。创建次数不能换算成真机性能。
- **输入与恢复**　拖动后 yaw 从 −0.380 变为 0.794，模拟双指捏合后距离从 14.00 增至 16.95，连续 5 次同进程前后台切换均保持视角。比较中心区域的稀疏采样，红通道相差超过 45 的点在拖动前后占 31.59%，缩放后与最后恢复画面之间占 1.27%。海面持续变化，检查允许小幅漂移。
- **宽屏与回归**　专用模拟器屏幕从 1920 × 1080 切至 2400 × 1080 再恢复，Surface 从 1920 × 1032 变为 2400 × 1032 再恢复，yaw 保持 0.933。详见 `out/m15/window6/resize.log`。Windows 共享设备和 Win32 表面通过 MSVC 编译检查，未重跑 Windows Vulkan 画面验收。

**实际游戏接入**　[AndroidVulkan 实验目标](M15_ANDROID_GUARD.md)沿用同一窗口生命周期，另用正式的项目资源、触控、角色与存档。上述探针不参与游戏打包。ARM64 真机、设备丢失与验证层仍待验。
