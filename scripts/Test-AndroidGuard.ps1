#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^emulator-[0-9]+$')][string]$Serial,
    [Parameter(Mandatory)][string]$GameDirectory,
    [Parameter(Mandatory)][string]$Output,
    [string]$PreviousInstall,
    [string]$UpgradeDirectory,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [ValidateRange(1,20)][int]$Cycles = 3,
    [ValidateRange(0,10)][int]$Starts = 0,
    [ValidateRange(0,120)][int]$Minutes = 0,
    [switch]$MultiTouch,
    [switch]$Wide,
    [switch]$Recovery,
    [switch]$EmptyTitle,
    [switch]$LaunchOnly
)
# Explicitly restricted to a dedicated, 1920 x 1080 M15 AVD and the Guard example.
# A repeat run starts a new Guard game only after verifying the installed test APK.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
. "$PSScriptRoot\AndroidProbe.ps1"
. "$PSScriptRoot\AndroidBuildReceipt.ps1"
. "$PSScriptRoot\AndroidPresentIntervals.ps1"
if ($LaunchOnly -and ($Minutes -or $UpgradeDirectory -or $Wide -or $Recovery)) { throw 'LaunchOnly cannot upgrade, resize, interrupt or soak.' }
$adb=Join-Path $AndroidSdk 'platform-tools\adb.exe'
$tools=Join-Path $AndroidSdk 'build-tools\35.0.0'
$app='org.ncma.m15.guard'
$component="$app/org.ncma.player.MainActivity"
if ((Invoke-NcmaProbeAdb emu avd name | Select-Object -First 1).Trim() -cne 'M15' -or
    (Invoke-NcmaProbeAdb shell getprop sys.boot_completed) -ne '1' -or
    (Invoke-NcmaProbeAdb shell getprop ro.product.cpu.abi) -ne 'x86_64' -or
    (Invoke-NcmaProbeAdb shell getprop ro.build.version.sdk) -ne '35') { throw 'Expected a booted API 35 x86_64 M15 emulator.' }
