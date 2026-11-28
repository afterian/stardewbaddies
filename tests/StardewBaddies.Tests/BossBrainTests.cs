using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Loot;
using StardewBaddies.Core.Scaling;

namespace StardewBaddies.Tests;

public class BossBrainTests
{
    private static BossBrain NewBrain(Difficulty? d = null, int seed = 1) => new(TestBosses.Load("Mudmaw"), d ?? Difficulty.Normal, seed);

    private static List<BrainEvent> Run(BossBrain b, int ms, double distance, double health = 1, int step = 16)
    {
        var all = new List<BrainEvent>();
        for (int t = 0; t < ms; t += step)
            all.AddRange(b.Step(step, distance, health));
        return all;
    }

    [Fact]
    public void SleepsUntilAPlayerComesClose()
    {
        var b = NewBrain();
        Run(b, 3000, 10);
        Assert.Equal(BossState.Asleep, b.State);
        Run(b, 16, 5);
        Assert.Equal(BossState.Waking, b.State);
        Assert.Equal(0, b.DamageTakenMultiplier);
        var ev = Run(b, 1300, 5);
        Assert.Contains(ev, e => e.Kind == BrainEventKind.Woke);
    }

    [Fact]
    public void FarAwayPlayerGetsSpitWithAFixedZone()
    {
        var b = NewBrain();
        b.Wake();
        var ev = Run(b, 2400, 10);
        var start = ev.First(e => e.Kind == BrainEventKind.AttackStarted);
        Assert.Equal("mud-spit", start.Attack!.Id);
        Assert.Equal(BrainEventKind.ZoneLocked, ev[ev.IndexOf(start) + 1].Kind);
    }

    [Fact]
    public void AttackRunsLockThenStrikeThenEnds()
    {
        var b = NewBrain();
        b.Wake();
        var ev = Run(b, 8000, 2).Select(e => e.Kind).ToList();
        int started = ev.IndexOf(BrainEventKind.AttackStarted);
        int locked = ev.IndexOf(BrainEventKind.ZoneLocked);
        int strike = ev.IndexOf(BrainEventKind.Strike);
        int ended = ev.IndexOf(BrainEventKind.AttackEnded);
        Assert.True(started >= 0 && started < locked && locked < strike && strike < ended);
    }

    [Fact]
    public void RecoveryTakesExtraDamage()
    {
        var b = NewBrain();
        b.Wake();
        bool sawRecovery = false;
        for (int t = 0; t < 10000 && !sawRecovery; t += 16)
        {
            b.Step(16, 2, 1);
            if (b.Beat == StardewBaddies.Core.Combat.Beat.Recovery)
            {
                sawRecovery = true;
                Assert.Equal(1.25, b.DamageTakenMultiplier);
            }
        }
        Assert.True(sawRecovery);
    }

    [Fact]
    public void NeverTheSameAttackThreeTimesRunning()
    {
        var b = NewBrain(seed: 7);
        b.Wake();
        var picks = Run(b, 300_000, 4).Where(e => e.Kind == BrainEventKind.AttackStarted).Select(e => e.Attack!.Id).ToList();
        Assert.True(picks.Count > 50);
        for (int i = 2; i < picks.Count; i++)
            Assert.False(picks[i] == picks[i - 1] && picks[i] == picks[i - 2], $"three {picks[i]} in a row at {i}");
    }

    [Fact]
    public void HalfHealthRoarsOnceAndIsInvulnerable()
    {
        var b = NewBrain();
        b.Wake();
        Run(b, 1300, 4);
        var ev = Run(b, 6000, 4, health: 0.45);
        Assert.Single(ev, e => e.Kind == BrainEventKind.PhaseStarted);
        var ev2 = Run(b, 20000, 4, health: 0.40);
        Assert.DoesNotContain(ev2, e => e.Kind == BrainEventKind.PhaseStarted);
    }

    [Fact]
    public void RelaxedHasNoPhaseSpeedup()
    {
        var b = NewBrain(Difficulty.Relaxed);
        b.Wake();
        Run(b, 1300, 4);
        Run(b, 8000, 4, health: 0.45);
        Assert.Equal(1, b.PaceScale);
        var n = NewBrain(Difficulty.Normal);
        n.Wake();
        Run(n, 1300, 4);
        Run(n, 8000, 4, health: 0.45);
        Assert.Equal(0.85, n.PaceScale);
    }

    [Fact]
    public void BreakingPoiseCancelsAnAttackBeforeItStrikes()
    {
        var b = NewBrain();
        b.Wake();
        Run(b, 1300, 2);
        while (b.State != BossState.Attacking)
            b.Step(16, 2, 1);
        for (int i = 0; i < 12; i++)
            b.OnHit(1);
        Assert.Equal(BossState.Staggered, b.State);
        Assert.Null(b.Current);
        Assert.Equal(1.5, b.DamageTakenMultiplier);
        var ev = Run(b, 3000, 2);
        Assert.Contains(ev, e => e.Kind == BrainEventKind.StaggerEnded);
        Assert.DoesNotContain(ev.TakeWhile(e => e.Kind != BrainEventKind.StaggerEnded), e => e.Kind == BrainEventKind.Strike);
    }

    [Fact]
    public void DifficultyScalesHealthAndDamage()
    {
        Assert.Equal(180, Difficulty.Relaxed.ScaleHealth(225));
        Assert.Equal(15, Difficulty.Relaxed.ScaleDamage(20));
        Assert.Equal(360, Difficulty.Normal.ScaleHealth(225, players: 2));
        Assert.Equal(0, Difficulty.Souls.ScaleDamage(0));
    }

    [Fact]
    public void LootRollsAreRepeatableWithASeed()
    {
        var drops = TestBosses.Load("Mudmaw").Drops;
        var a = LootRoller.Roll(drops, new Random(5));
        var b = LootRoller.Roll(drops, new Random(5));
        Assert.Equal(a, b);
        Assert.Contains(a, d => d.ItemId == "(O)afterian.StardewBaddies_MudmawCore" && d.Count == 1);
    }
}
