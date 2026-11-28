namespace StardewBaddies.Core.Combat;

/// <summary>Player movement numbers measured from the Stardew Valley 1.6.15 code (Farmer.getMovementSpeed, Farmer.takeDamage).</summary>
public static class PlayerMovement
{
    public const int TilePx = 64;

    /// <summary>Base walk: speed 5 x 0.066 x 16 ms per frame = 5.28 px per frame at 60 fps.</summary>
    public const double WalkPxPerSecond = 5 * 0.066 * 16 * 60;

    /// <summary>While a tool or weapon swing is in progress the player strafes at 2 px per frame.</summary>
    public const double SwingPxPerSecond = 2 * 60;

    /// <summary>Invincibility after taking a hit.</summary>
    public const int InvincibleMsAfterHit = 1200;

    /// <summary>Half the farmer's 32 px wide bounding box, in tiles: how far past a zone edge the centre must be to be clear.</summary>
    public const double HalfBodyTiles = 0.25;

    public static double WalkTilesPerSecond => WalkPxPerSecond / TilePx;
    public static double SwingTilesPerSecond => SwingPxPerSecond / TilePx;
}
