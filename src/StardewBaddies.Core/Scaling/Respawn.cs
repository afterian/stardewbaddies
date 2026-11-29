namespace StardewBaddies.Core.Scaling;

/// <summary>When a beaten mine boss comes back.</summary>
public enum BossRespawn
{
    /// <summary>Beaten once, gone for good.</summary>
    Never,

    /// <summary>Back from the next in-game week (Monday).</summary>
    Weekly,

    /// <summary>Back the next day: every new day you can fight it again (handy for play-testing).</summary>
    Daily,

    /// <summary>Back one season (28 days) after it was beaten. The default.</summary>
    Seasonal,
}

public static class RespawnRule
{
    /// <summary>Days in a Stardew season.</summary>
    public const int SeasonDays = 28;

    /// <summary>
    /// Whether a boss should be waiting on its floor today. <paramref name="lastKillDay"/> is the day it was last beaten
    /// (null = never). It never comes back on the day it was beaten, so leaving and re-entering the floor stays safe.
    /// </summary>
    public static bool IsDue(int? lastKillDay, int today, BossRespawn mode)
    {
        if (lastKillDay is not { } last)
            return true;
        if (last >= today)
            return false;
        return mode switch
        {
            BossRespawn.Daily => true,
            BossRespawn.Weekly => last / 7 < today / 7,
            BossRespawn.Seasonal => today - last >= SeasonDays,
            _ => false,
        };
    }
}
