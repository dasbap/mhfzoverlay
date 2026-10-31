param([string]$Binary = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'src'
$files = Get-ChildItem -LiteralPath $source -Recurse -Filter '*.cs' |
    Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' }
$forbidden = 'WriteProcessMemory|VirtualAllocEx|VirtualProtectEx|CreateRemoteThread|SetWindowsHookEx|AdjustTokenPrivileges|SetForegroundWindow|Process\.Start|Verb\s*=\s*"runas"'
foreach ($file in $files) {
    if (Select-String -LiteralPath $file.FullName -Pattern $forbidden -Quiet) {
        throw "Forbidden API found: $($file.FullName)"
    }
    if ($file.Name -ne 'FloatingDamageWindow.cs' -and
        (Select-String -LiteralPath $file.FullName -Pattern 'SetWindowLong' -Quiet)) {
        throw "Window style mutation outside own floating window: $($file.FullName)"
    }
}
$floating = Get-Content -LiteralPath (Join-Path $source 'RainOverlay.App\FloatingDamageWindow.cs') -Raw
if ($floating -notmatch 'ownWindow = new WindowInteropHelper\(this\)\.Handle' -or
    $floating -notmatch 'SetWindowLong\(ownWindow, extendedStyle, style \| transparent \| toolWindow \| noActivate\)') {
    throw 'Unexpected target for floating window styles'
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
Write-Output 'Static checks passed. No application was launched.'
