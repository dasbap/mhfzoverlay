namespace MHFZ_Overlay.Services.Memory;

public static class HgeHealthDecoder
{
    public static int Decode(ushort encoded, ushort key, ushort salt, ushort addressSalt)
        => (ushort)(((encoded << 11) | (encoded >> 5)) ^ ~key ^ salt ^ addressSalt);
}
