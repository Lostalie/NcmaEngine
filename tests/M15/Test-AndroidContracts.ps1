#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Tool,
    [Parameter(Mandatory)][string]$GuardProject,
    [Parameter(Mandatory)][string]$ConsoleA,
    [Parameter(Mandatory)][string]$ConsoleD,
    [Parameter(Mandatory)][string]$GuardA,
    [Parameter(Mandatory)][string]$GuardB,
    [string]$AndroidSdk=$env:ANDROID_HOME
)
# Test only trusted local fixtures and their receipts. No emulator or installation.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$root=(Get-Item -LiteralPath "$PSScriptRoot\..\..").FullName
$scripts="$root\scripts"
. "$scripts\AndroidBuildReceipt.ps1"
. "$scripts\AndroidPresentIntervals.ps1"
$tools=Join-Path $AndroidSdk 'build-tools\35.0.0'
$work=(New-Item -ItemType Directory -Path "$root\out\m15-tests\$([guid]::NewGuid().ToString('N'))").FullName

function Assert-NcmaRefused([string]$Reason,[scriptblock]$Action) {
    try { $null=& $Action }
    catch {
        if (!$_.Exception.Message.Contains($Reason)) { throw }
        Write-Output "PASS rejected $Reason"
        return
    }
    throw "Expected refusal for $Reason"
}
function Assert-NcmaReviewRejected([string]$Reason) {
    $message=(& dotnet $Tool plan "$work\project\Relay.ncmaproject" "$PSScriptRoot\Guard-B.ncexport" "$work\review" 2>&1 | Out-String)
    if ($LASTEXITCODE -ne 1 -or !$message.Contains($Reason) -or (Test-Path -LiteralPath "$work\review")) {
        throw "Expected $Reason during read-only review. $message"
    }
    Write-Output "PASS rejected $Reason"
}

$null=& "$PSScriptRoot\New-GuardUpgrade.ps1" -Guard $GuardProject -Output "$work\project"
$title="$work\project\Title.ncmascene"
$original=[IO.File]::ReadAllBytes($title)
$scene=Get-Content -LiteralPath $title -Raw | ConvertFrom-Json -AsHashtable
$light=$scene.objects.components | Where-Object typeId -CEQ 'ncma.render.directional_light'
$light.data.isPrimary=$false
$scene | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath $title -Encoding utf8NoBOM -NoNewline
Assert-NcmaReviewRejected 'android_scene_view'
$light.data.isPrimary=$true
$material=$scene.objects.components | Where-Object typeId -CEQ 'ncma.render.material_override' | Select-Object -First 1
$material.data.materialId=[guid]::Empty.ToString()
$material.data.overrideScalars=$true
$scene | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath $title -Encoding utf8NoBOM -NoNewline
Assert-NcmaReviewRejected 'android_scene_material'
[IO.File]::WriteAllBytes($title,$original)
$path="$work\project\Assets\Ceramic.ncmaterial"
$data=Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -AsHashtable
$data.mode='alphaMask'
$data | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath $path -Encoding utf8NoBOM -NoNewline
Assert-NcmaReviewRejected 'android_scene_material_mode'

& "$scripts\Test-AndroidUpgrade.ps1" $ConsoleA $ConsoleD -AndroidSdk $AndroidSdk -Sample Console
& "$scripts\Test-AndroidUpgrade.ps1" $GuardA $GuardB -AndroidSdk $AndroidSdk -Sample Guard
Assert-NcmaRefused 'Version must increase' { & "$scripts\Test-AndroidUpgrade.ps1" $ConsoleD $ConsoleA -AndroidSdk $AndroidSdk }
Assert-NcmaRefused 'Different renderer' { & "$scripts\Test-AndroidUpgrade.ps1" $ConsoleA $GuardB -AndroidSdk $AndroidSdk }
$apk=Read-NcmaAndroidBuild $GuardA
Assert-NcmaRefused 'Unexpected M15 sample' { Assert-NcmaAndroidSample $apk.game 'Console' }
$regenerated=$apk.game | ConvertTo-Json -Depth 32 | ConvertFrom-Json
$regenerated.Project=[guid]::NewGuid().ToString()
Assert-NcmaAndroidSample $regenerated 'Guard'
($regenerated.Levels | Where-Object Id -CEQ 'yard').Points[0].Id='moved'
Assert-NcmaRefused 'Unexpected M15 sample' { Assert-NcmaAndroidSample $regenerated 'Guard' }
Copy-Item -LiteralPath $apk.apk -Destination $work
function Test-NcmaChangedReceipt([string]$Message,[scriptblock]$Change) {
    $fixture=Get-Content -LiteralPath "$GuardA\build.json" -Raw | ConvertFrom-Json
    & $Change $fixture
    $fixture | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath "$work\build.json" -Encoding utf8NoBOM
    Assert-NcmaRefused $Message { Read-NcmaAndroidBuild $work }
}
Test-NcmaChangedReceipt 'Changed APK' { param($f) $f.apk='0'*64 }
Test-NcmaChangedReceipt 'Signing certificate mismatch' { param($f) $f.certificate='0'*64 }
Test-NcmaChangedReceipt 'Unexpected APK entry' { param($f) $f.files[0].bytes++ }
Test-NcmaChangedReceipt 'Content mismatch' { param($f) $f.slot='demo' }
Test-NcmaChangedReceipt 'Scene file checksum mismatch' { param($f) $f.package='0'*64 }
Test-NcmaChangedReceipt 'Scene file size or identity mismatch' {
    param($f) ($f.sceneFiles | Where-Object Path -CEQ 'lib/arm64-v8a/libNcmaScene.so').Size++
}

