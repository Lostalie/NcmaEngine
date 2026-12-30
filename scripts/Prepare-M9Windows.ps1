#requires -Version 7.3
# Prepare isolated, non-deploying M9 evidence. Does not invoke Build.bat or write an installation.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Native','Managed','Assets','List','Freeze','Verify')][string]$Stage,
    [Parameter(Mandatory)][ValidateSet('Debug','Release')][string]$Configuration,
    [Parameter(Mandatory)][ValidatePattern('^[a-z][a-z0-9-]{0,19}$')][string]$Run,
    [ValidatePattern('^v[1-9][0-9]{0,3}$')][string]$Revision = 'v1',
    [int][ValidateRange(1,16)]$Jobs = 6
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
if ((Get-Location).ProviderPath -cne $root -or !$IsWindows -or ![Environment]::Is64BitProcess) { throw 'Run in the Windows x64 repository root.' }
function Checked([string]$path) {
    $full = [IO.Path]::GetFullPath($path)
    if (!$full.StartsWith("$root\",[StringComparison]::OrdinalIgnoreCase)) { throw 'outside workspace' }
    for ($part = [IO.DirectoryInfo]::new($full); $part; $part = $part.Parent) {
        if ((Test-Path -LiteralPath $part.FullName) -and ((Get-Item -LiteralPath $part.FullName -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "link in $full"
        }
    }
    return $full
}
$base = Checked "$root\out\verification\m96\$Run\$Configuration"
$native = Checked "$base\native"
$assets = Checked "$base\runtime"
$feed = Checked "$root\out\verification\m9-pack"
$null = [IO.Directory]::CreateDirectory($base)

function Once([string]$name, [string]$data) {
    $path = Checked "$base\$name"
    $stream = [IO.File]::Open($path, 'CreateNew', 'Write', 'None')
    try { $stream.Write([Text.Encoding]::UTF8.GetBytes($data)); $stream.Flush($true) }
    finally { $stream.Dispose() }
}
function New-Directory([string]$path) {
    $path = Checked $path
    if (Test-Path -LiteralPath $path) { throw "Fresh directory required: $path" }
    $null = New-Item -ItemType Directory -Path $path
}
function Log([string]$name, [string]$tool, [string[]]$arguments) {
    if (!(Test-Path -LiteralPath $tool -PathType Leaf)) { throw "Required tool missing: $tool" }
    $log = Checked "$base\$name-$([guid]::NewGuid().ToString('N')).log"
    Write-Host "Running $name, log: $log"
    & $tool @arguments 2>&1 | Out-File -FilePath $log -Encoding utf8 -NoClobber -Width 8192
    $exit = $LASTEXITCODE
    Get-Content -LiteralPath $log -Tail 5
    if ($exit -ne 0) { throw "$name exit $exit" }
    if (Select-String -LiteralPath $log -Pattern '\bwarning\s+([a-z]+\d+|:)|\bwarning:|警告\s+[A-Z]+\d+|CMake Warning') {
        throw "$name warning; examine $log"
    }
}
$finder = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
$vs = & $finder -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if ($LASTEXITCODE -or !$vs -or @($vs).Count -ne 1) { throw 'VS 2022 C++ tools required' }
$tools = "$vs\Common7\IDE\CommonExtensions\Microsoft\CMake"
$cmake = "$tools\CMake\bin\cmake.exe"
$ctest = "$tools\CMake\bin\ctest.exe"
$ninja = "$tools\Ninja\ninja.exe"
$dotnet = (Get-Command dotnet.exe -CommandType Application | Select-Object -First 1).Source
if ($Stage -eq 'Native') {
    Import-Module "$vs\Common7\Tools\Microsoft.VisualStudio.DevShell.dll"
    Enter-VsDevShell -VsInstallPath $vs -SkipAutomaticLocation -DevCmdArguments '-arch=x64 -host_arch=x64'
    if ((Get-Location).ProviderPath -cne $root) { throw 'DevShell changed root' }
    $long = if ($Configuration -eq 'Release') { 'ON' } else { 'OFF' }
    Log 'configure' $cmake @('-S',$root,'-B',$native,'-G','Ninja',"-DCMAKE_BUILD_TYPE=$Configuration",
        "-DCMAKE_MAKE_PROGRAM=$ninja",'-DNCMA_BUILD_TESTS=ON','-DNCMA_BUILD_MANAGED=ON',
        '-DNCMA_VERIFY_MODULE_WORKER=ON','-DNCMA_BUILD_M87_SCOPED_TESTS=ON',
        "-DNCMA_M9_LONG_TESTS=$long","-DNCMA_M9_RUNTIME_ASSETS=$assets","-DNCMA_M9_OFFLINE_FEED=$feed")
    Log 'native' $cmake @('--build',$native,'--parallel',"$Jobs")
    return
}

if ($Stage -eq 'Managed') {
    $cache = [IO.Path]::Combine([Environment]::GetFolderPath('UserProfile'),'.nuget','packages')
    if (!(Test-Path -LiteralPath $cache -PathType Container)) { throw 'An offline package cache is required' }
    # The root solution only schedules the native Makefile wrapper which would deploy.
    # Generate a non-deploying aggregate of all managed projects, including every solution member.
    $workspace = "$base\managed-$([guid]::NewGuid().ToString('N').Substring(0,8))"
    New-Directory $workspace
    $projects = @(Get-ChildItem -LiteralPath (Checked "$root\managed") -Directory | ForEach-Object {
        if ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'linked project' }
        Get-ChildItem -LiteralPath $_.FullName -Filter '*.csproj' -File | ForEach-Object { Checked $_.FullName }
    } | Sort-Object)
    $solution = Get-Content -LiteralPath "$root\NcmaEngine.sln" -Raw
    $listed = @([regex]::Matches($solution, '"(managed\\[^"]+\.csproj)"') | ForEach-Object { Checked "$root\$($_.Groups[1].Value)" })
    if (!$listed.Count -or @($listed | Where-Object { $projects -notcontains $_ }).Count) { throw 'missing solution project' }
    Write-Host "Managed: $($listed.Count) solution members, $($projects.Count) total."
    # Use the SDK solution command with an empty header, no project templates or template feed.
    Once (Join-Path (Split-Path -Leaf $workspace) 'Managed.sln') (@(
        'Microsoft Visual Studio Solution File, Format Version 12.00',
        '# Visual Studio Version 17','Global','EndGlobal',''
    ) -join [Environment]::NewLine)
    $sln = @(Get-ChildItem -LiteralPath $workspace -File -Filter 'Managed.sln*')
    if ($sln.Count -ne 1) { throw 'temporary managed solution' }
    Log 'members' $dotnet (@('sln',$sln[0].FullName,'add','--in-root') + $projects)
    Log 'restore' $dotnet @('restore',$sln[0].FullName,'--source',$cache,"-p:Configuration=$Configuration","-m:$Jobs",'--verbosity','minimal')
    Log 'build' $dotnet @('build',$sln[0].FullName,'-c',$Configuration,'--no-restore','--nologo',
        "-m:$Jobs",'-p:UseSharedCompilation=false','-warnaserror')
    return
}

if ($Stage -eq 'Assets') {
    if (Test-Path -LiteralPath $assets) { throw 'Use another run, never overwrite cooked content.' }
    $cooker = Checked "$root\managed\Ncma.Shader.Cook\bin\$Configuration\net8.0\Ncma.Shader.Cook.dll"
    Log 'shaders' $dotnet @($cooker,"$native\m2\plugins",$assets,'player')
    function Copy-Input([string]$from,[string]$relative) {
        $source = Checked $from
        $target = Checked "$assets\$relative"
        if (!$target.StartsWith("$assets\",[StringComparison]::OrdinalIgnoreCase)) { throw 'runtime path' }
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        [IO.File]::Copy($source,$target,$false)
        if ((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $target).Hash) { throw "copy mismatch: $relative" }
    }
    foreach ($name in 'glfw3','NcmaPlatform','NcmaRenderer','NcmaText','NcmaAnimationKernel','NcmaPhysics') {
        Copy-Input "$native\m2\plugins\$name.dll" "plugins\$name.dll"
    }
    foreach ($name in 'Ncma.Asset.ImportWorker.dll','Ncma.Asset.ImportWorker.deps.json','Ncma.Asset.ImportWorker.runtimeconfig.json',
        'Ncma.Asset.Import.dll','Ncma.Assets.dll') {
        Copy-Input "$root\managed\Ncma.Asset.ImportWorker\bin\$Configuration\net8.0\$name" "tools\import-worker\$name"
    }
    Copy-Input "$native\NcmaImportKernel.dll" 'tools\import-worker\NcmaImportKernel.dll'
    $configCache = Get-Content -LiteralPath (Checked "$native\CMakeCache.txt") -Raw
    if ($configCache -match '(?m)^NCMA_BUILD_SOLVER_VARIANTS:BOOL=(ON|YES|TRUE|1)\s*$') {
        foreach ($solver in 'box2d','Jolt') {
            foreach ($name in 'NcmaPhysics.dll','solver.json') {
                Copy-Input "$native\m2\solvers\$solver\$name" "solvers\$solver\$name"
            }
        }
    }
    foreach ($name in 'eigen','glfw','box2d','JoltPhysics') {
        foreach ($file in Get-ChildItem -LiteralPath (Checked "$root\engine\sdk\$name") -File) {
            if ($file.Name -match '^(LICENSE|COPYING)') {
                Copy-Input $file.FullName "licenses\$name-$($file.Name).txt"
            }
        }
    }
    return
}

if ($Stage -eq 'List') {
    $listing = & $ctest --test-dir $native -C $Configuration -N
    if ($LASTEXITCODE) { throw 'CTest listing' }
    $raw = & $ctest --test-dir $native -C $Configuration --show-only=json-v1
    if ($LASTEXITCODE) { throw 'CTest JSON' }
    Once 'ctest-N.txt' ($listing -join [Environment]::NewLine)
    Once 'ctest.json' ($raw -join [Environment]::NewLine)
    $items = @($listing | ForEach-Object { if ($_ -match '^\s*Test\s+#(\d+): (.+)$') { $Matches[2] } })
    $total = @($listing | ForEach-Object { if ($_ -match 'Total Tests:\s+(\d+)$') { [int]$Matches[1] } })
    $json = @(($raw -join [Environment]::NewLine | ConvertFrom-Json -Depth 100).tests)
    if ($total.Count -ne 1 -or !$items.Count -or $items.Count -ne $total[0] -or $json.Count -ne $items.Count -or
        ($json.name -join '|') -cne ($items -join '|') -or @($items | Sort-Object -Unique).Count -ne $items.Count) { throw 'CTest inventory mismatch' }
    $m9 = @($items | Where-Object { $_ -match '^Ncma(ApplicationServiceTests|PhysicsTests|RenderingTests\.(ShippingContracts|M9HotPaths|Export.+)|EditorServiceTests\.(Plugin.+|GameExport|ColdCook|ExportTransaction)|WindowsGame\..+)$' })
    Once 'm9-tests.txt' ($m9 -join [Environment]::NewLine)
    Write-Host "CTest tree: $($items.Count), dedicated and shared M9 entries: $($m9.Count)"
    if (($m9 -contains 'NcmaWindowsGame.Soak') -ne ($Configuration -eq 'Release')) { throw 'soak registration' }
    return
}

function CaptureInputs {
    $list = @(git --no-optional-locks -c core.quotepath=false -c core.excludesFile=.gitignore ls-files --cached --others --exclude-standard)
    if ($LASTEXITCODE -or !$list.Count) { throw 'source inventory' }
    foreach ($line in $list | Sort-Object -CaseSensitive -Unique) {
        if ($line -match '\.(user|suo)$|^out/|^\.idea/|^\.vs/') { continue }
        if ($line -match '(^|/)\.env($|\.)|\.(pfx|pem|key|snk)$|(^|/)credentials\.json$') { throw 'review source inventory before continuing' }
        $f = [IO.Path]::GetFullPath((Join-Path $root $line))
        if (!$f.StartsWith("$root\",[StringComparison]::OrdinalIgnoreCase)) { throw 'outside source' }
        $info = [IO.FileInfo]::new($f)
        if (!$info.Exists -or $info.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "unavailable input $line" }
        "src $((Get-FileHash -LiteralPath $f).Hash) $line"
    }
    foreach ($file in $dotnet, $cmake, $ctest, $ninja) {
        "tool $((Get-FileHash -LiteralPath $file).Hash) $file"
    }
    $sdk = & $dotnet --version
    if ($LASTEXITCODE) { throw 'SDK version' }
    "sdk $sdk"
    $installed = Checked "$root\out\bin"
    foreach ($file in (Get-ChildItem -LiteralPath $installed -Recurse -File -Force | Sort-Object FullName)) {
        "installed $((Get-FileHash -LiteralPath $file.FullName).Hash) $([IO.Path]::GetRelativePath($installed,$file.FullName))"
    }
    "journal $((Get-FileHash -LiteralPath (Checked "$root\out\deployment\editor-journal.json")).Hash)"
    foreach ($file in (Get-ChildItem -LiteralPath $feed -File | Sort-Object Name)) {
        "feed $((Get-FileHash -LiteralPath $file.FullName).Hash) $($file.Name)"
    }

    foreach ($dir in (Get-ChildItem -LiteralPath "$root\managed" -Directory | Sort-Object Name)) {
        foreach ($p in (Get-ChildItem -LiteralPath $dir.FullName -Filter '*.csproj' -File | Sort-Object Name)) {
            $assembly = $p.BaseName
            if ((Get-Content -LiteralPath $p.FullName -Raw) -match '<AssemblyName>([^<]+)</AssemblyName>') { $assembly = $Matches[1] }
            $compiled = @(Get-ChildItem -LiteralPath (Checked "$($dir.FullName)\bin\$Configuration") -File -Recurse -Filter "$assembly.dll" |
                Where-Object { $_.Directory.Parent.Name -eq $Configuration })
            if ($compiled.Count -ne 1) { throw "expected one output for $($p.Name)" }
            "managed $((Get-FileHash -LiteralPath $compiled[0].FullName).Hash) $($p.Name)"
        }
    }
    foreach ($file in (Get-ChildItem -LiteralPath $native,"$native\m2\plugins","$native\m2\fixtures" -File |
            Where-Object Extension -in '.dll','.exe' | Sort-Object FullName)) {
        "native $((Get-FileHash -LiteralPath $file.FullName).Hash) $([IO.Path]::GetRelativePath($native,$file.FullName))"
    }
    foreach ($file in (Get-ChildItem -LiteralPath $assets -File -Recurse | Sort-Object FullName)) {
        "runtime $((Get-FileHash -LiteralPath $file.FullName).Hash) $([IO.Path]::GetRelativePath($assets,$file.FullName))"
    }
    foreach ($name in 'native\CMakeCache.txt','ctest-N.txt','ctest.json','m9-tests.txt') {
        "test $((Get-FileHash -LiteralPath "$base\$name").Hash) $name"
    }
}

$rows = @(CaptureInputs)
$document = $rows -join [Environment]::NewLine
$summary = "inputs-$Revision.txt"
if ($Stage -eq 'Freeze') { Once $summary $document }
elseif ($Stage -eq 'Verify') {
    $original = [IO.File]::ReadAllText((Checked "$base\$summary"))
    if ($original -cne $document) {
        $change = @(Compare-Object ($original -split '\r?\n') $rows -CaseSensitive)
        Once "change-$Revision-$([guid]::NewGuid().ToString('N')).json" (ConvertTo-Json -InputObject $change)
        throw "Frozen inputs changed: $($change.Count) rows"
    }
}
$rows | Group-Object { $_.Split(' ',2)[0] } | Select-Object Name, Count
Get-FileHash -LiteralPath (Checked "$base\$summary") | Select-Object Hash, Path
