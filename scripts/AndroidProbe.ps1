#Requires -Version 7.2
# Dot-sourced by the M15 diagnostic runners, which supply $adb and a validated $Serial.
function Invoke-NcmaProbeAdb {
    & $adb -s $Serial @args
    if ($LASTEXITCODE) { throw 'Probe adb command failed.' }
}

# Keep the first timestamps per process. Recreating a surface can emit another present.
function Get-NcmaLaunchPhases([string[]]$Lines) {
    $phases=[ordered]@{}
    foreach ($line in $Lines) {
        if ($line -match 'NcmaMobile: launch=(\w+) elapsedMs=(\d+)' -and !$phases.Contains($Matches[1])) {
            $phases[$Matches[1]]=[int]$Matches[2]
        }
    }
    return $phases
}

function Assert-NcmaProbeForeground([string]$App) {
    $pattern='ResumedActivity.*'+[regex]::Escape($App)+'/'
    if ($App -cnotin 'org.ncma.m15.relay','org.ncma.m15.guard' -or
        !((Invoke-NcmaProbeAdb shell dumpsys activity activities) -match $pattern)) {
        throw "Expected the M15 test game in the foreground ($App)."
    }
}

# The first Canvas draw can precede the end of the launch rotation. Require
# focus and an active landscape input viewport before sending the first tap.
function Wait-NcmaProbeInput([string]$App) {
    $focus='mCurrentFocus=Window\{[^}]* '+[regex]::Escape($App)+'/org\.ncma\.player\.MainActivity\}'
    $viewport='Viewport INTERNAL: displayId=0, .*orientation=1, .*deviceSize=\[1920, 1080\], isActive=\[1\]'
    $until=[datetime]::UtcNow.AddSeconds(10)
    $stable=0
    do {
        if (((Invoke-NcmaProbeAdb shell dumpsys window) -cmatch $focus) -and
            ((Invoke-NcmaProbeAdb shell dumpsys input) -cmatch $viewport)) {
            if (++$stable -eq 2) {return}
        } else { $stable=0 }
        Start-Sleep -Milliseconds 250
    } while ([datetime]::UtcNow -lt $until)
    throw "No stable landscape input focus for $App."
}

