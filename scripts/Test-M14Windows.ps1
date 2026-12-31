#requires -Version 7.3
# This exercises dedicated M14 output only. It never installs or launches a user's editor or project.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-z][a-z0-9-]{0,15}$')][string]$Run,
    [Parameter(Mandatory)][ValidatePattern('^[a-z][a-z0-9-]{0,9}$')][string]$Batch,
    [ValidatePattern('^[a-z][a-z0-9-]{0,11}$')][string]$Set = 'build',
    [ValidateSet('Debug','Release')][string]$Configuration = 'Release',
    [Parameter(Mandatory)]
    [ValidateSet('Probes','Development','Graphics','Windows','Faults','Export','Refusals','Replay','Compare',
        'Cycles','Measure','Endurance','StandaloneSoak','Review')][string]$Stage,
    [ValidateSet('Console','Guard')][string[]]$Samples = @('Console','Guard'),
    [ValidateSet('Direct3D11','Vulkan','OpenGL')][string[]]$Backends = @('Direct3D11','Vulkan','OpenGL'),
    [ValidateSet('FrameworkDependent','SelfContained')][string]$Runtime = 'SelfContained',
    [ValidateRange(1,3)][int]$Groups = 3,
    [ValidateSet('functional','measurement','full')][string]$Scope = $(if ($Configuration -eq 'Debug') { 'functional' } else { 'full' }),
    [ValidateRange(1,16)][int]$Jobs = 5,
    [string]$GraphicsSdk = $env:NCMA_GRAPHICS_SDK
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
if (!$IsWindows -or ![Environment]::Is64BitProcess -or (Get-Location).ProviderPath -cne $root) {
    throw 'Use x64 PowerShell 7 in the Windows source root.'
}
function Assert-GraphicsFolder([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (!$full.StartsWith("$root\",[StringComparison]::OrdinalIgnoreCase)) { throw 'Outside the source tree.' }
    for ($p = [IO.DirectoryInfo]::new($full); $p; $p = $p.Parent) {
        if ([IO.Path]::Exists($p.FullName) -and ([IO.File]::GetAttributes($p.FullName) -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Unexpected link at $p"
        }
    }
    $full
}
function New-GraphicsDirectory([string]$Path) {
    $full = Assert-GraphicsFolder $Path
    if (Test-Path -LiteralPath $full) { throw "Keep existing evidence. Choose a new batch for $full" }
    [IO.Directory]::CreateDirectory($full).FullName
}
$base = Assert-GraphicsFolder "$root\out\m14\$Run\$Configuration\$Set"
$native = Assert-GraphicsFolder "$root\out\verification\m96\$Run\$Configuration\native"
$work = Assert-GraphicsFolder "$root\out\t14\$Batch"
$player = "$base\player"
$sdk = "$base\sdk"
$probe = "$native\m2\probes"
$feed = "$root\out\verification\m9-pack"
$dotnet = (Get-Command dotnet.exe -CommandType Application | Select-Object -First 1).Source
$keys = [ordered]@{ Direct3D11='dx11'; Vulkan='vulkan'; OpenGL='opengl' }
$apis = @($keys.Keys | Where-Object { $Backends -contains $_ })
$scenes = @('Console','Guard' | Where-Object { $Samples -contains $_ })
if (!$apis.Count -or !$scenes.Count) { throw 'Empty test selection.' }
$manifest = Get-Content -LiteralPath "$base\development.json" -Raw | ConvertFrom-Json
if ($manifest.schema -ne 1 -or $manifest.configuration -cne $Configuration -or $manifest.set -cne $Set -or
    $manifest.run -cne $Run -or $manifest.files.Count -eq 0) { throw 'Development set mismatch.' }
foreach ($api in $apis) { if ($manifest.backends -cnotcontains $api) { throw "Backend not built: $api" } }
foreach ($entry in $manifest.files) {
    $file = Assert-GraphicsFolder (Join-Path $base $entry.path)
    if (!$file.StartsWith("$base\",[StringComparison]::OrdinalIgnoreCase)) { throw 'Path leaves development set.' }
    $inputStream = [IO.File]::OpenRead($file)
    try {
        if ($inputStream.Length -ne $entry.bytes -or
            [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($inputStream)) -cne $entry.sha256) {
            throw "Development input changed: $file"
        }
    } finally { $inputStream.Dispose() }
}
# Capture the two managed test executables and their resolved runtime assemblies.
# The same batch must never start another build halfway through an ABBA group.
$created = !(Test-Path -LiteralPath $work)
if ($created) {
    if ($Stage -eq 'Review') { throw 'No existing batch to inspect.' }
    $null = New-GraphicsDirectory $work
}
$testFiles = @(foreach ($project in 'Ncma.Rendering.Tests','Ncma.Editor.Services.Tests') {
    $bin = "$root\managed\$project\bin\$Configuration\net8.0"
    $dest = Assert-GraphicsFolder "$work\hosts\$project\$Configuration\net8.0"
    if ($created) { $null = New-GraphicsDirectory $dest }
    if ($Stage -ne 'Review') {
        $deps = Get-Content -Raw -LiteralPath "$bin\$project.deps.json" | ConvertFrom-Json -AsHashtable
        $assemblies = foreach ($package in $deps.targets[$deps.runtimeTarget.name].Values) {
            if ($package.Contains('runtime')) {
                foreach ($file in $package.runtime.Keys) {
                    $leaf = [IO.Path]::GetFileName($file)
                    if ([IO.Path]::GetExtension($leaf) -cne '.dll') { throw "Unexpected managed asset $leaf" }
                    $leaf
                }
            }
        }
        $files = @("$project.deps.json","$project.runtimeconfig.json","NcmaEngine.ico") + @($assemblies | Sort-Object -Unique)
        foreach ($file in $files) {
            $from = Assert-GraphicsFolder "$bin\$file"
            $to = Assert-GraphicsFolder "$dest\$file"
            if ($created) { [IO.File]::Copy($from,$to,$false) }
            if ((Get-FileHash -LiteralPath $from).Hash -cne (Get-FileHash -LiteralPath $to).Hash) {
                throw "Test component changed: $file. Start a fresh batch."
            }
        }
        if (@(Get-ChildItem -LiteralPath $dest -Force).Count -ne $files.Count) { throw 'Unexpected test host files.' }
    }
    foreach ($item in Get-ChildItem -LiteralPath $dest -Force -File | Sort-Object Name) {
        $path = Assert-GraphicsFolder $item.FullName
        [ordered]@{path=[IO.Path]::GetRelativePath($work,$path).Replace('\','/'); sha256=(Get-FileHash -LiteralPath $path).Hash}
    }
})
$graphics = "$work\hosts\Ncma.Rendering.Tests\$Configuration\net8.0\Ncma.Rendering.Tests.dll"
$games = "$work\hosts\Ncma.Editor.Services.Tests\$Configuration\net8.0\Ncma.Editor.Services.Tests.dll"
$identity = [ordered]@{
    testFiles=$testFiles
    schema=1; configuration=$Configuration; runtime=$Runtime; run=$Run; set=$Set
    deployment=(Get-FileHash -LiteralPath "$base\development.json").Hash
    graphicsTests=(Get-FileHash -LiteralPath $graphics).Hash
    gameTests=(Get-FileHash -LiteralPath $games).Hash
    policy=(Get-FileHash -LiteralPath "$PSScriptRoot\..\tests\M14\graphics-policy.json").Hash
} | ConvertTo-Json -Compress -Depth 5
if ($created) {
    [IO.File]::WriteAllText("$work\batch.json",$identity)
} elseif ([IO.File]::ReadAllText("$work\batch.json") -cne $identity) { throw 'Build or policy changed. Start another batch.' }
$log = New-GraphicsDirectory "$work\logs\$Stage-$([guid]::NewGuid().ToString('N').Substring(0,8))"
$names = [Collections.Generic.List[string]]::new()
function Invoke-GraphicsTest([string]$Name,[string]$Tool,[string[]]$Arguments) {
    if ($names.Contains($Name)) { throw "Duplicate $Name" }
    $names.Add($Name)
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Write-Host "[$Stage] $Name"
    & $Tool @Arguments 2>&1 | ForEach-Object { $_.ToString() } | Out-File -LiteralPath "$log\$Name.log" -NoClobber -Width 65535 -Encoding utf8
    $code = $LASTEXITCODE
    $row = [ordered]@{ name=$Name; tool=$Tool; arguments=$Arguments; code=$code; seconds=$clock.Elapsed.TotalSeconds }
    [IO.File]::AppendAllText("$log\commands.jsonl",($row | ConvertTo-Json -Compress) + [Environment]::NewLine)
    if ($code -ne 0) {
        Get-Content -LiteralPath "$log\$Name.log" -Tail 8
        throw "Failed $Name ($code). Evidence retained at $log"
    }
}
function Test-GraphicsProject([string]$Sample) {
    # Open a disposable copy. The editor may create a project lock under out/.
    # The original exported inputs and the user's projects stay untouched.
    $roots = @(Get-ChildItem -LiteralPath "$work\$Sample" -Directory | Where-Object { $_.Name -cmatch '^[0-9a-f]{32}$' })
    if ($roots.Count -ne 1) { throw "Expected one generated $Sample source." }
    $source = Assert-GraphicsFolder "$($roots[0].FullName)\Source"
    $copy = New-GraphicsDirectory "$log\project-$Sample"
    foreach ($file in Get-ChildItem -LiteralPath $source -Recurse -File) {
        $inputPath = Assert-GraphicsFolder $file.FullName
        $relative = [IO.Path]::GetRelativePath($source,$inputPath)
        $target = Assert-GraphicsFolder (Join-Path $copy $relative)
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        [IO.File]::Copy($inputPath,$target,$false)
        if ((Get-FileHash -LiteralPath $target).Hash -cne (Get-FileHash -LiteralPath $inputPath).Hash) {
            throw "Project copy mismatch in $Sample $relative"
        }
    }
    Invoke-GraphicsTest "editor-$Sample" "$base\editor\NcmaEngine.exe" @('--project',"$copy\Relay.ncmaproject",
        '--smoke-test','--frames','12','--max-fps','60','--startup-costs')
    if (!(Select-String -LiteralPath "$log\editor-$Sample.log" -SimpleMatch 'candidate_dx11_scene frames=12; resources released' -Quiet)) {
        throw "No rendered project on $Sample."
    }
}
function Invoke-RecordedGame([string]$Sample,[string]$Api,[string]$Action) {
    $key = $keys[$Api]
    $folder = Assert-GraphicsFolder "$work\$Sample\$key"
    Invoke-GraphicsTest "$Sample-$key-$Action" $dotnet @($games,'--m14-replay',$folder,$Action)
}
$oldTemp,$oldTmp,$oldLayer = $env:TEMP,$env:TMP,$env:VK_LAYER_PATH
try {
    $env:TEMP = $env:TMP = New-GraphicsDirectory "$log\temp"
    if ($GraphicsSdk) { $env:VK_LAYER_PATH = Join-Path $GraphicsSdk 'Bin' }
    switch ($Stage) {
        Probes {
            $finder = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
            $vs = & $finder -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
            if ($LASTEXITCODE -or !$vs) { throw 'Visual Studio C++ tools required.' }
            Import-Module "$vs\Common7\Tools\Microsoft.VisualStudio.DevShell.dll"
            Enter-VsDevShell -VsInstallPath $vs -SkipAutomaticLocation -DevCmdArguments '-arch=x64 -host_arch=x64'
            $cmake = "$vs\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"
            $targets = @($apis | ForEach-Object { "NcmaProbe$_" })
            Invoke-GraphicsTest 'probe-build' $cmake (@('--build',$native,'--parallel',"$Jobs",'--target')+$targets)
        }
        Development {
            foreach ($api in $apis) {
                $key = if ($api -eq 'Direct3D11') { 'd3d11' } else { $keys[$api] }
                $report = "$log\$key.json"
                Invoke-GraphicsTest "player-$key" "$player\NcmaPlayer.exe" @('--project',"$player\sample\sample.ncmaproject",
                    '--renderer',$key,'--ticks','16','--max-runtime-seconds','25','--max-fps','60','--report',$report)
                $r = Get-Content -LiteralPath $report -Raw | ConvertFrom-Json
                if ($r.graphics.requested -cne $api -or $r.graphics.actual -cne $api -or $r.graphics.compiled -cne $api -or
                    $r.tick -lt 16 -or $r.renderedFrames -lt 1 -or $r.validationErrors -ne 0 -or $r.validationWarnings -ne 0 -or
                    $r.shutdownErrors.Count -ne 0) { throw "Invalid startup on $api" }
            }
            Invoke-GraphicsTest 'editor' "$base\editor\NcmaEngine.exe" @('--smoke-test','--frames','8')
        }
        Graphics {
            foreach ($api in $apis) {
                foreach ($mode in 'validation','scene') {
                    $dst = New-GraphicsDirectory "$work\$mode-$api"
                    Invoke-GraphicsTest "$mode-$api" $dotnet @($graphics,'--m14-graphics',$api,$player,$dst,$mode)
                }
            }
        }
        Windows {
            foreach ($api in $apis) {
                foreach ($kind in 'windows','borderless') {
                    $dst = New-GraphicsDirectory "$work\$kind-$api"
                    $mode = if ($api -eq 'Vulkan') { "$kind-normal" } else { $kind }
                    Invoke-GraphicsTest "$kind-$api" $dotnet @($graphics,'--m14-graphics',$api,$player,$dst,$mode)
                }
            }
        }
        Faults {
            foreach ($api in $apis) {
                $dst = Assert-GraphicsFolder "$work\faults-$api"
                Invoke-GraphicsTest "faults-$api" $dotnet @($graphics,'--m14-faults',$api,$player,$probe,$dst)
            }
        }
        Export {
            if ($apis.Count -ne 3) { throw 'The joint export stage always tests all three recipes.' }
            foreach ($sample in $scenes) {
                Invoke-GraphicsTest "export-$sample" $dotnet @($games,'--m14-export',"$work\$sample",$sdk,$feed,$sample,$Runtime)
                Test-GraphicsProject $sample
            }
        }
        Refusals {
            foreach ($sample in $scenes) {
                Invoke-GraphicsTest "refuse-$sample" $dotnet @($games,'--m14-refuse',"$work\$sample",$sdk,$probe,'refusals')
            }
        }
        Replay {
            foreach ($sample in $scenes) {
                foreach ($api in $apis) {
                    foreach ($action in 'capture','repeat','rebuild','transition') { Invoke-RecordedGame $sample $api $action }
                }
            }
        }
        Cycles {
            foreach ($sample in $scenes) {
                foreach ($api in $apis) {
                    foreach ($action in 'cycles','cycleprofile') { Invoke-RecordedGame $sample $api $action }
                }
            }
        }
        Compare {
            foreach ($api in $apis | Where-Object { $_ -ne 'Direct3D11' }) {
                foreach ($mode in 'validation','scene') {
                    $key = if ($mode -eq 'validation') { 'ui' } else { 'scene' }
                    Invoke-GraphicsTest "compare-$key-$api" 'python' @('-B','-X','utf8',"$PSScriptRoot\Inspect-M14Graphics.py",
                        $key,$api,"$work\$mode-Direct3D11","$work\$mode-$api","$work\diff\$key-$api")
                }
                foreach ($sample in $scenes) {
                    $key = $sample.ToLowerInvariant()
                    Invoke-GraphicsTest "compare-$key-$api" 'python' @('-B','-X','utf8',"$PSScriptRoot\Inspect-M14Graphics.py",
                        $key,$api,"$work\$sample\dx11\route-0","$work\$sample\$($keys[$api])\route-0","$work\diff\$key-$api")
                }
            }
        }
        Measure {
            if ($Configuration -ne 'Release' -or $apis.Count -ne 3) { throw 'Use Release and all three backends for measurements.' }
            # Rows switch profiling off/on/on/off. Each row compares DX11/B/B/DX11.
            # A separate process is required for each of the two segments. New trials only.
            foreach ($sample in $scenes) {
                $trial = 0
                foreach ($alternative in 'Vulkan','OpenGL') {
                    for ($group=1; $group -le $Groups; $group++) {
                        foreach ($mode in 'plain','profile','profile','plain') {
                            foreach ($api in 'Direct3D11',$alternative,$alternative,'Direct3D11') {
                                $trial++
                                foreach ($phase in 0,1) { Invoke-RecordedGame $sample $api "$mode-$trial-$phase" }
                            }
                        }
                    }
                }
                # Verification layers add a separate workload. Never mix it with the baseline.
                foreach ($api in $apis) {
                    foreach ($mode in 'validation','debugprofile') {
                        foreach ($phase in 0,1) { Invoke-RecordedGame $sample $api "$mode-0-$phase" }
                    }
                }
            }
        }
        Endurance {
            if ($Configuration -ne 'Release') { throw 'Use Release for endurance.' }
            foreach ($sample in $scenes) {
                foreach ($api in $apis) { Invoke-RecordedGame $sample $api 'endurance' }
            }
        }
        StandaloneSoak {
            # This optional, attended test uses the foreground and sends events only
            # to an identified test window. Run separately from the instrumented host.
            if ($Configuration -ne 'Release' -or $apis.Count -ne 1 -or $scenes.Count -ne 1) {
                throw 'Select one attended Release sample and backend.'
            }
            $folder = Assert-GraphicsFolder "$work\$($scenes[0])\$($keys[$apis[0]])"
            Invoke-GraphicsTest 'standalone' $dotnet @($games,'--m14-soak',$folder,'standalone')
        }
        Review {
            Invoke-GraphicsTest 'review' 'python' @('-B','-X','utf8',"$PSScriptRoot\Inspect-M14Evidence.py",
                $work,$base,"$log\report",'--groups',"$Groups",'--scope',$Scope)
        }
    }
    if (!$names.Count) { throw 'Empty phase.' }
    Write-Host "PASS $Stage ($($names.Count))  $log"
}
finally {
    $env:TEMP,$env:TMP,$env:VK_LAYER_PATH = $oldTemp,$oldTmp,$oldLayer
}
