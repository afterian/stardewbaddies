using HarmonyLib;
using StardewBaddies.Bosses;
using StardewBaddies.Content;
using StardewBaddies.Core;
using StardewBaddies.Elites;
using StardewBaddies.Patches;
using StardewBaddies.Rendering;
using StardewBaddies.UI;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies;

/// <summary>Mod entry point: loads config and boss data, applies patches, and wires up game events.</summary>
public sealed class ModEntry : Mod
{
    private ModConfig config = new();
    private BossRegistry registry = null!;
    private BossManager manager = null!;
    private BossBar bossBar = null!;
    private WorldBossManager worldBosses = null!;
    private EliteManager elites = null!;

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        if (config.Upgrade())
            helper.WriteConfig(config);

        registry = new BossRegistry();
        registry.Load(helper, Monitor);
        var arts = new ArtRegistry();
        arts.Load(helper, Monitor, registry);
        manager = new BossManager(Monitor, () => config, registry, arts);
        var renderer = new BossRenderer(registry, arts);
        var telegraphs = new TelegraphRenderer(registry, arts, () => config);
        bossBar = new BossBar(registry, arts, helper.Translation);

        var rewards = new RewardRegistry();
        rewards.Load(helper, Monitor);
        var rewardService = new RewardService(helper, Monitor, rewards);
        rewardService.Register();
        manager.Killed += c => rewardService.OnBossKilled(c.Def.Id, c.Location);

        var eliteRegistry = new EliteRegistry();
        eliteRegistry.Load(helper, Monitor);
        elites = new EliteManager(Monitor, () => config, eliteRegistry, registry);
        var eliteRenderer = new EliteRenderer(helper, Monitor, eliteRegistry, arts, telegraphs);
        eliteRenderer.Register();

        var harmony = new Harmony(ModManifest.UniqueID);
        SlimePatches.Apply(harmony, Monitor, manager, renderer, telegraphs);
        WeaponPatches.Apply(harmony, Monitor, arts, rewards, manager);
        HitBoxPatch.Apply(harmony, Monitor);
        CraftingPagePatches.Apply(harmony, Monitor);
        ElitePatches.Apply(harmony, Monitor, eliteRegistry, eliteRenderer);
        new EliteCommands(helper, Monitor, elites).Register();
        var items = new ItemInjector(helper, rewards);
        items.Register();
        helper.Events.GameLoop.SaveLoaded += (_, _) => items.CheckArt(Monitor);
        new DebugCommands(helper, Monitor, registry, manager, telegraphs, () => config).Register();

        helper.Events.GameLoop.GameLaunched += (_, _) => Monitor.Log(Helper.Translation.Get("loaded", new { version = ModManifest.Version.ToString() }), LogLevel.Info);
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.DayStarted += (_, _) => { manager.Clear(); elites.Clear(); };
        // After the clear above, so today's world boss survives it.
        worldBosses = new WorldBossManager(helper, Monitor, () => config, registry, manager);
        worldBosses.Register();
        new HuntersKit(helper, registry, manager).Register();
        PlayerEffects.Register(helper);
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => { manager.Clear(); elites.Clear(); WeaponPatches.Clear(); };
        helper.Events.GameLoop.Saving += OnSaving;
        helper.Events.Display.RenderedWorld += (_, e) =>
        {
            if (!config.Enabled)
                return;
            renderer.DrawDark(e.SpriteBatch);
            if (Game1.currentLocation is { } here)
            {
                eliteRenderer.DrawBolts(here, e.SpriteBatch);
                eliteRenderer.DrawOverlays(here, e.SpriteBatch);
            }
        };
        helper.Events.Display.RenderedHud += (_, e) => { if (config.Enabled) bossBar.Draw(e.SpriteBatch); };
        helper.ConsoleCommands.Add("baddies_world", "Brings a world boss out today and warps you near it. Usage: baddies_world [boss id] [tomorrow]", (_, args) => WorldCommand(args));
        helper.ConsoleCommands.Add("baddies_rewards", "Learns a boss's recipes and gives you all its reward items. Usage: baddies_rewards [boss id, e.g. mudmaw]", (_, args) =>
        {
            if (!Context.IsWorldReady) { Monitor.Log("Load a save first.", LogLevel.Warn); return; }
            string boss = args.Length > 0 ? args[0] : "Mudmaw";
            var set = rewards.ForBoss(boss);
            if (set == null) { Monitor.Log($"No rewards for {boss}. Known: {string.Join(", ", rewards.Sets.Select(s => s.Boss))}", LogLevel.Warn); return; }
            rewardService.Learn(set.Boss, announce: true);
            foreach (var item in set.Items)
                Game1.player.addItemByMenuIfNecessary(ItemRegistry.Create(RewardRegistry.QualifiedId(item)));
            Monitor.Log($"Gave {set.Items.Count} {set.Boss} reward items and learned its recipes.", LogLevel.Info);
        });
        helper.ConsoleCommands.Add("baddies", "Shows the Stardew Baddies version and status.", (_, _) => LogStatus());
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;
        int ms = Game1.currentGameTime?.ElapsedGameTime.Milliseconds ?? 16;
        // Bosses pause with the game (menus, events, dialogue in single player).
        if (Game1.shouldTimePass())
        {
            manager.Update(Math.Clamp(ms, 1, 100));
            elites.Update(Math.Clamp(ms, 1, 100));
            WeaponPatches.Update(Math.Clamp(ms, 1, 100));
        }
    }

    /// <summary>Bosses never go into the save file: remove any that are still around (debug spawns outside the mines).</summary>
    private void OnSaving(object? sender, SavingEventArgs e)
    {
        if (!Context.IsMainPlayer)
            return;
        int removed = 0;
        Utility.ForEachLocation(location =>
        {
            removed += location.characters.RemoveWhere(c => c is Monster m && BossRegistry.IsBoss(m));
            return true;
        });
        if (removed > 0)
            Monitor.Log($"Removed {removed} boss(es) before saving.", LogLevel.Trace);
        manager.Clear();
    }

    private void WorldCommand(string[] args)
    {
        if (!Context.IsWorldReady || !Context.IsMainPlayer) { Monitor.Log("Load a save as the host first.", LogLevel.Warn); return; }
        var def = registry.Get(args.Length > 0 ? args[0] : "Bartholomew");
        if (def?.World == null) { Monitor.Log($"Not a world boss. Known: {string.Join(", ", worldBosses.WorldBosses.Select(b => b.Id))}", LogLevel.Warn); return; }
        if (args.Length > 1 && args[1].Equals("tomorrow", StringComparison.OrdinalIgnoreCase))
        {
            worldBosses.Schedule(def, Game1.Date.TotalDays + 1);
            Monitor.Log($"{def.Name} will show up tomorrow; the letter arrives in the morning.", LogLevel.Info);
            return;
        }
        var c = worldBosses.SpawnToday(def);
        if (c == null) return;
        Point tile = c.Monster.TilePoint;
        Game1.warpFarmer(c.Location.NameOrUniqueName, tile.X, tile.Y + 12, 0);
        Monitor.Log($"{def.Name} is in {c.Location.Name} at {tile}. Warping you 12 tiles south of it.", LogLevel.Info);
    }

    private void LogStatus()
    {
        Monitor.Log($"{BuildInfo.ModName} {ModManifest.Version}: {(config.Enabled ? "enabled" : "disabled")}, difficulty {config.Difficulty}, " +
            $"mine bosses {(config.MineBosses ? "on" : "off")}, bosses loaded: {string.Join(", ", registry.All.Select(b => b.Id))}, live: {manager.Live.Count}.", LogLevel.Info);
    }
}
