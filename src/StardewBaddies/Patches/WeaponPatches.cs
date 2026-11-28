using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewBaddies.Bosses;
using StardewBaddies.Content;
using StardewBaddies.Rendering;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Projectiles;
using StardewValley.Tools;

namespace StardewBaddies.Patches;

/// <summary>
/// Unique weapon effects, keyed by the reward item's Effect. Bosses take the damage bonuses and bursts but ignore
/// slows, stuns and pushes (their movement is our own code).
/// <list type="bullet">
/// <item>mud-puddle (Bogslosh Mace) and ink-ring (Abyssal Trident): a splat; the monster moves at half speed for a few seconds.</item>
/// <item>mark (Oculus Blade): every fifth hit on a monster opens an eye on it; it takes 25% more damage for 10 s.</item>
/// <item>root-snare (Rootsnare Whip-Sword): 20% chance to root the monster in place for 1 s.</item>
/// <item>third-hit (Oathkeeper Blade): every third hit in a row does double damage.</item>
/// <item>fifth-freeze (Rimefang Dagger): every fifth hit freezes the monster for 1 s.</item>
/// <item>crit-frost (Frostwing Rapier): critical hits throw a small frost cone that hurts and slows.</item>
/// <item>sound-ring (Hymnal Halberd): every fourth hit pushes nearby monsters back.</item>
/// <item>stagger-crush (Millstone Maul): +50% damage on a stunned monster or a staggered boss.</item>
/// <item>block-reflect (Cinderguard Sword): blocking with the special move sends monster shots back.</item>
/// <item>twin-burst (Twinflame Daggers): every second hit adds a little burst of flame around the target.</item>
/// <item>special-breath (Wyrmfang Glaive): the special move breathes a short cone of fire.</item>
/// <item>violet-mark (Obsidian Watchblade): hits mark the monster; marked monsters take +20% damage for 3 s.</item>
/// <item>phantom-tree (Dambreaker Axe): every eighth hit fells a phantom tree on the line ahead, hitting everything on it.</item>
/// <item>special-pound (Bigfoot Club): the special move ends in a ground pound ring that hurts and pushes back monsters round you.</item>
/// <item>heart-echo (Heartroot Blade): each hit borrows one of the tricks above at random.</item>
/// </list>
/// </summary>
internal static class WeaponPatches
{
    private const int SlowMs = 2500;
    private const int MarkMs = 3000;
    private const int StreakMs = 2500;

    private static IMonitor monitor = null!;
    private static ArtRegistry arts = null!;
    private static BossManager? bosses;
    private static Dictionary<string, string> effects = new();
    private static readonly Dictionary<Monster, (int UntilMs, float Restore)> slowed = new();
    private static readonly Dictionary<Monster, int> marked = new();
    private const int EyeEvery = 5, EyeMs = 10000;
    private static readonly Dictionary<Monster, int> eyes = new();
    private static readonly Dictionary<Monster, int> eyeHits = new();
    private static readonly Dictionary<long, (int Count, int LastMs)> streaks = new();
    private static int clockMs;
    private static bool inner;
    private static bool wasOnSpecial;

    private static readonly string[] EchoPicks = { "mud-puddle", "root-snare", "fifth-freeze-now", "crit-frost-now", "sound-ring-now", "twin-burst-now", "violet-mark" };

    private sealed class HitState
    {
        public string Effect = "";
        public MeleeWeapon? Weapon;
        public readonly List<(Monster M, int Before)> Targets = new();
        public int MaxDamage;
    }

