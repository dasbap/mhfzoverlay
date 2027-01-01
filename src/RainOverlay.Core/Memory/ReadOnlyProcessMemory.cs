namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

public sealed record ProcessMemoryRegion(long BaseAddress, long Size);

public sealed class ReadOnlyProcessMemory : IDisposable
{
    private readonly SafeProcessHandle handle;

    public ReadOnlyProcessMemory(int processId)
    {
        this.handle = OpenProcess(0x410, false, processId);
        if (this.handle.IsInvalid)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public byte[]? Read(long address, int length)
    {
        if (this.handle.IsClosed || this.handle.IsInvalid || !MemoryReadGuard.IsValidRange(address, length))
            return null;
        var bytes = new byte[length];
        var pointer = IntPtr.Size == 4 ? new IntPtr(unchecked((int)(uint)address)) : new IntPtr(address);
        try
        {
            return ReadProcessMemory(this.handle, pointer, bytes, (UIntPtr)length, out var count)
                && count.ToUInt64() == (ulong)length ? bytes : null;
        }
        catch (ObjectDisposedException)
        {
            return null;
        }
    }

    public IEnumerable<ProcessMemoryRegion> ReadableRegions()
    {
        long address = 0x10000;
        while (address < (IntPtr.Size == 4 ? 0x7FFF0000L : 0x100000000L))
        {
            if (VirtualQueryEx(this.handle, new IntPtr(address), out var region, (UIntPtr)Marshal.SizeOf<MemoryRegion>()) == UIntPtr.Zero)
                yield break;
            long next = region.BaseAddress.ToInt64() + (long)region.RegionSize.ToUInt64();
            if (next <= address)
                yield break;
            int protection = (int)(region.Protect & 0xFF);
            bool readable = protection is 0x02 or 0x04 or 0x08 or 0x20 or 0x40 or 0x80;
            if (region.State == 0x1000 && readable && (region.Protect & 0x100) == 0)
                yield return new(region.BaseAddress.ToInt64(), (long)region.RegionSize.ToUInt64());
            address = next;
        }
    }

    public IEnumerable<long> AllocationBases()
    {
        var seen = new HashSet<long>();
        foreach (var region in ReadableRegions())
            if (seen.Add(region.BaseAddress)) yield return region.BaseAddress;
    }

    public void Dispose() => this.handle.Dispose();

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryRegion
    {
        public IntPtr BaseAddress;
        public IntPtr AllocationBase;
        public uint AllocationProtect;
        public UIntPtr RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadProcessMemory(SafeProcessHandle handle, IntPtr address, byte[] bytes, UIntPtr size, out UIntPtr count);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern UIntPtr VirtualQueryEx(SafeProcessHandle handle, IntPtr address, out MemoryRegion region, UIntPtr size);
}
