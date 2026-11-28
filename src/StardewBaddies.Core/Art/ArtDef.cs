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

    /// <summary>Per phase ("1", "2" ...): state strips that replace the ones in States (moods).</summary>
    public Dictionary<string, Dictionary<string, string>> PhaseStates { get; set; } = new();

    /// <summary>Part layers drawn at each body frame's head point (antlers, nest).</summary>
    public List<PartArt> Parts { get; set; } = new();

    /// <summary>Hit flash strip: plays briefly instead of the current one when the boss is hurt (optional).</summary>
    public string? Hurt { get; set; }

    /// <summary>Strip per hold kind (stuck-tree, rest, sniff, eat ...). A missing kind shows idle, or walking while it moves.</summary>
    public Dictionary<string, string> Holds { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Pops up over a part at the start of every attack while that part is intact (Gerald's "!").</summary>
    public string? Alert { get; set; }
    public string? AlertPart { get; set; }

    /// <summary>Played where the boss charges into a tree.</summary>
    public string? StuckEffect { get; set; }

    /// <summary>Played at the mouth now and then while it eats a lure.</summary>
    public string? EatEffect { get; set; }

    /// <summary>Strips for marks left on the ground, by kind ("mud").</summary>
    public Dictionary<string, string> Marks { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Played on the body when a hit glances off a shield (Shielded attacks).</summary>
    public string? ShieldGlint { get; set; }

    /// <summary>
    /// The strip for one body of a multi-body boss: "name-member" when the file has it, else the shared "name".
    /// </summary>
    public string Resolve(string name, string? member)
        => member != null && Strips.ContainsKey(name + "-" + member) ? name + "-" + member : name;

    /// <summary>Per phase ("1", "2"): a small looping effect over the head (steam, sparks) showing the mood.</summary>
    public Dictionary<string, string> Mood { get; set; } = new();

    /// <summary>The tide: a water line tile (repeated across the arena) and the shimmer that warns it's about to turn.</summary>
    public string? TideLine { get; set; }
    public string? TideShimmer { get; set; }

    /// <summary>Drawn over a grabbed player, and played when they get free.</summary>
    public string? Grab { get; set; }
    public string? GrabFree { get; set; }

    /// <summary>Over a player who got stared at.</summary>
    public string? Stared { get; set; }

    /// <summary>Played where a copy (reflection) pops.</summary>
    public string? DecoyPop { get; set; }

    /// <summary>Drawn on the head of the player who broke RiderPart (the freed sea star).</summary>
    public string? Rider { get; set; }
    public string? RiderPart { get; set; }

    /// <summary>Clue strips for the trail leading to a world boss (empty = Bartholomew's hoofprints, twigs and bush).</summary>
    public List<string> Clues { get; set; } = new();

    /// <summary>Helpers that carry to the boss's meter (the beaver apprentices), and what they drop when bonked.</summary>
    public AddArt? Carriers { get; set; }
    public string? CarrierDrop { get; set; }

    /// <summary>The boss's meter on the ground: one cel per sections built (0 = empty). Played where it gets smashed. On the name bar.</summary>
    public string? Meter { get; set; }
    public string? MeterSmash { get; set; }
    public string? MeterIcon { get; set; }

    /// <summary>Played on the boss over and over while its next attack is empowered (Main Character).</summary>
    public string? Empowered { get; set; }

    /// <summary>Played where a cut-out (the cardboard sidekick) gets knocked flat.</summary>
    public string? SidekickFlat { get; set; }

    /// <summary>Drawn over the screen in phases with Fog (tiled).</summary>
    public string? Fog { get; set; }

    /// <summary>Played where a wrong hiding spot gets hit (a squirrel pops out).</summary>
    public string? WrongBush { get; set; }

    /// <summary>Looping over a napping boss (Zzz).</summary>
    public string? NapEffect { get; set; }

    /// <summary>The partner's own strips while it repairs, pockets a lure or hops away (keys: repair, pocket, hop, hop-side, flight).</summary>
    public Dictionary<string, string> PartnerHolds { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The body's idle look while a weather is on (Sun: the overheating engine).</summary>
    public Dictionary<string, string> WeatherStates { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The body's idle look once the partner is down (the haywire engine).</summary>
    public string? Haywire { get; set; }

    /// <summary>The weather dial on the body's "dial" socket, one cel per weather in order; it shows the next one.</summary>
    public string? Dial { get; set; }

    /// <summary>Played on the ground while the wind blows, and over the arena while the sun shines.</summary>
    public string? WindFx { get; set; }
    public string? SunFx { get; set; }

    /// <summary>Played over the body while the partner repairs it.</summary>
    public string? RepairFx { get; set; }

    /// <summary>Every strip name this file refers to, for validation.</summary>
    public IEnumerable<string> ReferencedStrips()
    {
        foreach (var s in Clues) yield return s;
        foreach (var s in Mood.Values) yield return s;
        foreach (var s in new[] { TideLine, TideShimmer, Grab, GrabFree, Stared, DecoyPop, Rider, CarrierDrop, Meter, MeterSmash, MeterIcon, Fog, WrongBush, NapEffect, Empowered, SidekickFlat })
            if (s != null) yield return s;
        foreach (var p in Parts)
        {
            foreach (var s in p.States.Values) yield return s;
            if (p.Flinch != null) yield return p.Flinch;
            if (p.Side != null) yield return p.Side;
            if (p.SideBroken != null) yield return p.SideBroken;
        }
        foreach (var a in Attacks.Values)
            foreach (var s in new[] { a.TileFx, a.Aura, a.ZoneFx, a.Ghost, a.Ray })
                if (s != null) yield return s;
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
        if (Carriers != null)
            foreach (var s in new[] { Carriers.Idle, Carriers.Hop, Carriers.HopSide, Carriers.Hurt, Carriers.Vanish })
                if (s != null) yield return s;
        if (AddSpawn != null) yield return AddSpawn;
        foreach (var states in PhaseStates.Values)
            foreach (var st in states.Values) yield return st;
        foreach (var p in Parts)
            foreach (var st in new[] { p.Strip, p.Broken, p.BreakEffect })
                if (st != null) yield return st;
        foreach (var a in Attacks.Values)
        {
            foreach (var st in a.BrokenBeats.Values) yield return st;
            if (a.Trail != null) yield return a.Trail;
            if (a.Cast != null) yield return a.Cast;
        }
        foreach (var st in Strips.Values)
            if (st.Side != null) yield return st.Side;
        if (Hurt != null) yield return Hurt;
        foreach (var s in Holds.Values) yield return s;
        foreach (var s in Marks.Values) yield return s;
        foreach (var s in new[] { Alert, StuckEffect, EatEffect })
            if (s != null) yield return s;
        foreach (var p in Parts)
            if (p.Leaving != null) yield return p.Leaving;
        foreach (var a in Attacks.Values)
            foreach (var s in new[] { a.Sweep, a.Splash, a.AirStrip, a.HoldTiles, a.StrikeTiles })
                if (s != null) yield return s;
        foreach (var st in Strips.Values)
            if (st.Up != null) yield return st.Up;
        if (ShieldGlint != null) yield return ShieldGlint;
        foreach (var s in PartnerHolds.Values) yield return s;
        foreach (var s in WeatherStates.Values) yield return s;
        foreach (var s in new[] { Haywire, Dial, WindFx, SunFx, RepairFx })
            if (s != null) yield return s;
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

    /// <summary>Extra size for one-shot effects played in the world (a ring sized to its zone).</summary>
    public float Scale { get; set; } = 1;

    /// <summary>Strip to use when the boss faces right (mirrored for left; also used facing up).</summary>
    public string? Side { get; set; }

    /// <summary>Strip to use when the boss faces up (optional; otherwise the side strip).</summary>
    public string? Up { get; set; }

    /// <summary>First frame of this strip in the file, for files that hold several strips in a row (combo swings).</summary>
    public int Start { get; set; }

    /// <summary>Per frame: [x, y, pose] of the head point in the frame, where part layers attach (pose 0-3).</summary>
    public int[][]? Head { get; set; }

    /// <summary>Named attachment points (tentacles, eyes), one entry per frame, for parts with a Socket.</summary>
    public Dictionary<string, SocketCel[]>? Sockets { get; set; }

    public int Frames => FrameMs.Length;
    public int DurationMs => FrameMs.Sum();
}

/// <summary>Where a part sits in one body frame.</summary>
public sealed class SocketCel
{
    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>Frame of the part strip to show (0-3), unless the part animates by itself.</summary>
    public int Pose { get; set; }

    public float Scale { get; set; } = 1;
    public bool Visible { get; set; } = true;

    /// <summary>Expression for parts with States (an eye: open, blink, stare, heart ...). Empty = the part's Strip.</summary>
    public string State { get; set; } = "";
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

    /// <summary>Beats that use other strips once the attack's WeakenedWithout part group is broken.</summary>
    public Dictionary<string, string> BrokenBeats { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Effect left behind every tile during a dash (dust).</summary>
    public string? Trail { get; set; }

    /// <summary>Effect played from the boss at the strike, pointing along the zone (the bellow's sound blast).</summary>
    public string? Cast { get; set; }

    /// <summary>How high the body lifts during the hold, in art pixels (a hop before a belly flop).</summary>
    public float Lift { get; set; }

    /// <summary>Effect played in front of the boss at the strike, drawn facing down and turned to the boss's facing.</summary>
    public string? Sweep { get; set; }

    /// <summary>Splashes on a few zone tiles when the attack's slow applies (the belly-flop by the river).</summary>
    public string? Splash { get; set; }

    /// <summary>Airborne or underground attacks: drawn on the zone centre while the zone tracks and fills
    /// (a dirt mound, a shadow).</summary>
    public string? AirStrip { get; set; }

    /// <summary>The body is not drawn while the zone tracks and fills (burrowed). Otherwise it drops in over the hold.</summary>
    public bool Hidden { get; set; }

    /// <summary>Drawn on every zone tile while the zone is shown (cracks, beam segments, the arena edge).</summary>
    public string? HoldTiles { get; set; }

    /// <summary>Played on every zone tile at the strike (acid splashes, flames).</summary>
    public string? StrikeTiles { get; set; }

    /// <summary>Looping effect drawn on every zone tile during the strike (a beam, ink, eye lines).</summary>
    public string? TileFx { get; set; }

    /// <summary>Looping effect drawn under the boss during the hold (the pull's sand swirl, the stare's glow).</summary>
    public string? Aura { get; set; }

    /// <summary>Looping effect drawn on each zone centre during the hold (bubbles where it will surface).</summary>
    public string? ZoneFx { get; set; }

    /// <summary>The Impact is authored with its opening facing right and is turned to the zone's way (the ink ring).</summary>
    public bool ImpactTurns { get; set; }

    /// <summary>For a stare from behind: drawn faintly behind each player during the hold (the floating copy).</summary>
    public string? Ghost { get; set; }

    /// <summary>For Rays zones: drawn at the far end of each ray during the hold (the orbiting eyes).</summary>
    public string? Ray { get; set; }
}

/// <summary>A part layer (antler, nest) drawn at the body's head point, with a strip of 4 poses.</summary>
public sealed class PartArt
{
    /// <summary>The boss's part id (BossDef.Parts).</summary>
    public string Id { get; set; } = "";
    public string Strip { get; set; } = "";
    public string? Broken { get; set; }

    /// <summary>Effect when it breaks.</summary>
    public string? BreakEffect { get; set; }

    /// <summary>The pixel of the part cel that sits on the head point.</summary>
    public int RootX { get; set; }
    public int RootY { get; set; }

    /// <summary>Extra offset in art pixels, front facing and side facing.</summary>
    public int[] Offset { get; set; } = { 0, 0 };
    public int[] SideOffset { get; set; } = { 0, 0 };

    /// <summary>Drawn behind the body (antlers) or in front (nest).</summary>
    public bool Behind { get; set; }

    /// <summary>Also played when it breaks: whoever lived there leaving (Gerald flies off in a huff).</summary>
    public string? Leaving { get; set; }

    /// <summary>Attaches to this named socket of the body strip (see StripDef.Sockets) instead of the head point.</summary>
    public string? Socket { get; set; }

    /// <summary>Turned this many degrees around its root (the lower tentacles lie sideways).</summary>
    public float Rotation { get; set; }

    /// <summary>Drawn mirrored (the right-hand tentacle is the left one flipped).</summary>
    public bool Mirror { get; set; }

    /// <summary>Plays its strip over time instead of showing the socket's pose (a looking-around eye).</summary>
    public bool Animate { get; set; }

    /// <summary>Strip per socket state (open, blink, stare, heart ...). A state not listed uses Strip.</summary>
    public Dictionary<string, string> States { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Not drawn at all once broken (the sea star hops off).</summary>
    public bool BrokenHidden { get; set; }

    /// <summary>Body strip for the flinch when this part breaks (confused once the sea star is gone).</summary>
    public string? Flinch { get; set; }

    /// <summary>Strip and root to use on side body strips (files ending "-side"), when the part has its own side art.</summary>
    public string? Side { get; set; }
    public string? SideBroken { get; set; }
    public int SideRootX { get; set; }
    public int SideRootY { get; set; }

    /// <summary>A prop carried on a socket (a log), not a breakable part of the boss.</summary>
    public bool Prop { get; set; }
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

    /// <summary>Drawn this many art pixels above the ground (flying adds).</summary>
    public float Hover { get; set; }
}
