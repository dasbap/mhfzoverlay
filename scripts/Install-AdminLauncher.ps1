#requires -Version 5.1
<#
.SYNOPSIS
Creates a shortcut that starts the overlay elevated without repeated UAC prompts.
.DESCRIPTION
Run once for each installed executable path. Windows requests administrator
approval during setup. The task runs only on demand, in the current user session.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$ExecutablePath,

    [string]$ShortcutPath = (Join-Path ([Environment]::GetFolderPath('Desktop')) 'MHFZ Overlay (admin).lnk'),

    [string]$ExpectedUserSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
)

$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
if ($identity.User.Value -ne $ExpectedUserSid) {
    throw 'Run setup with administrator approval for the same Windows account, not another account.'
}
$ExecutablePath = (Resolve-Path -LiteralPath $ExecutablePath).ProviderPath
if ([IO.Path]::GetFileName($ExecutablePath) -ne 'MHFZ_Overlay.exe' -or
    -not (Test-Path -LiteralPath $ExecutablePath -PathType Leaf)) {
    throw 'ExecutablePath must point to MHFZ_Overlay.exe.'
}
$ShortcutPath = [IO.Path]::GetFullPath($ShortcutPath)
if ([IO.Path]::GetExtension($ShortcutPath) -ne '.lnk') {
    throw 'ShortcutPath must end in .lnk.'
}

$principal = New-Object Security.Principal.WindowsPrincipal($identity)
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    # Encode literal arguments so spaces and apostrophes cannot become commands.
    $setupCommand = "Set-ExecutionPolicy -Scope Process Bypass -Force; & '" +
        $PSCommandPath.Replace("'", "''") + "' -ExecutablePath '" +
        $ExecutablePath.Replace("'", "''") + "' -ShortcutPath '" +
        $ShortcutPath.Replace("'", "''") + "' -ExpectedUserSid '" + $ExpectedUserSid + "'"
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($setupCommand))
    $setup = Start-Process -FilePath "$PSHOME\powershell.exe" -Verb RunAs -WindowStyle Hidden `
        -ArgumentList @('-NoProfile', '-NonInteractive', '-EncodedCommand', $encoded) -Wait -PassThru
    if ($setup.ExitCode -ne 0) { throw "Administrator setup failed (exit $($setup.ExitCode))." }
    Write-Output "Installed shortcut: $ShortcutPath"
    return
}

# A distinct task per user and executable allows several versions to coexist.
$sha = [Security.Cryptography.SHA256]::Create()
try {
    $pathHash = [BitConverter]::ToString($sha.ComputeHash(
        [Text.Encoding]::UTF8.GetBytes($ExecutablePath.ToLowerInvariant()))).Replace('-', '').Substring(0, 12)
} finally {
    $sha.Dispose()
}
$taskName = "MHFZ-Overlay-$ExpectedUserSid-$pathHash"
$workingDirectory = Split-Path -LiteralPath $ExecutablePath
$action = New-ScheduledTaskAction -Execute ('"' + $ExecutablePath + '"') -WorkingDirectory $workingDirectory
$taskPrincipal = New-ScheduledTaskPrincipal -UserId $ExpectedUserSid -LogonType Interactive -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries `
    -ExecutionTimeLimit ([TimeSpan]::Zero) -MultipleInstances IgnoreNew
$null = Register-ScheduledTask -TaskName $taskName -Action $action -Principal $taskPrincipal `
    -Settings $settings -Description "Launch MHFZ Overlay on demand: $ExecutablePath" -Force

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($ShortcutPath)
$shortcut.TargetPath = Join-Path $env:WINDIR 'System32\schtasks.exe'
$shortcut.Arguments = '/Run /TN "' + $taskName + '"'
$shortcut.WorkingDirectory = $workingDirectory
$shortcut.IconLocation = "$ExecutablePath,0"
$shortcut.WindowStyle = 7
$shortcut.Description = 'MHFZ Overlay - administrator rights, without repeated UAC prompts'
$shortcut.Save()
Write-Output "Installed shortcut: $ShortcutPath"
Write-Output "To remove: Unregister-ScheduledTask -TaskName '$taskName' -Confirm:`$false"
