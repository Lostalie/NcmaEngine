#requires -Version 7.3
# Windows-only fixture runs. No project, installation, publishing or remote actions.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Prepare','List','RegressionInputs','Regression','Matrix')][string]$Stage,
    [Parameter(Mandatory)][ValidateSet('Debug','Release')][string]$Configuration,
    [Parameter(Mandatory)][ValidatePattern('^[a-z][a-z0-9-]{0,19}$')][string]$Run,
    [ValidateRange(1,16)][int]$Jobs = 4
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
if (!$IsWindows -or ![Environment]::Is64BitProcess -or (Get-Location).ProviderPath -cne $root) {
    throw 'Use an x64 PowerShell in the Windows source root.'
}
function Assert-M13LocalPath([string]$Path) {
    $file = [IO.Path]::GetFullPath($Path)
    if (!$file.StartsWith("$root\", [StringComparison]::OrdinalIgnoreCase)) { throw 'Expected a local workspace path.' }
    for ($p = [IO.DirectoryInfo]::new($file); $p; $p = $p.Parent) {
        if ((Test-Path -LiteralPath $p.FullName) -and ((Get-Item -LiteralPath $p.FullName -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Unexpected link in $file"
        }
    }
    return $file
}
$base = Assert-M13LocalPath "$root\out\verification\m96\$Run\$Configuration"
$native = Assert-M13LocalPath "$base\native"
if ($Stage -eq 'Prepare') {
    if (Test-Path -LiteralPath $base) { throw 'Use a new -Run to preserve the previous build.' }
    foreach ($part in 'Native','Managed','Assets','List') {
        & "$PSScriptRoot\Prepare-M9Windows.ps1" -Stage $part -Run $Run -Configuration $Configuration -Jobs $Jobs
    }
    return
}
$cache = Get-Content -Raw -LiteralPath (Assert-M13LocalPath "$native\CMakeCache.txt")
if ($cache -notmatch '(?m)^CMAKE_CTEST_COMMAND:INTERNAL=([^\r\n]+)') { throw 'Missing CTest in CMake cache.' }
$ctest = $Matches[1]
$finder = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs = & $finder -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if ($LASTEXITCODE -or !$vs -or [IO.Path]::GetFullPath($ctest) -ine "$vs\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\ctest.exe") {
    throw 'Use the CTest from the VS instance that prepared this run.'
}
if ($cache -notmatch '(?m)^CMAKE_HOME_DIRECTORY:INTERNAL=([^\r\n]+)' -or [IO.Path]::GetFullPath($Matches[1]) -ine $root -or
    $cache -notmatch "(?m)^CMAKE_BUILD_TYPE:STRING=$Configuration\s*$") { throw 'Mismatched build directory or configuration.' }
# Legacy renderer / player tests expect the M2.7 sample, shader layout and apphost
# candidates. This explicit stage is for a disposable, single-configuration source
# tree. Never install an application or replace files in an existing deployment.
$index = Assert-M13LocalPath "$root\out\verification\m2-7\$Configuration\packages.json"
$sample = 'Ncma.Gameplay.Sample'
if ($Stage -eq 'RegressionInputs') {
    $build = Assert-M13LocalPath "$root\out\build\windows-ninja-$($Configuration.ToLowerInvariant())"
    $bin = Assert-M13LocalPath "$root\out\bin"
    $cacheRoot = Join-Path ([Environment]::GetFolderPath('UserProfile')) '.nuget\packages'
    if (!(Test-Path -LiteralPath $cacheRoot -PathType Container)) { throw 'Expected an offline .NET package cache.' }
    if ((Test-Path -LiteralPath $index) -or (Test-Path -LiteralPath "$build\CMakeCache.txt") -or
        ((Test-Path -LiteralPath $bin) -and @(Get-ChildItem -Force -LiteralPath $bin | Where-Object Name -ne 'assets').Count)) {
        throw 'Existing package, build or installation. Use a fresh source copy for RegressionInputs.'
    }
    function Copy-M13Prerequisite([string]$From, [string]$To) {
        $file = Assert-M13LocalPath $From
        $dest = Assert-M13LocalPath $To
        $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
        if (!(Test-Path -LiteralPath $dest)) {
            $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($dest))
            [IO.File]::Copy($file, $dest, $false)
        }
        if ((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -cne $hash) {
            throw "Another configuration owns $dest. Use a fresh source copy."
        }
    }
    foreach ($name in 'NcmaNative','NcmaAnimationKernel','NcmaImportKernel') {
        Copy-M13Prerequisite "$native\$name.dll" "$build\$name.dll"
    }
    foreach ($name in 'glfw3','NcmaPlatform','NcmaRenderer','NcmaGui','NcmaPhysics','NcmaText') {
        Copy-M13Prerequisite "$native\m2\plugins\$name.dll" "$build\m2\plugins\$name.dll"
    }
    foreach ($suffix in 'dll','deps.json') {
        Copy-M13Prerequisite "$root\managed\$sample\bin\$Configuration\net8.0\$sample.$suffix" "$root\out\managed\$sample.$suffix"
    }
    $previousSources = $env:RestoreSources
    $previousAudit = $env:NuGetAudit
    try {
        $env:RestoreSources = $cacheRoot
        $env:NuGetAudit = 'false'
        & "$PSScriptRoot\Package-M2_7.ps1" -Configuration $Configuration -NativePluginRoot "$build\m2\plugins"
    } finally {
        $env:RestoreSources = $previousSources
        $env:NuGetAudit = $previousAudit
    }
    if (!(Test-Path -LiteralPath $index -PathType Leaf)) { throw 'M2.7 did not produce the package index.' }
    return
}
if ($Stage -eq 'Regression') {
    foreach ($path in $index,"$root\out\managed\$sample.dll","$root\out\managed\$sample.deps.json") {
        if (!(Test-Path -LiteralPath (Assert-M13LocalPath $path) -PathType Leaf)) {
            throw "Missing legacy test prerequisite $path. Run RegressionInputs in a fresh source copy."
        }
    }
}
$testArgs = @('--test-dir',$native,'-C',$Configuration,'--no-tests=error')
$regression = '^Ncma(' +
    'PhysicsNativeTests|RendererNativeTests|PhysicsTests|ApplicationServiceTests|EditorCoreTests|PlayerTests(\.NonApphost|\.ApphostPartitionContracts)?|' +
    'GameplayTests\.(Core|SimulationCosts|Schedule|Recovery|Movement|Ui)|' +
    'RenderingTests\.(ShippingContracts|M9HotPaths|PlayerRunnerLifetime|GpuTiming|GpuWorkTiming|GpuDiagnostics|' +
    'ResourceUpdateSafety|ResourceLedger|PresentationCosts|UiCostJoint|SceneCostJointHigh|ReportSerialization|' +
    'PlayerGraphicsRecovery|SceneCandidateSafety|SceneExchangeSafety|SceneConstructionSafety|ExportContracts|ExportFlat2D|ExportSceneHud)|' +
    'EditorServiceTests\.(PluginManager|PluginSelection|PluginOffline|GameExport|ColdCook|ExportTransaction|M10Workspace|M11Workspace|M12|M13)|' +
    'WindowsGame\.(FrameworkDependent|SelfContained)\.Refusals)$'
$matrix = '^Ncma(EditorServiceTests\.M13|WindowsGame\.M13\.(FrameworkDependent|SelfContained)\.(Console|Guard|Flat|FlatBox|Action|ActionBoth))$'
$pattern = if ($Stage -eq 'Regression') { $regression } else { $matrix }
$listing = & $ctest @testArgs --show-only=json-v1 -R $pattern
if ($LASTEXITCODE) { throw 'CTest listing failed.' }
$names = @(($listing -join [Environment]::NewLine | ConvertFrom-Json -Depth 100).tests.name)
if ($Stage -eq 'Regression' -and ($names.Count -ne 45 -or @($names | Sort-Object -Unique).Count -ne 45)) {
    throw 'Missing renderer, runtime, player or export regression. Inspect the CTest listing.'
}
if ($Stage -ne 'Regression' -and ($names.Count -ne 13 -or @($names | Sort-Object -Unique).Count -ne 13)) {
    throw 'Expected editor tests and twelve Windows fixtures. Confirm the solver variants and runtime paths.'
}
if ($Stage -eq 'List') { $names; return }
$dir = Assert-M13LocalPath "$base\m13-$Stage-$([guid]::NewGuid().ToString('N').Substring(0,12))"
$null = New-Item -ItemType Directory -Path $dir
$names | Set-Content -Encoding utf8 -LiteralPath "$dir\cases.txt"
Write-Host "M13 $Configuration $Stage, $($names.Count) entries, logs under $dir"
# The verbose log retains the fixture roots even for successful tests. Never infer
# ownership from the most recently modified m9w directory in another session.
$previousDeployment = $env:NCMA_TEST_RENDER_DEPLOYMENT
try {
    if ($Stage -eq 'Regression') {
        $editor = Assert-M13LocalPath ((Get-Content -Raw -LiteralPath $index | ConvertFrom-Json).editor)
        $allowed = Assert-M13LocalPath "$root\out\package\m2-7\$Configuration"
        if ([IO.Path]::GetRelativePath($allowed, $editor) -cnotmatch '^[a-f0-9]{32}\\editor$' -or
            !(Test-Path -LiteralPath (Assert-M13LocalPath "$editor\deployment-manifest.json") -PathType Leaf)) {
            throw 'The regression requires a local editor candidate with its deployment manifest.'
        }
        $env:NCMA_TEST_RENDER_DEPLOYMENT = $editor
    }
    & $ctest @testArgs -j 1 -V --output-log "$dir\ctest.log" --output-junit "$dir\ctest.xml" -R $pattern 2>&1 |
        ForEach-Object { if ($_ -match 'Start +[0-9]+:|Windows game evidence:| Test .* +\.+|tests passed|FAIL |Total Test time') { Write-Host $_ } }
    $exitCode = $LASTEXITCODE
} finally {
    $env:NCMA_TEST_RENDER_DEPLOYMENT = $previousDeployment
}
if ($exitCode) { throw "CTest failed ($exitCode). Inspect $dir\ctest.log before rerunning." }
if ($Stage -eq 'Regression') { return }
$locations = @(Get-Content -LiteralPath "$dir\ctest.log" | ForEach-Object {
    if ($_ -match 'Windows game evidence: (.+[\\/]m9w[\\/][0-9a-f]{16})\s*$') {
        $job = Assert-M13LocalPath $Matches[1]
        if ([IO.Path]::GetDirectoryName($job) -ine "$root\out\verification\m9w") { throw 'Foreign evidence root.' }
        $job
    }
})
if ($locations.Count -ne 12 -or @($locations | Sort-Object -Unique).Count -ne 12) { throw 'Missing or repeated M13 product test.' }
$locations | Set-Content -Encoding utf8 -LiteralPath "$dir\fixtures.txt"
& python -B -X utf8 "$PSScriptRoot\Inspect-M13Evidence.py" --complete --out "$dir\review" @locations
if ($LASTEXITCODE) { throw "Evidence check failed. See $dir\fixtures.txt." }
Write-Host "M13 review saved to $dir\review"
