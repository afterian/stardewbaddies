namespace StardewBaddies.Core.Combat;

/// <summary>
/// The path of a leaping attack (the belly-flop): up from where the boss stands during the track, a hang over the
/// locked circle for most of the hold, then a fast slam. The hang is the player's window to step out.
/// </summary>
public static class LeapArc
{
    /// <summary>The slam takes at most this long, and at most this share of the hold; the rest of the hold is the hang.</summary>
    public const int SlamMs = 260;
    public const double SlamShare = 0.35;

    /// <summary>A small float at the top so the hang reads as a stall, not a freeze (share of the full height).</summary>
    public const double Bob = 0.04;

    /// <summary>
    /// Where the body is during a leap. <paramref name="travel"/> is 0 at the take-off spot and 1 over the circle;
    /// <paramref name="height"/> is 0 on the ground and 1 at the top of the jump.
    /// </summary>
    public static (double Travel, double Height) At(Beat beat, double msIntoBeat, double beatMs)
    {
        double p = beatMs <= 0 ? 1 : Math.Clamp(msIntoBeat / beatMs, 0, 1);
        switch (beat)
        {
            case Beat.Track:
                // Leaves fast and slows to a stop at the top (ease out); drifts over the circle on the way.
                return (EaseOut(p, 2), EaseOut(p, 3));
            case Beat.Hold:
            {
                double slam = Math.Min(SlamMs, beatMs * SlamShare);
                double hang = beatMs - slam;
                double ms = Math.Clamp(msIntoBeat, 0, beatMs);
                if (ms < hang)
                    return (1, 1 - Bob * Math.Sin(Math.PI * ms / Math.Max(1, hang)));
                // Comes down slowly at first, then faster and faster (ease in).
                double q = slam <= 0 ? 1 : (ms - hang) / slam;
                return (1, 1 - q * q * q);
            }
            case Beat.Windup:
                return (0, 0);
            default:
                return (1, 0);
        }
    }

    private static double EaseOut(double p, int power) => 1 - Math.Pow(1 - p, power);
}
