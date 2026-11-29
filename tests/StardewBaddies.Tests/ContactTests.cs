using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;

namespace StardewBaddies.Tests;

/// <summary>Every hit should come from something the player can see coming.</summary>
public class ContactTests
{
    [Fact]
    public void Only_a_boss_walking_into_you_hurts_on_touch()
    {
        Assert.True(ContactRule.Hurts(BossState.Idle, walking: true));
        Assert.False(ContactRule.Hurts(BossState.Idle, walking: false)); // standing next to it to fight
        foreach (var s in new[] { BossState.Attacking, BossState.Staggered, BossState.Roaring, BossState.Flinching, BossState.Held, BossState.Asleep, BossState.Waking })
            Assert.False(ContactRule.Hurts(s, walking: true), $"{s}");
    }

    [Theory]
    [MemberData(nameof(TestBosses.AllFiles), MemberType = typeof(TestBosses))]
    public void No_circle_follows_the_player_around(string file)
    {
        var boss = StardewBaddies.Core.Data.BossLoader.Parse(File.ReadAllText(Path.Combine(RepoPaths.BossData, file)));
        Assert.All(boss.Attacks, a => Assert.False(a.Zone.Follows, $"{boss.Id}/{a.Id} follows the player: pin it where they stood (Zone.Pinned)"));
    }
}
