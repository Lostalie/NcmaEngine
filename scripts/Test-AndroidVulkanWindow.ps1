#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^emulator-[0-9]+$')][string]$Serial,
    [Parameter(Mandatory)][string]$WindowDirectory,
    [Parameter(Mandatory)][string]$GameDirectory,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [ValidateRange(1,10)][int]$Cycles = 3,
    [switch]$Pinch
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot\AndroidProbe.ps1"
$adb = Join-Path $AndroidSdk 'platform-tools\adb.exe'
$app = 'org.ncma.m15.window'
$component = "$app/.WindowActivity"
$apk = (Get-Item -LiteralPath (Join-Path $WindowDirectory 'window.apk')).FullName
$evidence = [IO.Directory]::CreateDirectory((Join-Path (Split-Path $apk) ('run-' + [guid]::NewGuid().ToString('N')))).FullName
Add-Type -AssemblyName System.Drawing
Write-Output "Evidence $evidence"

function Wait-NcmaWindowEvent([string]$Pattern,[int]$Count) {
    $deadline = [DateTime]::UtcNow.AddSeconds(20)
    do {
        $log = @(Invoke-NcmaProbeAdb logcat -d -T $since --pid=$processId -s NcmaWindow:I AndroidRuntime:E)
        $log | Set-Content -LiteralPath "$evidence\window.log"
        if ($log -match 'NcmaWindow: FAIL|FATAL EXCEPTION') { throw "Window failure. See $evidence\window.log" }
        $events = @($log -match "NcmaWindow: $Pattern")
        if ($events.Count -ge $Count) { return $events[-1] }
        Start-Sleep -Milliseconds 250
    } while ([DateTime]::UtcNow -lt $deadline)
    throw "Timed out waiting for $Count $Pattern"
}

function Save-NcmaWindowFrame([string]$Name) {
    # Capture the compositor output independently of the renderer's own GPU readback.
    $file = Join-Path $evidence "$Name.png"
    $start = [Diagnostics.ProcessStartInfo]::new($adb)
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    foreach ($arg in '-s',$Serial,'exec-out','screencap','-p') { $start.ArgumentList.Add($arg) }
    $process = [Diagnostics.Process]::Start($start)
    try {
        $stream = [IO.File]::Create($file)
        try { $process.StandardOutput.BaseStream.CopyTo($stream) }
        finally { $stream.Dispose() }
        $process.WaitForExit()
        if ($process.ExitCode) { throw 'Screenshot failed.' }
    } finally { $process.Dispose() }

    $bitmap = [Drawing.Bitmap]::new($file)
    try {
        $w=$bitmap.Width
        $h=$bitmap.Height
        if ($w -le $h) { throw 'Expected landscape output.' }
        # The amber beacon has a fixed atlas position near the top left, while the
        # red stripes of the vertical lighthouse stay near the horizontal center.
        $amber=0
        for ($y=[int]($h*.03); $y -lt $h*.13; $y+=2) {
            for ($x=[int]($w*.02); $x -lt $w*.20; $x+=2) {
                $pixel=$bitmap.GetPixel($x,$y)
                if ($pixel.R -gt 246 -and [Math]::Abs(207-$pixel.G) -lt 8 -and
                    [Math]::Abs(117-$pixel.B) -lt 8) { ++$amber }
            }
        }
        $red=0
        $samples=[Collections.Generic.List[int]]::new()
        for ($y=[int]($h*.31); $y -lt $h*.72; $y+=6) {
            for ($x=[int]($w*.35); $x -lt $w*.65; $x+=6) {
                $pixel = $bitmap.GetPixel($x,$y)
                if ($pixel.R -gt 101 -and $pixel.R -gt 2*$pixel.G -and $pixel.B -lt 90) { ++$red }
                $samples.Add([int]$pixel.R)
            }
        }
        if ($amber -lt 12 -or $red -lt 25) { throw "HUD or vertical scene missing in $file" }
        return @{width=$w; height=$h; samples=$samples; amber=$amber; red=$red}
    } finally { $bitmap.Dispose() }
}

function Measure-NcmaWindowChange($First,$Second) {
    if ($First.width -ne $Second.width -or $First.height -ne $Second.height) { throw 'Window size changed.' }
    $changed=0
    for ($i=0; $i -lt $First.samples.Count; ++$i) {
        if ([Math]::Abs($First.samples[$i]-$Second.samples[$i]) -gt 45) { ++$changed }
    }
    return $changed / $First.samples.Count
}

function Assert-NcmaTestWindow {
    if (!(Invoke-NcmaProbeAdb shell dumpsys window | Select-String -Pattern 'mCurrentFocus=.*org\.ncma\.m15\.window/')) {
        throw 'Test window lost focus.'
    }
}

