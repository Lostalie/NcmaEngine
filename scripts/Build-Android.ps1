#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Stage,
    [Parameter(Mandatory)][ValidatePattern('^[a-fA-F0-9]{64}$')][string]$ApprovedHash,
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][string[]]$OfflineSource,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [string]$JavaSdk = $env:JAVA_HOME,
    [string]$BuildTools = '35.0.0',
    [ValidatePattern('^[A-F0-9]{64}$')][string]$SceneDerivedHash,
    [switch]$EditorBuild
)
# Local trusted development builds only. Never install, upload or use a publishing key.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path -Parent $PSScriptRoot
$stageRoot = (Get-Item -LiteralPath $Stage).FullName
$destination = [IO.Path]::GetFullPath($Output, $PWD.Path)
if ([string]::IsNullOrWhiteSpace($AndroidSdk) -or [string]::IsNullOrWhiteSpace($JavaSdk)) {
    throw 'Set ANDROID_HOME and JAVA_HOME or specify -AndroidSdk and -JavaSdk.'
}
if (Test-Path -LiteralPath $destination) { throw 'Choose a new output directory.' }
if (-not [IO.Directory]::Exists([IO.Path]::GetDirectoryName($destination))) { throw 'Output parent missing.' }
if ($BuildTools -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid Android build-tools version.' }
$tools = Join-Path $AndroidSdk "build-tools\$BuildTools"
foreach ($file in @("$tools\aapt2.exe","$tools\apksigner.bat","$AndroidSdk\platforms\android-34\android.jar","$JavaSdk\bin\java.exe")) {
    if (-not [IO.File]::Exists($file)) { throw "Missing required tool $file" }
}
$restore = @()
foreach ($source in $OfflineSource) {
    if (-not [IO.Directory]::Exists($source)) { throw "Local package source missing $source" }
    $restore += @('--source',(Get-Item -LiteralPath $source).FullName)
}
$bytes = [IO.File]::ReadAllBytes("$stageRoot\review.json")
function Get-M15Digest([byte[]]$Data) {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($Data))
}
if ((Get-M15Digest $bytes) -ne $ApprovedHash) { throw 'Approval does not match review.json.' }
$batch = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json
$review = $batch.Review
$id = $review.Target.ApplicationId
$version = [int]$review.Target.Version
$approvedDirectory = if ($EditorBuild) { $destination } else { $stageRoot }
$scene = $review.Recipe -ceq 'ncma.android.scene.vulkan.v1'
$renderer = if ($scene) { 'AndroidVulkan' } else { 'AndroidCanvas' }
if (($scene -and (!$EditorBuild -or !$SceneDerivedHash -or $review.Target.Renderer -cne $renderer)) -or
    (!$scene -and ($SceneDerivedHash -or $review.Recipe -cne 'ncma.android.flat.canvas.v1')) -or
    ($review.Target.PSObject.Properties['Renderer'] -and $review.Target.Renderer -cne $renderer) -or
    $approvedDirectory -ine $review.Destination -or
    $id -cnotmatch '^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$' -or $version -lt 1 -or
    $review.Title -notmatch '^[\p{L}\p{N} _.-]{1,60}$') { throw 'Unexpected Android target or staging path.' }
