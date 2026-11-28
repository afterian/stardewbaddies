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
