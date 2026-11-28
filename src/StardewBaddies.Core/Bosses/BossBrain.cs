using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;

namespace StardewBaddies.Core.Bosses;

/// <summary>Held: the boss is stuck, resting, distracted or snared for a while (HeldKind says which).</summary>
public enum BossState { Asleep, Waking, Idle, Attacking, Roaring, Staggered, Dead, Flinching, Held }

public enum BrainEventKind { Woke, AttackStarted, ZoneLocked, Strike, AttackEnded, PhaseStarted, Staggered, StaggerEnded, Died, FlinchEnded, HoldEnded }

public readonly record struct BrainEvent(BrainEventKind Kind, AttackDef? Attack = null, int Phase = 0, string? HoldKind = null);

/// <summary>
/// The boss's decisions as a pure state machine. The game steps it with elapsed time, the distance to its target and
/// its health; it answers with events (start an attack, lock the zone, strike...). No game references.
/// </summary>
public sealed class BossBrain
{
    private readonly BossDef def;
    private readonly Difficulty difficulty;
    private readonly Random random;
    private readonly PhaseTable phases;
    private readonly List<BrainEvent> events = new();

    private int pendingPhase;
    private string? lastAttack;
    private int sameAttackRuns;
    private bool lockedSent, strikeSent;
    private double health = 1;
    private int attacksSinceRest;
    private readonly HashSet<string> forcedUsed = new(StringComparer.OrdinalIgnoreCase);
    private double heldDamage = 1;
    private string? forcedNext;

    /// <summary>
    /// Test hook (the play-tester's boss trials): while true the boss starts no attack and no phase roar; it still
    /// moves, notices lures, walks into snares and finishes what it's doing.
    /// </summary>
    public bool Calm { get; set; }

    /// <summary>Test hook: the attack the next free moment starts, whatever its phase, range or parts (null = none).</summary>
    public string? ForcedNext => forcedNext;

    /// <summary>Answers "is every part of this group broken?" (set by the game, which tracks the parts).</summary>
    public Func<string, bool> GroupBroken { get; set; } = _ => false;

