namespace StardewBaddies.Core.Combat;

public enum Beat { Windup, Track, Hold, Strike, Recovery, Done }

/// <summary>Which beat of an attack is playing at a given time since it started.</summary>
public static class AttackTimeline
{
    public static Beat At(AttackDef a, double elapsedMs, double holdScale = 1.0)
    {
        double t = elapsedMs;
        if ((t -= a.WindupMs) < 0) return Beat.Windup;
        if ((t -= a.ScaledTrack(holdScale)) < 0) return Beat.Track;
        if ((t -= a.ScaledHold(holdScale)) < 0) return Beat.Hold;
        if ((t -= a.StrikeMs) < 0) return Beat.Strike;
        if ((t -= a.RecoveryMs) < 0) return Beat.Recovery;
        return Beat.Done;
    }

    /// <summary>Time since the attack started at which <paramref name="beat"/> begins.</summary>
    public static int StartOf(AttackDef a, Beat beat, double holdScale = 1.0)
    {
        int t = 0;
        if (beat == Beat.Windup) return t;
        t += a.WindupMs;
        if (beat == Beat.Track) return t;
        t += a.ScaledTrack(holdScale);
        if (beat == Beat.Hold) return t;
        t += a.ScaledHold(holdScale);
        if (beat == Beat.Strike) return t;
        t += a.StrikeMs;
        if (beat == Beat.Recovery) return t;
        return t + a.RecoveryMs;
    }

    /// <summary>0..1 progress of the zone fill, from when the zone is fixed until the strike.</summary>
    public static double ZoneFill(AttackDef a, double elapsedMs, double holdScale = 1.0)
    {
        int from = a.Zone.Follows ? StartOf(a, Beat.Hold, holdScale) : 0;
        int to = StartOf(a, Beat.Strike, holdScale);
        if (to <= from) return 1;
        return Math.Clamp((elapsedMs - from) / (to - from), 0, 1);
    }
}
