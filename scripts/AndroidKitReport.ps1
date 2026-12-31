#Requires -Version 7.2
# Generate a self-contained local view of the selected, verified reports. All
# links are fixed kit paths. Only numbers from the reports enter the markup.
function Get-NcmaAndroidKitReport($ConsoleRun,$GuardRun,$GuardCold,$Tail,[bool]$Wide,$Reference=$null,[bool]$Recovery=$false) {
    $culture=[Globalization.CultureInfo]::InvariantCulture
    function Format-NcmaMetric([double]$Number,[string]$Format='0.##') {
        if (![double]::IsFinite($Number)) { throw 'Invalid report metric.' }
        $Number.ToString($Format,$culture)
    }
    function Get-NcmaMedian([double[]]$Values) {
        $v=@($Values | Sort-Object)
        if (!$v.Length) { return '未测' }
        $middle=[int][Math]::Floor($v.Length/2)
        $n=if ($v.Length%2) { $v[$middle] } else { ($v[$middle-1]+$v[$middle])/2 }
        Format-NcmaMetric $n
    }
    function Get-NcmaLaunchRow($Report,[string]$Label,[string]$Pattern,[string]$Phase) {
        $cold=@($Report.launches | Where-Object name -CMatch $Pattern)
        if (!$cold.Count) { return }
        $ready=@(foreach ($entry in $cold) {
            if ($entry.phases.PSObject.Properties[$Phase]) { [int]$entry.phases.$Phase }
        })
        $peak=($cold.ms | Measure-Object -Maximum).Maximum
        $samples=($cold.ms | ForEach-Object { [int]$_ }) -join ' · '
        $median=Get-NcmaMedian $cold.ms
        $first=if ($ready.Count -eq $cold.Count) { Get-NcmaMedian $ready } else { '未测' }
        "<tr><th>$Label</th><td>$samples</td><td><b>$median</b></td><td>$([int]$peak)</td><td>$first</td></tr>"
    }
    function Get-NcmaTimingRow($Data,[string]$Name) {
        $values=foreach ($value in $Data.p50UpperMs,$Data.p95UpperMs,$Data.p99UpperMs) {
            if ($null -eq $value) { '&gt;249.5' } else { Format-NcmaMetric $value }
        }
        $part=Format-NcmaMetric (100*$Data.over30HzRatio) '0.000'
        "<tr><th>$Name</th><td>$([int]$Data.intervals)</td><td>$($values -join ' / ')</td><td>$(Format-NcmaMetric $Data.maxMs)</td><td>$([int]$Data.over30Hz) · $part%</td></tr>"
    }
    $launch=@(
        Get-NcmaLaunchRow $ConsoleRun '灯塔控制台 D' '^D-cold-' 'hud'
        Get-NcmaLaunchRow $GuardRun '路灯守卫 A' '^cold-' 'present'
        if ($GuardCold) { Get-NcmaLaunchRow $GuardCold '路灯守卫 B' '^cold-' 'present' }
    ) -join ''
    $timings=Get-NcmaTimingRow $GuardRun.pacing '全程'
    if ($Tail) { $timings+=Get-NcmaTimingRow $Tail '去掉首组' }
    $maxMinutes=[Math]::Max(1.0,[Math]::Max([double]$GuardRun.memory[-1].minute,[Math]::Round($ConsoleRun.seconds/60)))
    $maxKiB=(($ConsoleRun.memory+$GuardRun.memory).pssKiB | Measure-Object -Maximum).Maximum
    $step=[Math]::Max(1.0,[Math]::Ceiling($maxKiB/1024/40))*10
    function Get-NcmaCurve($Samples,[string]$Field,[string]$Color,[string]$Game) {
        $points=foreach ($sample in $Samples) {
            $minute=[double]$sample.$Field
            if ($Field -eq 'seconds') { $minute/=60 }
            $mib=$sample.pssKiB/1024
            $x=Format-NcmaMetric (58+810*[Math]::Min(1.0,$minute/$maxMinutes))
            $y=Format-NcmaMetric (196-170*$mib/(4*$step))
            "<circle cx='$x' cy='$y' r='3'><title>$Game · $(Format-NcmaMetric $minute) min · $(Format-NcmaMetric $mib) MiB</title></circle>"
            "$x,$y"
        }
        $dots=($points -like '<circle*') -join ''
        $line=($points -notlike '<circle*') -join ' '
        "<g fill='$Color'><polyline fill='none' stroke='$Color' stroke-width='2.5' points='$line'/>$dots</g>"
    }
    $grid=foreach ($i in 0..4) {
        $y=Format-NcmaMetric (196-42.5*$i)
        $x=Format-NcmaMetric (58+202.5*$i)
        "<path d='M58 $y H868' stroke='#dbe5e4'/><text x='45' y='$y' dy='5' text-anchor='end'>$($i*$step)</text><text x='$x' y='222' text-anchor='middle'>$(Format-NcmaMetric ($maxMinutes*$i/4))</text>"
    }
    $curve1=Get-NcmaCurve $ConsoleRun.memory 'seconds' '#037669' '灯塔控制台 D'
    $curve2=Get-NcmaCurve $GuardRun.memory 'minute' '#3958be' '路灯守卫 B'
    $wideLinks=if ($Wide) {
        $detail=if ($Recovery) {
            '<p>两款游戏熄屏唤醒后均从原逻辑步继续。请求 Android 结束后台游戏进程，重开后均从琥珀灯检查点续玩。真实低内存回收仍待验证。</p>'
        } else { '' }
        @"
<section>
  <div class="row"><h2>宽屏与中断复测</h2><div class="links"><a href="evidence/Wide/Console.json">2D 记录</a><a href="evidence/Wide/Guard.json">3D 记录</a></div></div>
  <p>游戏内总音量从 A 版保留到 D 版，仍为 60%。运行中从 1920 × 1080 切到 2400 × 1080，触控跟随画面移动，恢复后仍可通关。</p>
  $detail
  <div class="links"><a href="evidence/Wide/A-volume.png">A 版音量</a><a href="evidence/Wide/D-volume.png">D 版音量</a><a href="evidence/Wide/D-wide.png">2D 宽屏</a><a href="evidence/Wide/D-normal.png">2D 还原</a><a href="evidence/Wide/hit-wide.png">3D 宽屏</a><a href="evidence/Wide/hit.png">3D 还原</a></div>
</section>
"@
    } else { '' }
    $windows=if ($Reference) {
        $a=Format-NcmaMetric (100*$Reference.console.a.fraction) '0.00'
        $d=Format-NcmaMetric (100*$Reference.console.d.fraction) '0.00'
        $marks=$Reference.guard.a.landmarks+$Reference.guard.b.landmarks
        $maxDistance=Format-NcmaMetric (($marks.distance | Measure-Object -Maximum).Maximum)
        @"
<section>
  <div class="row"><h2>Windows DX11 画面对照</h2><a href="evidence/Windows/result.json">对照数据</a></div>
  <p>以 960 × 540 为统一坐标。控制台避开底部平台提示条，采样 28,800 个点。每个 RGB 通道差值不超过 6 的比例，A 版为 $a%，D 版为 $d%。金色灯和按钮的改色计入差异。</p>
  <p>守卫比较琥珀灯、薄荷灯与角色的颜色区域中心，两个场景的最大偏移为 $maxDistance 个逻辑像素。检查范围限于这组样例。</p>
  <div class="links"><a href="evidence/Windows/Console.bmp">灯塔控制台</a><a href="evidence/Windows/Guard-A.bmp">守卫到达检查点</a><a href="evidence/Windows/Guard-B.bmp">守卫读档重生</a></div>
</section>
"@
    } else { '' }
    $template=Get-Content -LiteralPath "$PSScriptRoot\M15AndroidKit.html" -Raw -Encoding utf8
    $template.Replace('@windows@',$windows).Replace('@launch@',$launch).Replace('@timings@',$timings).Replace('@grid@',($grid -join '')).
        Replace('@curve1@',$curve1).Replace('@curve2@',$curve2).Replace('@wide@',$wideLinks).
        Replace('@consoleCycles@',[string][int]$ConsoleRun.pauses.Count).Replace('@guardCycles@',[string][int]$GuardRun.pauses.Count).
        Replace('@consoleMinutes@',(Format-NcmaMetric ($ConsoleRun.seconds/60) '0.#')).
        Replace('@guardMinutes@',(Format-NcmaMetric ($GuardRun.pacing.elapsedSeconds/60) '0.#')).
        Replace('@consoleMax@',(Format-NcmaMetric (($ConsoleRun.memory.pssKiB | Measure-Object -Maximum).Maximum/1024) '0.0')).
        Replace('@guardMax@',(Format-NcmaMetric (($GuardRun.memory.pssKiB | Measure-Object -Maximum).Maximum/1024) '0.0'))
}
