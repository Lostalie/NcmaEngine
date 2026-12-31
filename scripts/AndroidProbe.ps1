#Requires -Version 7.2
# Dot-sourced by the M15 diagnostic runners, which supply $adb and a validated $Serial.
function Invoke-NcmaProbeAdb {
    & $adb -s $Serial @args
    if ($LASTEXITCODE) { throw 'Probe adb command failed.' }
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
