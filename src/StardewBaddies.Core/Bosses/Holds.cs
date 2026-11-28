namespace StardewBaddies.Core.Bosses;

/// <summary>The kinds of hold (BossBrain.Hold). Parts can be exposed during one, like during an attack.</summary>
public static class Holds
{
    /// <summary>Charged into a tree: antlers jammed, the big opening.</summary>
    public const string StuckTree = "stuck-tree";

    /// <summary>A tired phase's sit-down.</summary>
    public const string Rest = "rest";

    /// <summary>Caught in a player's Snare.</summary>
    public const string Snare = "snare";

    /// <summary>Lured: smelling it, walking over, eating it.</summary>
    public const string Sniff = "sniff";
    public const string LureWalk = "lure-walk";
    public const string Eat = "eat";

    /// <summary>Washed up on the sand at low tide.</summary>
    public const string Stranded = "stranded";

    /// <summary>Spun round dizzy after a dash.</summary>
    public const string Dizzy = "dizzy";

    /// <summary>Sulking after his own tree smashed his dam.</summary>
    public const string Sulk = "sulk";

    /// <summary>Hiding in a bush (not drawn), flushed out of it (tumbling, open), digging up a new boulder.</summary>
    public const string Hiding = "hiding";
    public const string Flushed = "flushed";
    public const string Dig = "dig";

    /// <summary>An identity crisis on the fountain edge, tripping on the cape, posing for a photo.</summary>
    public const string Crisis = "crisis";
    public const string Trip = "trip";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { StuckTree, Rest, Snare, Sniff, LureWalk, Eat, Stranded, Dizzy, Sulk, Hiding, Flushed, Dig, Crisis, Trip };
}
