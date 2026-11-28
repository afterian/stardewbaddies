namespace StardewBaddies.Core.Combat;

/// <summary>Hidden poise bar: hits fill it, it drains after a pause, and when full the boss is staggered.</summary>
public sealed class StaggerMeter
{
    public double Max { get; }
    public double Value { get; private set; }
    public int StaggerMs { get; }
    public int DrainDelayMs { get; }
    public double DrainPerSecond { get; }

    public int StaggerLeftMs { get; private set; }
    public bool IsStaggered => StaggerLeftMs > 0;
    public double Fraction => Max <= 0 ? 0 : Value / Max;

    private int sinceHitMs;

    public StaggerMeter(double max, int staggerMs = 2500, int drainDelayMs = 2000, double drainPerSecond = 0.5)
    {
        Max = max;
        StaggerMs = staggerMs;
        DrainDelayMs = drainDelayMs;
        DrainPerSecond = drainPerSecond;
    }

    /// <summary>Adds poise damage. Returns true if this hit broke the meter.</summary>
    public bool Add(double amount)
    {
        if (IsStaggered || Max <= 0)
            return false;
        sinceHitMs = 0;
        Value = Math.Min(Max, Value + amount);
        if (Value < Max)
            return false;
        Value = 0;
        StaggerLeftMs = StaggerMs;
        return true;
    }

    /// <summary>Empties the bar (test hook: the play-tester's hits shouldn't add up to a stagger it didn't ask for).</summary>
    public void Reset()
    {
        Value = 0;
        sinceHitMs = 0;
    }

    public void Update(int elapsedMs)
    {
        if (StaggerLeftMs > 0)
        {
            StaggerLeftMs = Math.Max(0, StaggerLeftMs - elapsedMs);
            return;
        }
        sinceHitMs += elapsedMs;
        if (sinceHitMs > DrainDelayMs)
            Value = Math.Max(0, Value - DrainPerSecond * elapsedMs / 1000.0);
    }
}