# Preserve binary stdout with Windows PowerShell hosts that convert redirected output to text.
function Save-NcmaProbeImage([string]$App,[string]$File) {
    Assert-NcmaProbeForeground $App
    $capture=[Diagnostics.ProcessStartInfo]::new($adb)
    $capture.UseShellExecute=$false
    $capture.CreateNoWindow=$true
    $capture.RedirectStandardOutput=$true
    foreach ($arg in '-s',$Serial,'exec-out','screencap','-p') { $capture.ArgumentList.Add($arg) }
    $stream=[IO.File]::Open($File,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
    try {
        $child=[Diagnostics.Process]::Start($capture)
        try {
            $child.StandardOutput.BaseStream.CopyTo($stream)
            $child.WaitForExit()
            if ($child.ExitCode) { throw 'Capture failed.' }
        } finally { $child.Dispose() }
    } finally { $stream.Dispose() }
}

# Only opt-in resize tests on the stock M15 AVD may change the virtual screen.
# An existing override is user state. Do not replace or reset it.
function Invoke-NcmaProbeWide([string]$App,[scriptblock]$Check) {
    if ($Serial -cnotmatch '^emulator-[0-9]+$' -or
        (Invoke-NcmaProbeAdb emu avd name | Select-Object -First 1).Trim() -cne 'M15' -or
        (Invoke-NcmaProbeAdb shell getprop ro.product.cpu.abi) -cne 'x86_64' -or
        (Invoke-NcmaProbeAdb shell getprop ro.build.version.sdk) -cne '35' -or
        ((Invoke-NcmaProbeAdb shell wm size) -join ' ') -cne 'Physical size: 1080x1920') {
        throw 'The wide test requires an unmodified 1080x1920 M15 emulator.'
    }
    Assert-NcmaProbeForeground $App
    try {
        $null=Invoke-NcmaProbeAdb shell wm size 1080x2400
        & $Check
    } finally {
        if ((Invoke-NcmaProbeAdb emu avd name | Select-Object -First 1).Trim() -cne 'M15') {
            throw 'The test emulator is no longer connected.'
        }
        $current=(Invoke-NcmaProbeAdb shell wm size) -join ' '
        if ($current -ceq 'Physical size: 1080x1920 Override size: 1080x2400') {
            $null=Invoke-NcmaProbeAdb shell wm size reset
        }
        if (((Invoke-NcmaProbeAdb shell wm size) -join ' ') -cne 'Physical size: 1080x1920') {
            throw 'Could not confirm the original emulator size.'
        }
    }
}

# Opt-in sleep and cached-process test on the dedicated emulator.
# Never dismiss a lock screen or alter security settings. Target one verified APK.
function Invoke-NcmaProbeRecovery([string]$App,[string]$PlayerId,[string]$ApkDigest,[string]$Folder) {
    if ($Serial -cnotmatch '^emulator-[0-9]+$' -or $PlayerId -cnotmatch '^\d+$' -or
        $App -cnotin 'org.ncma.m15.relay','org.ncma.m15.guard' -or
        (Invoke-NcmaProbeAdb emu avd name | Select-Object -First 1).Trim() -cne 'M15' -or
        (Invoke-NcmaProbeAdb shell getprop ro.product.cpu.abi) -cne 'x86_64' -or
        (Invoke-NcmaProbeAdb shell getprop ro.build.version.sdk) -cne '35' -or
        (Invoke-NcmaProbeAdb shell pidof $App) -cne $PlayerId) { throw 'Wrong M15 AVD or player process.' }
    Assert-NcmaProbeForeground $App
    $location=Invoke-NcmaProbeAdb shell pm path $App
    if ($location -isnot [string] -or $location -cnotmatch '^package:(/data/app/[a-zA-Z0-9+_.=~/-]+/base\.apk)$') {
        throw 'Expected a single installed M15 test APK.'
    }
    $digest=Invoke-NcmaProbeAdb shell sha256sum $Matches[1]
    if ($ApkDigest -notmatch '^[a-f0-9]{64}$' -or ($digest -split ' ')[0] -ne $ApkDigest) {
        throw 'The installed test APK changed.'
    }
    if (!((Invoke-NcmaProbeAdb shell dumpsys window policy) -cmatch '^\s*secure=false\s*$') -or
        !((Invoke-NcmaProbeAdb shell dumpsys power) -cmatch '^\s*mWakefulness=Awake\s*$')) {
        throw 'The screen test requires an awake M15 emulator without a secure lock.'
    }
    $scene=$App -ceq 'org.ncma.m15.guard'
    function Wait-NcmaRecoveryStep([string]$Name,[string]$Foreground,[string]$Vulkan) {
        $until=[datetime]::UtcNow.AddSeconds(10)
        do {
            $lines=@(Invoke-NcmaProbeAdb logcat -d -T $since "--pid=$PlayerId" -s NcmaMobile:I NcmaScene:I AndroidRuntime:E libc:F)
            $lines | Set-Content -LiteralPath "$Folder\$Name.log" -Encoding utf8NoBOM
            if ($lines -match 'FATAL EXCEPTION|Fatal signal|E NcmaMobile|E NcmaScene|Vulkan failed') {
                throw "Player failure during $Name."
            }
            $events=@($lines -match 'NcmaMobile: foreground=')
            if ($events.Count -and $events[-1] -match "foreground=$Foreground tick=(\d+) page=menu\.play$") {
                $tick=[long]$Matches[1]
                if (!$scene -or $lines -match "NcmaScene: $Vulkan") {return $tick}
            }
            Start-Sleep -Milliseconds 150
        } while ([datetime]::UtcNow -lt $until)
        throw "Missing gameplay or renderer transition during $Name."
    }
    $since=Invoke-NcmaProbeAdb shell date +%s.%3N
    if ($since -notmatch '^\d+\.\d{3}$') {throw 'Invalid Android timestamp.'}
    try {
        $null=Invoke-NcmaProbeAdb shell input keyevent KEYCODE_SLEEP
        $paused=Wait-NcmaRecoveryStep 'screen-off' 'False' 'RELEASE'
        Start-Sleep -Milliseconds 1000
        if (!((Invoke-NcmaProbeAdb shell dumpsys power) -cmatch '^\s*mWakefulness=Asleep\s*$')) {
            throw 'The emulator did not enter sleep.'
        }
    } finally {
        if ((Invoke-NcmaProbeAdb emu avd name | Select-Object -First 1).Trim() -cne 'M15') {
            throw 'The test AVD disconnected during sleep.'
        }
        $null=Invoke-NcmaProbeAdb shell input keyevent KEYCODE_WAKEUP
    }
    $resumed=Wait-NcmaRecoveryStep 'screen-on' 'True' 'PRESENT frame=1 .*joints=16 shadow=1'
    if ($paused -ne $resumed -or (Invoke-NcmaProbeAdb shell pidof $App) -cne $PlayerId -or
        !((Invoke-NcmaProbeAdb shell dumpsys power) -cmatch '^\s*mWakefulness=Awake\s*$')) {
        throw 'Wake did not resume the same player and simulation step.'
    }
    Assert-NcmaProbeForeground $App
    Start-Sleep -Milliseconds 600
    $since=Invoke-NcmaProbeAdb shell date +%s.%3N
    if ($since -notmatch '^\d+\.\d{3}$') {throw 'Invalid Android timestamp.'}
    $null=Invoke-NcmaProbeAdb shell input keyevent KEYCODE_HOME
    $background=Wait-NcmaRecoveryStep 'background' 'False' 'RELEASE'
    Start-Sleep -Milliseconds 1000
    $escaped=[regex]::Escape($App)
    if ($background -le $resumed -or (Invoke-NcmaProbeAdb shell pidof $App) -cne $PlayerId -or
        ((Invoke-NcmaProbeAdb shell dumpsys activity activities) -match "ResumedActivity.*$escaped/")) {
        throw 'No active play after wake or player is not in the background.'
    }
    # Ask ActivityManager to remove a cached process. No force-stop, uninstall,
    # data clearing or system memory pressure is used to simulate this path.
    $null=Invoke-NcmaProbeAdb shell am kill --user current $App
    $until=[datetime]::UtcNow.AddSeconds(10)
    do {
        $history=(Invoke-NcmaProbeAdb shell dumpsys activity exit-info $App) -join "`n"
        if ($history -match "pid=$PlayerId\b.*\n\s+process=$escaped reason=10 .*subreason=24 \(KILL BACKGROUND\)" -and
            !((Invoke-NcmaProbeAdb shell ps -A) -match "\s$escaped\s*$")) {
            return [ordered]@{before=$PlayerId;pausedTick=$paused;resumedTick=$resumed;backgroundTick=$background;
                reason='KILL BACKGROUND';vulkan=$scene}
        }
        Start-Sleep -Milliseconds 200
    } while ([datetime]::UtcNow -lt $until)
    throw 'No confirmed background exit of the tested player.'
}

function Install-NcmaEmulatorProbe {
    param([ValidateSet('org.ncma.m15.vulkan','org.ncma.m15.window')][string]$App,
          [string]$Apk, [string]$GameDirectory, [string]$AndroidSdk)
    if ($Serial -cnotmatch '^emulator-[0-9]+$') { throw 'Select the dedicated emulator.' }
    $tools = Join-Path $AndroidSdk 'build-tools\35.0.0'
    $receipt = Get-Content -LiteralPath (Join-Path $GameDirectory 'build.json') -Raw | ConvertFrom-Json
    $cert = & "$tools\apksigner.bat" verify --print-certs $apk
    if ($LASTEXITCODE -or !$receipt.developmentOnly -or $receipt.certificate -notmatch '^[a-f0-9]{64}$' -or
        @($cert -match 'certificate SHA-256 digest:').Count -ne 1 -or
        $cert -notcontains "Signer #1 certificate SHA-256 digest: $($receipt.certificate)") {
        throw 'Expected a probe signed with the same development key as the local game.'
    }
    $manifest = & "$tools\aapt2.exe" dump badging $apk
    if ($LASTEXITCODE -or !$manifest[0].StartsWith("package: name='$app' versionCode='1' ")) {
        throw 'Unexpected probe package identity.'
    }
    if ((Invoke-NcmaProbeAdb emu avd name | Select-Object -First 1) -cne 'M15' -or
        (Invoke-NcmaProbeAdb shell getprop sys.boot_completed) -ne '1') {
        throw 'Select a fully booted M15 emulator.'
    }
    $install = Invoke-NcmaProbeAdb install --no-incremental -r $apk
    if ($install -notcontains 'Success') { throw "Install failed. $install" }
}
