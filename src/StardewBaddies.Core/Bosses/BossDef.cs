using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Loot;

namespace StardewBaddies.Core.Bosses;

/// <summary>A boss's stats, attacks, phases and drops (Normal difficulty values). Loaded from assets/bosses/*.json.</summary>
public sealed class BossDef
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";

    /// <summary>Mine floor the boss guards (0 = not a mine boss).</summary>
    public int MineLevel { get; set; }

    public int Health { get; set; } = 100;
    public int ContactDamage { get; set; }

    /// <summary>Walking or hopping speed between attacks, in pixels per frame.</summary>
    public double MoveSpeed { get; set; } = 2;

    /// <summary>Wakes when a player comes this close, in tiles.</summary>
    public double WakeRangeTiles { get; set; } = 6;
    public int WakeMs { get; set; } = 1200;

    /// <summary>Breathing room between attacks.</summary>
    public int GapMs { get; set; } = 1000;

    /// <summary>Poise: about this many normal hits stagger the boss.</summary>
    public double Poise { get; set; } = 12;
    public int StaggerMs { get; set; } = 2500;

    /// <summary>Damage taken while staggered, as a multiplier.</summary>
    public double StaggerDamageTaken { get; set; } = 1.5;

    /// <summary>Sprite scale used by the placeholder look.</summary>
    public float Scale { get; set; } = 1.75f;

    /// <summary>Placeholder tint, as "r,g,b".</summary>
    public string Tint { get; set; } = "255,255,255";

    /// <summary>Hit box size in tiles, centred on the feet (0 = the vanilla slime box). Big bosses need a big box.</summary>
    public double HitWidth { get; set; }
    public double HitHeight { get; set; }

    /// <summary>Stays within this many tiles of where it spawned (0 = no limit). World bosses walk through scenery.</summary>
    public double ArenaRadius { get; set; }

    /// <summary>Breakable parts (antlers, nest ...).</summary>
    public List<PartDef> Parts { get; set; } = new();

    /// <summary>Set for world bosses: where and when they appear.</summary>
    public WorldBossDef? World { get; set; }

    public List<PhaseDef> Phases { get; set; } = new();
    public List<AttackDef> Attacks { get; set; } = new();
    public List<DropEntry> Drops { get; set; } = new();
}

/// <summary>A phase change at a health fraction: a roar, optional adds, and (Normal and Souls) quicker pacing.</summary>
public sealed class PhaseDef
{
    public double AtHealth { get; set; } = 0.5;
    public AttackDef Roar { get; set; } = new() { Id = "phase-roar" };
    public int Adds { get; set; }

    /// <summary>Multiplier on the gap and recovery times from this phase on (Normal and Souls only).</summary>
    public double PaceScale { get; set; } = 1;
}

/// <summary>
/// A breakable part. It takes hits only while it's exposed: during the recovery of one of its attacks (the antlers
/// while they're stuck in the ground). Breaking it makes the boss flinch, drops an item and can weaken an attack.
/// </summary>
public sealed class PartDef
{
    public string Id { get; set; } = "";

    /// <summary>Parts in a group break one after another (left antler, then right) and weaken attacks together.</summary>
    public string Group { get; set; } = "";

    /// <summary>Hits it takes to break.</summary>
    public int Hits { get; set; } = 6;

    /// <summary>Attack ids whose recovery exposes the part.</summary>
    public List<string> ExposedDuring { get; set; } = new();

    /// <summary>Qualified item id dropped when it breaks.</summary>
    public string? Drop { get; set; }

    public int FlinchMs { get; set; } = 1500;
}

/// <summary>A world boss: one day, somewhere in the valley, announced by a letter the morning it shows up.</summary>
public sealed class WorldBossDef
{
    /// <summary>Game location name ("Forest" is Cindersap Forest).</summary>
    public string Location { get; set; } = "Forest";

    /// <summary>Preferred spawn tile; the nearest wide open spot is used.</summary>
    public int TileX { get; set; }
    public int TileY { get; set; }

    /// <summary>Appears only after the main player has reached this mine floor.</summary>
    public int UnlockMineLevel { get; set; } = 40;

    /// <summary>The sighting letter (vanilla mail markup).</summary>
    public string Letter { get; set; } = "";
}
