namespace StardewBaddies.Core.Loot;

/// <summary>One possible drop: an item ID (qualified, like "(O)382"), a count range and a chance.</summary>
public sealed class DropEntry
{
    public string ItemId { get; set; } = "";
    public int Min { get; set; } = 1;
    public int Max { get; set; } = 1;
    public double Chance { get; set; } = 1;
}

public static class LootRoller
{
    public static List<(string ItemId, int Count)> Roll(IEnumerable<DropEntry> entries, Random random)
    {
        var result = new List<(string, int)>();
        foreach (var e in entries)
        {
            if (random.NextDouble() >= e.Chance)
                continue;
            int count = random.Next(Math.Min(e.Min, e.Max), Math.Max(e.Min, e.Max) + 1);
            if (count > 0)
                result.Add((e.ItemId, count));
        }
        return result;
    }
}
