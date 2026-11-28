using System.Runtime.CompilerServices;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewBaddies.Core.Bosses;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Patches;

/// <summary>
/// Big bosses get a big hit box, so a swing at the moose's belly lands. The box keeps the vanilla centre (the boss's
/// standing point); its bottom edge is where the art's feet go.
/// </summary>
internal static class HitBoxPatch
{
    private sealed class Size { public int W, H; }

    private static readonly ConditionalWeakTable<Monster, Size> sizes = new();

    public static void Apply(Harmony harmony, IMonitor monitor)
    {
        var original = AccessTools.Method(typeof(Character), nameof(Character.GetBoundingBox));
        if (original == null)
        {
            monitor.Log("Couldn't find Character.GetBoundingBox; big bosses will have a small hit box.", LogLevel.Warn);
            return;
        }
        harmony.Patch(original, postfix: new HarmonyMethod(typeof(HitBoxPatch), nameof(Postfix)));
    }

    /// <summary>Gives a boss its hit box (host at spawn, farmhands on first draw).</summary>
    public static void Ensure(Monster m, BossDef def)
    {
        if (def.HitWidth <= 0 || def.HitHeight <= 0 || sizes.TryGetValue(m, out _))
            return;
        sizes.Add(m, new Size { W = (int)(def.HitWidth * Game1.tileSize), H = (int)(def.HitHeight * Game1.tileSize) });
    }

    /// <summary>Gives a smaller body (a boss's partner) its own hit box.</summary>
    public static void Ensure(Monster m, double widthTiles, double heightTiles)
    {
        if (widthTiles <= 0 || heightTiles <= 0 || sizes.TryGetValue(m, out _))
            return;
        sizes.Add(m, new Size { W = (int)(widthTiles * Game1.tileSize), H = (int)(heightTiles * Game1.tileSize) });
    }

    private static void Postfix(Character __instance, ref Rectangle __result)
    {
        if (__instance is not GreenSlime slime || !sizes.TryGetValue(slime, out var size))
            return;
        Vector2 p = slime.Position;
        __result = new Rectangle((int)p.X + 32 - size.W / 2, (int)p.Y + 32 - size.H / 2, size.W, size.H);
    }
}
