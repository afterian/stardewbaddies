using StardewBaddies.Core.Combat;

namespace StardewBaddies.Core.Zones;

/// <summary>Rays: lines out from the centre at even angles (eyes opening). Lanes: parallel bars across the arena (ink waves).
/// Bar: a row across the boss from side to side, ignoring its facing (a beam between the choir's ghosts).</summary>
public enum ZoneShape { Circle, Ring, Line, Cross, Cone, Arc, Rays, Lanes, Bar }

/// <summary>Where an attack hurts, in whole tiles around a centre tile.</summary>
public sealed class ZoneDef
{
    public ZoneShape Shape { get; set; } = ZoneShape.Circle;

    /// <summary>Circle and ring outer radius, in tiles (0 = a single tile).</summary>
    public int Radius { get; set; }

    /// <summary>Ring inner radius: tiles closer than this are safe.</summary>
    public int InnerRadius { get; set; }

    /// <summary>Line and cross length from the centre, in tiles.</summary>
    public int Length { get; set; }

    /// <summary>Line and cross width, in tiles (odd numbers centre best). For a cone, the width at its far end.</summary>
    public int Width { get; set; } = 1;

    /// <summary>Lines and cones start this many tiles ahead of the centre (in front of a big boss's mouth).</summary>
    public int Offset { get; set; }

    /// <summary>Lines, crosses and bars: this many tiles down the middle are safe (two lanes side by side).</summary>
    public int Gap { get; set; }

    /// <summary>The zone follows the target until the hold starts, then locks. The boss leaps or burrows onto it.</summary>
    public bool Tracks { get; set; }

    /// <summary>
    /// With <see cref="Tracks"/>: the boss still leaps or burrows onto the zone, but the zone is pinned where the target
    /// stood when the attack started and never follows them (the belly-flop, the burrow).
    /// </summary>
    public bool Pinned { get; set; }

    /// <summary>The zone follows the target during the windup and track.</summary>
    public bool Follows => Tracks && !Pinned;

    /// <summary>How many copies of the zone (spit volleys); the first is on the target, the rest nearby.</summary>
    public int Count { get; set; } = 1;

    /// <summary>Extra copies land up to this many tiles from the target.</summary>
    public int Spread { get; set; } = 2;

    /// <summary>Centre the zone on the boss instead of the target.</summary>
    public bool OnSelf { get; set; }

    /// <summary>Circles and rings: a safe wedge this many degrees wide, pointing the zone's way (the ink ring's gap).</summary>
    public int GapDegrees { get; set; }

    /// <summary>Rays: how many (fewer as parts break, see AttackDef.FewerWith).</summary>
    public int Rays { get; set; } = 4;

    /// <summary>Rays: turned this many degrees from the zone's way (an orbit turns a little each step).</summary>
    public int RayTurn { get; set; }

    /// <summary>Lanes: tiles from one lane to the next. Radius is how many lanes on each side of the middle one.</summary>
    public int Spacing { get; set; } = 3;

    /// <summary>Lanes: moved this many tiles sideways (a log roll steps across, one lane at a time).</summary>
    public int Shift { get; set; }

    /// <summary>Not drawn on the ground: the boss's own glow is the warning (a stare).</summary>
    public bool Hidden { get; set; }

    /// <summary>Put the zone this many tiles from the target, in a random direction (where a blink lands).</summary>
    public int Away { get; set; }

    /// <summary>Worst-case walk to leave the zone, in tiles, measured from the player's centre.</summary>
    public double EscapeTiles => Shape switch
    {
        ZoneShape.Circle => Radius + 0.5 + PlayerMovement.HalfBodyTiles,
        ZoneShape.Ring => (Radius - InnerRadius + 1) / 2.0 + PlayerMovement.HalfBodyTiles,
        ZoneShape.Arc => Radius + 0.5 + PlayerMovement.HalfBodyTiles,
        _ when Gap > 0 => Math.Max(1, (Width - Gap) / 2) / 2.0 + PlayerMovement.HalfBodyTiles,
        _ => Width / 2.0 + PlayerMovement.HalfBodyTiles,
    };

    /// <summary>Screen angle of a direction in degrees (0 right, 90 down).</summary>
    public static double DirAngle(int dir) => dir switch { 0 => -90, 1 => 0, 3 => 180, _ => 90 };

