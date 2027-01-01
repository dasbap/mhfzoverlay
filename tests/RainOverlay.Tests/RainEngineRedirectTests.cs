namespace MHFZ_Overlay.MemoryTests;

using System;
using System.Collections.Generic;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class RainEngineRedirectTests
{
    private const long Engine = 0x10000000;
    private const long Gateway = 0x0430F480;

    [Theory]
    [InlineData(Gateway)]
    [InlineData(0x2300F480)]
    public void RecognizesTheVerifiedRedirectAtDifferentLoaderAddresses(long destination)
    {
        var fields = CreateEngine(destination);
        Assert.True(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }

    [Fact]
    public void RecognizesTheUpdatedRainGatewayFingerprint()
    {
        var fields = CreateEngine(Gateway);
        fields[Gateway] = Convert.FromHexString("50E86AD5FFFF83C404C3CCCCCCCCCCCC500FB7470250E805BDFBFF83C4040FB7F058F30F104004C3CCCCCCCCCCCCCCCC585950E9C8900000CCCCCCCCCCCCCCCCFF74240450E8768D000083C408C3CCCC8BCEE8A9A4FFFF8BC6C3CCCCCCCCCCCC8BC8E9E9A4FFFFCCCCCCCCCCCCCCCCCC8BCEE939A5FFFFCCCCCCCCCCCCCCCCCC");
        Assert.True(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
        fields[Gateway][0] ^= 1;
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }

    [Fact]
    public void RecognizesTheGatewayObservedInTheUpdatedClient()
    {
        const long destination = 0x04584F70;
        var fields = CreateEngine(destination);
        fields[destination] = Convert.FromHexString("50E85AD5FFFF83C404C3CCCCCCCCCCCC500FB7470250E805BDFBFF83C4040FB7F058F30F104004C3CCCCCCCCCCCCCCCC585950E9389B0000CCCCCCCCCCCCCCCCFF74240450E8F697000083C408C3CCCC8BCEE899A4FFFF8BC6C3CCCCCCCCCCCC8BC8E9D9A4FFFFCCCCCCCCCCCCCCCCCC8BCEE929A5FFFFCCCCCCCCCCCCCCCCCC");
        Assert.True(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
        fields[destination][0] ^= 1;
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }
    [Theory]
    [InlineData(0x10000)]
    [InlineData(0x100000)]
    [InlineData(0x500000)]
    [InlineData(0xA00000)]
    [InlineData(0x1500000)]
    [InlineData(0x15B1DA7)]
    public void RedirectCannotBypassAnyOfTheOtherSixSignatures(int offset)
    {
        var fields = CreateEngine(Gateway);
        fields[Engine + offset][0] ^= 1;
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(127)]
    public void UnknownGatewayCodeIsRejected(int changedByte)
    {
        var fields = CreateEngine(Gateway);
        fields[Gateway][changedByte] ^= 1;
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    [InlineData(63)]
    public void UnknownEntryShapeIsRejected(int changedByte)
    {
        var fields = CreateEngine(Gateway);
        fields[Engine + 0x1000][changedByte] ^= 1;
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(127)]
    public void MissingOrIncompleteGatewayIsRejected(int size)
    {
        var fields = CreateEngine(Gateway);
        fields[Gateway] = new byte[size];
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }

    [Fact]
    public void RedirectStillRequiresTheKnownPeLayout()
    {
        var fields = CreateEngine(Gateway);
        fields[Engine][128 + 80] ^= 1;
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }

    [Fact]
    public void NullPageGatewayIsRejectedWithoutReadingIt()
    {
        var fields = CreateEngine(0x20);
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) =>
        {
            Assert.True(a >= 0x10000);
            return fields.TryGetValue(a, out var b) ? b : null;
        }, Engine));
    }

    [Fact]
    public void ExperimentalDetectionAcceptsUnknownLargeX86PeOnly()
    {
        var fields = CreateEngine(Gateway);
        BitConverter.GetBytes(0x0F300000u).CopyTo(fields[Engine], 128 + 24 + 56);
        BitConverter.GetBytes(0x015B2000u).CopyTo(fields[Engine], 128 + 24 + 16);
        fields[Engine + 0x10000][0] ^= 1;
        Assert.True(MemoryModuleResolver.IsPlausibleUpdatedHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
        Assert.False(MemoryModuleResolver.IsKnownHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
        BitConverter.GetBytes((ushort)0x8664).CopyTo(fields[Engine], 132);
        Assert.False(MemoryModuleResolver.IsPlausibleUpdatedHgeEngine((a, n) => fields.TryGetValue(a, out var b) ? b : null, Engine));
    }
    private static Dictionary<long, byte[]> CreateEngine(long destination)
    {
        var header = new byte[4096];
        header[0] = (byte)'M'; header[1] = (byte)'Z';
        BitConverter.GetBytes(128).CopyTo(header, 60);
        BitConverter.GetBytes(0x4550).CopyTo(header, 128);
        BitConverter.GetBytes((ushort)0x14C).CopyTo(header, 132);
        BitConverter.GetBytes((ushort)0x10B).CopyTo(header, 152);
        BitConverter.GetBytes(MemoryModuleResolver.HgeImageSize).CopyTo(header, 208);
        BitConverter.GetBytes(0x015B1DA7).CopyTo(header, 168);
        var entry = new byte[64];
        Array.Fill(entry, (byte)0xCC);
        entry[0] = 0xE9;
        BitConverter.GetBytes(unchecked((int)(destination - (Engine + 0x1005)))).CopyTo(entry, 1);
        return new Dictionary<long, byte[]>
        {
            [Engine] = header,
            [Engine + 0x1000] = entry,
            [destination] = Convert.FromHexString("50E85AD8FFFF83C404C3CCCCCCCCCCCC500FB7470250E8358EFCFF83C4040FB7F058F30F104004C3CCCCCCCCCCCCCCCCC20000CCCCCCCCCCCCCCCCCCCCCCCCCC585950E998520000CCCCCCCCCCCCCCCCFF74240450E8464F000083C408C3CCCC8BCEE939D2FFFFCCCCCCCCCCCCCCCCCC8BCEE8A9D2FFFF8BC6C3CCCCCCCCCCCC"),
            [Engine + 0x10000] = Convert.FromHexString("2CF30F10501CF30F11542430F30F105020F30F11542438F30F105024F30F1154243CF30F105028F30F58D0F30F10402C894C2420894C2434F30F59D1894C2448"),
            [Engine + 0x100000] = Convert.FromHexString("0A000000751080B8630A0000007507C680630A000002C6803E0A0000015EE90D047600CCCCCCCCCCCCCCCCCCCCCCCCCC568BF18B4E340FB60183E80074474874"),
            [Engine + 0x500000] = Convert.FromHexString("7C236A009883C40485C07E0957E83E246A0083C4048345EC08FF4DE8759780BB6F010000000F84E20200008B153CFF7F1E0FB682F82300008B35C4DC771E69C0"),
            [Engine + 0xA00000] = Convert.FromHexString("6A02B88A050000EB06B88B05000057E8BC2C09000FB783240300000FB78B1C03000083C40489BB44040000663BC77D05F7D80FB7C00FBFC90FBFD02BCA803B00"),
            [Engine + 0x1500000] = Convert.FromHexString("FD9A118D95F8FEFFFF8985F0FDFFFF89BDE4FDFFFF898DE8FDFFFFC645F800E86CA0FEFF85FF0F84F00000008B95F0FDFFFFC707000000008B7A1485FF0F84D9"),
            [Engine + 0x15B1DA7] = Convert.FromHexString("8BFF558BEC837D0C017505E8A1EC0000FF75088B4D108B550CE8ECFEFFFF595DC20C008BFF558BEC81EC28030000A3682AAA11890D642AAA118915602AAA1189"),
        };
    }
}
