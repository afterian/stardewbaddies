using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Elites;
using StardewBaddies.Core.Scaling;

namespace StardewBaddies.Tests;

public class EliteTests
{
    private static string Dir => Path.Combine(RepoPaths.Root, "src", "StardewBaddies", "assets", "elites");
    private static List<AffixDef> Affixes() => EliteLoader.ParseAffixes(File.ReadAllText(Path.Combine(Dir, "affixes.json")));
    private static EliteSpawns Spawns() => EliteLoader.ParseSpawns(File.ReadAllText(Path.Combine(Dir, "spawns.json")));

    [Fact]
    public void EliteDataIsValidAndFair()
    {
        var problems = EliteLoader.Validate(Spawns(), Affixes());
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void EveryAbilityWarnsLongEnoughAtEveryDifficulty()
    {
        foreach (var (owner, ab) in EliteLoader.AllAbilities(Spawns(), Affixes()).Where(x => EliteLoader.Hurts(x.Ability)))
            foreach (var level in Enum.GetValues<DifficultyLevel>())
            {
                int given = EliteLoader.WarnMs(ab, Difficulty.For(level).HoldScale);
                Assert.True(given >= FairnessRule.RequiredMs(ab.Attack.Zone.EscapeTiles), $"{owner}/{ab.Kind} at {level}: {given} ms");
            }
    }

    [Fact]
    public void LingerOnlyHazardsAreClampedOnSouls()
    {
        var trail = Affixes().Single(a => a.Id == "molten").Abilities.Single(a => a.Kind == AbilityKind.Trail);
        Assert.Equal(0, trail.Attack.Damage);
        Assert.Equal(FairnessRule.RequiredMs(trail.Attack.Zone.EscapeTiles), EliteLoader.WarnMs(trail, Difficulty.Souls.HoldScale));
    }

    [Fact]
    public void TenAffixesWithTheirOwnIcons()
    {
        var affixes = Affixes();
        Assert.Equal(10, affixes.Count);
        Assert.Equal(affixes.Count, affixes.Select(a => a.Icon).Distinct().Count());
        Assert.All(affixes, a => Assert.InRange(a.Icon, 0, 9)); // ui-elite-icons.png has 10
    }

    [Theory]
    [InlineData(EliteWhere.Mines, 1)]
    [InlineData(EliteWhere.Mines, 40)]
    [InlineData(EliteWhere.Mines, 79)]
    [InlineData(EliteWhere.Volcano, 5)] // the dwarf's rest stop
    public void NoElitesInTheChillParts(EliteWhere where, int depth)
    {
        var spawns = Spawns();
        var affixes = Affixes();
        var random = new Random(1);
        for (int i = 0; i < 2000; i++)
            Assert.Null(EliteRoller.Roll(spawns, affixes, where, depth, 1.3, random));
    }

    [Fact]
    public void RareInTheLateMinesCommonInSkullCavernAndVolcano()
    {
        var spawns = Spawns();
        var affixes = Affixes();
        double Rate(EliteWhere where, int depth)
        {
            var random = new Random(7);
            int n = 20000, hits = 0;
            for (int i = 0; i < n; i++)
                if (EliteRoller.Roll(spawns, affixes, where, depth, 1.0, random) != null)
                    hits++;
            return hits / (double)n;
        }
        double mines85 = Rate(EliteWhere.Mines, 85), mines115 = Rate(EliteWhere.Mines, 115);
        double skull10 = Rate(EliteWhere.SkullCavern, 10), skull150 = Rate(EliteWhere.SkullCavern, 150), volcano8 = Rate(EliteWhere.Volcano, 8);
        Assert.InRange(mines85, 0.01, 0.03);
        Assert.InRange(mines115, 0.03, 0.05);
        Assert.True(skull10 > 2 * mines115, $"skull {skull10} vs mines {mines115}");
        Assert.True(skull150 > skull10);
        Assert.InRange(skull150, 0.2, 0.31);
        Assert.InRange(volcano8, 0.2, 0.3);
    }

    [Fact]
    public void DeepRollsReachEveryTierAndWeirdMixes()
    {
        var spawns = Spawns();
        var affixes = Affixes();
        var random = new Random(3);
        var counts = new int[5];
        var pairs = new HashSet<string>();
        for (int i = 0; i < 20000; i++)
        {
            var roll = EliteRoller.Roll(spawns, affixes, EliteWhere.SkullCavern, 120, 1.0, random);
            if (roll == null)
                continue;
            counts[roll.Affixes.Count]++;
            Assert.Equal(roll.Affixes.Count, roll.Affixes.Distinct().Count());
            Assert.Equal(roll.Tier == EliteTier.Rare, roll.Name != null);
            if (roll.Affixes.Count >= 2)
                pairs.Add(string.Join("+", roll.Affixes.Take(2).OrderBy(a => a)));
        }
        Assert.All(new[] { 1, 2, 3, 4 }, n => Assert.True(counts[n] > 0, $"no {n}-affix elites"));
        Assert.True(pairs.Count >= 40, $"only {pairs.Count} different pairs"); // 45 possible
    }

    [Fact]
    public void BannedPairsNeverRollTogether()
    {
        var spawns = Spawns();
        spawns.Banned.Add(new List<string> { "vampiric", "warded" });
        var affixes = Affixes();
        var random = new Random(5);
        for (int i = 0; i < 5000; i++)
        {
            var roll = EliteRoller.RollAffixes(spawns, affixes, 4, random);
            Assert.False(roll!.Affixes.Contains("vampiric") && roll.Affixes.Contains("warded"));
        }
    }

    [Fact]
    public void TurnedOffAffixesNeverRoll()
    {
        var random = new Random(9);
        for (int i = 0; i < 2000; i++)
            Assert.DoesNotContain("volatile", EliteRoller.RollAffixes(Spawns(), Affixes(), 3, random, new[] { "Volatile" })!.Affixes);
    }

    [Fact]
    public void RollSurvivesModData()
    {
        var roll = new EliteRoll(new[] { "volatile", "frost", "brutal" }, "Sootwhisker the Crackling");
        var back = EliteRoll.Parse(roll.Serialize())!;
        Assert.Equal(roll.Affixes, back.Affixes);
        Assert.Equal(roll.Name, back.Name);
        Assert.Equal(EliteTier.Rare, back.Tier);
        Assert.Null(EliteRoll.Parse(""));
        Assert.Equal(EliteTier.Champion, EliteRoll.Parse("swift,molten")!.Tier);
    }

    [Fact]
    public void StatsStackAcrossAffixes()
    {
        var affixes = Affixes();
        var band = Spawns().BandFor(EliteWhere.SkullCavern, 10)!;
        var picked = affixes.Where(a => a.Id is "bulwark" or "brutal" or "frost").ToList();
        var stats = EliteStats.For(band, picked);
        Assert.Equal(band.Health * 2.5 * 1.2, stats.Health, 3);
        Assert.Equal(band.Damage * 1.75, stats.Damage, 3);
        Assert.True(stats.NoKnockback);
        Assert.Equal(2000, stats.SlowMs);
        Assert.Equal(1.25f, stats.Scale);
        // A monster that hits for 10 slams for 10 x 1.2 x 1.75 = 21.
        Assert.Equal(21, stats.AttackDamage(10, 100));
        Assert.Equal(0, stats.AttackDamage(10, 0));
        // Monsters that don't hit on their own (shamans) still get a base.
        Assert.Equal(17, stats.AttackDamage(0, 100));
    }

    [Fact]
    public void HazardWarnsStrikesOnceThenTicks()
    {
        var h = new Hazard { WarnMs = 800, LingerMs = 3000, TickMs = 700, Tiles = { (1, 2) } };
        Assert.Equal(HazardPhase.Warn, h.Phase);
        var (struck, ticks) = h.Advance(500);
        Assert.False(struck);
        Assert.Equal(0, ticks);
        (struck, _) = h.Advance(400);
        Assert.True(struck);
        Assert.Equal(HazardPhase.Strike, h.Phase);
        int total = 0, strikes = 0;
        while (h.Phase != HazardPhase.Done)
        {
            var r = h.Advance(16);
            total += r.Ticks;
            strikes += r.Struck ? 1 : 0;
        }
        Assert.Equal(0, strikes);
        Assert.Equal(5, total); // at 0, 700, 1400, 2100, 2800 ms into the 3000 ms burn
    }

    [Fact]
    public void HazardsSurviveModData()
    {
        var hs = new[]
        {
            new Hazard { Id = 3, Kind = "bolt", WarnMs = 1200, Elapsed = 400, FromX = 640, FromY = 128, Tiles = { (4, 5), (5, 5) } },
            new Hazard { Id = 4, Kind = "burn", WarnMs = 800, LingerMs = 3000, Tiles = { (-1, 0) } },
        };
        var back = Hazard.ParseAll(Hazard.SerializeAll(hs));
        Assert.Equal(2, back.Count);
        Assert.Equal("bolt", back[0].Kind);
        Assert.Equal(400, back[0].Elapsed);
        Assert.Equal(640, back[0].FromX);
        Assert.Equal(new List<(int, int)> { (4, 5), (5, 5) }, back[0].Tiles);
        Assert.Equal(3000, back[1].LingerMs);
        Assert.Empty(Hazard.ParseAll(""));
    }

    [Fact]
    public void TintKeepsShadingAndOutlinesInsideFrames()
    {
        // Two 2x1 frames side by side: [dark, clear] [clear, light].
        byte[] px =
        {
            40, 40, 40, 255, 0, 0, 0, 0,
            0, 0, 0, 0, 220, 220, 220, 255,
        };
        EliteTint.Apply(px, 4, 1, (79, 184, 255), outline: true, frameWidth: 2, frameHeight: 1);
        // Shading survives: the light pixel stays lighter than the dark one, and both move toward blue.
        Assert.True(px[12 + 2] > px[2]);
        Assert.True(px[2] > px[0]);
        // Frame 1's clear pixel borders its own solid pixel: outlined. Frame 2's clear pixel only borders frame 1's
        // clear one and its own solid one: outlined from its own frame.
        Assert.Equal(255, px[4 + 3]);
        Assert.Equal(EliteTint.Gold.R, px[4]);
        Assert.Equal(255, px[8 + 3]);
    }

    [Fact]
    public void RareNamesAreMadeUp()
    {
        var random = new Random(2);
        var swift = Affixes().Single(a => a.Id == "swift");
        string name = EliteNames.Make(random, swift);
        Assert.EndsWith(" the Swift", name);
        Assert.Contains(EliteNames.Starts, s => name.StartsWith(s));
    }
}
