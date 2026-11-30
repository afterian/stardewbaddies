using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Elites;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Patches;

/// <summary>
/// Elite rules inside vanilla code: touching an elite never hurts (its marked attacks do), a ward bubble eats one hit,
/// a Bulwark isn't pushed back, and the marked hazards draw on the floor.
/// </summary>
internal static class ElitePatches
{
    private static IMonitor monitor = null!;
    private static EliteRegistry registry = null!;
    private static EliteRenderer renderer = null!;

    public static void Apply(Harmony harmony, IMonitor monitor, EliteRegistry registry, EliteRenderer renderer)
    {
        ElitePatches.monitor = monitor;
        ElitePatches.registry = registry;
        ElitePatches.renderer = renderer;

        var types = typeof(Monster).Assembly.GetTypes().Where(t => typeof(Monster).IsAssignableFrom(t)).ToList();
        var takeArgs = new[] { typeof(int), typeof(int), typeof(int), typeof(bool), typeof(double), typeof(Farmer) };
        int patched = 0;
        foreach (var t in types)
        {
            var overlap = t.GetMethod(nameof(Monster.OverlapsFarmerForDamage), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly, null, new[] { typeof(Farmer) }, null);
            if (overlap != null)
                patched += Patch(harmony, overlap, nameof(NoTouchDamage));
            var take = t.GetMethod(nameof(Monster.takeDamage), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly, null, takeArgs, null);
            if (take != null)
                patched += Patch(harmony, take, nameof(TakeDamagePrefix));
        }
        monitor.Log($"Elite patches: {patched} methods.", LogLevel.Trace);

        var floor = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.drawFloorDecorations));
        if (floor != null)
            harmony.Patch(floor, postfix: new HarmonyMethod(typeof(ElitePatches), nameof(DrawFloorPostfix)));
    }

    private static int Patch(Harmony harmony, System.Reflection.MethodInfo method, string prefix)
    {
        try
        {
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(ElitePatches), prefix));
            return 1;
        }
        catch (Exception ex)
        {
            monitor.Log($"Couldn't patch {method.DeclaringType?.Name}.{method.Name} for elites: {ex.Message}", LogLevel.Warn);
            return 0;
        }
    }

    /// <summary>Touching an elite never hurts; every hit it lands is marked on the ground first.</summary>
    private static bool NoTouchDamage(Monster __instance, ref bool __result)
    {
        if (!EliteRegistry.IsElite(__instance))
            return true;
        __result = false;
        return false;
    }

    private static bool TakeDamagePrefix(Monster __instance, ref int xTrajectory, ref int yTrajectory, ref int __result)
    {
        var roll = EliteRegistry.RollOf(__instance);
        if (roll == null)
            return true;
        try
        {
            // Warded: the bubble eats this hit.
            if (__instance.modData.TryGetValue(Ids.KeyEliteWard, out string ward) && ward == "1")
            {
                __instance.modData[Ids.KeyEliteWard] = "0";
                __instance.currentLocation?.playSound("crystal");
                __instance.currentLocation?.temporarySprites.Add(new TemporaryAnimatedSprite(10, __instance.Position, new Color(190, 150, 255)) { interval = 50f });
                __result = -1;
                return false;
            }
            if (roll.Affixes.Any(id => registry.Get(id)?.NoKnockback == true))
            {
                xTrajectory = 0;
                yTrajectory = 0;
            }
        }
        catch (Exception ex)
        {
            monitor.LogOnce($"Elite hit handling failed: {ex}", LogLevel.Error);
        }
        return true;
    }

    private static void DrawFloorPostfix(GameLocation __instance, SpriteBatch b)
    {
        if (__instance != Game1.currentLocation)
            return;
        try
        {
            renderer.DrawFloor(__instance, b);
        }
        catch (Exception ex)
        {
            monitor.LogOnce($"Elite hazard drawing failed: {ex}", LogLevel.Error);
        }
    }
}
