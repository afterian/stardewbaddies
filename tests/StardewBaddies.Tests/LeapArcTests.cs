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
}