    public static void Apply(Harmony harmony, IMonitor monitor, ArtRegistry arts, RewardRegistry rewards, BossManager? manager = null)
    {
        WeaponPatches.monitor = monitor;
        WeaponPatches.arts = arts;
        bosses = manager;
        effects = rewards.Items.Where(i => !string.IsNullOrWhiteSpace(i.Effect)).ToDictionary(RewardRegistry.QualifiedId, i => i.Effect);

        var original = AccessTools.Method(typeof(GameLocation), nameof(GameLocation.damageMonster), new[]
        {
            typeof(Rectangle), typeof(int), typeof(int), typeof(bool), typeof(float), typeof(int), typeof(float), typeof(float),
            typeof(bool), typeof(Farmer), typeof(bool),
        });
        if (original == null)
        {
            monitor.Log("Couldn't find GameLocation.damageMonster; boss weapon effects are off.", LogLevel.Warn);
            return;
        }
        harmony.Patch(original,
            prefix: new HarmonyMethod(typeof(WeaponPatches), nameof(Before)),
            postfix: new HarmonyMethod(typeof(WeaponPatches), nameof(After)));
    }

    /// <summary>Call every tick: lifts expired slows and marks, and runs the effects of special moves.</summary>
    public static void Update(int elapsedMs)
    {
        clockMs += elapsedMs;
        foreach (var (m, (until, restore)) in slowed.ToList())
            if (clockMs >= until || m.Health <= 0)
            {
                m.addedSpeed = restore;
                slowed.Remove(m);
            }
        foreach (var (m, until) in marked.ToList())
            if (clockMs >= until || m.Health <= 0)
                marked.Remove(m);
        foreach (var (m, until) in eyes.ToList())
            if (clockMs >= until || m.Health <= 0)
                eyes.Remove(m);
        if (eyeHits.Count > 50)
            foreach (var m in eyeHits.Keys.Where(m => m.Health <= 0).ToList())
                eyeHits.Remove(m);

        try
        {
            UpdateSpecials();
        }
        catch (Exception ex)
        {
            monitor.LogOnce($"Weapon special effect failed: {ex.Message}", LogLevel.Warn);
        }
    }

    public static void Clear()
    {
        slowed.Clear();
        marked.Clear();
        streaks.Clear();
        eyes.Clear();
        eyeHits.Clear();
    }

    private static string? EffectOf(Farmer? who)
        => who?.CurrentTool is MeleeWeapon w && effects.TryGetValue(w.QualifiedItemId, out string? e) ? e : null;

    private static void Before(GameLocation __instance, Rectangle areaOfEffect, ref int minDamage, ref int maxDamage, bool isBomb, Farmer who, out HitState? __state)
    {
        __state = null;
        if (inner || isBomb || who == null)
            return;
        string? effect = EffectOf(who);
        if (effect == null && marked.Count == 0 && eyes.Count == 0)
            return;
        var state = new HitState { Effect = effect ?? "", Weapon = who.CurrentTool as MeleeWeapon, MaxDamage = maxDamage };
        foreach (var c in __instance.characters)
            if (c is Monster { Health: > 0 } m && m.GetBoundingBox().Intersects(areaOfEffect))
                state.Targets.Add((m, m.Health));
        if (state.Targets.Count == 0)
            return;
        __state = state;

        // Damage bonuses go into this hit, so vanilla handles kills and numbers.
        double mult = 1;
        if (effect == "third-hit" && (Streak(who, peek: true) + 1) % 3 == 0)
            mult *= 2;
        if (effect == "stagger-crush" && state.Targets.Any(t => IsStunned(t.M)))
            mult *= 1.5;
        if (state.Targets.Any(t => marked.ContainsKey(t.M)))
            mult *= 1.2;
        if (state.Targets.Any(t => eyes.ContainsKey(t.M)))
            mult *= 1.25;
        if (mult > 1 && maxDamage >= 0)
        {
            minDamage = (int)Math.Round(minDamage * mult);
            maxDamage = (int)Math.Round(maxDamage * mult);
        }
    }

    private static void After(GameLocation __instance, Farmer who, HitState? __state)
    {
        if (__state == null || __state.Effect == "")
            return;
        try
        {
            var hurt = __state.Targets.Where(t => t.M.Health < t.Before).ToList();
            if (hurt.Count == 0)
                return;
            int count = Streak(who, peek: false);
            foreach (var (m, before) in hurt)
            {
                int dealt = before - Math.Max(0, m.Health);
                string effect = __state.Effect;
                if (effect == "heart-echo")
                {
                    effect = EchoPicks[Game1.random.Next(EchoPicks.Length)];
                    Glow(__instance, m, EchoColor(effect));
                }
                OnHit(__instance, who, m, dealt, effect, count, __state);
            }
        }
        catch (Exception ex)
        {
            monitor.LogOnce($"Weapon effect failed: {ex.Message}", LogLevel.Warn);
        }
    }

