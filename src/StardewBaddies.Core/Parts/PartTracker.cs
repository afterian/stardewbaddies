using StardewBaddies.Core.Bosses;

namespace StardewBaddies.Core.Parts;

/// <summary>Hits left on each breakable part of one live boss.</summary>
public sealed class PartTracker
{
    private readonly List<PartDef> parts;
    private readonly Dictionary<string, int> hitsLeft = new(StringComparer.OrdinalIgnoreCase);

    public PartTracker(IEnumerable<PartDef> parts)
    {
        this.parts = parts.ToList();
        foreach (var p in this.parts)
            hitsLeft[p.Id] = Math.Max(1, p.Hits);
    }

    public IReadOnlyList<PartDef> Parts => parts;

    public bool IsBroken(string partId) => hitsLeft.TryGetValue(partId, out int left) && left <= 0;

    /// <summary>True when the group has parts and every one of them is broken.</summary>
    public bool GroupBroken(string group)
    {
        var inGroup = parts.Where(p => string.Equals(p.Group, group, StringComparison.OrdinalIgnoreCase)).ToList();
        return inGroup.Count > 0 && inGroup.All(p => IsBroken(p.Id));
    }

    /// <summary>The part a hit lands on right now: the first intact part exposed by this attack's recovery.</summary>
    public PartDef? Exposed(string? attackId, bool inRecovery)
    {
        if (attackId == null || !inRecovery)
            return null;
        return parts.FirstOrDefault(p => !IsBroken(p.Id) && p.ExposedDuring.Contains(attackId, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Applies one hit. Returns the part if this hit broke it.</summary>
    public PartDef? Hit(string? attackId, bool inRecovery)
    {
        var part = Exposed(attackId, inRecovery);
        if (part == null)
            return null;
        hitsLeft[part.Id]--;
        return hitsLeft[part.Id] <= 0 ? part : null;
    }

    /// <summary>Makes a broken part whole again (a boulder dug back up).</summary>
    public void Restore(string partId)
    {
        if (parts.FirstOrDefault(p => string.Equals(p.Id, partId, StringComparison.OrdinalIgnoreCase)) is { } p)
            hitsLeft[p.Id] = Math.Max(1, p.Hits);
    }

    /// <summary>"antler-left,nest": the broken parts, for syncing to farmhands.</summary>
    public string BrokenList => string.Join(",", parts.Where(p => IsBroken(p.Id)).Select(p => p.Id));
}
