param([ValidateSet('patch','minor','major')][string]$Part = 'patch')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'lib\Artifacts.ps1')
$oldVersion = Get-OverlayVersion $root
$version = Get-NextOverlayVersion $oldVersion $Part
$projectPath = Join-Path $root 'src\RainOverlay.App\RainOverlay.App.csproj'
$manifestPath = Join-Path $root 'src\RainOverlay.App\app.manifest'
$project = [IO.File]::ReadAllText($projectPath)
$manifest = [IO.File]::ReadAllText($manifestPath)
$newProject = $project.Replace("<Version>$oldVersion</Version>", "<Version>$version</Version>")
$newManifest = [regex]::Replace($manifest, '(<assemblyIdentity version=")[^"]+', ('${1}' + $version + '.0'))
if ($newProject -eq $project -or $newManifest -eq $manifest) { throw 'Version fields missing; no files changed' }
[IO.File]::WriteAllText($projectPath, $newProject, (New-Object Text.UTF8Encoding($false)))
[IO.File]::WriteAllText($manifestPath, $newManifest, (New-Object Text.UTF8Encoding($false)))
[IO.File]::WriteAllText((Join-Path $root 'version.conf'), "$version
", (New-Object Text.UTF8Encoding($false)))
Write-Output "Version: $oldVersion -> $version. Commit changes before building."