    private static void OnHit(GameLocation location, Farmer who, Monster m, int dealt, string effect, int count, HitState state)
    {
        bool alive = m.Health > 0;
        bool boss = BossRegistry.IsBoss(m);
        switch (effect)
        {
            case "mud-puddle":
            case "ink-ring":
                Splat(location, m, effect);
                if (alive && !boss)
                    Slow(m, SlowMs);
                break;

            case "root-snare":
                if (alive && !boss && (Game1.random.NextDouble() < 0.2 || state.Effect == "heart-echo"))
                {
                    Stun(m, 1000);
                    location.playSound("leafrustle");
                    Effect(location, "Rootmother", "erupt-dirt", m, Color.White);
                }
                break;

            case "fifth-freeze":
            case "fifth-freeze-now":
                if (effect == "fifth-freeze-now" || count % 5 == 0)
                {
                    location.playSound("crit");
                    Effect(location, "Rimeback", "ice-shard-shatter", m, Color.White);
                    if (alive && !boss)
                    {
                        Stun(m, 1000);
                        Glow(location, m, Color.LightBlue);
                    }
                }
                break;

            case "crit-frost":
            case "crit-frost-now":
                // Crits are at least three times a normal hit: anything well over the weapon's top damage was one.
                int top = (int)Math.Ceiling((state.MaxDamage + who.Attack * 3) * 1.3);
                if (effect == "crit-frost-now" || dealt > top)
                    FrostCone(location, who, m, Math.Max(1, dealt / 2));
                break;

            case "sound-ring":
            case "sound-ring-now":
                if (effect == "sound-ring-now" || count % 4 == 0)
                    SoundRing(location, who);
                break;

            case "twin-burst":
            case "twin-burst-now":
                if (effect == "twin-burst-now" || count % 2 == 0)
                    Burst(location, who, m, Math.Max(1, dealt * 3 / 10));
                break;

            case "mark":
                if (!alive)
                    break;
                int hits = eyeHits.GetValueOrDefault(m) + 1;
                if (hits < EyeEvery)
                {
                    eyeHits[m] = hits;
                    break;
                }
                eyeHits.Remove(m);
                eyes[m] = clockMs + EyeMs;
                location.playSound("crystal");
                if (arts.For("Guest") is { } guest && guest.Strips.ContainsKey("sand-eye"))
                    arts.Broadcast(location, guest, "sand-eye", m.getStandingPosition() + new Vector2(0, -48));
                break;

            case "storm-bolt":
            case "storm-bolt-now":
                if (effect == "storm-bolt-now" || count % 4 == 0)
                    Bolt(location, who, m, Math.Max(1, dealt / 2));
                break;

            case "phantom-tree":
            case "phantom-tree-now":
                if (effect == "phantom-tree-now" || count % 8 == 0)
                    TreeFall(location, who, Math.Max(1, dealt));
                break;

            case "violet-mark":
                if (alive)
                {
                    marked[m] = clockMs + MarkMs;
                    location.playSound("wand");
                    Glow(location, m, Color.Violet);
                }
                break;
        }
    }

    // --- Effects ------------------------------------------------------------------------------------------------

    private static void Slow(Monster m, int ms)
    {
        float restore = slowed.TryGetValue(m, out var old) ? old.Restore : m.addedSpeed;
        m.addedSpeed = restore - Math.Max(1f, (m.speed + restore) / 2f);
        slowed[m] = (clockMs + ms, restore);
    }

    private static void Stun(Monster m, int ms)
    {
        if (m.stunTime.Value < ms)
            m.stunTime.Value = ms;
    }

