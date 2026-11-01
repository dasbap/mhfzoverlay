namespace MHFZ_Overlay.MemoryTests;

using System;
using System.Collections.Generic;
using MHFZ_Overlay.Services.Memory;
using Xunit;

public class IceAgeDamageTests
{
    [Theory]
    [InlineData(13, 0.5f, 6)]
    [InlineData(31, 0.55f, 17)]
    [InlineData(44, 0.55f, 24)]
    [InlineData(31, 0.63899994f, 19)]
    [InlineData(13, 0.63899994f, 8)]
    public void CapturedAccumulatorConsumptionMatchesDefenseAdjustedLossOnce(int raw, float defense, int loss)
    {
        var tracker = new ObservedIceAgeDamage();
        tracker.Observe(1, 1000, new(0, defense, null), 0);
        tracker.Observe(1, 1000, new(raw, defense, 0), 10);
        tracker.Observe(1, 1000, new(raw, defense, 0), 25);
        var result = tracker.Observe(1, 1000 - loss, new(0, defense, null), 40);
        Assert.True(result.Consumed);
        Assert.Equal(0, result.NativeActor);
        Assert.False(tracker.Observe(1, 1000 - loss, new(0, defense, null), 55).Consumed);
    }

    [Theory]
    [InlineData(0, 26, 40, 0.5f)] // Additional damage in the same HP batch.
    [InlineData(null, 6, 40, 0.5f)] // No unique source.
    [InlineData(0, 6, 200, 0.5f)] // Sampling gap.
    [InlineData(0, 8, 40, 0.639f)] // Defense changed while pending.
    public void AmbiguousConsumptionsDoNotInheritTheLastAttacker(int? actor, int loss, long time, float finalDefense)
    {
        var tracker = new ObservedIceAgeDamage();
        tracker.Observe(1, 1000, new(0, 0.5f, null), 0);
        tracker.Observe(1, 1000, new(13, 0.5f, actor), 10);
        var result = tracker.Observe(1, 1000 - loss, new(0, finalDefense, null), time);
        Assert.True(result.Consumed);
        Assert.Null(result.NativeActor);
    }

    [Fact]
    public void ChangedOwnerOrFailedReadInvalidatesPendingEvidence()
    {
        foreach (bool failedRead in new[] { false, true })
        {
            var tracker = new ObservedIceAgeDamage();
            tracker.Observe(1, 1000, new(0, 0.5f, null), 0);
            tracker.Observe(1, 1000, new(13, 0.5f, 0), 10);
            tracker.Observe(1, 1000, failedRead ? null : new(13, 0.5f, 1), 20);
            Assert.Null(tracker.Observe(1, 994, new(0, 0.5f, null), 40).NativeActor);
        }
    }

    [Fact]
    public void DeferredEvidenceCannotCrossEntitiesOrEncounterReset()
    {
        var tracker = new ObservedIceAgeDamage();
        tracker.Observe(1, 1000, new(0, 0.5f, null), 0);
        tracker.Observe(1, 1000, new(13, 0.5f, 0), 10);
        Assert.False(tracker.Observe(2, 994, new(0, 0.5f, null), 40).Consumed);
        tracker.Observe(2, 994, new(13, 0.5f, 0), 50);
        tracker.Reset();
        Assert.False(tracker.Observe(2, 988, new(0, 0.5f, null), 80).Consumed);
    }

    [Fact]
    public void ProvenDeferredSourceWorksWithCappedOrdinaryCounters()
    {
        var tracker = new ObservedHealthDamageTracker();
        ushort[] counters = { 32767, 32767, 0, 0 };
        tracker.Observe(1, 115, 1000, null, counters, 0, true);
        tracker.Observe(1, 115, 1000, null, counters, 30, true);
        tracker.Observe(1, 115, 994, 1, counters, 40, true, true);
        tracker.Observe(1, 115, 994, null, counters, 75, true);
        Assert.Equal(6, tracker.Damage[1]);
        Assert.Equal(0, tracker.UnassignedDamage);
    }

