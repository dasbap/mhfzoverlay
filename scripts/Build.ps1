param([string]$Dotnet = 'dotnet', [string]$Output = '', [switch]$AllowDirty, [switch]$SkipRemoteVersionCheck, [switch]$ReleaseBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
. (Join-Path $PSScriptRoot 'lib\Artifacts.ps1')
$version = Get-OverlayVersion $root
if (!$SkipRemoteVersionCheck) { Assert-VersionConfigSynced $root }
if (!$Output) { $Output = "artifacts\versions\$version\win-x86" }
$candidate = if ([IO.Path]::IsPathRooted($Output)) { $Output } else { Join-Path $root $Output }
$outputPath = Assert-ArtifactPath (Join-Path $root 'artifacts') $candidate
Assert-NewArtifact $outputPath
$commit = (& git rev-parse HEAD).Trim()
if ($LASTEXITCODE) { throw 'Cannot identify source commit' }
$changes = & git status --porcelain
if ($LASTEXITCODE) { throw 'Cannot inspect source state' }
$dirty = [bool]$changes -and !$ReleaseBuild
if ($dirty -and !$AllowDirty) { throw 'Commit source changes first, or use -AllowDirty for an explicitly marked development build.' }
$information = "$version+$commit"
if ($dirty) { $information += '.dirty' }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_HOME = Join-Path $root '.tools\cli'
$env:NUGET_PACKAGES = Join-Path $root '.tools\packages'
& (Join-Path $PSScriptRoot 'Test-Versioning.ps1')
$fingerprint = Get-SourceFingerprint $root
$stage = Assert-ArtifactPath $root (Join-Path $root ('.tools\build-staging\' + [guid]::NewGuid().ToString('N')))
[IO.Directory]::CreateDirectory($stage) | Out-Null
Write-SourceSnapshot $root (Join-Path $stage 'sources.zip')
$sdk = (& $Dotnet --version).Trim()
if ($LASTEXITCODE) { throw 'SDK unavailable' }
& $Dotnet restore tests/RainOverlay.Tests
if ($LASTEXITCODE) { throw 'Test restore failed' }
$testResults = Join-Path $stage 'tests'
& $Dotnet test tests/RainOverlay.Tests -c Release --no-restore --results-directory $testResults --logger 'trx;LogFileName=memory-tests.trx'
if ($LASTEXITCODE) { throw 'Simulated tests failed' }
& $Dotnet publish src/RainOverlay.App -c Release -o $stage "-p:InformationalVersion=$information" '-p:IncludeSourceRevisionInInformationalVersion=false'
if ($LASTEXITCODE) { throw 'Publish failed' }
& (Join-Path $PSScriptRoot 'Audit.ps1') -Binary (Join-Path $stage 'RainOverlay.exe')
    Copy-Item -LiteralPath (Join-Path $root 'README.md'),(Join-Path $root 'LICENSE.md'),(Join-Path $root 'THIRD_PARTY_NOTICES.md') -Destination $stage
$dotnetRoot = Split-Path (Get-Command $Dotnet).Source -Parent
if (Test-Path (Join-Path $dotnetRoot 'LICENSE.txt')) {
    Copy-Item -LiteralPath (Join-Path $dotnetRoot 'LICENSE.txt') -Destination (Join-Path $stage 'DOTNET-LICENSE.txt')
}
if (Test-Path (Join-Path $dotnetRoot 'ThirdPartyNotices.txt')) {
    Copy-Item -LiteralPath (Join-Path $dotnetRoot 'ThirdPartyNotices.txt') -Destination (Join-Path $stage 'DOTNET-ThirdPartyNotices.txt')
}
if ((Get-SourceFingerprint $root) -ne $fingerprint -or (& git rev-parse HEAD).Trim() -ne $commit) {
    throw 'Sources changed during the build; refusing to archive an ambiguous result.'
}
[xml]$results = Get-Content -LiteralPath (Join-Path $testResults 'memory-tests.trx') -Raw
$counts = $results.TestRun.ResultSummary.Counters
$binary = Join-Path $stage 'RainOverlay.exe'
$actualVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($binary).ProductVersion
if ($actualVersion -ne $information) { throw "Unexpected embedded build identity: $actualVersion" }
Write-ArtifactJson (Join-Path $stage 'build.json') ([ordered]@{
    SchemaVersion = 1; Version = $version; Runtime = 'win-x86'; HistoricalImport = $false
    BuiltAtUtc = [DateTimeOffset]::UtcNow.ToString('O'); Commit = $commit; Dirty = $dirty; Sdk = $sdk
    EmbeddedProductVersion = $actualVersion; SourceFingerprint = $fingerprint
    SourceSnapshot = @{ File = 'sources.zip'; Sha256 = (Get-FileHash -LiteralPath (Join-Path $stage 'sources.zip')).Hash }
    Executable = @{ File = 'RainOverlay.exe'; Sha256 = (Get-FileHash -LiteralPath $binary).Hash; Bytes = (Get-Item -LiteralPath $binary).Length }
    Tests = @{ Total = [int]$counts.total; Passed = [int]$counts.passed; Failed = [int]$counts.failed; Skipped = [int]$counts.notExecuted; Report = 'tests/memory-tests.trx' }
})
Move-ArtifactIntoArchive $root $stage $outputPath
Write-Output "Archived immutable version $version at $outputPath"
Write-Output 'No application launched. No push or publication.'
