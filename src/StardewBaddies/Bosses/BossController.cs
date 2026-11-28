using Microsoft.Xna.Framework;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Loot;
using StardewBaddies.Core.Parts;
using StardewBaddies.Core.Scaling;
using StardewBaddies.Rendering;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Bosses;

/// <summary>
/// Runs one live boss on the host: steps its brain, moves it, places and fires danger zones, spawns adds, and writes
/// its state to modData so every player draws the same thing.
/// </summary>
internal sealed class BossController
{
    private const int Tile = Game1.tileSize;

    private readonly IMonitor monitor;
    private readonly ArtRegistry arts;
    private readonly Random random;
    private readonly List<GreenSlime> adds = new();
    private bool moving;
    private readonly List<Point> zoneCenters = new();
    private int zoneDir = 2;
    private int contactDamage;
    private int lastWrittenElapsed = -1000;
    private readonly Vector2 home;
    private Vector2? dashFrom, dashTo;
    private int lastTrailTile = -1;

    public GreenSlime Monster { get; }
    public BossDef Def { get; }
    public BossBrain Brain { get; }
    public Difficulty Difficulty { get; }
    public GameLocation Location { get; }
    public bool Finished { get; private set; }
    public PartTracker Parts { get; }

    /// <summary>Called once when the boss dies (drops, chest restore).</summary>
    public event Action<BossController>? Died;

    public BossController(IMonitor monitor, ArtRegistry arts, BossDef def, Difficulty difficulty, GameLocation location, Vector2 tile, int seed)
    {
        this.monitor = monitor;
        this.arts = arts;
        Def = def;
        Difficulty = difficulty;
        Location = location;
        random = new Random(seed);
        Brain = new BossBrain(def, difficulty, seed);
        Parts = new PartTracker(def.Parts);
        home = tile * Tile;

        int players = Math.Max(1, location.farmers.Count);
        int health = difficulty.ScaleHealth(def.Health, players);
        contactDamage = difficulty.ScaleDamage(def.ContactDamage);

        Monster = new GreenSlime(tile * Tile, ParseTint(def.Tint))
        {
            Health = health,
            MaxHealth = health,
            DamageToFarmer = 0, // asleep: harmless until it wakes
            Scale = Math.Min(def.Scale, 1.79f), // above 1.8 vanilla splits big slimes on death
            ExperienceGained = 20,
        };
        Monster.modData[Ids.KeyBoss] = def.Id;
        Monster.modData[Ids.KeyMaxHealth] = health.ToString();
        Monster.modData[Ids.KeyHoldScale] = difficulty.HoldScale.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Patches.HitBoxPatch.Ensure(Monster, def);
        location.characters.Add(Monster);
        Write(force: true);
    }

    /// <summary>Damage multiplier for a hit landing now (0 = invulnerable).</summary>
    public double DamageTakenMultiplier => Brain.DamageTakenMultiplier;

    public void HitSpark(Farmer? who, bool bonus)
    {
        Vector2 body = BossRenderer.Ground(Monster) + new Vector2(0, -48);
        if (who != null)
        {
            Vector2 d = who.getStandingPosition() - body;
            if (d.LengthSquared() > 1) { d.Normalize(); body += d * 40; }
        }
        if (arts.Shared is { } shared)
            arts.Broadcast(Location, shared, "hit-spark", body, color: bonus ? Color.Gold : null);
        else if (bonus)
            Game1.Multiplayer.broadcastSprites(Location, new TemporaryAnimatedSprite(362, Monster.Position + new Vector2(0, -32), Color.Gold, 6) { interval = 50f, scale = 1.5f });
    }

    public void OnHit()
    {
        var broke = Parts.Hit(Brain.Current?.Id, Brain.Beat == Beat.Recovery);
        Brain.OnHit(1);
        if (broke != null)
            BreakPart(broke);
        Write(force: true);
    }

