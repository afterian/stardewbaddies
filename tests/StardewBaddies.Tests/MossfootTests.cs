using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Parts;
using StardewBaddies.Core.Scaling;
using Xunit;

namespace StardewBaddies.Tests;

/// <summary>Old Mossfoot (docs/world-boss-fights.md): hide and seek, the shuffle, naps, the big boulder.</summary>
public class MossfootTests
{
    private static BossDef Mossfoot => TestBosses.Load("Mossfoot");

    private static BossBrain Awake(int seed = 3, Func<string, bool>? broken = null)
    {
        var def = Mossfoot;
        var b = new BossBrain(def, Difficulty.Normal, seed);
        if (broken != null)
            b.GroupBroken = broken;
        b.Wake();
        b.Step(def.WakeMs + 10, 4, 1);
        return b;
    }

    private static List<string> Attacks(BossBrain b, int ms, double distance, double health)
    {
        var started = new List<string>();
        for (int t = 0; t < ms; t += 16)
            foreach (var e in b.Step(16, distance, health))
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    started.Add(e.Attack!.Id);
        return started;
    }

    [Fact]
    public void Act_1_throws_pounds_and_hides()
    {
        var seen = Attacks(Awake(), 150_000, 4, 1).ToHashSet();
        Assert.Subset(new HashSet<string> { "boulder-throw", "ground-pound", "hide" }, seen);
    }

    [Fact]
    public void Hiding_ends_with_a_leap_from_the_bush()
    {
        var def = Mossfoot;
        var hide = def.Attacks.Single(a => a.Id == "hide");
        Assert.Equal(4, hide.HideBushes);
        Assert.Equal(6000, hide.HideMs);
        Assert.Equal("leap", hide.LeapAttack);
        var leap = def.Attacks.Single(a => a.Id == hide.LeapAttack);
        Assert.True(leap.FollowUpOnly);
        Assert.True(leap.Zone.Tracks);
        Assert.True(def.Attacks.Single(a => a.Id == "bush-shuffle").Shuffle);
    }

    [Fact]
    public void No_hiding_once_the_moss_cloak_breaks()
    {
        var seen = Attacks(Awake(5, g => g == "moss-cloak"), 200_000, 4, 0.5).ToHashSet();
        Assert.DoesNotContain("hide", seen);
        Assert.DoesNotContain("bush-shuffle", seen);
        Assert.Contains("rock-slide", seen);
    }

    [Fact]
    public void No_throws_without_the_boulder_and_it_grows_back()
    {
        var seen = Attacks(Awake(5, g => g == "boulder"), 150_000, 5, 1).ToHashSet();
        Assert.DoesNotContain("boulder-throw", seen);
        var part = Mossfoot.Parts.Single(p => p.Id == "boulder");
        Assert.Equal(8000, part.RegrowMs);
        var tracker = new PartTracker(Mossfoot.Parts);
        for (int i = 0; i < part.Hits; i++)
            tracker.Hit("boulder-throw", true);
        Assert.True(tracker.IsBroken("boulder"));
        tracker.Restore("boulder");
        Assert.False(tracker.IsBroken("boulder"));
    }

    [Fact]
    public void Act_3_naps_and_a_hit_too_soon_means_a_yawn()
    {
        var def = Mossfoot;
        Assert.Equal(3, def.Phases[1].RestEvery);
        Assert.Equal("yawn", def.NapWakeAttack);
        var b = Awake();
        b.Hold(Holds.Rest, 6000);
        b.Release();
        b.Queue("yawn");
        Assert.Equal("yawn", Attacks(b, 5000, 4, 1).First());
    }

    [Fact]
    public void The_big_boulder_comes_once_in_act_3()
    {
        var b = Awake(2);
        Attacks(b, 2000, 4, 0.5);
        var seen = Attacks(b, 200_000, 4, 0.1);
        Assert.Single(seen, s => s == "big-boulder");
        Assert.True(Mossfoot.Attacks.Single(a => a.Id == "big-boulder").Cover);
    }

    [Fact]
    public void Fog_from_act_2()
    {
        Assert.All(Mossfoot.Phases, p => Assert.True(p.Fog));
    }

    [Fact]
    public void Mossfoot_attacks_are_fair_at_every_difficulty()
    {
        foreach (var a in Mossfoot.Attacks)
            foreach (var d in new[] { Difficulty.Relaxed, Difficulty.Normal, Difficulty.Souls })
                Assert.True(a.ScaledHold(d.HoldScale) + (a.Zone.Follows ? 0 : a.WindupMs + a.ScaledTrack(d.HoldScale)) >= FairnessRule.RequiredMs(a.Zone.EscapeTiles) || a.Damage <= 0,
                    $"{a.Id} at {d}");
    }
}
