#requires -Version 7.2
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$shell = Join-Path $PSHOME 'pwsh.exe'
$file = Join-Path $repo 'out\mg1\toolchain.json'
$hash = (Get-FileHash -LiteralPath $shell -Algorithm SHA256).Hash
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $file) | Out-Null
@{PowerShell=$shell;Sha256=$hash} | ConvertTo-Json | Set-Content -LiteralPath $file -Encoding utf8NoBOM
Write-Output "MG.1 local PowerShell: $shell"
