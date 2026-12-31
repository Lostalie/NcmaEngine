#requires -Version 7.3
# Non-deploying Windows x64 build. The development launcher owns optional siblings.
# Each export reads exactly one SDK and publishes a single graphics implementation.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-z][a-z0-9-]{0,15}$')][string]$Run,
    [ValidateSet('Debug','Release')][string]$Configuration = 'Release',
    [ValidateSet('All','Prepare','Cook','Package')][string]$Stage = 'All',
    [ValidateSet('Vulkan','OpenGL')][string[]]$Backends = @('Vulkan','OpenGL'),
    [ValidatePattern('^[a-z][a-z0-9-]{0,11}$')][string]$Set = 'build',
    [ValidatePattern('^[a-z][a-z0-9-]{0,11}$')][string]$ShaderSet,
    [string]$GraphicsSdk = $env:NCMA_GRAPHICS_SDK,
    [int][ValidateRange(1,16)]$Jobs = 6
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Get-Item -LiteralPath (Join-Path $PSScriptRoot '..')).FullName
if (!$IsWindows -or ![Environment]::Is64BitProcess -or (Get-Location).ProviderPath -cne $root) {
    throw 'Use x64 PowerShell in the Windows source root.'
}
function Test-GraphicsPath([string]$Path) {
    $full = [IO.Path]::GetFullPath($Path)
    if (!$full.StartsWith("$root\", [StringComparison]::OrdinalIgnoreCase)) { throw 'Outside the source tree.' }
    for ($p = [IO.DirectoryInfo]::new($full); $p; $p = $p.Parent) {
        if ((Test-Path -LiteralPath $p.FullName) -and ((Get-Item -LiteralPath $p.FullName -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Unexpected link at $p"
        }
    }
    $full
}
function Copy-GraphicsFile([string]$From, [string]$To) {
    $inputFile = Test-GraphicsPath $From
    $outputFile = Test-GraphicsPath $To
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($outputFile))
    [IO.File]::Copy($inputFile, $outputFile, $false)
    if ((Get-FileHash -LiteralPath $inputFile).Hash -ne (Get-FileHash -LiteralPath $outputFile).Hash) {
        throw "Copy failed for $To"
    }
}
$targets = @('Vulkan','OpenGL' | Where-Object { $Backends -contains $_ })
$base = Test-GraphicsPath "$root\out\verification\m96\$Run\$Configuration"
$native = Test-GraphicsPath "$base\native"
$runtime = Test-GraphicsPath "$base\runtime"
$output = Test-GraphicsPath "$root\out\m14\$Run\$Configuration"
$cooked = if ($ShaderSet) { Test-GraphicsPath "$output\shaders-$ShaderSet" } else { $output }
$programs = Test-GraphicsPath "$cooked\programs"
$setRoot = Test-GraphicsPath "$output\$Set"
$managed = "$root\managed"
$player = "$managed\Ncma.Player.App"
$lib = "$player\bin\$Configuration\net8.0"
$codegen = "$managed\Ncma.CodeGen\bin\$Configuration\netstandard2.0"
$dotnet = (Get-Command dotnet.exe -CommandType Application | Select-Object -First 1).Source
if ($Stage -in 'All','Prepare') {
    if ((Test-Path -LiteralPath $base) -or (Test-Path -LiteralPath $output)) { throw 'Choose a fresh run.' }
    foreach ($part in 'Native','Managed','Assets') {
        & "$PSScriptRoot\Prepare-M9Windows.ps1" -Stage $part -Run $Run -Configuration $Configuration -Jobs $Jobs
    }
    if ($Stage -eq 'Prepare') { return }
}
$build = Get-Content -Raw -LiteralPath (Test-GraphicsPath "$native\CMakeCache.txt")
if ($build -notmatch '(?m)^CMAKE_HOME_DIRECTORY:INTERNAL=([^\r\n]+)' -or [IO.Path]::GetFullPath($Matches[1]) -ine $root -or
    $build -notmatch "(?m)^CMAKE_BUILD_TYPE:STRING=$Configuration\s*$") { throw 'Mismatched CMake inputs.' }
$cooker = "$managed\Ncma.Shader.Cook\bin\$Configuration\net8.0\Ncma.Shader.Cook.dll"
if ($Stage -in 'All','Cook') {
    if (!$GraphicsSdk -or ![IO.Path]::IsPathFullyQualified($GraphicsSdk)) { throw 'Set NCMA_GRAPHICS_SDK to the trusted offline kit.' }
    $GraphicsSdk = (Get-Item -LiteralPath $GraphicsSdk).FullName
    if (Test-Path -LiteralPath $programs) { throw 'Keep the previous shader evidence. Use a fresh run.' }
    foreach ($api in $targets) {
        foreach ($pass in 'programs','warm') {
            & $dotnet $cooker "$native\m2\plugins" "$cooked\$pass\$api" $api "$GraphicsSdk\Bin" "$output\cache" $runtime
            if ($LASTEXITCODE) { throw "$api shader cook failed." }
        }
        $warm = Get-Content -LiteralPath "$cooked\warm\$api\approval\cook.json" -Raw | ConvertFrom-Json
        if ($warm.compiled -ne 0 -or $warm.hits -le 0) { throw "$api warm build missed." }
        foreach ($file in Get-ChildItem -LiteralPath "$programs\$api" -Recurse -File) {
            $name = [IO.Path]::GetRelativePath("$programs\$api",$file.FullName)
            if ($name -eq 'approval\cook.json') { continue }
            if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath "$cooked\warm\$api\$name").Hash) {
                throw "Cold/warm mismatch in $api $name"
            }
        }
    }
    $finder = Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
    $vs = & $finder -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
    if ($LASTEXITCODE -or !$vs) { throw 'Visual Studio C++ tools required.' }
    # All already entered the VS environment in Prepare-M9Windows/Native.
    # Re-entering it can duplicate long SDK environment variables on Windows.
    if ($Stage -eq 'Cook' -or $env:VSCMD_ARG_TGT_ARCH -ne 'x64' -or !(Get-Command cl.exe -ErrorAction SilentlyContinue)) {
        Import-Module "$vs\Common7\Tools\Microsoft.VisualStudio.DevShell.dll"
        Enter-VsDevShell -VsInstallPath $vs -SkipAutomaticLocation -DevCmdArguments '-arch=x64 -host_arch=x64'
    }
    $cmake = "$vs\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"
    $flags = foreach ($api in 'Vulkan','OpenGL') {
        $value = if ($targets -contains $api) { 'ON' } else { 'OFF' }
        "-DNCMA_BUILD_$($api.ToUpperInvariant())_PLAYER=$value"
    }
    & $cmake -S $root -B $native "-DNCMA_GRAPHICS_SDK=$GraphicsSdk" "-DNCMA_PORTABLE_SHADER_ROOT=$programs" @flags
    if ($LASTEXITCODE) { throw 'Configure failed.' }
    $modules = @('NcmaPlatform','NcmaGui','NcmaRenderer') + @($targets | ForEach-Object { "NcmaRenderer$_" })
    & $cmake --build $native --parallel $Jobs --target @modules
    if ($LASTEXITCODE) { throw 'Graphics compilation failed.' }
    if ($Stage -eq 'Cook') { return }
}
if (Test-Path -LiteralPath $setRoot) { throw 'Choose another -Set. Previous builds are immutable.' }
$null = [IO.Directory]::CreateDirectory($setRoot)
$tool = "$managed\Ncma.GameSdk.Tool\bin\$Configuration\net8.0\Ncma.GameSdk.Tool.dll"
function Copy-ManagedHost([string]$From,[string]$To,[string]$Name) {
    $manifest = Get-Content -Raw -LiteralPath "$From\$Name.deps.json" | ConvertFrom-Json -AsHashtable
    $dependencies = $manifest.targets[$manifest.runtimeTarget.name]
    foreach ($package in $dependencies.Values) {
        if (!$package.Contains('runtime')) { continue }
        foreach ($file in $package.runtime.Keys) {
            $leaf = [IO.Path]::GetFileName($file)
            if ([IO.Path]::GetExtension($leaf) -cne '.dll') { throw "Unknown assembly $leaf" }
            Copy-GraphicsFile "$From\$leaf" "$To\$leaf"
        }
    }
    Copy-GraphicsFile "$From\NcmaEngine.ico" "$To\NcmaEngine.ico"
    foreach ($extension in '.exe','.deps.json','.runtimeconfig.json') {
        Copy-GraphicsFile "$From\$Name$extension" "$To\$Name$extension"
    }
    foreach ($file in 'sample.ncmaproject','start.ncmascene') {
        Copy-GraphicsFile "$root\engine\assets\examples\player\$file" "$To\sample\$file"
    }
    foreach ($extension in '.dll','.deps.json','.pdb') {
        $file = "Ncma.Gameplay.Sample$extension"
        Copy-GraphicsFile "$managed\Ncma.Gameplay.Sample\bin\$Configuration\net8.0\$file" "$To\sample\$file"
    }
}
Copy-ManagedHost $lib "$setRoot\player" 'NcmaPlayer'
foreach ($api in (@('Direct3D11') + $targets)) {
    $dx = $api -eq 'Direct3D11'
    $suffix = if ($dx) { '' } else { "\backends\$api" }
    $target = "$setRoot\player$suffix"
    $sdk = "$setRoot\sdk$suffix"
    $apiDir = if ($dx) { "$native\m2\plugins" } else { "$native\m2\backends\$api" }
    $assets = if ($dx) { $runtime } else { "$programs\$api" }
    foreach ($file in Get-ChildItem -LiteralPath "$assets\assets" -Recurse -File) {
        Copy-GraphicsFile $file.FullName "$target\$([IO.Path]::GetRelativePath($assets,$file.FullName))"
    }
    if (!$dx) {
        # Preset data is backend independent. Match the DX11 development host.
        foreach ($file in Get-ChildItem -LiteralPath "$runtime\assets\environments" -Recurse -File) {
            Copy-GraphicsFile $file.FullName "$target\$([IO.Path]::GetRelativePath($runtime,$file.FullName))"
        }
    }
    foreach ($name in 'glfw3','NcmaPlatform','NcmaText','NcmaAnimationKernel','NcmaPhysics') {
        Copy-GraphicsFile "$native\m2\plugins\$name.dll" "$target\plugins\$name.dll"
    }
    Copy-GraphicsFile "$apiDir\NcmaRenderer.dll" "$target\plugins\NcmaRenderer.dll"
    if ($api -eq 'Vulkan') {
        Copy-GraphicsFile "$apiDir\vulkan-1.dll" "$target\plugins\vulkan-1.dll"
        Copy-GraphicsFile "$apiDir\VulkanRT-License.txt" "$target\licenses\VulkanRT-License.txt"
    }
    foreach ($group in 'licenses','tools','solvers') {
        if (!(Test-Path -LiteralPath "$runtime\$group")) { continue }
        foreach ($file in Get-ChildItem -LiteralPath "$runtime\$group" -Recurse -File) {
            Copy-GraphicsFile $file.FullName "$target\$([IO.Path]::GetRelativePath($runtime,$file.FullName))"
        }
    }
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($sdk))
    & $dotnet $tool create $player $lib $codegen $target $sdk $api
    if ($LASTEXITCODE) { throw "$api SDK rejected." }
    Write-Host "$api SDK checked at $sdk"
}
# The developer editor is a separate DX11 host. It can reach all installed recipes
# at the normal build settings path. Its dependencies never flow into a game.
$editor = "$setRoot\editor"
& $dotnet $cooker "$native\m2\plugins" $editor editor
if ($LASTEXITCODE) { throw 'Editor shader cook failed.' }
Copy-ManagedHost "$managed\Ncma.Editor.App\bin\$Configuration\net8.0" $editor 'NcmaEngine'
foreach ($name in 'glfw3','NcmaPlatform','NcmaText','NcmaAnimationKernel','NcmaPhysics','NcmaRenderer','NcmaGui') {
    Copy-GraphicsFile "$native\m2\plugins\$name.dll" "$editor\plugins\$name.dll"
}
Copy-GraphicsFile "$native\NcmaNative.dll" "$editor\plugins\NcmaNative.dll"
foreach ($group in 'licenses','tools') {
    foreach ($file in Get-ChildItem -LiteralPath "$runtime\$group" -Recurse -File) {
        Copy-GraphicsFile $file.FullName "$editor\$([IO.Path]::GetRelativePath($runtime,$file.FullName))"
    }
}
foreach ($name in 'imgui','spdlog','ufbx') {
    $files = @(Get-ChildItem -LiteralPath "$root\engine\sdk\$name" -File | Where-Object { $_.Name -match '^(LICENSE|COPYING)' })
    if (!$files.Count) { throw "Missing editor license $name" }
    foreach ($file in $files) {
        Copy-GraphicsFile $file.FullName "$editor\licenses\$name-$($file.Name).txt"
    }
}
foreach ($file in Get-ChildItem -LiteralPath "$setRoot\sdk" -Recurse -File) {
    $relative = [IO.Path]::GetRelativePath("$setRoot\sdk",$file.FullName)
    Copy-GraphicsFile $file.FullName "$editor\tools\game-sdk\$relative"
}
# The existing host readers pin the index in deployment-manifest.json. Each
# optional Player payload has its own manifest, so an absent, unselected API
# or export SDK cannot prevent the DX11 host from opening a project.
function Write-GraphicsHostManifest([string]$RootPath, [string]$Product, [string]$Api) {
    $directory = Test-GraphicsPath $RootPath
    $path = Join-Path $directory 'deployment-manifest.json'
    $entries = @(foreach ($file in Get-ChildItem -LiteralPath $directory -Recurse -File | Sort-Object FullName) {
        $relative = [IO.Path]::GetRelativePath($directory, (Test-GraphicsPath $file.FullName)).Replace('\','/')
        if ($relative -like 'backends/*' -or $relative -like 'tools/game-sdk/*') { continue }
        [ordered]@{ path=$relative; size=$file.Length; sha256=(Get-FileHash -LiteralPath $file.FullName).Hash }
    })
    foreach ($group in 'shaders','shadows','postprocess','environments') {
        if ($entries.path -cnotcontains "assets/$group/defaults.json") { throw "Missing $Api $group library." }
    }
    $data = [ordered]@{
        schemaVersion=1; product=$Product; configuration=$Configuration; rid='win-x64'; tfm='net8.0'
        publishMode='framework-dependent'; production=$false; renderer=$Api; files=$entries
        selfContainedVerified=$false; manualAcceptance=$false
    }
    $bytes = [Text.Encoding]::UTF8.GetBytes(($data | ConvertTo-Json -Depth 6))
    $stream = [IO.File]::Open($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $stream.Write($bytes) } finally { $stream.Dispose() }
}
# The existing import worker accepts the editor-candidate identity for a
# non-production package. Opening a v2 project with Assets exercises this path.
Write-GraphicsHostManifest $editor 'NcmaEngine-editor-candidate' 'Direct3D11'
Write-GraphicsHostManifest "$setRoot\player" 'NcmaPlayer-development' 'Direct3D11'
foreach ($api in $targets) {
    Write-GraphicsHostManifest "$setRoot\player\backends\$api" 'NcmaPlayer-graphics-development' $api
}
# Local integrity record only. This directory is never installed or promoted by this script.
$inventory = @(Get-ChildItem -LiteralPath $setRoot -Recurse -File | Sort-Object FullName | ForEach-Object {
    [ordered]@{ path=[IO.Path]::GetRelativePath($setRoot,$_.FullName).Replace('\','/')
        sha256=(Get-FileHash -LiteralPath $_.FullName).Hash; bytes=$_.Length }
})
$receipt = [ordered]@{ schema=1; run=$Run; configuration=$Configuration; set=$Set
    backends=@('Direct3D11')+$targets; files=$inventory }
[IO.File]::WriteAllText("$setRoot\development.json",($receipt | ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
Write-Host "Development Editor, Player and reviewed SDK root $setRoot"
