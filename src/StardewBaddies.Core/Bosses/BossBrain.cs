using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;

namespace StardewBaddies.Core.Bosses;

public enum BossState { Asleep, Waking, Idle, Attacking, Roaring, Staggered, Dead, Flinching }

public enum BrainEventKind { Woke, AttackStarted, ZoneLocked, Strike, AttackEnded, PhaseStarted, Staggered, StaggerEnded, Died, FlinchEnded }

public readonly record struct BrainEvent(BrainEventKind Kind, AttackDef? Attack = null, int Phase = 0);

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
        BossState.Attacking when Beat == Beat.Recovery => Current!.RecoveryDamageTaken,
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

    private void StartAttack(double distanceTiles)
    {
        var fits = def.Attacks.Where(a => distanceTiles >= a.MinRange && distanceTiles <= a.MaxRange).ToList();
        if (fits.Count == 0)
            fits = def.Attacks.ToList();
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
            Enter(BossState.Idle);
        }
    }

    private void Enter(BossState state)
    {
        State = state;
        Elapsed = 0;
    }
}
