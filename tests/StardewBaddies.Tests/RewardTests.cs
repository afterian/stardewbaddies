using StardewBaddies.Core.Rewards;
using Xunit;

namespace StardewBaddies.Tests;

public class RewardTests
{
    private static string Dir => Path.Combine(RepoPaths.Root, "src", "StardewBaddies", "assets", "rewards");

    private static List<RewardSet> All() => Directory.GetFiles(Dir, "*.json").Select(f => RewardLoader.Parse(File.ReadAllText(f))).ToList();

    private static HashSet<string> Keys() => All().SelectMany(s => s.Items).Select(i => i.Key).ToHashSet();

    public static IEnumerable<object[]> Files() => Directory.GetFiles(Dir, "*.json").Select(f => new object[] { Path.GetFileName(f) });

    [Theory]
    [MemberData(nameof(Files))]
    public void Reward_file_is_valid(string file)
    {
        var set = RewardLoader.Parse(File.ReadAllText(Path.Combine(Dir, file)));
        Assert.Empty(RewardLoader.Validate(set, Keys()));
    }

    [Fact]
    public void Item_keys_are_unique_across_bosses()
    {
        var keys = All().SelectMany(s => s.Items).Select(i => i.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public void Every_boss_gives_a_wall_trophy_weapon_boots_and_hat()
    {
        foreach (var set in All())
            foreach (var kind in new[] { RewardKind.Furniture, RewardKind.Weapon, RewardKind.Boots, RewardKind.Hat })
                Assert.True(set.Items.Any(i => i.Kind == kind && i.Recipe.Count > 0), $"{set.Boss}: no craftable {kind}.");
    }

    [Fact]
    public void Every_sprite_exists_as_art_or_placeholder_with_the_right_size()
    {
        foreach (var item in All().SelectMany(s => s.Items))
        {
            string art = Path.Combine(RepoPaths.Root, "artwork", "exports", item.Sprite + ".png");
            string stand = Path.Combine(RepoPaths.Root, "src", "StardewBaddies", "assets", "placeholders", item.Sprite + ".png");
            string? png = File.Exists(art) ? art : File.Exists(stand) ? stand : null;
            Assert.True(png != null, $"{item.Key}: no {item.Sprite}.png in artwork/exports or assets/placeholders.");
            var expected = item.Kind switch
            {
                RewardKind.Hat => (20, 80),
                RewardKind.Furniture => (item.Width * 16, item.Height * 16),
                _ => (16, 16),
            };
            Assert.True(ArtTests.PngSize(png!) == expected, $"{item.Key}: {png} is {ArtTests.PngSize(png!)}, expected {expected}.");
        }
    }

    [Fact]
    public void Ingredients_use_full_ids_for_reward_items()
    {
        var item = new RewardItem { Key = "X", Recipe = new() { ["MudmawCore"] = 1, ["334"] = 3 } };
        Assert.Equal("p_MudmawCore 1 334 3", RewardLoader.IngredientString(item, new HashSet<string> { "MudmawCore" }, "p"));
    }

    [Fact]
    public void Unknown_ingredient_is_reported()
    {
        var set = new RewardSet { Boss = "B", Letter = "x", Items = { new RewardItem { Key = "A", Name = "A", Sprite = "a", Kind = RewardKind.Hat, Recipe = new() { ["Nope"] = 1 } } } };
        Assert.Contains(RewardLoader.Validate(set, new HashSet<string> { "A" }), p => p.Contains("Nope"));
    }

    [Fact]
    public void Category_ingredient_without_a_crafting_icon_is_reported()
    {
        var set = new RewardSet { Boss = "B", Letter = "x", Items = { new RewardItem { Key = "A", Name = "A", Sprite = "a", Kind = RewardKind.Hat, Recipe = new() { ["-79"] = 1, ["-5"] = 1 } } } };
        var problems = RewardLoader.Validate(set, new HashSet<string> { "A" });
        Assert.Contains(problems, p => p.Contains("-79"));
        Assert.DoesNotContain(problems, p => p.Contains("-5 "));
    }
}
