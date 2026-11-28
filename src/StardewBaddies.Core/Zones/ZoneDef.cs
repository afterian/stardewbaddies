using StardewBaddies.Core.Combat;

namespace StardewBaddies.Core.Zones;

/// <summary>Bar: a row across the boss from side to side, ignoring its facing (a beam between the choir's ghosts).</summary>
public enum ZoneShape { Circle, Ring, Line, Cross, Cone, Arc, Bar }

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

    /// <summary>The zone follows the target until the hold starts, then locks.</summary>
    public bool Tracks { get; set; }

    /// <summary>How many copies of the zone (spit volleys); the first is on the target, the rest nearby.</summary>
    public int Count { get; set; } = 1;

    /// <summary>Extra copies land up to this many tiles from the target.</summary>
    public int Spread { get; set; } = 2;

    /// <summary>Centre the zone on the boss instead of the target.</summary>
    public bool OnSelf { get; set; }

    /// <summary>Worst-case walk to leave the zone, in tiles, measured from the player's centre.</summary>
    public double EscapeTiles => Shape switch
    {
        ZoneShape.Circle => Radius + 0.5 + PlayerMovement.HalfBodyTiles,
        ZoneShape.Ring => (Radius - InnerRadius + 1) / 2.0 + PlayerMovement.HalfBodyTiles,
        ZoneShape.Arc => Radius + 0.5 + PlayerMovement.HalfBodyTiles,
        _ when Gap > 0 => Math.Max(1, (Width - Gap) / 2) / 2.0 + PlayerMovement.HalfBodyTiles,
        _ => Width / 2.0 + PlayerMovement.HalfBodyTiles,
    };

    /// <summary>Tile offsets from the centre tile, for a zone pointing in <paramref name="dir"/> (0 up, 1 right, 2 down, 3 left).</summary>
    public IReadOnlyList<(int X, int Y)> Tiles(int dir = 2)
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
