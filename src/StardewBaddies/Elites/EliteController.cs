using Microsoft.Xna.Framework;
using StardewBaddies.Core.Elites;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Elites;

/// <summary>
/// Host-side brain for one elite. The vanilla monster keeps its own movement; this adds the affix abilities on top,
/// each one marked on the ground before it lands. Touching the elite never hurts (see ElitePatches).
/// </summary>
internal sealed class EliteController
{
    private const int Tile = Game1.tileSize;

    private readonly EliteManager manager;
    private readonly Random random;
    private readonly List<(EliteAbilityDef Ability, AffixDef? Affix)> abilities = new();
    private readonly Dictionary<EliteAbilityDef, int> cooldowns = new();
    private readonly int baseDamage;
    private readonly int baseMaxHealth;
    private int lastHealth;
    private int sinceHitMs;
    private int chargeLeftMs;
    private Vector2 lastDrop;
    private bool summoned;

    public Monster Monster { get; }
    public GameLocation Location { get; }
    public EliteRoll Roll { get; }
    public IReadOnlyList<AffixDef> Affixes { get; }
    public EliteStats Stats { get; }

    public EliteController(EliteManager manager, Monster monster, GameLocation location, EliteRoll roll, IReadOnlyList<AffixDef> affixes, EliteStats stats, int seed)
    {
        this.manager = manager;
        random = new Random(seed);
        Monster = monster;
        Location = location;
        Roll = roll;
        Affixes = affixes;
        Stats = stats;
        baseDamage = monster.DamageToFarmer;
        baseMaxHealth = monster.MaxHealth;
        abilities.Add((manager.Registry.Spawns.Smack, null));
        foreach (var a in affixes)
            foreach (var ab in a.Abilities)
                abilities.Add((ab, a));
        // Stagger the first uses so a pack doesn't fire in step.
        foreach (var (ab, _) in abilities)
            cooldowns[ab] = random.Next(ab.EveryMs / 2, ab.EveryMs + 1);
        lastDrop = monster.Position;
        lastHealth = monster.Health;
    }

    private int Warn(EliteAbilityDef ab) => EliteLoader.WarnMs(ab, manager.Difficulty.HoldScale);

    private int Damage(EliteAbilityDef ab) => Stats.AttackDamage(baseDamage, ab.Attack.Damage);

    public void Update(int ms)
    {
        var m = Monster;
        if (m.Health <= 0)
            return;

        // Hits and the ward.
        if (m.Health < lastHealth)
            sinceHitMs = 0;
        else
            sinceHitMs += ms;
        lastHealth = m.Health;
        if (Stats.WardRefreshMs > 0 && m.modData.TryGetValue(Ids.KeyEliteWard, out string ward) && ward != "1" && sinceHitMs >= Stats.WardRefreshMs)
        {
            m.modData[Ids.KeyEliteWard] = "1";
            Location.playSound("crystal");
        }

        if (chargeLeftMs > 0 && (chargeLeftMs -= ms) <= 0)
            m.modData.Remove(Ids.KeyEliteCharge);

        var (target, dist) = Nearest();
        foreach (var (ab, affix) in abilities)
        {
            if (cooldowns.TryGetValue(ab, out int cd) && cd > 0)
                cooldowns[ab] = cd - ms;
            switch (ab.Kind)
            {
                case AbilityKind.Smack when Ready(ab) && target != null && dist <= ab.Range && chargeLeftMs <= 0:
                    Smack(ab);
                    break;
                case AbilityKind.Bolt when Ready(ab) && target != null && dist <= ab.Range && chargeLeftMs <= 0:
                    Bolt(ab, target);
                    break;
                case AbilityKind.Trail when Ready(ab):
                    Trail(ab);
                    break;
                case AbilityKind.Summon when !summoned && m.Health <= m.MaxHealth * ab.AtHealth:
                    summoned = true;
                    Summon(ab);
                    break;
            }
        }
    }

