namespace StardewBaddies.Core.Combat;

/// <summary>
/// The rule every telegraphed attack must pass: once the danger zone is fixed in place, a player standing at its
/// worst spot can still walk out before the strike, even if they were mid-swing when it appeared.
/// </summary>
public static class FairnessRule
{
    /// <summary>Time to notice the zone and start moving.</summary>
    public const int ReactionMs = 350;

    /// <summary>The first part of an escape may happen at swing speed.</summary>
    public const int SwingMs = 400;

    /// <summary>Milliseconds needed to walk <paramref name="escapeTiles"/> tiles from a standing start.</summary>
    public static int RequiredMs(double escapeTiles)
    {
        if (escapeTiles <= 0)
            return 0;
        double swingTiles = PlayerMovement.SwingTilesPerSecond * SwingMs / 1000.0;
        double seconds;
        if (escapeTiles <= swingTiles)
            seconds = escapeTiles / PlayerMovement.SwingTilesPerSecond;
        else
            seconds = SwingMs / 1000.0 + (escapeTiles - swingTiles) / PlayerMovement.WalkTilesPerSecond;
        return ReactionMs + (int)Math.Ceiling(seconds * 1000);
    }

    /// <summary>Milliseconds the attack gives the player from the moment its zone is fixed until the strike.</summary>
    /// <remarks>Uses the unclamped hold, so a test can tell whether the data itself is fair.</remarks>
    public static int GivenMs(AttackDef attack, double holdScale = 1.0)
    {
        int hold = (int)Math.Round(attack.HoldMs * holdScale);
        return attack.Zone.Follows ? hold : attack.WindupMs + attack.ScaledTrack(holdScale) + hold;
    }

    public static bool IsFair(AttackDef attack, double holdScale = 1.0)
        => attack.Damage <= 0 || GivenMs(attack, holdScale) >= RequiredMs(attack.Zone.EscapeTiles);

    /// <summary>The smallest locked-hold time that passes the rule, used to clamp hard difficulties.</summary>
    public static int MinimumHoldMs(AttackDef attack, double holdScale = 1.0)
    {
        if (attack.Damage <= 0)
            return 0;
        int need = RequiredMs(attack.Zone.EscapeTiles);
        return attack.Zone.Follows ? need : Math.Max(0, need - attack.WindupMs - attack.ScaledTrack(holdScale));
    }
}
