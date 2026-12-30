using MHFZ_Overlay.Services.Memory;
using RainOverlay.Core;
using Xunit;

namespace RainOverlay.Tests;
public class TelemetrySafetyTests
{
    [Theory]
    [InlineData(0, 4)] [InlineData(0xFFFF, 4)] [InlineData(long.MaxValue, 4)]
    [InlineData(0xFFFFFFFF, 2)] [InlineData(0x10000, 0)] [InlineData(0x10000, -1)]
    [InlineData(0x10000, 1048577)]
    public void InvalidRangesDoNotReachMemory(long address, int size)
        => Assert.Null(MemoryReadGuard.Read((_, _) => throw new Exception("Read forbidden"), address, size));

    [Fact]
    public void PartialAndClosedMemoryIsUnavailable()
    {
        Assert.Null(MemoryReadGuard.Read((_, _) => new byte[3], 0x10000, 4));
        Assert.Null(MemoryReadGuard.Read((_, _) => throw new ObjectDisposedException("fake"), 0x10000, 4));
        Assert.Null(RainHealthDamageReader.Read((_, _) => new byte[1], 0x10000000, 0xE37DD38, 0));
        Assert.Null(RainPartyReader.Read((_, _) => new byte[1], 0x10000000, 0));
        Assert.Equal(0, RainLoadedMonsterReader.ReadId((_, _) => new byte[1], 0x10000000, 0xE37DD38, 0));
    }

    [Fact]
    public void UnknownSignatureBlocksAllGameplayReads()
    {
        var reads = new List<long>();
        var telemetry = new Telemetry((a, _) => { reads.Add(a); return null; }, Fixture.Engine);
        var snapshot = telemetry.Poll(0);
        Assert.Empty(snapshot.Monsters); Assert.Null(snapshot.ObservedLoss);
        Assert.Equal(new[] { Fixture.Engine }, reads);
    }

    [Fact]
    public void HpIsConfirmedButNeverTreatedAsMaximum()
    {
        var f = new Fixture();
        var t = f.Telemetry();
        Assert.Empty(t.Poll(0).Monsters);
        var m = Assert.Single(t.Poll(50).Monsters);
        Assert.Equal(1000, m.Health); Assert.Null(m.Maximum); Assert.Null(m.Percent);
        f.Health = 900; t.Poll(100);
        m = Assert.Single(t.Poll(150).Monsters);
        Assert.Equal(100, m.ObservedLoss);
        Assert.Equal(100, m.LastLoss);
    }

    [Fact]
    public void LoadingAndSignatureChangesRemovePreviouslyDisplayedValues()
    {
        var f = new Fixture(); var t = f.Telemetry(); t.Poll(0); t.Poll(50);
        f.Quest = 0;
        var empty = t.Poll(100);
        Assert.Empty(empty.Monsters); Assert.Equal(0, empty.ObservedDps);
        f.Quest = 1; f.Health = 800; t.Poll(150);
        Assert.Equal(0, Assert.Single(t.Poll(200).Monsters).ObservedLoss);
        f.Valid = false;
        Assert.Empty(t.Poll(250).Monsters);
    }

    [Fact]
    public void QuestCompletionKeepsTheFinalDamageAndDpsSummaryUntilTheNextQuest()
    {
        var f = new Fixture(); var t = f.Telemetry(); t.Poll(0); t.Poll(50);
        f.Health = 900; t.Poll(100); t.Poll(150);
        f.Quest = 0;
        var completed = t.Poll(200);
        Assert.Empty(completed.Monsters);
        Assert.Equal(100L, completed.ObservedLoss);
        Assert.Equal(20, completed.ObservedDps);
        f.Quest = 1; f.Health = 800; t.Poll(250);
        Assert.Equal(0L, t.Poll(300).ObservedLoss);
    }

