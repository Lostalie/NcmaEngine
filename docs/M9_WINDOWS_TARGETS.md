# Relay：Windows x64 离机验收

适用于本轮 NcmaEngine M9 r4 / Windows-v1 测试包。**尚未在干净目标机验收**。测试不需要引擎、SDK、项目源码、Python 或 AI 服务。请使用 Windows 10 或更新版本。本轮 6 个游戏原生库静态链接 MSVC 运行库；[系统 UCRT](https://learn.microsoft.com/en-us/cpp/windows/universal-crt-deployment?view=msvc-170) 仍由 Windows 提供。测试前不单独安装 VC++ Redistributable；请记录机器上是否已经装有 VC++ 运行库，若出现缺 DLL 提示，原样记录，勿安装补丁或追加 DLL。只复制测试 ZIP、此说明、SHA256SUMS.txt、packages.csv 和空白验收表。保留开发机上的原件；不要复制个人日志、设置或存档。

## 1. 选包并核对环境

| 环境 | 正常启动 | 其他检查 |
| --- | --- | --- |
| A：Windows x64，只有 x64 .NET 8 运行时，无 SDK | FD- 开头的四包 | 记录运行时补丁版本；不以开发机充当 A |
| B：Windows x64，未安装 .NET 8 或其他现代 .NET 运行时 | SC- 开头的四包 | 另启动 FD-Flat，应明确提示缺运行时；不要安装，保留原始环境 |

两台均用实体 DX11 设备。记录 Windows 版本、CPU、GPU、驱动、内存、分辨率、缩放和声音输出。虚拟机仅记兼容性。可用系统设置核对安装记录；若有 dotnet 命令，查看 `dotnet --list-runtimes`、`dotnet --list-sdks` 并确认 x64。仅查不到命令不能证明未安装。不要为构造环境卸载已有软件。

在测试包目录用 PowerShell 直接检查文件，示例：

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\SC-ActionBoth.zip'
```

与 SHA256SUMS.txt 中同名行逐字符比对。校验表来自与 ZIP 同一来源时只说明传输一致，不代替来源审查。如不匹配、来源不明或系统阻止运行，停止该项并记录。不要绕过策略、关防护或申请管理员权限去启动游戏。

## 2. 启动与操作

1. 每个 ZIP **全部解压到新的独立短目录**，如 `D:\试玩 A\SC-ActionBoth`。不要把不同包合并，不能只取 EXE。在游戏目录检查 `game.index.json` 的 SHA-256 与 packages.csv 同名包的 IndexSHA256 相符；再双击 `NcmaPlayer.exe`，不传参数。记录出现画面与启动确认音的情况。
2. **Flat / FlatBox**：查看文字、信号条和保存按钮。拖动滑块到约一半，点击 SAVE CHECKPOINT，听确认音。FlatBox 还应运行 Box2D；两版的可见内容接近，求解器以日志为准。
3. **Action / ActionBoth**：WASD 移动，K 闪避，靠近目标按 J 攻击。记录角色骨骼动作、镜头、地面阴影、HUD、命中反馈是否同步。空挥不应产生命中音。点击保存按钮。Action 使用 Jolt，ActionBoth 同时使用两套求解器。
4. 按 P 暂停后再恢复，按 M 静音后再点击保存，解除静音后重试。检查切换焦点后按键无残留；分别记录两个可用的 DPI 缩放比例和窗口尺寸。无可用声音输出时音效记未验收，不能凭提交计数代替听测。
5. 正常关窗，核对进程退出。将同一个 ZIP 另解压到带中文和空格的新目录，重新启动、保存并退出。再在已有只读安装目录中用普通用户复核；若无此环境则单列待验收，勿修改系统 ACL。目录只读指用户没有写入权限，不是文件夹属性框的勾选。

## 3. 验证记录

按 packages.csv 中 32 位 ProjectId 进入 `%LOCALAPPDATA%\NcmaGames\<ProjectId>\game`。不要将不同 ZIP 的存档互相覆盖；每个样例有独立项目 ID。

- `Logs\player-*.json`：核对 `projectId`、`game.planHash`、退出原因 `window_closed`、`exitCode=0`、关停错误为空、验证错误与警告均为 0。确认帧与 Tick 实际增长。`game.activeSolvers` 应分别是 Flat 0、FlatBox 1、Action 2、ActionBoth 3；开启 Box2D 时 `planeSteps` 随 Tick 增长。
- `game.cadence.pauses`（本轮新包）：正常结束后检查 `episodes` 和 `totalMs`。`unfocusedMs` 是输入失焦（含最小化），`cannotPresentMs` 是窗口不可呈现，`keyMs` 为按键暂停，`scriptMs` 为脚本请求。重叠原因各自计时，不能相加。`paused` 反映最后采样时的状态。请记录一次 P 暂停和一次切换窗口后返回，确认 `keyMs`、`unfocusedMs` 均大于 0，恢复后 `paused=false`。只用这两次操作确认功能，不在长稳计时内切换窗口。
- `Saves`：`slot-00.sav` 为启动次数，`slot-01.sav` 是点击按钮保存的值，动作样例 `slot-02.sav` 记录跨会话累计的有效命中次数。同一个包换目录时，00 应在前值上继续加 1，01 在再次保存前不应被启动覆盖。平面样例首次将滑块调至约一半并保存；退出后再启动，不动滑块直接点保存，01 应仍是上次的值。动作样例分别在两轮各有效命中一次，两次读出的 02 应相差 1，空挥不增加。可在关窗后于 Saves 目录读取长度为 40 字节的计数：`[BitConverter]::ToUInt64([IO.File]::ReadAllBytes((Resolve-Path '.\slot-02.sav').Path),32)`。只有实际写入后才会产生对应的存档，再次写入后 `.previous` 留下上个版本。这里验证保存值，不承诺滑块或角色位置回显。只读核对可用 `[IO.File]::ReadAllBytes((Resolve-Path '.\slot-00.sav').Path)[32]`（在 Saves 目录、文件长度为 33 字节时）。
- 填写 acceptance.csv：每个环境和包一行；未做、受阻、失败、通过必须区分。记录异常步骤、帧间隔峰值和超过 80 ms 的次数。不要提交凭据或含个人路径的原始日志。若发现长路径提示，记录完整路径长度、提示和退出码，不得用短路径成绩代报长路径通过。

本次样例用于验证 M9 发布链，不能代替大世界实机性能、另一种运行时环境或人工签收。
