$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
& git fetch origin master
if ($LASTEXITCODE) { throw 'Cannot fetch origin/master.' }
$changes = @(& git status --porcelain)
if ($LASTEXITCODE) { throw 'Cannot inspect local changes.' }
if ($changes.Count -gt 0) {
    $changes | ForEach-Object { Write-Output $_ }
    throw 'Local changes detected. Commit or safely preserve them before synchronizing.'
}
& git merge --ff-only origin/master
if ($LASTEXITCODE) { throw 'Cannot fast-forward to origin/master.' }
. (Join-Path $PSScriptRoot 'lib\Artifacts.ps1')
$version = Get-OverlayVersion $root
Write-Output "Local version synchronized: $version"