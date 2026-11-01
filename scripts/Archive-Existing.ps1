$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
. (Join-Path $PSScriptRoot 'lib\Artifacts.ps1')
foreach ($folder in @('win-x86','win-x86-ui','win-x86-floating')) {
    $origin = Join-Path $root "artifacts\$folder"
    $binary = Join-Path $origin 'RainOverlay.exe'
    if (!(Test-Path -LiteralPath $binary)) { continue }
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo($binary)
    $version = $info.ProductVersion.Split('+')[0]
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Unexpected legacy version: $version" }
    $destination = Assert-ArtifactPath $root (Join-Path $root "artifacts\versions\$version\win-x86")
    $hash = (Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash
    if (Test-Path -LiteralPath $destination) {
        $existing = Join-Path $destination 'RainOverlay.exe'
        if (!(Test-Path -LiteralPath $existing) -or (Get-FileHash -LiteralPath $existing).Hash -ne $hash) {
            throw "Different binary already archived for $version; nothing overwritten"
        }
        Write-Output "Already archived: $version"; continue
    }
    $stage = Assert-ArtifactPath $root (Join-Path $root ('.tools\artifact-import\' + [guid]::NewGuid().ToString('N')))
    [IO.Directory]::CreateDirectory($stage) | Out-Null
    Get-ChildItem -LiteralPath $origin -Force | Copy-Item -Destination $stage -Recurse
    $embeddedRevision = if ($info.ProductVersion -match '\+([0-9a-f]{40})') { $Matches[1] } else { $null }
    Write-ArtifactJson (Join-Path $stage 'build.json') ([ordered]@{
        SchemaVersion = 1; Version = $version; Runtime = 'win-x86'; HistoricalImport = $true
        Origin = "artifacts/$folder"; ArchivedAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
        EmbeddedProductVersion = $info.ProductVersion; EmbeddedRevision = $embeddedRevision
        Commit = $null; Dirty = $null; SourceSnapshot = $null; Tests = $null
        Provenance = 'Exact source state unknown; embedded revision can predate uncommitted changes.'
        Executable = @{ File = 'RainOverlay.exe'; Sha256 = $hash; Bytes = (Get-Item -LiteralPath $binary).Length }
    })
    Move-ArtifactIntoArchive $root $stage $destination
    Write-Output "Archived $version -> $destination"
}
