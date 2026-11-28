namespace StardewBaddies.Core.Bosses;

public enum TideEvent { None, WarnLow, Low, WarnHigh, High }

/// <summary>The tide's timer: high tide first, then low, on a cycle that gets quicker by phase. Pure maths.</summary>
public sealed class TideClock
{
    private readonly TideDef def;
    private bool warned;

    public TideClock(TideDef def) => this.def = def;

    public bool IsLow { get; private set; }

    /// <summary>Milliseconds into the current tide (high or low).</summary>
    public double Elapsed { get; private set; }

    /// <summary>True during the WarnMs before the tide turns.</summary>
    public bool Warning => warned;

    public static int ForPhase(List<int> values, int phase, int fallback)
        => values.Count == 0 ? fallback : values[Math.Clamp(phase, 0, values.Count - 1)];

    /// <summary>How long the current tide lasts in this phase.</summary>
    public double Length(int phase)
    {
        double cycle = ForPhase(def.CycleMs, phase, 40000);
        double low = cycle * Math.Clamp(def.LowShare, 0.05, 0.95);
        return IsLow ? low : cycle - low;
    }

    /// <summary>0 at the start of this tide, 1 when it turns.</summary>
    public double Progress(int phase) => Math.Clamp(Elapsed / Math.Max(1, Length(phase)), 0, 1);

    /// <summary>Advances the tide. Returns what happened this step (at most one thing).</summary>
    public TideEvent Step(int elapsedMs, int phase)
    {
        Elapsed += elapsedMs;
        double length = Length(phase);
        if (Elapsed >= length)
        {
            Elapsed = 0;
            warned = false;
            IsLow = !IsLow;
            return IsLow ? TideEvent.Low : TideEvent.High;
        }
        if (!warned && Elapsed >= length - def.WarnMs)
        {
            warned = true;
            return IsLow ? TideEvent.WarnHigh : TideEvent.WarnLow;
        }
        return TideEvent.None;
    }
}
