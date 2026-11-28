using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewBaddies.Bosses;
using StardewBaddies.Content;
using StardewBaddies.Rendering;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Tools;

namespace StardewBaddies.Patches;

/// <summary>
/// Unique weapon effects. Bogslosh Mace ("mud-puddle") and Abyssal Trident ("ink-ring"): a monster it hurts gets a
/// splat and moves at half speed for a few seconds. Bosses ignore the slow (their movement is our own code).
/// Oculus Blade ("mark"): every 5th hit on a monster opens an eye on it, and it takes 25% more damage for 10 s.
/// </summary>
internal static class WeaponPatches
{
    private const int SlowMs = 2500;

    private static IMonitor monitor = null!;
    private static ArtRegistry arts = null!;
    private const int MarkEvery = 5, MarkMs = 10000;
    private const double MarkBonus = 0.25;

    private static Dictionary<string, string> effects = new();
    private static readonly Dictionary<Monster, int> hitCounts = new();
    private static readonly Dictionary<Monster, int> marked = new();
    private static readonly Dictionary<Monster, (int UntilMs, float Restore)> slowed = new();
    private static int clockMs;

    public static void Apply(Harmony harmony, IMonitor monitor, ArtRegistry arts, RewardRegistry rewards)
    {
        WeaponPatches.monitor = monitor;
        WeaponPatches.arts = arts;
        effects = rewards.Items.Where(i => !string.IsNullOrEmpty(i.Effect)).ToDictionary(RewardRegistry.QualifiedId, i => i.Effect);

        var original = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.damageMonster), new[]
        {
            typeof(Rectangle), typeof(int), typeof(int), typeof(bool), typeof(float), typeof(int), typeof(float), typeof(float),
            typeof(bool), typeof(Farmer), typeof(bool),
        });
        if (original == null)
        {
            monitor.Log("Couldn't find GameLocation.damageMonster; the Bogslosh Mace's mud won't slow monsters.", LogLevel.Warn);
            return;
        }
        harmony.Patch(original,
            prefix: new HarmonyMethod(typeof(WeaponPatches), nameof(Before)),
            postfix: new HarmonyMethod(typeof(WeaponPatches), nameof(After)));
    }

    /// <summary>Call every tick: lifts expired slows.</summary>
    public static void Update(int elapsedMs)
    {
        clockMs += elapsedMs;
        if (marked.Count > 0)
            foreach (var (m, until) in marked.ToList())
                if (clockMs >= until || m.Health <= 0)
                    marked.Remove(m);
        if (hitCounts.Count > 50)
            foreach (var m in hitCounts.Keys.Where(m => m.Health <= 0).ToList())
                hitCounts.Remove(m);
        if (slowed.Count == 0)
            return;
        foreach (var (m, (until, restore)) in slowed.ToList())
            if (clockMs >= until || m.Health <= 0)
            {
                m.addedSpeed = restore;
                slowed.Remove(m);
            }
    }

    public static void Clear()
    {
        slowed.Clear();
        hitCounts.Clear();
        marked.Clear();
    }

    private static string effect = "";

    private static void Before(GameLocation __instance, Rectangle areaOfEffect, Farmer who, out List<(Monster, int)>? __state)
    {
        __state = null;
        if (who?.CurrentTool is not MeleeWeapon w || !effects.TryGetValue(w.QualifiedItemId, out string? e))
            return;
        effect = e;
        __state = new();
        foreach (var c in __instance.characters)
            if (c is Monster m && m.GetBoundingBox().Intersects(areaOfEffect))
                __state.Add((m, m.Health));
    }

    private static void After(GameLocation __instance, List<(Monster, int)>? __state)
    {
        if (__state == null)
            return;
        try
        {
            foreach (var (m, before) in __state)
            {
                if (m.Health >= before)
                    continue;
                if (effect == "mark")
                {
                    Mark(__instance, m, before - m.Health);
                    continue;
                }
                Splat(__instance, m);
                if (m.Health > 0 && !BossRegistry.IsBoss(m))
                {
                    float restore = slowed.TryGetValue(m, out var old) ? old.Restore : m.addedSpeed;
                    m.addedSpeed = restore - Math.Max(1f, (m.speed + restore) / 2f);
                    slowed[m] = (clockMs + SlowMs, restore);
                }
            }
        }
        catch (Exception ex)
        {
            monitor.LogOnce($"Bogslosh Mace effect failed: {ex.Message}", LogLevel.Warn);
        }
    }

    /// <summary>The Oculus Blade: marked monsters take a quarter more; every 5th hit marks (or re-marks) the target.</summary>
    private static void Mark(GameLocation location, Monster m, int dealt)
    {
        if (marked.ContainsKey(m) && m.Health > 0)
            m.Health = Math.Max(1, m.Health - (int)Math.Round(dealt * MarkBonus));
        int hits = hitCounts.GetValueOrDefault(m) + 1;
        if (hits < MarkEvery)
        {
            hitCounts[m] = hits;
            return;
        }
        hitCounts.Remove(m);
        marked[m] = clockMs + MarkMs;
        location.playSound("crystal");
        if (arts.For("Guest") is { } art && art.Strips.ContainsKey("sand-eye"))
            arts.Broadcast(location, art, "sand-eye", m.getStandingPosition() + new Vector2(0, -48));
    }

    private static void Splat(GameLocation location, Monster m)
    {
        Vector2 feet = m.getStandingPosition() + new Vector2(0, 8);
        if (effect == "ink-ring" && arts.For("Tidebeast") is { } ink && ink.Strips.ContainsKey("ink-ring"))
            arts.Broadcast(location, ink, "ink-ring", feet, scale: 0.2f);
        else if (arts.For("Mudmaw") is { } art && art.Strips.ContainsKey("mud-splat"))
            arts.Broadcast(location, art, "mud-splat", feet);
        else
            Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(44, feet - new Vector2(32, 48), Color.SaddleBrown, 8) { interval = 60f });
    }
}