    private static bool IsStunned(Monster m)
        => m.stunTime.Value > 0 || (BossRegistry.IsBoss(m) && bosses?.ControllerFor(m) is { } c && c.Brain.State == Core.Bosses.BossState.Staggered);

    /// <summary>Hits in a row by one player; a pause longer than StreakMs starts again. Peek doesn't count this hit.</summary>
    private static int Streak(Farmer who, bool peek)
    {
        long id = who.UniqueMultiplayerID;
        var (count, last) = streaks.TryGetValue(id, out var s) ? s : (0, -StreakMs);
        if (clockMs - last > StreakMs)
            count = 0;
        if (peek)
            return count;
        streaks[id] = (count + 1, clockMs);
        return count + 1;
    }

    /// <summary>Extra damage to monsters in a box, without re-running these effects. The monster just hit is still
    /// invincible for a moment, so the burst only reaches its neighbours.</summary>
    private static void Hurt(GameLocation location, Rectangle area, int damage, Farmer who)
    {
        inner = true;
        try
        {
            location.damageMonster(area, damage, damage, false, 0.5f, 0, 0, 1, false, who);
        }
        finally
        {
            inner = false;
        }
    }

    /// <summary>The Dambreaker Axe: a phantom tree falls on a line ahead of the player and hits everything on it.</summary>
    private static void TreeFall(GameLocation location, Farmer who, int damage)
    {
        Vector2 at = who.getStandingPosition();
        var (dx, dy) = who.FacingDirection switch { 0 => (0, -1), 1 => (1, 0), 3 => (-1, 0), _ => (0, 1) };
        const int length = 5 * Game1.tileSize;
        var area = dx != 0
            ? new Rectangle(dx > 0 ? (int)at.X : (int)at.X - length, (int)at.Y - 32, length, 64)
            : new Rectangle((int)at.X - 32, dy > 0 ? (int)at.Y : (int)at.Y - length, 64, length);
        location.playSound("treethud");
        if (arts.For("Foreman") is { } art)
        {
            if (art.Strips.ContainsKey("phantom-tree"))
                arts.Broadcast(location, art, "phantom-tree", at + new Vector2(dx, dy) * Game1.tileSize, flip: dx < 0);
            if (art.Strips.ContainsKey("wood-chips"))
                for (int i = 1; i <= 5; i++)
                    arts.Broadcast(location, art, "wood-chips", at + new Vector2(dx, dy) * i * Game1.tileSize);
        }
        Hurt(location, area, damage, who);
    }

    private static void FrostCone(GameLocation location, Farmer who, Monster target, int damage)
    {
        Vector2 at = target.getStandingPosition();
        var area = new Rectangle((int)at.X - 96, (int)at.Y - 96, 192, 192);
        Hurt(location, area, damage, who);
        foreach (var c in location.characters)
            if (c is Monster { Health: > 0 } m && !BossRegistry.IsBoss(m) && m.GetBoundingBox().Intersects(area))
                Slow(m, 1500);
        location.playSound("crit");
        if (arts.For("Glasswing") is { } art)
        {
            int dir = who.FacingDirection;
            float rotation = dir switch { 0 => -MathF.PI / 2, 2 => MathF.PI / 2, _ => 0 };
            arts.Broadcast(location, art, "frost-dust", at + new Vector2(0, -16), flip: dir == 3, rotation: rotation);
        }
    }

    private static void SoundRing(GameLocation location, Farmer who)
    {
        Vector2 me = who.getStandingPosition();
        foreach (var c in location.characters)
        {
            if (c is not Monster { Health: > 0 } m || BossRegistry.IsBoss(m))
                continue;
            Vector2 d = m.getStandingPosition() - me;
            if (d.Length() > 3 * Game1.tileSize || d == Vector2.Zero)
                continue;
            d.Normalize();
            m.setTrajectory((int)(d.X * 14), (int)(-d.Y * 14));
        }
        location.playSound("dwop");
        if (arts.For("Choir") is { } art)
            arts.Broadcast(location, art, "note-ring", me + new Vector2(0, 16));
    }

