using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Data;
using StardewBaddies.Core.Scaling;
using StardewBaddies.Core.Zones;

namespace StardewBaddies.Tests;

public class FairnessTests
{
    [Fact]
    public void MeasuredSpeedsMatchTheGame()
    {
        Assert.Equal(316.8, PlayerMovement.WalkPxPerSecond, 3);
        Assert.Equal(4.95, PlayerMovement.WalkTilesPerSecond, 2);
        Assert.Equal(1.875, PlayerMovement.SwingTilesPerSecond, 3);
    }

    [Fact]
    public void SingleTileNeedsReactionPlusSwing()
    {
        // 0.5 tile to the edge + 0.25 body = 0.75 tiles, all covered at swing speed in 400 ms.
        Assert.Equal(750, FairnessRule.RequiredMs(new ZoneDef { Radius = 0 }.EscapeTiles));
    }

    [Fact]
    public void ThreeByThreeCircleNeedsAboutNinetyFiveHundredths()
    {
        int need = FairnessRule.RequiredMs(new ZoneDef { Radius = 1 }.EscapeTiles);
        Assert.InRange(need, 945, 960);
    }

    [Theory]
    [MemberData(nameof(TestBosses.AllFiles), MemberType = typeof(TestBosses))]
    public void EveryBossFileIsValidAndFair(string file)
    {
        var boss = BossLoader.Parse(File.ReadAllText(Path.Combine(RepoPaths.BossData, file)));
        var problems = BossLoader.Validate(boss);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [MemberData(nameof(TestBosses.AllFiles), MemberType = typeof(TestBosses))]
    public void EveryAttackStaysFairAtEveryDifficulty(string file)
    {
        var boss = BossLoader.Parse(File.ReadAllText(Path.Combine(RepoPaths.BossData, file)));
        foreach (var level in Enum.GetValues<DifficultyLevel>())
        {
            double scale = Difficulty.For(level).HoldScale;
            foreach (var a in boss.Attacks.Where(a => a.Damage > 0))
            {
                int given = a.Zone.Follows
                    ? a.ScaledHold(scale)
                    : a.WindupMs + a.ScaledTrack(scale) + a.ScaledHold(scale);
                Assert.True(given >= FairnessRule.RequiredMs(a.Zone.EscapeTiles), $"{boss.Id}/{a.Id} at {level}: {given} ms");
            }
        }
    }

    [Fact]
    public void SoulsHoldIsClampedToTheRule()
    {
        // A circle that follows the player only counts its locked hold, so Souls' short hold is clamped up to the rule.
        var flop = TestBosses.Load("Mudmaw").Attacks.Single(a => a.Id == "belly-flop");
        flop.Zone.Pinned = false;
        Assert.Equal(800, (int)Math.Round(flop.HoldMs * Difficulty.Souls.HoldScale));
        Assert.Equal(FairnessRule.RequiredMs(flop.Zone.EscapeTiles), flop.ScaledHold(Difficulty.Souls.HoldScale));
        Assert.Equal(1500, flop.ScaledHold(Difficulty.Relaxed.HoldScale));
    }
}
