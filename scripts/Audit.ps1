param([string]$Binary = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'src'
$files = Get-ChildItem -LiteralPath $source -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' }
$forbidden = 'WriteProcessMemory|VirtualAllocEx|VirtualProtectEx|CreateRemoteThread|SetWindowsHookEx|AdjustTokenPrivileges|SetForegroundWindow|Verb|runas'
foreach ($file in $files) {
    if (Select-String -LiteralPath $file.FullName -Pattern $forbidden -Quiet) {
        throw "Forbidden API found: $($file.FullName)"
    }
    if ($file.Name -ne 'UpdateService.cs' -and (Select-String -LiteralPath $file.FullName -Pattern 'Process\.Start' -Quiet)) {
        throw "Process launch outside the update service: $($file.FullName)"
    }
    if ($file.Name -ne 'WindowInput.cs' -and
        (Select-String -LiteralPath $file.FullName -Pattern 'SetWindowLong' -Quiet)) {
        throw "Window style mutation outside own floating window: $($file.FullName)"
    }
}
$updateService = Get-Content -LiteralPath (Join-Path $source 'RainOverlay.App\UpdateService.cs') -Raw
if ($updateService -notmatch 'Process[.]Start' -or $updateService -notmatch 'UseShellExecute = true' -or $updateService -match 'runas|Verb') {
    throw 'Updater installer launch must not request elevation.'
}
$windowInput = Get-Content -LiteralPath (Join-Path $source 'RainOverlay.App\WindowInput.cs') -Raw
if ($windowInput -notmatch 'ownWindow = new WindowInteropHelper\(window\)\.Handle' -or
    $windowInput -notmatch 'SetWindowLong\(ownWindow, extendedStyle, desiredStyle\)') {
    throw 'Unexpected target for own-window styles'
}
$native = Get-Content -LiteralPath (Join-Path $source 'RainOverlay.Core\Memory\ReadOnlyProcessMemory.cs') -Raw
if ($native -notmatch 'OpenProcess\(0x410, false, processId\)') { throw 'Unexpected process access rights' }
$manifest = Get-Content -LiteralPath (Join-Path $source 'RainOverlay.App\app.manifest') -Raw
if ($manifest -notmatch 'level="asInvoker"' -or $manifest -match 'requireAdministrator|highestAvailable') {
    throw 'Unexpected elevation manifest'
}
if ($Binary) {
    $resolved = (Resolve-Path -LiteralPath $Binary).Path
    $bytes = [IO.File]::ReadAllBytes($resolved)
    $pe = [BitConverter]::ToInt32($bytes, 60)
    if ([BitConverter]::ToUInt32($bytes, $pe) -ne 0x4550) { throw 'Not a PE binary' }
    $ascii = [Text.Encoding]::UTF8.GetString($bytes)
    if ($ascii -notmatch 'requestedExecutionLevel level="asInvoker"') { throw 'asInvoker missing from binary' }
    Get-FileHash -LiteralPath $resolved -Algorithm SHA256
}
$icon = Join-Path $source 'RainOverlay.App\Assets\RainOverlay.ico'
$png = Join-Path $source 'RainOverlay.App\Assets\RainOverlay.png'
$project = Get-Content (Join-Path $source 'RainOverlay.App\RainOverlay.App.csproj') -Raw
$tray = Get-Content (Join-Path $source 'RainOverlay.App\TrayMenu.cs') -Raw
$installer = Get-Content (Join-Path $root 'scripts\RainOverlay.iss') -Raw
if (!(Test-Path $icon) -or !(Test-Path $png)) { throw 'Application logo assets are missing.' }
if ($project -notmatch '<ApplicationIcon>Assets\\RainOverlay[.]ico</ApplicationIcon>' -or $project -notmatch 'Assets/RainOverlay[.]ico' -or $project -notmatch 'Assets/RainOverlay[.]png') { throw 'Application logo assets are not wired into the project.' }
if ($tray -notmatch 'pack://application:,,,/Assets/RainOverlay[.]ico') { throw 'Tray icon is not loaded from the packaged resource.' }
if ($installer -notmatch 'SetupIconFile=..\\src\\RainOverlay[.]App\\Assets\\RainOverlay[.]ico') { throw 'Installer icon does not use the application logo.' }

Write-Output 'Static checks passed. No application was launched.'
