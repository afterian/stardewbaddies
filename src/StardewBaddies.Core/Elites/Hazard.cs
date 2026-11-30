using System.Globalization;
using System.Text;

namespace StardewBaddies.Core.Elites;

public enum HazardPhase { Warn, Strike, Linger, Done }

/// <summary>
/// A marked patch of ground from an elite: it warns (drawn on the ground, filling up), strikes once, then may linger
/// (a burning tile) and hurt on a timer. The host runs them; everyone draws them from the location's modData.
/// </summary>
public sealed class Hazard
{
    /// <summary>How long the strike is drawn.</summary>
    public const int StrikeMs = 150;

    public int Id { get; set; }

    /// <summary>What it looks like: smack, bolt, burn, blast, rune, split.</summary>
    public string Kind { get; set; } = "smack";

    public List<(int X, int Y)> Tiles { get; set; } = new();
    public int WarnMs { get; set; }
    public int LingerMs { get; set; }
    public int TickMs { get; set; } = 800;
    public int Elapsed { get; set; }

    /// <summary>Where a bolt comes from (world pixels), for the lightning line.</summary>
    public int FromX { get; set; }
    public int FromY { get; set; }

    // Host only (not synced).
    public int Damage { get; set; }
    public int LingerDamage { get; set; }
    public int SlowMs { get; set; }

    /// <summary>Host only: runs once when the strike lands (summoned friends come up, a split happens).</summary>
    public Action? OnStrike { get; set; }

    /// <summary>Host only: runs for each player the strike or a linger tick hurts (a vampiric heal). The argument is the damage.</summary>
    public Action<int>? OnHit { get; set; }

    public bool Harmless => Damage <= 0 && LingerDamage <= 0;

    public int TotalMs => WarnMs + StrikeMs + LingerMs;

    public HazardPhase PhaseAt(int elapsed) =>
        elapsed < WarnMs ? HazardPhase.Warn
        : elapsed < WarnMs + StrikeMs ? HazardPhase.Strike
        : elapsed < TotalMs ? HazardPhase.Linger
        : HazardPhase.Done;

    public HazardPhase Phase => PhaseAt(Elapsed);

    /// <summary>0 to 1 through the warning.</summary>
    public double Fill => WarnMs <= 0 ? 1 : Math.Clamp(Elapsed / (double)WarnMs, 0, 1);

    /// <summary>
    /// Moves time on and says what happened in between: whether the strike landed, and how many linger ticks went off
    /// (one at the start of the linger, then one every TickMs).
    /// </summary>
    public (bool Struck, int Ticks) Advance(int ms)
    {
        int before = Elapsed;
        Elapsed += Math.Max(0, ms);
        bool struck = before < WarnMs && Elapsed >= WarnMs;
        int ticks = 0;
        if (LingerMs > 0 && TickMs > 0)
        {
            int start = WarnMs + StrikeMs;
            int end = TotalMs - 1;
            ticks = TicksBefore(Math.Min(Elapsed, end), start) - TicksBefore(Math.Min(before, end), start);
        }
        return (struck, ticks);
    }

    /// <summary>Ticks that have gone off by <paramref name="t"/> (ticks at start, start + TickMs, ...).</summary>
    private int TicksBefore(int t, int start) => t < start ? 0 : (t - start) / TickMs + 1;

    /// <summary>"id kind warn linger elapsed fromX fromY x,y;x,y" for modData.</summary>
    public string Serialize()
    {
        var sb = new StringBuilder();
        sb.Append(Id).Append(' ').Append(Kind).Append(' ').Append(WarnMs).Append(' ').Append(LingerMs).Append(' ').Append(Elapsed)
          .Append(' ').Append(FromX).Append(' ').Append(FromY).Append(' ');
        sb.Append(string.Join(";", Tiles.Select(t => t.X.ToString(CultureInfo.InvariantCulture) + "," + t.Y.ToString(CultureInfo.InvariantCulture))));
        return sb.ToString();
    }

    public static Hazard? Parse(string raw)
    {
        var parts = raw.Split(' ');
        if (parts.Length < 8)
            return null;
        if (!int.TryParse(parts[0], out int id) || !int.TryParse(parts[2], out int warn) || !int.TryParse(parts[3], out int linger)
            || !int.TryParse(parts[4], out int elapsed) || !int.TryParse(parts[5], out int fx) || !int.TryParse(parts[6], out int fy))
            return null;
        var tiles = new List<(int, int)>();
        foreach (string t in parts[7].Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var xy = t.Split(',');
            if (xy.Length == 2 && int.TryParse(xy[0], out int x) && int.TryParse(xy[1], out int y))
                tiles.Add((x, y));
        }
        return new Hazard { Id = id, Kind = parts[1], WarnMs = warn, LingerMs = linger, Elapsed = elapsed, FromX = fx, FromY = fy, Tiles = tiles };
    }

    public static string SerializeAll(IEnumerable<Hazard> hazards) => string.Join("|", hazards.Select(h => h.Serialize()));

    public static List<Hazard> ParseAll(string? raw)
        => string.IsNullOrEmpty(raw) ? new List<Hazard>() : raw.Split('|').Select(Parse).Where(h => h != null).Select(h => h!).ToList();
}
