using StardewBaddies.Core.Scaling;

namespace StardewBaddies;

/// <summary>Player settings, saved in the mod folder's config.json (kept across Deck updates).</summary>
public sealed class ModConfig
{
    /// <summary>Turns the whole mod on or off without uninstalling it.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Relaxed (default): long warnings, lighter hits. Normal. Souls: shorter warnings (never below the fairness rule), harder hits.</summary>
    public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.Relaxed;

    /// <summary>A boss guards mine floor 10 (later 20 ... 120) and seals its treasure chest.</summary>
    public bool MineBosses { get; set; } = true;

    /// <summary>When a beaten mine boss comes back: Seasonal (28 days after it was beaten, the default), Weekly, Daily (every new day, for play-testing) or Never.</summary>
    public BossRespawn BossRespawn { get; set; } = BossRespawn.Seasonal;

    /// <summary>Which config layout this file was written with, so old defaults can be moved on (don't edit).</summary>
    public int ConfigVersion { get; set; }

    /// <summary>The current config layout.</summary>
    public const int CurrentVersion = 2;

    /// <summary>
    /// Moves an older config file on to the current defaults. Version 2: mine bosses stay beaten for a season; the old
    /// play-test default (Daily) made you fight the boss again every day you passed its floor.
    /// </summary>
    public bool Upgrade()
    {
        if (ConfigVersion >= CurrentVersion)
            return false;
        if (ConfigVersion < 2 && BossRespawn == BossRespawn.Daily)
            BossRespawn = BossRespawn.Seasonal;
        ConfigVersion = CurrentVersion;
        return true;
    }

    /// <summary>Big, weird world bosses (Bartholomew the moose ...) show up for a day, announced by a morning letter.</summary>
    public bool WorldBosses { get; set; } = true;

    /// <summary>Rare (about once a season), Normal (about twice), Frequent (about four times). Each unlocks with mine depth.</summary>
    public Bosses.WorldBossFrequency WorldBossFrequency { get; set; } = Bosses.WorldBossFrequency.Normal;

    /// <summary>Elite monsters (tinted, with random affixes) in the deep mines, Skull Cavern and the Volcano.</summary>
    public bool Elites { get; set; } = true;

    /// <summary>Multiplies how often elites show up (1 = as designed, 0.5 = half as often, 2 = twice).</summary>
    public double EliteChance { get; set; } = 1.0;

    /// <summary>Affixes that never roll, by id (volatile, bulwark, brutal, swift, molten, frost, vampiric, splitter, warded, summoner).</summary>
    public List<string> DisabledAffixes { get; set; } = new();

    /// <summary>Danger zones in magenta stripes instead of red.</summary>
    public bool ColorBlindZones { get; set; } = false;

    /// <summary>Writes extra detail to the SMAPI console.</summary>
    public bool VerboseLogging { get; set; } = false;
}
