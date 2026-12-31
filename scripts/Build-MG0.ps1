[CmdletBinding()]
param(
    [switch]$Offline,
    [ValidatePattern('^[a-zA-Z0-9_-]+$')][string]$BuildName = ('local-' + (Get-Date -Format 'yyyyMMdd-HHmmss')),
    [ValidateSet('all','wechat','douyin','kuaishou')][string]$Platform = 'all'
)
$ErrorActionPreference = 'Stop'
# Keep SDK and package caches within the workspace. This script never launches an IDE.
$repo = Split-Path -Parent $PSScriptRoot
$mg = Join-Path $repo 'out\mg0'
$dest = Join-Path $mg $BuildName
if (Test-Path -LiteralPath $dest) { throw "Output already exists: $dest" }
$tools = Join-Path $mg 'tooling'
$source = Join-Path $repo 'tests\MG0\tools'
$framework = Join-Path $mg 'publish8\wwwroot\_framework'
$homeDir = Join-Path $mg 'dotnet-home'
$vars = @('DOTNET_CLI_HOME','NUGET_PACKAGES','DOTNET_CLI_TELEMETRY_OPTOUT','DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE','DOTNET_NOLOGO','DOTNET_ADD_GLOBAL_TOOLS_TO_PATH')
$original = @{}
foreach ($name in $vars) { $original[$name] = [Environment]::GetEnvironmentVariable($name) }
try {
    $env:DOTNET_CLI_HOME = $homeDir
    $env:NUGET_PACKAGES = Join-Path $mg 'packages'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
    foreach ($folder in @($tools,$homeDir,"$mg\feed")) {
        New-Item -Path $folder -ItemType Directory -Force | Out-Null
    }
    $npmOptions = @('--prefix',$tools,'--cache',"$mg\npm-cache",'--ignore-scripts','--no-audit','--no-fund')
    $restore = @()
    if ($Offline) {
        $npmOptions += '--offline'
        $restore = @('--source',"$mg\feed",'-p:NuGetAudit=false')
    }
    foreach ($file in @('package.json','package-lock.json')) {
        Copy-Item -LiteralPath "$source\$file" -Destination "$tools\$file"
    }
    npm.cmd ci @npmOptions
    if ($LASTEXITCODE) { throw 'MG.0 build tools restore failed' }
    $project = Join-Path $repo 'tests\MG0\Managed\Ncma.MiniGame.Probe.csproj'
    dotnet publish $project -c Release -m:4 --artifacts-path "$mg\build8" -o "$mg\publish8" -p:UseSharedCompilation=false @restore
    if ($LASTEXITCODE) { throw 'MG.0 WASM publish failed' }
    node "$repo\tests\MG0\Managed\reference.mjs" $framework | Tee-Object -FilePath "$mg\reference-$BuildName.log"
    if ($LASTEXITCODE) { throw 'MG.0 reference failed' }
    $target = $Platform.ToLowerInvariant()
    node "$repo\scripts\Build-MG0.mjs" $framework $dest $target
    if ($LASTEXITCODE) { throw 'MG.0 packaging failed' }
    node "$repo\tests\MG0\minigame.test.mjs" $dest $target | Tee-Object -FilePath "$dest\test.log"
    if ($LASTEXITCODE) { throw 'MG.0 host tests failed' }
    Copy-Item -LiteralPath "$mg\reference-$BuildName.log" -Destination "$dest\reference.log"
    Write-Output "MG.0 offline checks passed: $dest"
} finally {
    foreach ($name in $vars) { [Environment]::SetEnvironmentVariable($name,$original[$name]) }
}
