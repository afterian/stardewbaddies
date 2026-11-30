using StardewBaddies.Core.Combat;

namespace StardewBaddies.Core.Elites;

/// <summary>What an elite ability does when it fires. Every one that hurts is marked on the ground first.</summary>
public enum AbilityKind
{
    /// <summary>The elite braces and slams the tiles around itself (every elite has one; touching it never hurts).</summary>
    Smack,

    /// <summary>Charges with crackling static, then lightning strikes the marked tiles under the player and a few hops nearby.</summary>
    Bolt,

    /// <summary>Leaves a tile behind as it walks: it smoulders (the warning), then burns for a while.</summary>
    Trail,

    /// <summary>On death: the marked ring around the body bursts after a warning.</summary>
    DeathBlast,

    /// <summary>Once, at low health: rune marks on the ground, then normal monsters of its kind come up there.</summary>
    Summon,

    /// <summary>On death: split marks, then two half-size normal copies come up there.</summary>
    Split,
}

/// <summary>One elite ability: when it fires and the telegraphed attack it makes.</summary>
public sealed class EliteAbilityDef
{
    public AbilityKind Kind { get; set; }

    /// <summary>
    /// Timing and shape. The warning on the ground lasts WindupMs + the scaled HoldMs (never below the fairness rule).
    /// Damage is a percentage of the elite's base damage (100 = the monster's own hit, after depth and affix boosts).
    /// </summary>
    public AttackDef Attack { get; set; } = new();

    /// <summary>Time between uses.</summary>
    public int EveryMs { get; set; } = 3000;

    /// <summary>Used only when a player is at most this many tiles away.</summary>
    public double Range { get; set; } = 1.6;

    /// <summary>Bolt: extra lightning hops near the target.</summary>
    public int Chains { get; set; }

    /// <summary>Bolt: hops land this many tiles from the target (at least 2, so they never stack on it).</summary>
    public int ChainSpread { get; set; } = 3;

    /// <summary>Trail: how long a tile burns after its warning, and the damage (percent) each tick while you stand on it.</summary>
    public int LingerMs { get; set; }
    public int TickMs { get; set; } = 800;
    public int LingerDamage { get; set; }

    /// <summary>Summon and Split: how many monsters come up.</summary>
    public int Count { get; set; } = 2;

    /// <summary>Summon: fires once when health drops to this fraction.</summary>
    public double AtHealth { get; set; } = 0.5;

    /// <summary>Kinds that don't hurt (they only warn where monsters will come up).</summary>
    public bool Harmless => Kind is AbilityKind.Summon or AbilityKind.Split;
}

/// <summary>
/// An elite affix: a tint, an icon, stat changes and abilities. Elites roll one or more at random, so any mix can show up.
/// </summary>
public sealed class AffixDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";

    /// <summary>For a rare's generated name: "Sootwhisker the Crackling".</summary>
    public string Epithet { get; set; } = "";

    /// <summary>Tint, as "#RRGGBB".</summary>
    public string Color { get; set; } = "#FFFFFF";

    /// <summary>Index in ui-elite-icons.png (5 per row, 16x16 each).</summary>
    public int Icon { get; set; }

    /// <summary>How often it's picked compared with the others.</summary>
    public int Weight { get; set; } = 10;

    /// <summary>Short description for the console and the name bar tooltip.</summary>
    public string Description { get; set; } = "";

    public double HealthMult { get; set; } = 1;
    public double DamageMult { get; set; } = 1;
    public int Defense { get; set; }
    public int Speed { get; set; }

    /// <summary>Hits don't push it back.</summary>
    public bool NoKnockback { get; set; }

    /// <summary>Its hits slow you for this long.</summary>
    public int SlowMs { get; set; }

    /// <summary>Heals this fraction of its max health each time one of its attacks hits a player.</summary>
    public double HealOnHit { get; set; }

    /// <summary>A shield that blocks one hit, back after this long without being hit (0 = no shield).</summary>
    public int WardRefreshMs { get; set; }

    public List<EliteAbilityDef> Abilities { get; set; } = new();

    public (byte R, byte G, byte B) Rgb => ParseColor(Color);

    public static (byte R, byte G, byte B) ParseColor(string hex)
    {
        string s = hex.TrimStart('#');
        if (s.Length != 6 || !int.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out int v))
            return (255, 255, 255);
        return ((byte)(v >> 16), (byte)(v >> 8), (byte)v);
    }
}
