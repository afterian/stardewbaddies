using System.Text.Json;
using System.Text.Json.Serialization;

namespace StardewBaddies.Core.Rewards;

public enum RewardKind { Object, Weapon, Boots, Hat, Furniture }

/// <summary>One boss's reward items and their recipes. Loaded from assets/rewards/*.json.</summary>
public sealed class RewardSet
{
    /// <summary>The boss whose first kill teaches these recipes.</summary>
    public string Boss { get; set; } = "";

    /// <summary>The letter that arrives the morning after the first kill (vanilla mail markup allowed).</summary>
    public string Letter { get; set; } = "";

    public List<RewardItem> Items { get; set; } = new();
}

/// <summary>An item the mod adds. The game item ID is the mod prefix + "_" + Key.</summary>
public sealed class RewardItem
{
    public string Key { get; set; } = "";
    public RewardKind Kind { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>Art file name (no .png) in assets/sprites. When it isn't there yet, assets/placeholders is used.</summary>
    public string Sprite { get; set; } = "";
    public int Price { get; set; } = 100;

    // Weapons (Type: 0 stabbing sword, 1 dagger, 2 club or hammer, 3 slashing sword).
    public int WeaponType { get; set; } = 2;
    public int MinDamage { get; set; }
    public int MaxDamage { get; set; }
    public int Speed { get; set; }
    public float Knockback { get; set; } = 1;
    public float CritChance { get; set; } = 0.02f;
    public float CritMultiplier { get; set; } = 3;
    public int Precision { get; set; }
    public int WeaponDefense { get; set; }

    /// <summary>A unique effect handled in code ("mud-puddle" ...). Empty = none.</summary>
    public string Effect { get; set; } = "";

    // Boots.
    public int Defense { get; set; }
    public int Immunity { get; set; }

    /// <summary>Row in the game's shoe colour sheet, for how the boots look on the farmer.</summary>
    public int BootsColor { get; set; }

    // Furniture: wall trophies are paintings, sized in tiles.
    public int Width { get; set; } = 2;
    public int Height { get; set; } = 2;

    /// <summary>Crafting ingredients: object ID (vanilla number or a reward Key) to count. Empty = not craftable.</summary>
    public Dictionary<string, int> Recipe { get; set; } = new();
}

public static class RewardLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static RewardSet Parse(string json)
        => JsonSerializer.Deserialize<RewardSet>(json, Options) ?? throw new InvalidDataException("Empty reward file.");

    /// <summary>The crafting-recipe ingredient string ("766 30 335 2"), turning reward Keys into full item IDs.</summary>
    public static string IngredientString(RewardItem item, IReadOnlySet<string> rewardKeys, string prefix)
        => string.Join(" ", item.Recipe.Select(p => $"{(rewardKeys.Contains(p.Key) ? prefix + "_" + p.Key : p.Key)} {p.Value}"));

    /// <summary>Problems with a reward file. Pass every key from every reward file so recipes can use other bosses' trophies.</summary>
    public static List<string> Validate(RewardSet set, IReadOnlySet<string> allKeys)
    {
        var problems = new List<string>();
        string who = string.IsNullOrWhiteSpace(set.Boss) ? "(no boss)" : set.Boss;
        if (string.IsNullOrWhiteSpace(set.Boss)) problems.Add("Reward file has no Boss.");
        if (set.Items.Any(i => i.Recipe.Count > 0) && string.IsNullOrWhiteSpace(set.Letter))
            problems.Add($"{who}: has recipes but no Letter.");
        var seen = new HashSet<string>();
        foreach (var i in set.Items)
        {
            if (string.IsNullOrWhiteSpace(i.Key) || i.Key.Any(c => !char.IsLetterOrDigit(c)))
                problems.Add($"{who}: item key '{i.Key}' must be letters and digits only.");
            if (!seen.Add(i.Key)) problems.Add($"{who}: duplicate key {i.Key}.");
            if (string.IsNullOrWhiteSpace(i.Name)) problems.Add($"{who}/{i.Key}: no Name.");
            if (string.IsNullOrWhiteSpace(i.Sprite)) problems.Add($"{who}/{i.Key}: no Sprite.");
            if (i.Name.Contains('/') || i.Description.Contains('/')) problems.Add($"{who}/{i.Key}: '/' breaks the game's data format.");
            if (i.Kind == RewardKind.Weapon && (i.MinDamage <= 0 || i.MaxDamage < i.MinDamage))
                problems.Add($"{who}/{i.Key}: weapon damage {i.MinDamage}-{i.MaxDamage} is wrong.");
            if (i.Kind == RewardKind.Furniture && (i.Width is < 1 or > 4 || i.Height is < 1 or > 3))
                problems.Add($"{who}/{i.Key}: wall trophies are 1-4 tiles wide and 1-3 tall.");
            foreach (var (ingredient, count) in i.Recipe)
            {
                if (count <= 0) problems.Add($"{who}/{i.Key}: ingredient {ingredient} needs a count above 0.");
                if (!allKeys.Contains(ingredient) && !int.TryParse(ingredient, out _))
                    problems.Add($"{who}/{i.Key}: ingredient '{ingredient}' is neither a vanilla object number nor a reward key.");
                // The crafting menu only has icons and names for these categories; any other one draws the error item.
                if (int.TryParse(ingredient, out int n) && n < 0 && n is not (>= -6 and <= -1) && n != -777)
                    problems.Add($"{who}/{i.Key}: category ingredient {ingredient} shows as an error icon in the crafting menu; use an item number.");
            }
        }
        return problems;
    }
}
