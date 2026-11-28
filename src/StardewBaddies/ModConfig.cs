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

    /// <summary>When a beaten mine boss comes back: Daily (every new day, the play-test default), Weekly, or Never.</summary>
    public BossRespawn BossRespawn { get; set; } = BossRespawn.Daily;

    /// <summary>Danger zones in magenta stripes instead of red.</summary>
    public bool ColorBlindZones { get; set; } = false;

    /// <summary>Writes extra detail to the SMAPI console.</summary>
    public bool VerboseLogging { get; set; } = false;
}
