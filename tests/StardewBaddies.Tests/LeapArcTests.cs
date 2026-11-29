using StardewBaddies.Core.Combat;

namespace StardewBaddies.Tests;

/// <summary>The belly-flop's leap: a visible rise, a hang over the circle, then a fast slam.</summary>
public class LeapArcTests
{
    [Fact]
    public void Starts_on_the_ground_at_the_take_off_spot()
    {
        var (travel, height) = LeapArc.At(Beat.Track, 0, 800);
        Assert.Equal(0, travel);
        Assert.Equal(0, height);
    }

    [Fact]
    public void Rises_fast_then_slows_to_a_stop_at_the_top()
    {
        double early = LeapArc.At(Beat.Track, 200, 800).Height - LeapArc.At(Beat.Track, 0, 800).Height;
        double late = LeapArc.At(Beat.Track, 800, 800).Height - LeapArc.At(Beat.Track, 600, 800).Height;
        Assert.True(early > late * 5, $"rise {early} then {late}: should ease out");
        Assert.Equal(1, LeapArc.At(Beat.Track, 800, 800).Height, 6);
        Assert.Equal(1, LeapArc.At(Beat.Track, 800, 800).Travel, 6);
    }

    [Theory]
    [InlineData(1000)]
    [InlineData(1500)] // Relaxed stretches the hold
    public void Hangs_near_the_top_for_most_of_the_hold_then_slams(int holdMs)
    {
        int slam = (int)Math.Min(LeapArc.SlamMs, holdMs * LeapArc.SlamShare);
        for (int ms = 0; ms <= holdMs - slam; ms += 50)
            Assert.True(LeapArc.At(Beat.Hold, ms, holdMs).Height >= 1 - LeapArc.Bob - 1e-9, $"{ms} ms into the hold: still hanging");
        Assert.True(holdMs - slam >= 650, "at least 0.65 s to step out from under him");
        // The slam speeds up: the last quarter covers more height than the first quarter.
        double start = holdMs - slam;
        double first = LeapArc.At(Beat.Hold, start, holdMs).Height - LeapArc.At(Beat.Hold, start + slam / 4.0, holdMs).Height;
        double last = LeapArc.At(Beat.Hold, holdMs - slam / 4.0, holdMs).Height - LeapArc.At(Beat.Hold, holdMs, holdMs).Height;
        Assert.True(last > first * 5);
        Assert.Equal(0, LeapArc.At(Beat.Hold, holdMs, holdMs).Height, 6);
    }

    [Fact]
    public void Mudmaw_shows_the_circle_for_a_second_before_he_leaves()
    {
        var flop = TestBosses.Load("Mudmaw").Attacks.Single(a => a.Id == "belly-flop");
        Assert.True(flop.Zone.Tracks);
        Assert.True(flop.WindupMs >= 1000);
    }

    [Theory]
    [InlineData("Mudmaw", "belly-flop")]
    [InlineData("Rootmother", "burrow")]
    public void Leap_and_burrow_pin_the_spot_when_the_move_starts(string boss, string attack)
    {
        var def = TestBosses.Load(boss);
        def.Attacks.RemoveAll(a => a.Id != attack);
        var a = def.Attacks.Single();
        Assert.True(a.Zone.Tracks && a.Zone.Pinned && !a.Zone.Follows);
        var b = new StardewBaddies.Core.Bosses.BossBrain(def, StardewBaddies.Core.Scaling.Difficulty.Normal, 1);
        b.Wake();
        var events = new List<StardewBaddies.Core.Bosses.BrainEvent>();
        for (int t = 0; t < 6000 && b.Current == null; t += 16)
            events.AddRange(b.Step(16, a.MinRange + 1, 1));
        Assert.Equal(attack, b.Current!.Id);
        // Locked straight away, never following the player.
        Assert.Contains(events, e => e.Kind == StardewBaddies.Core.Bosses.BrainEventKind.ZoneLocked);
        for (int t = 0; t < a.WindupMs + a.TrackMs; t += 16)
        {
            Assert.False(b.ZoneTracking);
            b.Step(16, a.MinRange + 1, 1);
        }
        // The whole move counts as warning time, so the timing stays fair without the follow.
        Assert.Equal(a.WindupMs + a.TrackMs + a.HoldMs, StardewBaddies.Core.Combat.FairnessRule.GivenMs(a));
    }
}