function Invoke-NcmaPinch {
    # Dedicated M15 AVD only. Two multitouch slots, vertical device coordinates
    # 11800..21000 -> 12600..20200, expected camera distance 14 * 9200 / 7600.
    Assert-NcmaTestWindow
    try {
        $null = Invoke-NcmaProbeAdb emu event send 3:47:0 3:57:71 3:53:16000 3:54:11800 3:58:90 1:330:1 0:0:0
        $null = Invoke-NcmaProbeAdb emu event send 3:47:1 3:57:72 3:53:16000 3:54:21000 3:58:90 0:0:0
        Start-Sleep -Milliseconds 160
        $null = Invoke-NcmaProbeAdb emu event send 3:47:0 3:54:12600 3:47:1 3:54:20200 0:0:0
        Start-Sleep -Milliseconds 350
    } finally {
        $null = Invoke-NcmaProbeAdb emu event send 3:47:1 3:57:-1 0:0:0 3:47:0 3:57:-1 1:330:0 0:0:0
    }
}

Install-NcmaEmulatorProbe $app $apk $GameDirectory $AndroidSdk
try {
    $since = Invoke-NcmaProbeAdb shell date +%s.%3N
    if ($since -notmatch '^\d+\.\d{3}$') { throw 'Invalid emulator timestamp.' }
    $launch = Invoke-NcmaProbeAdb shell am start -W -S -n $component
    if ($launch -notcontains 'Status: ok') { throw "Launch failed. $launch" }
    $processId = Invoke-NcmaProbeAdb shell pidof $app
    if ($processId -notmatch '^\d+$') { throw 'Missing window process.' }
    $first = Wait-NcmaWindowEvent 'PRESENT frame=60 ' 1
    if ($first -notmatch 'swaps=1 ') { throw "Repeated swapchain allocation. $first" }
    $a = Save-NcmaWindowFrame 'start'
    $y = [int]($a.height*.45)
    Assert-NcmaTestWindow
    Invoke-NcmaProbeAdb shell input swipe ([int]($a.width*.37)) $y ([int]($a.width*.56)) $y 460
    $camera = Wait-NcmaWindowEvent 'CAMERA ' 1
    if ($camera -notmatch 'CAMERA (yaw=[0-9.-]+ distance=[0-9.]+)') { throw 'Missing camera state.' }
    $state = $Matches[1]
    Start-Sleep -Milliseconds 350
    $b = Save-NcmaWindowFrame 'orbit'
    $change = Measure-NcmaWindowChange $a $b
    if ($change -lt .04) { throw 'Drag did not change the rendered scene.' }
    if ($Pinch) {
        $yaw = $state.Split(' ')[0]
        Invoke-NcmaPinch
        $camera = Wait-NcmaWindowEvent 'CAMERA ' 3
        if (!$camera.Contains("$yaw distance=16.95")) { throw "Unexpected pinch result. $camera" }
        $state = "$yaw distance=16.95"
        $zoomed = Save-NcmaWindowFrame 'pinch'
        if ((Measure-NcmaWindowChange $b $zoomed) -lt .04) { throw 'Zoom did not change the rendered scene.' }
        $b = $zoomed
    }
    for ($i=1; $i -le $Cycles; ++$i) {
        Assert-NcmaTestWindow
        Invoke-NcmaProbeAdb shell input keyevent KEYCODE_HOME
        $null = Wait-NcmaWindowEvent 'RELEASE' $i
        Start-Sleep -Milliseconds 450
        $back = Invoke-NcmaProbeAdb shell am start -W -n $component
        if ($back -notcontains 'Status: ok' -or (Invoke-NcmaProbeAdb shell pidof $app) -ne $processId) {
            throw 'Expected a warm resume in the same process.'
        }
        $event = Wait-NcmaWindowEvent 'PRESENT frame=60 ' ($i+1)
        if (!$event.Contains($state) -or !$event.Contains('swaps=1 ')) { throw "Resume mismatch. $event" }
        $null = Wait-NcmaWindowEvent 'DEPTH red-first ' ($i+1)
        $null = Wait-NcmaWindowEvent 'HUD amber covered=' ($i+1)
    }
    $c = Save-NcmaWindowFrame 'resumed'
    $drift = Measure-NcmaWindowChange $b $c
    if ($drift -gt .035) { throw 'Resumed image differs from the retained view.' }
    [ordered]@{apk=(Get-FileHash -LiteralPath $apk).Hash; pid=$processId; cycles=$Cycles; state=$state;
        width=$a.width; height=$a.height; amber=$a.amber; red=$a.red; changed=$change; drift=$drift} |
        ConvertTo-Json | Tee-Object -FilePath "$evidence\result.json"
    Write-Output 'PASS visible Vulkan window, depth, HUD, orbit and resume'
} finally { Invoke-NcmaProbeAdb shell am force-stop $app }
