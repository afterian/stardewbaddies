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

    /// <summary>Only while the game says this is true (a tide: "low-tide", "high-tide"). Empty = always.</summary>
    public string? When { get; set; }

    /// <summary>Only once every part of this group is broken (the slower stare once all the eyes are shut).</summary>
    public string? NeedsBroken { get; set; }

    /// <summary>Rays zones lose one ray per broken part of this group (one line per open eye).</summary>
    public string? FewerWith { get; set; }

    /// <summary>The boss moves to the first zone centre at the strike (a blink, a dive surfacing).</summary>
    public bool MoveToZone { get; set; }

    /// <summary>Under water (or out of sight) from the end of the windup to the strike: it can't be hit.</summary>
    public bool Dive { get; set; }

    /// <summary>A player caught is held (grabbed) instead of pushed. Others free them by hitting the boss; alone, wriggle.</summary>
    public bool Grab { get; set; }

    /// <summary>How long a grab lasts at most.</summary>
    public int GrabMs { get; set; } = 4000;

    /// <summary>A stare: at the strike, anyone in the zone facing the boss is frozen for FreezeMs. Facing away is safe.</summary>
    public bool Gaze { get; set; }

    /// <summary>The stare comes from just behind each player instead (a copy floats there), so you turn round again.</summary>
    public bool GazeFromBehind { get; set; }

    public int FreezeMs { get; set; } = 1500;

    /// <summary>During the hold, players in the zone are pulled toward the boss this fast (pixels per frame).</summary>
    public double Pull { get; set; }

    /// <summary>Safe spots in the zone (glowing rings): their tiles don't get hit and aren't pulled.</summary>
    public int SafeSpots { get; set; }

    /// <summary>Rocks rise in the zone at the windup; the tiles behind each rock (away from the boss) are safe.</summary>
    public int Rocks { get; set; }

    /// <summary>Copies of the boss appear at the strike (reflections); the boss blinks to a third spot.</summary>
    public int Decoys { get; set; }

    /// <summary>The zone points a random way instead of at the target (where the ink ring's gap is).</summary>
    public bool AimRandom { get; set; }

    /// <summary>As a follow-up: keep the last attack's way turned this many quarter turns instead of aiming again.</summary>
    public int? Turn { get; set; }

    /// <summary>The boss sits (rests) this long right after the attack (the long blink after everything looks).</summary>
    public int RestAfterMs { get; set; }

    /// <summary>Hold kind for RestAfterMs ("rest" by default; "dizzy" after the gnaw dash's spin).</summary>
    public string RestAs { get; set; } = "rest";

    /// <summary>RestAfterMs only while a part of this group is intact (no spin once the tail is broken).</summary>
    public string? RestNeedsPart { get; set; }

    /// <summary>A dash that stops at the first tree in its lane and gets stuck (Bartholomew's antlers).</summary>
    public bool StopsAtTrees { get; set; }

    /// <summary>Fells a tree along the zone at the strike. If it lands on the boss's meter (the dam) it smashes a section.</summary>
    public bool Fells { get; set; }

    /// <summary>The zone's tiles become walls for this long: nobody walks through, and they shield the tiles behind them from lanes.</summary>
    public int WallMs { get; set; }

    /// <summary>
    /// At the strike the boss hides in one of this many bushes round it (only its bush has footprints by it). Hitting
    /// its bush flushes it out; a wrong one pops out a squirrel. After HideMs it does LeapAttack from its bush.
    /// </summary>
    public int HideBushes { get; set; }
    public int HideMs { get; set; } = 6000;

    /// <summary>While hidden, the bushes swap places every second (a shell game).</summary>
    public bool Shuffle { get; set; }

    /// <summary>The attack it comes out of hiding with (a leap at the nearest player).</summary>
    public string? LeapAttack { get; set; }

    /// <summary>Lanes: one lane at random is left safe (the gap in a rock slide).</summary>
    public bool OneGap { get; set; }

    /// <summary>The thrown thing stops in the middle of the zone and stays as cover nobody can walk through.</summary>
    public bool Cover { get; set; }

    /// <summary>Added to the boss's meter when the attack strikes (a finished monologue, a flex that makes fans cheer).</summary>
    public double MeterGain { get; set; }

    /// <summary>
    /// Interrupted by this many hits before the strike (a monologue): it's cancelled, InterruptLoss comes off the
    /// meter, and the boss is held as InterruptHold for InterruptHoldMs (only while InterruptNeedsPart is intact).
    /// </summary>
    public int InterruptHits { get; set; }
    public double InterruptLoss { get; set; }
    public string? InterruptHold { get; set; }
    public int InterruptHoldMs { get; set; } = 3000;
    public string? InterruptNeedsPart { get; set; }

    /// <summary>Speech: one line at random is shown when the attack starts.</summary>
    public List<string> Lines { get; set; } = new();

    /// <summary>Throws down a cut-out near the boss; cheering helpers gather round it too.</summary>
    public bool Sidekick { get; set; }

    /// <summary>Use only when the target is at least this far away (tiles).</summary>
    /// <summary>Lightning: besides the target, the zone also lands on every other player and every puddle.</summary>
    public bool Chain { get; set; }

    /// <summary>Leaves this mark on each zone centre at the strike ("puddle", "big-puddle"). Puddles stay until the Sun dries them.</summary>
    public string? LeavesMark { get; set; }

    /// <summary>Clears puddles on the zone's tiles (a twister picks them up).</summary>
    public bool Dries { get; set; }

    /// <summary>The partner is shielded from the front for the whole attack (an open umbrella): hit it from behind.</summary>
    public bool PartnerShield { get; set; }

    /// <summary>Shown when the attack starts ({0} is the boss's short name, {1} the partner's).</summary>
    public string? Announce { get; set; }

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
