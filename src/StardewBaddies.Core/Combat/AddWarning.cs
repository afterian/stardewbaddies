using StardewBaddies.Core.Bosses;

namespace StardewBaddies.Core.Combat;

/// <summary>
/// Adds at a phase change never pop in without warning: the roar lasts at least <see cref="WarnMs"/>, the spots they
/// will appear on are marked for the whole roar, and they only appear as it ends.
/// </summary>
public static class AddWarning
{
    /// <summary>The shortest roar (windup plus hold) before adds appear.</summary>
    public const int WarnMs = 2500;

    /// <summary>Stretches the roar of every phase that brings adds. Safe to call more than once.</summary>
    public static void Apply(BossDef def)
    {
        foreach (var p in def.Phases)
            if (p.Adds > 0)
                p.Roar.HoldMs = Math.Max(p.Roar.HoldMs, WarnMs - p.Roar.WindupMs);
    }
}
