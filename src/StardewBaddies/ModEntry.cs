using StardewBaddies.Core;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace StardewBaddies;

/// <summary>Mod entry point: loads the config and registers game events and console commands.</summary>
public sealed class ModEntry : Mod
{
    private ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.ConsoleCommands.Add("baddies", "Shows the Stardew Baddies version and status.", (_, _) => LogStatus());
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        Monitor.Log(Helper.Translation.Get("loaded", new { version = ModManifest.Version.ToString() }), LogLevel.Info);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        if (config.VerboseLogging)
            Monitor.Log("Save loaded.", LogLevel.Debug);
    }

    private void LogStatus()
    {
        Monitor.Log($"{BuildInfo.ModName} {ModManifest.Version}: {(config.Enabled ? "enabled" : "disabled")}.", LogLevel.Info);
    }
}
