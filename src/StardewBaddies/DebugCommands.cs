using Microsoft.Xna.Framework;
using StardewBaddies.Bosses;
using StardewBaddies.Rendering;
using StardewModdingAPI;
using StardewValley;

namespace StardewBaddies;

/// <summary>SMAPI console commands for testing bosses without playing to them.</summary>
internal sealed class DebugCommands
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly BossRegistry registry;
    private readonly BossManager manager;
    private readonly TelegraphRenderer telegraphs;

    public DebugCommands(IModHelper helper, IMonitor monitor, BossRegistry registry, BossManager manager, TelegraphRenderer telegraphs)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.registry = registry;
        this.manager = manager;
        this.telegraphs = telegraphs;
    }

    public void Register()
    {
        var c = helper.ConsoleCommands;
        c.Add("baddies_floor10", "Resets Mudmaw and warps you to mine floor 10.", (_, _) => Floor(10));
        c.Add("baddies_floor", "Resets a mine boss and warps you to its floor. Usage: baddies_floor <10, 20 ... 120>", (_, args) =>
        {
            if (args.Length > 0 && int.TryParse(args[0], out int level))
                Floor(level);
            else
                monitor.Log($"Usage: baddies_floor <floor>. Boss floors: {string.Join(", ", registry.All.Where(b => b.MineLevel > 0).OrderBy(b => b.MineLevel).Select(b => $"{b.MineLevel} ({b.Id})"))}", LogLevel.Info);
        });
        c.Add("baddies_spawn", "Spawns a boss next to you. Usage: baddies_spawn <boss id, e.g. mudmaw>", (_, args) => Spawn(args));
        c.Add("baddies_boss", "Changes the nearest live boss. Usage: baddies_boss hp <n> | attack <attack id> | freeze | calm | reset [boss id]", (_, args) => Boss(args));
        c.Add("baddies_zones", "Toggles labels on danger zones (attack, beat, time).", (_, _) =>
        {
            telegraphs.Debug = !telegraphs.Debug;
            monitor.Log($"Zone labels {(telegraphs.Debug ? "on" : "off")}.", LogLevel.Info);
        });
    }

    private bool Ready()
    {
        if (!Context.IsWorldReady) { monitor.Log("Load a save first.", LogLevel.Warn); return false; }
        if (!Context.IsMainPlayer) { monitor.Log("Only the host can run boss commands.", LogLevel.Warn); return false; }
        return true;
    }

    private void Floor(int level)
    {
        if (!Ready()) return;
        var def = registry.ForMineLevel(level);
        if (def == null) { monitor.Log($"No boss on floor {level}.", LogLevel.Warn); return; }
        manager.ResetKill(def.Id);
        Game1.player.chestConsumedMineLevels.Remove(level);
        Game1.enterMine(level);
        monitor.Log($"Warping to floor {level} with {def.Id} reset (the floor chest is also restocked).", LogLevel.Info);
    }

    private void Spawn(string[] args)
    {
        if (!Ready()) return;
        var def = registry.Get(args.Length > 0 ? args[0] : "Mudmaw");
        if (def == null) { monitor.Log($"Unknown boss. Known: {string.Join(", ", registry.All.Select(b => b.Id))}", LogLevel.Warn); return; }
        Vector2 tile = Game1.player.Tile + Utility.DirectionsTileVectors[Game1.player.FacingDirection] * 4;
        var c = manager.Spawn(def, Game1.currentLocation, tile);
        c.Died += b => b.DropLoot();
        monitor.Log($"Spawned {def.Name} at {tile}. It wakes when you get within {def.WakeRangeTiles} tiles.", LogLevel.Info);
    }

    private void Boss(string[] args)
    {
        if (!Ready()) return;
        if (args.Length >= 1 && args[0] == "reset")
        {
            string id = args.Length >= 2 ? args[1] : "Mudmaw";
            manager.ResetKill(id);
            monitor.Log($"{id} kill record cleared; it will be back next time you enter its floor.", LogLevel.Info);
            return;
        }
        var live = manager.Live.Where(b => b.Location == Game1.currentLocation)
            .OrderBy(b => Vector2.Distance(b.Monster.Position, Game1.player.Position)).FirstOrDefault();
        if (live == null) { monitor.Log("No live boss here.", LogLevel.Warn); return; }
        if (args.Length >= 2 && args[0] == "attack")
        {
            bool ok = live.Brain.ForceNext(args[1]);
            monitor.Log(ok ? $"{live.Def.Name} uses {args[1]} next." : $"{live.Def.Name} has no attack '{args[1]}'. Its attacks: {string.Join(", ", live.Def.Attacks.Select(a => a.Id))}", ok ? LogLevel.Info : LogLevel.Warn);
            return;
        }
        if (args.Length >= 1 && args[0] == "freeze")
        {
            live.Frozen = !live.Frozen;
            monitor.Log($"{live.Def.Name} {(live.Frozen ? "frozen" : "moving again")}.", LogLevel.Info);
            return;
        }
        if (args.Length >= 1 && args[0] == "calm")
        {
            live.Brain.Calm = !live.Brain.Calm;
            monitor.Log($"{live.Def.Name} {(live.Brain.Calm ? "won't attack" : "attacks again")}.", LogLevel.Info);
            return;
        }
        if (args.Length >= 2 && args[0] == "hp" && int.TryParse(args[1], out int hp))
        {
            live.Monster.Health = Math.Clamp(hp, 1, live.Monster.MaxHealth);
            monitor.Log($"{live.Def.Name} health set to {live.Monster.Health}/{live.Monster.MaxHealth}.", LogLevel.Info);
            return;
        }
        monitor.Log($"{live.Def.Name}: {live.Brain.State}, {live.Monster.Health}/{live.Monster.MaxHealth} health, phase {live.Brain.Phase}, attack {live.Brain.Current?.Id ?? "-"}.", LogLevel.Info);
    }
}
