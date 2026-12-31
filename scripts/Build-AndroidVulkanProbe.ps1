#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Ndk,
    [Parameter(Mandatory)][string]$Output,
    [string]$AndroidSdk=$env:ANDROID_HOME
)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$compiler=Join-Path $Ndk 'toolchains\llvm\prebuilt\windows-x86_64\bin\clang++.exe'
$graphics=Join-Path $repo 'engine\source\plugins\portable\vulkan'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'Android NDK compiler missing.' }
if (Test-Path -LiteralPath $Output) { throw 'Choose a fresh probe directory.' }
$dest=[IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($Output,$PWD.Path)).FullName
$tools=Join-Path $AndroidSdk 'build-tools\35.0.0'
$key="$repo\out\android\development\debug.keystore"
if (!(Test-Path -LiteralPath $key -PathType Leaf)) { throw 'Build the local development APK first.' }
$sources=@("$repo\tests\M15\AndroidVulkan.cpp","$repo\platforms\Android\Vulkan\AndroidSurface.cpp",
    "$graphics\Device.cpp","$graphics\Resources.cpp","$graphics\Pipeline.cpp")
foreach ($architecture in 'x86_64','aarch64') {
    # The native Vulkan 1.2 probe links vkResetQueryPool. The Canvas APK retains minSdk 26.
    $target="$architecture-linux-android31"
    $abi=if ($architecture -eq 'aarch64') { 'arm64-v8a' } else { 'x86_64' }
    $lib=[IO.Directory]::CreateDirectory("$dest\lib\$abi")
    $file=Join-Path $lib.FullName 'libncmaprobe.so'
    & $compiler "--target=$target" -std=c++20 -O2 -fPIC -shared -static-libstdc++ '-Wl,--no-undefined' -DNCMA_PORTABLE_VULKAN "-I$graphics" @sources -landroid -llog -lmediandk -lvulkan -o $file
    if ($LASTEXITCODE -ne 0) { throw "Android Vulkan probe build failed for $target" }
    Get-FileHash -LiteralPath $file
}
& "$tools\aapt2.exe" link --manifest "$repo\tests\M15\AndroidManifest.xml" -I "$AndroidSdk\platforms\android-34\android.jar" -o "$dest\unsigned.apk"
if ($LASTEXITCODE) { throw 'Manifest build failed.' }
$zip=[IO.Compression.ZipFile]::Open("$dest\unsigned.apk",'Update')
try {
    foreach ($abi in 'arm64-v8a','x86_64') {
        $entry="lib/$abi/libncmaprobe.so"
        $null=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$dest/$entry",$entry)
    }
} finally { $zip.Dispose() }
& "$tools\zipalign.exe" -f 4 "$dest\unsigned.apk" "$dest\aligned.apk"
if ($LASTEXITCODE) { throw 'Probe alignment failed.' }
& "$tools\apksigner.bat" sign --ks $key --ks-key-alias androiddebugkey --ks-pass pass:android --key-pass pass:android --out "$dest\probe.apk" "$dest\aligned.apk"
if ($LASTEXITCODE) { throw 'Development signing failed.' }
& "$tools\apksigner.bat" verify "$dest\probe.apk"
if ($LASTEXITCODE) { throw 'Probe signature mismatch.' }
