using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;
using Xunit;

namespace StardewBaddies.Tests;

/// <summary>Captain Calamity (docs/world-boss-fights.md): the fame meter, monologues, the trophy photo op.</summary>
public class CalamityTests
{
    private static BossDef Calamity => TestBosses.Load("Calamity");

    private static BossBrain Awake(int seed = 3, Func<string, bool>? broken = null)
    {
        var def = Calamity;
        var b = new BossBrain(def, Difficulty.Normal, seed);
        if (broken != null)
            b.GroupBroken = broken;
        b.Wake();
        b.Step(def.WakeMs + 10, 4, 1);
        return b;
    }

    private static HashSet<string> Attacks(BossBrain b, int ms, double distance, double health)
    {
        var started = new HashSet<string>();
        for (int t = 0; t < ms; t += 16)
            foreach (var e in b.Step(16, distance, health))
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    started.Add(e.Attack!.Id);
        return started;
    }

    [Fact]
    public void Act_1_is_punches_lasers_flexes_and_speeches()
    {
        var seen = Attacks(Awake(), 150_000, 3, 1);
        Assert.Superset(seen, new HashSet<string> { "fly-punch", "eye-laser", "flex", "monologue" });
        Assert.DoesNotContain("meteor-dive", seen);
        Assert.DoesNotContain("ultimate", seen);
        Assert.DoesNotContain("run-punch", seen);
    }

    [Fact]
    public void A_broken_cape_means_running_not_flying()
    {
        var seen = Attacks(Awake(5, g => g == "cape"), 150_000, 3, 1);
        Assert.Contains("run-punch", seen);
        Assert.DoesNotContain("fly-punch", seen);
    }

    [Fact]
    public void The_ultimate_only_comes_in_act_3()
    {
        Assert.Contains("ultimate", Attacks(Awake(7), 200_000, 3, 0.2));
        var ult = Calamity.Attacks.Single(a => a.Id == "ultimate");
        Assert.Equal("trip", ult.InterruptHold);
        Assert.Equal("cape", ult.InterruptNeedsPart);
        Assert.Equal(4000, ult.InterruptHoldMs);
    }

    [Fact]
    public void Monologues_can_be_interrupted_and_pay_fame_when_finished()
    {
        var mono = Calamity.Attacks.Single(a => a.Id == "monologue");
        Assert.Equal(6, mono.InterruptHits);
        Assert.True(mono.InterruptLoss > 0);
        Assert.True(mono.MeterGain > 0);
        Assert.Equal(0, mono.Damage);
        Assert.True(mono.Lines.Count >= 5); // a different silly line most times
    }

    [Fact]
    public void Fame_empowers_and_an_empty_meter_is_a_crisis_only_in_act_3()
    {
        var m = Calamity.Meter!;
        Assert.True(m.Empower);
        Assert.True(m.CarriersCheer);
        Assert.Equal(2, m.EmptyHoldFromPhase);
        Assert.Equal(5000, m.EmptyHoldMs);
        Assert.Null(m.FullAttack);
        var meter = new WorldMeter(m);
        Assert.True(meter.Add(m.Max)); // fills
        Assert.Equal(30, Calamity.Parts.Single(p => p.Id == "cape").MeterLoss);
    }

    [Fact]
    public void Only_a_held_trophy_lures_him()
    {
        var lure = Calamity.Lure!;
        Assert.True(lure.Held);
        Assert.False(lure.KitLure);
        Assert.False(lure.Walk);
        Assert.Empty(lure.Categories);
        Assert.Equal(3000, lure.EatMs);
        Assert.Contains("(O)afterian.StardewBaddies_MossfootTuft", lure.Items);
        Assert.Contains("(O)afterian.StardewBaddies_WardensEye", lure.Items);
    }

    [Fact]
    public void Calamity_attacks_are_fair_at_every_difficulty()
    {
        foreach (var a in Calamity.Attacks)
            foreach (var d in new[] { Difficulty.Relaxed, Difficulty.Normal, Difficulty.Souls })
                Assert.True(a.ScaledHold(d.HoldScale) + (a.Zone.Follows ? 0 : a.WindupMs + a.ScaledTrack(d.HoldScale)) >= FairnessRule.RequiredMs(a.Zone.EscapeTiles) || a.Damage <= 0,
                    $"{a.Id} at {d}");
    }
}
