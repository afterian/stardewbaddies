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

    /// <summary>Bosses made of several bodies (the choir, the twins), side by side. Empty = one body.</summary>
    public List<MemberDef> Members { get; set; } = new();

    /// <summary>Breakable parts (antlers, nest ...).</summary>
    public List<PartDef> Parts { get; set; } = new();

    /// <summary>Set for world bosses: where and when they appear.</summary>
    public WorldBossDef? World { get; set; }

    /// <summary>What distracts it (fruit for Bartholomew). Null = it can't be lured.</summary>
    public LureDef? Lure { get; set; }

    /// <summary>Act 1 rests (a blink): after every this many attacks it stops for RestMs (0 = never). Phases set their own.</summary>
    public int RestEvery { get; set; }
    public int RestMs { get; set; } = 3000;

    /// <summary>Damage taken while resting.</summary>
    public double RestDamageTaken { get; set; } = 1.25;

    /// <summary>Health of each add (the eyeball adds are tougher than slimelets).</summary>
    public int AddHealth { get; set; } = 24;

    /// <summary>A tide that comes and goes (the Thing Beneath the Tide). Null = no tide.</summary>
    public TideDef? Tide { get; set; }

    /// <summary>Its rests are naps: a hit after NapWakeMs wakes it, and it does NapWakeAttack (a grumpy yawn). Null = rests are rests.</summary>
    public string? NapWakeAttack { get; set; }
    public int NapWakeMs { get; set; } = 3000;

    /// <summary>A world meter that fills over the fight (the Foreman's dam). Null = none.</summary>
    public MeterDef? Meter { get; set; }

    /// <summary>A second, separate body with its own health that moves on its own (Doctor Drizzle). Null = none.</summary>
    public PartnerDef? Partner { get; set; }

    /// <summary>A weather dial that turns over the fight (the Weather Engine). Null = none.</summary>
    public WeatherDef? Weather { get; set; }

    public List<PhaseDef> Phases { get; set; } = new();
    public List<AttackDef> Attacks { get; set; } = new();
    public List<DropEntry> Drops { get; set; } = new();
}

/// <summary>
/// A boss's partner: a squishy second body with its own health that hops about near the boss, and when left alone
/// runs over and repairs it. Attacks with Lead set to its Id come from it. Whichever falls first, the other one
/// fights on alone in the last act; the fight ends when both are down.
/// </summary>
public sealed class PartnerDef
{
    /// <summary>Art suffix ("doctor": idle-doctor, walk-doctor ...).</summary>
    public string Id { get; set; } = "partner";
    public string Name { get; set; } = "";
    public int Health { get; set; } = 1000;
    public double MoveSpeed { get; set; } = 2.5;

    /// <summary>Hit box in tiles.</summary>
    public double HitWidth { get; set; } = 1;
    public double HitHeight { get; set; } = 1.5;

    /// <summary>Where it starts, in tiles from the boss.</summary>
    public int OffsetX { get; set; } = 3;
    public int OffsetY { get; set; } = 1;

    /// <summary>It hops away when a player comes this close, and after every hit (slippery).</summary>
    public double HopFromTiles { get; set; } = 2.5;
    public double HopTiles { get; set; } = 3;
    public int HopMs { get; set; } = 450;

    /// <summary>Left unhit this long, it runs to the boss and repairs it: this fraction of its health a second.</summary>
    public int RepairAfterMs { get; set; } = 8000;
    public double RepairPerSecond { get; set; } = 0.02;

    /// <summary>Items that, dropped near it, it runs to pocket: open for LureMs, and no repairs for NoRepairMs. Once per act.</summary>
    public List<string> LureItems { get; set; } = new();
    public double LureRangeTiles { get; set; } = 7;
    public int LureMs { get; set; } = 4000;
    public int NoRepairMs { get; set; } = 15000;
    public string LureMessage { get; set; } = "{0}: \"Ooh, a spare!\"";
}

/// <summary>One body of a multi-body boss. They share one health bar and stand in a row across the arena.</summary>
public sealed class MemberDef
{
    /// <summary>Art suffix (choir: low, mid, high; twins: fen, pip).</summary>
    public string Id { get; set; } = "";

