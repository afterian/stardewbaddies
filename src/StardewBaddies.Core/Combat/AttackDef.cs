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

    /// <summary>Only from this phase on (0 = from the start). Phases count from 0: 1 is after the first roar.</summary>
    public int FromPhase { get; set; }

    /// <summary>Only up to this phase (the plain charge gives way to the double charge).</summary>
    public int UntilPhase { get; set; } = 99;

    /// <summary>Only while at least one part of this group is intact (the antler sweep needs an antler).</summary>
    public string? NeedsPart { get; set; }

    /// <summary>Attack that starts straight after this one ends (the second lane of a double charge).</summary>
    public string? FollowUp { get; set; }

    /// <summary>Never picked on its own: only as another attack's FollowUp, or by ForceAtHealth.</summary>
    public bool FollowUpOnly { get; set; }

    /// <summary>Used once, as the next attack, when health first drops to this fraction (0 = never forced).</summary>
    public double ForceAtHealth { get; set; }

    /// <summary>The boss is open during the hold too (rolling in mud), taking RecoveryDamageTaken.</summary>
    public bool OpenDuringHold { get; set; }

    /// <summary>Players hit are slowed for this long (mud, splashes).</summary>
    public int SlowMs { get; set; }

    /// <summary>The slow only applies from this phase on (the belly-flop splashes by the river in Act 2).</summary>
    public int SlowFromPhase { get; set; }

    /// <summary>Patches of mud (or the like) left on the ground around the boss when the zone locks.</summary>
    public int Patches { get; set; }

    /// <summary>How long each patch lasts. Standing in one slows you.</summary>
    public int PatchMs { get; set; } = 6000;

    /// <summary>Hits glance off from the windup until the strike (a wing shield): wait it out.</summary>
    public bool Shielded { get; set; }

    /// <summary>At the strike the boss blinks to a spot about this many tiles from where it fought first (0 = no).</summary>
    public double Teleport { get; set; }

    /// <summary>Multi-body bosses: the member that does this attack ("random" picks one each time). Zones on self
    /// centre on that member. Empty = all of them together.</summary>
    public string? Lead { get; set; }

    /// <summary>"Vertical" or "Horizontal": aim only up/down or left/right (twin lanes side by side). Empty = toward the target.</summary>
    public string? Axis { get; set; }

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
