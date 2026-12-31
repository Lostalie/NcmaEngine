#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^emulator-[0-9]+$')][string]$Serial,
    [Parameter(Mandatory)][string]$Previous,
    [Parameter(Mandatory)][string]$Next,
    [Parameter(Mandatory)][string]$Output,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [ValidateRange(1,30)][int]$Cycles = 20,
    [ValidateRange(1,10)][int]$Starts = 5,
    [ValidateRange(0,120)][int]$Minutes = 0,
    [switch]$Wide,
    [switch]$Recovery
)
# Dedicated, empty Android 15 M15 AVD only. -Wide temporarily resizes its display.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
. "$PSScriptRoot\AndroidProbe.ps1"
$adb=Join-Path $AndroidSdk 'platform-tools\adb.exe'
$app='org.ncma.m15.relay'
$component="$app/org.ncma.player.MainActivity"
if ((Invoke-NcmaProbeAdb emu avd name | Select-Object -First 1).Trim() -cne 'M15' -or
    (Invoke-NcmaProbeAdb shell getprop sys.boot_completed) -ne '1' -or
    (Invoke-NcmaProbeAdb shell getprop ro.product.cpu.abi) -ne 'x86_64' -or
    (Invoke-NcmaProbeAdb shell getprop ro.build.version.sdk) -ne '35') { throw 'Expected a booted API 35 x86_64 M15 emulator.' }
if (Invoke-NcmaProbeAdb shell pm list packages $app) { throw 'An existing installation must not be overwritten by this test. Use a fresh M15 AVD.' }
& "$PSScriptRoot\Test-AndroidUpgrade.ps1" -Previous $Previous -Next $Next -AndroidSdk $AndroidSdk -Sample Console
$old=Get-Content -LiteralPath "$Previous\build.json" -Raw | ConvertFrom-Json
$new=Get-Content -LiteralPath "$Next\build.json" -Raw | ConvertFrom-Json
if ($old.target.ApplicationId -cne $app -or $old.target.Version -ne 1 -or $old.target.ProgressFormat -ne 1 -or
    $old.slot -cne 'game' -or $old.renderer -cne 'AndroidCanvas' -or
    $new.target.Version -ne 4 -or $new.target.ProgressFormat -ne 2) { throw 'Expected Console A and D.' }
