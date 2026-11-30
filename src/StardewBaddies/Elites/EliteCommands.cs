using Microsoft.Xna.Framework;
using StardewBaddies.Core.Elites;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;

namespace StardewBaddies.Elites;

/// <summary>SMAPI console commands for testing elites.</summary>
internal sealed class EliteCommands
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly EliteManager manager;
    private readonly Random random = new();

    public EliteCommands(IModHelper helper, IMonitor monitor, EliteManager manager)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.manager = manager;
    }

    public void Register()
    {
        var c = helper.ConsoleCommands;
        c.Add("baddies_elite",
            "Makes the nearest normal monsters elites (or spawns a slime if there are none). Usage: baddies_elite [affix,affix... | random | 1-4] [how many]. " +
            "Affixes: volatile, bulwark, brutal, swift, molten, frost, vampiric, splitter, warded, summoner.",
            (_, args) => Elite(args));
        c.Add("baddies_elites", "Lists the elites on this floor.", (_, _) => List());
        c.Add("baddies_goto", "Warps you to a dungeon floor to look for elites. Usage: baddies_goto <mines|skull|volcano> <floor>", (_, args) => GoTo(args));
    }

    private void Elite(string[] args)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer)
        {
            monitor.Log("Load a save as the host first.", LogLevel.Warn);
            return;
        }
        var reg = manager.Registry;
        string what = args.Length > 0 ? args[0] : "random";
        int count = args.Length > 1 && int.TryParse(args[1], out int n) ? Math.Clamp(n, 1, 20) : 1;
        var location = Game1.currentLocation;
        var player = Game1.player.Position;
        var targets = location.characters.OfType<Monster>().Where(m => EliteManager.CanBeElite(m) && !EliteRegistry.IsElite(m))
            .OrderBy(m => Vector2.Distance(m.Position, player)).Take(count).ToList();
        while (targets.Count < count)
        {
            var tile = EliteManager.OpenTilesAround(location, Game1.player.TilePoint, 3, 6, 1, random).FirstOrDefault(Game1.player.TilePoint + new Point(3, 0));
            var slime = new GreenSlime(new Vector2(tile.X, tile.Y) * Game1.tileSize, location is MineShaft mine ? mine.mineLevel : 40);
            location.characters.Add(slime);
            targets.Add(slime);
        }
        foreach (var m in targets)
        {
            EliteRoll? roll;
            if (int.TryParse(what, out int affixCount))
                roll = EliteRoller.RollAffixes(reg.Spawns, reg.Affixes, Math.Clamp(affixCount, 1, 4), random);
            else if (what.Equals("random", StringComparison.OrdinalIgnoreCase))
                roll = EliteRoller.RollAffixes(reg.Spawns, reg.Affixes, EliteRoller.PickCount(new[] { 50, 30, 15, 5 }, random), random);
            else
            {
                var ids = what.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var unknown = ids.Where(id => reg.Get(id) == null).ToList();
                if (unknown.Count > 0)
                {
                    monitor.Log($"Unknown affix: {string.Join(", ", unknown)}. Known: {string.Join(", ", reg.Affixes.Select(a => a.Id))}", LogLevel.Warn);
                    return;
                }
                var defs = ids.Select(id => reg.Get(id)!).ToList();
                roll = new EliteRoll(defs.Select(d => d.Id).ToList(), defs.Count >= 3 ? EliteNames.Make(random, defs[0]) : null);
            }
            if (roll == null)
                continue;
            manager.MakeElite(m, location, roll);
            monitor.Log($"{m.Name} at {m.TilePoint} is now {Describe(roll)} ({m.MaxHealth} hp).", LogLevel.Info);
        }
    }

    private void List()
    {
        if (!Context.IsWorldReady)
            return;
        var location = Game1.currentLocation;
        var where = EliteManager.Classify(location);
        var band = where == null ? null : manager.Registry.Spawns.BandFor(where.Value.Where, where.Value.Depth);
        monitor.Log(where == null
            ? $"{location.NameOrUniqueName}: elites don't spawn here."
            : $"{location.NameOrUniqueName}: {where.Value.Where} {where.Value.Depth}, elite chance {(band == null ? 0 : band.ChanceAt(where.Value.Depth)):P1} per monster (before difficulty and EliteChance).", LogLevel.Info);
        foreach (var m in location.characters.OfType<Monster>())
            if (EliteRegistry.RollOf(m) is { } roll)
                monitor.Log($"  {m.Name} at {m.TilePoint}: {Describe(roll)}, {m.Health}/{m.MaxHealth} hp", LogLevel.Info);
    }

    private static string Describe(EliteRoll roll) => $"{roll.Tier} [{string.Join(", ", roll.Affixes)}]{(roll.Name != null ? $" \"{roll.Name}\"" : "")}";

    private void GoTo(string[] args)
    {
        if (!Context.IsWorldReady)
            return;
        if (args.Length < 2 || !int.TryParse(args[1], out int floor) || floor < 1)
        {
            monitor.Log("Usage: baddies_goto <mines|skull|volcano> <floor>. Example: baddies_goto skull 50", LogLevel.Info);
            return;
        }
        switch (args[0].ToLowerInvariant())
        {
            case "mines":
                Game1.enterMine(Math.Min(floor, MineShaft.bottomOfMineLevel));
                break;
            case "skull":
                Game1.enterMine(MineShaft.bottomOfMineLevel + floor);
                break;
            case "volcano":
                Game1.warpFarmer(VolcanoDungeon.GetLevelName(Math.Min(floor, 9)), 0, 1, 2);
                break;
            default:
                monitor.Log("Where? mines, skull or volcano.", LogLevel.Warn);
                break;
        }
    }
}
