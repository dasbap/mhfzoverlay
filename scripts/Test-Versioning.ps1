$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'lib\Artifacts.ps1')
$script:checks = 0
function Check($Actual, $Expected) {
    if ($Actual -ne $Expected) { throw "Expected '$Expected', got '$Actual'" }
    $script:checks++
}
function Must-Throw([scriptblock]$Action) {
    $failed = $false
    try { & $Action | Out-Null } catch { $failed = $true }
    if (!$failed) { throw 'Operation should have been rejected' }
    $script:checks++
}
Check (Get-NextOverlayVersion '0.1.2' 'patch') '0.1.3'
Check (Get-NextOverlayVersion '0.9.9' 'minor') '0.10.0'
Check (Get-NextOverlayVersion '1.9.9' 'major') '2.0.0'
Must-Throw { Get-NextOverlayVersion '1.0.0-dev' 'patch' }
Must-Throw { Assert-ArtifactPath $root 'C:\save\perso\mhfz-overlay\artifacts' }
Must-Throw { Assert-ArtifactPath $root (Join-Path $root '..\outside') }
$temporary = Join-Path $root ('.tools\versioning-tests\' + [guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($temporary) | Out-Null
$stage = Join-Path $temporary 'stage'
[IO.Directory]::CreateDirectory($stage) | Out-Null
[IO.File]::WriteAllText((Join-Path $stage 'sentinel.txt'), 'preserve')
$destination = Join-Path $temporary 'archive'
Move-ArtifactIntoArchive $root $stage $destination
Check ([IO.File]::ReadAllText((Join-Path $destination 'sentinel.txt'))) 'preserve'
Must-Throw { Assert-NewArtifact $destination }
Must-Throw { Move-ArtifactIntoArchive $root $destination $destination }
Check ([IO.File]::ReadAllText((Join-Path $destination 'sentinel.txt'))) 'preserve'
$json = Join-Path $temporary 'build.json'
Write-ArtifactJson $json @{ Version = '1.2.3'; Commit = $null; Dirty = $false }
Check ((Get-Content -LiteralPath $json -Raw | ConvertFrom-Json).Version) '1.2.3'
$before = Get-SourceFingerprint $root
$zip = Join-Path $temporary 'sources.zip'
Write-SourceSnapshot $root $zip
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    Check ($archive.Entries.FullName -contains 'src/RainOverlay.App/Settings.cs') $true
    Check (@($archive.Entries | Where-Object { $_.FullName -match '^(\.git|\.tools|artifacts)/' }).Count) 0
} finally { $archive.Dispose() }
Check (Get-SourceFingerprint $root) $before
Write-Output "$script:checks versioning checks passed. No application launched."
