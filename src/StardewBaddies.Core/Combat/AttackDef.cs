using StardewBaddies.Core.Zones;

namespace StardewBaddies.Core.Combat;

/// <summary>One telegraphed attack: four beats, a danger zone and its damage. Loaded from boss JSON.</summary>
public sealed class AttackDef
{
    public string Id { get; set; } = "";

    /// <summary>The pose starts. For fixed zones the zone is already shown.</summary>
    public int WindupMs { get; set; }

    /// <summary>Start of the hold: the zone follows the target (tracking zones only).</summary>
    public int TrackMs { get; set; }

    /// <summary>The zone is locked in place and fills up. This is the moment to move.</summary>
    public int HoldMs { get; set; }

    /// <summary>Damage applies once per player inside the zone.</summary>
    public int StrikeMs { get; set; }

    /// <summary>The boss is open to attack.</summary>
    public int RecoveryMs { get; set; }

    public ZoneDef Zone { get; set; } = new();

    public int Damage { get; set; }

    /// <summary>Pushes players in the zone away from the boss with this strength (0 = no push unless Damage is 0).</summary>
    public int Knockback { get; set; }

    /// <summary>The boss charges down its line zone during the strike and ends at the far end.</summary>
    public bool Dash { get; set; }

    /// <summary>Parts (by Group) that make this attack weaker once all of them are broken.</summary>
    public string? WeakenedWithout { get; set; }

    /// <summary>Damage multiplier once the WeakenedWithout parts are broken.</summary>
    public double WeakenedDamage { get; set; } = 0.5;

    /// <summary>Adds summoned at the strike (the angry bird joins the bellow).</summary>
    public int SummonAdds { get; set; }

    /// <summary>Only summon while this part is intact.</summary>
    public string? SummonNeedsPart { get; set; }

    /// <summary>Use only when the target is at least this far away (tiles).</summary>
    public double MinRange { get; set; }

    /// <summary>Use only when the target is at most this far away (tiles).</summary>
    public double MaxRange { get; set; } = 99;

    /// <summary>Relative chance among the attacks that fit the range.</summary>
    public int Weight { get; set; } = 1;

    /// <summary>Damage the boss takes during this attack's recovery, as a multiplier.</summary>
    public double RecoveryDamageTaken { get; set; } = 1.25;

    public int TotalMs(double holdScale = 1.0) => WindupMs + ScaledTrack(holdScale) + ScaledHold(holdScale) + StrikeMs + RecoveryMs;

    /// <summary>Scaled track time (hard difficulties never shorten tracking below zero).</summary>
    public int ScaledTrack(double holdScale) => Math.Max(0, (int)Math.Round(TrackMs * holdScale));

    /// <summary>Scaled locked hold, never below what the fairness rule needs.</summary>
    public int ScaledHold(double holdScale) => Math.Max(FairnessRule.MinimumHoldMs(this, holdScale), (int)Math.Round(HoldMs * holdScale));
}