    /// <summary>A part snapped: effect, flinch, drop.</summary>
    private void BreakPart(PartDef part)
    {
        Location.playSound(part.Group == "nest" ? "leafrustle" : "boulderBreak");
        if (Art is { } art && art.Parts.FirstOrDefault(p => p.Id == part.Id) is { BreakEffect: { } fx })
            arts.Broadcast(Location, art, fx, BossRenderer.Ground(Monster) + new Vector2(0, -40 * art.Scale));
        if (!string.IsNullOrWhiteSpace(part.Drop))
            Game1.createItemDebris(ItemRegistry.Create(part.Drop), Monster.getStandingPosition(), random.Next(4), Location);
        zoneCenters.Clear();
        dashFrom = dashTo = null;
        Brain.Flinch(part.FlinchMs);
        Monster.modData[Ids.KeyFlinchMs] = part.FlinchMs.ToString();
        Game1.addHUDMessage(new HUDMessage(Parts.GroupBroken(part.Group) && part.Group == "antlers"
            ? $"{Def.Name}'s antlers are broken!" : $"You broke {Def.Name}'s {part.Id.Replace('-', ' ')}!") { noIcon = true });
    }

    public void Update(int elapsedMs)
    {
        if (Finished)
            return;

        CheckAdds();
        if (Monster.Health <= 0 || !Location.characters.Contains(Monster))
        {
            Brain.Kill();
            if (Art is { } art && art.States.TryGetValue("Dead", out string? death))
                arts.Broadcast(Location, art, death, BossRenderer.Ground(Monster));
            Finish();
            return;
        }

        Farmer? target = NearestFarmer(out double distance);
        double health = Monster.Health / (double)Math.Max(1, Monster.MaxHealth);
        foreach (var ev in Brain.Step(elapsedMs, target == null ? 999 : distance, health))
            Handle(ev, target);

        if (Brain.ZoneTracking && target != null)
            AimZones(Brain.Current!, target, keepSpread: true);

        UpdateDash();
        bool dashing = dashFrom != null;
        Monster.DamageToFarmer = Brain.State is BossState.Asleep or BossState.Waking || InAir || dashing ? 0 : contactDamage;

        bool wasMoving = moving;
        double reach = Def.HitWidth > 0 ? Def.HitWidth / 2 + 0.5 : 1.5;
        moving = Brain.CanMove && target != null && distance > reach && MoveToward(target, elapsedMs);

        Write(force: moving != wasMoving);
    }

    /// <summary>The belly-flop's airborne part: the body leaves its spot and lands on the zone.</summary>
    private Core.Art.ArtDef? Art => arts.For(Def.Id);

    private bool InAir => Brain.State == BossState.Attacking && Brain.Current?.Zone.Tracks == true
        && Brain.Beat is Beat.Track or Beat.Hold;

    private void Handle(BrainEvent ev, Farmer? target)
    {
        switch (ev.Kind)
        {
            case BrainEventKind.Woke:
                Location.playSound("slimeHit");
                if (arts.TryTexture("ui-encounter-banner") == null) // the banner says it otherwise
                    Game1.addHUDMessage(new HUDMessage(Def.Name) { noIcon = true });
                break;

            case BrainEventKind.AttackStarted:
                zoneCenters.Clear();
                if (ev.Attack!.Zone.OnSelf || target == null)
                {
                    zoneCenters.Add(Monster.TilePoint);
                    if (target != null)
                        Monster.FacingDirection = zoneDir = DirectionTo(target);
                }
                else
                    AimZones(ev.Attack, target, keepSpread: false);
                Monster.doEmote(16); // "!" over the head: a big move is coming
                Location.playSound(ev.Attack.Zone.Tracks ? "dwop" : "croak");
                break;

            case BrainEventKind.ZoneLocked:
                Location.playSound("clank");
                break;

            case BrainEventKind.Strike:
                Strike(ev.Attack!);
                break;

            case BrainEventKind.AttackEnded:
                zoneCenters.Clear();
                dashFrom = dashTo = null;
                break;

            case BrainEventKind.PhaseStarted:
                Location.playSound("slimeHit");
                Game1.addHUDMessage(new HUDMessage($"{Def.Name} is furious!") { noIcon = true });
                SpawnAdds(Def.Phases[ev.Phase - 1].Adds);
                break;

            case BrainEventKind.Staggered:
                zoneCenters.Clear();
                dashFrom = dashTo = null;
                Location.playSound("crit");
                if (arts.Shared is { } shared)
                    arts.Broadcast(Location, shared, "poise-break", BossRenderer.Ground(Monster) + new Vector2(0, -56));
                break;
        }
    }

