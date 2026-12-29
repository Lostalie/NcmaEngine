[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][ValidateSet('Debug', 'Release')][string]$Configuration,
    [Parameter(Mandatory = $true)][string]$NativePluginRoot,
    [switch]$IncludeAI,
    [switch]$IncludeExtensions,
    [string]$CapturedBuildRoot,
    [string]$CMakeExecutable,
    [string]$DependenciesRoot,
    [string]$ExpectedDependenciesSha256,
    [string]$DotnetExecutable,
    # Leave the deployment candidate pointers untouched for isolated verification.
    [switch]$IsolatedIndex
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'AiCandidatePackage.ps1')
. (Join-Path $PSScriptRoot 'CapturedBuild.ps1')
. (Join-Path $PSScriptRoot 'OfflinePackageDependencies.ps1')
$packageWorkspace = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$capture=$null;$dependencies=$null;$compileWorkspace=$packageWorkspace;$captureArgs=@();$packageDotnet='dotnet'
try {
if($IncludeExtensions -or $CapturedBuildRoot -or $DependenciesRoot -or $ExpectedDependenciesSha256){
    if(-not $CapturedBuildRoot -or -not $DependenciesRoot -or -not $ExpectedDependenciesSha256 -or -not $DotnetExecutable){throw 'Captured packaging requires separate Prepare-PackageDependencies output, exact receipt SHA and explicit dotnet.exe; no implicit restore.'}
    $capture=Open-CapturedBuild $packageWorkspace $CapturedBuildRoot
    $dependencies=Open-OfflinePackageDependencies $packageWorkspace $capture $DependenciesRoot $ExpectedDependenciesSha256 $Configuration ([bool]$IncludeAI) ([bool]$IncludeExtensions) $DotnetExecutable
    $compileWorkspace=$capture.Source;$captureArgs=@($capture.Arguments);$packageDotnet=$dependencies.Dotnet
}
$packageAllowedRoot = Join-Path $packageWorkspace 'out'
$packageBase = Join-Path $packageWorkspace "out\package\m2-7\$Configuration\$([Guid]::NewGuid().ToString('N'))"
if (-not $packageBase.StartsWith($packageAllowedRoot + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Unsafe package target.' }
$NativePluginRoot = [IO.Path]::GetFullPath($NativePluginRoot)
$expectedPlugins = Join-Path $packageWorkspace "out\build\windows-ninja-$($Configuration.ToLowerInvariant())\m2\plugins"
if ($NativePluginRoot -ne $expectedPlugins) { throw 'Plugin/configuration root mismatch.' }
if($null -ne $capture){$NativePluginRoot=Join-Path $capture.Root "native-$Configuration/m2/plugins"}
function Assert-PlainPath([string]$path) {
    for ($part = [IO.DirectoryInfo]::new([IO.Path]::GetFullPath($path)); $null -ne $part; $part = $part.Parent) {
        if ($part.Exists -and ($part.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Reparse package path.' }
    }
}
Assert-PlainPath $packageBase
Assert-PlainPath $NativePluginRoot
for ($packageParent = Get-Item -LiteralPath $packageWorkspace; $null -ne $packageParent; $packageParent = $packageParent.Parent) {
    if (($packageParent.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Reparse workspace.' }
}
New-Item -ItemType Directory -Path $packageBase | Out-Null
if($null -ne $dependencies){Write-OfflinePackageJson (Join-Path $packageBase 'offline-dependencies.json') @{root=$dependencies.Root;receiptSha256=$dependencies.ReceiptSha256;captureManifestSha256=$capture.ManifestSha256;sourceInputsSha256=$capture.Manifest.sourceInputsSha256;automaticRestore=$false}}
function Invoke-PreparedPackageJob([string]$id,[string]$destination='') {
    $jobs=@($dependencies.Jobs|Where-Object id -ceq $id)
    if($jobs.Count -ne 1){throw 'Prepared package job missing'}
    $job=$jobs[0];$jobArguments=@(Get-OfflinePackageArguments $capture $dependencies.Root $Configuration $job)
    if($job.operation -ceq 'publish'){
        & $packageDotnet publish (Join-Path $compileWorkspace $job.project) @jobArguments --no-restore --output $destination
    }else{
        & $packageDotnet build (Join-Path $compileWorkspace $job.project) @jobArguments --no-restore
    }
    if($LASTEXITCODE -ne 0){throw "Prepared package job failed: $id; no restore retry"}
}
$packageInputs = @(); $packageInputHash = $null
$pinnedProducts = $IncludeAI -or $IncludeExtensions -or ($null -ne $capture)
if ($pinnedProducts) {
    if ([string]::IsNullOrWhiteSpace($CMakeExecutable) -or -not [IO.Path]::IsPathRooted($CMakeExecutable) -or
        !(Test-Path -LiteralPath $CMakeExecutable -PathType Leaf) -or [IO.Path]::GetFileName($CMakeExecutable) -ine 'cmake.exe') { throw 'Explicit CMake executable required for fresh native candidates.' }
    $packageInputs = @(if($null -ne $capture){$capture.Manifest.files}else{Get-AiCandidateSourceInputs $packageWorkspace})
    $packageInputHash = Get-AiCandidateInputHash $packageInputs
    [IO.File]::WriteAllText((Join-Path $packageBase 'build-inputs.json'), (ConvertTo-Json -InputObject $packageInputs -Depth 4), [Text.UTF8Encoding]::new($false))
    # Normal native build refreshes dependency-tracked outputs; no test/deploy targets.
    $nativeBuild = Split-Path -Parent (Split-Path -Parent $NativePluginRoot)
    if($null -ne $capture){
        & $CMakeExecutable -S $compileWorkspace -B $nativeBuild -G Ninja "-DCMAKE_BUILD_TYPE=$Configuration" -DNCMA_BUILD_TESTS=OFF -DNCMA_BUILD_MANAGED=OFF *> (Join-Path $packageBase 'native-configure.log')
        if($LASTEXITCODE -ne 0){throw 'Captured native configure failed'}
    }
    & $CMakeExecutable --build $nativeBuild --config $Configuration --parallel 4 *> (Join-Path $packageBase 'native-build.log')
    if ($LASTEXITCODE -ne 0) { throw 'AI candidate native build failed; evidence retained.' }
    if($null -ne $dependencies){Invoke-PreparedPackageJob 'tools/Ncma.Gameplay.Sample'}else{
    & $packageDotnet build (Join-Path $compileWorkspace 'managed/Ncma.Gameplay.Sample/Ncma.Gameplay.Sample.csproj') @captureArgs --configuration $Configuration --nologo `
        "-p:ArtifactsPath=$packageBase/build/default" -p:NcmaEnableAI=false
    if ($LASTEXITCODE -ne 0) { throw 'AI candidate sample build failed.' }
    }
}
function Publish-Candidate([string]$project, [string]$destination, [bool]$ai = $false, [bool]$extensions = $false) {
    if($null -ne $dependencies){
        $variant=if($ai){'ai'}else{'default'};if($extensions){$variant+='-extensions'}
        Invoke-PreparedPackageJob ($variant+'/'+[IO.Path]::GetFileNameWithoutExtension($project)) $destination
        return
    }
    $variantArgs = @()
    if ($pinnedProducts) {
        $variant = if ($ai) { 'ai' } else { 'default' }
        if ($extensions) { $variant += '-extensions' }
        $variantArgs = @("-p:ArtifactsPath=$packageBase/build/$variant", "-p:NcmaEnableAI=$($ai.ToString().ToLowerInvariant())", "-p:NcmaEnableExtensions=$($extensions.ToString().ToLowerInvariant())")
    }
    & $packageDotnet publish (Join-Path $compileWorkspace $project) @captureArgs --configuration $Configuration --runtime win-x64 --self-contained false `
        --output $destination --nologo -p:UseAppHost=true -p:PublishTrimmed=false -p:PublishAot=false -p:PublishSingleFile=false @variantArgs
    if ($LASTEXITCODE -ne 0) { throw "Candidate publish failed ($project): $LASTEXITCODE" }
}
function Copy-Exact([string]$source, [string]$destination) {
    Assert-PlainPath $source
    Assert-PlainPath $destination
    $item = Get-Item -LiteralPath $source
    if ($item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw 'Expected a regular deploy file.' }
    New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
    # Fresh generation only; never overwrite an unexpected file or follow a link.
    [IO.File]::Copy($source, $destination, $false)
    if ((Get-DeploymentHash $source) -cne (Get-DeploymentHash $destination)) { throw 'Candidate copy hash mismatch.' }
}
function Add-Sample([string]$destination) {
    foreach ($file in @('sample.ncmaproject', 'start.ncmascene')) {
        Copy-Exact (Join-Path $compileWorkspace "engine\assets\examples\player\$file") (Join-Path $destination "sample\$file")
    }
    foreach ($file in @('Ncma.Gameplay.Sample.dll', 'Ncma.Gameplay.Sample.deps.json', 'Ncma.Gameplay.Sample.pdb')) {
        $sampleDirectory = if ($pinnedProducts) { "$packageBase/build/default/bin/Ncma.Gameplay.Sample/$($Configuration.ToLowerInvariant())" } else { "$packageWorkspace/managed/Ncma.Gameplay.Sample/bin/$Configuration/net8.0" }
        if($null -ne $dependencies){$sampleDirectory="$($dependencies.Root)/artifacts/tools/bin/Ncma.Gameplay.Sample/$($Configuration.ToLowerInvariant())"}
        Copy-Exact (Join-Path $sampleDirectory $file) (Join-Path $destination "sample\$file")
    }
}
function Manifest([string]$destination, [string]$product, [object[]]$modules, [bool]$extensions = $false) {
    # Existing bounded walker checks directories BEFORE descending into them.
    $files = @(Get-DeploymentFiles $packageWorkspace $destination | Sort-Object path)
    $requirements = @('compatible .NET runtime', 'Windows x64')
    if ($modules.Count -gt 0) { $requirements += 'native CRT dependencies as built' }
    if (@($modules | Where-Object { $_.id -eq 'ncma.renderer' }).Count -gt 0) { $requirements += 'DX11 GPU/debug layer for graphics validation' }
    if (@($modules | Where-Object { $_.id -eq 'ncma.gui' }).Count -gt 0) { $requirements += 'Windows msyh.ttc font for current Editor candidate' }
    $manifest = [ordered]@{ schemaVersion = 1; product = $product; configuration = $Configuration; rid = 'win-x64'; tfm = 'net8.0';
        publishMode = 'framework-dependent'; production = $false; modules = $modules; files = $files;
        sourceRevision = $packageRevision; sourceDirty = $packageDirty; environment = $requirements;
        selfContainedVerified = $false; manualAcceptance = $false;
        capturedBuildRoot = $(if($null -ne $capture){$capture.Root}else{$null});
        captureManifestSha256 = $(if($null -ne $capture){$capture.ManifestSha256}else{$null});
        # Keep zero/one/many kernels a JSON array; $() unwraps the single Player entry.
        resourceKernels = @(if ($product -in @('NcmaEngine-editor-candidate','NcmaEngine-ai-editor-candidate')) {
            @{ id = 'ncma.character'; abiVersion = 2; path = 'plugins/NcmaNative.dll'; lazy = $true }
            @{ id = 'ncma.animation'; abiVersion = 2; path = 'plugins/NcmaNative.dll'; lazy = $true }
            @{ id = 'ncma.pose'; abiVersion = 1; path = 'plugins/NcmaAnimationKernel.dll'; lazy = $true }
            @{ id = 'ncma.text'; abiVersion = 1; path = 'plugins/NcmaText.dll'; lazy = $true }
        } elseif ($product -in @('NcmaPlayer-dx11-candidate', 'NcmaPlayer-dx11-physics-candidate')) {
            @{ id = 'ncma.pose'; abiVersion = 1; path = 'plugins/NcmaAnimationKernel.dll'; lazy = $true }
            @{ id = 'ncma.text'; abiVersion = 1; path = 'plugins/NcmaText.dll'; lazy = $true }
        }) }
    if ($pinnedProducts) {
        $manifest.sourceInputsSha256 = $packageInputHash
        $manifest.aiEnabled = $product -eq 'NcmaEngine-ai-editor-candidate'
        $manifest.extensionsEnabled = $extensions
        Assert-AiCandidateDependencies $packageWorkspace $destination $manifest.aiEnabled $extensions
    }
    [IO.File]::WriteAllText((Join-Path $destination 'deployment-manifest.json'), ($manifest | ConvertTo-Json -Depth 8), [Text.UTF8Encoding]::new($false))
}
$editor = Join-Path $packageBase 'editor'
$playerNull = Join-Path $packageBase 'player-null'
$playerDx11 = Join-Path $packageBase 'player-dx11'
$playerNullPhysics = Join-Path $packageBase 'player-null-physics'
$playerDx11Physics = Join-Path $packageBase 'player-dx11-physics'
$cookArgs = @()
if ($pinnedProducts) { $cookArgs = @("-p:ArtifactsPath=$packageBase/build/default", '-p:NcmaEnableAI=false', '-p:NcmaEnableExtensions=false') }
if($null -ne $dependencies){Invoke-PreparedPackageJob 'tools/Ncma.Shader.Cook'}else{
& $packageDotnet build (Join-Path $compileWorkspace 'managed\Ncma.Shader.Cook\Ncma.Shader.Cook.csproj') @captureArgs --configuration $Configuration --nologo @cookArgs
if ($LASTEXITCODE -ne 0) { throw 'Shader cooker build failed.' }
}
$shaderCooker = Join-Path $packageWorkspace "managed\Ncma.Shader.Cook\bin\$Configuration\net8.0\Ncma.Shader.Cook.dll"
if ($pinnedProducts) { $shaderCooker = "$packageBase/build/default/bin/Ncma.Shader.Cook/$($Configuration.ToLowerInvariant())/Ncma.Shader.Cook.dll" }
if($null -ne $dependencies){$shaderCooker="$($dependencies.Root)/artifacts/tools/bin/Ncma.Shader.Cook/$($Configuration.ToLowerInvariant())/Ncma.Shader.Cook.dll"}
function Add-Shaders([string]$destination,[string]$profile) {
    $cooked = Join-Path $packageBase ("shaders-" + $profile)
    & $packageDotnet $shaderCooker $NativePluginRoot $cooked $profile
    if ($LASTEXITCODE -ne 0) { throw 'Shader package cook failed.' }
    foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $cooked 'assets\shaders') -File)) {
        Copy-Exact $file.FullName (Join-Path $destination ('assets\shaders\' + $file.Name))
    }
    foreach ($name in @('defaults.json','neutral-v1.nce')) {
        Copy-Exact (Join-Path $cooked ('assets\environments\' + $name)) (Join-Path $destination ('assets\environments\' + $name))
    }
    # Exact bounded C1 closed library; no recursive copy of unrelated author files.
    $postDirectory = Join-Path $cooked 'assets\postprocess'
    $postFiles = @(Get-ChildItem -LiteralPath $postDirectory -File)
    if ($postFiles.Count -ne 26) { throw 'Expected 24 Tone packages, Bloom NPH1 and one post library index.' }
    foreach ($file in $postFiles) { Copy-Exact $file.FullName (Join-Path $destination ('assets\postprocess\' + $file.Name)) }
    $shadowDirectory = Join-Path $cooked 'assets\shadows'
    $shadowFiles = @(Get-ChildItem -LiteralPath $shadowDirectory -File)
    if ($shadowFiles.Count -ne 5) { throw 'Expected four High shadow packages and one exact shadow library index.' }
    foreach ($file in $shadowFiles) { Copy-Exact $file.FullName (Join-Path $destination ('assets\shadows\' + $file.Name)) }
}
Publish-Candidate 'managed\Ncma.Editor.App\Ncma.Editor.App.csproj' $editor
Publish-Candidate 'managed\Ncma.Asset.ImportWorker\Ncma.Asset.ImportWorker.csproj' (Join-Path $editor 'tools\import-worker')
Copy-Exact (Join-Path (Split-Path -Parent (Split-Path -Parent $NativePluginRoot)) 'NcmaImportKernel.dll') (Join-Path $editor 'tools\import-worker\NcmaImportKernel.dll')
Publish-Candidate 'managed\Ncma.Player.App\Ncma.Player.App.csproj' $playerNull
New-Item -ItemType Directory -Path $playerDx11 | Out-Null
# Publish outputs are a fresh immutable generation; never merge old bin directories.
Get-ChildItem -LiteralPath $playerNull -File | ForEach-Object { Copy-Exact $_.FullName (Join-Path $playerDx11 $_.Name) }
foreach ($target in @($editor, $playerNull, $playerDx11)) { Add-Sample $target }
Add-Shaders $editor 'editor'
Add-Shaders $playerDx11 'player'
foreach ($file in @('NcmaPlatform.dll', 'NcmaRenderer.dll', 'glfw3.dll')) {
    Copy-Exact (Join-Path $NativePluginRoot $file) (Join-Path $editor "plugins\$file")
    Copy-Exact (Join-Path $NativePluginRoot $file) (Join-Path $playerDx11 "plugins\$file")
}
foreach ($file in @('NcmaGui.dll', 'NcmaPhysics.dll', 'NcmaText.dll')) { Copy-Exact (Join-Path $NativePluginRoot $file) (Join-Path $editor "plugins\$file") }
Copy-Exact (Join-Path $NativePluginRoot 'NcmaText.dll') (Join-Path $playerDx11 'plugins\NcmaText.dll')
# FBX numerical resource kernel is only in Editor, never a Player/Gameplay dependency.
$characterKernel = Join-Path (Split-Path -Parent (Split-Path -Parent $NativePluginRoot)) 'NcmaNative.dll'
Copy-Exact $characterKernel (Join-Path $editor 'plugins\NcmaNative.dll')
# Runtime pose numerics are independent of the Editor-only FBX import/preview kernel.
foreach ($target in @($editor, $playerDx11)) {
    Copy-Exact (Join-Path (Split-Path -Parent (Split-Path -Parent $NativePluginRoot)) 'NcmaAnimationKernel.dll') (Join-Path $target 'plugins\NcmaAnimationKernel.dll')
}
# Physics stays optional; original lightweight Players remain unchanged. Python/legacy bridges are absent.
foreach ($target in @($editor, $playerDx11)) {
    foreach ($name in @('glfw', 'spdlog', 'eigen')) {
        $licenseCandidates = @(Get-ChildItem -LiteralPath (Join-Path $compileWorkspace "engine\sdk\$name") -File | Where-Object { $_.Name -match '^(LICENSE|COPYING)' })
        if ($licenseCandidates.Count -eq 0) { throw "Missing license: $name" }
        foreach ($license in $licenseCandidates) { Copy-Exact $license.FullName (Join-Path $target "licenses\$name-$($license.Name).txt") }
    }
}
foreach ($name in @('imgui', 'box2d', 'JoltPhysics', 'ufbx')) {
    $licenses = @(Get-ChildItem -LiteralPath (Join-Path $compileWorkspace "engine\sdk\$name") -File | Where-Object { $_.Name -match '^(LICENSE|COPYING)' })
    if ($licenses.Count -eq 0) { throw "Missing license: $name" }
    foreach ($license in $licenses) { Copy-Exact $license.FullName (Join-Path $editor "licenses\$name-$($license.Name).txt") }
}
# Explicit solver variants use the exact freshly published base files. Never borrow a
# source-tree plugin at runtime or put physics into the default Null/flat application.
foreach ($pair in @(@($playerNull, $playerNullPhysics), @($playerDx11, $playerDx11Physics))) {
    $variantSource = [IO.Path]::GetFullPath($pair[0]); $variantTarget = [IO.Path]::GetFullPath($pair[1])
    if (-not $variantSource.StartsWith($packageBase + '\', [StringComparison]::OrdinalIgnoreCase) -or
        -not $variantTarget.StartsWith($packageBase + '\', [StringComparison]::OrdinalIgnoreCase) -or
        (Test-Path -LiteralPath $variantTarget)) { throw 'Invalid fresh physics variant paths.' }
    Assert-PlainPath $variantSource; Assert-PlainPath $variantTarget
    $variantFiles = @(Get-DeploymentFiles $packageWorkspace $variantSource)
    if ($variantFiles.Count -lt 1 -or $variantFiles.Count -gt 8192) { throw 'Physics variant file budget.' }
    foreach ($file in $variantFiles) {
        Copy-Exact (Join-Path $variantSource $file.path) (Join-Path $variantTarget $file.path)
    }
    Copy-Exact (Join-Path $NativePluginRoot 'NcmaPhysics.dll') (Join-Path $variantTarget 'plugins\NcmaPhysics.dll')
    foreach ($name in @('box2d', 'JoltPhysics') + $(if ($variantTarget -eq $playerNullPhysics) { @('eigen', 'spdlog') } else { @() })) {
        $licenses = @(Get-ChildItem -LiteralPath (Join-Path $compileWorkspace "engine\sdk\$name") -File | Where-Object { $_.Name -match '^(LICENSE|COPYING)' })
        if ($licenses.Count -eq 0) { throw "Missing physics variant license: $name" }
        foreach ($license in $licenses) { Copy-Exact $license.FullName (Join-Path $variantTarget "licenses\$name-$($license.Name).txt") }
    }
}
$packageRevision = & git -C $packageWorkspace rev-parse --verify HEAD
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($packageRevision)) { throw 'Cannot identify package source revision.' }
$packageRevision = $packageRevision.Trim()
$packageChanges = @(& git -C $packageWorkspace status --porcelain --untracked-files=normal)
if ($LASTEXITCODE -ne 0) { throw 'Cannot identify package source state.' }
$packageDirty = $packageChanges.Count -gt 0
$platformModule = @{ id = 'ncma.platform'; abiMajor = 1; abiMinor = 0; capabilities = 0 }
$editorPlatformModule = @{ id = 'ncma.platform'; abiMajor = 1; abiMinor = 4; capabilities = 0 }
$rendererModule = @{ id = 'ncma.renderer'; abiMajor = 1; abiMinor = 1; capabilities = 15 }
Manifest $editor 'NcmaEngine-editor-candidate' @($editorPlatformModule, $rendererModule, @{ id = 'ncma.gui'; abiMajor = 1; abiMinor = 9; capabilities = 0 }, @{ id = 'ncma.physics'; abiMajor = 1; abiMinor = 1; capabilities = 63 })
Manifest $playerNull 'NcmaPlayer-null-candidate' @()
Manifest $playerDx11 'NcmaPlayer-dx11-candidate' @($platformModule, $rendererModule)
$physicsModule = @{ id = 'ncma.physics'; abiMajor = 1; abiMinor = 2; capabilities = 255 }
Manifest $playerNullPhysics 'NcmaPlayer-null-physics-candidate' @($physicsModule)
Manifest $playerDx11Physics 'NcmaPlayer-dx11-physics-candidate' @($platformModule, $rendererModule, $physicsModule)
if ($IncludeAI) {
    $editorAi = Join-Path $packageBase 'editor-ai'
    Publish-Candidate 'managed\Ncma.Editor.App\Ncma.Editor.App.csproj' $editorAi $true
    # Only shared non-managed payload from this very generation; no old package/bin merge.
    foreach ($directory in @('plugins','assets','sample','tools','licenses')) {
        $sourceDirectory = Join-Path $editor $directory
        foreach ($file in @(Get-DeploymentFiles $packageWorkspace $sourceDirectory)) {
            Copy-Exact (Join-Path $sourceDirectory $file.path) (Join-Path $editorAi "$directory/$($file.path)")
        }
    }
    Manifest $editorAi 'NcmaEngine-ai-editor-candidate' @($editorPlatformModule, $rendererModule,
        @{ id = 'ncma.gui'; abiMajor = 1; abiMinor = 9; capabilities = 0 },
        @{ id = 'ncma.physics'; abiMajor = 1; abiMinor = 1; capabilities = 63 })
    $afterInputs = @(if($null -ne $capture){$capture.Manifest.files}else{Get-AiCandidateSourceInputs $packageWorkspace})
    if ((Get-AiCandidateInputHash $afterInputs) -cne $packageInputHash) { throw 'Build inputs changed during candidate preparation; retain generation without publishing index.' }
    foreach ($pair in @(@($editor,$false),@($editorAi,$true))) {
        Assert-AiCandidateManifest $packageWorkspace $pair[0] $Configuration $pair[1] $packageInputHash (Get-DeploymentHash (Join-Path $pair[0] 'deployment-manifest.json'))
    }
    $aiIndex = if ($IsolatedIndex) { Join-Path $packageBase 'ai-packages.json' }
        else { Join-Path $packageWorkspace "out/verification/m8-4/$Configuration/packages.json" }
    $null = Assert-DeploymentPath $packageWorkspace $aiIndex
    $aiPending = Join-Path $packageBase 'ai-packages.pending.json'
    $aiProducts = @{}
    foreach ($entry in @(@('editor',$editor),@('editorAi',$editorAi),@('playerNull',$playerNull))) {
        $aiProducts[$entry[0]] = @{path=$entry[1];manifestSha256=(Get-DeploymentHash (Join-Path $entry[1] 'deployment-manifest.json'))}
    }
    [IO.File]::WriteAllText($aiPending, (@{schemaVersion=1;configuration=$Configuration;sourceInputsSha256=$packageInputHash;
        capturedBuildRoot=$(if($null -ne $capture){$capture.Root}else{$null});captureManifestSha256=$(if($null -ne $capture){$capture.ManifestSha256}else{$null});
        sourceInputsFile=(Join-Path $packageBase 'build-inputs.json');products=$aiProducts;tested=$false;production=$false} | ConvertTo-Json -Depth 6), [Text.UTF8Encoding]::new($false))
    New-Item -ItemType Directory -Path (Split-Path $aiIndex) -Force | Out-Null
    if (Test-Path -LiteralPath $aiIndex) { [IO.File]::Replace($aiPending,$aiIndex,(Join-Path $packageBase 'previous-ai-packages.json')) }
    else { [IO.File]::Move($aiPending,$aiIndex) }
}
if ($IncludeExtensions) {
    $extensionProducts = @{}
    $specs = @(@('editorExtensions',$editor,'managed/Ncma.Editor.App/Ncma.Editor.App.csproj',$false),
        @('playerNullExtensions',$playerNull,'managed/Ncma.Player.App/Ncma.Player.App.csproj',$false),
        @('playerDx11Extensions',$playerDx11,'managed/Ncma.Player.App/Ncma.Player.App.csproj',$false),
        @('playerNullPhysicsExtensions',$playerNullPhysics,'managed/Ncma.Player.App/Ncma.Player.App.csproj',$false),
        @('playerDx11PhysicsExtensions',$playerDx11Physics,'managed/Ncma.Player.App/Ncma.Player.App.csproj',$false))
    if ($IncludeAI) {
        $specs += ,@('editorAiExtensions',$editorAi,'managed/Ncma.Editor.App/Ncma.Editor.App.csproj',$true)
        # Player has no AI dependency; this same-build-context peer verifies the
        # exact shared component binary used by the combined Editor product.
        $specs += ,@('playerNullAiExtensions',$playerNull,'managed/Ncma.Player.App/Ncma.Player.App.csproj',$true)
    }
    foreach ($spec in $specs) {
        $destination = Join-Path $packageBase $spec[0]
        Publish-Candidate $spec[2] $destination $spec[3] $true
        # Only known shared non-managed subdirectories from THIS generation.
        foreach ($directory in @('plugins','assets','sample','tools','licenses')) {
            $shared = Join-Path $spec[1] $directory
            if (Test-Path -LiteralPath $shared -PathType Container) {
                foreach ($file in @(Get-DeploymentFiles $packageWorkspace $shared)) { Copy-Exact (Join-Path $shared $file.path) (Join-Path $destination "$directory/$($file.path)") }
            }
        }
        $baseManifest = Read-DeploymentManifest $spec[1]
        Manifest $destination $baseManifest.product @($baseManifest.modules) $true
        $extensionProducts[$spec[0]] = @{path=$destination;manifestSha256=(Get-DeploymentHash (Join-Path $destination 'deployment-manifest.json'))}
    }
    $afterInputs = @($capture.Manifest.files)
    if ((Get-AiCandidateInputHash $afterInputs) -cne $packageInputHash) { throw 'Extension build inputs changed; no index published.' }
    $extensionIndex = Join-Path $packageBase 'extensions-packages.json'
    [IO.File]::WriteAllText($extensionIndex,(@{schemaVersion=1;configuration=$Configuration;sourceInputsSha256=$packageInputHash;capturedBuildRoot=$capture.Root;captureManifestSha256=$capture.ManifestSha256;reviewBundleSha256=$capture.Manifest.reviewBundleSha256;
        sourceInputsFile=(Join-Path $packageBase 'build-inputs.json');products=$extensionProducts;tested=$false;production=$false}|ConvertTo-Json -Depth 6),[Text.UTF8Encoding]::new($false))
    Write-Host "[Ncma] Unaccepted extension candidates: $extensionIndex"
}
$packageIndex = if ($IsolatedIndex) { Join-Path $packageBase 'packages.json' }
    else { Join-Path $packageWorkspace "out\verification\m2-7\$Configuration\packages.json" }
Assert-PlainPath $packageIndex
New-Item -ItemType Directory -Path (Split-Path -Parent $packageIndex) -Force | Out-Null
if ($pinnedProducts -and (Test-Path -LiteralPath $packageIndex)) { Copy-Exact $packageIndex (Join-Path $packageBase 'previous-default-packages.json') }
$indexJson = [ordered]@{ schemaVersion = 1; editor = $editor; playerNull = $playerNull; playerDx11 = $playerDx11; playerNullPhysics = $playerNullPhysics; playerDx11Physics = $playerDx11Physics;
    sourceInputsSha256=$packageInputHash;capturedBuildRoot=$(if($null -ne $capture){$capture.Root}else{$null});captureManifestSha256=$(if($null -ne $capture){$capture.ManifestSha256}else{$null}) } | ConvertTo-Json
[IO.File]::WriteAllText($packageIndex, $indexJson, [Text.UTF8Encoding]::new($false))
Write-Host "[Ncma] Framework-dependent candidates staged at $packageBase; production entry untouched."
} finally {
    if($null -ne $dependencies){$dependencies.Pins.Dispose()}
    if($null -ne $capture){$capture.Pins.Dispose()}
}
