using StardewBaddies.Core.Rewards;
using StardewModdingAPI;

namespace StardewBaddies.Content;

/// <summary>Reward items and recipes loaded from assets/rewards/*.json.</summary>
internal sealed class RewardRegistry
{
    private readonly Dictionary<string, RewardSet> byBoss = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<RewardSet> Sets => byBoss.Values;

    public IEnumerable<RewardItem> Items => byBoss.Values.SelectMany(s => s.Items);

    public HashSet<string> Keys { get; } = new();

    public void Load(IModHelper helper, IMonitor monitor)
    {
        string dir = Path.Combine(helper.DirectoryPath, "assets", "rewards");
        if (!Directory.Exists(dir))
        {
            monitor.Log($"No reward data folder at {dir}.", LogLevel.Error);
            return;
        }
        foreach (string file in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                var set = RewardLoader.Parse(File.ReadAllText(file));
                byBoss[set.Boss] = set;
            }
            catch (Exception ex)
            {
                monitor.Log($"Could not load {Path.GetFileName(file)}: {ex.Message}", LogLevel.Error);
            }
        }
        foreach (var item in Items)
            Keys.Add(item.Key);
        foreach (var set in byBoss.Values)
            foreach (string problem in RewardLoader.Validate(set, Keys))
                monitor.Log(problem, LogLevel.Warn);
    }

    public RewardSet? ForBoss(string bossId) => byBoss.TryGetValue(bossId, out var s) ? s : null;

    public static string ItemId(RewardItem item) => Ids.Prefix + "_" + item.Key;

    public static string QualifiedId(RewardItem item) => item.Kind switch
    {
        RewardKind.Weapon => "(W)",
        RewardKind.Boots => "(B)",
        RewardKind.Hat => "(H)",
        RewardKind.Furniture => "(F)",
        _ => "(O)",
    } + ItemId(item);

    /// <summary>The recipe key in Data/CraftingRecipes and on the farmer (the unqualified item ID).</summary>
    public static string RecipeKey(RewardItem item) => ItemId(item);

    public static string MailKey(RewardSet set) => $"{Ids.Prefix}_Recipes_{set.Boss}";

    public static string KilledFlag(string bossId) => $"{Ids.Prefix}_Killed_{bossId}";
}
