using HarmonyLib;
using StardewBaddies.Bosses;
using StardewBaddies.Content;
using StardewBaddies.Core;
using StardewBaddies.Patches;
using StardewBaddies.Rendering;
using StardewBaddies.UI;
using StardewModdingAPI;
using StardewModdingAPI.Events;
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

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();

        registry = new BossRegistry();
        registry.Load(helper, Monitor);
        var arts = new ArtRegistry();
        arts.Load(helper, Monitor, registry);
        manager = new BossManager(Monitor, () => config, registry, arts);
        var renderer = new BossRenderer(registry, arts);
        var telegraphs = new TelegraphRenderer(registry, arts, () => config);
        bossBar = new BossBar(registry, arts, helper.Translation);

        SlimePatches.Apply(new Harmony(ModManifest.UniqueID), Monitor, manager, renderer, telegraphs);
        new ItemInjector(helper).Register();
        new DebugCommands(helper, Monitor, registry, manager, telegraphs).Register();

        helper.Events.GameLoop.GameLaunched += (_, _) => Monitor.Log(Helper.Translation.Get("loaded", new { version = ModManifest.Version.ToString() }), LogLevel.Info);
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.DayStarted += (_, _) => manager.Clear();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => manager.Clear();
        helper.Events.GameLoop.Saving += OnSaving;
        helper.Events.Display.RenderedHud += (_, e) => { if (config.Enabled) bossBar.Draw(e.SpriteBatch); };
        helper.ConsoleCommands.Add("baddies", "Shows the Stardew Baddies version and status.", (_, _) => LogStatus());
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;
        int ms = Game1.currentGameTime?.ElapsedGameTime.Milliseconds ?? 16;
        // Bosses pause with the game (menus, events, dialogue in single player).
        if (Game1.shouldTimePass())
            manager.Update(Math.Clamp(ms, 1, 100));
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

    private void LogStatus()
    {
        Monitor.Log($"{BuildInfo.ModName} {ModManifest.Version}: {(config.Enabled ? "enabled" : "disabled")}, difficulty {config.Difficulty}, " +
            $"mine bosses {(config.MineBosses ? "on" : "off")}, bosses loaded: {string.Join(", ", registry.All.Select(b => b.Id))}, live: {manager.Live.Count}.", LogLevel.Info);
    }
}
