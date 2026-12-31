#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Ndk,
    [Parameter(Mandatory)][string]$ShaderTools,
    [Parameter(Mandatory)][string]$GameSdk,
    [string]$CMake = 'cmake.exe',
    [string]$Ninja = 'ninja.exe',
    [ValidateRange(1,32)][int]$Jobs = 6
)
# Trusted engine tools only. No project code, installation, network or keystore.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path -Parent $PSScriptRoot
$Ndk = (Get-Item -LiteralPath $Ndk).FullName
$GameSdk = (Get-Item -LiteralPath $GameSdk).FullName
$ShaderTools = (Get-Item -LiteralPath $ShaderTools).FullName
$CMake = (Get-Command $CMake -CommandType Application).Source
$Ninja = (Get-Command $Ninja -CommandType Application).Source
$llvm = "$Ndk\toolchains\llvm\prebuilt\windows-x86_64\bin"
$root = "$repo\out\android"
$dest = "$root\scene"
$src = "$repo\platforms\Android\Vulkan"
$gpu = "$repo\engine\source\plugins\portable\vulkan"
foreach ($file in @("$llvm\clang++.exe","$llvm\llvm-nm.exe","$ShaderTools\glslc.exe","$ShaderTools\spirv-val.exe",
                    "$GameSdk\ncma-game-sdk.json","$GameSdk\import\Ncma.Asset.ImportWorker.dll","$Ndk\NOTICE")) {
    if (-not [IO.File]::Exists($file)) { throw "Missing scene tool $file" }
}
$before = @($env:TEMP,$env:TMP)
try {
    $env:TMP = $env:TEMP = [IO.Directory]::CreateDirectory("$dest\tmp").FullName
    $header = [Text.StringBuilder]::new()
    foreach ($shader in 'Scene.vert','Scene.frag','Cast.vert','Cast.frag','Display.vert','Display.frag','Skin.comp') {
        $bin = "$dest\$shader.spv"
        & "$ShaderTools\glslc.exe" --target-env=vulkan1.2 -O "$src\$shader" -o $bin
        if ($LASTEXITCODE) { throw "Shader compile failed for $shader" }
        & "$ShaderTools\spirv-val.exe" --target-env vulkan1.2 $bin
        if ($LASTEXITCODE) { throw "Shader validation failed for $shader" }
        $name = $shader.Replace('.','_')
        $null = $header.AppendLine("alignas(4) static constexpr uint8_t $name[] = {" + ([IO.File]::ReadAllBytes($bin) -join ',') + '};')
    }
    [IO.File]::WriteAllText("$dest\Shaders.h",$header.ToString())
    $files = [ordered]@{}
    $sources = @("$src\ScenePlayer.cpp","$src\AndroidSurface.cpp","$gpu\Device.cpp","$gpu\Resources.cpp","$gpu\Pipeline.cpp")
    foreach ($arch in 'x86_64','aarch64') {
        $abi = if ($arch -eq 'aarch64') { 'arm64-v8a' } else { 'x86_64' }
        $lib = [IO.Directory]::CreateDirectory("$dest\lib\$abi").FullName
        & "$llvm\clang++.exe" "--target=$arch-linux-android31" -std=c++20 -O2 -fPIC -shared -static-libstdc++ `
            -fvisibility=hidden -fvisibility-inlines-hidden '-Wl,--no-undefined' '-Wl,-z,max-page-size=16384' `
            '-Wl,--exclude-libs,ALL' -s -DNCMA_PORTABLE_VULKAN "-I$gpu" "-I$dest" @sources `
            -landroid -llog -lvulkan -o "$lib\libNcmaScene.so"
        if ($LASTEXITCODE) { throw "Vulkan player compilation failed for $abi" }
        $build = "$dest\build\$abi"
        & $CMake -S "$repo\platforms\Android\Physics" -B $build -G Ninja "-DCMAKE_MAKE_PROGRAM=$Ninja" `
            "-DCMAKE_TOOLCHAIN_FILE=$Ndk\build\cmake\android.toolchain.cmake" "-DANDROID_ABI=$abi" `
            -DANDROID_USE_LEGACY_TOOLCHAIN_FILE=ON -DANDROID_PLATFORM=android-31 -DANDROID_STL=c++_static -DCMAKE_BUILD_TYPE=Release
        if ($LASTEXITCODE) { throw "Native configuration failed for $abi" }
        & $CMake --build $build --target NcmaPhysics NcmaAnimationKernel --parallel $Jobs
        if ($LASTEXITCODE) { throw "Native kernel compilation failed for $abi" }
        foreach ($name in 'libNcmaPhysics.so','libNcmaAnimationKernel.so','libNcmaScene.so') {
            if ($name -ne 'libNcmaScene.so') { [IO.File]::Copy("$build\$name","$lib\$name",$true) }
            $exports = & "$llvm\llvm-nm.exe" --dynamic --defined-only "$lib\$name"
            if ($LASTEXITCODE -or -not ($exports -match ' T ncma_')) { throw "Missing exports $name" }
            $files["lib/$abi/$name"] = (Get-FileHash -LiteralPath "$lib\$name").Hash
        }
    }
    $assets = [IO.Directory]::CreateDirectory("$dest\Assets").FullName
    [IO.File]::Copy("$repo\engine\sdk\JoltPhysics\LICENSE","$assets\jolt.license",$true)
    [IO.File]::Copy("$Ndk\NOTICE","$assets\ndk.license",$true)
    $licenses = Get-ChildItem -LiteralPath "$repo\engine\sdk\eigen" -Filter 'COPYING.*' -File | Sort-Object Name
    $text = $licenses | ForEach-Object { $_.Name + [Environment]::NewLine + [IO.File]::ReadAllText($_.FullName) }
    [IO.File]::WriteAllText("$assets\eigen.license",($text -join [Environment]::NewLine))
    foreach ($name in 'jolt.license','eigen.license','ndk.license') {
        $files["Assets/$name"] = (Get-FileHash -LiteralPath "$assets\$name").Hash
    }
    $config = [ordered]@{ Sdk=$GameSdk; Inventory=(Get-FileHash "$GameSdk\ncma-game-sdk.json").Hash; Files=$files }
    $tmp = "$dest\tools-$([guid]::NewGuid().ToString('N')).json"
    [IO.File]::WriteAllText($tmp,($config | ConvertTo-Json))
    [IO.File]::Move($tmp,"$root\scene-tools.json",$true)
    Write-Output "$root\scene-tools.json"
} finally { $env:TEMP,$env:TMP = $before }
