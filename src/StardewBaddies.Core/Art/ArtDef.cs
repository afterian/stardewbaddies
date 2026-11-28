namespace StardewBaddies.Core.Art;

/// <summary>
/// How a boss's sprite strips map onto its states and attack beats. Loaded from assets/art/&lt;boss&gt;.json.
/// Strips are PNGs in artwork/exports (copied to assets/sprites in the built mod), frames left to right, no gutters.
/// </summary>
public sealed class ArtDef
{
    public string Boss { get; set; } = "";

    /// <summary>Screen pixels per art pixel (vanilla uses 4).</summary>
    public float Scale { get; set; } = 4f;

    public Dictionary<string, StripDef> Strips { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Strip per boss state: Asleep, Waking, Idle, Moving, Staggered, Dead.</summary>
    public Dictionary<string, string> States { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Strips and effects per attack id (phase roars included).</summary>
    public Dictionary<string, AttackArt> Attacks { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Strips for the boss's adds (optional).</summary>
    public AddArt? Adds { get; set; }

    /// <summary>Puff played where each add appears (optional).</summary>
    public string? AddSpawn { get; set; }

    /// <summary>Every strip name this file refers to, for validation.</summary>
    public IEnumerable<string> ReferencedStrips()
    {
        foreach (var s in States.Values) yield return s;
        foreach (var a in Attacks.Values)
        {
            foreach (var s in a.Beats.Values) yield return s;
            if (a.Projectile != null) yield return a.Projectile;
            if (a.Impact != null) yield return a.Impact;
        }
        if (Adds != null)
            foreach (var s in new[] { Adds.Idle, Adds.Hop, Adds.HopSide, Adds.Hurt, Adds.Vanish })
                if (s != null) yield return s;
        if (AddSpawn != null) yield return AddSpawn;
    }
}

/// <summary>One animation strip.</summary>
public sealed class StripDef
{
    /// <summary>File name in assets/sprites without ".png".</summary>
    public string File { get; set; } = "";
    public int FrameWidth { get; set; } = 32;
    public int FrameHeight { get; set; } = 32;

    /// <summary>Pixel in the frame that sits on the anchor point (the ground for bodies). X centre, Y bottom edge.</summary>
    public int AnchorX { get; set; } = 16;
    public int AnchorY { get; set; } = 32;

    /// <summary>How long each frame shows at its authored speed. The length is the frame count.</summary>
    public int[] FrameMs { get; set; } = Array.Empty<int>();
    public bool Loop { get; set; }

    public int Frames => FrameMs.Length;
    public int DurationMs => FrameMs.Sum();
}

/// <summary>Art for one attack.</summary>
public sealed class AttackArt
{
    /// <summary>Strip per beat name (Windup, Track, Hold, Strike, Recovery). A strip on several beats in a row is
    /// stretched over all of them, so difficulty changes to the hold keep the animation in step.</summary>
    public Dictionary<string, string> Beats { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Cosmetic shot that flies from the boss to each marked tile during the hold (optional).</summary>
    public string? Projectile { get; set; }

    /// <summary>Effect played on each zone centre when the attack strikes (optional).</summary>
    public string? Impact { get; set; }
}

/// <summary>Strips for small adds.</summary>
public sealed class AddArt
{
    public string? Idle { get; set; }
    public string? Hop { get; set; }

    /// <summary>Hop facing right; mirrored for left.</summary>
    public string? HopSide { get; set; }
    public string? Hurt { get; set; }
    public string? Vanish { get; set; }
}
