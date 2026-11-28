using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Data;
using StardewModdingAPI;
using StardewValley.Monsters;

namespace StardewBaddies.Bosses;

/// <summary>Boss definitions loaded from assets/bosses/*.json, and lookups for live boss monsters.</summary>
internal sealed class BossRegistry
{
    private readonly Dictionary<string, BossDef> bosses = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<BossDef> All => bosses.Values;

    public void Load(IModHelper helper, IMonitor monitor)
    {
        string dir = Path.Combine(helper.DirectoryPath, "assets", "bosses");
        if (!Directory.Exists(dir))
        {
            monitor.Log($"No boss data folder at {dir}.", LogLevel.Error);
            return;
        }
        foreach (string file in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                var def = BossLoader.Parse(File.ReadAllText(file));
                foreach (string problem in BossLoader.Validate(def))
                    monitor.Log($"{Path.GetFileName(file)}: {problem}", LogLevel.Warn);
                bosses[def.Id] = def;
            }
            catch (Exception ex)
            {
                monitor.Log($"Could not load {Path.GetFileName(file)}: {ex.Message}", LogLevel.Error);
            }
        }
        monitor.Log($"Loaded {bosses.Count} boss(es): {string.Join(", ", bosses.Keys)}.", LogLevel.Trace);
    }

    public BossDef? Get(string? id) => id != null && bosses.TryGetValue(id, out var def) ? def : null;

    public BossDef? ForMineLevel(int level) => bosses.Values.FirstOrDefault(b => b.MineLevel == level);

    public static bool IsBoss(Monster m) => m.modData.ContainsKey(Ids.KeyBoss);

    /// <summary>A boss's reflection: looks like the boss, does nothing, pops when hit.</summary>
    public static bool IsDecoy(Monster m) => m.modData.ContainsKey(Ids.KeyDecoyOf);

    /// <summary>A helper walking to a boss's meter (a beaver apprentice): our code moves it.</summary>
    public static bool IsCarrier(Monster m) => m.modData.ContainsKey(Ids.KeyCarrierOf);

    /// <summary>A boss's partner (Doctor Drizzle): our code moves it, the boss's art draws it.</summary>
    public static bool IsPartner(Monster m) => m.modData.ContainsKey(Ids.KeyPartnerOf);

    public BossDef? DefOf(Monster m) => m.modData.TryGetValue(Ids.KeyBoss, out string id) ? Get(id) : null;
}
