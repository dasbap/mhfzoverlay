param([string]$Dotnet = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
. "$PSScriptRoot\lib\Artifacts.ps1"
if (!$Dotnet) {
    $local = Join-Path $root '.tools\sdk10\dotnet.exe'
    $Dotnet = if (Test-Path $local) { $local } else { 'dotnet' }
}
$out = Assert-ArtifactPath (Join-Path $root 'artifacts') (Join-Path $root 'artifacts\test')
$staging = Assert-ArtifactPath $root (Join-Path $root '.tools\test-build-staging')
if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
[IO.Directory]::CreateDirectory($staging) | Out-Null
$stage = Join-Path $staging ([guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($stage) | Out-Null
try {
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_NOLOGO = '1'
    $env:DOTNET_CLI_HOME = Join-Path $root '.tools\cli'
    $env:NUGET_PACKAGES = Join-Path $root '.tools\packages'
    & "$PSScriptRoot\Test-Versioning.ps1"
    if ($LASTEXITCODE) { throw 'Pre-build checks failed' }
    & $Dotnet --version
    if ($LASTEXITCODE) { throw 'SDK unavailable' }
    & $Dotnet restore tests/RainOverlay.Tests
    if ($LASTEXITCODE) { throw 'Test restore failed' }
    & $Dotnet test tests/RainOverlay.Tests -c Release --no-restore --results-directory (Join-Path $stage 'tests') --logger 'trx;LogFileName=memory-tests.trx'
    if ($LASTEXITCODE) { throw 'Tests failed' }
    & $Dotnet publish src/RainOverlay.App -c Release -o $stage '-p:Version=0.0.0' '-p:AssemblyVersion=0.0.0.0' '-p:FileVersion=0.0.0.0' '-p:InformationalVersion=test' '-p:IncludeSourceRevisionInInformationalVersion=false'
    if ($LASTEXITCODE) { throw 'Publish failed' }
    & "$PSScriptRoot\Audit.ps1" -Binary (Join-Path $stage 'RainOverlay.exe')
    if ($LASTEXITCODE) { throw 'Binary audit failed' }
    Copy-Item README.md,LICENSE.md,THIRD_PARTY_NOTICES.md $stage
    if (Test-Path $out) { Remove-Item $out -Recurse -Force }
    [IO.Directory]::CreateDirectory((Split-Path $out -Parent)) | Out-Null
    [IO.Directory]::Move($stage, $out)
    Write-Output "Test build ready: $out"
    Write-Output 'Versioning ignored; previous test build replaced. Source version unchanged.'
}
finally {
    if (Test-Path $staging) { Remove-Item $staging -Recurse -Force -ErrorAction SilentlyContinue }
}
