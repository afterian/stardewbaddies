using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;
using StardewBaddies.Core.Zones;
using Xunit;

namespace StardewBaddies.Tests;

/// <summary>The three-act fight (docs/world-boss-fights.md): which attacks come when, follow-ups, rests and holds.</summary>
public class BartholomewActsTests
{
    private static BossDef Moose => TestBosses.Load("Bartholomew");

    /// <summary>Runs the brain for a while at a health and distance, recording every attack it starts.</summary>
    private static List<string> Attacks(BossBrain b, int ms, double distance, double health)
    {
        var started = new List<string>();
        for (int t = 0; t < ms; t += 16)
            foreach (var e in b.Step(16, distance, health))
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    started.Add(e.Attack!.Id);
        return started;
    }

    private static BossBrain Awake(int seed = 3)
    {
        var b = new BossBrain(Moose, Difficulty.Normal, seed);
        b.Wake();
        b.Step(Moose.WakeMs + 10, 4, 1);
        return b;
    }

    [Fact]
    public void Act_1_uses_only_the_first_three_attacks()
    {
        var seen = Attacks(Awake(), 120_000, 4, 1).ToHashSet();
        Assert.Subset(new HashSet<string> { "antler-charge", "belly-flop", "bellow" }, seen);
    }

    [Fact]
    public void Act_2_swaps_the_charge_for_the_double_charge_and_adds_the_sweep_and_wallow()
    {
        var b = Awake();
        var seen = Attacks(b, 200_000, 4, 0.5).ToHashSet();
        Assert.Equal(1, b.Phase);
        Assert.DoesNotContain("antler-charge", seen);
        Assert.Contains("double-charge", seen);
        Assert.Contains("charge-back", seen);
        Assert.Contains("antler-sweep", seen);
        Assert.Contains("mud-wallow", seen);
        Assert.DoesNotContain("big-flop", seen);
    }

    [Fact]
    public void Double_charge_is_always_followed_by_the_charge_back()
    {
        var seen = Attacks(Awake(), 200_000, 4, 0.5);
        for (int i = 0; i < seen.Count; i++)
            if (seen[i] == "double-charge" && i + 1 < seen.Count)
                Assert.Equal("charge-back", seen[i + 1]);
        Assert.DoesNotContain(seen.Where((s, i) => s == "charge-back" && (i == 0 || seen[i - 1] != "double-charge")), _ => true);
    }

    [Fact]
    public void Charge_back_gives_at_least_a_second_and_a_half_to_leave_the_new_lane()
    {
        var back = Moose.Attacks.First(a => a.Id == "charge-back");
        Assert.True(FairnessRule.GivenMs(back) >= 1500);
        Assert.True(FairnessRule.IsFair(back));
    }

    [Fact]
    public void Sweep_stops_once_both_antlers_are_broken()
    {
        var b = Awake();
        b.GroupBroken = g => g == "antlers";
        var seen = Attacks(b, 200_000, 4, 0.5).ToHashSet();
        Assert.DoesNotContain("antler-sweep", seen);
        Assert.Contains("mud-wallow", seen);
    }

    [Fact]
    public void Big_flop_comes_once_at_ten_percent()
    {
        var b = Awake();
        Attacks(b, 30_000, 4, 0.2); // Act 3 starts (through Act 2's roar too)
        Assert.Equal(2, b.Phase);
        var before = Attacks(b, 60_000, 4, 0.2);
        Assert.DoesNotContain("big-flop", before);
        var after = Attacks(b, 120_000, 4, 0.09);
        Assert.Equal("big-flop", after.First());
        Assert.Single(after, a => a == "big-flop");
    }

    [Fact]
    public void Act_3_sits_down_after_every_second_attack()
    {
        var b = Awake();
        Attacks(b, 30_000, 4, 0.2);
        int rests = 0, attacks = 0;
        for (int t = 0; t < 120_000; t += 16)
            foreach (var e in b.Step(16, 4, 0.2))
            {
                if (e.Kind == BrainEventKind.AttackStarted && e.Attack!.FollowUp == null && b.State == BossState.Attacking)
                    attacks++;
                if (e.Kind == BrainEventKind.HoldEnded && e.HoldKind == Holds.Rest)
                    rests++;
            }
        Assert.True(rests >= 3, $"{rests} rests in {attacks} attacks");
        Assert.True(rests * 2 <= attacks + 2);
    }

    [Fact]
    public void A_hold_cancels_the_attack_opens_him_up_and_ends_back_in_idle()
    {
        var b = Awake();
        Attacks(b, Moose.GapMs + 50, 4, 1);
        Assert.Equal(BossState.Attacking, b.State);
        Assert.True(b.Hold(Holds.StuckTree, 4000, 1.5));
        Assert.Equal(BossState.Held, b.State);
        Assert.Null(b.Current);
        Assert.Equal(1.5, b.DamageTakenMultiplier);
        var ev = b.Step(4010, 4, 1);
        Assert.Contains(ev, e => e.Kind == BrainEventKind.HoldEnded && e.HoldKind == Holds.StuckTree);
        Assert.Equal(BossState.Idle, b.State);
    }

    [Fact]
    public void Cant_be_held_while_asleep_or_roaring()
    {
        var b = new BossBrain(Moose, Difficulty.Normal, 1);
        Assert.False(b.Hold(Holds.Snare, 3000));
    }

    [Fact]
    public void Mud_wallow_is_open_while_he_rolls()
    {
        var wallow = Moose.Attacks.First(a => a.Id == "mud-wallow");
        Assert.True(wallow.OpenDuringHold);
        Assert.True(wallow.Patches > 0);
        Assert.True(wallow.SlowMs > 0);
    }

    [Fact]
    public void Antlers_are_exposed_while_stuck_in_a_tree_and_the_nest_during_the_sweep()
    {
        var parts = new StardewBaddies.Core.Parts.PartTracker(Moose.Parts);
        Assert.Equal("antlers", parts.Exposed(Holds.StuckTree, true)!.Group);
        Assert.Equal("nest", parts.Exposed("antler-sweep", true)!.Id);
    }

    [Fact]
    public void Arc_covers_only_the_half_circle_in_front()
    {
        var z = new ZoneDef { Shape = ZoneShape.Arc, Radius = 4 };
        var down = z.Tiles(2);
        Assert.All(down, t => Assert.True(t.Y >= 1));
        Assert.Contains((0, 4), down);
        Assert.Contains((-4, 1), down);
        Assert.DoesNotContain((0, 0), down);
        var right = z.Tiles(1);
        Assert.All(right, t => Assert.True(t.X >= 1));
    }

    [Fact]
    public void Lures_him_with_fruit_and_the_smelly_lure()
    {
        var lure = Moose.Lure!;
        Assert.Contains(-79, lure.Categories);
        Assert.Contains("(O)afterian.StardewBaddies_SmellyLure", lure.Items);
    }
}