    [Fact]
    public void UnreadableEntityAndZoneChangeNeverBridgeHpLoss()
    {
        var f = new Fixture(); var t = f.Telemetry(); t.Poll(0); t.Poll(50);
        f.Available = false; Assert.Empty(t.Poll(100).Monsters);
        f.Available = true; f.Health = 500; t.Poll(150);
        var s = t.Poll(200);
        Assert.Equal(0, Assert.Single(s.Monsters).ObservedLoss);
        Assert.Equal(0L, s.ObservedLoss);
        f.Area = 2; f.Health = 300; t.Poll(250);
        Assert.Equal(0, Assert.Single(t.Poll(300).Monsters).ObservedLoss);
    }

    [Fact]
    public void ContextChangingDuringReadDiscardsWholeSnapshot()
    {
        var f = new Fixture(); bool change = false;
        var t = new Telemetry((a, n) =>
        {
            var bytes = f.Read(a, n);
            if (change && a == Fixture.Entity + 0x84C) f.Area++;
            return bytes;
        }, Fixture.Engine, (_, _) => true);
        t.Poll(0); t.Poll(50); change = true;
        var snapshot = t.Poll(100);
        Assert.Empty(snapshot.Monsters); Assert.Empty(snapshot.Party); Assert.Null(snapshot.ObservedLoss);
    }

    [Fact]
    public void ReplacementPartyMemberNeverInheritsEarlierSlotTotals()
    {
        var f = new Fixture { PartyName = "Alice" }; var t = f.Telemetry();
        t.Poll(0); t.Poll(50); f.Health = 900; t.Poll(100);
        Assert.Equal(100L, t.Poll(150).ObservedLoss);
        f.PartyName = "Bob";
        Assert.Empty(t.Poll(200).Monsters);
        var next = t.Poll(250);
        Assert.Equal("Bob", Assert.Single(next.Party).Name);
        Assert.Equal(0L, next.ObservedLoss);
        Assert.Null(Assert.Single(next.Party).AttributedLoss);
    }

    [Fact]
    public void UnreadablePartyMemberHidesButDoesNotEraseConfirmedHistory()
    {
        var f = new Fixture { PartyName = "Alice" }; var t = f.Telemetry();
        t.Poll(0); t.Poll(50); f.Health = 900; t.Poll(100);
        Assert.Equal(100L, t.Poll(150).ObservedLoss);
        f.PartyAvailable = false;
        f.Health = 800; // Do not bridge the roster gap with the previous HP baseline.
        Assert.Empty(t.Poll(200).Party);
        Assert.Equal(100L, t.Poll(250).ObservedLoss);
        f.PartyAvailable = true;
        t.Poll(300);
        var next = t.Poll(350);
        Assert.Equal("Alice", Assert.Single(next.Party).Name);
        Assert.Equal(100L, next.ObservedLoss);
    }

    [Fact]
    public void ReplacementAfterUnreadableRosterStillResetsHistory()
    {
        var f = new Fixture { PartyName = "Alice" }; var t = f.Telemetry();
        t.Poll(0); t.Poll(50); f.Health = 900; t.Poll(100);
        Assert.Equal(100L, t.Poll(150).ObservedLoss);
        f.PartyAvailable = false; t.Poll(200);
        f.PartyName = "Bob"; f.PartyAvailable = true; t.Poll(250);
        var next = t.Poll(300);
        Assert.Equal("Bob", Assert.Single(next.Party).Name);
        Assert.Equal(0L, next.ObservedLoss);
    }

    [Fact]
    public void LatestObservedLossRemainsVisibleForOneSecondWithoutBeingRecounted()
    {
        var f = new Fixture(); var t = f.Telemetry(); t.Poll(0); t.Poll(50);
        f.Health = 900; t.Poll(100); t.Poll(150);
        var m = Assert.Single(t.Poll(200).Monsters);
        Assert.Equal(100, m.LastLoss); Assert.Equal(100, m.ObservedLoss);
        m = Assert.Single(t.Poll(1200).Monsters);
        Assert.Null(m.LastLoss); Assert.Equal(100, m.ObservedLoss);
        f.Available = false;
        var defeated = t.Poll(1300);
        Assert.Empty(defeated.Monsters);
        Assert.Equal(100L, defeated.ObservedLoss);
    }