    /// <summary>What's true in the world right now ("low-tide" ...), for attacks with a When.</summary>
    public HashSet<string> Conditions { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>While Held: what's holding it ("stuck-tree", "rest", "snare", "sniff", "eat" ...).</summary>
    public string HeldKind { get; private set; } = "";

    /// <summary>While Held: how long the hold lasts.</summary>
    public int HeldMs { get; private set; }

    public BossState State { get; private set; } = BossState.Asleep;

    /// <summary>Milliseconds since the current state (or attack) began.</summary>
    public double Elapsed { get; private set; }

    /// <summary>The attack in progress (or the roar while roaring).</summary>
    public AttackDef? Current { get; private set; }

    public StaggerMeter Stagger { get; }
    public int Phase => phases.Current;
    public double PaceScale { get; private set; } = 1;
    public double HoldScale => difficulty.HoldScale;

    public BossBrain(BossDef def, Difficulty difficulty, int seed)
    {
        this.def = def;
        this.difficulty = difficulty;
        random = new Random(seed);
        phases = new PhaseTable(def.Phases.Select(p => p.AtHealth));
        Stagger = new StaggerMeter(def.Poise, def.StaggerMs);
    }

    /// <summary>The beat of the current attack, or Done when not attacking.</summary>
    public Beat Beat => Current != null && (State == BossState.Attacking || State == BossState.Roaring)
        ? AttackTimeline.At(Current, Elapsed, HoldScale)
        : Beat.Done;

    /// <summary>True while the boss may move toward its target (between attacks).</summary>
    public bool CanMove => State == BossState.Idle;

    /// <summary>True while the zone should follow the target.</summary>
    public bool ZoneTracking => State == BossState.Attacking && Current!.Zone.Tracks && Beat is Beat.Windup or Beat.Track;

    /// <summary>Multiplier on damage the boss takes right now (0 = invulnerable).</summary>
    public double DamageTakenMultiplier => State switch
    {
        BossState.Roaring or BossState.Waking or BossState.Dead => 0,
        BossState.Staggered => def.StaggerDamageTaken,
        BossState.Attacking when Current!.Dive && Beat is Beat.Track or Beat.Hold => 0,
        BossState.Attacking when Beat == Beat.Recovery => Current!.RecoveryDamageTaken,
        BossState.Attacking when Current!.Shielded && Beat < Beat.Recovery => 0,
        BossState.Attacking when Beat == Beat.Hold && Current!.OpenDuringHold => Current.RecoveryDamageTaken,
        BossState.Held => heldDamage,
        _ => 1,
    };

    /// <summary>Wakes the boss (a player came close or hit it).</summary>
    public void Wake()
    {
        if (State == BossState.Asleep)
            Enter(BossState.Waking);
    }

    /// <summary>Feeds a hit into the stagger meter. Breaking it cancels an attack that hasn't struck yet.</summary>
    public void OnHit(double poiseDamage)
    {
        Wake();
        if (State is BossState.Dead or BossState.Roaring or BossState.Waking)
            return;
        if (!Stagger.Add(poiseDamage))
            return;
        Current = null;
        Enter(BossState.Staggered);
        events.Add(new(BrainEventKind.Staggered));
    }

    /// <summary>A part broke: the boss rocks back for <paramref name="ms"/>, cancelling the attack in progress.</summary>
    public void Flinch(int ms)
    {
        if (State is BossState.Dead or BossState.Roaring or BossState.Waking or BossState.Asleep)
            return;
        Current = null;
        flinchMs = ms;
        Enter(BossState.Flinching);
    }

    private int flinchMs;

    /// <summary>How long the current flinch lasts.</summary>
    public int FlinchMs => flinchMs;

    /// <summary>
    /// Holds the boss for <paramref name="ms"/> (stuck in a tree, resting, snared, eating a lure), cancelling any attack.
    /// False when it can't be held right now. A new hold replaces the current one.
    /// </summary>
    public bool Hold(string kind, int ms, double damageTaken = 1.25)
    {
        if (State is BossState.Dead or BossState.Roaring or BossState.Waking or BossState.Asleep or BossState.Staggered)
            return false;
        Current = null;
        HeldKind = kind;
        HeldMs = Math.Max(1, ms);
        heldDamage = damageTaken;
        Enter(BossState.Held);
        return true;
    }

    /// <summary>Ends a hold early (the lure was eaten up, the boss reached it).</summary>
    public void Release()
    {
        if (State == BossState.Held)
            Enter(BossState.Idle);
    }

    public void Kill()
    {
        if (State == BossState.Dead)
            return;
        Current = null;
        Enter(BossState.Dead);
        events.Add(new(BrainEventKind.Died));
    }

    /// <summary>Advances the brain. Returns the events that happened during this step.</summary>
    public IReadOnlyList<BrainEvent> Step(int elapsedMs, double distanceTiles, double healthFraction)
    {
        events.Clear();
        if (State == BossState.Dead)
            return events;

        Stagger.Update(elapsedMs);
        health = healthFraction;
        int newPhase = phases.Check(healthFraction);
        if (newPhase > 0)
            pendingPhase = newPhase;

        Elapsed += elapsedMs;
        switch (State)
        {
            case BossState.Asleep:
                if (distanceTiles <= def.WakeRangeTiles)
                    Wake();
                break;

            case BossState.Waking:
                if (Elapsed >= def.WakeMs)
                {
                    events.Add(new(BrainEventKind.Woke));
                    Enter(BossState.Idle);
                }
                break;

            case BossState.Idle:
                if (Calm)
                    break;
                if (pendingPhase > 0)
                    StartRoar();
                else if (Elapsed >= def.GapMs * PaceScale)
                    StartAttack(distanceTiles);
                break;

            case BossState.Staggered:
                if (!Stagger.IsStaggered)
                {
                    events.Add(new(BrainEventKind.StaggerEnded));
                    Enter(BossState.Idle);
                }
                break;

            case BossState.Attacking:
            case BossState.Roaring:
                RunAttack();
                break;

            case BossState.Flinching:
                if (Elapsed >= flinchMs)
                {
                    events.Add(new(BrainEventKind.FlinchEnded));
                    Enter(BossState.Idle);
                }
                break;

            case BossState.Held:
                if (Elapsed >= HeldMs)
                {
                    string kind = HeldKind;
                    Enter(BossState.Idle);
                    events.Add(new(BrainEventKind.HoldEnded, HoldKind: kind));
                }
                break;
        }
        return events;
    }

    private void StartRoar()
    {
        var phase = def.Phases[pendingPhase - 1];
        if (difficulty.PhaseSpeedups)
            PaceScale = phase.PaceScale;
        events.Add(new(BrainEventKind.PhaseStarted, phase.Roar, pendingPhase));
        pendingPhase = 0;
        Current = phase.Roar;
        lockedSent = strikeSent = false;
        Enter(BossState.Roaring);
        events.Add(new(BrainEventKind.AttackStarted, Current));
    }

    /// <summary>
    /// Test hook: makes <paramref name="attackId"/> the next attack, ignoring its phase, range and parts (follow-up-only
    /// attacks too). An idle boss skips the rest of its gap, so it starts on the next step (unless calm); a pending phase
    /// roar still comes first. False when the boss has no such attack.
    /// </summary>
    public bool ForceNext(string attackId)
    {
        var a = def.Attacks.FirstOrDefault(x => string.Equals(x.Id, attackId, StringComparison.OrdinalIgnoreCase));
        if (a == null)
            return false;
        forcedNext = a.Id;
        if (State == BossState.Idle)
            Elapsed = Math.Max(Elapsed, def.GapMs * PaceScale);
        return true;
    }

    /// <summary>True when the attack may be used now: right phase, and any part it needs is still there.</summary>
    public bool Available(AttackDef a)
        => Phase >= a.FromPhase && Phase <= a.UntilPhase
           && (a.NeedsPart == null || !GroupBroken(a.NeedsPart))
           && (a.NeedsBroken == null || GroupBroken(a.NeedsBroken))
           && (string.IsNullOrEmpty(a.When) || Conditions.Contains(a.When));

    private void StartAttack(double distanceTiles)
    {
        if (forcedNext != null && def.Attacks.FirstOrDefault(a => a.Id == forcedNext) is { } chosen)
        {
            forcedNext = null;
            sameAttackRuns = chosen.Id == lastAttack ? sameAttackRuns + 1 : 1;
            lastAttack = chosen.Id;
            if (chosen.ForceAtHealth > 0)
                forcedUsed.Add(chosen.Id);
            Begin(chosen);
            return;
        }

        // A finisher at low health comes first, once.
        var forced = def.Attacks.FirstOrDefault(a => a.ForceAtHealth > 0 && health <= a.ForceAtHealth && !forcedUsed.Contains(a.Id) && Available(a));
        if (forced != null)
        {
            forcedUsed.Add(forced.Id);
            Begin(forced);
            return;
        }

        var pool = def.Attacks.Where(a => !a.FollowUpOnly && a.ForceAtHealth <= 0 && Available(a)).ToList();
        var fits = pool.Where(a => distanceTiles >= a.MinRange && distanceTiles <= a.MaxRange).ToList();
        if (fits.Count == 0)
            fits = pool;
        if (fits.Count > 1 && sameAttackRuns >= 2)
            fits.RemoveAll(a => a.Id == lastAttack);
        if (fits.Count == 0)
            return;

        int total = fits.Sum(a => Math.Max(1, a.Weight));
        int roll = random.Next(total);
        var pick = fits[0];
        foreach (var a in fits)
        {
            roll -= Math.Max(1, a.Weight);
            if (roll < 0) { pick = a; break; }
        }

        sameAttackRuns = pick.Id == lastAttack ? sameAttackRuns + 1 : 1;
        lastAttack = pick.Id;
        Begin(pick);
    }

    private void Begin(AttackDef pick)
    {
        Current = pick;
        lockedSent = strikeSent = false;
        Enter(BossState.Attacking);
        events.Add(new(BrainEventKind.AttackStarted, pick));
        if (!pick.Zone.Tracks)
        {
            lockedSent = true;
            events.Add(new(BrainEventKind.ZoneLocked, pick));
        }
    }

    private void RunAttack()
    {
        var a = Current!;
        var beat = AttackTimeline.At(a, Elapsed, HoldScale);
        if (!lockedSent && beat >= Beat.Hold)
        {
            lockedSent = true;
            events.Add(new(BrainEventKind.ZoneLocked, a));
        }
        if (!strikeSent && beat >= Beat.Strike)
        {
            strikeSent = true;
            events.Add(new(BrainEventKind.Strike, a));
        }
        int recoveryStart = AttackTimeline.StartOf(a, Beat.Recovery, HoldScale);
        double end = recoveryStart + a.RecoveryMs * PaceScale;
        if (Elapsed >= end)
        {
            events.Add(new(BrainEventKind.AttackEnded, a));
            Current = null;
            bool roar = State == BossState.Roaring;
            Enter(BossState.Idle);
            if (roar)
                return;
            // The second lane of a double charge and the like: straight on, no gap.
            if (a.FollowUp != null && def.Attacks.FirstOrDefault(x => x.Id == a.FollowUp) is { } next)
            {
                Begin(next);
                return;
            }
            if (a.RestAfterMs > 0)
            {
                attacksSinceRest = 0;
                Hold(Holds.Rest, a.RestAfterMs, def.RestDamageTaken);
                return;
            }
            // Rests (a sit-down, a blink) every few attacks. Act 1 uses the boss's own setting, later acts their phase's.
            attacksSinceRest++;
            var (every, ms) = Phase == 0 ? (def.RestEvery, def.RestMs)
                : Phase <= def.Phases.Count ? (def.Phases[Phase - 1].RestEvery, def.Phases[Phase - 1].RestMs) : (0, 0);
            if (every > 0 && attacksSinceRest >= every)
            {
                attacksSinceRest = 0;
                Hold(Holds.Rest, ms, def.RestDamageTaken);
            }
        }
    }

    private void Enter(BossState state)
    {
        State = state;
        Elapsed = 0;
    }
}
