using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Parts;
using StardewBaddies.Core.Scaling;
using Xunit;

namespace StardewBaddies.Tests;

/// <summary>The hooks Mod Master's boss trials drive a boss with: forced attacks, calm, poise reset, part hits left.</summary>
public class TestHookTests
{
    private static BossDef Moose => TestBosses.Load("Bartholomew");

    private static BossBrain Awake(BossDef def)
    {
        var b = new BossBrain(def, Difficulty.Normal, 1);
        b.Wake();
        b.Step(def.WakeMs + 10, 4, 1);
        return b;
    }

    private static string? NextAttack(BossBrain b, double health = 1, double distance = 4)
    {
        for (int t = 0; t < 20_000; t += 16)
            foreach (var e in b.Step(16, distance, health))
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    return e.Attack!.Id;
        return null;
    }

    [Fact]
    public void A_forced_attack_comes_next_even_outside_its_phase_and_range()
    {
        var b = Awake(Moose);
        Assert.True(b.ForceNext("mud-wallow")); // Act 2 only
        Assert.Equal("mud-wallow", NextAttack(b, distance: 30));
        Assert.Null(b.ForcedNext);
    }

    [Fact]
    public void A_follow_up_only_attack_can_be_forced()
    {
        var b = Awake(Moose);
        Assert.True(b.ForceNext("charge-back"));
        Assert.Equal("charge-back", NextAttack(b));
    }

    [Fact]
    public void Forcing_an_unknown_attack_says_no()
    {
        Assert.False(Awake(Moose).ForceNext("nope"));
    }

    [Fact]
    public void A_calm_boss_starts_nothing_until_released()
    {
        var b = Awake(Moose);
        b.Calm = true;
        for (int t = 0; t < 10_000; t += 16)
            b.Step(16, 4, 0.5); // even a phase roar waits
        Assert.Equal(BossState.Idle, b.State);
        b.Calm = false;
        b.Step(16, 4, 0.5);
        Assert.Equal(BossState.Roaring, b.State);
    }

    [Fact]
    public void Poise_reset_empties_the_bar()
    {
        var b = Awake(Moose);
        for (int i = 0; i < Moose.Poise - 1; i++)
            b.OnHit(1);
        b.Stagger.Reset();
        b.OnHit(1);
        Assert.NotEqual(BossState.Staggered, b.State);
    }

    [Fact]
    public void Parts_report_hits_left()
    {
        var parts = new PartTracker(Moose.Parts);
        Assert.Equal(8, parts.HitsLeft("antler-left"));
        parts.Hit("antler-charge", inRecovery: true);
        Assert.Equal(7, parts.HitsLeft("antler-left"));
        Assert.Equal(-1, parts.HitsLeft("tail"));
    }
}