    private bool Ready(EliteAbilityDef ab) => !cooldowns.TryGetValue(ab, out int cd) || cd <= 0;

    private void Used(EliteAbilityDef ab) => cooldowns[ab] = ab.EveryMs + random.Next(0, ab.EveryMs / 4 + 1);

    private Vector2 Center => Monster.GetBoundingBox().Center.ToVector2();

    private Point TileAt(Vector2 px) => new((int)(px.X / Tile), (int)(px.Y / Tile));

    private (Farmer? Who, double Tiles) Nearest()
    {
        Farmer? best = null;
        double bestD = double.MaxValue;
        foreach (Farmer f in Location.farmers)
        {
            double d = Vector2.Distance(f.GetBoundingBox().Center.ToVector2(), Center) / Tile;
            if (d < bestD)
            {
                best = f;
                bestD = d;
            }
        }
        return (best, bestD);
    }

    private IEnumerable<(int X, int Y)> ZoneAt(EliteAbilityDef ab, Point c) => ab.Attack.Zone.Tiles().Select(o => (c.X + o.X, c.Y + o.Y));

    private void Charge(string kind, int ms)
    {
        chargeLeftMs = ms;
        Monster.modData[Ids.KeyEliteCharge] = kind;
    }

    /// <summary>Braces, then slams the tiles around itself. It stands still while it braces.</summary>
    private void Smack(EliteAbilityDef ab)
    {
        Used(ab);
        int warn = Warn(ab);
        var h = manager.AddHazard(Location, "smack", ZoneAt(ab, TileAt(Center)), warn, Damage(ab), slowMs: Stats.SlowMs, from: Center);
        Hook(h);
        Charge("smack", warn);
        Monster.stunTime.Value = Math.Max(Monster.stunTime.Value, warn + Hazard.StrikeMs);
        Location.playSound("croak");
    }

    /// <summary>Static builds up, then lightning strikes under the target and hops to a few more marked tiles.</summary>
    private void Bolt(EliteAbilityDef ab, Farmer target)
    {
        Used(ab);
        int warn = Warn(ab);
        int damage = Damage(ab);
        var targets = Location.farmers.Where(f => Vector2.Distance(f.GetBoundingBox().Center.ToVector2(), Center) / Tile <= ab.Range)
            .Select(f => f.TilePoint).Distinct().Take(3).ToList();
        if (targets.Count == 0)
            targets.Add(target.TilePoint);
        Vector2 from = Center;
        Point last = targets[0];
        var centers = new List<Point>(targets);
        for (int i = 0; i < ab.Chains; i++)
        {
            var hop = EliteManager.OpenTilesAround(Location, last, Math.Max(2, ab.ChainSpread - 1), Math.Max(2, ab.ChainSpread), 1, random);
            if (hop.Count == 0)
                break;
            centers.Add(hop[0]);
            last = hop[0];
        }
        foreach (var c in centers)
        {
            var h = manager.AddHazard(Location, "bolt", ZoneAt(ab, c), warn, damage, slowMs: Stats.SlowMs, from: from);
            Hook(h);
            from = new Vector2(c.X * Tile + 32, c.Y * Tile + 32);
        }
        Charge("bolt", warn);
        Location.playSound("debuffHit");
    }

    /// <summary>Leaves the tile it walked off: it smoulders (the warning), then burns for a while.</summary>
    private void Trail(EliteAbilityDef ab)
    {
        if (Vector2.Distance(Monster.Position, lastDrop) < Tile * 0.75f)
            return;
        Used(ab);
        Point tile = TileAt(lastDrop + new Vector2(32, 32));
        lastDrop = Monster.Position;
        if (manager.HasHazardAt(Location, "burn", tile))
            return;
        var h = manager.AddHazard(Location, "burn", ZoneAt(ab, tile), Warn(ab), Damage(ab), ab.LingerMs, ab.TickMs,
            Stats.AttackDamage(baseDamage, ab.LingerDamage), Stats.SlowMs);
        Hook(h);
    }

