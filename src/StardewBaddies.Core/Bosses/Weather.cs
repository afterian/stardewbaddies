namespace StardewBaddies.Core.Bosses;

/// <summary>
/// A weather dial (Doctor Drizzle's Weather Engine): it clicks round the weathers in order, one turn each, and points
/// at the next one so players always know what's coming. From DoubleFromPhase on it skips: two weathers at once.
/// </summary>
public sealed class WeatherDef
{
    public List<string> Order { get; set; } = new() { "Rain", "Storm", "Wind", "Sun" };

    /// <summary>How long each turn lasts, per phase (the last entry repeats).</summary>
    public List<int> TurnMs { get; set; } = new() { 15000 };

    /// <summary>The dial ticks over this long before a turn ends (announced).</summary>
    public int WarnMs { get; set; } = 3000;

    /// <summary>From this phase on two weathers are on at once: this one and the next (-1 = never).</summary>
    public int DoubleFromPhase { get; set; } = -1;

    /// <summary>When the partner is down the Engine goes haywire: turns this much shorter, and Sun turns this much longer.</summary>
    public double HaywireScale { get; set; } = 0.6;
    public double HaywireSunScale { get; set; } = 1.6;

    /// <summary>Damage the boss takes while the Sun is out (it overheats).</summary>
    public double SunDamageTaken { get; set; } = 2;

    /// <summary>Wind pushes players this fast (pixels per frame).</summary>
    public double WindPush { get; set; } = 0.8;
}

public enum WeatherEvent { None, Warn, Turned }

/// <summary>The dial: which weathers are on now, and which comes next.</summary>
public sealed class WeatherClock
{
    private readonly WeatherDef def;
    private int msInTurn;

    public WeatherClock(WeatherDef def) => this.def = def;

    /// <summary>Turns so far; the dial points at Order[Turn].</summary>
    public int Turn { get; private set; }

    public bool Warning { get; private set; }

    public string Current => def.Order[Turn % def.Order.Count];
    public string Next => def.Order[(Turn + 1) % def.Order.Count];

    /// <summary>The weathers on now: the current one, plus the next when the dial skips.</summary>
    public IReadOnlyList<string> Active(int phase)
        => def.DoubleFromPhase >= 0 && phase >= def.DoubleFromPhase ? new[] { Current, Next } : new[] { Current };

    public bool IsOn(string weather, int phase) => Active(phase).Contains(weather, StringComparer.OrdinalIgnoreCase);

    /// <summary>How long this turn lasts.</summary>
    public int TurnLength(int phase, bool haywire)
    {
        double ms = TideClock.ForPhase(def.TurnMs, phase, 15000);
        if (haywire)
            ms *= IsOn("Sun", phase) ? def.HaywireSunScale : def.HaywireScale;
        return Math.Max(2000, (int)ms);
    }

    /// <summary>0-1 through the current turn.</summary>
    public double Progress(int phase, bool haywire) => Math.Clamp(msInTurn / (double)TurnLength(phase, haywire), 0, 1);

    public WeatherEvent Step(int ms, int phase, bool haywire)
    {
        msInTurn += ms;
        int length = TurnLength(phase, haywire);
        if (msInTurn >= length)
        {
            msInTurn = 0;
            Warning = false;
            Turn++;
            return WeatherEvent.Turned;
        }
        if (!Warning && msInTurn >= length - def.WarnMs)
        {
            Warning = true;
            return WeatherEvent.Warn;
        }
        return WeatherEvent.None;
    }
}