# Use headers from the real signed APK, keeping all negative fixtures in memory.
function Test-NcmaHeaderPair([string]$Mode) {
    $buffer=[IO.MemoryStream]::new()
    $source=[IO.Compression.ZipFile]::OpenRead($apk.apk)
    try {
        $zip=[IO.Compression.ZipArchive]::new($buffer,[IO.Compression.ZipArchiveMode]::Create,$true)
        try {
            foreach ($abi in 'arm64-v8a','x86_64') {
                if ($abi -ceq 'x86_64' -and $Mode -ceq 'missing') { continue }
                $from=if ($Mode -ceq 'swapped') { 'x86_64' } else { $abi }
                $reader=[IO.BinaryReader]::new($source.GetEntry("lib/$from/libNcmaScene.so").Open())
                try { $header=$reader.ReadBytes(64) } finally { $reader.Dispose() }
                $writer=$zip.CreateEntry("lib/$abi/libNcmaScene.so").Open()
                try { $writer.Write($header,0,($Mode -ceq 'short' ? 10 : 64)) } finally { $writer.Dispose() }
            }
        } finally { $zip.Dispose() }
        $buffer.Position=0
        $zip=[IO.Compression.ZipArchive]::new($buffer,[IO.Compression.ZipArchiveMode]::Read)
        try { Assert-NcmaAndroidLibraries $zip } finally { $zip.Dispose() }
    } finally { $source.Dispose(); $buffer.Dispose() }
}
Test-NcmaHeaderPair 'valid'
Assert-NcmaRefused 'Native ABI mismatch' { Test-NcmaHeaderPair 'swapped' }
Assert-NcmaRefused 'Native ABI mismatch' { Test-NcmaHeaderPair 'short' }
Assert-NcmaRefused 'Native library inventories differ' { Test-NcmaHeaderPair 'missing' }

$line='NcmaMobile: pacing=1 n=600 us=10100000 maxUs=50000 slow=10 longest=4 halfMs=34:590,100:10'
$stats=Measure-NcmaPresentIntervals @($line,$line.Replace('pacing=1','pacing=2'))
if ($stats.intervals -ne 1200 -or $stats.p95UpperMs -ne 17 -or $stats.p99UpperMs -ne 50 -or
    $stats.over30Hz -ne 20 -or $stats.longestOver30Hz -ne 4) { throw 'Invalid histogram reduction.' }
Assert-NcmaRefused 'Non-contiguous' { Measure-NcmaPresentIntervals @($line,$line.Replace('pacing=1','pacing=3')) }
Assert-NcmaRefused 'Incomplete' { Measure-NcmaPresentIntervals @($line.Replace('34:590','34:589')) }
Assert-NcmaRefused 'Invalid present window' { Measure-NcmaPresentIntervals @($line.Replace('slow=10','slow=601')) }
$tail=Measure-NcmaPresentIntervals @($line.Replace('pacing=1','pacing=2')) -FirstWindow 2
if ($tail.windows -ne 1 -or $tail.intervals -ne 600 -or $tail.maxMs -ne 50) { throw 'Invalid second window.' }

