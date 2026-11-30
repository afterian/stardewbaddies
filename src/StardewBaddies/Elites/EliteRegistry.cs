using System.Runtime.CompilerServices;
using StardewBaddies.Core.Elites;
using StardewModdingAPI;
using StardewValley.Monsters;

namespace StardewBaddies.Elites;

/// <summary>Elite data from assets/elites (affixes.json, spawns.json), and lookups for elite monsters.</summary>
internal sealed class EliteRegistry
{
    private readonly Dictionary<string, AffixDef> byId = new(StringComparer.OrdinalIgnoreCase);
    private static readonly ConditionalWeakTable<Monster, Parsed> cache = new();

    private sealed class Parsed { public string Raw = ""; public EliteRoll? Roll; }

    public List<AffixDef> Affixes { get; private set; } = new();
    public EliteSpawns Spawns { get; private set; } = new();

    public void Load(IModHelper helper, IMonitor monitor)
    {
        string dir = Path.Combine(helper.DirectoryPath, "assets", "elites");
        try
        {
            Affixes = EliteLoader.ParseAffixes(File.ReadAllText(Path.Combine(dir, "affixes.json")));
            Spawns = EliteLoader.ParseSpawns(File.ReadAllText(Path.Combine(dir, "spawns.json")));
        }
        catch (Exception ex)
        {
            monitor.Log($"Could not load the elite data in {dir}: {ex.Message}. Elites are off.", LogLevel.Error);
            Affixes = new();
            Spawns = new();
        }
        foreach (string problem in EliteLoader.Validate(Spawns, Affixes))
            monitor.Log($"Elites: {problem}", LogLevel.Warn);
        byId.Clear();
        foreach (var a in Affixes)
            byId[a.Id] = a;
        monitor.Log($"Loaded {Affixes.Count} elite affixes and {Spawns.Bands.Count} spawn bands.", LogLevel.Trace);
    }

    public AffixDef? Get(string id) => byId.TryGetValue(id, out var a) ? a : null;

    public List<AffixDef> Resolve(EliteRoll roll) => roll.Affixes.Select(Get).Where(a => a != null).Select(a => a!).ToList();

    /// <summary>The monster's elite roll, or null for a normal (or not yet rolled) monster.</summary>
    public static EliteRoll? RollOf(Monster m)
    {
        if (!m.modData.TryGetValue(Ids.KeyElite, out string raw) || raw.Length == 0)
            return null;
        var p = cache.GetOrCreateValue(m);
        if (p.Raw != raw)
        {
            p.Raw = raw;
            p.Roll = EliteRoll.Parse(raw);
        }
        return p.Roll;
    }

    public static bool IsElite(Monster m) => m.modData.TryGetValue(Ids.KeyElite, out string raw) && raw.Length > 0;
}
