namespace StardewBaddies.Core.Elites;

/// <summary>Where a monster lives. Depth is the mine floor, the Skull Cavern floor (1 = the first), or the Volcano level.</summary>
public enum EliteWhere { Mines, DangerousMines, SkullCavern, Volcano }

/// <summary>Elite odds and boosts for one depth range.</summary>
public sealed class EliteBand
{
    public EliteWhere Where { get; set; }
    public int From { get; set; }
    public int To { get; set; } = int.MaxValue;

    /// <summary>Chance a monster here is an elite, at <see cref="From"/>.</summary>
    public double Chance { get; set; }

    /// <summary>Added per floor past <see cref="From"/>, up to <see cref="MaxChance"/>.</summary>
    public double ChancePerFloor { get; set; }
    public double MaxChance { get; set; } = 1;

    /// <summary>Weights for rolling 1, 2, 3, 4 ... affixes. [90, 10] = mostly one, sometimes two.</summary>
    public List<int> Affixes { get; set; } = new() { 1 };

    /// <summary>Health and damage boosts for every elite here (affixes multiply on top).</summary>
    public double Health { get; set; } = 1;
    public double Damage { get; set; } = 1;

    public bool Covers(EliteWhere where, int depth) => Where == where && depth >= From && depth <= To;

    public double ChanceAt(int depth) => Math.Min(MaxChance, Chance + ChancePerFloor * Math.Max(0, depth - From));
}

/// <summary>assets/elites/spawns.json: where elites show up, what they drop, and the slam every elite has.</summary>
public sealed class EliteSpawns
{
    public List<EliteBand> Bands { get; set; } = new();

    /// <summary>Affix pairs that never roll together. Empty by default: the weirder the mix, the better.</summary>
    public List<List<string>> Banned { get; set; } = new();

    /// <summary>Every elite's own attack, replacing the touch damage it no longer does.</summary>
    public EliteAbilityDef Smack { get; set; } = new();

    /// <summary>Elite chance by difficulty (Relaxed, Normal, Souls).</summary>
    public Dictionary<string, double> DifficultyChance { get; set; } = new();

    /// <summary>Chance of Elite Essence by tier (Elite, Champion, Rare).</summary>
    public Dictionary<string, double> Essence { get; set; } = new();

    /// <summary>Extra rolls of the monster's own loot by tier.</summary>
    public Dictionary<string, int> ExtraLoot { get; set; } = new();

    /// <summary>A rare brings this many nearby monsters along as minions, each sharing one of its affixes ([min, max]).</summary>
    public List<int> Minions { get; set; } = new() { 1, 2 };

    /// <summary>Minions are picked from monsters at most this far from the rare (tiles).</summary>
    public double MinionRange { get; set; } = 7;

    public EliteBand? BandFor(EliteWhere where, int depth) => Bands.FirstOrDefault(b => b.Covers(where, depth));

    public double ChanceScale(string difficulty) => DifficultyChance.TryGetValue(difficulty, out double v) ? v : 1;
}
