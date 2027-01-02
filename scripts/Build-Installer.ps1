param([string]$Dotnet = (Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'), [switch]$AllowDirty, [switch]$SkipRemoteVersionCheck, [switch]$ReleaseBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
. (Join-Path $PSScriptRoot 'lib\Artifacts.ps1')
$version = Get-OverlayVersion $root
if (!$SkipRemoteVersionCheck) { Assert-VersionConfigSynced $root }
$changes = & git status --porcelain
if ($LASTEXITCODE) { throw 'Cannot inspect source state.' }
$dirty = [bool]$changes -and !$ReleaseBuild
if ($dirty -and !$AllowDirty) { throw 'Commit source changes first, or pass -AllowDirty for a development installer.' }
$fingerprint = Get-SourceFingerprint $root
$buildId = $fingerprint.Substring(0, 8).ToLowerInvariant()
$suffix = if ($dirty) { "-dev-$buildId" } else { '' }
$payloadRelative = "artifacts\installer-payload\$version$suffix"
$payload = Assert-ArtifactPath (Join-Path $root 'artifacts') (Join-Path $root $payloadRelative)
$installerDir = Assert-ArtifactPath (Join-Path $root 'artifacts') (Join-Path $root 'artifacts\installers')
$installer = Join-Path $installerDir "RainOverlay-Setup-$version$suffix.exe"
Assert-NewArtifact $payload
Assert-NewArtifact $installer
$isccCandidates = @((Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),'C:\Program Files (x86)\Inno Setup 6\ISCC.exe','C:\Program Files\Inno Setup 6\ISCC.exe')
$iscc = $isccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (!$iscc) { throw 'Inno Setup 6 compiler (ISCC.exe) is required.' }
& (Join-Path $PSScriptRoot 'Build.ps1') -Dotnet $Dotnet -Output $payloadRelative -AllowDirty:$AllowDirty -SkipRemoteVersionCheck:$SkipRemoteVersionCheck -ReleaseBuild:$ReleaseBuild
if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
if (!(Test-Path -LiteralPath (Join-Path $payload 'RainOverlay.exe'))) { throw 'Published executable is missing.' }
[IO.Directory]::CreateDirectory($installerDir) | Out-Null
$env:RAINOVERLAY_VERSION = $version
$env:RAINOVERLAY_ROOT = $root
$env:RAINOVERLAY_SOURCE = $payload
$env:RAINOVERLAY_OUTPUT = $installerDir
$env:RAINOVERLAY_SUFFIX = $suffix
& $iscc (Join-Path $PSScriptRoot 'RainOverlay.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
if (!(Test-Path -LiteralPath $installer)) { throw 'Installer output was not created.' }
$hash = (Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash
Write-Output "Installer ready: $installer"
Write-Output "SHA256: $hash"