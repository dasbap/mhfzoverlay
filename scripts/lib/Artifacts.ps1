function Get-OverlayVersion([string]$Root) {
    $version = [IO.File]::ReadAllText((Join-Path $Root 'version.conf')).Trim()
    [xml]$project = Get-Content -LiteralPath (Join-Path $Root 'src\RainOverlay.App\RainOverlay.App.csproj') -Raw
    if ($version -notmatch '^\d+\.\d+\.\d+$' -or [string]$project.Project.PropertyGroup.Version -ne $version) { throw 'version.conf and project version are invalid or inconsistent.' }
    return $version
}

function Assert-VersionConfigSynced([string]$Root) {
    & git -C $Root fetch origin master --quiet
    if ($LASTEXITCODE) { throw 'Cannot fetch origin/master; refusing a local build.' }
    $remotePath = (& git -C $Root ls-tree --name-only origin/master -- version.conf) -join ''
    if ($remotePath -ne 'version.conf') { throw 'origin/master has no version.conf; refusing a local build.' }
    $remote = (& git -C $Root show origin/master:version.conf) -join "`n"
    $local = [IO.File]::ReadAllText((Join-Path $Root 'version.conf')).Trim()
    if ($local -cne $remote.Trim()) { throw "Local version.conf ($local) differs from origin/master ($remote). Synchronize before building." }
}
function Get-NextOverlayVersion([string]$Version, [string]$Part) {
    if ($Version -notmatch '^(\d+)\.(\d+)\.(\d+)$') { throw 'Automatic bump requires a stable major.minor.patch version' }
    $major = [int]$Matches[1]; $minor = [int]$Matches[2]; $patch = [int]$Matches[3]
    switch ($Part) {
        'major' { return "$($major + 1).0.0" }
        'minor' { return "$major.$($minor + 1).0" }
        'patch' { return "$major.$minor.$($patch + 1)" }
        default { throw 'Unknown version part' }
    }
}

function Assert-ArtifactPath([string]$Root, [string]$Path) {
    $basePath = [IO.Path]::GetFullPath($Root).TrimEnd('\') + '\'
    $fullPath = [IO.Path]::GetFullPath($Path)
    if (!$fullPath.StartsWith($basePath, [StringComparison]::OrdinalIgnoreCase)) { throw 'Artifact path must stay in this workspace' }
    return $fullPath
}

function Assert-NewArtifact([string]$Path) {
    if (Test-Path -LiteralPath $Path) { throw "Version already exists; refusing to overwrite: $Path. Bump the version first." }
}

function Write-ArtifactJson([string]$Path, $Value) {
    [IO.File]::WriteAllText($Path, ($Value | ConvertTo-Json -Depth 8) + [Environment]::NewLine, (New-Object Text.UTF8Encoding($false)))
}

function Write-SourceSnapshot([string]$Root, [string]$Destination) {
    Add-Type -AssemblyName System.IO.Compression
    $files = & git -C $Root ls-files --cached --others --exclude-standard
    if ($LASTEXITCODE) { throw 'Cannot enumerate repository sources' }
    $stream = [IO.File]::Open($Destination, [IO.FileMode]::CreateNew)
    $zip = New-Object IO.Compression.ZipArchive($stream, [IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($relative in $files) {
            $source = Assert-ArtifactPath $Root (Join-Path $Root $relative)
            if (!(Test-Path -LiteralPath $source -PathType Leaf)) { continue }
            $entry = $zip.CreateEntry($relative.Replace('\', '/'), [IO.Compression.CompressionLevel]::Optimal)
            $target = $entry.Open()
            $inputFile = [IO.File]::OpenRead($source)
            try { $inputFile.CopyTo($target) } finally { $inputFile.Dispose(); $target.Dispose() }
        }
    } finally { $zip.Dispose(); $stream.Dispose() }
}

function Get-SourceFingerprint([string]$Root) {
    $files = & git -C $Root ls-files --cached --others --exclude-standard
    if ($LASTEXITCODE) { throw 'Cannot enumerate repository sources' }
    $inventory = foreach ($relative in ($files | Sort-Object)) {
        $source = Assert-ArtifactPath $Root (Join-Path $Root $relative)
        if (Test-Path -LiteralPath $source -PathType Leaf) { "${relative}:$((Get-FileHash -LiteralPath $source).Hash)" }
    }
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return [BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes(($inventory -join "`n")))).Replace('-', '') }
    finally { $sha.Dispose() }
}

function Move-ArtifactIntoArchive([string]$Root, [string]$Staging, [string]$Destination) {
    # Both absolute targets checked immediately before this directory move.
    $source = Assert-ArtifactPath $Root $Staging
    $target = Assert-ArtifactPath $Root $Destination
    Assert-NewArtifact $target
    [IO.Directory]::CreateDirectory((Split-Path $target -Parent)) | Out-Null
    [IO.Directory]::Move($source, $target)
}