$work = Join-Path $repo ('out\android\run-' + [guid]::NewGuid().ToString('N'))
$sourceRoot = "$work\source"
$keys = Join-Path $repo 'out\android\development'
foreach ($path in @($work,$tools,$JavaSdk,$AndroidSdk,$keys)) {
    if ($path -match '[;,$%*?]') { throw 'Use plain local SDK and build paths.' }
}
foreach ($folder in @("$sourceRoot\Assets","$sourceRoot\Scripts","$work\tmp",$keys)) {
    $null = [IO.Directory]::CreateDirectory($folder)
}
# Copy verified bytes once. Extra files and MSBuild customizations in the staging directory are ignored.
foreach ($file in $batch.Files) {
    if ($file.Path -cnotmatch '^(GameLink\.cs|Scripts/Game\d+\.cs|Assets/[a-z0-9_.]+)$') { throw 'Unexpected build input.' }
    $data = [IO.File]::ReadAllBytes((Join-Path $stageRoot $file.Path))
    if ($data.Length -ne $file.Size -or (Get-M15Digest $data) -cne $file.Digest) { throw "Stale input $($file.Path)" }
    [IO.File]::WriteAllBytes((Join-Path $sourceRoot $file.Path),$data)
}
$inputs = @($batch.Files)
if ($scene) {
    $bytes = [IO.File]::ReadAllBytes("$stageRoot\scene.json")
    if ((Get-M15Digest $bytes) -cne $SceneDerivedHash) { throw 'Scene cooking receipt changed.' }
    $derived = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json
    if ($derived.Plan -cne $ApprovedHash) { throw 'Scene package belongs to another review.' }
    $required = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($name in 'SceneLink.cs','Assets/scene.ncpak','Assets/ndk.license','Assets/jolt.license','Assets/eigen.license') {
        $null = $required.Add($name)
    }
    foreach ($abi in 'x86_64','arm64-v8a') {
        $null = [IO.Directory]::CreateDirectory("$sourceRoot\lib\$abi")
        foreach ($library in 'libNcmaPhysics.so','libNcmaScene.so','libNcmaAnimationKernel.so') {
            $null = $required.Add("lib/$abi/$library")
        }
    }
    foreach ($file in $derived.Files) {
        if (!$required.Remove($file.Path)) { throw 'Unexpected Android scene input.' }
        $data = [IO.File]::ReadAllBytes((Join-Path $stageRoot $file.Path))
        if ($data.Length -ne $file.Size -or (Get-M15Digest $data) -cne $file.Digest -or
            ($file.Path -ceq 'Assets/scene.ncpak' -and $file.Digest -cne $derived.Package)) {
            throw "Stale scene input $($file.Path)"
        }
        [IO.File]::WriteAllBytes((Join-Path $sourceRoot $file.Path),$data)
    }
    if ($required.Count) { throw 'Incomplete Android scene package.' }
    $inputs += $derived.Files
}
$environment = @{ TEMP="$work\tmp"; TMP="$work\tmp"; JAVA_HOME=$JavaSdk; ANDROID_HOME=$AndroidSdk }
$previous = @{}
try {
    foreach ($key in $environment.Keys) {
        $previous[$key] = [Environment]::GetEnvironmentVariable($key)
        [Environment]::SetEnvironmentVariable($key,$environment[$key])
    }
    $arguments = @('-c','Release','-m:5','--artifacts-path',"$work\build",'-p:NuGetAudit=false',
        '-p:UseSharedCompilation=false',"-p:NcmaStage=$sourceRoot","-p:NcmaPackageId=$id",
        "-p:NcmaVersionCode=$version","-p:NcmaLabel=$($review.Title)","-p:AndroidSdkDirectory=$AndroidSdk",
        "-p:JavaSdkDirectory=$JavaSdk","-p:Aapt2ToolPath=$tools","-p:_ApkDebugKeyStore=$keys\debug.keystore",
        '-p:AndroidKeyStore=false')
    if ($scene) { $arguments += '-p:NcmaScene=true' }
    dotnet build "$repo\platforms\Android\Player\Ncma.Android.csproj" @arguments @restore > "$work\build.log"
    if ($LASTEXITCODE -ne 0) { Get-Content "$work\build.log" -Tail 12; throw "Build failed. See $work\build.log" }
    $apk = "$work\build\bin\Ncma.Android\release\$id-Signed.apk"
    $signature = & "$tools\apksigner.bat" verify --print-certs $apk
    if ($LASTEXITCODE -ne 0) { throw 'APK signature verification failed.' }
    $cert = @($signature | Where-Object { $_ -match 'certificate SHA-256 digest:' })
    if ($cert.Count -ne 1) { throw 'Expected one local development signer.' }
    $badging = & "$tools\aapt2.exe" dump badging $apk
    if ($LASTEXITCODE -ne 0 -or -not $badging[0].StartsWith("package: name='$id' versionCode='$version' ") -or
        ($badging -match 'uses-permission:') -or -not ($badging -match "^native-code: 'arm64-v8a' 'x86_64'")) {
        throw 'Unexpected Android manifest, permissions or architecture.'
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($apk)
    try {
        $names = $zip.Entries.FullName
        if ($names -match '(^|/)(Ncma\.Editor\.|Ncma\.Android\.Tool|Ncma\.Game\.Network|python|mcp)|\.(cs|pdb|keystore|pem|pfx|ncmaproject)$') {
            throw 'Unexpected development file in APK.'
        }
        $assemblies = @('Ncma.Mobile','Game.Logic','Ncma.Gameplay','Ncma.Android')
        if ($scene) {
            $assemblies += @('Ncma.Physics','Ncma.Characters','Ncma.Animation.Native','Ncma.Rendering.Scene')
            if (!($badging -match "^(minSdkVersion|sdkVersion):'31'$") -or
                !($badging -match "uses-feature: name='android.hardware.vulkan.version' version='4202496'") -or
                $names -match '\.(fbx|ncmascene|ncmeta)$') { throw 'Unexpected Vulkan APK contents.' }
        } elseif ($names -match '(^|/)libNcma(Physics|AnimationKernel|Scene)\.so$|assets/scene\.ncpak$') {
            throw 'Unexpected 3D engine in Flat2D APK.'
        }
        foreach ($assembly in $assemblies) {
            if ($names -cnotcontains "assemblies/$assembly.dll") { throw "Missing assembly $assembly" }
        }
        foreach ($file in $inputs) {
            if ($file.Path.StartsWith('Assets/')) { $entry = $zip.GetEntry('assets/' + $file.Path.Substring(7)) }
            elseif ($file.Path.StartsWith('lib/')) { $entry = $zip.GetEntry($file.Path) }
            else { continue }
            if ($null -eq $entry -or $entry.Length -ne $file.Size) { throw "Missing asset $($file.Path)" }
            $stream = $entry.Open()
            try { $digest = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
            finally { $stream.Dispose() }
            if ($digest -cne $file.Digest) { throw "Changed APK asset $($file.Path)" }
        }
        $inventory = @($zip.Entries | ForEach-Object { [ordered]@{ path=$_.FullName; bytes=$_.Length; compressed=$_.CompressedLength } })
    } finally { $zip.Dispose() }
    $receipt = [ordered]@{ schema=1; developmentOnly=$true; plan=$ApprovedHash; target=$review.Target;
        project=$review.Project; slot=$review.Slot; content=$review.ContentHash; apk=(Get-FileHash -LiteralPath $apk).Hash;
        bytes=(Get-Item $apk).Length; certificate=($cert[0] -split ': ')[-1]; sdk=(dotnet --version);
        buildTools=$BuildTools; renderer=$renderer; files=$inventory }
    if ($scene) {
        $receipt.scene = $SceneDerivedHash
        $receipt.package = $derived.Package
        $receipt.sceneFiles = $derived.Files
    }
    $candidate = Join-Path ([IO.Path]::GetDirectoryName($destination)) ('apk-' + [guid]::NewGuid().ToString('N'))
    $null = [IO.Directory]::CreateDirectory($candidate)
    [IO.File]::Copy($apk,"$candidate\$id.apk")
    $receipt | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath "$candidate\build.json" -Encoding utf8NoBOM
    [IO.Directory]::Move($candidate,$destination)
    Write-Output "$destination\$id.apk  $($receipt.apk)"
} finally {
    foreach ($key in $previous.Keys) { [Environment]::SetEnvironmentVariable($key,$previous[$key]) }
}
