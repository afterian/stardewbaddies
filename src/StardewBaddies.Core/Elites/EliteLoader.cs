using System.Text.Json;
using System.Text.Json.Serialization;
using StardewBaddies.Core.Combat;

namespace StardewBaddies.Core.Elites;

/// <summary>Reads and checks assets/elites/affixes.json and spawns.json.</summary>
public static class EliteLoader
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static List<AffixDef> ParseAffixes(string json)
        => JsonSerializer.Deserialize<List<AffixDef>>(json, Options) ?? new List<AffixDef>();

    public static EliteSpawns ParseSpawns(string json)
        => JsonSerializer.Deserialize<EliteSpawns>(json, Options) ?? new EliteSpawns();

    /// <summary>The ground warning an ability gives at a difficulty: windup plus the scaled hold (never below the fairness rule).</summary>
    public static int WarnMs(EliteAbilityDef ability, double holdScale)
    {
        var atk = ability.Attack;
        int given = atk.WindupMs + Math.Max(0, (int)Math.Round(atk.HoldMs * holdScale));
        return Hurts(ability) ? Math.Max(given, FairnessRule.RequiredMs(atk.Zone.EscapeTiles)) : given;
    }

    /// <summary>The ability can hurt: on the strike, or while it lingers (a burning tile).</summary>
    public static bool Hurts(EliteAbilityDef ability) => ability.Attack.Damage > 0 || ability.LingerDamage > 0;

    /// <summary>Every ability, including the smack every elite has.</summary>
    public static IEnumerable<(string Owner, EliteAbilityDef Ability)> AllAbilities(EliteSpawns spawns, IEnumerable<AffixDef> affixes)
        => new[] { ("smack", spawns.Smack) }.Concat(affixes.SelectMany(a => a.Abilities.Select(ab => (a.Id, ab))));

    /// <summary>Problems that would make an elite broken or unfair. Empty = good.</summary>
    public static List<string> Validate(EliteSpawns spawns, IReadOnlyList<AffixDef> affixes)
    {
        var problems = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in affixes)
        {
            if (string.IsNullOrWhiteSpace(a.Id)) problems.Add("An affix has no Id.");
            else if (!ids.Add(a.Id)) problems.Add($"Affix {a.Id} is listed twice.");
            if (string.IsNullOrWhiteSpace(a.Name)) problems.Add($"{a.Id}: no Name.");
            if (a.HealthMult <= 0 || a.DamageMult <= 0) problems.Add($"{a.Id}: multipliers must be above 0.");
            if (a.Icon < 0) problems.Add($"{a.Id}: Icon can't be negative.");
            if (!a.Color.StartsWith('#') || a.Color.Length != 7) problems.Add($"{a.Id}: Color must look like #RRGGBB.");
        }
        foreach (var pair in spawns.Banned)
            if (pair.Count != 2 || pair.Any(p => !ids.Contains(p)))
                problems.Add($"Banned pair [{string.Join(", ", pair)}] must name two known affixes.");
        if (spawns.Smack.Kind != AbilityKind.Smack) problems.Add("Smack must have Kind Smack.");
        foreach (var b in spawns.Bands)
        {
            if (b.From > b.To) problems.Add($"Band {b.Where} {b.From}-{b.To}: From is after To.");
            if (b.Chance < 0 || b.Chance > 1 || b.MaxChance > 1) problems.Add($"Band {b.Where} {b.From}-{b.To}: chances must be 0-1.");
            if (b.Affixes.Count == 0 || b.Affixes.Sum() <= 0) problems.Add($"Band {b.Where} {b.From}-{b.To}: needs affix count weights.");
            if (b.Health <= 0 || b.Damage <= 0) problems.Add($"Band {b.Where} {b.From}-{b.To}: boosts must be above 0.");
        }
        foreach (var (owner, ab) in AllAbilities(spawns, affixes))
        {
            var atk = ab.Attack;
            if (atk.WindupMs < 0 || atk.HoldMs < 0) problems.Add($"{owner}/{ab.Kind}: negative time.");
            if (ab.EveryMs <= 0 && ab.Kind is AbilityKind.Smack or AbilityKind.Bolt or AbilityKind.Trail) problems.Add($"{owner}/{ab.Kind}: EveryMs must be above 0.");
            if (atk.Zone.Follows) problems.Add($"{owner}/{ab.Kind}: elite zones are always pinned where they start.");
            if (ab.Harmless && (atk.Damage > 0 || ab.LingerDamage > 0)) problems.Add($"{owner}/{ab.Kind}: summon marks don't hurt; set Damage to 0.");
            if (ab.LingerDamage > 0 && (ab.LingerMs <= 0 || ab.TickMs <= 0)) problems.Add($"{owner}/{ab.Kind}: lingering damage needs LingerMs and TickMs.");
            // The data must be fair at Normal without help; harder difficulties are clamped to the rule (WarnMs).
            if (Hurts(ab))
            {
                int given = atk.WindupMs + atk.HoldMs;
                int need = FairnessRule.RequiredMs(atk.Zone.EscapeTiles);
                if (given < need)
                    problems.Add($"{owner}/{ab.Kind}: unfair at Normal: warns {given} ms, needs {need} ms.");
            }
        }
        return problems;
    }
}

