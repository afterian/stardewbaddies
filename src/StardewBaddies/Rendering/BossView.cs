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
        return new BossView
        {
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
