using System.Globalization;
using Microsoft.Xna.Framework;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewValley.Monsters;

namespace StardewBaddies.Rendering;

/// <summary>A boss's synced state, read back from its modData. Works the same on the host and on farmhands.</summary>
internal readonly struct BossView
{
    public BossDef Def { get; init; }
    public BossState State { get; init; }
    public AttackDef? Attack { get; init; }
    public double Elapsed { get; init; }
    public double HoldScale { get; init; }
    public int Dir { get; init; }
    public bool InAir { get; init; }
    public bool Moving { get; init; }
    public double Poise { get; init; }
    public int MaxHealth { get; init; }
    public List<Point> Zones { get; init; }
    public int Phase { get; init; }
    public HashSet<string> Broken { get; init; }
    public int FlinchMs { get; init; }
    public int Facing { get; init; }

    /// <summary>While Held: what's holding it (stuck-tree, rest, sniff, lure-walk, eat, snare).</summary>
    public string Held { get; init; }

    /// <summary>Multi-body bosses: the member doing the current attack (empty = all).</summary>
    public string Lead { get; init; }
    public int HeldMs { get; init; }

    /// <summary>Marks on the ground: (kind, tile).</summary>
    public List<(string Kind, Point Tile)> Marks { get; init; }

    /// <summary>The tide (bosses with one): low or high, about to turn, 0-1 through it, and the spot it started from.</summary>
    public bool TideLow { get; init; }
    public bool TideWarn { get; init; }
    public double TideProgress { get; init; }
    public Point TideHome { get; init; }
    public bool HasTide { get; init; }

    /// <summary>Zone tiles that are safe this attack.</summary>
    public HashSet<Point> ZoneSkip { get; init; }

    /// <summary>Multiplayer id of the grabbed player (0 = none), and of the one wearing the freed part.</summary>
    public long Grabbed { get; init; }
    public long Rider { get; init; }

    public string FlinchPart { get; init; }

    /// <summary>The boss's meter (the dam): 0-1 full, whole sections built, and the tile it stands on.</summary>
    public bool HasMeter { get; init; }
    public double MeterFill { get; init; }
    public int MeterSections { get; init; }
    public Point MeterTile { get; init; }

    /// <summary>A boss with a partner: "engine" or "partner" once that one is down; the partner's health.</summary>
    public string Down { get; init; }
    public int PartnerHealth { get; init; }
    public int PartnerMax { get; init; }

    /// <summary>The weather dial: what's on now, what's next, and whether it's about to turn.</summary>
    public List<string> Weather { get; init; }
    public List<string> NextWeather { get; init; }
    public bool WeatherWarn { get; init; }
    public bool HasWeather => Def.Weather != null && Weather != null;

    /// <summary>Rays lost to broken parts for this attack.</summary>
    public int Fewer(AttackDef a)
    {
        if (a.FewerWith == null) return 0;
        var broken = Broken;
        return Def.Parts.Count(p => string.Equals(p.Group, a.FewerWith, StringComparison.OrdinalIgnoreCase) && broken.Contains(p.Id));
    }

    /// <summary>Dash start in world pixels (feet), while charging.</summary>
    public Vector2? DashFrom { get; init; }

    public Beat Beat => Attack != null && State is BossState.Attacking or BossState.Roaring
        ? AttackTimeline.At(Attack, Elapsed, HoldScale)
        : Beat.Done;

    /// <summary>0..1 progress through the current beat.</summary>
    public double BeatProgress
    {
        get
        {
            if (Attack == null) return 0;
            var beat = Beat;
            if (beat == Beat.Done) return 1;
            int start = AttackTimeline.StartOf(Attack, beat, HoldScale);
            int end = AttackTimeline.StartOf(Attack, beat + 1, HoldScale);
            return end <= start ? 1 : Math.Clamp((Elapsed - start) / (end - start), 0, 1);
        }
    }

    /// <summary>Milliseconds into the current beat, and how long the beat lasts.</summary>
    public (double Into, double Length) BeatTime
    {
        get
        {
            if (Attack == null) return (0, 0);
            var beat = Beat;
            if (beat == Beat.Done) return (0, 0);
            int start = AttackTimeline.StartOf(Attack, beat, HoldScale);
            int end = AttackTimeline.StartOf(Attack, beat + 1, HoldScale);
            return (Elapsed - start, end - start);
        }
    }

    /// <summary>The leap's travel (0 take-off .. 1 over the circle) and height (0 .. 1), see <see cref="LeapArc"/>.</summary>
    public (double Travel, double Height) Leap
    {
        get
        {
            var (into, length) = BeatTime;
            return LeapArc.At(Beat, into, length);
        }
    }

    private static Vector2? ParseVector(string? raw)
    {
        var xy = (raw ?? "").Split(',');
        return xy.Length == 2 && float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
            && float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y) ? new Vector2(x, y) : null;
    }

    /// <summary>True when every part of the group is broken.</summary>
    public bool GroupBroken(string? group)
    {
        if (group == null) return false;
        var inGroup = Def.Parts.Where(p => string.Equals(p.Group, group, StringComparison.OrdinalIgnoreCase)).ToList();
        var broken = Broken;
        return inGroup.Count > 0 && inGroup.All(p => broken.Contains(p.Id));
    }

    public static BossView? Read(Monster m, BossRegistry registry)
    {
        var def = registry.DefOf(m);
        if (def == null)
            return null;
        var d = m.modData;
        Enum.TryParse(d.GetValueOrDefault(Ids.KeyState), out BossState state);
        string attackId = d.GetValueOrDefault(Ids.KeyAttack) ?? "";
        AttackDef? attack = def.Attacks.FirstOrDefault(a => a.Id == attackId) ?? def.Phases.Select(p => p.Roar).FirstOrDefault(r => r.Id == attackId);
        var zones = new List<Point>();
        foreach (string part in (d.GetValueOrDefault(Ids.KeyZones) ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var xy = part.Split(',');
            if (xy.Length == 2 && int.TryParse(xy[0], out int x) && int.TryParse(xy[1], out int y))
                zones.Add(new Point(x, y));
        }
        var marks = new List<(string, Point)>();
        foreach (string mark in (d.GetValueOrDefault(Ids.KeyMarks) ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p3 = mark.Split(',');
            if (p3.Length == 3 && int.TryParse(p3[1], out int mx) && int.TryParse(p3[2], out int my))
                marks.Add((p3[0], new Point(mx, my)));
        }
        var skip = new HashSet<Point>();
        foreach (string part in (d.GetValueOrDefault(Ids.KeyZoneSkip) ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var xy = part.Split(',');
            if (xy.Length == 2 && int.TryParse(xy[0], out int x) && int.TryParse(xy[1], out int y))
                skip.Add(new Point(x, y));
        }
        var tide = (d.GetValueOrDefault(Ids.KeyTide) ?? "").Split(',');
        var meter = (d.GetValueOrDefault(Ids.KeyMeter) ?? "").Split(',');
        bool hasMeter = meter.Length == 4 && int.TryParse(meter[0], out _);
        var partnerHp = (d.GetValueOrDefault(Ids.KeyPartnerHealth) ?? "").Split(',');
        var sky = (d.GetValueOrDefault(Ids.KeyWeather) ?? "").Split(';');
        return new BossView
        {
            HasTide = tide.Length >= 5,
            TideLow = tide[0] == "low",
            TideWarn = tide.Length > 1 && tide[1] == "warn",
            TideProgress = tide.Length > 2 && int.TryParse(tide[2], out int tp) ? tp / 100.0 : 0,
            TideHome = tide.Length >= 5 && int.TryParse(tide[3], out int hx) && int.TryParse(tide[4], out int hy) ? new Point(hx, hy) : m.TilePoint,
            ZoneSkip = skip,
            Down = d.GetValueOrDefault(Ids.KeyDown) ?? "",
            PartnerHealth = partnerHp.Length == 2 && int.TryParse(partnerHp[0], out int php) ? php : 0,
            PartnerMax = partnerHp.Length == 2 && int.TryParse(partnerHp[1], out int pmx) ? pmx : 0,
            Weather = sky.Length >= 4 ? sky[0].Split('+', StringSplitOptions.RemoveEmptyEntries).ToList() : new(),
            NextWeather = sky.Length >= 4 ? sky[1].Split('+', StringSplitOptions.RemoveEmptyEntries).ToList() : new(),
            WeatherWarn = sky.Length >= 4 && sky[2] == "warn",
            HasMeter = hasMeter,
            MeterFill = hasMeter ? int.Parse(meter[0]) / 100.0 : 0,
            MeterSections = hasMeter && int.TryParse(meter[1], out int ms) ? ms : 0,
            MeterTile = hasMeter && int.TryParse(meter[2], out int mtx) && int.TryParse(meter[3], out int mty) ? new Point(mtx, mty) : Point.Zero,
            Grabbed = long.TryParse(d.GetValueOrDefault(Ids.KeyGrab), out long g) ? g : 0,
            Rider = long.TryParse(d.GetValueOrDefault(Ids.KeyRider), out long r) ? r : 0,
            FlinchPart = d.GetValueOrDefault(Ids.KeyFlinchPart) ?? "",
            Held = d.GetValueOrDefault(Ids.KeyHeld) ?? "",
            Lead = d.GetValueOrDefault(Ids.KeyLead) ?? "",
            HeldMs = int.TryParse(d.GetValueOrDefault(Ids.KeyHeldMs), out int hm) ? hm : 0,
            Marks = marks,
            Def = def,
            State = state,
            Attack = attack,
            Elapsed = double.TryParse(d.GetValueOrDefault(Ids.KeyElapsed), NumberStyles.Float, CultureInfo.InvariantCulture, out double e) ? e : 0,
            HoldScale = double.TryParse(d.GetValueOrDefault(Ids.KeyHoldScale), NumberStyles.Float, CultureInfo.InvariantCulture, out double h) ? h : 1,
            Dir = int.TryParse(d.GetValueOrDefault(Ids.KeyDir), out int dir) ? dir : 2,
            InAir = d.GetValueOrDefault(Ids.KeyAir) == "1",
            Moving = d.GetValueOrDefault(Ids.KeyMoving) == "1",
            Poise = int.TryParse(d.GetValueOrDefault(Ids.KeyPoise), out int p) ? p / 100.0 : 0,
            MaxHealth = int.TryParse(d.GetValueOrDefault(Ids.KeyMaxHealth), out int mh) ? mh : m.MaxHealth,
            Zones = zones,
            Phase = int.TryParse(d.GetValueOrDefault(Ids.KeyPhase), out int ph) ? ph : 0,
            Broken = (d.GetValueOrDefault(Ids.KeyBroken) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase),
            FlinchMs = int.TryParse(d.GetValueOrDefault(Ids.KeyFlinchMs), out int fm) ? fm : 1500,
            Facing = m.FacingDirection,
            DashFrom = ParseVector(d.GetValueOrDefault(Ids.KeyDashFrom)),
        };
    }
}