    private void AimZones(AttackDef attack, Farmer target, bool keepSpread)
    {
        Point center = target.TilePoint;
        if (!keepSpread || zoneCenters.Count == 0)
        {
            zoneCenters.Clear();
            zoneCenters.Add(center);
            for (int i = 1; i < attack.Zone.Count; i++)
                zoneCenters.Add(new Point(
                    center.X + random.Next(-attack.Zone.Spread, attack.Zone.Spread + 1),
                    center.Y + random.Next(-attack.Zone.Spread, attack.Zone.Spread + 1)));
        }
        else
        {
            Point shift = new(center.X - zoneCenters[0].X, center.Y - zoneCenters[0].Y);
            for (int i = 0; i < zoneCenters.Count; i++)
                zoneCenters[i] = new Point(zoneCenters[i].X + shift.X, zoneCenters[i].Y + shift.Y);
        }
        zoneDir = DirectionTo(target);
    }

    private void Strike(AttackDef attack)
    {
        var tiles = ZoneTiles(attack).ToList();
        if (!attack.Dash && Art is { } art && art.Attacks.TryGetValue(attack.Id, out var attackArt) && attackArt.Impact != null)
            foreach (var c in zoneCenters)
                arts.Broadcast(Location, art, attackArt.Impact, new Vector2(c.X * Tile + 32, c.Y * Tile + 48));
        bool hasArt = Art != null;

        if (attack.Zone.Tracks && zoneCenters.Count > 0)
        {
            // Belly-flop lands on the locked spot.
            Monster.Position = new Vector2(zoneCenters[0].X * Tile, zoneCenters[0].Y * Tile);
            Location.playSound("slimedead");
            if (!hasArt)
                Game1.Multiplayer.broadcastSprites(Location, new TemporaryAnimatedSprite(44, Monster.Position, Color.SaddleBrown, 10) { interval = 60f });
        }
        else
        {
            foreach (var t in hasArt ? Enumerable.Empty<Point>() : tiles)
                Game1.Multiplayer.broadcastSprites(Location, new TemporaryAnimatedSprite(44, new Vector2(t.X * Tile, t.Y * Tile), Color.SaddleBrown * 0.8f, 6) { interval = 60f });
            Location.playSound("slime");
        }

        double scale = attack.WeakenedWithout != null && Parts.GroupBroken(attack.WeakenedWithout) ? attack.WeakenedDamage : 1;
        int damage = Difficulty.ScaleDamage((int)Math.Round(attack.Damage * scale));
        foreach (Farmer f in Location.farmers)
        {
            Rectangle box = f.GetBoundingBox();
            bool inside = tiles.Any(t => box.Intersects(new Rectangle(t.X * Tile, t.Y * Tile, Tile, Tile)));
            if (!inside)
                continue;
            if (damage > 0)
                f.takeDamage(damage, false, Monster);
            if (attack.Knockback > 0 || damage <= 0)
                PushAway(f, attack.Knockback > 0 ? attack.Knockback : 12);
        }

        if (Art is { } a && a.Attacks.TryGetValue(attack.Id, out var castArt) && castArt.Cast != null)
            CastEffect(a, castArt.Cast, attack);

        if (attack.Dash && zoneCenters.Count > 0)
        {
            // Thunders down the lane: from where he stands to the far end, over the strike beat.
            var (dx, dy) = Dir(zoneDir);
            dashFrom = Monster.Position;
            dashTo = Clamp(Monster.Position + new Vector2(dx, dy) * attack.Zone.Length * Tile);
            lastTrailTile = -1;
        }

        if (attack.SummonAdds > 0 && (attack.SummonNeedsPart == null || !Parts.IsBroken(attack.SummonNeedsPart)) && adds.Count < 3)
            SpawnAdds(attack.SummonAdds);
    }

    private static (int X, int Y) Dir(int dir) => dir switch { 0 => (0, -1), 1 => (1, 0), 3 => (-1, 0), _ => (0, 1) };

