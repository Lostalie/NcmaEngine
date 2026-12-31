# M15 · Android Vulkan《路灯守卫》

**单角色 3D 实验目标，首发范围仍为 [Android 2D](M15_ANDROID.md)。** 从 M12 的同一份 v2 工程、关卡及 C# 行为构建测试 APK。Android 15 x86_64 模拟器已跑通移动存档、相机、后台恢复、覆盖续玩、受伤重试和通关。ARM64 库已入包，真机另验。

[本地测试包使用说明](M15_ANDROID_KIT.md) · [窗口与离屏诊断](M15_ANDROID_VULKAN.md) · [M15 验收范围](M15_IMPLEMENTATION_PLAN.md#m156-联合验收)

## 从编辑器构建

1. 在源码工作区准备下文的离线工具。打开可信的 `Guard/Relay.ncmaproject`，保存关卡、项目脚本和 Release 配置。本机开发版位于 `out/m14/m15local/Release/android/editor/NcmaEngine.exe`。
2. 选择「文件 → 构建设置」，指定新输出目录，在 Android 目标路径中填写 [Guard-A.ncexport](../tests/M15/Guard-A.ncexport) 的绝对路径。留空走 2D 配方。目标文件放在 Windows 配置目录外。
3. 选择「Android 只读预检」，核对应用 ID、版本、入口、进度槽、脚本、模型、材质、许可和目标目录。确认后选择「确认并生成测试 APK」。导入与烘焙在确认后进行，因此 3D 路径只提供完整构建。更改输入或目录后需要重新预检。
4. 覆盖升级测试用 [B 版副本生成脚本](../tests/M15/New-GuardUpgrade.ps1) 和 [Guard-B.ncexport](../tests/M15/Guard-B.ncexport)。B 调换关卡清单次序，角色和地面标记从青色变为蓝色。项目 ID、`game` 槽、`yard` 关卡和 `amber` 检查点不变。A、B 都用进度格式 2，应用版本从 1 升到 2。旧格式迁移另由《灯塔控制台》A → D 覆盖。

## 边界与实现

| 部分 | 本机验证范围 |
| --- | --- |
| 目标 | `AndroidVulkan`，`org.ncma.m15.guard`，最低声明 API 31，目标 API 34，Vulkan 1.2，横屏。游戏不申请权限。Android Canvas 仍从 API 26 起单独构建 |
| 预检 | [视图与材质检查](../managed/Ncma.Editor.Services/AndroidSceneExport.cs)使用已保存的中立 `Scene3DWithHud`、Jolt、全视口透视相机、单个主方向光和共用 HUD。每关 1～512 个网格对象，最多 1 个角色与 1 个蒙皮网格。每个网格使用明确的不透明材质。纹理、环境包、动画图、额外项目插件和桌面专用视图均不在范围内 |
| 内容 | [构建服务](../managed/Ncma.Editor.Services/AndroidSceneBuild.cs)只从已核验的本机 SDK 调用模型导入器。`Assets/content.ncma` 保留关卡、绑定和移动 HUD，`Assets/scene.ncpak` 通过 [NCP1](../managed/Ncma.Assets.Runtime/RuntimeAssetPackage.cs) 校验项目、包摘要、资源摘要及依赖。APK 不携带 FBX、作者脚本源或桌面工具 |
| 运行时 | [MobileGame](../managed/Ncma.Mobile.Scene/MobileGame.Scene.cs)并行准备冷启动元数据。资源租约、物理、姿态、脚本和唯一的权威 World 由游戏线程持有。纯静态标题跳过角色和动画会话。关卡停止后先解除物理参与者再释放 Session，允许死亡后反复重试 |
| 渲染 | [呈现数据](../managed/Ncma.Mobile.Scene/ScenePresentation.cs)复用跟随相机插值快照。渲染线程只读取最新提交的副本。[Vulkan 路径](../platforms/Android/Vulkan/ScenePlayer.cpp)复用 M14 设备和资源，GPU 计算蒙皮，1024² 深度阴影、HDR 与色调映射，内部尺寸上限 1600 × 900。无可见物体时仍清屏并呈现。HUD 由上层 Canvas 绘制 |
| 操作 | [移动输入](../managed/Ncma.Mobile.Scene/MobileGame.Controls.cs)在安全区内复用 960 × 540 逻辑坐标。左摇杆按相机朝向映射八向移动，右侧拖动绕角色旋转，攻击和闪避分别跟踪触点。系统取消、失焦和表面丢失会清空输入。移动版本只在命中提交后派发一次提示音 |
| 插件 | Jolt 与动画数值库由引擎构建、绑定和释放。Vulkan 是目标宿主的绘制实现。三者均不作为可安装的项目插件。联网属于可选的开发层插件，本例未启用 |

## 复建

在仓库根目录使用 Windows x64 PowerShell 7.3 以上。先按 [Android 工具配置](M15_ANDROID.md#从编辑器生成-apk) 准备 SDK、JDK、.NET Android 工作负载、离线源和本地签名环境。另需 NDK 23.1.7779620、CMake、Ninja、`glslc` 和 `spirv-val`。使用可信的 Windows 游戏 SDK 离线烘焙 FBX。新机器可用 [Windows 开发版构建脚本](../scripts/Build-M14Windows.ps1) 生成 SDK。已有开发目录无需重建。

```powershell
$root = (Get-Location).Path
$local = "$root\out\m15"
$examples = "$root\out\m14\main2\Release\examples"
$sdk = "$root\out\m14\m15local\Release\android\sdk"
$vs = 'C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\CommonExtensions\Microsoft\CMake'
$check = (New-Item -ItemType Directory -Path "$local\guard-check").FullName
./scripts/Build-AndroidSceneNative.ps1 `
    -Ndk "$env:ANDROID_HOME\ndk\23.1.7779620" -ShaderTools "$root\out\m14\tools\vk\Bin" `
    -GameSdk $sdk -CMake "$vs\CMake\bin\cmake.exe" -Ninja "$vs\Ninja\ninja.exe"
dotnet build managed/Ncma.Android.Tool -c Release --artifacts-path "$check\host" --source "$local\feed" -p:NuGetAudit=false
$tool = "$check\host\bin\Ncma.Android.Tool\release\Ncma.Android.Tool.dll"
./tests/M15/New-GuardUpgrade.ps1 -Guard "$examples\Guard" -Output "$check\Guard-B"
$a = @("$examples\Guard\Relay.ncmaproject","tests/M15/Guard-A.ncexport","$check\A")
$b = @("$check\Guard-B\Relay.ncmaproject","tests/M15/Guard-B.ncexport","$check\B")
dotnet $tool plan @a
```

确认可信工程及输出后，按每次预检返回的 `Hash` 单独构建。`scene-tools.json` 由 [原生构建脚本](../scripts/Build-AndroidSceneNative.ps1) 写入引擎的 `out/android`。它记录 SDK 清单、两套原生库和许可文件摘要。工具链变更后重新预检。`build.json` 记录 APK、内容、原生文件和资源包摘要。文件路径和签名环境参与构建，因此完整 APK 摘要用于识别具体成品。

```powershell
$approved = Read-Host '输入已核对的 A 版 Hash'
dotnet $tool build @a $approved
dotnet $tool plan @b
$approved = Read-Host '输入已核对的 B 版 Hash'
dotnet $tool build @b $approved
./scripts/Test-AndroidUpgrade.ps1 -Previous $a[2] -Next $b[2]
dotnet build managed/Ncma.Mobile.Tests -c Release -p:NcmaScene=true --artifacts-path "$check\scene-tests" --source "$local\feed" -p:NuGetAudit=false
dotnet "$check\scene-tests\bin\Ncma.Mobile.Tests\release\Ncma.Mobile.Tests.dll" $examples $sdk $a[2] $b[2]
```

在明确指定的空白专用模拟器运行。测试脚本要求名称 `M15`、API 35、x86_64、1080 × 1920，横屏可用区域 1920 × 1032，支持 Vulkan 的主机 GPU。`$serial` 必须是该模拟器的序列号。会安装测试 APK，写入测试存档，执行触控、强停、后台恢复与覆盖升级，采集游戏截图和该进程日志。短测可省略 `-Minutes`。不清除已有应用，不操作真机。

```powershell
./scripts/Test-AndroidGuard.ps1 -Serial $serial -GameDirectory $a[2] -UpgradeDirectory $b[2] `
    -Output "$check\run" -Starts 5 -Cycles 20 -Minutes 30 -MultiTouch
```

## 本机证据

**工程与内容**　项目 `4450a298-f2f3-43c7-a62d-8978901decb9`。只读预检列出 3 份 FBX、3 份元数据和 11 份材质。A 为 71,453 字节，B 为 71,455 字节。烘焙后的两份 NCP1 分别为 278,232 和 278,233 字节，各含 29 个条目，包括 8 段动画、1 套骨骼和 1 个蒙皮网格。角色上传 816 个顶点、1,380 个索引和 16 个关节。两个静态网格分别为 24 / 36 和 120 / 180 个顶点和索引。

| 本地版本 | APK 字节 | APK SHA-256 |
| --- | ---: | --- |
| A · `out/m15/next/guard-A4` | 13,904,824 | `05D0A245752086DA1A13C56474A296E8C9118A187DEE24952F5EA2A83B02FB2E` |
| B · `out/m15/next/guard-B4` | 13,904,824 | `DFAA4E903B745CDF2502019EBA42852E29DA6FAFB769F8B368C80011DFFD9951` |

- **工具与主机**　[Windows 对照测试](../tests/M15/GuardRuntime.cs)读取 APK 中的真实内容并通过 42 项检查，包括跨项目包、摘要损坏、多点输入中断、重试、命中和通关重开。[负例](../tests/M15/Test-AndroidContracts.ps1)核对场景、签名记录、清单、降级与统计完整性。编辑器菜单生成的 A 版与命令行的内容、资源包和 6 个原生库摘要一致。
- **启动对照**　同一模拟器的 B 版按每组 5 次强停冷启、首装另计。增加分段计时后的原版、只裁剪框架版和并行准备版，`am start -W` 中位数分别为 6,403、6,224 和 5,329 毫秒，进程到 Vulkan 首次提交分别为 6,711、6,569 和 5,592 毫秒。目录依次为 `out/m15/next/guard-time-stats`、`guard-trim-stats`、`guard-paired-stats`。原 APK 35,228,637 字节，框架裁剪后减少 60.5%。上述为中间实验，独立于最终 A → B 数据。
- **测量口径**　`TotalTime` 记录 Android 活动启动。`launch=present` 从系统记录的进程开始时间计到首次成功提交。`input` 至 `world` 记录首触到活动关卡首次提交。`pacing.log` 统计连续游玩中成功提交的时间间隔，每 600 个样本一组，首尾不完整分组不参与汇总。重建表面或改变游戏输入代次时重新计时。P50、P95、P99 取 0.5 毫秒桶上界。超过 1/30 秒的数量与最长连续段单列。GPU 执行时间和显示刷新间隔未测。

### A → B 全流程

使用 API 35 x86_64 专用模拟器，主机显卡为 NVIDIA GeForce RTX 5060 Ti。内容区 1920 × 1032，3D 内部尺寸 1600 × 860，HUD 使用 960 × 540 逻辑坐标。数据来自 `out/m15/next/guard-run4` 的 `result.json`、`pacing.log`、`soak.log`、分段日志和原始截图。

- **冷启动**　首次安装 A 后活动启动 6,284 ms，保留缓存强停 5 次为 5,152、5,111、4,975、4,841、4,843 ms，中位数 4,975 ms，最慢 5,152 ms。进程启动到首次成功提交中位数 5,300 ms，最慢 5,465 ms。覆盖安装 B 后首次启动为 5,368 ms。A 版点开始、B 版点继续，到首次提交活动关卡分别为 1,053 和 949 ms，各测一次。3D 仍有约一秒的首次进关等待。
- **B 版单独复测**　在已通关的同一模拟器重新装回表中 B 版，首次启动单列 5,902 ms。之后强停冷启动 5 次为 5,650、5,216、5,249、5,188、5,144 ms，中位数 5,216 ms，最慢 5,650 ms。首次 Vulkan 提交中位数 5,516 ms，最慢 5,797 ms。数据见 `out/m15/next/guard-b4-cold/result.json`。
- **触控与恢复**　同时按住摇杆和相机区，移动到琥珀灯。转动视角后同进程往返后台 20 次，每次恢复的逻辑步与暂停时一致。每次均重新建立窗口并提交 16 个关节与阴影。选定中央区域按 6 像素间距取样，任一通道相差超过 35 计为变化。转动后变化 59.82%，恢复后与转动图相比变化 0.20%。
- **升级与通关**　在暂停页强停，保留数据安装 B。角色从青色变蓝色，继续到 `yard/amber`。持续运行后越过危险线，生命从 100 降至 50、0。重试回到检查点，生命恢复到 100。攻击产生 1 次命中和 1 次成功的提示音播放请求。完成后再强停重开，标题保留通关状态。模拟器关闭声音输出，未做听感判断。
- **持续运行**　在检查点保持 Jolt、动画、GPU 蒙皮和阴影运行 1,800.33 秒。末次逻辑步 108,037。每分钟取总 PSS，共 31 个样本。起点 109,773 KiB，采样最大值 128,902 KiB，末次 118,110 KiB。与继续画面相比，持续运行后变化 0.13%，重试后变化 0.10%。
- **Windows 对照**　[DX11 参考图与取样规则](M15_IMPLEMENTATION_PLAN.md#本机联合验收记录)按到达检查点与读档重生两种状态检查。琥珀灯、薄荷灯和角色的颜色区域中心，A 版偏移分别为 4.13、1.17、5.77 个逻辑像素，B 版为 13.15、9.37、3.05。六处均小于 25。记录见 `out/m15/next/reference-guard-run4.json`。

| 提交统计 | 完整组 / 间隔数 | 平均 ms | P50 / P95 / P99 上界 ms | 最长 ms | 超过 1/30 秒 | 最长连续数 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 全程 | 179 / 107,400 | 16.708 | 17 / 19 / 20.5 | 302.554 | 93（0.087%） | 3 |
| 单独查看首组之后 | 178 / 106,800 | 16.704 | 17 / 19 / 20.5 | 99.826 | 89（0.083%） | 3 |

第一组从首次继续后的场景提交开始，覆盖截图时段。最长间隔发生在这一组，尚未定位原因。全程数据保留该组。完整组共覆盖 1,794.42 秒，尾部不足一组的样本不计入分位数。宿主机同期有开发操作，模拟器结果只能作为本机基线。

### 熄屏、进程退出和宽屏复测

专用模拟器另跑 `-Starts 1 -Cycles 2 -MultiTouch -Recovery -Wide`，原始记录在 `out/m15/next/guard-recovery`。以下检查不并入长测。

1. A → B 续玩后，模拟器熄屏。第 138 步暂停，释放 Vulkan 窗口。唤醒后同进程仍从第 138 步继续，重建窗口后的首次提交有 16 个关节和阴影。
2. 继续到第 196 步进入后台，确认暂停和释放窗口后，用 `am kill` 请求 Android 结束该样例。系统 `exit-info` 对进程 4984 报告 `KILL BACKGROUND`。不强停再次启动，新进程 5239 读回 `yard/amber`，继续后生命 100、命中 0。未制造真实低内存或操作安全锁。
3. 受伤并重试后，窗口从 1920 × 1032 切到 2400 × 1032，渲染目标由 1600 × 860 变为 1600 × 688。点按新攻击中心 (1880, 581)，滑动转向，再恢复原尺寸。命中仍为 1，`yaw=0.887`，全程仅一次 `cue=impact played=True`。完成后重开保留通关状态。两次变宽与恢复的运行记录分别在 `guard-wide/restart.log` 和 `guard-recovery/recovered.log`。

### 空视图回归

在新的 B 版副本生成命令中增加 `-EmptyTitle`，只把标题相机的图层掩码设为零，走独立预检和构建。使用 `Test-AndroidGuard.ps1 -EmptyTitle` 指定这个测试包。标题载入两个网格，帧记录为 `meshes=2 draws=0 joints=0 shadow=0`，仍能清屏和绘制 HUD。两次恢复、重试、命中、通关与重启通过。回到标题的截图没有残留上一帧战斗场景。结果见 `out/m15/next/guard-empty`。该测试变体未放入交付 ZIP，测完已恢复普通 B 版。

**仍需验证**　模拟器使用主机 GPU。ARM64 真机、最低版本兼容性、锁屏和进程回收、驱动丢失、音频焦点与实际听感、温升和持续功耗分开记录。NDK 23 的 CMake 工具链仍报告旧最低版本的兼容性弃用提示。未交付 AAB、应用商店签名、联网或通用移动 3D 支持。