# Exercise cleanup and refusal paths without an emulator or any real ADB call.
. "$scripts\AndroidProbe.ps1"
function Test-NcmaEmulatorSizeGuard([string]$Mode) {
    $Serial='emulator-5512'
    $h=@{size='Physical size: 1080x1920';writes=0;started=$false}
    if ($Mode -eq 'override') {$h.size+=' Override size: 1080x2000'}
    $original=$h.size
    function Invoke-NcmaProbeAdb {
        switch ($args -join ' ') {
            'emu avd name' { 'M15' }
            'shell getprop ro.product.cpu.abi' { 'x86_64' }
            'shell getprop ro.build.version.sdk' { '35' }
            'shell wm size' {$h.size -split ' (?=Override)'}
            'shell wm size 1080x2400' {$h.size+=' Override size: 1080x2400';$h.writes++}
            'shell wm size reset' {$h.size='Physical size: 1080x1920';$h.writes++}
            'shell dumpsys activity activities' {if($Mode -ne 'background') { 'ResumedActivity xx org.ncma.m15.guard/app' }}
            default {throw "Unexpected mock call $args"}
        }
    }
    $errorSeen=''
    try {
        Invoke-NcmaProbeWide 'org.ncma.m15.guard' {
            $h.started=$true
            if ($Mode -eq 'failure') {throw 'injected'}
        }
    } catch { $errorSeen=$_.Exception.Message }
    if ($Mode -in 'failure','success') {
        if (!$h.started -or $h.writes -ne 2 -or ($Mode -eq 'failure' ? $errorSeen -ne 'injected' : $errorSeen.Length -gt 0)) {throw "Bad cleanup in $Mode $errorSeen"}
    } elseif ($h.writes -ne 0 -or $h.started -or !$errorSeen) {throw "No refusal in $Mode"}
    if ($h.size -ne $original) {throw "Changed the original in $Mode"}
    "PASS $Mode ($($h.writes) writes) $errorSeen"
}
foreach ($mode in 'success','failure','override','background') {Test-NcmaEmulatorSizeGuard $mode}
# The opt-in sleep/reclaim test must fail closed before issuing commands to
# the wrong player and must still wake its own AVD after a player error.
function Test-NcmaEmulatorRecoveryGuard([string]$Mode,[string]$Reason) {
    $Serial='emulator-5512'
    $fake=@{sleep=0;wake=0}
    function Invoke-NcmaProbeAdb {
        switch -Wildcard ($args -join ' ') {
            'emu avd name' { if ($Mode -eq 'other') {'Other'} else {'M15'} }
            'shell getprop ro.product.cpu.abi' { 'x86_64' }
            'shell getprop ro.build.version.sdk' { '35' }
            'shell pidof org.ncma.m15.guard' { if ($Mode -eq 'pid') {'213'} else {'745'} }
            'shell dumpsys activity activities' { 'ResumedActivity xx org.ncma.m15.guard/app' }
            'shell pm path org.ncma.m15.guard' { 'package:/data/app/test/base.apk' }
            'shell sha256sum /data/app/test/base.apk' { if ($Mode -eq 'apk') {'different'} else {'a'*64} }
            'shell dumpsys window policy' { if ($Mode -eq 'protected') {'secure=true'} else {'secure=false'} }
            'shell dumpsys power' { 'mWakefulness=Awake' }
            'shell date +%s.%3N' { '123.123' }
            'shell input keyevent KEYCODE_SLEEP' { $fake.sleep++ }
            'shell input keyevent KEYCODE_WAKEUP' { $fake.wake++ }
            'logcat *' { 'AndroidRuntime: FATAL EXCEPTION' }
            default { throw "Unexpected mock call $args" }
        }
    }
    Assert-NcmaRefused $Reason { Invoke-NcmaProbeRecovery 'org.ncma.m15.guard' '745' ('a'*64) $work }
    $expected=[int]($Mode -eq 'player')
    if ($fake.sleep -ne $expected -or $fake.wake -ne $expected) {
        throw "Unexpected screen event in $Mode"
    }
}
Test-NcmaEmulatorRecoveryGuard 'other' 'Wrong M15 AVD'
Test-NcmaEmulatorRecoveryGuard 'pid' 'Wrong M15 AVD'
Test-NcmaEmulatorRecoveryGuard 'apk' 'installed test APK changed'
Test-NcmaEmulatorRecoveryGuard 'protected' 'without a secure lock'
Test-NcmaEmulatorRecoveryGuard 'player' 'Player failure during screen-off'
Write-Output "PASS M15 Android contracts $work"
