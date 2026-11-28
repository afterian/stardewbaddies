using HarmonyLib;
using StardewModdingAPI;
using StardewValley.Menus;

namespace StardewBaddies.Patches;

/// <summary>
/// The crafting page draws every recipe icon at 4x into a 64 px slot, which only fits 16 px object art. Our hats
/// (20 px) and wall trophies (32 px and up) spill over their neighbours, so this shrinks our own icons to fit the slot.
/// </summary>
internal static class CraftingPagePatches
{
    private static IMonitor monitor = null!;

    public static void Apply(Harmony harmony, IMonitor log)
    {
        monitor = log;
        var target = AccessTools.Method(typeof(CraftingPage), "layoutRecipes");
        if (target == null)
        {
            log.Log("Couldn't find CraftingPage.layoutRecipes; big reward icons may overlap on the crafting page.", LogLevel.Warn);
            return;
        }
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(CraftingPagePatches), nameof(After)));
    }

    private static void After(CraftingPage __instance)
    {
        try
        {
            foreach (var page in __instance.pagesOfCraftingRecipes)
                foreach (var (icon, recipe) in page)
                {
                    if (!recipe.name.StartsWith(Ids.Prefix + "_", StringComparison.Ordinal))
                        continue;
                    int size = Math.Max(icon.sourceRect.Width, icon.sourceRect.Height);
                    if (size <= 16)
                        continue;
                    icon.scale = icon.baseScale = 64f / size;
                }
        }
        catch (Exception ex)
        {
            monitor.Log($"Couldn't resize reward icons on the crafting page: {ex}", LogLevel.Trace);
        }
    }
}
