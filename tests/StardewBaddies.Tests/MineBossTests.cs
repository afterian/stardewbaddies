using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Data;
using StardewBaddies.Core.Rewards;
using StardewBaddies.Core.Scaling;
using StardewBaddies.Core.Zones;

namespace StardewBaddies.Tests;

/// <summary>The mine bosses on floors 10-120 and the mechanics added for them.</summary>
public class MineBossTests
{
    private static readonly string[] Roster =
        { "Mudmaw", "Rootmother", "Rustvow", "Rimeback", "Glasswing", "Choir", "Grindstone", "Cindershell", "EmberTwins", "Wyrmling", "Warden", "DeepHeart" };

    [Fact]
    public void Every_tenth_floor_has_one_boss_and_they_get_tougher()
    {
        var bosses = Roster.Select(TestBosses.Load).ToList();
        for (int i = 0; i < bosses.Count; i++)
            Assert.Equal((i + 1) * 10, bosses[i].MineLevel);
        for (int i = 1; i < bosses.Count; i++)
        {
            Assert.True(bosses[i].Health > bosses[i - 1].Health, $"{bosses[i].Id} should have more health than {bosses[i - 1].Id}");
            Assert.True(bosses[i].Attacks.Max(a => a.Damage) >= bosses[i - 1].Attacks.Max(a => a.Damage) - 2,
                $"{bosses[i].Id}'s biggest hit should not be much smaller than {bosses[i - 1].Id}'s");
        }
    }

    [Fact]
    public void Every_mine_boss_has_a_reward_set_with_its_trophy_in_every_recipe()
    {
        string dir = Path.Combine(RepoPaths.Root, "src", "StardewBaddies", "assets", "rewards");
        foreach (string id in Roster)
        {
            var set = RewardLoader.Parse(File.ReadAllText(Path.Combine(dir, id.ToLowerInvariant() + ".json")));
            var boss = TestBosses.Load(id);
            string trophy = boss.Drops[0].ItemId.Split('_').Last();
            Assert.Contains(set.Items, i => i.Key == trophy);
            foreach (var item in set.Items.Where(i => i.Kind != RewardKind.Object))
                Assert.True(item.Recipe.ContainsKey(trophy), $"{id}/{item.Key} isn't crafted from {trophy}");
        }
    }

    [Fact]
    public void Bar_is_a_row_through_the_centre_whatever_the_facing()
    {
        var bar = new ZoneDef { Shape = ZoneShape.Bar, Length = 3, Width = 1 };
        Assert.Equal(7, bar.Tiles(0).Count);
        Assert.Equal(bar.Tiles(0).OrderBy(t => t).ToList(), bar.Tiles(1).OrderBy(t => t).ToList());
        Assert.All(bar.Tiles(2), t => Assert.Equal(0, t.Y));
    }

    [Fact]
    public void Gap_leaves_the_middle_of_a_lane_safe()
    {
        var lanes = new ZoneDef { Shape = ZoneShape.Line, Length = 4, Width = 3, Gap = 1 };
        var tiles = lanes.Tiles(2);
        Assert.DoesNotContain((0, 2), tiles);
        Assert.Contains((-1, 2), tiles);
        Assert.Contains((1, 2), tiles);
        // Each lane is one tile wide, so it's as quick to leave as a single tile.
        Assert.Equal(new ZoneDef { Radius = 0 }.EscapeTiles, lanes.EscapeTiles);
    }

    [Fact]
    public void Wing_shield_turns_hits_away_until_it_opens_then_she_is_open()
    {
        var def = TestBosses.Load("Glasswing");
        def.Attacks.RemoveAll(a => a.Id != "wing-shield");
        var b = new BossBrain(def, Difficulty.Normal, 1);
        b.Wake();
        for (int t = 0; t < 4000 && b.Current == null; t += 16)
            b.Step(16, 2, 1);
        Assert.Equal("wing-shield", b.Current!.Id);
        Assert.Equal(0, b.DamageTakenMultiplier);
        var shield = b.Current;
        int recovery = AttackTimeline.StartOf(shield, Beat.Recovery, b.HoldScale);
        while (b.Elapsed < recovery + 50)
            b.Step(16, 2, 1);
        Assert.Equal(1.5, b.DamageTakenMultiplier);
    }

    [Fact]
    public void Lead_must_name_a_member()
    {
        var def = TestBosses.Load("Choir");
        Assert.Empty(BossLoader.Validate(def));
        def.Attacks[0].Lead = "bass";
        Assert.Contains(BossLoader.Validate(def), p => p.Contains("bass"));
    }

    [Fact]
    public void Rustvow_combo_comes_only_after_half_health_and_chains_three_swings()
    {
        var def = TestBosses.Load("Rustvow");
        var first = def.Attacks.Single(a => a.Id == "combo-1");
        Assert.Equal(1, first.FromPhase);
        Assert.Equal("combo-2", first.FollowUp);
        Assert.Equal("combo-3", def.Attacks.Single(a => a.Id == "combo-2").FollowUp);
        // The gap after each swing outlasts the hit invincibility, so a player who was hit can still react.
        Assert.All(def.Attacks.Where(a => a.Id.StartsWith("combo")), a => Assert.True(a.WindupMs + a.HoldMs >= 1000));
    }
}
