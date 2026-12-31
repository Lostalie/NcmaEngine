#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Guard,
    [Parameter(Mandatory)][string]$Output,
    [switch]$EmptyTitle
)
# A visible material change on both the skinned guard and the static lane markers.
# Reorder levels to ensure a saved checkpoint is looked up by stable id.
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = (Get-Item -LiteralPath $Guard).FullName
$dest = [IO.Path]::GetFullPath($Output,$PWD.Path)
if ((Test-Path -LiteralPath $dest) -or $dest.StartsWith($root+'\',[StringComparison]::OrdinalIgnoreCase)) {
    throw 'Use a new directory outside the Guard project.'
}
if ((Get-FileHash "$root\Scripts\Session.cs").Hash -cne (Get-FileHash "$PSScriptRoot\..\M12\Guard.cs").Hash) {
    throw 'Expected the M12 Guard sample.'
}
$profile = 'Settings\BuildProfiles\Release.ncexport'
$material = 'Assets\Ceramic.ncmaterial'
$release = Get-Content -LiteralPath "$root\$profile" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
$ceramic = Get-Content -LiteralPath "$root\$material" -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
if ($release.levels.Count -ne 2 -or $release.levels[0].id -cne 'yard' -or $release.levels[1].id -cne 'title' -or
    $release.levels[0].checkpoints[0].id -cne 'amber') { throw 'Unexpected Guard level order.' }
$release.levels = @($release.levels[1],$release.levels[0])
$release.scenes = @($release.levels | ForEach-Object { $_.scene })
$ceramic.baseColor = [ordered]@{r=0.105;g=0.275;b=0.98;a=1}
$null = New-Item -ItemType Directory -Path $dest
foreach ($entry in 'Relay.ncmaproject','Main.ncmascene','Title.ncmascene','Assets','Scripts','Settings','Plugins') {
    Copy-Item -LiteralPath "$root\$entry" -Destination $dest -Recurse
}
$release | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath "$dest\$profile" -Encoding utf8NoBOM -NoNewline
$ceramic | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath "$dest\$material" -Encoding utf8NoBOM -NoNewline
if ($EmptyTitle) {
    # Preserve all mesh references and assets. Cull them only in the title camera.
    $file="$dest\Title.ncmascene"
    $scene=Get-Content -LiteralPath $file -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
    $view=@($scene.objects.components | Where-Object typeId -CEQ 'ncma.render.camera')
    if ($view.Length -ne 1) { throw 'Expected one title camera.' }
    $view[0].data.layerMask=0
    $scene | ConvertTo-Json -Depth 32 -Compress | Set-Content -LiteralPath $file -Encoding utf8NoBOM -NoNewline
}
Write-Output "$dest\Relay.ncmaproject"
