#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Ndk,
    [Parameter(Mandatory)][string]$ShaderTools,
    [Parameter(Mandatory)][string]$OfflineSource,
    [Parameter(Mandatory)][string]$Output,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [string]$JavaSdk = $env:JAVA_HOME
)
# Build only the checked-in window fixture. This does not enable 3D in AndroidExport.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $Ndk 'toolchains\llvm\prebuilt\windows-x86_64\bin\clang++.exe'
$tools = Join-Path $AndroidSdk 'build-tools\35.0.0'
$graphics = Join-Path $repo 'engine\source\plugins\portable\vulkan'
$test = Join-Path $repo 'tests\M15\Window'
$key = Join-Path $repo 'out\android\development\debug.keystore'
foreach ($file in @($compiler,$key,"$ShaderTools\glslc.exe","$ShaderTools\spirv-val.exe",
                    "$tools\aapt2.exe","$tools\apksigner.bat","$JavaSdk\bin\java.exe")) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing build dependency $file" }
}
if (Test-Path -LiteralPath $Output) { throw 'Choose a new window build directory.' }
$dest = [IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($Output,$PWD.Path)).FullName
$envBefore = @($env:TEMP,$env:TMP,$env:JAVA_HOME)
try {
    $env:TMP = $env:TEMP = [IO.Directory]::CreateDirectory("$dest\tmp").FullName
    $env:JAVA_HOME = $JavaSdk
    $header = [Text.StringBuilder]::new()
    foreach ($shader in 'Mesh.vert','Mesh.frag','Sky.vert','Sky.frag','Overlay.vert','Overlay.frag') {
        $bin = "$dest\$shader.spv"
        & "$ShaderTools\glslc.exe" --target-env=vulkan1.2 -O "$test\$shader" -o $bin
        if ($LASTEXITCODE) { throw "Shader compile failed for $shader" }
        & "$ShaderTools\spirv-val.exe" --target-env vulkan1.2 $bin
        if ($LASTEXITCODE) { throw "Shader validation failed for $shader" }
        $name = $shader.Replace('.','_')
        $null = $header.AppendLine("static constexpr uint8_t $name[] = {" + ([IO.File]::ReadAllBytes($bin) -join ',') + '};')
    }
    [IO.File]::WriteAllText("$dest\Shaders.h",$header.ToString())
    $sources = @("$test\WindowScene.cpp","$repo\platforms\Android\Vulkan\AndroidSurface.cpp",
                 "$graphics\Device.cpp","$graphics\Resources.cpp","$graphics\Pipeline.cpp")
    foreach ($arch in 'x86_64','aarch64') {
        $abi = if ($arch -eq 'aarch64') { 'arm64-v8a' } else { 'x86_64' }
        $lib = [IO.Directory]::CreateDirectory("$dest\lib\$abi").FullName
        & $compiler "--target=$arch-linux-android31" -std=c++20 -O2 -fPIC -shared -static-libstdc++ -fvisibility=hidden `
            '-Wl,--no-undefined' '-Wl,-z,max-page-size=16384' -DNCMA_PORTABLE_VULKAN "-I$graphics" "-I$dest" @sources `
            '-Wl,--wrap=vkCreateSwapchainKHR,--wrap=vkQueuePresentKHR' -landroid -llog -lvulkan -o "$lib\libncmawindow.so"
        if ($LASTEXITCODE) { throw "Native Vulkan window build failed for $abi" }
    }
    $id = 'org.ncma.m15.window'
    dotnet build "$test\Ncma.VulkanWindow.csproj" -c Release -m:4 --artifacts-path "$dest\build" --source $OfflineSource `
        -p:NuGetAudit=false -p:UseSharedCompilation=false "-p:WindowLibs=$dest\lib" "-p:AndroidSdkDirectory=$AndroidSdk" `
        "-p:JavaSdkDirectory=$JavaSdk" "-p:Aapt2ToolPath=$tools" "-p:_ApkDebugKeyStore=$key" -p:AndroidKeyStore=false > "$dest\build.log"
    if ($LASTEXITCODE) { Get-Content "$dest\build.log" -Tail 18; throw 'Android window build failed.' }
    $apk = "$dest\build\bin\Ncma.VulkanWindow\release\$id-Signed.apk"
    $sign = & "$tools\apksigner.bat" verify --print-certs $apk
    if ($LASTEXITCODE -or @($sign -match 'certificate SHA-256 digest:').Count -ne 1) { throw 'Window APK signature.' }
    $badging = & "$tools\aapt2.exe" dump badging $apk
    if ($LASTEXITCODE -or !$badging[0].StartsWith("package: name='$id' versionCode='1' ") -or
        ($badging -match 'uses-permission:') -or !($badging -match "^native-code: 'arm64-v8a' 'x86_64'")) {
        throw 'Unexpected package identity, Android permissions or ABI.'
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($apk)
    try {
        foreach ($abi in 'arm64-v8a','x86_64') {
            if (!$zip.GetEntry("lib/$abi/libncmawindow.so")) { throw "Missing window library for $abi" }
        }
        if ($zip.Entries.FullName -match '\.(keystore|pfx|pem|cs|cpp|vert|frag)$') { throw 'Unexpected APK content.' }
    } finally { $zip.Dispose() }
    [IO.File]::Copy($apk,"$dest\window.apk")
    Get-FileHash -LiteralPath "$dest\window.apk"
} finally {
    $env:TEMP,$env:TMP,$env:JAVA_HOME = $envBefore
}
