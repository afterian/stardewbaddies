using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Zones;

namespace StardewBaddies.Tests;

public class TimelineTests
{
    private static readonly AttackDef Flop = new()
    {
        Id = "flop", WindupMs = 500, TrackMs = 800, HoldMs = 1000, StrikeMs = 200, RecoveryMs = 1500,
        Zone = new ZoneDef { Radius = 1, Tracks = true }, Damage = 20,
    };

    [Theory]
    [InlineData(0, Beat.Windup)]
    [InlineData(499, Beat.Windup)]
    [InlineData(500, Beat.Track)]
    [InlineData(1300, Beat.Hold)]
    [InlineData(2299, Beat.Hold)]
    [InlineData(2300, Beat.Strike)]
    [InlineData(2500, Beat.Recovery)]
    [InlineData(4000, Beat.Done)]
    public void BeatsRunInOrder(int t, Beat expected) => Assert.Equal(expected, AttackTimeline.At(Flop, t));

    [Fact]
    public void RelaxedStretchesTrackAndHold()
    {
        Assert.Equal(500 + 1200, AttackTimeline.StartOf(Flop, Beat.Hold, 1.5));
        Assert.Equal(500 + 1200 + 1500, AttackTimeline.StartOf(Flop, Beat.Strike, 1.5));
    }

    [Fact]
    public void TrackingZoneFillsOnlyWhileLocked()
    {
        Assert.Equal(0, AttackTimeline.ZoneFill(Flop, 1000));
        Assert.Equal(0.5, AttackTimeline.ZoneFill(Flop, 1800), 3);
        Assert.Equal(1, AttackTimeline.ZoneFill(Flop, 2300));
    }

    [Fact]
    public void StaggerBreaksAfterPoiseAndRecovers()
    {
        var m = new StaggerMeter(3, staggerMs: 1000);
        Assert.False(m.Add(1));
        Assert.False(m.Add(1));
        Assert.True(m.Add(1));
        Assert.True(m.IsStaggered);
        Assert.False(m.Add(5)); // no hits count while staggered
        m.Update(1000);
        Assert.False(m.IsStaggered);
        Assert.Equal(0, m.Value);
    }

    [Fact]
    public void StaggerDrainsAfterAPause()
    {
        var m = new StaggerMeter(10, drainDelayMs: 2000, drainPerSecond: 1);
        m.Add(4);
        m.Update(2000);
        Assert.Equal(4, m.Value);
        m.Update(1000);
        Assert.Equal(3, m.Value, 3);
    }

    [Fact]
    public void PhasesFireOnceEach()
    {
        var p = new PhaseTable(new[] { 0.5, 0.2 });
        Assert.Equal(0, p.Check(0.9));
        Assert.Equal(1, p.Check(0.45));
        Assert.Equal(0, p.Check(0.4));
        Assert.Equal(2, p.Check(0.1));
        Assert.Equal(0, p.Check(0.0));
    }
}