    [Fact]
    public void LiveCollectorRoutesConfirmedDeferredLossIntoTeamChannelExactlyOnce()
    {
        var f = new Fixture(); var telemetry = f.Telemetry();
        telemetry.Poll(0); telemetry.Poll(30);
        f.DeferredRaw = 13; telemetry.Poll(40);
        f.Health = 994; telemetry.Poll(50);
        f.DeferredRaw = 0; telemetry.Poll(60);
        var snapshot = telemetry.Poll(80);
        Assert.Equal(6L, snapshot.ObservedLoss);
        Assert.Equal(6L, snapshot.TeamEffect);
        Assert.Equal(0L, snapshot.Unassigned);
        Assert.Equal(1.2, snapshot.TeamEffectDps!.Value, 8);
        Assert.Equal(snapshot.ObservedDps, snapshot.TeamEffectDps);
        Assert.Equal(6L, telemetry.Poll(90).TeamEffect);
    }

    [Fact]
    public void LoadingInvalidatesPendingDeferredEvidence()
    {
        var f = new Fixture(); var telemetry = f.Telemetry();
        telemetry.Poll(0); telemetry.Poll(30);
        f.DeferredRaw = 13; telemetry.Poll(40);
        f.Quest = 0; Assert.Empty(telemetry.Poll(50).Monsters);
        f.Quest = 1; f.Health = 994; f.DeferredRaw = 0;
        telemetry.Poll(60);
        var snapshot = telemetry.Poll(90);
        Assert.Equal(0L, snapshot.ObservedLoss);
        Assert.Equal(0L, snapshot.TeamEffect);
    }

    private sealed class Fixture
    {
        public const long Engine = 0x10000000, Entity = 0x30000000;
        public int Health = 1000; public ushort Quest = 1, Area = 1;
        public bool Valid = true, Available = true;
        public bool PartyAvailable = true;
        public string? PartyName;
        public short DeferredRaw;
        public Telemetry Telemetry() => new(Read, Engine, (_, _) => Valid);
        public byte[]? Read(long a, int n)
        {
            if (a == Engine + 0xEBEE53C) return BitConverter.GetBytes(Quest);
            if (a == Engine + 0xDC6BF48) return BitConverter.GetBytes(Area);
            if (a == Engine + 0xDCD4490) return new byte[1];
            if (!Available) return null;
            if (PartyName != null && PartyAvailable)
            {
                long player = Engine + 0xDC6B750;
                if (a == player && n == 0x12) { var h = new byte[n]; h[0] = 1; return h; }
                if (a == player + 0xB7C)
                {
                    var name = new byte[32]; System.Text.Encoding.UTF8.GetBytes(PartyName).CopyTo(name, 0); return name;
                }
                if (a == Engine + 0xE6CCC20 || a == player + 0xD05 || a == player + 0x411) return new byte[1];
            }
            if (a == Engine + 0xE37DD38) return BitConverter.GetBytes((uint)Entity);
            if (a == Entity && n is 2 or 0x12)
            {
                var header = new byte[n]; header[0] = 1;
                if (n == 0x12) { header[3] = 94; header[0x10] = 1; }
                return header;
            }
            if (a == Entity + 12 || a == Engine + 0xEDB768E || a == Engine + 0x1A422C4) return new byte[2];
            if (a == Entity + 0xD54) return BitConverter.GetBytes(DeferredRaw);
            if (a == Entity + 0x89C) return BitConverter.GetBytes(0.5f);
            if (a == Entity + 0x624)
            {
                ushort value = (ushort)(Health ^ 0xFFFF ^ ((Engine + 0x2D5EC0) & 0xFFFF));
                return BitConverter.GetBytes((ushort)((value << 5) | (value >> 11)));
            }
            if (a == Entity + 0x84C) return new byte[0x80];
            if (a == Entity + 0x8C8) return new byte[4];
            return null;
        }
    }
}
