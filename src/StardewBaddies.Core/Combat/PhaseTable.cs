namespace StardewBaddies.Core.Combat;

/// <summary>Health thresholds that start a new phase, each firing once, in order.</summary>
public sealed class PhaseTable
{
    private readonly double[] thresholds;
    public int Current { get; private set; }

    public PhaseTable(IEnumerable<double> thresholds)
    {
        this.thresholds = thresholds.OrderByDescending(t => t).ToArray();
    }

    /// <summary>Returns the index (1-based) of a newly reached phase, or 0 if none.</summary>
    public int Check(double healthFraction)
    {
        if (Current < thresholds.Length && healthFraction <= thresholds[Current])
            return ++Current;
        return 0;
    }
}
