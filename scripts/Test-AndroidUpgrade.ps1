#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Previous,
    [Parameter(Mandatory)][string]$Next,
    [string]$AndroidSdk = $env:ANDROID_HOME,
    [string]$BuildTools = '35.0.0'
)
# Read-only package checks. The build receipts come from trusted local builds.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if ($BuildTools -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid Android build-tools version.' }
$tools = Join-Path $AndroidSdk "build-tools\$BuildTools"
function Read-NcmaAndroidBuild([string]$Folder) {
    $record = Get-Content -LiteralPath (Join-Path $Folder 'build.json') -Raw | ConvertFrom-Json
    $id = $record.target.ApplicationId
    $code = [int]$record.target.Version
    if ($record.schema -ne 1 -or !$record.developmentOnly -or $record.renderer -cne 'AndroidCanvas' -or
        $id -cnotmatch '^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$' -or $code -lt 1) {
        throw 'Expected a local Android 2D development build.'
    }
    $file = (Get-Item -LiteralPath (Join-Path $Folder "$id.apk")).FullName
    if ((Get-FileHash -LiteralPath $file).Hash -cne $record.apk) { throw "Changed APK $file" }
    $cert = & "$tools\apksigner.bat" verify --print-certs $file
    if ($LASTEXITCODE -ne 0 -or @($cert -match 'certificate SHA-256 digest:').Count -ne 1 -or
        $cert -notcontains "Signer #1 certificate SHA-256 digest: $($record.certificate)") {
        throw "Signing certificate mismatch $file"
    }
    $manifest = & "$tools\aapt2.exe" dump badging $file
    if ($LASTEXITCODE -ne 0 -or -not $manifest[0].StartsWith("package: name='$id' versionCode='$code' ")) {
        throw "Application identity mismatch $file"
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($file)
    try {
        $entry = $zip.GetEntry('assets/content.ncma')
        if (!$entry -or $entry.Length -gt 16777216) { throw 'Missing or oversized content.' }
        $stream = $entry.Open()
        $copy = [IO.MemoryStream]::new()
        try { $stream.CopyTo($copy); $bytes = $copy.ToArray() }
        finally { $stream.Dispose(); $copy.Dispose() }
        $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
        $game = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json
        if ($hash -cne $record.content -or $game.Project -cne $record.project -or $game.Slot -cne $record.slot -or
            $game.ApplicationId -cne $id -or $game.Version -ne $code -or $game.ProgressFormat -notin 1,2 -or
            $game.ProgressFormat -ne $record.target.ProgressFormat) { throw "Content mismatch $file" }
        return [pscustomobject]@{ record=$record; game=$game }
    } finally { $zip.Dispose() }
}
$a = Read-NcmaAndroidBuild $Previous
$b = Read-NcmaAndroidBuild $Next
if ($a.game.ApplicationId -cne $b.game.ApplicationId -or $a.record.certificate -cne $b.record.certificate -or
    $a.game.Project -cne $b.game.Project -or $a.game.Slot -cne $b.game.Slot) { throw 'Different app, signer, project or save slot.' }
if ($a.game.Version -ge $b.game.Version -or $a.game.ProgressFormat -gt $b.game.ProgressFormat) { throw 'Version must increase without a save format downgrade.' }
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
