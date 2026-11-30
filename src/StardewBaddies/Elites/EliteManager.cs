using Microsoft.Xna.Framework;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Elites;
using StardewBaddies.Core.Scaling;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;

namespace StardewBaddies.Elites;

/// <summary>
/// Host-side: rolls new monsters in the deep mines, Skull Cavern and the Volcano, turns the lucky ones into elites,
/// runs their abilities and the marked hazards they leave, and pays out their loot. Everything others need to draw is
/// in modData (the monster's roll, the location's hazards).
/// </summary>
internal sealed class EliteManager
{
    private const int Tile = Game1.tileSize;

    private readonly IMonitor monitor;
    private readonly Func<ModConfig> config;
    private readonly EliteRegistry registry;
    private readonly BossRegistry bosses;
    private readonly Dictionary<Monster, EliteController> live = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<GameLocation, List<Hazard>> hazards = new(ReferenceEqualityComparer.Instance);
    private readonly Random random = new();
    private int nextHazardId = 1;

    public EliteManager(IMonitor monitor, Func<ModConfig> config, EliteRegistry registry, BossRegistry bosses)
    {
        this.monitor = monitor;
        this.config = config;
        this.registry = registry;
        this.bosses = bosses;
    }

    public EliteRegistry Registry => registry;
    public IReadOnlyCollection<EliteController> Live => live.Values;
    public Difficulty Difficulty => Difficulty.For(config().Difficulty);

    /// <summary>Where a location is for elite rolls, or null when elites never show up there.</summary>
    public static (EliteWhere Where, int Depth)? Classify(GameLocation location)
    {
        switch (location)
        {
            case MineShaft mine when mine.mineLevel == MineShaft.quarryMineShaft:
                return null;
            case MineShaft mine when mine.mineLevel > MineShaft.bottomOfMineLevel:
                return (EliteWhere.SkullCavern, mine.mineLevel - MineShaft.bottomOfMineLevel);
            case MineShaft mine:
                return (mine.GetAdditionalDifficulty() > 0 ? EliteWhere.DangerousMines : EliteWhere.Mines, mine.mineLevel);
            case VolcanoDungeon volcano:
                return (EliteWhere.Volcano, volcano.level.Value);
            default:
                return null;
        }
    }

    private static IEnumerable<GameLocation> ActiveLocations()
        => MineShaft.activeMines.Cast<GameLocation>().Concat(VolcanoDungeon.activeLevels).Where(l => l.farmers.Any()).ToList();

    /// <summary>Call every tick on the host.</summary>
    public void Update(int ms)
    {
        if (!Context.IsMainPlayer || !config().Enabled)
            return;
        var active = ActiveLocations().ToList();

        if (config().Elites && registry.Affixes.Count > 0)
            foreach (var location in active)
                RollNewMonsters(location);

        foreach (var (m, c) in live.ToList())
        {
            if (!c.Location.farmers.Any())
            {
                if (Gone(c.Location))
                    live.Remove(m); // the floor is gone
                continue; // nobody there: pause
            }
            if (!c.Location.characters.Contains(m))
            {
                live.Remove(m);
                if (m.Health <= 0)
                    c.OnDied();
                continue;
            }
            c.Update(ms);
        }

        foreach (var (location, list) in hazards.ToList())
        {
            if (!location.farmers.Any())
            {
                if (Gone(location))
                    hazards.Remove(location);
                continue;
            }
            UpdateHazards(location, list, ms);
        }
    }

    /// <summary>A dungeon floor the game has let go of (they're rebuilt fresh next visit).</summary>
    private static bool Gone(GameLocation location)
        => location is MineShaft mine ? !MineShaft.activeMines.Contains(mine)
         : location is VolcanoDungeon v ? !VolcanoDungeon.activeLevels.Contains(v)
         : Game1.getLocationFromName(location.NameOrUniqueName) != location;

    public void Clear()
    {
        live.Clear();
        foreach (var location in hazards.Keys)
            location.modData.Remove(Ids.KeyEliteHazards);
        hazards.Clear();
    }

    // ---- Rolling ----

