#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$WindowsRoot,
    [Parameter(Mandatory)][string]$ConsoleRun,
    [Parameter(Mandatory)][string]$GuardRun,
    [string]$Output
)
# The M12 sample's fixed-camera landmarks are a layout regression check. Do not
# use this as a general perceptual equivalence test for different renderers.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
if ($Output -and (Test-Path -LiteralPath $Output)) { throw 'Choose a new comparison report.' }
$console=Get-Content -LiteralPath "$ConsoleRun\result.json" -Raw | ConvertFrom-Json
$guard=Get-Content -LiteralPath "$GuardRun\result.json" -Raw | ConvertFrom-Json
$scale=1032.0/540
$left=(1920-960*$scale)/2
$tolerance=25
function Get-NcmaDesktopCase([string]$Game,$Device) {
    $root="$WindowsRoot\$Game"
    $case=Get-Content -LiteralPath "$root\case.json" -Raw | ConvertFrom-Json
    $runtime=Get-Content -LiteralPath "$root\Portable\game.runtime.json" -Raw | ConvertFrom-Json
    if ($Device.result -cne 'PASS' -or $case.Project -cne $Device.project -or
        $runtime.identity.projectId -cne $Device.project) { throw "Project mismatch for $Game." }
    foreach ($mode in 'retry','continue') {
        $run=Get-Content -LiteralPath "$root\route-0\$mode-frames.json" -Raw | ConvertFrom-Json
        if ($run.PlanHash -cne $runtime.identity.planHash -or $case.Identity -cne $run.Identity -or
            $run.Graphics.Actual -cne 'Direct3D11') { throw "Unexpected Windows replay for $Game." }
    }
    return $case
}
function Open-NcmaSample([string]$Path,[bool]$Android) {
    $image=[Drawing.Bitmap]::new((Get-Item -LiteralPath $Path).FullName)
    if ($image.Width -ne ($Android ? 1920 : 960) -or $image.Height -ne ($Android ? 1080 : 540)) {
        $image.Dispose()
        throw "Unexpected sample size $Path"
    }
    return $image
}
function Compare-NcmaConsoleFrame([string]$Mobile,[bool]$New) {
    $desktop="$WindowsRoot\Console\route-0\retry-signal.bmp"
    $a=Open-NcmaSample $desktop $false
    try {
        $b=Open-NcmaSample $Mobile $true
        try {
            # Solid lamp faces, button interiors, panels, background and pause.
            $points=@(@(99,237),@(388,237),@(677,237),@(277,310),@(559,310),@(853,310),
                @(871,409),@(280,200),@(570,200),@(865,200),@(25,120),@(888,58))
            foreach ($p in $points) {
                $x,$y=$p
                $ref=$a.GetPixel($x,$y)
                $got=$b.GetPixel([int]($left+($x+.5)*$scale),[int](($y+.5)*$scale))
                if ($New -and $x -in 99,277) { $ref=[Drawing.Color]::FromArgb(255,214,66) }
                if ([Math]::Abs($ref.R-$got.R) -gt 3 -or [Math]::Abs($ref.G-$got.G) -gt 3 -or
                    [Math]::Abs($ref.B-$got.B) -gt 3) { throw "Unexpected Console color at $x,$y." }
            }
            # Skip the platform-specific shortcut/status strip. Keep fonts, edges
            # and the D edition's intentional color changes in the grid score.
            $samples=$similar=0
            for ($y=2;$y -lt 480;$y+=4) {
                for ($x=2;$x -lt 960;$x+=4) {
                    $a1=$a.GetPixel($x,$y)
                    $b1=$b.GetPixel([int]($left+($x+.5)*$scale-.5),[int](($y+.5)*$scale-.5))
                    $samples++
                    if ([Math]::Abs($a1.R-$b1.R) -le 6 -and [Math]::Abs($a1.G-$b1.G) -le 6 -and
                        [Math]::Abs($a1.B-$b1.B) -le 6) { $similar++ }
                }
            }
            if ($similar/$samples -lt .95) { throw "Console layout mismatch $similar/$samples." }
            return [ordered]@{reference=(Get-FileHash -LiteralPath $desktop).Hash;android=(Get-FileHash -LiteralPath $Mobile).Hash;
                solids=$points.Count;samples=$samples;similar=$similar;fraction=$similar/$samples}
        } finally { $b.Dispose() }
    } finally { $a.Dispose() }
}
function Get-NcmaLandmark($Image,[bool]$Android,[string]$Color,[int]$X0,[int]$X1,[int]$Y0,[int]$Y1) {
    $count=$sumX=$sumY=0
    for ($y=$Y0;$y -lt $Y1;$y+=2) {
        for ($x=$X0;$x -lt $X1;$x+=2) {
            $p=if ($Android) { $Image.GetPixel([int]($left+($x+.5)*$scale-.5),[int](($y+.5)*$scale-.5)) }
                else { $Image.GetPixel($x,$y) }
            $hit=switch ($Color) {
                'amber' { $p.R -gt 150 -and $p.G -gt 90 -and $p.R -gt $p.G+15 -and $p.G -gt $p.B+30 }
                'mint' { $p.G -gt 150 -and $p.B -gt 120 -and $p.G -gt $p.R+40 -and $p.B -gt $p.R+32 -and [Math]::Abs($p.G-$p.B) -lt 55 }
                'cyan' { $p.G -gt $p.R+30 -and $p.B -gt $p.R+35 -and $p.B-$p.G -lt 35 }
                'blue' { $p.B -gt $p.G+35 -and $p.B -gt $p.R+60 }
            }
            if ($hit) { $count++; $sumX+=$x; $sumY+=$y }
        }
    }
    if ($count -lt 160) { throw "Missing landmark $Color ($count samples)." }
    return [ordered]@{color=$Color;n=$count;x=$sumX/$count;y=$sumY/$count}
}
function Compare-NcmaGuardFrame([string]$Desktop,[string]$Mobile,[string]$HeroColor) {
    $file=Join-Path $GuardRun $Mobile
    $hash=(Get-FileHash -LiteralPath $file).Hash
    $entry=@($guard.frames | Where-Object file -CEQ $Mobile)
    if ($entry.Count -ne 1 -or $hash -cne $entry[0].sha256) { throw "Changed Guard capture $Mobile." }
    $a=Open-NcmaSample $Desktop $false
    try {
        $b=Open-NcmaSample $file $true
        try {
            $marks=foreach ($box in @('amber',300,430,118,234),@('mint',530,675,118,234),@('cyan',438,524,212,352)) {
                $tone,$x0,$x1,$y0,$y1=$box
                $expected=Get-NcmaLandmark $a $false $tone $x0 $x1 $y0 $y1
                $actual=Get-NcmaLandmark $b $true ($tone -eq 'cyan' ? $HeroColor : $tone) $x0 $x1 $y0 $y1
                $distance=[Math]::Sqrt([Math]::Pow($expected.x-$actual.x,2)+[Math]::Pow($expected.y-$actual.y,2))
                if ($distance -gt $tolerance) { throw "Guard $tone moved by $distance logical pixels." }
                [ordered]@{windows=$expected;mobile=$actual;distance=$distance}
            }
            return [ordered]@{reference=(Get-FileHash -LiteralPath $Desktop).Hash;android=$hash;landmarks=$marks}
        } finally { $b.Dispose() }
    } finally { $a.Dispose() }
}
$flat=Get-NcmaDesktopCase 'Console' $console
$yard=Get-NcmaDesktopCase 'Guard' $guard
$report=[ordered]@{
    result='PASS';backend='Direct3D11';width=960;height=540;maxLandmarkDistance=$tolerance
    console=[ordered]@{project=$flat.Project;identity=$flat.Identity;previous=$console.previous;next=$console.next
        a=Compare-NcmaConsoleFrame "$ConsoleRun\A-amber.png" $false
        d=Compare-NcmaConsoleFrame "$ConsoleRun\D-continue.png" $true}
    guard=[ordered]@{project=$yard.Project;identity=$yard.Identity;initial=$guard.initial;final=$guard.final
        a=Compare-NcmaGuardFrame "$WindowsRoot\Guard\route-0\retry-checkpoint.bmp" 'amber.png' 'cyan'
        b=Compare-NcmaGuardFrame "$WindowsRoot\Guard\route-0\continue-respawn.bmp" 'continue.png' 'blue'}
}
if (!$Output) { return $report }
$report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $Output -Encoding utf8NoBOM
Write-Output "PASS Windows DX11, Android Canvas and Vulkan sample comparison. $Output"
