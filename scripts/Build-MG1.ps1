#requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Stage,
    [Parameter(Mandatory)][ValidatePattern('\A[A-Fa-f0-9]{64}\z')][string]$ApprovedHash,
    [ValidatePattern('\A[a-zA-Z0-9_-]{1,56}\z')][string]$BuildName = ('local-' + (Get-Date -Format 'yyyyMMdd-HHmmss')),
    [switch]$Offline
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$root = Join-Path $repo 'out\mg1'
$cache = Join-Path $repo 'out\mg0'
$dest = Join-Path $root $BuildName
if (Test-Path -LiteralPath $dest) { throw "Output already exists: $dest" }
$work = Join-Path $root ('work-' + [guid]::NewGuid().ToString('N'))
$tools = Join-Path $work 'tooling'
$inputRoot = Join-Path $work 'inputs'
$stagePath = (Resolve-Path -LiteralPath $Stage).ProviderPath
# Only the approved bytes enter this build. No project-supplied SDK files, targets or tool scripts.
node "$PSScriptRoot\Verify-MG1.mjs" $stagePath $ApprovedHash $inputRoot
if ($LASTEXITCODE) { throw 'MG.1 input verification failed' }
$target = (Get-Content -LiteralPath "$inputRoot\review.json" -Raw -Encoding utf8 | ConvertFrom-Json).Review.Target.Platform
$vars = @('DOTNET_CLI_HOME','NUGET_PACKAGES','DOTNET_CLI_TELEMETRY_OPTOUT','DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE','DOTNET_NOLOGO','DOTNET_ADD_GLOBAL_TOOLS_TO_PATH')
$original = @{}
foreach ($name in $vars) { $original[$name] = [Environment]::GetEnvironmentVariable($name) }
try {
    $env:DOTNET_CLI_HOME = Join-Path $cache 'dotnet-home'
    $env:NUGET_PACKAGES = Join-Path $cache 'packages'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE = 'true'
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
    foreach ($folder in @($tools,$env:DOTNET_CLI_HOME,"$cache\feed")) {
        New-Item -Path $folder -ItemType Directory -Force | Out-Null
    }
    $npmOptions = @('--prefix',$tools,'--cache',"$cache\npm-cache",'--ignore-scripts','--no-audit','--no-fund')
    $restore = @()
    if ($Offline) {
        $npmOptions += '--offline'
        $restore = @('--source',"$cache\feed",'-p:NuGetAudit=false')
    }
    foreach ($file in @('package.json','package-lock.json')) {
        Copy-Item -LiteralPath "$repo\tests\MG0\tools\$file" -Destination "$tools\$file"
    }
    npm.cmd ci @npmOptions
    if ($LASTEXITCODE) { throw 'MG.1 build tools restore failed' }
    $project = Join-Path $repo 'platforms\MiniGame\Player\Ncma.MiniGame.Player.csproj'
    dotnet publish $project -c Release -m:4 --artifacts-path "$work\build8" -o "$work\publish8" "-p:MiniGameInputs=$inputRoot" -p:UseSharedCompilation=false @restore
    if ($LASTEXITCODE) { throw 'MG.1 WASM publish failed' }
    node "$PSScriptRoot\Build-MG0.mjs" "$work\publish8\wwwroot\_framework" "$work\package" $target $work $ApprovedHash
    if ($LASTEXITCODE) { throw 'MG.1 packaging failed' }
    [IO.Directory]::Move("$work\package",$dest)
    Write-Output "MG.1 local build: $dest"
} finally {
    foreach ($name in $vars) { [Environment]::SetEnvironmentVariable($name,$original[$name]) }
}