    /// <summary>Tiles to the right (+) or left (-) of the boss's centre.</summary>
    public double Offset { get; set; }
}

/// <summary>A phase change at a health fraction: a roar, optional adds, and (Normal and Souls) quicker pacing.</summary>
public sealed class PhaseDef
{
    public double AtHealth { get; set; } = 0.5;
    public AttackDef Roar { get; set; } = new() { Id = "phase-roar" };
    public int Adds { get; set; }

    /// <summary>Multiplier on the gap and recovery times from this phase on (Normal and Souls only).</summary>
    public double PaceScale { get; set; } = 1;

    /// <summary>From this phase on, the boss rests (sits and pants) after every this many attacks (0 = never).</summary>
    public int RestEvery { get; set; }

    public int RestMs { get; set; } = 3000;

    /// <summary>A light fog over the screen from this phase on.</summary>
    public bool Fog { get; set; }

    /// <summary>The screen goes dark around each player from this phase on (Deep Dark).</summary>
    public bool Dark { get; set; }

    /// <summary>Shown when the phase starts ("{0} is in a mood!"; {0} is the boss's name). Empty = the default.</summary>
    public string Message { get; set; } = "";
}

/// <summary>Things on the ground that distract a boss: it sniffs, walks over and eats (open the whole time).</summary>
public sealed class LureDef
{
    /// <summary>Object categories that work (-79 is fruit).</summary>
    public List<int> Categories { get; set; } = new();

    /// <summary>Qualified item ids that work too (the Smelly Lure).</summary>
    public List<string> Items { get; set; } = new();

    /// <summary>Notices lures this close, in tiles.</summary>
    public double RangeTiles { get; set; } = 10;

    public int SniffMs { get; set; } = 900;
    public int EatMs { get; set; } = 5000;

    /// <summary>Damage taken while distracted.</summary>
    public double DamageTaken { get; set; } = 1.25;

    /// <summary>Walks over to it (false: a tentacle reaches out and grabs it where it lies).</summary>
    public bool Walk { get; set; } = true;

    /// <summary>Works while a player holds one of Items (a trophy for a photo), not dropped on the ground.</summary>
    public bool Held { get; set; }

    /// <summary>Added to the boss's meter once it's done with the lure (the Foreman drags the wood to his dam).</summary>
    public double MeterGain { get; set; }

    /// <summary>A placed Smelly Lure works too (false: only the items and categories above).</summary>
    public bool KitLure { get; set; } = true;

    /// <summary>Shown when it notices the lure ("{0} smells something tasty..."; {0} is the short name).</summary>
    public string Message { get; set; } = "{0} smells something tasty...";
}

/// <summary>
/// A tide on a cycle: high tide first, then low. Each change is announced WarnMs ahead. At low tide the boss is
/// stranded for a moment (open), at high tide its body is out of reach and only takes full damage while it's open.
/// </summary>
public sealed class TideDef
{
    /// <summary>Length of a whole cycle per phase (the last one repeats). Faster tides later in the fight.</summary>
    public List<int> CycleMs { get; set; } = new() { 40000 };

    /// <summary>Share of each cycle that's low tide.</summary>
    public double LowShare { get; set; } = 0.4;

    public int WarnMs { get; set; } = 3000;

    /// <summary>How long it's stranded at the start of each low tide, per phase (the last one repeats).</summary>
    public List<int> StrandMs { get; set; } = new() { 2500 };

    public double StrandDamageTaken { get; set; } = 1.5;

    /// <summary>Damage the body takes at high tide outside its openings.</summary>
    public double HighDamageTaken { get; set; } = 0.5;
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

    /// <summary>Grows back: after breaking, the boss digs (a "dig" hold, open) this long and the part is whole again (0 = never).</summary>
    public int RegrowMs { get; set; }

    /// <summary>Knocked off the boss's meter when it breaks (his cape: a big chunk of fame).</summary>
    public double MeterLoss { get; set; }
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

    /// <summary>Only comes out from this time of day (1800 = 6 PM; 0 = all day).</summary>
    public int FromTime { get; set; }

    /// <summary>Only shows up on rainy (or stormy) days.</summary>
    public bool RainOnly { get; set; }

    /// <summary>The sighting letter (vanilla mail markup).</summary>
    public string Letter { get; set; } = "";
}

