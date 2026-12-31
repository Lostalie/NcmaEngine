#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Console,
    [Parameter(Mandatory)][string]$Output
)
# Prepare a separate M12 fixture with visible content changes. No writes to the author's project.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $Console).FullName
$dest = [IO.Path]::GetFullPath($Output,$PWD.Path)
if ((Test-Path -LiteralPath $dest) -or $dest.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'Use a new directory outside the Console project.'
}
$expected = (Get-FileHash -LiteralPath "$PSScriptRoot\..\M12\Console.cs").Hash
if ((Get-FileHash -LiteralPath "$root\Scripts\Session.cs").Hash -cne $expected) { throw 'Expected the M12 Console sample.' }
$profile = 'Settings\BuildProfiles\Release.ncexport'
$hud = 'Assets\Harbor.ncmaui'
$release = Get-Content -LiteralPath "$root\$profile" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
$ui = Get-Content -LiteralPath "$root\$hud" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
if ($release.levels.Count -ne 2 -or $release.levels[0].id -cne 'console' -or $release.levels[1].id -cne 'title') {
    throw 'Unexpected source level order.'
}
$release.levels = @($release.levels[1],$release.levels[0])
$release.scenes = @($release.levels | ForEach-Object { $_.scene })
$amber = @($ui.elements | Where-Object { $_.name -ceq 'Detail 57' -or $_.action -ceq 'relay.amber' })
if ($amber.Count -ne 2) { throw 'Missing lamp or button.' }
foreach ($part in $amber) {
    $part.style.fill = [ordered]@{r=1;g=0.84;b=0.26;a=1}
}
$null = New-Item -ItemType Directory -Path $dest
foreach ($entry in 'Relay.ncmaproject','Main.ncmascene','Title.ncmascene','Assets','Scripts','Settings','Plugins') {
    Copy-Item -LiteralPath "$root\$entry" -Destination $dest -Recurse
}
$release | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath "$dest\$profile" -Encoding utf8NoBOM -NoNewline
$ui | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath "$dest\$hud" -Encoding utf8NoBOM -NoNewline
Write-Output "$dest\Relay.ncmaproject"
