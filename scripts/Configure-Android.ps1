#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OfflineSource,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [string]$JavaSdk = $env:JAVA_HOME,
    [string]$PackageCache = $env:NUGET_PACKAGES,
    [string]$WorkloadRoot
)
# Only trusted build-machine paths belong here. Never read executables from a game project.
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
function Get-AndroidFolder([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path) -or ![IO.Directory]::Exists($Path)) { throw "Missing directory $Path" }
    (Get-Item -LiteralPath $Path).FullName
}
$config = [ordered]@{
    PowerShell = "$PSHOME\pwsh.exe"
    AndroidSdk = Get-AndroidFolder $AndroidSdk
    JavaSdk = Get-AndroidFolder $JavaSdk
    OfflineSource = Get-AndroidFolder $OfflineSource
    PackageCache = if ($PackageCache) { Get-AndroidFolder $PackageCache }
    WorkloadRoot = if ($WorkloadRoot) { Get-AndroidFolder $WorkloadRoot }
}
foreach ($file in @($config.PowerShell, "$AndroidSdk\build-tools\35.0.0\aapt2.exe",
        "$AndroidSdk\build-tools\35.0.0\apksigner.bat", "$AndroidSdk\platforms\android-34\android.jar", "$JavaSdk\bin\java.exe")) {
    if (![IO.File]::Exists($file)) { throw "Missing required tool $file" }
}
$folder = [IO.Directory]::CreateDirectory("$repo\out\android")
$path = Join-Path $folder.FullName 'toolchain.json'
$json = $config | ConvertTo-Json
if ([IO.File]::Exists($path) -and [IO.File]::ReadAllText($path) -ne $json) {
    throw "Existing local settings differ. Review $path before updating it."
}
if (![IO.File]::Exists($path)) {
    $stream = [IO.File]::Open($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
    try { $stream.Write([Text.Encoding]::UTF8.GetBytes($json)) }
    finally { $stream.Dispose() }
}
Write-Output $path
