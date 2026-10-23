param(
    [Parameter(Mandatory = $true)][string]$LegacyDirectory,
    [string]$RainDirectory = 'C:\Program Files\Rain Frontier\Client',
    [string]$OutputPath = 'game-memory-report.json'
)

$ErrorActionPreference = 'Stop'
# Read-only diagnostics: never request PROCESS_VM_WRITE or PROCESS_VM_OPERATION.
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
public static class GameMemoryInspector {
    [StructLayout(LayoutKind.Sequential)]
    public struct Region {
        public IntPtr BaseAddress, AllocationBase;
        public uint AllocationProtect;
        public UIntPtr RegionSize;
        public uint State, Protect, Type;
    }
    [DllImport("kernel32.dll", SetLastError=true)] static extern IntPtr OpenProcess(uint access, bool inherit, int id);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", SetLastError=true)] static extern UIntPtr VirtualQueryEx(IntPtr handle, IntPtr address, out Region region, UIntPtr size);
    [DllImport("kernel32.dll", SetLastError=true)] static extern bool ReadProcessMemory(IntPtr handle, IntPtr address, byte[] bytes, UIntPtr size, out UIntPtr count);
    public static byte[] Read(int id, long address, int length) {
        IntPtr handle = OpenProcess(0x410, false, id);
        if (handle == IntPtr.Zero) throw new Win32Exception();
        try {
            byte[] bytes = new byte[length]; UIntPtr count;
            if (!ReadProcessMemory(handle, new IntPtr(address), bytes, (UIntPtr)length, out count) || count.ToUInt64() != (ulong)length) return null;
            return bytes;
        } finally { CloseHandle(handle); }
    }
    public static Region[] Regions(int id) {
        IntPtr handle = OpenProcess(0x410, false, id);
        if (handle == IntPtr.Zero) throw new Win32Exception();
        try {
            var result = new List<Region>(); long address = 0;
            while (address < 0x100000000L) {
                Region region;
                if (VirtualQueryEx(handle, new IntPtr(address), out region, (UIntPtr)Marshal.SizeOf(typeof(Region))) == UIntPtr.Zero) break;
                if (region.State == 0x1000) result.Add(region);
                long next = region.BaseAddress.ToInt64() + (long)region.RegionSize.ToUInt64();
                if (next <= address) break;
                address = next;
            }
            return result.ToArray();
        } finally { CloseHandle(handle); }
    }
}
'@

function Get-PeSummary([byte[]]$Bytes) {
    if ($Bytes.Length -lt 64 -or $Bytes[0] -ne 77 -or $Bytes[1] -ne 90) { return $null }
    $pe = [BitConverter]::ToInt32($Bytes, 60)
    if ($pe -lt 0 -or $pe + 256 -gt $Bytes.Length -or [BitConverter]::ToUInt32($Bytes, $pe) -ne 0x4550) { return $null }
    $optional = $pe + 24
    $sections = @()
    $table = $optional + [BitConverter]::ToUInt16($Bytes, $pe + 20)
    for ($i = 0; $i -lt [BitConverter]::ToUInt16($Bytes, $pe + 6); $i++) {
        $s = $table + 40 * $i
        if ($s + 40 -gt $Bytes.Length) { break }
        $sections += [ordered]@{
            Name = [Text.Encoding]::ASCII.GetString($Bytes, $s, 8).Trim([char]0)
            VirtualSize = [BitConverter]::ToUInt32($Bytes, $s + 8)
            RVA = ('0x{0:X8}' -f [BitConverter]::ToUInt32($Bytes, $s + 12))
            RawSize = [BitConverter]::ToUInt32($Bytes, $s + 16)
            RawOffset = [BitConverter]::ToUInt32($Bytes, $s + 20)
        }
    }
    return [ordered]@{
        Machine = ('0x{0:X4}' -f [BitConverter]::ToUInt16($Bytes, $pe + 4))
        PreferredBase = ('0x{0:X8}' -f [BitConverter]::ToUInt32($Bytes, $optional + 28))
        ImageSize = [BitConverter]::ToUInt32($Bytes, $optional + 56)
        EntryPoint = ('0x{0:X8}' -f [BitConverter]::ToUInt32($Bytes, $optional + 16))
        Sections = $sections
    }
}

$files = @()
foreach ($path in @((Join-Path $LegacyDirectory 'mhf.exe'), (Join-Path $LegacyDirectory 'mhfo.dll'), (Join-Path $LegacyDirectory 'mhfo-hd.dll'), (Join-Path $RainDirectory 'client.exe'), (Join-Path $RainDirectory 'client.dll'))) {
    $bytes = [IO.File]::ReadAllBytes($path)
    $files += [ordered]@{
        Name = [IO.Path]::GetFileName($path)
        Length = $bytes.Length
        SHA256 = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
        Header = [BitConverter]::ToString($bytes, 0, [Math]::Min(32, $bytes.Length))
        PE = Get-PeSummary $bytes
    }
}
$processes = @()
foreach ($process in @(Get-Process client,mhf -ErrorAction SilentlyContinue)) {
    $regions = @([GameMemoryInspector]::Regions($process.Id))
    $allocations = @()
    foreach ($group in @($regions | Group-Object { $_.AllocationBase.ToInt64() })) {
        $base = [long]$group.Name
        $readable = @($group.Group | Where-Object { ($_.Protect -band 0x101) -eq 0 })
        if (!$readable.Count) { continue }
        $size = ($group.Group | ForEach-Object { $_.RegionSize.ToUInt64() } | Measure-Object -Sum).Sum
        $header = [GameMemoryInspector]::Read($process.Id, $base, 4096)
        $pe = if ($header) { Get-PeSummary $header } else { $null }
        if ($size -ge 16MB -or $null -ne $pe) {
            $allocations += [ordered]@{
                Base = ('0x{0:X8}' -f $base)
                CommittedBytes = $size
                Type = ('0x{0:X}' -f $group.Group[0].Type)
                Header = if ($header) { [BitConverter]::ToString($header, 0, 32) } else { $null }
                PE = $pe
                Regions = @($group.Group | ForEach-Object { [ordered]@{ Base = ('0x{0:X8}' -f $_.BaseAddress.ToInt64()); Size = $_.RegionSize.ToUInt64(); Protection = ('0x{0:X}' -f $_.Protect) } })
            }
        }
    }
    $processes += [ordered]@{
        Name = $process.ProcessName
        Id = $process.Id
        Modules = @($process.Modules | ForEach-Object { [ordered]@{ Name = $_.ModuleName; Base = ('0x{0:X8}' -f $_.BaseAddress.ToInt64()); Size = $_.ModuleMemorySize } })
        Allocations = $allocations
    }
}
[ordered]@{ CapturedUtc = [DateTime]::UtcNow.ToString('o'); Files = $files; Processes = $processes } | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $OutputPath -Encoding UTF8
Write-Output "Report saved to $OutputPath"