    /// <summary>The bellow's sound blast, pointing the way he faces.</summary>
    private void CastEffect(Core.Art.ArtDef art, string strip, AttackDef attack)
    {
        var (dx, dy) = Dir(zoneDir);
        Vector2 mouth = BossRenderer.Ground(Monster) + new Vector2(dx, dy) * (attack.Zone.Offset + 1) * Tile + new Vector2(0, -20 * art.Scale);
        float rotation = zoneDir switch { 0 => -MathF.PI / 2, 2 => MathF.PI / 2, _ => 0 };
        arts.Broadcast(Location, art, strip, mouth, flip: zoneDir == 3, rotation: rotation);
    }

    /// <summary>Moves a dashing boss along its lane, dropping dust as it goes.</summary>
    private void UpdateDash()
    {
        if (dashFrom is not { } from || dashTo is not { } to || Brain.Current is not { Dash: true } attack)
        {
            if (Brain.Beat != Beat.Strike)
                dashFrom = dashTo = null;
            return;
        }
        int strikeStart = AttackTimeline.StartOf(attack, Beat.Strike, Brain.HoldScale);
        double p = attack.StrikeMs <= 0 ? 1 : Math.Clamp((Brain.Elapsed - strikeStart) / attack.StrikeMs, 0, 1);
        Monster.Position = Vector2.Lerp(from, to, (float)p);
        int tile = (int)(Vector2.Distance(from, Monster.Position) / Tile);
        if (tile != lastTrailTile && Art is { } art && art.Attacks.TryGetValue(attack.Id, out var aa))
        {
            lastTrailTile = tile;
            if (aa.Trail != null)
                arts.Broadcast(Location, art, aa.Trail, BossRenderer.Ground(Monster), flip: zoneDir == 1);
        }
        if (p >= 1)
        {
            if (Art is { } a && a.Attacks.TryGetValue(attack.Id, out var aa2) && aa2.Impact != null)
                arts.Broadcast(Location, a, aa2.Impact, BossRenderer.Ground(Monster), flip: zoneDir == 3);
            Location.playSound("hammer");
            dashFrom = dashTo = null;
        }
    }

    /// <summary>Keeps a boss with an arena within reach of where it spawned.</summary>
    private Vector2 Clamp(Vector2 position)
    {
        if (Def.ArenaRadius <= 0)
            return position;
        Vector2 d = position - home;
        float max = (float)(Def.ArenaRadius * Tile);
        return d.Length() <= max ? position : home + Vector2.Normalize(d) * max;
    }

    private IEnumerable<Point> ZoneTiles(AttackDef attack)
    {
        var offsets = attack.Zone.Tiles(zoneDir);
        foreach (var c in zoneCenters)
            foreach (var (x, y) in offsets)
                yield return new Point(c.X + x, c.Y + y);
    }

    private void PushAway(Farmer f, int strength)
    {
        Vector2 d = f.getStandingPosition() - Monster.getStandingPosition();
        if (d == Vector2.Zero) d = new Vector2(0, 1);
        d.Normalize();
        f.setTrajectory((int)(d.X * strength), (int)(-d.Y * strength));
    }

