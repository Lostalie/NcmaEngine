# NcmaEngine M15 · Android 本机测试包

只想试玩时，选择 **Console-D** 或 **Guard-B** 中的 APK。验证升级时，从同一行的旧版开始。四个 APK 都是本地开发签名，包含 `arm64-v8a` 和 `x86_64`。本次运行记录来自 Android 15 x86_64 模拟器。ARM64 真机、商店签名与上架均未验收。

| 试玩内容 | 旧版 → 新版 | 设备要求 | 应用 ID |
| --- | --- | --- | --- |
| 《灯塔控制台》首发 2D | `Console-A` → `Console-D` | 声明 API 26 起，硬件加速 Canvas | `org.ncma.m15.relay` |
| 《路灯守卫》实验 3D | `Guard-A` → `Guard-B` | 声明 API 31 起，Vulkan 1.2 | `org.ncma.m15.guard` |

## 怎样验证升级

仅使用已授权的专用测试环境。安装新版时保留应用数据，不能先卸载或清空存储。遇到同名应用签名不符、已有版本更高或已有重要进度时，换用空白测试环境。同一项目需在同一台设备、同一个系统用户下测试。

1. **灯塔控制台**　用 A 版开始游戏，点亮第一盏琥珀灯，看到保存提示。强停后重开，确认能继续。在原应用上安装 D 版，点「继续上次进度」。界面应显示 v4、进度 1 / 3，第一盏灯变为金色。点错第三盏灯并重试，第一盏应保持点亮。再依次点薄荷绿、天蓝和发送，重开后应保留通关状态。
2. **路灯守卫**　用 A 版开始游戏，左侧摇杆向前，到达琥珀灯检查点。右侧滑动转向，切后台再回来，确认视角与进度保持。暂停后强停，在原应用上安装 B 版并继续。角色由青色变为蓝色，出现在检查点。向右走进危险区，两次受伤后重试。点按攻击，核对一次命中，再完成关卡并重开。

## 交付文件

下列文件对应本机完整包。重新归档时，持续测试、冷启动、宽屏与 Windows 对照记录按实际采集项提供。

- 完整解压后，双击 `index.html` 查看本机验收报告。切换各游戏的版本选项对照画面，点击截图可查看原图。报告只读取同目录下的图片，无需联网。报告随持续采样记录一起生成。
- 每个版本目录中都有 `build.json` 和对应 APK。根目录 `SHA256SUMS.txt` 记录其余文件的摘要。应用私有存档、签名密钥和作者工程均未打包。
- `evidence/Console` 和 `evidence/Guard` 内含验收截图及 `result.json`。`launches` 为启动记录，`pauses` 为恢复前后核对过的逻辑步，`memory` 使用 Android 进程总 PSS，单位为 KiB。
- `evidence/Guard/pacing.log` 记录 Vulkan 成功提交之间的时间分布，按 600 个间隔汇总。百分位数采用 0.5 毫秒分桶上界。该指标不直接表示 GPU 执行时间或屏幕实际显示时间。
- `evidence/Guard/cold-B.json` 记录 B 版的独立冷启动复测。`evidence/Wide` 保留第二轮宽屏与音量检查。`evidence/Windows` 保存同工程的 DX11 回放参考图与颜色、位置对照结果。

## 2026-12-31 本机基线

在 Android 15 x86_64 模拟器上，每款游戏分别做了 20 次前后台往返和 30 分钟运行。2D 停留在已点亮第一盏灯的静止画面，3D 在检查点持续运行物理、动画、蒙皮和阴影。冷启动测量保留应用缓存。两款游戏的熄屏、后台进程退出和宽屏操作另测，不计入持续运行窗口。

复测过程中，2D 有一次首次启动超时，另有一次首次点设置未收到响应。改为等待窗口焦点和横屏触控区域稳定后，已在空白模拟器完成整轮操作。失败原因未确定。3D 有一次 302.554 毫秒的提交间隔，保留在统计中。以上结果仅供本机开发对照，ARM64 设备的启动、中文输入、音频听感、内存和温升须单独测量。

## 本机复检

解压后在包根目录使用 PowerShell 7.2 以上，设置 `ANDROID_HOME` 和 `JAVA_HOME`，准备 Android Build Tools 35.0.0。以下只读检查不连接设备。

```powershell
./scripts/Test-AndroidUpgrade.ps1 -Previous ./Console-A -Next ./Console-D
./scripts/Test-AndroidUpgrade.ps1 -Previous ./Guard-A -Next ./Guard-B
```

复跑交互测试需另备已启动的空白专用 AVD，名称 `M15`，API 35，x86_64，竖向 1080 × 1920，进入游戏后横屏 1920 × 1080。使用支持 Vulkan 的主机 GPU。以下命令会在指定模拟器内安装两款测试游戏、覆盖升级、强停、发送触控并保存游戏截图。`$serial` 填写该 AVD 的序列号。两套测试应依次执行，输出目录须为新目录。

```powershell
./scripts/Test-AndroidConsole.ps1 -Serial $serial -Previous ./Console-A -Next ./Console-D -Output ./check-console -Starts 5 -Cycles 20 -Minutes 30
./scripts/Test-AndroidGuard.ps1 -Serial $serial -GameDirectory ./Guard-A -UpgradeDirectory ./Guard-B -Output ./check-guard -Starts 5 -Cycles 20 -Minutes 30 -MultiTouch
```

另用空白专用模拟器在两条命令末尾加入 `-Wide` 可测宽屏。脚本要求原始尺寸为 1080 × 1920，拒绝已有尺寸覆盖。测试中临时改为 1080 × 2400，随后还原。2D 还会调整游戏内音量并检查升级后的滑杆位置。

本轮补测用 `-Starts 1 -Cycles 2 -Wide -Recovery` 替换上面两条命令中的启动、前后台次数与持续时间参数，保留 3D 的 `-MultiTouch`，输出另选新目录。`-Recovery` 限未设置安全锁的专用模拟器。脚本核对正在运行的游戏和 APK 摘要，再熄屏、唤醒，确认同一个逻辑步恢复。回到桌面后只对测试游戏执行 `am kill`，检查 Android 的 `KILL BACKGROUND` 记录和新进程的琥珀灯检查点。结果写入 `evidence/Wide` 两份 JSON 的 `recovery`。真实低内存回收和受保护的锁屏仍待真机验证。

模拟器脚本限定为专用环境。真机验收单独进行。请保留签名相同的安装包和应用内备份。进度异常时先尝试「从备份恢复」，提示版本过新时换回能读取该格式的新版。
