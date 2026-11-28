using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Rendering;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Patches;

/// <summary>
/// Hands tagged slimes to our boss code: vanilla AI and movement are skipped, damage passes through the boss's
/// multiplier and stagger meter, and drawing goes through BossRenderer. Untagged slimes are untouched.
/// </summary>
internal static class SlimePatches
{
    private static IMonitor monitor = null!;
    private static BossManager manager = null!;
    private static BossRenderer renderer = null!;
    private static TelegraphRenderer telegraphs = null!;

    public static void Apply(Harmony harmony, IMonitor monitor, BossManager manager, BossRenderer renderer, TelegraphRenderer telegraphs)
    {
        SlimePatches.monitor = monitor;
        SlimePatches.manager = manager;
        SlimePatches.renderer = renderer;
        SlimePatches.telegraphs = telegraphs;

        Patch(harmony, AccessTools.Method(typeof(GreenSlime), nameof(GreenSlime.behaviorAtGameTick)), prefix: nameof(SkipForBoss));
        Patch(harmony, AccessTools.Method(typeof(Monster), nameof(Monster.updateMovement)), prefix: nameof(SkipForBoss));
        Patch(harmony, AccessTools.Method(typeof(Monster), nameof(Monster.MovePosition)), prefix: nameof(SkipForBoss));
        Patch(harmony, AccessTools.Method(typeof(GreenSlime), nameof(GreenSlime.takeDamage),
            new[] { typeof(int), typeof(int), typeof(int), typeof(bool), typeof(double), typeof(Farmer) }),
            prefix: nameof(TakeDamagePrefix), postfix: nameof(TakeDamagePostfix));
        Patch(harmony, AccessTools.Method(typeof(GreenSlime), nameof(GreenSlime.draw), new[] { typeof(SpriteBatch) }), prefix: nameof(DrawPrefix));
        Patch(harmony, AccessTools.Method(typeof(GameLocation), nameof(GameLocation.drawFloorDecorations)), postfix: nameof(DrawFloorPostfix));
    }

    private static void Patch(Harmony harmony, System.Reflection.MethodBase? original, string? prefix = null, string? postfix = null)
    {
        if (original == null)
        {
            monitor.Log($"Couldn't find a game method to patch ({prefix ?? postfix}). Bosses may misbehave; please report this with your game version.", LogLevel.Warn);
            return;
        }
        try
        {
            harmony.Patch(original,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(SlimePatches), prefix),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(SlimePatches), postfix));
        }
        catch (Exception ex)
        {
            monitor.Log($"Failed to patch {original.DeclaringType?.Name}.{original.Name}: {ex.Message}", LogLevel.Warn);
        }
    }

    private static bool SkipForBoss(Monster __instance) => !BossRegistry.IsBoss(__instance) && !BossRegistry.IsDecoy(__instance) && !BossRegistry.IsCarrier(__instance) && !BossRegistry.IsPartner(__instance);

    private static bool TakeDamagePrefix(GreenSlime __instance, ref int damage, ref int __result, out double __state, Farmer who)
    {
        __state = 1;
        if (BossRegistry.IsPartner(__instance))
        {
            // The partner: shielded from the front by an open umbrella, out of reach while flying.
            if (manager.ControllerForPartner(__instance) is { } owner && !owner.PartnerTakesHit(who))
            {
                __result = -1;
                return false;
            }
            return true;
        }
        if (!BossRegistry.IsBoss(__instance))
            return true;
        var c = manager.ControllerFor(__instance);
        if (c == null)
            return true; // farmhand or orphaned: vanilla handles it
        double mult = c.DamageTakenMultiplier;
        if (mult <= 0)
        {
            if (!c.Untouchable)
                __instance.currentLocation?.playSound("clank");
            if (c.Shielding)
                c.ShieldHit(who);
            __result = -1;
            return false;
        }
        __state = mult;
        damage = (int)Math.Round(damage * mult);
        return true;
    }

    private static void TakeDamagePostfix(GreenSlime __instance, int __result, double __state, Farmer who)
    {
        if (__result <= 0 || !BossRegistry.IsBoss(__instance))
            return;
        var c = manager.ControllerFor(__instance);
        if (c == null)
            return;
        c.GuardDeath();
        c.OnHit(who);
        // Spark where the hit landed: on the body, on the side facing the player. Gold when the hit got a bonus
        // (recovery or stagger), so players learn when to swing.
        c.HitSpark(who, bonus: __state > 1.01);
    }

    private static bool DrawPrefix(GreenSlime __instance, SpriteBatch b)
    {
        try
        {
            if (BossRegistry.IsBoss(__instance))
            {
                renderer.Draw(__instance, b);
                return false;
            }
            if (BossRegistry.IsDecoy(__instance))
                return !renderer.DrawDecoy(__instance, b);
            if (BossRegistry.IsPartner(__instance))
                return !renderer.DrawPartner(__instance, b);
            return !renderer.DrawAdd(__instance, b);
        }
        catch (Exception ex)
        {
            monitor.LogOnce($"Boss drawing failed, falling back to the vanilla look: {ex}", LogLevel.Error);
            return true;
        }
    }

    private static void DrawFloorPostfix(GameLocation __instance, SpriteBatch b)
    {
        if (__instance != Game1.currentLocation)
            return;
        try
        {
            renderer.DrawClues(__instance, b);
            renderer.DrawTide(__instance, b);
            telegraphs.Draw(__instance, b);
        }
        catch (Exception ex)
        {
            monitor.LogOnce($"Danger zone drawing failed: {ex}", LogLevel.Error);
        }
    }
}
