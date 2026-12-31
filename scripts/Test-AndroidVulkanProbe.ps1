#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^emulator-[0-9]+$')][string]$Serial,
    [Parameter(Mandatory)][string]$ProbeDirectory,
    [Parameter(Mandatory)][string]$GameDirectory,
    [string]$AndroidSdk = $env:ANDROID_HOME
)
# This test is confined to the dedicated M15 emulator and the separate probe package.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. "$PSScriptRoot\AndroidProbe.ps1"
$adb = Join-Path $AndroidSdk 'platform-tools\adb.exe'
$app = 'org.ncma.m15.vulkan'
$apk = (Get-Item -LiteralPath (Join-Path $ProbeDirectory 'probe.apk')).FullName
Install-NcmaEmulatorProbe $app $apk $GameDirectory $AndroidSdk
try {
    $since = Invoke-NcmaProbeAdb shell date +%s.%3N
    if ($since -notmatch '^\d+\.\d{3}$') { throw 'Invalid emulator timestamp.' }
    $launch = Invoke-NcmaProbeAdb shell am start -W -S -n "$app/android.app.NativeActivity"
    if ($launch -notcontains 'Status: ok') { throw "Launch failed. $launch" }
    $processId = Invoke-NcmaProbeAdb shell pidof $app
    if ($processId -notmatch '^\d+$') { throw 'Missing probe process.' }
    $deadline = [DateTime]::UtcNow.AddSeconds(20)
    do {
        $log = @(Invoke-NcmaProbeAdb logcat -d -T $since --pid=$processId -s NcmaVulkan:I AndroidRuntime:E platform:E)
        if ($log -match 'NcmaVulkan: (PASS|FAIL)|FATAL EXCEPTION') { break }
        Start-Sleep -Milliseconds 300
    } while ([DateTime]::UtcNow -lt $deadline)
    $log
    $frames = @($log -match 'NcmaVulkan: frame=')
    $devices = @($log -match 'NcmaVulkan: adapter=')
    if ($log -match 'NcmaVulkan: FAIL|FATAL EXCEPTION' -or
        !($log -match 'NcmaVulkan: PASS Android Vulkan surface recreation and six presented frames') -or
        $devices.Count -ne 2 -or $devices[0] -notmatch 'extent=192x108$' -or
        $devices[1] -notmatch 'extent=256x144$' -or $frames.Count -ne 6) {
        throw 'Incomplete or failed Vulkan probe.'
    }
    for ($i = 0; $i -lt 6; ++$i) {
        if ($frames[$i] -notmatch "frame=$($i % 3) rgba=\d+,\d+,\d+,255$") {
            throw 'Unexpected frame sequence.'
        }
    }
} finally {
    Invoke-NcmaProbeAdb shell am force-stop $app
}
