#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ConsoleA,
    [Parameter(Mandatory)][string]$ConsoleD,
    [Parameter(Mandatory)][string]$GuardA,
    [Parameter(Mandatory)][string]$GuardB,
    [Parameter(Mandatory)][string]$ConsoleRun,
    [Parameter(Mandatory)][string]$GuardRun,
    [Parameter(Mandatory)][ValidatePattern('\.zip$')][string]$Destination,
    [string]$GuardCold,
    [string]$ConsoleWide,
    [string]$GuardWide,
    [string]$WindowsRoot,
    [string]$AndroidSdk=$env:ANDROID_HOME
)
# Local handoff only. Never copy staging trees, keystores, credentials or full device logs.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$output=[IO.Path]::GetFullPath($Destination,$PWD.Path)
if (Test-Path -LiteralPath $output) { throw 'Choose a new archive name.' }
$parent=(Get-Item -LiteralPath ([IO.Path]::GetDirectoryName($output))).FullName
$temp=Join-Path $parent ("kit-$([guid]::NewGuid().ToString('N')).partial")
& "$PSScriptRoot\Test-AndroidUpgrade.ps1" -Previous $ConsoleA -Next $ConsoleD -AndroidSdk $AndroidSdk -Sample Console
& "$PSScriptRoot\Test-AndroidUpgrade.ps1" -Previous $GuardA -Next $GuardB -AndroidSdk $AndroidSdk -Sample Guard

