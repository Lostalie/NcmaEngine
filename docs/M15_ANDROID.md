# M15 · Android 2D 开发版

**2026-12-31 · D 版**　Android 15 x86_64 模拟器已验证《灯塔控制台》A → B → C 逐版升级和 A → D 跨版续玩。D 版把第一盏灯改为金色，重排关卡清单，保留项目与检查点，双架构 APK 为 7,787,271 字节。**ARM64 真机另验。**

[路线图](ROADMAP.md) · [六阶段计划与 T01～T10](M15_IMPLEMENTATION_PLAN.md#m156-联合验收) · [宿主](../platforms/Android/Player/MainActivity.cs) · [导出器](../managed/Ncma.Editor.Services/AndroidExport.cs) · [自动检查](../managed/Ncma.Mobile.Tests/Program.cs) · [独立 Vulkan 表面测试](M15_ANDROID_VULKAN.md) · [测试包与截图说明](M15_ANDROID_KIT.md) · [独立的 Vulkan《路灯守卫》实验目标](M15_ANDROID_GUARD.md)

## 试玩和覆盖升级

四版共用本机开发证书和应用 ID `org.ncma.m15.relay`。在已授权的空白测试设备上选择一条路径。仅试玩时直接安装 D。升级时保留应用与数据。如已安装不同签名的同名应用，换一台测试设备。

**本轮交付 A → D。** 先在 A 版点亮第一盏琥珀灯，等保存提示，强停后重开并继续。用 D 版覆盖安装，点击「继续上次进度」。核对 v4、1 / 3、金色灯和「旧进度已迁移」。点天蓝灯，重试后第一盏灯仍亮。再依次点薄荷绿、天蓝和发送。强停后重开应保留通关状态。解压目录和复验命令见[测试包说明](M15_ANDROID_KIT.md)。

**保留路径 A → B → C。** 以下三版用于逐版验证设置、界面和备份，B、C 保留在原开发目录。

1. 打开 A 的「操作与声音」，输入显示名并调整总音量。返回标题，选择「开始游戏」，点亮琥珀灯，检查左下角出现「进度已保存」。
2. 切后台再回来，点天蓝灯触发「信号中断」。点「重试本关」，核对显示 1 / 3。强停进程再打开，选择「继续上次进度」。
3. 用 B 覆盖安装 A。底部版本变为 v2。选择继续，核对「旧进度已迁移」、第一盏灯和设置。再次重启并继续，提示变为「已读取进度」。
4. 点薄荷绿、天蓝，再点「发送」。应显示「已通关」并返回标题。「从备份恢复」需要二次确认，取消后进度不变。
5. 从 B 的「从备份恢复」回到第一盏灯，再用 C 覆盖安装。核对 v3、1 / 3 和音量，再试着拖动滑块。输入显示名后点「取消」，确认没有改名。切后台再回来，依次点亮薄荷绿和天蓝灯并发送。

以下命令仅用于逐版升级。在本机 `out/m15` 用 `adb devices` 核对专用设备序列号并设置 `$serial`。

```powershell
adb -s $serial install apk-A/org.ncma.m15.relay.apk
# 先完成 A 版保存、重试和强停续玩
adb -s $serial install -r apk-B/org.ncma.m15.relay.apk
# B 版恢复第一盏灯后再升级到 C
adb -s $serial install -r editor-C/org.ncma.m15.relay.apk
```

## 从编辑器生成 APK

本机独立开发版位于 `out/m14/m15local/Release/android/editor/NcmaEngine.exe`，原有 `out/bin` 安装保留。打开 `out/m14/main2/Release/examples/Console/Relay.ncmaproject` 生成 A 版。D 版请先按下文建立副本，打开副本里的同名工程。

1. 在「文件 → 构建设置」中选择已保存的 release 配置，指定全新的输出目录。通过 Android 配置路径字段选择 [Console-A.ncexport](../tests/M15/Console-A.ncexport) 或副本对应的 [Console-D.ncexport](../tests/M15/Console-D.ncexport) 的绝对路径。
2. 点击「Android 只读预检」，核对项目、应用身份、版本、脚本、资源及本机工具路径。编辑后需要重新预检。
3. 点击「确认并生成测试 APK」。脚本在后台运行，等待期间可以取消。构建成功后，编辑器重新校验 APK 摘要、大小、应用身份、数据槽和构建记录，显示文件位置与 SHA-256。目标目录只含 APK 和 build.json。构建输入留在本机 out/android。
4. 如需在其他机器打包，选择「仅导出构建输入」，在可信的构建机上按下文使用脚本。该步骤适用于没有完整工具链的编辑器。

**本机已完成配置。** 新构建机需用 PowerShell 7.2 以上，在引擎源码根目录运行一次 [Configure-Android.ps1](../scripts/Configure-Android.ps1)。以下示例沿用下文的本机目录结构，需要先准备 SDK 和离线依赖。工具设置只写入 out/android/toolchain.json，编辑器从自身所在引擎目录查找设置，游戏工程无法指定构建脚本。若新设置与已有文件不同，配置命令会停止，保留原文件。

```powershell
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
$env:JAVA_HOME = "F:\AndroidStudio\jbr"
./scripts/Configure-Android.ps1 -OfflineSource out/m15/feed -PackageCache out/m15/dotnet-home/.nuget/packages -WorkloadRoot out/m15/tools
```

## 首发范围与架构

| 阶段 | 开发版交付边界 |
| --- | --- |
| M15.1 | Windows 上制作。横屏，最低 API 26，编译与目标 API 34。首发为单机 Flat2D 的菜单式触控玩法，测试 APK 面向 arm64-v8a 和 x86_64。最低系统版本仅为声明 |
| M15.2 | [目标文件 A](../tests/M15/Console-A.ncexport)、[B](../tests/M15/Console-B.ncexport)、[C](../tests/M15/Console-C.ncexport) 和 [D](../tests/M15/Console-D.ncexport) 是独立的 Android 配置，引用已保存的 release 配置。放在 Windows 的 Settings/BuildProfiles 目录之外。预检复用项目快照，检查中立视图、关卡、对象、脚本类型、布局、资源及许可，不执行脚本。工具链和最终 APK 由脚本另验 |
| M15.3 | 内置 ncma.render.view.v1 映射到 Android Canvas。烘焙关卡与界面，保留 ProjectId、对象 ID、关卡 ID、C# 文件和检查点。脚本编入 Game.Logic.dll，由生成的 GameLink 静态创建行为。每个活动关卡只有一个 PlaySession 和权威 World。额外开发层插件、联网、3D、物理和桌面专用视图在这一目标上被拒绝 |
| M15.4 | [Android View](../platforms/Android/Player/GameView.cs)按同一缩放关系绘制与命中，跟踪触点及取消。系统返回键暂停或恢复。原生输入框编辑显示名，SoundPool 播放提示音。失去前台或表面时清除输入并暂停，恢复时重置计时基准 |
| M15.5 | [存储](../managed/Ncma.Mobile/MobileStorage.cs)按应用私有目录、ProjectId 和数据槽隔离。A 使用格式 1，B～D 使用格式 2，分别保存脚本状态和通关状态。读档时解析别名，C# 行为接受旧进度后才迁移。临时文件落盘回读，原子替换时保留旧件。正常备份为 .previous，迁移或恢复前的原件另存为 .before- 加唯一标识。未知格式、坏档或写入失败时保留原件 |
| M15.6 | Windows 回放和本机测试通过范围见下表。仍需 ARM64 真机、人工试听、中文输入法和性能验收 |

Canvas 目标只覆盖灯塔样例的固定布局和动作约定，要求共享界面、单字体及带许可的 WAV。任意 UI、自由移动游戏、桌面按键映射、AAB、商店分发和跨设备同步尚未验收。3D 使用单独的 [Vulkan 配方](M15_ANDROID_GUARD.md)。[小游戏](MG1_MINIGAME.md)和原生 iOS 分别规划。

## 构建与复验

在 Windows 上使用 PowerShell 7.2 或更高版本，在仓库根目录运行。实测 .NET SDK 9.0.315、.NET 8.0.28、Android SDK 平台 34、Build Tools 35.0.0、JBR 21.0.3 和 Microsoft.Android.Sdk.Windows 34.0.154。需要匹配的 .NET Android 工具包、Mono 目标和本地依赖源。脚本不自动下载工具。只构建可信工程，C# 项目构建与游戏运行都需要信任源码。

本机使用 `out/m15/tools/packs` 中的 Microsoft.Android.Sdk.Windows 34.0.154 和 Microsoft.NET.Runtime.MonoTargets.Sdk 8.0.28。`out/m15/feed` 含上面两个包、Microsoft.Android.Ref.34、两个 ABI 的 Microsoft.Android.Runtime.34、Microsoft.NETCore.App.Runtime.Mono 和 Microsoft.NET.ILLink.Tasks。其他工作站可使用对应的已安装 Android 工作负载及本地 NuGet 源。样例来自 [M14 工作区](M14_WORKSPACE.md#从本机样例开始)，A、B、C 使用同一份原工程。D 基于这份工程生成升级副本。重新生成样例会改变项目身份。

```powershell
$root = (Get-Location).Path
$local = "$root\out\m15"
$env:ANDROID_HOME = "$env:LOCALAPPDATA\Android\Sdk"
$env:JAVA_HOME = "F:\AndroidStudio\jbr"
$env:DOTNETSDK_WORKLOAD_PACK_ROOTS = "$local\tools;$env:ProgramFiles\dotnet"
$examples = "$root\out\m14\main2\Release\examples"
$project = "$examples\Console\Relay.ncmaproject"
$sources = @("$local\feed","$env:USERPROFILE\.nuget\packages")
dotnet build managed/Ncma.Android.Tool -c Release --artifacts-path "$local\host" --source "$local\feed" -p:NuGetAudit=false
$tool = "$local\host\bin\Ncma.Android.Tool\release\Ncma.Android.Tool.dll"
$edition = 'A'
$stage = "$local\review-$edition"
$spec = @($project,"tests/M15/Console-$edition.ncexport",$stage)
dotnet $tool plan @spec
```

先核对输出的项目、应用 ID、版本、数据槽、关卡、资源、内容字节数和目标路径。`Hash` 绑定此次生成的脚本、注册代码、内容和许可文件。它不覆盖 Android SDK 与宿主源码，构建机和宿主代码需要另行信任。选择全新输出目录，不覆盖上次成品。

```powershell
$approved = Read-Host '输入已核对的 Hash'
dotnet $tool stage @spec $approved
if ($LASTEXITCODE -ne 0) { throw '导出失败，请重新预检' }
./scripts/Build-Android.ps1 -Stage $stage -ApprovedHash $approved -Output "$local\build-$edition" -OfflineSource $sources
```

复验早期版本时将 `$edition` 改为 `'B'` 和 `'C'`，每次从设置 `$stage` 开始重复。已配置本地工具链时，可以用 `dotnet $tool build @spec $approved` 代替 stage 和 Build-Android 两条命令，直接将 APK 及记录写入预检目录。预检只能消费一次。留空目标路径的编辑器默认生成项目专用 ID 与版本 1，升级测试请显式选择配对文件。

[打包脚本](../scripts/Build-Android.ps1)将已核对的文件复制到本地构建目录，检查签名、应用身份、ABI、权限、游戏程序集及包内资源摘要。输出 APK 和 `build.json`。同一工作区的 A～D 共用 `out/android/development/debug.keystore`，保留在构建机上，勿提交或分发。测试包不使用商店发布密钥。

```powershell
./scripts/Test-AndroidUpgrade.ps1 -Previous "$local\build-A" -Next "$local\build-B"
dotnet build managed/Ncma.Mobile.Tests -c Release --artifacts-path "$local\host" --source "$local\feed" -p:NuGetAudit=false
dotnet "$local\host\bin\Ncma.Mobile.Tests\release\Ncma.Mobile.Tests.dll" $examples
```

[升级预检](../scripts/Test-AndroidUpgrade.ps1)只读取两版构建记录和实际 APK，比较证书、版本、工程、数据槽、关卡和检查点。按包内 ELF 头检查原生库与两个 ABI 的对应关系。另加 `-Sample Console` 或 `-Sample Guard` 可核对 M12 的指定布局。重新生成样例后，整组包都要从这个新项目开始构建。游戏脚本能否解释旧数据仍需实际试玩。

### 生成与复验 D

[新建升级副本](../tests/M15/New-ConsoleUpgrade.ps1)先核对 M12 脚本、关卡和界面。脚本只在新目录调整发布配置中的关卡顺序、灯和按钮颜色。原工程、脚本、项目 ID 及 `console/amber` 保持不变。下列命令沿用上面的变量和 A 版产物，要求已配置本机工具链。

```powershell
./tests/M15/New-ConsoleUpgrade.ps1 -Console "$examples\Console" -Output "$local\Console-D"
$d = @("$local\Console-D\Relay.ncmaproject","tests/M15/Console-D.ncexport","$local\build-D")
dotnet $tool plan @d
$approved = Read-Host '输入已核对的 D 版 Hash'
dotnet $tool build @d $approved
if ($LASTEXITCODE -ne 0) { throw '构建失败，请重新预检' }
./scripts/Test-AndroidUpgrade.ps1 -Previous "$local\build-A" -Next $d[2]
```

仅在已启动的空白专用模拟器上执行[交互与升级测试](../scripts/Test-AndroidConsole.ps1)。脚本要求名称 `M15`、API 35、x86_64，横屏 1920 × 1080、内容区 1920 × 1032。填写模拟器的 `$serial`。测试会安装两版、保存进度、模拟触控、强停、切换到后台和采集游戏截图与日志。短测可省略 `-Minutes`。

```powershell
./scripts/Test-AndroidConsole.ps1 -Serial $serial -Previous "$local\build-A" -Next $d[2] `
    -Output "$local\D-run" -Starts 5 -Cycles 20 -Minutes 30
```

## 2026-12-31 本机证据

项目 `921e2b21-dcbb-4921-af31-e391876a3352`。Windows DX11 对照工程与 Android 输入的 17 个作者文件逐个摘要相同，排除 out 临时目录。A、B、C 的游戏规则均来自 [M12 原脚本](../tests/M12/Console.cs)。A、B 两包各 29,230,044 字节，约 27.9 MiB。签名证书 SHA-256 为 `0aa6bc15c202234cb0cbe9a17b79f5815b6b9f5bcba6c2c1e25243582f98cf3a`。

| 本机包 | 版本和进度格式 | APK SHA-256 |
| --- | --- | --- |
| `out/m15/apk-A/org.ncma.m15.relay.apk` | 1 → 格式 1 | `2D1A7C2EA36080D1774A65F01962650CC6EE760249416D0BC15CD04971D5E57F` |
| `out/m15/apk-B/org.ncma.m15.relay.apk` | 2 → 格式 2 | `3D6A57E0B13DAE2E3CE9D5AE9F5AB91A9E3809E558AB10F29FD2560BA964A107` |
| `out/m15/editor-C/org.ncma.m15.relay.apk` | 3 → 格式 2 | `38060A2532B9E9E3E1A9F6F55474AF463FBE1A230699027D481BCBA35F45DB70` |
| `out/m15/next/console-D3/org.ncma.m15.relay.apk` | 4 → 格式 2 | `83C158E20142C61A2F5FE02708D9E35762487680FFD79BC5D6D31DBF45BEEC15` |

### A、B 早期记录

| 范围 | 已验证 | 限制 |
| --- | --- | --- |
| T01、T02 | Windows M12 测试 8/8，M14 原工程 DX11 transition 回放通过。移动测试 51/51，含失效审批、源码变更、桌面插件和 3D 拒绝。额外验证缺 SDK、错误摘要及反向降级拒绝 | 已通过真实菜单事件覆盖预检、参数变更、取消和生成 C 版。独立 EXE 验证了样例加载和 DX11 运行，尚未人工走查完整菜单 |
| T03～T05 | 专用 API 35 x86_64 模拟器，1920 × 1032 内容区，逻辑尺寸 960 × 540。Canvas 报告硬件加速，模拟图形使用 SwiftShader，gfxinfo 报告 Skia OpenGL。实际触控、软键盘英文输入、音量设置、返回键、错序重试、强停重开和 20 次前后台往返通过。20 对暂停和恢复逻辑帧号完全一致 | 双指取消、表面丢失和中文姓名持久化在托管用例中覆盖。实体设备触控、中文 IME、刘海屏、锁屏和试听待验 |
| T06～T08 | A 已保存 1 / 3，安装 B 时保留数据。首次继续显示旧进度已迁移，再次继续显示已读取进度。显示名和 60% 总音量保留，完成 3 / 3 并返回标题。从标题取消恢复后仍保留通关状态，确认恢复后回到 1 / 3 并再次通关。两包有原游戏程序集、资源和许可，无联网权限。托管测试验证别名、损坏、未知格式、备份恢复、被锁文件和 Demo 隔离 | 磁盘写满、物理断电和目标手机进程回收待测。尚未完成逐像素对照 |
| T09、T10 | B 在已有缓存下强停后冷启动 5 次，am start -W 的 TotalTime 依次为 4283、4180、4221、4311、4193 ms，中位数 4221 ms，最慢 4311 ms。游戏页单独取约 10 秒，gfxinfo 共 609 帧，P50 / P95 / P99 为 19 / 26 / 29 ms，系统标记 1 个卡顿帧。采样时总 PSS 为 137,924 KiB | TotalTime 仅表示系统启动计时。含安装、交互与中断的 A 版混合窗口有 284 / 2809 个卡顿帧。两种采样区间不可直接比较。短测不能推断真机性能、内存峰值或温升 |

证据保留在本机 `out/m15`，含 `tests.log`、`m12.log`、`windows-dx11.log`、`lifecycle.log`、`B-upgrade.log`、`B-complete.log`、`cold.json`、`A-frames.txt`、`B-frames.txt`、`B-memory.txt` 和阶段截图。临时构建目录、测试密钥和本机产物不进入源码库。

### C 版本机复验

- **构建与回归**　[编辑器命令测试](../managed/Ncma.Editor.Services.Tests/WorkspaceAndroidTests.cs)通过 review、cancel、build 三种模式。Release 独立编辑器通过 483 个文件摘要核对，样例运行 12 帧后正常释放。B → C 升级预检通过，反向降级被拒绝。C 包为 29,234,140 字节，比 B 增加 4,096 字节。
- **触控与生命周期**　同一模拟器从 1920 × 1080 改为 2400 × 1080，横向偏移由 42.67 变为 282.67 像素。恢复旧档后正确点亮第二盏灯，改回原尺寸仍为 2 / 3。拖动总音量从 60% 到 24%，重启后保持。横屏软键盘显示时对话框仍可见，取消不改名。20 对前后台逻辑帧号一致。5 次强停重启均保留检查点，继续后通关。
- **静止画面**　使用 Choreographer 维持固定步时钟，仅在可见状态修订或系统请求时重绘。同一模拟器与相同 1 / 3 静止场景，分别重置 gfxinfo 并采样 12 秒，B 为 682 帧，C 为 0 个新增绘制帧。C 日志显示 600 次回调时已推进至 602 个逻辑步。静止区间没有有效的绘制耗时分位数。两个时点总 PSS 分别约 129.0、126.6 MiB，尚不能确定稳定内存收益。
- **启动与稳定性**　C 冷启动 TotalTime 为 4830、4470、4408、4277、4282 ms，中位数 4408 ms，最慢 4830 ms。B 的中位数为 4221 ms，未观察到冷启动改善。托管回归加速执行 108,000 步和 30 次输入中断，继续并通关。该用例不覆盖 30 分钟真机温升和持续功耗。
- **本机证据**　见 out/m15 下的 C-editor-smoke.txt、C-lifecycle.log、C-cold.json、C-complete.log、C-wide.log、C-final.log、B-steady.txt、C-steady.txt 和截图。

### D 版本机复验

- **主机检查**　60 项移动测试通过，包括新格式保护、坏档、备份、别名、Demo 隔离、写入中断和 108,000 步加速回归。A → D、C → D 兼容性预检通过。Windows 对照与移动测试共用作者源文件，见 [M15 联合验收](M15_IMPLEMENTATION_PLAN.md#m156-联合验收)。
- **裁剪效果**　同一份 D 版工程，未裁剪 `out/m15/next/apk-D` 为 29,234,140 字节。改用 Android 框架部分裁剪后为 7,787,271 字节，减少 73.4%。程序集中保留反射序列化所需的项目和引擎代码。包内程序集条目从 182 降到 36，`Mono.Android.dll` 压缩后从 10,330,597 降到 128,366 字节。Canvas 包中无场景、物理、姿态库或 3D 资源包。
- **覆盖与重开**　全新 API 35 x86_64 模拟器安装 A。保存后强停并重开，保留应用数据覆盖安装 D。截图中第一盏灯的采样点 (240, 461) 从 RGB (255, 173, 74) 变为 (255, 214, 66)，显示 v4、1 / 3 和「旧进度已迁移」。故意输错并重试、强停重开、从暂停页和游戏页往返后台共 20 次，每次恢复前后的逻辑步一致。持续运行后完成 3 / 3 并再次强停重开，标题保留通关状态。
- **启动与输入**　首次安装 A 后活动启动 6,131 ms，覆盖安装 D 后首次启动 4,963 ms。D 在已有缓存下强停冷启动 5 次，`am start -W` 的 TotalTime 为 4,161、4,034、3,913、4,001、4,997 ms，中位数 4,034 ms，最慢 4,997 ms。从进程启动到首次绘制 HUD 中位数 4,021 ms，最慢 4,893 ms。点继续到首次绘制游戏页中位数 120 ms，最慢 190 ms。三项分别计时，不能相加估算首次可操作时间。
- **持续运行**　同一游戏进程在第一盏灯处运行 1,800.25 秒。每分钟核对一次进程和逻辑步，共取 31 个总 PSS 样本。起点 74,476 KiB，采样最大值 81,965 KiB，末次 62,996 KiB。最后一条周期日志为 107,400 次帧回调、24 次重绘、逻辑步 108,037，计数包含本次进程先前的交互。静止区间无连续绘制帧，不计算绘制分位数。该记录不代表连续手动操作、真实内存峰值或温升。
- **Windows 画面对照**　同一工程的 DX11 `retry-signal.bmp` 与 A 首次点灯、D 续玩两张图，12 个色点均符合约定。抽取 28,800 点，A 有 28,054 点符合容差（97.41%），D 有 27,474 点（95.40%）。D 的主动改色仍计入稀疏采样差异。取样与容差见[对照口径](M15_IMPLEMENTATION_PLAN.md#本机联合验收记录)。
- **音量与宽屏补测**　另用空白模拟器运行 `Test-AndroidConsole.ps1 -Wide -Starts 1 -Cycles 2`。在 A 版拖动总音量到 60%，按系统返回键后存档。强停、重开并覆盖到 D，未再碰滑杆即显示 60%。两张图在总音量区域每隔 4 像素取样，4,428 点 RGB 完全相同。游戏中画布宽度 1,920 → 2,400 → 1,920，内容高度保持 1,032，横向偏移约 42.67 → 282.67 → 42.67 像素。宽屏先点 (210, 592) 留白，再点 (1353, 592) 薄荷绿，恢复后仍为 2 / 3，同进程通关并重开。宽屏图水平对齐 240 像素后与恢复图每隔 4 像素取样，123,840 点中 5 点 RGB 不同。证据在 `out/m15/next/console-wide2`。
- **另记一次启动超时**　前一轮补测在刚开机且主机同时构建时，A 版 `am start -W` 报超时，等待 13,778 ms。`out/m15/next/console-wide/A-timeout.log` 显示游戏已绘制标题，该轮没有进行宽屏操作，也不计入上面的成功样本。改用独立空白模拟器，待系统初始化结束再串行复测，A 版首次启动 5,411 ms。超时原因未确定。
- **熄屏和后台进程退出**　新建专用模拟器，以 `-Recovery -Wide -Starts 1 -Cycles 2` 复跑 A → D。D 在第 144 步熄屏，同进程在第 144 步恢复。第 211 步返回桌面后，脚本确认样例已在后台并请求结束进程。Android 对进程 4548 记录 `KILL BACKGROUND`，再次启动不使用强停参数。新进程 4823 在标题页显示可继续，进入 `console/amber`，重复宽屏与音量检查，结果同上。交付包采用 `out/m15/next/console-recovery2` 的补测截图和记录。模拟器无安全锁，未制造低内存压力。
- **首次点击复验**　前一轮 `console-recovery` 在绘制 A 版标题后点设置未收到响应。截图仍在标题，同坐标稍后可打开设置。脚本现在先连续两次确认系统窗口焦点和横屏触控范围，才发出首次点击。空白模拟器复跑一次通过，未增加重复点按。首触失败的具体原因尚未确定。
- **复核位置**　`out/m15/next/console-run3` 内的 `result.json` 对应上表 A 与 D 的 APK 摘要。截图为 `A-amber.png`、`D-continue.png`、`D-completed.png`。`D-cold-*.log` 和 `soak.log` 记录分段启动时间和逻辑步，`memory-*.txt` 保留逐次内存采样。

## ARM64 真机待验

在授权的最低档和代表机上分别记录设备、系统、GPU、图形管线、包摘要和签名。先按 A → D 复验，再用独立测试环境回归 A → B → C，补充中文组合输入、音频焦点、锁屏、切换方向、安全区、系统回收、存储不足与恢复。建议每档 5 次冷启动、20 次切后台和 30 分钟持续游玩。拟采用 32 MiB 安装包、5 秒冷启动至可操作、30 FPS 目标作为首轮评估参考，正式阈值和慢帧比例待真机评估。