if (Test-Path -LiteralPath $Output) { throw 'Choose a fresh evidence directory.' }
$dir=(New-Item -ItemType Directory -Path $Output).FullName
Add-Type -AssemblyName System.Drawing
$launches=[Collections.Generic.List[object]]::new()
$pauses=[Collections.Generic.List[object]]::new()
$memory=[Collections.Generic.List[object]]::new()
$activity=@{}
$interruption=$null
$scale=1032.0/540
$left=(1920-960*$scale)/2
function Wait-NcmaConsoleEvent([string]$Pattern,[int]$Count=1) {
    $until=[datetime]::UtcNow.AddSeconds(20)
    do {
        $lines=@(Invoke-NcmaProbeAdb logcat -d -T $activity.since "--pid=$($activity.process)" -s NcmaMobile:I AndroidRuntime:E)
        $lines | Set-Content -LiteralPath "$dir\$($activity.name).log"
        if ($lines -match 'FATAL EXCEPTION|E NcmaMobile') { throw "Player failure in $($activity.name)" }
        $hits=@($lines -match "NcmaMobile: $Pattern")
        if ($hits.Count -ge $Count) { return $hits[-1] }
        Start-Sleep -Milliseconds 180
    } while ([datetime]::UtcNow -lt $until)
    throw "Missing $Pattern in $($activity.name)"
}
function Start-NcmaConsole([string]$Name,$Build,[string]$Status,[switch]$AfterExit) {
    $activity.since=Invoke-NcmaProbeAdb shell date +%s.%3N
    $activity.name=$Name
    if ($activity.since -notmatch '^\d+\.\d{3}$') { throw 'Invalid Android timestamp' }
    $options=@('shell','am','start','-W')
    if (!$AfterExit) { $options+='-S' }
    $launch=Invoke-NcmaProbeAdb @options -n $component
    if ($launch -notcontains 'Status: ok') { throw "Launch failed: $launch" }
    $activity.process=Invoke-NcmaProbeAdb shell pidof $app
    if ($activity.process -notmatch '^\d+$') {throw 'Expected one game process'}
    $null=Wait-NcmaConsoleEvent "created $($Build.content) x86_64"
    $null=Wait-NcmaConsoleEvent 'surface=1920x1032 logical=960x540'
    $null=Wait-NcmaConsoleEvent "draw=menu.title .* $Status"
    $null=Wait-NcmaConsoleEvent 'foreground=True'
    Wait-NcmaProbeInput $app
    if (($launch -join ' ') -notmatch 'TotalTime:\s+(\d+)') {throw 'Missing TotalTime'}
    $phases=Get-NcmaLaunchPhases (Get-Content -LiteralPath "$dir\$Name.log")
    $launches.Add([ordered]@{name=$Name;process=$activity.process;ms=[int]$Matches[1];phases=$phases})
    Write-Output "PASS $Name $Status"
}
function Send-NcmaConsoleTap([int]$X,[int]$Y) {
    Invoke-NcmaProbeAdb shell input tap ([int]($X*$scale+$left)) ([int]($Y*$scale))
    Start-Sleep -Milliseconds 160
}
function Save-NcmaConsoleFrame([string]$Name,[int]$Width=1920) {
    Start-Sleep -Milliseconds 350
    $file="$dir\$Name.png"
    Save-NcmaProbeImage $app $file
    $image=[Drawing.Bitmap]::new($file)
    try {
        if ($image.Width -ne $Width -or $image.Height -ne 1080) { throw 'Unexpected screen dimensions.' }
        $color=$image.GetPixel((240+($Width-1920)/2),461)
        return [ordered]@{r=[int]$color.R;g=[int]$color.G;b=[int]$color.B}
    } finally { $image.Dispose() }
}
function Test-NcmaConsoleVolume([string]$Edition) {
    Send-NcmaConsoleTap 180 359
    $null=Wait-NcmaConsoleEvent 'draw=menu.options '
    if ($Edition -ceq 'A') {
        # Set the master volume to 60% on A. D must restore it without touching the slider.
        $null=Invoke-NcmaProbeAdb shell input swipe 740 469 511 469 350
    }
    $null=Save-NcmaConsoleFrame "$Edition-volume"
    $image=[Drawing.Bitmap]::new("$dir\$Edition-volume.png")
    try {
        # Sample the authored slider just outside the thumb on each side.
        if ($image.GetPixel(480,469).G -lt 200 -or $image.GetPixel(542,469).G -gt 95) {
            throw "Expected the 60 percent master volume on $Edition."
        }
    } finally { $image.Dispose() }
    $null=Invoke-NcmaProbeAdb shell input keyevent KEYCODE_BACK
    $null=Wait-NcmaConsoleEvent 'draw=menu.title ' 2
}
function Invoke-NcmaConsoleBackground([int]$Index,[string]$Page) {
    $null=Invoke-NcmaProbeAdb shell input keyevent KEYCODE_HOME
    $lost=Wait-NcmaConsoleEvent 'foreground=False' $Index
    if ($lost -notmatch "tick=(\d+) page=menu\.$Page") {throw "Pause state changed: $lost"}
    $tick=$Matches[1]
    Start-Sleep -Milliseconds 380
    $back=Invoke-NcmaProbeAdb shell am start -W -n $component
    if ($back -notcontains 'Status: ok' -or (Invoke-NcmaProbeAdb shell pidof $app) -ne $activity.process) {throw 'Unexpected process restart'}
    $found=Wait-NcmaConsoleEvent 'foreground=True' ($Index+1)
    if ($found -notmatch "tick=$tick page=menu\.$Page") {throw "Unexpected catch-up: $lost -> $found"}
    $pauses.Add([ordered]@{index=$Index;tick=[long]$tick;page=$Page})
    Start-Sleep -Milliseconds 360
}
function Measure-NcmaConsoleMemory([int]$Elapsed) {
    $sample=Invoke-NcmaProbeAdb shell dumpsys meminfo $app
    $sample | Set-Content -LiteralPath "$dir\memory-$Elapsed.txt"
    if (($sample -join ' ') -notmatch 'TOTAL PSS:\s+(\d+)') { throw 'Missing PSS' }
    $memory.Add([ordered]@{seconds=$Elapsed;pssKiB=[int]$Matches[1]})
}
if ((Invoke-NcmaProbeAdb install --no-incremental "$Previous\$app.apk") -notcontains 'Success') {throw 'A install failed'}
Start-NcmaConsole 'A' $old 'checkpoint=- completed=False'
if ($Wide) { Test-NcmaConsoleVolume 'A' }
Send-NcmaConsoleTap 180 255
$null=Wait-NcmaConsoleEvent 'draw=menu.play level=console'
Send-NcmaConsoleTap 180 310
$null=Wait-NcmaConsoleEvent 'draw=menu.play .*checkpoint=amber'
$before=Save-NcmaConsoleFrame 'A-amber'
Start-NcmaConsole 'A-restart' $old 'checkpoint=amber completed=False'
Send-NcmaConsoleTap 180 307
$null=Wait-NcmaConsoleEvent 'draw=menu.play .*checkpoint=amber'
if ((Invoke-NcmaProbeAdb install --no-incremental -r "$Next\$app.apk") -notcontains 'Success') {throw 'D upgrade failed'}
Start-NcmaConsole 'D-upgrade' $new 'checkpoint=amber completed=False version=4'
if ($Wide) { Test-NcmaConsoleVolume 'D' }
Send-NcmaConsoleTap 180 307
$null=Wait-NcmaConsoleEvent 'draw=menu.play .*checkpoint=amber'
$after=Save-NcmaConsoleFrame 'D-continue'
if ($before.r -lt 240 -or $after.r -lt 240 -or $after.g -lt $before.g+20) { throw 'Expected amber to gold lamp change.' }
Send-NcmaConsoleTap 730 310
$null=Wait-NcmaConsoleEvent 'draw=menu.pause .*checkpoint=amber'
Send-NcmaConsoleTap 460 229
$null=Wait-NcmaConsoleEvent 'draw=menu.play .*checkpoint=amber' 2
for ($i=1;$i -le $Starts;$i++) {
    Start-NcmaConsole "D-cold-$i" $new 'checkpoint=amber completed=False version=4'
    Send-NcmaConsoleTap 180 307
    $null=Wait-NcmaConsoleEvent 'draw=menu.play .*checkpoint=amber'
    if ($launches[-1].phases.Contains('activity')) {
        $null=Wait-NcmaConsoleEvent 'launch=play '
        $phases=Get-NcmaLaunchPhases (Get-Content -LiteralPath "$dir\$($activity.name).log")
        if (!$phases.Contains('input') -or $phases.play -lt $phases.input) { throw 'Invalid first response timing.' }
        $launches[-1].phases=$phases
    }
}
Send-NcmaConsoleTap 850 56
$null=Wait-NcmaConsoleEvent 'draw=menu.pause .*checkpoint=amber'
Invoke-NcmaConsoleBackground 1 'pause'
Send-NcmaConsoleTap 463 170
$null=Wait-NcmaConsoleEvent 'draw=menu.play .*checkpoint=amber' 2
for ($i=2;$i -le $Cycles;$i++) { Invoke-NcmaConsoleBackground $i 'play' }
Write-Output "PASS $Cycles pause and resume pairs, $Starts cold starts"
if ($Recovery) {
    $interruption=Invoke-NcmaProbeRecovery $app $activity.process $new.apk $dir
    Start-NcmaConsole 'D-recovered' $new 'checkpoint=amber completed=False version=4' -AfterExit
    if ($activity.process -ceq $interruption.before) {throw 'Expected a new Console process.'}
    Send-NcmaConsoleTap 180 307
    $null=Wait-NcmaConsoleEvent 'draw=menu.play level=console .*checkpoint=amber completed=False version=4'
    $interruption.after=$activity.process
    $interruption.checkpoint='console/amber'
    Write-Output 'PASS sleep, wake and Console checkpoint in a new process'
}
$clock=[Diagnostics.Stopwatch]::StartNew()
Measure-NcmaConsoleMemory 0
if ($Minutes -gt 0) {
    $lastTick=-1
    for ($m=1;$m -le $Minutes;$m++) {
        $remaining=60*$m-$clock.Elapsed.TotalSeconds
        if ($remaining -gt 0) {Start-Sleep -Milliseconds ([int]($remaining*1000))}
        if ((Invoke-NcmaProbeAdb shell pidof $app) -ne $activity.process) {throw 'Soak lost game process'}
        $line=Wait-NcmaConsoleEvent 'frames='
        if ($line -notmatch 'frames=(\d+) draws=(\d+) tick=(\d+)' -or [long]$Matches[3] -le $lastTick) {throw 'Soak clock stopped'}
        $lastTick=[long]$Matches[3]
        $line | Add-Content "$dir\soak.log"
        Measure-NcmaConsoleMemory ([int]$clock.Elapsed.TotalSeconds)
    }
}
$clock.Stop()
if ($Wide) {
    Invoke-NcmaProbeWide $app {
        $null=Wait-NcmaConsoleEvent 'surface=2400x1032 .*X = 282[.,]66'
        Start-Sleep -Milliseconds 650
        Assert-NcmaProbeForeground $app
        # At the old offset the first tap would select amber and the second blue.
        # Now the first must miss the HUD and the second must select mint.
        $null=Invoke-NcmaProbeAdb shell input tap 210 592
        $null=Invoke-NcmaProbeAdb shell input tap 1353 592
        $gold=Save-NcmaConsoleFrame 'D-wide' 2400
        if ($gold.g -ne $after.g -or $gold.r -ne $after.r) { throw 'The scaled HUD changed unexpectedly.' }
    }
    $null=Wait-NcmaConsoleEvent 'surface=1920x1032 .*X = 42[.,]66' 2
    Start-Sleep -Milliseconds 650
    if ((Invoke-NcmaProbeAdb shell pidof $app) -ne $activity.process) { throw 'Console restarted during resize.' }
    $null=Save-NcmaConsoleFrame 'D-normal'
} else { Send-NcmaConsoleTap 440 310 }
Send-NcmaConsoleTap 730 310
Send-NcmaConsoleTap 750 415
$null=Wait-NcmaConsoleEvent 'draw=menu.title .*completed=True version=4'
$null=Save-NcmaConsoleFrame 'D-completed'
Start-NcmaConsole 'D-reopen' $new 'checkpoint=- completed=True version=4'
$null=Invoke-NcmaProbeAdb shell am force-stop $app
[ordered]@{result='PASS';serial=$Serial;api=35;abi='x86_64';project=$new.project;previous=$old.apk;next=$new.apk;
    launches=$launches;pauses=$pauses;before=$before;after=$after;seconds=$clock.Elapsed.TotalSeconds;memory=$memory;
    wide=[bool]$Wide;recovery=$interruption} |
    ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$dir\result.json" -Encoding utf8NoBOM
Write-Output "PASS Console A to D, cold restart after completion. Evidence $dir"
