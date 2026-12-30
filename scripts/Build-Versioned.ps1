param(
    [ValidateSet('interactive','auto','patch','minor','major')][string]$VersionPart = 'interactive',
    [string]$Dotnet = '',
    [switch]$AllowDirty
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
. (Join-Path $PSScriptRoot 'lib\Artifacts.ps1')

if (!$Dotnet) {
    $localDotnet = Join-Path $root '.tools\sdk10\dotnet.exe'
    $Dotnet = if (Test-Path -LiteralPath $localDotnet) { $localDotnet } else { 'dotnet' }
}

$oldVersion = Get-OverlayVersion $root
$changes = @(& git status --porcelain)
if ($LASTEXITCODE) { throw 'Cannot inspect source state' }
if ($changes.Count -gt 0 -and !$AllowDirty) {
    $changes | ForEach-Object { Write-Output $_ }
    throw 'Modifications locales détectées. Committez-les ou utilisez -AllowDirty.'
}

if ($VersionPart -eq 'interactive') {
    Write-Output "Version actuelle : $oldVersion"
    Write-Output '1. Petite  : patch'
    Write-Output '2. Moyenne : minor'
    Write-Output '3. Grande  : major'
    Write-Output '4. Auto    : petite mise à jour'
    $choice = Read-Host 'Choix [1-4, défaut 4]'
    $VersionPart = switch ($choice) {
        '1' { 'patch' }
        '2' { 'minor' }
        '3' { 'major' }
        default { 'auto' }
    }
}
if ($VersionPart -eq 'auto') { $VersionPart = 'patch' }

& (Join-Path $PSScriptRoot 'Bump-Version.ps1') -Part $VersionPart
if ($LASTEXITCODE) { throw 'Version update failed' }
$newVersion = Get-OverlayVersion $root
Write-Output "Version : $oldVersion -> $newVersion"

$buildArgs = @{ Dotnet = $Dotnet; AllowDirty = $true }
& (Join-Path $PSScriptRoot 'Build.ps1') @buildArgs
if ($LASTEXITCODE) { throw 'Build failed' }