    private void RollNewMonsters(GameLocation location)
    {
        var where = Classify(location);
        if (where == null)
            return;
        // Boss floors stay the boss's.
        if (location is MineShaft mine && mine.mineLevel <= MineShaft.bottomOfMineLevel && bosses.ForMineLevel(mine.mineLevel) != null)
            return;
        List<Monster>? fresh = null;
        foreach (var npc in location.characters)
            if (npc is Monster m && !m.modData.ContainsKey(Ids.KeyElite))
                (fresh ??= new()).Add(m);
        if (fresh == null)
            return;

        double scale = registry.Spawns.ChanceScale(config().Difficulty.ToString()) * Math.Max(0, config().EliteChance);
        foreach (var m in fresh)
        {
            if (m.modData.ContainsKey(Ids.KeyElite))
                continue; // made a minion earlier this pass
            if (!CanBeElite(m))
            {
                m.modData[Ids.KeyElite] = "";
                continue;
            }
            var roll = EliteRoller.Roll(registry.Spawns, registry.Affixes, where.Value.Where, where.Value.Depth, scale, random, config().DisabledAffixes);
            if (roll == null)
            {
                m.modData[Ids.KeyElite] = "";
                continue;
            }
            MakeElite(m, location, roll);
            if (roll.Tier == EliteTier.Rare)
                AddMinions(m, location, roll, fresh);
        }
    }

    /// <summary>Monsters that stay normal: bosses and their helpers, our own spawns, and ones you can't really fight.</summary>
    public static bool CanBeElite(Monster m)
    {
        if (BossRegistry.IsBoss(m) || BossRegistry.IsDecoy(m) || BossRegistry.IsCarrier(m) || BossRegistry.IsPartner(m)
            || m.modData.ContainsKey(Ids.KeyAddOf) || m.modData.ContainsKey(Ids.KeyEliteSpawned))
            return false;
        if (m is Spiker || m is Bug { isArmoredBug.Value: true } || m.MaxHealth <= 1)
            return false;
        return true;
    }

    /// <summary>A rare brings friends: nearby fresh monsters each take one of its affixes.</summary>
    private void AddMinions(Monster leader, GameLocation location, EliteRoll roll, List<Monster> fresh)
    {
        var range = registry.Spawns.Minions;
        int want = range.Count == 0 ? 0 : random.Next(range[0], (range.Count > 1 ? range[1] : range[0]) + 1);
        var near = fresh.Where(o => o != leader && !o.modData.ContainsKey(Ids.KeyElite) && CanBeElite(o)
                && Vector2.Distance(o.Position, leader.Position) <= registry.Spawns.MinionRange * Tile)
            .OrderBy(o => Vector2.Distance(o.Position, leader.Position)).Take(want).ToList();
        foreach (var o in near)
            MakeElite(o, location, new EliteRoll(new[] { roll.Affixes[random.Next(roll.Affixes.Count)] }, null));
    }

    /// <summary>Turns a monster into an elite with the given roll (also used by the debug command).</summary>
    public EliteController MakeElite(Monster m, GameLocation location, EliteRoll roll)
    {
        var where = Classify(location);
        var band = where == null ? null : registry.Spawns.BandFor(where.Value.Where, where.Value.Depth);
        var affixes = registry.Resolve(roll);
        var stats = EliteStats.For(band, affixes);
        var c = new EliteController(this, m, location, roll, affixes, stats, random.Next());
        m.MaxHealth = Math.Max(1, (int)Math.Round(m.MaxHealth * stats.Health));
        m.Health = m.MaxHealth;
        m.resilience.Value += stats.Defense;
        m.speed += stats.Speed;
        m.Scale *= stats.Scale;
        m.modData[Ids.KeyElite] = roll.Serialize();
        if (stats.WardRefreshMs > 0)
            m.modData[Ids.KeyEliteWard] = "1";
        live[m] = c;
        if (config().VerboseLogging)
            monitor.Log($"Elite {m.Name} on {location.NameOrUniqueName}: {roll.Serialize()} ({m.MaxHealth} hp).", LogLevel.Debug);
        return c;
    }

    // ---- Hazards ----

    public Hazard AddHazard(GameLocation location, string kind, IEnumerable<(int X, int Y)> tiles, int warnMs, int damage,
        int lingerMs = 0, int tickMs = 800, int lingerDamage = 0, int slowMs = 0, Vector2? from = null)
    {
        var h = new Hazard
        {
            Id = nextHazardId++,
            Kind = kind,
            Tiles = tiles.Distinct().ToList(),
            WarnMs = warnMs,
            Damage = damage,
            LingerMs = lingerMs,
            TickMs = tickMs,
            LingerDamage = lingerDamage,
            SlowMs = slowMs,
            FromX = (int)(from?.X ?? 0),
            FromY = (int)(from?.Y ?? 0),
        };
        if (!hazards.TryGetValue(location, out var list))
            hazards[location] = list = new();
        list.Add(h);
        return h;
    }

    public bool HasHazardAt(GameLocation location, string kind, Point tile)
        => hazards.TryGetValue(location, out var list) && list.Any(h => h.Kind == kind && h.Tiles.Contains((tile.X, tile.Y)));

