namespace StardewBaddies;

/// <summary>Player settings, saved in the mod folder's config.json (kept across Deck updates).</summary>
public sealed class ModConfig
{
    /// <summary>Turns the whole mod on or off without uninstalling it.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Writes extra detail to the SMAPI console.</summary>
    public bool VerboseLogging { get; set; } = false;
}