    private static void Burst(GameLocation location, Farmer who, Monster target, int damage)
    {
        Vector2 at = target.getStandingPosition();
        Hurt(location, new Rectangle((int)at.X - 80, (int)at.Y - 80, 160, 160), damage, who);
        location.playSound("fireball");
        Effect(location, "EmberTwins", "ember-twins-fire-tile", target, Color.White);
    }

    /// <summary>The Stormcaller Rod's little lightning bolt: extra damage on the monster and anything right next to it.</summary>
    private static void Bolt(GameLocation location, Farmer who, Monster target, int damage)
    {
        Vector2 at = target.getStandingPosition();
        Hurt(location, new Rectangle((int)at.X - 48, (int)at.Y - 48, 96, 96), damage, who);
        location.playSound("thunder_small");
        Effect(location, "Drizzle", "lightning", target, Color.LightBlue);
    }

    private static void Splat(GameLocation location, Monster m, string effect = "mud-puddle")
    {
        Vector2 feet = m.getStandingPosition() + new Vector2(0, 8);
        if (effect == "ink-ring" && arts.For("Tidebeast") is { } ink && ink.Strips.ContainsKey("ink-ring"))
            arts.Broadcast(location, ink, "ink-ring", feet, scale: 0.2f);
        else if (arts.For("Mudmaw") is { } art && art.Strips.ContainsKey("mud-splat"))
            arts.Broadcast(location, art, "mud-splat", feet);
        else
            Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(44, feet - new Vector2(32, 48), Color.SaddleBrown, 8) { interval = 60f });
    }

    /// <summary>A boss's effect strip at a monster's feet, or a vanilla puff if that boss's art isn't loaded.</summary>
    private static void Effect(GameLocation location, string boss, string strip, Monster m, Color fallback)
    {
        Vector2 feet = m.getStandingPosition() + new Vector2(0, 8);
        if (arts.For(boss) is { } art && art.Strips.ContainsKey(strip))
            arts.Broadcast(location, art, strip, feet);
        else
            Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(44, feet - new Vector2(32, 48), fallback, 8) { interval = 60f });
    }

    private static void Glow(GameLocation location, Monster m, Color color)
        => Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(362, m.Position + new Vector2(0, -32), color, 6) { interval = 50f, scale = 1.2f });

    private static Color EchoColor(string effect) => effect switch
    {
        "mud-puddle" => Color.OliveDrab,
        "root-snare" => Color.YellowGreen,
        "fifth-freeze-now" => Color.LightBlue,
        "crit-frost-now" => Color.Lavender,
        "sound-ring-now" => Color.Gold,
        "twin-burst-now" => Color.OrangeRed,
        _ => Color.Violet,
    };

    // --- Special moves (the local player) -----------------------------------------------------------------------

    private static void UpdateSpecials()
    {
        if (!Context.IsWorldReady)
            return;
        Farmer who = Game1.player;
        string? effect = EffectOf(who);
        var weapon = who.CurrentTool as MeleeWeapon;
        bool on = weapon?.isOnSpecial == true;
        bool started = on && !wasOnSpecial;
        wasOnSpecial = on;
        if (effect == null || weapon == null || !on)
            return;

        if (effect == "special-breath" && started)
            Breath(who.currentLocation, who, weapon);
        if (effect == "special-pound" && started)
            Pound(who.currentLocation, who, weapon);
        if (effect == "special-punch" && started)
            Punch(who.currentLocation, who, weapon);
        if (effect == "block-reflect")
            Reflect(who.currentLocation, who);
    }

    private static void Breath(GameLocation location, Farmer who, MeleeWeapon weapon)
    {
        Vector2 me = who.getStandingPosition();
        Vector2 dir = who.FacingDirection switch { 0 => new(0, -1), 1 => new(1, 0), 3 => new(-1, 0), _ => new(0, 1) };
        Vector2 centre = me + dir * 2 * Game1.tileSize;
        var area = new Rectangle((int)centre.X - 96, (int)centre.Y - 96, 192, 192);
        int damage = Math.Max(1, (weapon.minDamage.Value + weapon.maxDamage.Value) / 2);
        Hurt(location, area, damage, who);
        location.playSound("fireball");
        if (arts.For("Wyrmling") is { } art)
        {
            float rotation = who.FacingDirection switch { 0 => -MathF.PI / 2, 2 => MathF.PI / 2, _ => 0 };
            arts.Broadcast(location, art, "breath-cone", me + dir * 24 + new Vector2(0, -32), flip: who.FacingDirection == 3, rotation: rotation);
        }
    }

    /// <summary>The Bigfoot Club's special move: a ring of leaves round you that hurts and pushes monsters back.</summary>
    private static void Pound(GameLocation location, Farmer who, MeleeWeapon weapon)
    {
        Vector2 me = who.getStandingPosition();
        var area = new Rectangle((int)me.X - 160, (int)me.Y - 160, 320, 320);
        Hurt(location, area, Math.Max(1, (weapon.minDamage.Value + weapon.maxDamage.Value) / 2), who);
        SoundRingPush(location, me);
        location.playSound("hammer");
        if (arts.For("Mossfoot") is { } art && art.Strips.ContainsKey("leaf-ring"))
            arts.Broadcast(location, art, "leaf-ring", me + new Vector2(0, 16), scale: 0.6f);
    }

    /// <summary>The Heroic Gauntlet Blade's special move: a flying punch that hurts monsters down a 4-tile lane in front.</summary>
    private static void Punch(GameLocation location, Farmer who, MeleeWeapon weapon)
    {
        Vector2 me = who.getStandingPosition();
        Vector2 dir = who.FacingDirection switch { 0 => new(0, -1), 1 => new(1, 0), 3 => new(-1, 0), _ => new(0, 1) };
        Vector2 far = me + dir * 4 * Game1.tileSize;
        var area = Rectangle.Union(new Rectangle((int)me.X - 32, (int)me.Y - 32, 64, 64), new Rectangle((int)far.X - 32, (int)far.Y - 32, 64, 64));
        Hurt(location, area, Math.Max(1, (weapon.minDamage.Value + weapon.maxDamage.Value) / 2), who);
        location.playSound("swordswipe");
        if (arts.For("Calamity") is { } art && art.Strips.ContainsKey("speed-lines"))
        {
            float rotation = who.FacingDirection switch { 0 => -MathF.PI / 2, 2 => MathF.PI / 2, _ => 0 };
            arts.Broadcast(location, art, "speed-lines", me + dir * 2 * Game1.tileSize + new Vector2(0, -32), flip: who.FacingDirection == 3, rotation: rotation, scale: 0.6f);
        }
    }

    private static void SoundRingPush(GameLocation location, Vector2 me)
    {
        foreach (var c in location.characters)
        {
            if (c is not Monster { Health: > 0 } m || BossRegistry.IsBoss(m))
                continue;
            Vector2 d = m.getStandingPosition() - me;
            if (d.Length() > 3 * Game1.tileSize || d == Vector2.Zero)
                continue;
            d.Normalize();
            m.setTrajectory((int)(d.X * 14), (int)(-d.Y * 14));
        }
    }

    /// <summary>While blocking: monster shots that come close turn round and fly back, now hurting monsters.</summary>
    private static void Reflect(GameLocation location, Farmer who)
    {
        Vector2 me = who.getStandingPosition();
        foreach (var p in location.projectiles)
        {
            if (p.damagesMonsters.Value || p is not BasicProjectile)
                continue;
            if (Vector2.Distance(p.position.Value, me) > 2.5f * Game1.tileSize)
                continue;
            p.xVelocity.Value = -p.xVelocity.Value;
            p.yVelocity.Value = -p.yVelocity.Value;
            p.damagesMonsters.Value = true;
            p.theOneWhoFiredMe.Set(location, who);
            location.playSound("clank");
        }
    }
}
