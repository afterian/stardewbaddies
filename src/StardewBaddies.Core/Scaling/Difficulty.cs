namespace StardewBaddies.Core.Scaling;

public enum DifficultyLevel { Relaxed, Normal, Souls }

/// <summary>Multipliers for one difficulty. Hold time never drops below the fairness rule (see AttackDef.ScaledHold).</summary>
public sealed record Difficulty(DifficultyLevel Level, double HoldScale, double HealthScale, double DamageScale, bool PhaseSpeedups)
{
    public static readonly Difficulty Relaxed = new(DifficultyLevel.Relaxed, 1.5, 0.8, 0.75, false);
    public static readonly Difficulty Normal = new(DifficultyLevel.Normal, 1.0, 1.0, 1.0, true);
    public static readonly Difficulty Souls = new(DifficultyLevel.Souls, 0.8, 1.25, 1.3, true);

    public static Difficulty For(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Normal => Normal,
        DifficultyLevel.Souls => Souls,
        _ => Relaxed,
    };

    public int ScaleDamage(int damage) => damage <= 0 ? 0 : Math.Max(1, (int)Math.Round(damage * DamageScale));

    /// <summary>Boss health for this difficulty and the number of players in the fight (+60% per extra player).</summary>
    public int ScaleHealth(int health, int players = 1)
        => Math.Max(1, (int)Math.Round(health * HealthScale * (1 + 0.6 * Math.Max(0, players - 1))));
}
