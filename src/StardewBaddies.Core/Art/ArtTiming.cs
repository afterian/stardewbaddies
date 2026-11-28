using StardewBaddies.Core.Combat;

namespace StardewBaddies.Core.Art;

/// <summary>Which strip and frame to show. Pure maths, shared by the game code and the tests.</summary>
public static class ArtTiming
{
    /// <summary>
    /// Frame at <paramref name="t"/> ms into a strip. Looping strips play at authored speed; one-shot strips are
    /// stretched to <paramref name="spanMs"/> when given, and hold their last frame after the end.
    /// </summary>
    public static int FrameAt(StripDef strip, double t, double? spanMs = null)
    {
        if (strip.Frames <= 1)
            return 0;
        int duration = Math.Max(1, strip.DurationMs);
        double scale = 1;
        if (strip.Loop)
            t %= duration;
        else if (spanMs is > 0)
            scale = spanMs.Value / duration;
        if (t < 0) t = 0;

        double acc = 0;
        for (int i = 0; i < strip.Frames; i++)
        {
            acc += strip.FrameMs[i] * scale;
            if (t < acc)
                return i;
        }
        return strip.Frames - 1;
    }

    /// <summary>
    /// The strip for an attack at <paramref name="elapsed"/> ms, the time into that strip's run, and the run's length.
    /// A run is the beats in a row that share a strip. Null when the beat has no strip.
    /// </summary>
    public static (string Strip, double T, double SpanMs)? ForAttack(AttackArt art, AttackDef attack, double elapsed, double holdScale)
    {
        var beat = AttackTimeline.At(attack, elapsed, holdScale);
        if (beat == Beat.Done)
            beat = Beat.Recovery;
        if (!art.Beats.TryGetValue(beat.ToString(), out string? strip))
            return null;

        // Grow the run both ways. Empty beats (no tracking on a fixed zone, an instant strike) don't break it.
        Beat first = beat, last = beat;
        for (Beat b = beat - 1; b >= Beat.Windup; b--)
        {
            if (Same(art, b, strip)) first = b;
            else if (Length(attack, b, holdScale) > 0) break;
        }
        for (Beat b = beat + 1; b <= Beat.Recovery; b++)
        {
            if (Same(art, b, strip)) last = b;
            else if (Length(attack, b, holdScale) > 0) break;
        }
        int start = AttackTimeline.StartOf(attack, first, holdScale);
        int end = AttackTimeline.StartOf(attack, last + 1, holdScale);
        return (strip, elapsed - start, Math.Max(1, end - start));
    }

    private static int Length(AttackDef a, Beat beat, double holdScale)
        => AttackTimeline.StartOf(a, beat + 1, holdScale) - AttackTimeline.StartOf(a, beat, holdScale);

    private static bool Same(AttackArt art, Beat beat, string strip)
        => art.Beats.TryGetValue(beat.ToString(), out string? s) && string.Equals(s, strip, StringComparison.OrdinalIgnoreCase);
}