    private void UpdateHazards(GameLocation location, List<Hazard> list, int ms)
    {
        foreach (var h in list.ToList())
        {
            var (struck, ticks) = h.Advance(ms);
            if (struck)
            {
                StrikeEffects(location, h);
                if (h.Damage > 0)
                    HitPlayers(location, h, h.Damage);
                h.OnStrike?.Invoke();
            }
            for (int i = 0; i < ticks && h.LingerDamage > 0; i++)
                HitPlayers(location, h, h.LingerDamage);
            if (h.Phase == HazardPhase.Done)
                list.Remove(h);
        }
        if (list.Count == 0)
        {
            location.modData.Remove(Ids.KeyEliteHazards);
            hazards.Remove(location);
        }
        else
            location.modData[Ids.KeyEliteHazards] = Hazard.SerializeAll(list);
    }

    private void HitPlayers(GameLocation location, Hazard h, int damage)
    {
        int scaled = Difficulty.ScaleDamage(damage);
        foreach (Farmer f in location.farmers)
        {
            Rectangle box = f.GetBoundingBox();
            if (!h.Tiles.Any(t => box.Intersects(new Rectangle(t.X * Tile, t.Y * Tile, Tile, Tile))))
                continue;
            if (!f.CanBeDamaged())
                continue;
            f.takeDamage(scaled, false, null);
            if (h.SlowMs > 0)
                PlayerEffects.Slow(f, h.SlowMs);
            h.OnHit?.Invoke(scaled);
        }
    }

    private static void StrikeEffects(GameLocation location, Hazard h)
    {
        switch (h.Kind)
        {
            case "bolt":
                location.playSound("thunder_small");
                foreach (var t in h.Tiles.Take(1))
                    Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(362, 30f, 6, 1, new Vector2(t.X * Tile, t.Y * Tile), false, false) { color = new Color(160, 220, 255) });
                break;
            case "blast":
                location.playSound("explosion");
                foreach (var t in h.Tiles.Where((_, i) => i % 3 == 0))
                    Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(5, new Vector2(t.X * Tile, t.Y * Tile), Color.OrangeRed, 8) { interval = 50f });
                break;
            case "burn":
                location.playSound("fireball");
                break;
            case "smack":
                location.playSound("hammer");
                foreach (var t in h.Tiles.Where((_, i) => i % 2 == 0))
                    Game1.Multiplayer.broadcastSprites(location, new TemporaryAnimatedSprite(44, new Vector2(t.X * Tile, t.Y * Tile), Color.Gray * 0.8f, 6) { interval = 50f });
                break;
            case "rune":
            case "split":
                location.playSound("debuffSpell");
                break;
        }
    }

    // ---- Spawning copies and friends ----

    /// <summary>A new normal monster of the same kind (a split copy or a summoned friend), or null if we can't make one.</summary>
    public static Monster? MakeSameKind(Monster m, GameLocation location, Vector2 tile)
    {
        Vector2 pos = tile * Tile;
        var type = m.GetType();
        object? Try(params object[] args)
        {
            var ctor = type.GetConstructor(args.Select(a => a.GetType()).ToArray());
            if (ctor == null)
                return null;
            try { return ctor.Invoke(args); }
            catch { return null; }
        }
        object? made = Try(pos, m.Name);
        if (made == null && location is MineShaft mine)
            made = Try(pos, mine.mineLevel);
        if (made == null && m is GreenSlime slime)
            made = Try(pos, slime.color.Value);
        made ??= Try(pos);
        made ??= Try(pos, false);
        if (made is not Monster copy)
            return null;
        copy.Position = pos;
        copy.modData[Ids.KeyEliteSpawned] = "1";
        copy.modData[Ids.KeyElite] = "";
        copy.focusedOnFarmers = true;
        return copy;
    }

    /// <summary>Free tiles around a point, nearest first, for split copies and summon runes.</summary>
    public static List<Point> OpenTilesAround(GameLocation location, Point center, int minDist, int maxDist, int count, Random random)
    {
        var options = new List<Point>();
        for (int dy = -maxDist; dy <= maxDist; dy++)
            for (int dx = -maxDist; dx <= maxDist; dx++)
            {
                int d = Math.Max(Math.Abs(dx), Math.Abs(dy));
                if (d < minDist)
                    continue;
                var p = new Point(center.X + dx, center.Y + dy);
                if (location.isTileOnMap(p.X, p.Y) && location.CanSpawnCharacterHere(new Vector2(p.X, p.Y)))
                    options.Add(p);
            }
        return options.OrderBy(_ => random.Next()).Take(count).ToList();
    }
}
