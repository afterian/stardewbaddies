namespace StardewBaddies.Core.Elites;

/// <summary>Elite (one affix), Champion (two, gold outline), Rare (three or more, a name and a crown, brings minions).</summary>
public enum EliteTier { Elite, Champion, Rare }

/// <summary>A rolled elite: its affixes (in roll order: the first sets the tint) and, for a rare, its name.</summary>
public sealed record EliteRoll(IReadOnlyList<string> Affixes, string? Name)
{
    public EliteTier Tier => TierFor(Affixes.Count);

    public static EliteTier TierFor(int affixes) => affixes >= 3 ? EliteTier.Rare : affixes == 2 ? EliteTier.Champion : EliteTier.Elite;

    /// <summary>For modData: "volatile,frost|Sootwhisker the Crackling".</summary>
    public string Serialize() => string.Join(",", Affixes) + (Name != null ? "|" + Name : "");

    public static EliteRoll? Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        int bar = raw.IndexOf('|');
        string list = bar >= 0 ? raw[..bar] : raw;
        var affixes = list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        return affixes.Count == 0 ? null : new EliteRoll(affixes, bar >= 0 ? raw[(bar + 1)..] : null);
    }
}

/// <summary>Rolls whether a new monster is an elite, and which affixes it gets. Any mix can come up, swingy on purpose.</summary>
public static class EliteRoller
{
    /// <summary>Rolls one monster. Null = a normal monster.</summary>
    public static EliteRoll? Roll(EliteSpawns spawns, IReadOnlyList<AffixDef> affixes, EliteWhere where, int depth, double chanceScale, Random random,
        ICollection<string>? disabled = null)
    {
        var band = spawns.BandFor(where, depth);
        if (band == null)
            return null;
        double chance = band.ChanceAt(depth) * Math.Max(0, chanceScale);
        if (random.NextDouble() >= chance)
            return null;
        int count = PickCount(band.Affixes, random);
        return RollAffixes(spawns, affixes, count, random, disabled);
    }

    /// <summary>Picks how many affixes from weights for 1, 2, 3 ...</summary>
    public static int PickCount(IReadOnlyList<int> weights, Random random)
    {
        int total = weights.Sum(w => Math.Max(0, w));
        if (total <= 0)
            return 1;
        int r = random.Next(total);
        for (int i = 0; i < weights.Count; i++)
        {
            r -= Math.Max(0, weights[i]);
            if (r < 0)
                return i + 1;
        }
        return 1;
    }

    /// <summary>Picks <paramref name="count"/> different affixes by weight, skipping banned pairs and turned-off affixes.</summary>
    public static EliteRoll? RollAffixes(EliteSpawns spawns, IReadOnlyList<AffixDef> affixes, int count, Random random, ICollection<string>? disabled = null)
    {
        var pool = affixes.Where(a => a.Weight > 0 && (disabled == null || !disabled.Contains(a.Id, StringComparer.OrdinalIgnoreCase))).ToList();
        var chosen = new List<AffixDef>();
        while (chosen.Count < count)
        {
            var fits = pool.Where(a => !chosen.Contains(a) && !chosen.Any(c => IsBanned(spawns, a.Id, c.Id))).ToList();
            if (fits.Count == 0)
                break;
            int total = fits.Sum(a => a.Weight);
            int r = random.Next(total);
            foreach (var a in fits)
            {
                r -= a.Weight;
                if (r < 0)
                {
                    chosen.Add(a);
                    break;
                }
            }
        }
        if (chosen.Count == 0)
            return null;
        string? name = EliteRoll.TierFor(chosen.Count) == EliteTier.Rare ? EliteNames.Make(random, chosen[0]) : null;
        return new EliteRoll(chosen.Select(a => a.Id).ToList(), name);
    }

    public static bool IsBanned(EliteSpawns spawns, string a, string b)
        => spawns.Banned.Any(pair => pair.Count == 2
            && ((pair[0].Equals(a, StringComparison.OrdinalIgnoreCase) && pair[1].Equals(b, StringComparison.OrdinalIgnoreCase))
             || (pair[0].Equals(b, StringComparison.OrdinalIgnoreCase) && pair[1].Equals(a, StringComparison.OrdinalIgnoreCase))));
}

/// <summary>Names for rares: a made-up first name plus the first affix's epithet ("Mossknuckle the Swift").</summary>
public static class EliteNames
{
    public static readonly string[] Starts =
    {
        "Gloom", "Grit", "Moss", "Cinder", "Pebble", "Murk", "Bramble", "Soot", "Fizz", "Rumble",
        "Nettle", "Crag", "Dust", "Glum", "Sludge", "Thistle", "Grub", "Lump", "Wobble", "Clod",
    };

    public static readonly string[] Ends =
    {
        "tooth", "belly", "wick", "snout", "whisker", "bottom", "knuckle", "nose", "toes", "chin",
        "gut", "lump", "fang", "hide", "nibble", "beard", "elbow", "socks", "brow", "wart",
    };

    public static string Make(Random random, AffixDef first)
    {
        string name = Starts[random.Next(Starts.Length)] + Ends[random.Next(Ends.Length)];
        return string.IsNullOrWhiteSpace(first.Epithet) ? name : $"{name} {first.Epithet}";
    }
}

/// <summary>An elite's combined stat changes: the depth band's boosts times every affix's.</summary>
public sealed record EliteStats(double Health, double Damage, int Defense, int Speed, bool NoKnockback, float Scale, int SlowMs, double HealOnHit, int WardRefreshMs)
{
    public static EliteStats For(EliteBand? band, IReadOnlyList<AffixDef> affixes)
    {
        double health = band?.Health ?? 1, damage = band?.Damage ?? 1;
        int defense = 0, speed = 0, slow = 0, ward = 0;
        bool noKnockback = false;
        double heal = 0;
        foreach (var a in affixes)
        {
            health *= a.HealthMult;
            damage *= a.DamageMult;
            defense += a.Defense;
            speed += a.Speed;
            noKnockback |= a.NoKnockback;
            slow = Math.Max(slow, a.SlowMs);
            heal += a.HealOnHit;
            if (a.WardRefreshMs > 0)
                ward = ward == 0 ? a.WardRefreshMs : Math.Min(ward, a.WardRefreshMs);
        }
        float scale = EliteRoll.TierFor(affixes.Count) switch { EliteTier.Rare => 1.25f, EliteTier.Champion => 1.15f, _ => 1.1f };
        return new EliteStats(health, damage, defense, speed, noKnockback, scale, slow, heal, ward);
    }

    /// <summary>An attack's damage: the monster's own hit (at least <paramref name="floor"/>) times the boosts and the ability's percentage.</summary>
    public int AttackDamage(int monsterDamage, int percent, int floor = 8)
        => percent <= 0 ? 0 : Math.Max(1, (int)Math.Round(Math.Max(monsterDamage, floor) * Damage * percent / 100.0));
}