/// <summary>
/// Recolours a monster sheet for an elite (RGBA bytes): each pixel moves toward the affix colour at its own brightness,
/// so the shading survives. Champions and rares get a gold outline inside each frame.
/// </summary>
public static class EliteTint
{
    public const double Strength = 0.6;
    public static readonly (byte R, byte G, byte B) Gold = (255, 210, 74);

    public static void Apply(byte[] rgba, int width, int height, (byte R, byte G, byte B) color, bool outline, int frameWidth = 16, int frameHeight = 16)
    {
        for (int i = 0; i + 3 < rgba.Length; i += 4)
        {
            if (rgba[i + 3] == 0)
                continue;
            double l = (0.3 * rgba[i] + 0.59 * rgba[i + 1] + 0.11 * rgba[i + 2]) / 255.0;
            double k = 0.35 + 0.9 * l;
            rgba[i] = Mix(rgba[i], color.R * k);
            rgba[i + 1] = Mix(rgba[i + 1], color.G * k);
            rgba[i + 2] = Mix(rgba[i + 2], color.B * k);
        }
        if (outline)
            Outline(rgba, width, height, Math.Max(1, frameWidth), Math.Max(1, frameHeight));
    }

    private static byte Mix(byte from, double to) => (byte)Math.Clamp(Math.Round(from + (Math.Min(255, to) - from) * Strength), 0, 255);

    /// <summary>Gold on every see-through pixel next to a solid one in the same frame.</summary>
    public static void Outline(byte[] rgba, int width, int height, int frameWidth, int frameHeight)
    {
        bool Solid(int x, int y) => x >= 0 && y >= 0 && x < width && y < height && rgba[(y * width + x) * 4 + 3] > 128;
        var add = new List<int>();
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (rgba[(y * width + x) * 4 + 3] > 0)
                    continue;
                int fx = x / frameWidth, fy = y / frameHeight;
                bool Same(int nx, int ny) => nx / frameWidth == fx && ny / frameHeight == fy;
                if ((x > 0 && Same(x - 1, y) && Solid(x - 1, y)) || (Same(x + 1, y) && Solid(x + 1, y))
                    || (y > 0 && Same(x, y - 1) && Solid(x, y - 1)) || (Same(x, y + 1) && Solid(x, y + 1)))
                    add.Add((y * width + x) * 4);
            }
        foreach (int i in add)
        {
            rgba[i] = Gold.R;
            rgba[i + 1] = Gold.G;
            rgba[i + 2] = Gold.B;
            rgba[i + 3] = 255;
        }
    }
}