    private void SpawnAdds(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var add = new GreenSlime(Monster.Position + new Vector2(random.Next(-96, 97), random.Next(-96, 97)), ParseTint(Def.Tint))
            {
                Scale = 0.7f,
                Health = 24,
                MaxHealth = 24,
            };
            add.modData[Ids.KeyAddOf] = Def.Id;
            add.setTrajectory(random.Next(-10, 11), random.Next(-10, 11));
            Location.characters.Add(add);
            adds.Add(add);
            if (Art is { AddSpawn: { } bud } art)
                arts.Broadcast(Location, art, bud, BossRenderer.Ground(add));
        }
    }

    /// <summary>Adds that died since the last tick vanish with their art's puff.</summary>
    private void CheckAdds()
    {
        for (int i = adds.Count - 1; i >= 0; i--)
        {
            var add = adds[i];
            if (add.Health > 0 && Location.characters.Contains(add))
                continue;
            adds.RemoveAt(i);
            if (add.Health <= 0 && Art is { Adds.Vanish: { } vanish } art)
                arts.Broadcast(Location, art, vanish, BossRenderer.Ground(add));
        }
    }

    /// <summary>Steps toward the target. False when blocked.</summary>
    private bool MoveToward(Farmer target, int elapsedMs)
    {
        Vector2 d = target.getStandingPosition() - Monster.getStandingPosition();
        if (d.LengthSquared() < 1)
            return false;
        d.Normalize();
        Vector2 step = d * (float)(Def.MoveSpeed * elapsedMs / 16.0);
        Monster.FacingDirection = DirectionTo(target);
        if (Def.ArenaRadius > 0)
        {
            // World bosses walk through scenery (they never touch it) but stay in their arena.
            Vector2 next = Clamp(Monster.Position + step);
            if (Vector2.DistanceSquared(next, Monster.Position) < 0.01f)
                return false;
            Monster.Position = next;
            return true;
        }
        Rectangle box = Monster.GetBoundingBox();
        box.Offset((int)step.X, (int)step.Y);
        if (Location.isCollidingPosition(box, Game1.viewport, false, 0, false, Monster))
            return false;
        Monster.Position += step;
        return true;
    }

    private int DirectionTo(Farmer target)
    {
        Vector2 d = target.getStandingPosition() - Monster.getStandingPosition();
        if (Math.Abs(d.X) > Math.Abs(d.Y))
            return d.X > 0 ? 1 : 3;
        return d.Y > 0 ? 2 : 0;
    }

    private Farmer? NearestFarmer(out double distanceTiles)
    {
        Farmer? best = null;
        double bestD = double.MaxValue;
        foreach (Farmer f in Location.farmers)
        {
            double d = Vector2.Distance(f.getStandingPosition(), Monster.getStandingPosition()) / Tile;
            if (d < bestD) { bestD = d; best = f; }
        }
        distanceTiles = bestD;
        return best;
    }

    private void Finish()
    {
        if (Finished)
            return;
        Finished = true;
        zoneCenters.Clear();
        Write(force: true);
        try
        {
            Died?.Invoke(this);
        }
        catch (Exception ex)
        {
            monitor.Log($"Error after {Def.Id} died: {ex}", LogLevel.Error);
        }
    }

    /// <summary>Rolls the boss's drops at its last position.</summary>
    public void DropLoot()
    {
        Vector2 at = Monster.getStandingPosition();
        foreach (var (id, count) in LootRoller.Roll(Def.Drops, random))
        {
            Item item = ItemRegistry.Create(id, count);
            Game1.createItemDebris(item, at, random.Next(4), Location);
        }
        if (arts.Shared is { } shared)
            arts.Broadcast(Location, shared, "reward-glint", at + new Vector2(0, -24));
    }

    private void Write(bool force)
    {
        int elapsed = (int)Brain.Elapsed;
        if (!force && elapsed - lastWrittenElapsed < 50 && elapsed >= lastWrittenElapsed)
            return;
        lastWrittenElapsed = elapsed;
        var data = Monster.modData;
        data[Ids.KeyState] = Brain.State.ToString();
        data[Ids.KeyAttack] = Brain.Current?.Id ?? "";
        data[Ids.KeyElapsed] = elapsed.ToString();
        data[Ids.KeyDir] = zoneDir.ToString();
        data[Ids.KeyPoise] = ((int)(Brain.Stagger.Fraction * 100)).ToString();
        data[Ids.KeyAir] = InAir ? "1" : "0";
        data[Ids.KeyMoving] = moving ? "1" : "0";
        data[Ids.KeyZones] = string.Join(";", zoneCenters.Select(c => $"{c.X},{c.Y}"));
        data[Ids.KeyPhase] = Brain.Phase.ToString();
        if (Parts.Parts.Count > 0)
            data[Ids.KeyBroken] = Parts.BrokenList;
        data[Ids.KeyDashFrom] = dashFrom is { } f ? FormattableString.Invariant($"{f.X + 32},{f.Y + 32}") : "";
    }

    private static Color ParseTint(string rgb)
    {
        var p = rgb.Split(',').Select(s => int.TryParse(s.Trim(), out int v) ? v : 255).ToArray();
        return p.Length >= 3 ? new Color(p[0], p[1], p[2]) : Color.White;
    }
}