/// <summary>
/// A meter in the world that fills over the fight and shows on the name bar and on the ground (the Foreman's dam,
/// built in sections). Helpers carry to it, players knock it back, and when it's full the boss does FullAttack.
/// </summary>
public sealed class MeterDef
{
    public string Name { get; set; } = "Dam";
    public double Max { get; set; } = 100;
    public double Start { get; set; }

    /// <summary>It's drawn in this many sections (the dam's log rows).</summary>
    public int Sections { get; set; } = 3;

    /// <summary>The attack it does when the meter fills, and where the meter drops back to afterwards.</summary>
    public string? FullAttack { get; set; }
    public double ResetTo { get; set; }

    /// <summary>Where the meter stands, in tiles from the boss's spawn, and its footprint (tiles, centred).</summary>
    public int OffsetX { get; set; }
    public int OffsetY { get; set; }
    public int Width { get; set; } = 3;
    public int Height { get; set; } = 2;

    /// <summary>Added by each helper that gets its stick there.</summary>
    public double CarryGain { get; set; } = 10;

    /// <summary>Knocked off when a felled tree lands on it; the boss then sulks, open.</summary>
    public double SmashLoss { get; set; } = 34;
    public int SulkMs { get; set; } = 3000;
    public double SulkDamageTaken { get; set; } = 1.5;

    /// <summary>Helpers (beaver apprentices) arrive this often per phase (0 = none; the last entry repeats), this many at a time.</summary>
    public List<int> CarrierEveryMs { get; set; } = new();
    public int CarrierCount { get; set; } = 2;
    public double CarrierSpeed { get; set; } = 1.4;

    /// <summary>Helpers set off from this many tiles away.</summary>
    public int CarrierFromTiles { get; set; } = 9;

    /// <summary>Added each time the boss hits a player (fame).</summary>
    public double HitGain { get; set; }

    /// <summary>Helpers that walk up to the boss (or its cut-out) and cheer, adding CheerGain a second each, instead of carrying.</summary>
    public bool CarriersCheer { get; set; }
    public double CheerGain { get; set; } = 2;

    /// <summary>Knocked off when a player bonks a cheering helper (it runs off embarrassed).</summary>
    public double BonkLoss { get; set; }

    /// <summary>Never more than this many helpers about.</summary>
    public int CarrierMax { get; set; } = 6;

    /// <summary>When full, the boss's next attack is empowered (Main Character): this much damage, then the meter drops to ResetTo.</summary>
    public bool Empower { get; set; }
    public double EmpowerDamage { get; set; } = 1.5;

    /// <summary>From this phase on an empty meter holds the boss (an identity crisis), open, then sets it to AfterEmpty (-1 = never).</summary>
    public int EmptyHoldFromPhase { get; set; } = -1;
    public string EmptyHold { get; set; } = "crisis";
    public int EmptyHoldMs { get; set; } = 5000;
    public double AfterEmpty { get; set; } = 25;

    /// <summary>From this phase on the water round it slows players within SlowRadius tiles (-1 = never).</summary>
    public int SlowFromPhase { get; set; } = -1;
    public int SlowRadius { get; set; } = 4;
}

/// <summary>A MeterDef's live value.</summary>
public sealed class WorldMeter
{
    private readonly MeterDef def;

    public WorldMeter(MeterDef def)
    {
        this.def = def;
        Value = Math.Clamp(def.Start, 0, def.Max);
    }

    public double Value { get; private set; }
    public double Fraction => def.Max <= 0 ? 0 : Value / def.Max;
    public bool Full => Value >= def.Max - 1e-9;

    /// <summary>Sections built (0 to Sections), to the nearest: a smash takes about one off.</summary>
    public int SectionsBuilt => Math.Clamp((int)Math.Round(Fraction * def.Sections, MidpointRounding.AwayFromZero), 0, def.Sections);

    /// <summary>Adds (or with a negative amount, knocks off). True when this filled it.</summary>
    public bool Add(double amount)
    {
        bool was = Full;
        Value = Math.Clamp(Value + amount, 0, def.Max);
        return !was && Full;
    }

    public void Reset() => Value = Math.Clamp(def.ResetTo, 0, def.Max);
}
