using MHFZ_Overlay.Services.Memory;
using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;
public class HealthDecoderTests
{
    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(1000)] [InlineData(65535)]
    public void DecoderHandlesEntireHealthRange(int health)
    {
        const ushort key = 0x57AB, salt = 0xD86F, addressSalt = 0x5EC0;
        ushort value = (ushort)(health ^ (~key & 0xFFFF) ^ salt ^ addressSalt);
        ushort encoded = (ushort)((value << 5) | (value >> 11));
        Assert.Equal(health, HgeHealthDecoder.Decode(encoded, key, salt, addressSalt));
    }

    [Fact]
    public void PercentageRequiresAnExplicitCoherentMaximum()
    {
        var reading = new MonsterReading(0, 94, 0x30000000, 800, null, 0, null);
        Assert.Null(reading.Percent);
        Assert.Equal(80.0, (reading with { Maximum = 1000 }).Percent);
        Assert.Null((reading with { Maximum = 0 }).Percent);
        Assert.Null((reading with { Maximum = 700 }).Percent);
    }

    [Fact]
    public void MissingHealthInvalidatesTheConfirmedSample()
    {
        var sample = new StableHealthSample();
        sample.Observe(1000, 0); sample.Observe(1000, 50);
        Assert.True(sample.HasConfirmedValue);
        sample.Observe(null, 100);
        Assert.False(sample.HasConfirmedValue);
        sample.Observe(800, 150);
        Assert.False(sample.HasConfirmedValue);
        sample.Observe(800, 200);
        Assert.True(sample.HasConfirmedValue);
        Assert.Equal(800, sample.Value);
    }
}