$build=Read-NcmaAndroidBuild $GameDirectory
Assert-NcmaAndroidSample $build.game 'Guard'
if ($UpgradeDirectory) {
    & "$PSScriptRoot\Test-AndroidUpgrade.ps1" -Previous $GameDirectory -Next $UpgradeDirectory -AndroidSdk $AndroidSdk -Sample Guard
    $upgrade=Read-NcmaAndroidBuild $UpgradeDirectory
}
$installed=(Invoke-NcmaProbeAdb shell pm list packages $app) -ccontains "package:$app"
if ($installed) {
    $location=Invoke-NcmaProbeAdb shell pm path $app
    if (!$PreviousInstall) { throw 'Use a fresh M15 AVD or specify the previous Guard test build for a repeat run.' }
    $prior=Read-NcmaAndroidBuild $PreviousInstall
    Assert-NcmaAndroidSample $prior.game 'Guard'
    if ($prior.game.ApplicationId -cne $app -or $prior.game.Project -cne $build.game.Project -or
        $prior.record.certificate -cne $build.record.certificate -or $prior.game.Version -gt $build.game.Version -or
        $location -cnotmatch '^package:(/data/app/[a-zA-Z0-9+_.=~/-]+/base\.apk)$') { throw 'Unexpected Guard installation.' }
    $digest=Invoke-NcmaProbeAdb shell sha256sum $Matches[1]
    if (($digest -split ' ')[0] -ne $prior.record.apk) { throw 'Installed APK differs from the selected prior build.' }
}
if (Test-Path -LiteralPath $Output) { throw 'Choose a fresh evidence directory.' }
$dir=(New-Item -ItemType Directory -Path $Output).FullName
Add-Type -AssemblyName System.Drawing
$scale=1032.0/540
$left=(1920-960*$scale)/2
$activity=@{}
$launches=[Collections.Generic.List[object]]::new()
$pauses=[Collections.Generic.List[object]]::new()
$frames=[Collections.Generic.List[object]]::new()
$changes=[Collections.Generic.List[object]]::new()
$memory=[Collections.Generic.List[object]]::new()
$pacing=$null
$interruption=$null
function Get-NcmaGuardLog {
    $lines=@(Invoke-NcmaProbeAdb logcat -d -T $activity.since "--pid=$($activity.process)" -s NcmaMobile:I NcmaScene:I AndroidRuntime:E libc:F)
    $lines | Set-Content -LiteralPath "$dir\$($activity.name).log" -Encoding utf8NoBOM
    if ($lines -match 'FATAL EXCEPTION|Fatal signal|E NcmaMobile|E NcmaScene|Vulkan failed') {
        throw "Player failure in $($activity.name).log"
    }
    return $lines
}
function Wait-NcmaGuardEvent([string]$Pattern,[int]$Count=1) {
    $until=[datetime]::UtcNow.AddSeconds(20)
    do {
        $lines=Get-NcmaGuardLog
        $found=@($lines -match $Pattern)
        if ($found.Count -ge $Count) { return $found[-1] }
        Start-Sleep -Milliseconds 160
    } while ([datetime]::UtcNow -lt $until)
    throw "Missing event $Pattern in $($activity.name).log"
}
function Start-NcmaGuard([string]$Name,$Package,[string]$State,[switch]$AfterExit) {
    $activity.name=$Name
    $activity.since=Invoke-NcmaProbeAdb shell date +%s.%3N
    if ($activity.since -notmatch '^\d+\.\d{3}$') { throw 'Invalid AVD time.' }
    $options=@('shell','am','start','-W')
    if (!$AfterExit) { $options+='-S' }
    $result=Invoke-NcmaProbeAdb @options -n $component
    if ($result -notcontains 'Status: ok') { throw "Cannot start $Name." }
    $activity.process=Invoke-NcmaProbeAdb shell pidof $app
    if ($activity.process -notmatch '^\d+$') { throw 'Expected one player process.' }
    $null=Wait-NcmaGuardEvent "created $($Package.record.content) x86_64"
    $null=Wait-NcmaGuardEvent 'surface=1920x1032 logical=960x540'
    $null=Wait-NcmaGuardEvent "draw=menu.title .* $State version=$($Package.game.Version)"
    $first=Wait-NcmaGuardEvent 'NcmaScene: PRESENT frame=1 '
    if ($first -notmatch 'meshes=[1-9]\d* draws=(\d+) joints=0 shadow=0' -or
        ([int]$Matches[1] -eq 0) -ne [bool]$EmptyTitle) { throw "Unexpected title presentation. $first" }
    if (($result -join ' ') -notmatch 'TotalTime:\s+(\d+)') { throw 'Missing launch time.' }
    $elapsed=[int]$Matches[1]
    $phases=Get-NcmaLaunchPhases (Get-NcmaGuardLog)
    if ($phases.Contains('activity') -and (!$phases.Contains('present') -or !$phases.Contains('hud'))) {
        # The native queue and the Android UI thread log independently.
        $null=Wait-NcmaGuardEvent 'launch=present '
        $null=Wait-NcmaGuardEvent 'launch=hud '
        $phases=Get-NcmaLaunchPhases (Get-NcmaGuardLog)
    }
    $launches.Add([ordered]@{name=$Name;pid=$activity.process;ms=$elapsed;apk=$Package.record.apk;phases=$phases})
    if (!$LaunchOnly) {Wait-NcmaProbeInput $app}
    Write-Output "PASS $Name title and Vulkan window"
}
function Measure-NcmaGuardResponse {
    $phases=Get-NcmaLaunchPhases (Get-NcmaGuardLog)
    if ($phases.Contains('input')) {
        $null=Wait-NcmaGuardEvent 'launch=world '
        $phases=Get-NcmaLaunchPhases (Get-NcmaGuardLog)
        if ($phases.world -lt $phases.input -or !$phases.Contains('play')) { throw 'Invalid first response timing.' }
        $launches[-1].phases=$phases
    }
}
function Send-NcmaGuardTap([int]$X,[int]$Y) {
    Invoke-NcmaProbeAdb shell input tap ([int]($X*$scale+$left)) ([int]($Y*$scale))
    Start-Sleep -Milliseconds 200
}
function Send-NcmaGuardSwipe([int]$X,[int]$Y,[int]$EndX,[int]$EndY,[int]$MS) {
    Invoke-NcmaProbeAdb shell input swipe ([int]($X*$scale+$left)) ([int]($Y*$scale)) `
        ([int]($EndX*$scale+$left)) ([int]($EndY*$scale)) $MS
    Start-Sleep -Milliseconds 230
}
function Send-NcmaGuardTwoPointers {
    # M15's portrait digitizer is rotated 90 degrees in landscape. Keep one
    # finger in the camera zone while moving the stick with the other.
    if (!((Invoke-NcmaProbeAdb shell dumpsys activity activities) -match 'ResumedActivity.*org\.ncma\.m15\.guard/') -or
        !((Invoke-NcmaProbeAdb shell dumpsys input) -match 'Viewport INTERNAL: displayId=0, .*orientation=1, .*deviceSize=\[1920, 1080\]')) {
        throw 'Expected Guard in the 1920 x 1080 M15 landscape viewport.'
    }
    try {
        $null=Invoke-NcmaProbeAdb emu event send 3:47:0 3:57:71 3:53:14850 3:54:4945 3:58:90 1:330:1 0:0:0
        $null=Invoke-NcmaProbeAdb emu event send 3:47:1 3:57:72 3:53:21856 3:54:17400 3:58:90 0:0:0
        $null=Wait-NcmaGuardEvent 'touch=stick\+camera'
        $null=Invoke-NcmaProbeAdb emu event send 3:47:0 3:53:24500 0:0:0
        Start-Sleep -Milliseconds 850
    } finally {
        $null=Invoke-NcmaProbeAdb emu event send 3:47:1 3:57:-1 0:0:0 3:47:0 3:57:-1 1:330:0 0:0:0
    }
}
function Save-NcmaGuardFrame([string]$Name,[int]$Width=1920) {
    Start-Sleep -Milliseconds 370
    $file="$dir\$Name.png"
    Save-NcmaProbeImage $app $file
    $image=[Drawing.Bitmap]::new($file)
    try {
        if ($image.Width -ne $Width -or $image.Height -ne 1080) { throw 'Unexpected screen dimensions.' }
        $offset=($Width-1920)/2
        $colors=[Collections.Generic.HashSet[int]]::new()
        for ($x=560;$x -lt 1380;$x+=8) {
            for ($y=240;$y -lt 720;$y+=8) {
                $null=$colors.Add($image.GetPixel(($x+$offset),$y).ToArgb())
            }
        }
        # Sample inside the character silhouette, away from the HUD and navigation bar.
        $cyan=$blue=0
        for ($x=914;$x -lt 1012;$x+=6) {
            for ($y=384;$y -le 610;$y+=6) {
                $p=$image.GetPixel(($x+$offset),$y)
                if ($p.G -gt $p.R+50 -and $p.B -gt $p.R+50 -and $p.B-$p.G -lt 35) { $cyan++ }
                if ($p.B -gt $p.G+35 -and $p.B -gt $p.R+50) { $blue++ }
            }
        }
        $frames.Add([ordered]@{file="$Name.png";colors=$colors.Count;cyan=$cyan;blue=$blue;sha256=(Get-FileHash -LiteralPath $file).Hash})
        if ($Name -in 'yard','amber','orbit','continue','retry','hit' -and $colors.Count -lt 50) {
            throw "No textured or shaded scene found under the HUD in $Name."
        }
    } finally { $image.Dispose() }
}
function Test-NcmaGuardChange([string]$Before,[string]$After,[double]$Min,[double]$Max) {
    $a=[Drawing.Bitmap]::new("$dir\$Before.png")
    try {
        $b=[Drawing.Bitmap]::new("$dir\$After.png")
        try {
            $total=$changed=0
            for ($x=560;$x -lt 1380;$x+=6) {
                for ($y=240;$y -lt 720;$y+=6) {
                    $c=$a.GetPixel($x,$y)
                    $d=$b.GetPixel($x,$y)
                    $total++
                    if ([Math]::Abs($c.R-$d.R) -gt 35 -or [Math]::Abs($c.G-$d.G) -gt 35 -or
                        [Math]::Abs($c.B-$d.B) -gt 35) { $changed++ }
                }
            }
            $fraction=$changed/$total
            $changes.Add([ordered]@{before=$Before;after=$After;changed=$changed;samples=$total;fraction=$fraction})
            if ($fraction -lt $Min -or $fraction -gt $Max) { throw "Unexpected scene change $Before -> $After ($fraction)" }
        } finally { $b.Dispose() }
    } finally { $a.Dispose() }
}
function Test-NcmaGuardBackground([int]$Index) {
    $logs=Get-NcmaGuardLog
    $off=@($logs -match 'foreground=False').Count
    $on=@($logs -match 'foreground=True').Count
    $released=@($logs -match 'NcmaScene: RELEASE').Count
    $bound=@($logs -match 'NcmaScene: VULKAN').Count
    $visible=@($logs -match 'NcmaScene: PRESENT frame=1 ').Count
    Invoke-NcmaProbeAdb shell input keyevent KEYCODE_HOME
    $lost=Wait-NcmaGuardEvent 'foreground=False' ($off+1)
    if ($lost -notmatch 'tick=(\d+) page=menu.play') { throw "Interrupted page $lost" }
    $tick=$Matches[1]
    $null=Wait-NcmaGuardEvent 'NcmaScene: RELEASE' ($released+1)
    Start-Sleep -Milliseconds 450
    $back=Invoke-NcmaProbeAdb shell am start -W -n $component
    if ($back -notcontains 'Status: ok' -or (Invoke-NcmaProbeAdb shell pidof $app) -ne $activity.process) {
        throw 'Guard unexpectedly restarted.'
    }
    $ready=Wait-NcmaGuardEvent 'foreground=True' ($on+1)
    if ($ready -notmatch "tick=$tick page=menu.play") { throw "Gameplay advanced while suspended $lost / $ready" }
    $null=Wait-NcmaGuardEvent 'NcmaScene: VULKAN' ($bound+1)
    $line=Wait-NcmaGuardEvent 'NcmaScene: PRESENT frame=1 ' ($visible+1)
    if ($line -notmatch 'joints=[1-9]\d* shadow=1') { throw 'Restored window has no skinned character or shadow pass.' }
    $pauses.Add([ordered]@{cycle=$Index;tick=[long]$tick;pid=$activity.process})
}
function Measure-NcmaGuardMemory([int]$Minute,[long]$Tick) {
    $sample=Invoke-NcmaProbeAdb shell dumpsys meminfo $app
    $sample | Set-Content -LiteralPath "$dir\memory-$Minute.txt"
    if (($sample -join ' ') -notmatch 'TOTAL PSS:\s+(\d+)') { throw 'Missing PSS.' }
    $memory.Add([ordered]@{minute=$Minute;tick=$Tick;pssKiB=[int]$Matches[1]})
}
function Test-NcmaGuardSoak {
    # The yard remains live with animation, Jolt, GPU skinning and shadows. Keep
    # log slices small so that a bounded device log buffer cannot lose a window.
    $samples=[Collections.Generic.List[string]]::new()
    $clock=[Diagnostics.Stopwatch]::StartNew()
    Measure-NcmaGuardMemory 0 0
    $lastTick=0L
    for ($m=1;$m -le $Minutes;$m++) {
        $remaining=60*$m-$clock.Elapsed.TotalSeconds
        if ($remaining -gt 0) { Start-Sleep -Milliseconds ([int]($remaining*1000)) }
        if ((Invoke-NcmaProbeAdb shell pidof $app) -ne $activity.process) { throw 'Lost Guard process.' }
        $activity.name="steady-$m"
        $next=Invoke-NcmaProbeAdb shell date +%s.%3N
        $lines=Get-NcmaGuardLog
        $activity.since=$next
        if ($lines -match 'foreground=False|NcmaScene: RELEASE|draw=menu.pause') { throw 'Interrupted Guard soak.' }
        $scene=@($lines -match 'scene=yard .*bones=16 .*health=100 hits=0')
        if (!$scene.Count -or $scene[-1] -notmatch 'tick=(\d+)' -or [long]$Matches[1] -le $lastTick) {
            throw 'Yard simulation did not advance.'
        }
        $lastTick=[long]$Matches[1]
        $before=$samples.Count
        foreach ($line in $lines) {
            if ($line -match 'NcmaMobile: pacing=(\d+) ' -and [int]$Matches[1] -gt $samples.Count) {
                if ([int]$Matches[1] -ne $samples.Count+1) { throw 'Missing present window.' }
                $samples.Add($line)
            }
        }
        if ($samples.Count -eq $before) { throw 'No new complete present window.' }
        $samples | Set-Content -LiteralPath "$dir\pacing.log" -Encoding utf8NoBOM
        Measure-NcmaGuardMemory $m $lastTick
        "$m $lastTick $($samples.Count) $($memory[-1].pssKiB)" | Add-Content "$dir\soak.log"
    }
    $clock.Stop()
    $activity.name='after-soak'
    $timing=Measure-NcmaPresentIntervals $samples.ToArray()
    $timing.elapsedSeconds=$clock.Elapsed.TotalSeconds
    return $timing
}
$initial=$build.record.apk
if (!$installed -or $prior.record.apk -cne $build.record.apk) {
    $installArgs=@('install','--no-incremental')
    if ($installed) { $installArgs+='-r' }
    if ((Invoke-NcmaProbeAdb @installArgs $build.apk) -notcontains 'Success') { throw 'Guard install failed.' }
}
Start-NcmaGuard 'start' $build 'checkpoint=\S+ completed=\w+'
for ($i=1;$i -le $Starts;$i++) { Start-NcmaGuard "cold-$i" $build 'checkpoint=\S+ completed=\w+' }
if ($LaunchOnly) {
    $null=Invoke-NcmaProbeAdb shell am force-stop $app
    [ordered]@{result='PASS';mode='launch';serial=$Serial;api=35;abi='x86_64';launches=$launches} |
        ConvertTo-Json -Depth 6 | Set-Content "$dir\result.json" -Encoding utf8NoBOM
    return
}
Save-NcmaGuardFrame 'title'
Send-NcmaGuardTap 209 255
$first=Wait-NcmaGuardEvent 'draw=menu.(confirm|play) '
if ($first -match 'menu.confirm') { Send-NcmaGuardTap 632 289 }
$null=Wait-NcmaGuardEvent 'draw=menu.play level=yard .*checkpoint=- completed=False'
$null=Wait-NcmaGuardEvent 'NcmaScene: MESH .*bindings=[1-9]'
$null=Wait-NcmaGuardEvent 'scene=yard .*bones=[1-9]\d* .*health=100 hits=0'
Save-NcmaGuardFrame 'yard'
Measure-NcmaGuardResponse
if ($MultiTouch) { Send-NcmaGuardTwoPointers }
else { Send-NcmaGuardSwipe 129 309 129 128 1140 }
$null=Wait-NcmaGuardEvent 'draw=menu.play level=yard .*checkpoint=amber completed=False'
Save-NcmaGuardFrame 'amber'
Send-NcmaGuardSwipe 512 188 725 188 520
$null=Wait-NcmaGuardEvent 'scene=yard .*yaw=0\.88'
Save-NcmaGuardFrame 'orbit'
Test-NcmaGuardChange amber orbit .1 1
for ($cycle=1;$cycle -le $Cycles;$cycle++) { Test-NcmaGuardBackground $cycle }
Save-NcmaGuardFrame 'restored'
Test-NcmaGuardChange orbit restored 0 .05
Send-NcmaGuardTap 855 56
$null=Wait-NcmaGuardEvent 'draw=menu.pause .*checkpoint=amber'
$null=Invoke-NcmaProbeAdb shell am force-stop $app
if ($UpgradeDirectory) {
    if ((Invoke-NcmaProbeAdb install --no-incremental -r $upgrade.apk) -notcontains 'Success') { throw 'Guard upgrade failed.' }
    $build=$upgrade
}
Start-NcmaGuard 'restart' $build 'checkpoint=amber completed=False'
Send-NcmaGuardTap 209 307
$null=Wait-NcmaGuardEvent 'draw=menu.play level=yard .*checkpoint=amber'
$null=Wait-NcmaGuardEvent 'scene=yard pos=-?0\.0\d,[^,]+,-?0\.0\d .*health=100 hits=0'
Save-NcmaGuardFrame 'continue'
Measure-NcmaGuardResponse
if ($UpgradeDirectory) {
    $original=$frames | Where-Object file -eq 'yard.png'
    if ($original.cyan -lt 200 -or $frames[-1].blue -lt 200) { throw 'Expected the cyan Guard A and blue Guard B material fixtures.' }
}
if ($Recovery) {
    $interruption=Invoke-NcmaProbeRecovery $app $activity.process $build.record.apk $dir
    Start-NcmaGuard 'recovered' $build 'checkpoint=amber completed=False' -AfterExit
    if ($activity.process -ceq $interruption.before) { throw 'Expected a new Guard process.' }
    Send-NcmaGuardTap 209 307
    $null=Wait-NcmaGuardEvent 'draw=menu.play level=yard .*checkpoint=amber completed=False'
    $null=Wait-NcmaGuardEvent 'scene=yard pos=-?0\.0\d,[^,]+,-?0\.0\d .*health=100 hits=0'
    Measure-NcmaGuardResponse
    $interruption.after=$activity.process
    $interruption.checkpoint='yard/amber'
    Write-Output 'PASS sleep, wake and Guard checkpoint in a new process'
}
if ($Minutes) {
    $pacing=Test-NcmaGuardSoak
    Save-NcmaGuardFrame 'steady'
    Test-NcmaGuardChange continue steady 0 .05
}
Send-NcmaGuardSwipe 129 309 358 309 1190
$null=Wait-NcmaGuardEvent 'scene=yard .*health=50 hits=0'
$null=Wait-NcmaGuardEvent 'scene=yard .*health=0 hits=0'
$null=Wait-NcmaGuardEvent 'draw=menu.pause .*checkpoint=amber'
Save-NcmaGuardFrame 'failed'
Send-NcmaGuardTap 479 229
$null=Wait-NcmaGuardEvent 'draw=menu.play level=yard .*checkpoint=amber' ($Minutes ? 1 : 2)
Save-NcmaGuardFrame 'retry'
Test-NcmaGuardChange continue retry 0 .05
if ($Wide) {
    $normal=@((Get-NcmaGuardLog) -match 'NcmaScene: VULKAN .*surface=1920x1032').Count
    Invoke-NcmaProbeWide $app {
        $null=Wait-NcmaGuardEvent 'surface=2400x1032 .*X = 282[.,]66'
        $null=Wait-NcmaGuardEvent 'NcmaScene: VULKAN .*surface=2400x1032'
        Start-Sleep -Milliseconds 650
        Assert-NcmaProbeForeground $app
        # Attack at the new button center outside the old logical viewport.
        $null=Invoke-NcmaProbeAdb shell input tap 1880 581
        $null=Wait-NcmaGuardEvent 'scene=yard .*health=100 hits=1'
        $null=Invoke-NcmaProbeAdb shell input swipe 1261 359 1668 359 520
        $null=Wait-NcmaGuardEvent 'scene=yard .*hits=1 yaw=0\.88'
        Save-NcmaGuardFrame 'hit-wide' 2400
    }
    $null=Wait-NcmaGuardEvent 'NcmaScene: VULKAN .*surface=1920x1032' ($normal+1)
    if ((Invoke-NcmaProbeAdb shell pidof $app) -ne $activity.process) { throw 'Guard restarted during resize.' }
    $restored=Get-NcmaGuardLog
    $retained=@($restored -match 'scene=yard .*hits=1 yaw=0\.88').Count
    $null=Wait-NcmaGuardEvent 'scene=yard .*hits=1 yaw=0\.88' ($retained+1)
} else { Send-NcmaGuardTap 836 304 }
$null=Wait-NcmaGuardEvent 'scene=yard .*health=100 hits=1'
$null=Wait-NcmaGuardEvent 'cue=impact played=True'
Save-NcmaGuardFrame 'hit'
Send-NcmaGuardTap 799 434
$null=Wait-NcmaGuardEvent 'draw=menu.title .*completed=True'
$logs=Get-NcmaGuardLog
if (@($logs -match 'cue=impact').Count -ne 1 -or $logs -match 'hits=[2-9]') { throw 'Duplicate impact.' }
Save-NcmaGuardFrame 'complete'
Start-NcmaGuard 'reopen' $build 'checkpoint=- completed=True'
$null=Invoke-NcmaProbeAdb shell am force-stop $app
[ordered]@{result='PASS';serial=$Serial;api=35;abi='x86_64';project=$build.game.Project;initial=$initial;final=$build.record.apk;
    package=$build.record.package;launches=$launches;pauses=$pauses;frames=$frames;changes=$changes;
    memory=$memory;pacing=$pacing;multiTouch=[bool]$MultiTouch;emptyTitle=[bool]$EmptyTitle;wide=[bool]$Wide;recovery=$interruption} |
    ConvertTo-Json -Depth 5 | Set-Content "$dir\result.json" -Encoding utf8NoBOM
Write-Output "PASS Guard checkpoint, camera, $Cycles restores, restart, hazard, retry, hit, impact and completion. Evidence $dir"
