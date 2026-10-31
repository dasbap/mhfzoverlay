namespace MHFZ_Overlay.Services.Memory;

using System;

/// <summary>Rejects null-page addresses, overflow and incomplete memory snapshots.</summary>
public static class MemoryReadGuard
{
    public static bool IsValidRange(long address, int length)
        => address >= 0x10000 && length > 0 && length <= 1024 * 1024 && address <= 0x100000000L - length;

    public static byte[]? Read(Func<long, int, byte[]?> read, long address, int length)
    {
        if (!IsValidRange(address, length)) return null;
        try
        {
            var bytes = read(address, length);
            return bytes?.Length == length ? bytes : null;
        }
        catch (Exception ex) when (ex is InvalidOperationException
            or System.ComponentModel.Win32Exception or NullReferenceException)
        {
            // The process/handle can disappear between validation and the read.
            return null;
        }
    }
}