    /// <summary>Rune marks on the ground, then friends of its kind come up there.</summary>
    private void Summon(EliteAbilityDef ab)
    {
        var spots = EliteManager.OpenTilesAround(Location, TileAt(Center), 1, 3, ab.Count, random);
        Charge("summon", Warn(ab));
        Location.playSound("batScreech");
        Game1.Multiplayer.broadcastSprites(Location, new TemporaryAnimatedSprite(10, Monster.Position, new Color(46, 139, 133)) { interval = 80f });
        foreach (var spot in spots)
        {
            var h = manager.AddHazard(Location, "rune", ZoneAt(ab, spot), Warn(ab), 0);
            h.OnStrike = () => SpawnFriend(spot, half: false);
        }
    }

    private void SpawnFriend(Point spot, bool half)
    {
        var copy = EliteManager.MakeSameKind(Monster, Location, new Vector2(spot.X, spot.Y));
        if (copy == null)
            return;
        if (half)
        {
            copy.MaxHealth = Math.Max(1, baseMaxHealth / 2);
            copy.Health = copy.MaxHealth;
            copy.Scale = 0.75f;
        }
        Location.characters.Add(copy);
        Game1.Multiplayer.broadcastSprites(Location, new TemporaryAnimatedSprite(44, copy.Position, Color.White * 0.8f, 8) { interval = 50f });
    }

    /// <summary>Vampiric heals when its marked attacks land.</summary>
    private void Hook(Hazard h)
    {
        if (Stats.HealOnHit <= 0)
            return;
        h.OnHit = _ =>
        {
            if (Monster.Health <= 0)
                return;
            int heal = Math.Max(1, (int)Math.Round(Monster.MaxHealth * Stats.HealOnHit));
            Monster.Health = Math.Min(Monster.MaxHealth, Monster.Health + heal);
            Location.debris.Add(new Debris(heal, Monster.Position + new Vector2(32, 0), Color.LimeGreen, 1f, Monster));
            Location.playSound("healSound");
        };
    }

    /// <summary>Death: the molten burst and the split are marked first; then the extra loot.</summary>
    public void OnDied()
    {
        Point at = TileAt(Center);
        foreach (var (ab, _) in abilities)
        {
            switch (ab.Kind)
            {
                case AbilityKind.DeathBlast:
                    manager.AddHazard(Location, "blast", ZoneAt(ab, at), Warn(ab), Damage(ab), slowMs: Stats.SlowMs);
                    Location.playSound("fuse");
                    break;
                case AbilityKind.Split:
                    foreach (var spot in EliteManager.OpenTilesAround(Location, at, 1, 2, ab.Count, random))
                    {
                        var h = manager.AddHazard(Location, "split", ZoneAt(ab, spot), Warn(ab), 0);
                        h.OnStrike = () => SpawnFriend(spot, half: true);
                    }
                    break;
            }
        }
        DropLoot();
    }

    private void DropLoot()
    {
        var spawns = manager.Registry.Spawns;
        string tier = Roll.Tier.ToString();
        Farmer who = Location.farmers.OrderBy(f => Vector2.Distance(f.Position, Monster.Position)).FirstOrDefault() ?? Game1.player;
        var box = Monster.GetBoundingBox();
        int extra = spawns.ExtraLoot.TryGetValue(tier, out int n) ? n : 0;
        for (int i = 0; i < extra; i++)
        {
            try { Location.monsterDrop(Monster, box.Center.X, box.Center.Y, who); }
            catch { break; }
        }
        if (spawns.Essence.TryGetValue(tier, out double chance) && random.NextDouble() < chance)
            Game1.createItemDebris(ItemRegistry.Create(Ids.EliteEssence), Monster.Position + new Vector2(32, 32), -1, Location);
        if (Roll.Tier == EliteTier.Rare)
        {
            Location.playSound("reward");
            Game1.addHUDMessage(new HUDMessage($"{Roll.Name} is beaten!") { noIcon = true });
        }
    }
}
