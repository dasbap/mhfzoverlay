namespace MHFZ_Overlay.Services.Memory;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class RainCompanionDamageReader
{
    private static readonly Encoding JapaneseEncoding = CodePagesEncodingProvider.Instance.GetEncoding(
        932, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)!;

    public static string? ReadName(Func<long, int, byte[]?> read, long engine, int actor)
    {
        var rawRead = read;
        read = (a, n) => MemoryReadGuard.Read(rawRead, a, n);
        if (actor < 0 || actor > 3) return null;
        var bytes = read(engine + 0xDC6B750 + actor * 0x1050L + 0xB7C, 32);
        if (bytes == null) return null;
        int end = Array.IndexOf(bytes, (byte)0);
        if (end <= 0) return null;
        try
        {
            string name;
            try { name = new UTF8Encoding(false, true).GetString(bytes, 0, end); }
            catch (DecoderFallbackException) { name = JapaneseEncoding.GetString(bytes, 0, end); }
            foreach (char character in name)
                if (char.IsControl(character) || char.GetUnicodeCategory(character) == UnicodeCategory.PrivateUse) return null;
            name = name.Trim();
            return name.Length == 0 ? null : name;
        }
        catch (DecoderFallbackException) { return null; }
    }

}

