param([string]$Dotnet = 'dotnet', [string]$Output = 'artifacts/win-x86')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location -LiteralPath $root
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_CLI_HOME = Join-Path $root '.tools\cli'
$env:NUGET_PACKAGES = Join-Path $root '.tools\packages'
& $Dotnet restore tests/RainOverlay.Tests
if ($LASTEXITCODE) { throw 'Test restore failed' }
& $Dotnet test tests/RainOverlay.Tests -c Release --no-restore --logger 'trx;LogFileName=memory-tests.trx'
if ($LASTEXITCODE) { throw 'Simulated tests failed' }
& $Dotnet publish src/RainOverlay.App -c Release -o $Output
if ($LASTEXITCODE) { throw 'Publish failed' }
$outputPath = [IO.Path]::GetFullPath((Join-Path $root $Output))
& (Join-Path $PSScriptRoot 'Audit.ps1') -Binary (Join-Path $outputPath 'RainOverlay.exe')
Copy-Item -LiteralPath (Join-Path $root 'README.md'),(Join-Path $root 'LICENSE.md') -Destination $outputPath
$dotnetRoot = Split-Path (Get-Command $Dotnet).Source -Parent
if (Test-Path (Join-Path $dotnetRoot 'LICENSE.txt')) {
    Copy-Item -LiteralPath (Join-Path $dotnetRoot 'LICENSE.txt') -Destination (Join-Path $outputPath 'DOTNET-LICENSE.txt')
}
if (Test-Path (Join-Path $dotnetRoot 'ThirdPartyNotices.txt')) {
    Copy-Item -LiteralPath (Join-Path $dotnetRoot 'ThirdPartyNotices.txt') -Destination (Join-Path $outputPath 'DOTNET-ThirdPartyNotices.txt')
}
Write-Output 'Built and audited. Launching the overlay/game requires an explicit user request.'