$console=Get-Content -LiteralPath "$ConsoleRun\result.json" -Raw | ConvertFrom-Json
$guard=Get-Content -LiteralPath "$GuardRun\result.json" -Raw | ConvertFrom-Json
foreach ($run in $console,$guard) {
    if ($run.result -cne 'PASS' -or $run.api -ne 35 -or $run.abi -cne 'x86_64' -or $run.pauses.Count -lt 1) {
        throw 'Expected completed local M15 emulator reports.'
    }
}
if ($console.project -ceq $guard.project -or $guard.emptyTitle -or
    $console.launches[-1].name -cne 'D-reopen' -or $guard.launches[-1].name -cne 'reopen' -or
    $guard.launches[0].apk -cne $guard.initial -or $guard.launches[-1].apk -cne $guard.final) {
    throw 'Only the two standard M15 project pairs are eligible.'
}
$files=[ordered]@{}
$digests=[ordered]@{}
$cold=$tail=$report=$reference=$null
if ([bool]$ConsoleWide -xor [bool]$GuardWide) { throw 'Select both wide reports together.' }
function Add-NcmaKitFile([string]$Name,[string]$Source,[string]$Expected='') {
    $file=Get-Item -LiteralPath $Source
    $hash=(Get-FileHash -LiteralPath $file.FullName).Hash
    if ($Expected -and $hash -cne $Expected) { throw "Evidence changed $Name" }
    $files.Add($Name,$file.FullName)
    $digests.Add($Name,$hash)
}
function Add-NcmaKitBuild([string]$Label,[string]$Path,[string]$App,[int]$Version,[string]$Hash,[string]$Project) {
    $build=Get-Content -LiteralPath "$Path\build.json" -Raw | ConvertFrom-Json
    $format=if ($Label -ceq 'Console-A') { 1 } else { 2 }
    if ($build.target.ApplicationId -cne $App -or $build.target.Version -ne $Version -or
        $build.target.ProgressFormat -ne $format -or $build.slot -cne 'game' -or
        $build.project -cne $Project -or $build.apk -cne $Hash -or
        ($Label -ceq 'Guard-B' -and $build.package -cne $guard.package)) {
        throw "The selected build differs from the tested APK for $Label."
    }
    Add-NcmaKitFile "$Label/$App.apk" "$Path\$App.apk" $Hash
    Add-NcmaKitFile "$Label/build.json" "$Path\build.json"
}
Add-NcmaKitBuild 'Console-A' $ConsoleA 'org.ncma.m15.relay' 1 $console.previous $console.project
Add-NcmaKitBuild 'Console-D' $ConsoleD 'org.ncma.m15.relay' 4 $console.next $console.project
Add-NcmaKitBuild 'Guard-A' $GuardA 'org.ncma.m15.guard' 1 $guard.initial $guard.project
Add-NcmaKitBuild 'Guard-B' $GuardB 'org.ncma.m15.guard' 2 $guard.final $guard.project
Add-Type -AssemblyName System.Drawing
foreach ($name in 'result.json','A-amber.png','D-continue.png','D-completed.png') {
    Add-NcmaKitFile "evidence/Console/$name" "$ConsoleRun\$name"
    if ($name -notin 'A-amber.png','D-continue.png') { continue }
    $expected=if ($name -ceq 'A-amber.png') { $console.before } else { $console.after }
    $image=[Drawing.Bitmap]::new($files["evidence/Console/$name"])
    try {
        $pixel=$image.GetPixel(240,461)
        if ($pixel.R -ne $expected.r -or $pixel.G -ne $expected.g -or $pixel.B -ne $expected.b) {
            throw "The Console screenshot does not match its recorded lamp color in $name."
        }
    } finally { $image.Dispose() }
}
Add-NcmaKitFile 'evidence/Guard/result.json' "$GuardRun\result.json"
foreach ($name in 'title','yard','amber','orbit','restored','continue','failed','retry','hit','complete') {
    $shot=@($guard.frames | Where-Object file -CEQ "$name.png")
    if ($shot.Length -ne 1) { throw "Missing Guard screenshot $name" }
    Add-NcmaKitFile "evidence/Guard/$name.png" "$GuardRun\$name.png" $shot[0].sha256
}
if ($guard.pacing) {
    . "$PSScriptRoot\AndroidPresentIntervals.ps1"
    $lines=@(Get-Content -LiteralPath "$GuardRun\pacing.log")
    $summary=Measure-NcmaPresentIntervals $lines
    foreach ($key in $summary.Keys) {
        if ($summary[$key] -ne $guard.pacing.$key) { throw "Present summary mismatch $key" }
    }
    if ($summary.windows -gt 1) {
        $tail=Measure-NcmaPresentIntervals ($lines | Select-Object -Skip 1) -FirstWindow 2
    }
    Add-NcmaKitFile 'evidence/Guard/pacing.log' "$GuardRun\pacing.log"
    $shot=$guard.frames | Where-Object file -CEQ 'steady.png'
    Add-NcmaKitFile 'evidence/Guard/steady.png' "$GuardRun\steady.png" $shot.sha256
}
if ($GuardCold) {
    $cold=Get-Content -LiteralPath "$GuardCold\result.json" -Raw | ConvertFrom-Json
    if ($cold.result -cne 'PASS' -or $cold.mode -cne 'launch' -or $cold.abi -cne $guard.abi -or
        $cold.api -ne $guard.api -or !($cold.launches.name -cmatch '^cold-') -or
        @($cold.launches | Where-Object apk -CNE $guard.final).Count) {
        throw 'Expected Guard B cold launches with the same tested APK.'
    }
    Add-NcmaKitFile 'evidence/Guard/cold-B.json' "$GuardCold\result.json"
}
function Test-NcmaKitRecovery($Run,[bool]$Scene) {
    if (!$Run.PSObject.Properties['recovery'] -or !$Run.recovery) { return $false }
    $r=$Run.recovery
    $id=if ($Scene) {'pid'} else {'process'}
    $slot=if ($Scene) {'yard/amber'} else {'console/amber'}
    $phase=if ($Scene) {'recovered'} else {'D-recovered'}
    if ($r.checkpoint -cne $slot -or $r.reason -cne 'KILL BACKGROUND' -or $r.vulkan -ne $Scene -or
        $r.pausedTick -ne $r.resumedTick -or $r.backgroundTick -le $r.resumedTick -or
        $r.before -eq $r.after -or $r.before -notmatch '^\d+$' -or $r.after -notmatch '^\d+$' -or
        $Run.launches.Count -lt 3 -or $Run.launches[-3].$id -ne $r.before -or
        $Run.launches[-2].$id -ne $r.after -or $Run.launches[-2].name -cne $phase) {
        throw "Inconsistent screen and process recovery record for $slot."
    }
    return $true
}
function Assert-NcmaWideConsole([string]$Name,[string]$Path,$Expected) {
    $image=[Drawing.Bitmap]::new($Path)
    try {
        $width=if ($Name -ceq 'D-wide') {2400} else {1920}
        if ($image.Height -ne 1080 -or $image.Width -ne $width) {throw "Wrong size for $Name."}
        if ($Name -clike '*-volume') {
            if ($image.GetPixel(480,469).G -lt 200 -or $image.GetPixel(511,454).G -lt 200 -or
                $image.GetPixel(542,469).G -gt 95) {throw "Unexpected volume thumb position in $Name."}
        } else {
            $color=$image.GetPixel((240+($width-1920)/2),461)
            if ($color.R -ne $Expected.r -or $color.G -ne $Expected.g -or $color.B -ne $Expected.b) {
                throw "Unexpected gold lamp in $Name."
            }
        }
    } finally { $image.Dispose() }
}
$recovery=$false
if ($ConsoleWide) {
    $cw=Get-Content -LiteralPath "$ConsoleWide\result.json" -Raw | ConvertFrom-Json
    $gw=Get-Content -LiteralPath "$GuardWide\result.json" -Raw | ConvertFrom-Json
    if (!$cw.wide -or !$gw.wide -or $gw.emptyTitle -or $cw.result -cne 'PASS' -or $gw.result -cne 'PASS' -or
        $cw.api -ne 35 -or $gw.api -ne 35 -or $cw.abi -cne 'x86_64' -or $gw.abi -cne 'x86_64' -or
        $cw.launches[-1].name -cne 'D-reopen' -or $gw.launches[-1].name -cne 'reopen' -or
        $cw.project -cne $console.project -or $gw.project -cne $guard.project -or
        $cw.previous -cne $console.previous -or $cw.next -cne $console.next -or
        $gw.initial -cne $guard.initial -or $gw.final -cne $guard.final) { throw 'Mismatched wide runs.' }
    $consoleRecovered=Test-NcmaKitRecovery $cw $false
    $guardRecovered=Test-NcmaKitRecovery $gw $true
    $recovery=$consoleRecovered -and $guardRecovered
    Add-NcmaKitFile 'evidence/Wide/Console.json' "$ConsoleWide\result.json"
    Add-NcmaKitFile 'evidence/Wide/Guard.json' "$GuardWide\result.json"
    foreach ($name in 'A-volume','D-volume','D-wide','D-normal') {
        Add-NcmaKitFile "evidence/Wide/$name.png" "$ConsoleWide\$name.png"
        Assert-NcmaWideConsole $name $files["evidence/Wide/$name.png"] $cw.after
    }
    foreach ($name in 'hit-wide','hit') {
        $shot=@($gw.frames | Where-Object file -CEQ "$name.png")
        if ($shot.Length -ne 1) { throw "Missing wide test screenshot $name" }
        Add-NcmaKitFile "evidence/Wide/$name.png" "$GuardWide\$name.png" $shot[0].sha256
    }
}
if ($WindowsRoot) {
    $reference=& "$PSScriptRoot\..\tests\M15\Test-AndroidReference.ps1" -WindowsRoot $WindowsRoot `
        -ConsoleRun $ConsoleRun -GuardRun $GuardRun
    foreach ($item in @('Console/A-amber',$reference.console.a),@('Console/D-continue',$reference.console.d),
        @('Guard/amber',$reference.guard.a),@('Guard/continue',$reference.guard.b)) {
        if ($digests["evidence/$($item[0]).png"] -cne $item[1].android) { throw 'Changed comparison image.' }
    }
    Add-NcmaKitFile 'evidence/Windows/Console.bmp' "$WindowsRoot\Console\route-0\retry-signal.bmp" $reference.console.a.reference
    Add-NcmaKitFile 'evidence/Windows/Guard-A.bmp' "$WindowsRoot\Guard\route-0\retry-checkpoint.bmp" $reference.guard.a.reference
    Add-NcmaKitFile 'evidence/Windows/Guard-B.bmp' "$WindowsRoot\Guard\route-0\continue-respawn.bmp" $reference.guard.b.reference
}
if ($guard.pacing -and $console.memory.Count -gt 1) {
    . "$PSScriptRoot\AndroidKitReport.ps1"
    $report=Get-NcmaAndroidKitReport $console $guard $cold $tail ([bool]$ConsoleWide) $reference $recovery
    if ($report -match '@[A-Za-z0-9]+@') { throw 'Incomplete Android report.' }
}
foreach ($script in 'Test-AndroidConsole','Test-AndroidGuard','Test-AndroidUpgrade','AndroidProbe',
    'AndroidBuildReceipt','AndroidPresentIntervals') {
    Add-NcmaKitFile "scripts/$script.ps1" "$PSScriptRoot\$script.ps1"
}
Add-NcmaKitFile 'README.md' "$PSScriptRoot\..\docs\M15_ANDROID_KIT.md"
function Add-NcmaKitText([string]$Name,[string]$Value) {
    $bytes=[Text.Encoding]::UTF8.GetBytes($Value)
    $writer=$archive.CreateEntry($Name).Open()
    try { $writer.Write($bytes) } finally { $writer.Dispose() }
    $digests.Add($Name,[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes)))
}
$archive=[IO.Compression.ZipFile]::Open($temp,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($name in $files.Keys) {
        $null=[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$files[$name],$name)
    }
    if ($reference) { Add-NcmaKitText 'evidence/Windows/result.json' ($reference | ConvertTo-Json -Depth 10) }
    if ($report) { Add-NcmaKitText 'index.html' $report }
    $index=($digests.Keys | ForEach-Object { "$($digests[$_])  $_" }) -join "`n"
    Add-NcmaKitText 'SHA256SUMS.txt' ($index+"`n")
} finally { $archive.Dispose() }
$archive=[IO.Compression.ZipFile]::OpenRead($temp)
try {
    if ($archive.Entries.Count -ne $digests.Count) { throw 'Unexpected archive contents.' }
    foreach ($name in $digests.Keys) {
        $stream=$archive.GetEntry($name).Open()
        try { $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream)) }
        finally { $stream.Dispose() }
        if ($hash -cne $digests[$name]) { throw "Invalid archive entry $name" }
    }
} finally { $archive.Dispose() }
[IO.File]::Move($temp,$output)
[ordered]@{file=$output;bytes=(Get-Item -LiteralPath $output).Length;sha256=(Get-FileHash -LiteralPath $output).Hash;
    entries=$digests.Count} | ConvertTo-Json