    [Fact]
    public void ReaderRequiresAnAuraObjectOwnedByTheActorInTheMonsterZone()
    {
        var fixture = new Fixture();
        fixture.Active(0);
        Assert.Equal(0, fixture.Read()!.NativeActor);
        BitConverter.GetBytes((uint)0).CopyTo(fixture.Fields[Fixture.Effect], 0xAC);
        Assert.Null(fixture.Read()!.NativeActor);
    }

    [Fact]
    public void ASecondWearerWithAnInactiveAuraStillMakesTheSourceAmbiguous()
    {
        var fixture = new Fixture();
        fixture.Active(0);
        fixture.Active(1);
        fixture.Fields[Fixture.Engine + 0xE2A32F0 + 0x9D0 + 0x554] = new byte[0x10];
        Assert.Null(fixture.Read()!.NativeActor);
    }

    [Fact]
    public void UnvalidatedSkillCachesCannotProveThereIsOnlyOneWearer()
    {
        var fixture = new Fixture();
        fixture.Active(0);
        fixture.Fields[Fixture.Engine + 0xE2A32F0 + 0x684] = new byte[4];
        Assert.Null(fixture.Read()!.NativeActor);
    }

    [Fact]
    public void MultipleAurasIncludingAuxiliaryActorsRemainUnknown()
    {
        foreach (int second in new[] { 1, 4 })
        {
            var fixture = new Fixture();
            fixture.Active(0);
            fixture.Active(second);
            Assert.Null(fixture.Read()!.NativeActor);
        }
    }

    [Fact]
    public void AnUnreadableActorDoesNotBecomeEvidenceOfUniqueness()
    {
        var fixture = new Fixture();
        fixture.Active(0);
        fixture.Fields.Remove(Fixture.Engine + 0xDC6B750 + 4 * 0x1050);
        Assert.Null(fixture.Read()!.NativeActor);
    }

    private sealed class Fixture
    {
        public const long Engine = 0x10000000, Entity = 0x30000000, Effect = 0x50000000;
        public Dictionary<long, byte[]> Fields { get; } = new();

        public Fixture()
        {
            this.Fields[Entity + 0xD54] = BitConverter.GetBytes((short)13);
            this.Fields[Entity + 0x89C] = BitConverter.GetBytes(0.5f);
            this.Fields[Entity + 0x7F8] = BitConverter.GetBytes((ushort)458);
            this.Fields[Engine + 0xE7FFF3C] = BitConverter.GetBytes((uint)0x40000000);
            this.Fields[0x400023FF] = new byte[1];
            for (int i = 0; i < 8; i++) this.Fields[Engine + 0xDC6B750 + i * 0x1050L] = new byte[0x20];
        }

        public void Active(int actor)
        {
            long pointer = Engine + 0xDC6B750 + actor * 0x1050L;
            var header = this.Fields[pointer];
            header[0] = 1;
            BitConverter.GetBytes((ushort)actor).CopyTo(header, 12);
            this.Fields[pointer + 0x7F8] = BitConverter.GetBytes((ushort)458);
            uint effect = (uint)(Effect + actor * 0x1000);
            var state = new byte[0x10];
            BitConverter.GetBytes(effect).CopyTo(state, 0);
            state[0xE] = 1;
            long extension = Engine + 0xE2A32F0 + actor * 0x9D0L;
            this.Fields[extension + 0x554] = state;
            this.Fields[extension + 0x684] = BitConverter.GetBytes(0x2000);
            var skills = new byte[0x86];
            skills[0x3F] = skills[0x82] = 1;
            this.Fields[extension + 0x7A2] = skills;
            var descriptor = new byte[0xF4];
            descriptor[0] = 1;
            BitConverter.GetBytes((uint)pointer).CopyTo(descriptor, 0xAC);
            BitConverter.GetBytes((ushort)458).CopyTo(descriptor, 0xF2);
            this.Fields[effect] = descriptor;
        }

        public RainIceAgeDamageReader.Sample? Read() => RainIceAgeDamageReader.Read(
            (address, length) => this.Fields.TryGetValue(address, out var bytes) && bytes.Length == length ? bytes : null,
            Engine, Entity);
    }
}
