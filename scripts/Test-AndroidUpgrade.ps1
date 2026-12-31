#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Previous,
    [Parameter(Mandatory)][string]$Next,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [string]$BuildTools = '35.0.0',
    [ValidateSet('Console','Guard')][string]$Sample
)
# Read-only package checks. The build receipts come from trusted local builds.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($BuildTools -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid Android build-tools version.' }
$tools = Join-Path $AndroidSdk "build-tools\$BuildTools"
. "$PSScriptRoot\AndroidBuildReceipt.ps1"
$a = Read-NcmaAndroidBuild $Previous
$b = Read-NcmaAndroidBuild $Next
if ($a.record.renderer -cne $b.record.renderer -or $a.game.ApplicationId -cne $b.game.ApplicationId -or $a.record.certificate -cne $b.record.certificate -or
    $a.game.Project -cne $b.game.Project -or $a.game.Slot -cne $b.game.Slot) { throw 'Different renderer, app, signer, project or save slot.' }
if ($a.game.Version -ge $b.game.Version -or $a.game.ProgressFormat -gt $b.game.ProgressFormat) { throw 'Version must increase without a save format downgrade.' }
if ($Sample) {
    Assert-NcmaAndroidSample $a.game $Sample
    Assert-NcmaAndroidSample $b.game $Sample
}
foreach ($level in $a.game.Levels) {
    if ($level.Id -ceq $a.game.Entry) { continue }
    $match = @($b.game.Levels | Where-Object { $_.Id -ceq $level.Id -or $_.Aliases -ccontains $level.Id })
    if ($match.Count -ne 1 -or $match[0].Id -ceq $b.game.Entry) { throw "Missing or ambiguous level $($level.Id)" }
    foreach ($point in $level.Points) {
        $resolved = @($match[0].Points | Where-Object { $_.Id -ceq $point.Id -or $_.Aliases -ccontains $point.Id })
        if ($resolved.Count -ne 1) { throw "Missing or ambiguous checkpoint $($level.Id)/$($point.Id)" }
    }
}
Write-Output "Package compatibility passed for $($a.game.ApplicationId) v$($a.game.Version) -> v$($b.game.Version). Run an in-game save and resume test separately."
