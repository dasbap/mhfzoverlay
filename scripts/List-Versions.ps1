param([switch]$Verify)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$archive = Join-Path $root 'artifacts\versions'
if (!(Test-Path -LiteralPath $archive)) { Write-Output 'No local versions archived.'; exit }
$rows = foreach ($file in Get-ChildItem -LiteralPath $archive -Recurse -Filter 'build.json') {
    $manifest = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    $binary = Join-Path $file.DirectoryName $manifest.Executable.File
    $verified = 'not checked'
    if ($Verify) {
        if (!(Test-Path -LiteralPath $binary) -or
            (Get-FileHash -LiteralPath $binary).Hash -ne $manifest.Executable.Sha256) { throw "Binary hash mismatch: $binary" }
        if ($manifest.SourceSnapshot -and
            (Get-FileHash -LiteralPath (Join-Path $file.DirectoryName $manifest.SourceSnapshot.File)).Hash -ne $manifest.SourceSnapshot.Sha256) {
            throw "Source archive hash mismatch: $($manifest.Version)"
        }
        $verified = 'OK'
    }
    [pscustomobject]@{
        Version = $manifest.Version
        Source = if ($manifest.HistoricalImport) { 'historical / uncertain' } else { $manifest.Commit.Substring(0, 8) + $(if ($manifest.Dirty) { ' dirty' }) }
        Hash = $verified
        Folder = $file.DirectoryName
    }
}
$rows | Sort-Object { [version]($_.Version -replace '-.*$', '') } | Format-Table -AutoSize
