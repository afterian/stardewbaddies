using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;

namespace StardewBaddies.Tests;

/// <summary>Every hit, and every add, should come from something the player can see coming.</summary>
public class ContactTests
{
    [Theory]
    [MemberData(nameof(TestBosses.AllFiles), MemberType = typeof(TestBosses))]
    public void Phase_change_adds_get_a_long_warning(string file)
    {
        var boss = StardewBaddies.Core.Data.BossLoader.Parse(File.ReadAllText(Path.Combine(RepoPaths.BossData, file)));
        _ = new BossBrain(boss, StardewBaddies.Core.Scaling.Difficulty.Normal, 1);
        foreach (var p in boss.Phases.Where(p => p.Adds > 0))
            Assert.True(p.Roar.WindupMs + p.Roar.HoldMs >= AddWarning.WarnMs, $"{boss.Id}/{p.Roar.Id}: adds need {AddWarning.WarnMs} ms of warning");
    }

    [Fact]
    public void Warning_is_applied_once_and_leaves_long_roars_alone()
    {
        var boss = TestBosses.Load("Mudmaw");
        var phase = boss.Phases.First(p => p.Adds > 0);
        AddWarning.Apply(boss);
        int once = phase.Roar.HoldMs;
        AddWarning.Apply(boss);
        Assert.Equal(once, phase.Roar.HoldMs);
        phase.Roar.HoldMs = 4000;
        AddWarning.Apply(boss);
        Assert.Equal(4000, phase.Roar.HoldMs);
    }

    [Theory]
    [MemberData(nameof(TestBosses.AllFiles), MemberType = typeof(TestBosses))]
    public void No_circle_follows_the_player_around(string file)
    {
        var boss = StardewBaddies.Core.Data.BossLoader.Parse(File.ReadAllText(Path.Combine(RepoPaths.BossData, file)));
        Assert.All(boss.Attacks, a => Assert.False(a.Zone.Follows, $"{boss.Id}/{a.Id} follows the player: pin it where they stood (Zone.Pinned)"));
    }
}