    /// <summary>
    /// Tile offsets from the centre tile, for a zone pointing in <paramref name="dir"/> (0 up, 1 right, 2 down, 3 left).
    /// <paramref name="fewer"/> removes that many rays (broken eyes).
    /// </summary>
    public IReadOnlyList<(int X, int Y)> Tiles(int dir = 2, int fewer = 0)
    {
        var tiles = new List<(int, int)>();
        switch (Shape)
        {
            case ZoneShape.Circle:
            case ZoneShape.Ring:
                for (int y = -Radius; y <= Radius; y++)
                    for (int x = -Radius; x <= Radius; x++)
                    {
                        double d = Math.Sqrt(x * x + y * y);
                        if (d <= Radius + 0.5 && (Shape == ZoneShape.Circle || d > InnerRadius - 0.5))
                            tiles.Add((x, y));
                    }
                break;
            case ZoneShape.Arc:
                // The half circle in front (a sweep): tiles at least one step ahead along the facing.
                for (int along = 1; along <= Radius; along++)
                    for (int across = -Radius; across <= Radius; across++)
                    {
                        double d = Math.Sqrt(along * along + across * across);
                        if (d <= Radius + 0.5 && d > InnerRadius - 0.5)
                            tiles.Add(Point(dir, along + Offset, across));
                    }
                break;
            case ZoneShape.Line:
                AddBar(tiles, dir);
                break;
            case ZoneShape.Rays:
            {
                int n = Math.Max(1, Rays - Math.Max(0, fewer));
                double start = DirAngle(dir) + RayTurn;
                for (int i = 0; i < n; i++)
                {
                    double a = (start + i * 360.0 / n) * Math.PI / 180;
                    for (int along = 1 + Offset; along <= Length + Offset; along++)
                        tiles.Add(((int)Math.Round(along * Math.Cos(a)), (int)Math.Round(along * Math.Sin(a))));
                }
                break;
            }
            case ZoneShape.Lanes:
                for (int k = -Radius; k <= Radius; k++)
                    for (int along = -Length; along <= Length; along++)
                        for (int w = 0; w < Math.Max(1, Width); w++)
                            tiles.Add(Point(dir, along, k * Spacing + w - Width / 2 + Shift));
                break;
            case ZoneShape.Cross:
                for (int d = 0; d < 4; d++)
                    AddBar(tiles, d);
                break;
            case ZoneShape.Bar:
                // Side to side through the centre, Length each way, Width rows thick.
                int rows = Width / 2;
                for (int x = -Length; x <= Length; x++)
                    for (int y = -rows; y <= rows; y++)
                        if (Gap <= 0 || Math.Abs(y) > (Gap - 1) / 2)
                            tiles.Add((x, y));
                break;
            case ZoneShape.Cone:
                for (int along = 0; along <= Length; along++)
                {
                    int half = (int)Math.Floor((Width - 1) / 2.0 * along / Math.Max(1, Length) + 0.5);
                    for (int across = -half; across <= half; across++)
                        tiles.Add(Point(dir, along + Offset, across));
                }
                break;
        }
        if (GapDegrees > 0 && Shape is ZoneShape.Circle or ZoneShape.Ring)
        {
            double aim = DirAngle(dir);
            tiles.RemoveAll(t =>
            {
                if (t.Item1 == 0 && t.Item2 == 0)
                    return false;
                double a = Math.Atan2(t.Item2, t.Item1) * 180 / Math.PI;
                double diff = Math.Abs(((a - aim) % 360 + 540) % 360 - 180);
                return diff <= GapDegrees / 2.0;
            });
        }
        return tiles.Distinct().ToList();
    }

    private void AddBar(List<(int, int)> tiles, int dir)
    {
        int half = Width / 2;
        for (int along = 0; along <= Length; along++)
            for (int across = -half; across <= half; across++)
                if (Gap <= 0 || Math.Abs(across) > (Gap - 1) / 2)
                    tiles.Add(Point(dir, along + Offset, across));
    }

    private static (int, int) Point(int dir, int along, int across) => dir switch
    {
        0 => (across, -along),
        1 => (along, across),
        3 => (-along, across),
        _ => (across, along),
    };

    /// <summary>Edge mask for each tile (N=1, E=2, S=4, W=8): which sides border a tile outside the zone.</summary>
    public static Dictionary<(int X, int Y), int> EdgeMasks(IEnumerable<(int X, int Y)> tiles)
    {
        var set = new HashSet<(int, int)>(tiles);
        var result = new Dictionary<(int X, int Y), int>();
        foreach (var (x, y) in set)
        {
            int m = 0;
            if (!set.Contains((x, y - 1))) m |= 1;
            if (!set.Contains((x + 1, y))) m |= 2;
            if (!set.Contains((x, y + 1))) m |= 4;
            if (!set.Contains((x - 1, y))) m |= 8;
            result[(x, y)] = m;
        }
        return result;
    }
}
