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

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { StuckTree, Rest, Snare, Sniff, LureWalk, Eat };
}
