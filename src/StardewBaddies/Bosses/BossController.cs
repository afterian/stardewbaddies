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
using StardewValley.TerrainFeatures;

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
    private Point? stuckAt;

    /// <summary>Multi-body bosses: the member doing the current attack, or null for all of them.</summary>
    private MemberDef? lead;

    /// <summary>Marks on the ground: mud patches (until a time), placed snares and lures (until used).</summary>
    private readonly List<(string Kind, Point Tile, int Until)> marks = new();
    private bool marksDirty;
    private int clockMs;
    private int lurePhase = -1, snarePhase = -1;
    private Vector2? lureAt;
    private Action? eatLure;
    private int nextLureCheck, nextCrunch;

    /// <summary>World bosses can be snared for this long, once per act.</summary>
    private const int SnareMs = 3000;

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
        Brain.GroupBroken = Parts.GroupBroken;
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
    public double DamageTakenMultiplier => InAir ? 0 : Brain.DamageTakenMultiplier;

    /// <summary>A ring round the boss with a safe middle (the ice ring): standing next to it mustn't hurt.</summary>
    private bool SafeCentre => Brain.State == BossState.Attacking && Brain.Current is { Zone: { Shape: Core.Zones.ZoneShape.Ring, OnSelf: true, InnerRadius: > 0 } }
        && Brain.Beat < Beat.Recovery;

    /// <summary>Up in the air or underground: swings at the empty spot don't even clank.</summary>
    public bool Untouchable => InAir;

    /// <summary>True while a wing shield (or the like) turns hits away.</summary>
    public bool Shielding => Brain.State == BossState.Attacking && Brain.Current is { Shielded: true } && Brain.Beat < Beat.Recovery;

    /// <summary>A hit glanced off the shield: a glint where it landed.</summary>
    public void ShieldHit(Farmer? who)
    {
        if (Art is not { ShieldGlint: { } glint } art)
            return;
        Vector2 at = BossRenderer.Ground(Monster) + new Vector2(0, -24 * art.Scale);
        if (who != null)
        {
            Vector2 d = who.getStandingPosition() - at;
            if (d.LengthSquared() > 1) { d.Normalize(); at += d * 32; }
        }
        arts.Broadcast(Location, art, glint, at);
    }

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
        bool held = Brain.State == BossState.Held;
        var broke = Parts.Hit(held ? Brain.HeldKind : Brain.Current?.Id, held || Brain.Beat == Beat.Recovery);
        Brain.OnHit(1);
        if (broke != null)
            BreakPart(broke);
        Write(force: true);
    }

    /// <summary>A part snapped: effect, flinch, drop.</summary>
    private void BreakPart(PartDef part)
    {
        Location.playSound(part.Group == "nest" ? "leafrustle" : "boulderBreak");
        if (Art is { } art && art.Parts.FirstOrDefault(p => p.Id == part.Id) is { } partArt)
        {
            Vector2 at = BossRenderer.Ground(Monster) + new Vector2(0, -40 * art.Scale);
            if (partArt.BreakEffect != null)
                arts.Broadcast(Location, art, partArt.BreakEffect, at);
            if (partArt.Leaving != null)
                arts.Broadcast(Location, art, partArt.Leaving, at + new Vector2(0, -8 * art.Scale));
        }
        if (!string.IsNullOrWhiteSpace(part.Drop))
            Game1.createItemDebris(ItemRegistry.Create(part.Drop), Monster.getStandingPosition(), random.Next(4), Location);
        zoneCenters.Clear();
        dashFrom = dashTo = null;
        stuckAt = null;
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
            {
                if (Def.Members.Count == 0)
                    arts.Broadcast(Location, art, death, BossRenderer.Ground(Monster));
                foreach (var m in Def.Members)
                    arts.Broadcast(Location, art, art.Resolve(death, m.Id), BossRenderer.Ground(Monster) + new Vector2((float)(m.Offset * Tile), 0));
            }
            Finish();
            return;
        }

        clockMs += elapsedMs;
        Farmer? target = NearestFarmer(out double distance);
        double health = Monster.Health / (double)Math.Max(1, Monster.MaxHealth);
        foreach (var ev in Brain.Step(elapsedMs, target == null ? 999 : distance, health))
            Handle(ev, target);

        UpdateMarks();
        UpdateLure(elapsedMs);
        CheckSnare();

        if (Brain.ZoneTracking && target != null)
            AimZones(Brain.Current!, target, keepSpread: true);

        UpdateDash();
        bool dashing = dashFrom != null;
        // Openings (stuck, resting, eating, snared) are safe to stand next to.
        Monster.DamageToFarmer = Brain.State is BossState.Asleep or BossState.Waking or BossState.Held || InAir || dashing || SafeCentre ? 0 : contactDamage;

        bool wasMoving = moving;
        double reach = Def.HitWidth > 0 ? Def.HitWidth / 2 + 0.5 : 1.5;
        if (Brain.State == BossState.Held && Brain.HeldKind == Holds.LureWalk)
            moving = true; // UpdateLure walks him
        else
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
                lead = PickLead(ev.Attack!);
                if (ev.Attack!.Zone.OnSelf || target == null)
                {
                    if (target != null)
                        Monster.FacingDirection = zoneDir = DirectionTo(target, ev.Attack);
                    zoneCenters.Add(SelfTile());
                }
                else
                    AimZones(ev.Attack, target, keepSpread: false);
                // "!" over the head: a big move is coming. Gerald shouts it himself while his nest is intact.
                if (Art is not { Alert: not null, AlertPart: { } alertPart } || Parts.IsBroken(alertPart))
                    Monster.doEmote(16);
                else
                    Location.playSound("dustMeep");
                Location.playSound(ev.Attack.Zone.Tracks ? "dwop" : "croak");
                break;

            case BrainEventKind.ZoneLocked:
                Location.playSound("clank");
                if (ev.Attack!.Patches > 0)
                    LeavePatches(ev.Attack);
                break;

            case BrainEventKind.Strike:
                Strike(ev.Attack!);
                break;

            case BrainEventKind.AttackEnded:
                zoneCenters.Clear();
                lead = null;
                dashFrom = dashTo = null;
                stuckAt = null;
                break;

            case BrainEventKind.HoldEnded when ev.HoldKind == Holds.Sniff && lureAt != null:
                Brain.Hold(Holds.LureWalk, 5000, Def.Lure?.DamageTaken ?? 1);
                break;

            case BrainEventKind.HoldEnded:
                lureAt = null;
                eatLure = null;
                break;

            case BrainEventKind.PhaseStarted:
                Location.playSound("slimeHit");
                string message = Def.Phases[ev.Phase - 1].Message;
                Game1.addHUDMessage(new HUDMessage(string.IsNullOrWhiteSpace(message) ? $"{Def.Name} is furious!" : string.Format(message, ShortName)) { noIcon = true });
                SpawnAdds(Def.Phases[ev.Phase - 1].Adds);
                break;

            case BrainEventKind.Staggered:
                zoneCenters.Clear();
                dashFrom = dashTo = null;
                stuckAt = null;
                lureAt = null;
                eatLure = null;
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
        zoneDir = DirectionTo(target, attack);
    }

    /// <summary>The member doing this attack: a named one, a random one, or none (all together).</summary>
    private MemberDef? PickLead(AttackDef attack)
    {
        if (attack.Lead == null || Def.Members.Count == 0)
            return null;
        if (string.Equals(attack.Lead, "random", StringComparison.OrdinalIgnoreCase))
            return Def.Members[random.Next(Def.Members.Count)];
        return Def.Members.FirstOrDefault(m => string.Equals(m.Id, attack.Lead, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The tile a self-centred zone starts from: the boss, or the member doing the attack.</summary>
    private Point SelfTile()
    {
        Point t = TileOf(BossRenderer.Ground(Monster) - new Vector2(0, 8));
        if (lead != null)
            t.X += (int)Math.Round(lead.Offset);
        return t;
    }

    /// <summary>Blinks to a random open spot about this far from where the fight began (the twins' swap).</summary>
    private void TeleportAway(AttackDef attack)
    {
        Vector2 from = Monster.Position;
        for (int i = 0; i < 24; i++)
        {
            double angle = random.NextDouble() * Math.PI * 2;
            Vector2 to = home + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * (float)(attack.Teleport * Tile);
            Vector2 tile = new((int)(to.X / Tile), (int)(to.Y / Tile));
            if (Vector2.Distance(to, from) < 2 * Tile || !Location.isTileOnMap(tile) || !Location.CanSpawnCharacterHere(tile))
                continue;
            Monster.Position = tile * Tile;
            Location.playSound("wand");
            if (Art is { } art && art.Attacks.TryGetValue(attack.Id, out var aa) && aa.Impact != null)
                arts.Broadcast(Location, art, aa.Impact, BossRenderer.Ground(Monster));
            return;
        }
    }

    private void Strike(AttackDef attack)
    {
        var tiles = ZoneTiles(attack).ToList();
        // A charge stops at the first tree in its lane: hiding behind the tree is safe.
        stuckAt = attack.Dash && Def.World != null && zoneCenters.Count > 0 && !Parts.GroupBroken("antlers") ? FirstObstacle(attack) : null;
        if (stuckAt is { } blocker)
        {
            int stop = Along(blocker);
            tiles.RemoveAll(t => Along(t) >= stop);
        }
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
        bool slows = attack.SlowMs > 0 && Brain.Phase >= attack.SlowFromPhase;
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
            if (slows)
                PlayerEffects.Slow(f, attack.SlowMs);
        }

        if (Art is { } fxArt && fxArt.Attacks.TryGetValue(attack.Id, out var fx))
        {
            if (slows && fx.Splash != null && tiles.Count > 0)
            {
                Location.playSound("dropItemInWater");
                for (int i = 0; i < 4; i++)
                {
                    var t = tiles[random.Next(tiles.Count)];
                    arts.Broadcast(Location, fxArt, fx.Splash, new Vector2(t.X * Tile + 32, t.Y * Tile + 48));
                }
            }
            if (fx.Sweep != null)
            {
                // Authored facing down; turned to the way he faces.
                var (sx, sy) = Dir(zoneDir);
                float turn = zoneDir switch { 0 => MathF.PI, 1 => -MathF.PI / 2, 3 => MathF.PI / 2, _ => 0 };
                arts.Broadcast(Location, fxArt, fx.Sweep, BossRenderer.Ground(Monster) + new Vector2(sx, sy) * Tile, rotation: turn);
                Location.playSound("swordswipe");
            }
        }

        if (Art is { } a && a.Attacks.TryGetValue(attack.Id, out var castArt) && castArt.Cast != null)
            CastEffect(a, castArt.Cast, attack);

        if (Art is { } ta && ta.Attacks.TryGetValue(attack.Id, out var tileArt) && tileArt.StrikeTiles != null)
            foreach (var t in tiles.Distinct().Take(60))
                arts.Broadcast(Location, ta, tileArt.StrikeTiles, new Vector2(t.X * Tile + 32, t.Y * Tile + 48));

        if (attack.Teleport > 0)
            TeleportAway(attack);

        if (attack.Dash && zoneCenters.Count > 0)
        {
            // Thunders down the lane: from where he stands to the far end, over the strike beat. A tree, stump or
            // boulder in the lane stops him short, antlers first.
            var (dx, dy) = Dir(zoneDir);
            int length = attack.Zone.Length;
            if (stuckAt is { } hit)
                length = Math.Max(0, Along(hit) - 2);
            if (Def.World == null)
                length = OpenRun(dx, dy, length); // mine bosses stop at the wall
            dashFrom = Monster.Position;
            dashTo = Clamp(Monster.Position + new Vector2(dx, dy) * length * Tile);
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
            dashFrom = dashTo = null;
            if (stuckAt is { } tree)
            {
                // Antlers jammed in a tree: the big opening.
                stuckAt = null;
                zoneCenters.Clear();
                Location.playSound("treethud");
                if (Art is { StuckEffect: { } leaves } treeArt)
                    arts.Broadcast(Location, treeArt, leaves, new Vector2(tree.X * Tile + 32, tree.Y * Tile - 32));
                Brain.Hold(Holds.StuckTree, 4000, 1.5);
                Game1.addHUDMessage(new HUDMessage($"{ShortName}'s antlers are stuck in the tree!") { noIcon = true });
                return;
            }
            if (Art is { } a && a.Attacks.TryGetValue(attack.Id, out var aa2) && aa2.Impact != null)
                arts.Broadcast(Location, a, aa2.Impact, BossRenderer.Ground(Monster), flip: zoneDir == 3);
            Location.playSound("hammer");
        }
    }

    /// <summary>"Bartholomew" for "Bartholomew, the Unreasonably Large Moose".</summary>
    private string ShortName => Def.Name.Split(',')[0];

    /// <summary>The nearest tree, stump, log or boulder in a dash's lane, at least two tiles ahead.</summary>
    private Point? FirstObstacle(AttackDef attack)
    {
        Point? best = null;
        int bestAlong = int.MaxValue;
        foreach (var t in ZoneTiles(attack))
        {
            int along = Along(t);
            if (along >= 2 && along < bestAlong && IsObstacle(t))
            {
                best = t;
                bestAlong = along;
            }
        }
        return best;
    }

    /// <summary>How many tiles a dash can go before it would run into a wall, rock or the map edge.</summary>
    private int OpenRun(int dx, int dy, int length)
    {
        Point from = Monster.TilePoint;
        for (int i = 1; i <= length; i++)
        {
            var tile = new Vector2(from.X + dx * i, from.Y + dy * i);
            if (!Location.isTileOnMap(tile) || Location.IsTileBlockedBy(tile, CollisionMask.All & ~CollisionMask.Characters & ~CollisionMask.Farmers))
                return i - 1;
        }
        return length;
    }

    /// <summary>Tiles from the boss to <paramref name="t"/> along the way he faces.</summary>
    private int Along(Point t)
    {
        Point from = zoneCenters.Count > 0 ? zoneCenters[0] : Monster.TilePoint;
        var (dx, dy) = Dir(zoneDir);
        return (t.X - from.X) * dx + (t.Y - from.Y) * dy;
    }

    private bool IsObstacle(Point t)
    {
        Vector2 v = new(t.X, t.Y);
        if (Location.terrainFeatures.TryGetValue(v, out var tf) && tf is Tree { growthStage.Value: >= Tree.treeStage } or FruitTree { growthStage.Value: >= 4 })
            return true;
        return Location.resourceClumps.Any(c => c.occupiesTile(t.X, t.Y));
    }

    /// <summary>Mud patches around the boss as an attack's zone locks.</summary>
    private void LeavePatches(AttackDef attack)
    {
        Point c = Monster.TilePoint;
        for (int i = 0; i < attack.Patches; i++)
        {
            double angle = (i + random.NextDouble() * 0.6) / attack.Patches * Math.PI * 2;
            int r = 4 + random.Next(3);
            var tile = new Point(c.X + (int)Math.Round(Math.Cos(angle) * r), c.Y + (int)Math.Round(Math.Sin(angle) * r));
            marks.Add(("mud", tile, clockMs + attack.PatchMs));
        }
        marksDirty = true;
    }

    /// <summary>Mud slows anyone standing in it; expired patches go.</summary>
    private void UpdateMarks()
    {
        if (marks.RemoveAll(m => m.Until > 0 && clockMs >= m.Until) > 0)
            marksDirty = true;
        foreach (var (kind, tile, _) in marks)
        {
            if (kind != "mud")
                continue;
            foreach (Farmer f in Location.farmers)
                if (f.TilePoint == tile)
                    PlayerEffects.Slow(f, 1500);
        }
    }

    /// <summary>A player put a Snare or a Smelly Lure down near this boss.</summary>
    public void PlaceKit(string kind, Point tile)
    {
        marks.RemoveAll(m => m.Kind == kind && m.Tile == tile);
        marks.Add((kind, tile, 0));
        marksDirty = true;
        Location.playSound(kind == "snare" ? "axe" : "slimeHit");
        Write(force: true);
    }

    /// <summary>Walking over a snare holds the boss for 3 s, once per act.</summary>
    private void CheckSnare()
    {
        if (Def.World == null || snarePhase == Brain.Phase || !(Brain.CanMove || Brain.State == BossState.Held && Brain.HeldKind == Holds.LureWalk))
            return;
        Point feet = TileOf(BossRenderer.Ground(Monster) - new Vector2(0, 8));
        double reach = Math.Max(1, Def.HitWidth / 2);
        int i = marks.FindIndex(m => m.Kind == "snare" && Math.Abs(m.Tile.X - feet.X) <= reach && Math.Abs(m.Tile.Y - feet.Y) <= 1);
        if (i < 0)
            return;
        var snare = marks[i];
        marks.RemoveAt(i);
        marksDirty = true;
        snarePhase = Brain.Phase;
        lureAt = null;
        eatLure = null;
        if (!Brain.Hold(Holds.Snare, SnareMs))
            return;
        Location.playSound("clank");
        if (arts.Shared is { } shared && shared.Strips.ContainsKey("snare-snap"))
            arts.Broadcast(Location, shared, "snare-snap", new Vector2(snare.Tile.X * Tile + 32, snare.Tile.Y * Tile + 48));
        Game1.addHUDMessage(new HUDMessage($"{ShortName} is caught in the snare!") { noIcon = true });
    }

    private static Point TileOf(Vector2 world) => new((int)(world.X / Tile), (int)(world.Y / Tile));

    /// <summary>
    /// Lures: once per act, a free boss that notices fruit (or a Smelly Lure) on the ground sniffs, walks over and eats
    /// it, open the whole time.
    /// </summary>
    private void UpdateLure(int elapsedMs)
    {
        var lure = Def.Lure;
        if (lure == null)
            return;
        if (Brain.State == BossState.Held && lureAt is { } spot)
        {
            Vector2 ground = BossRenderer.Ground(Monster);
            if (Brain.HeldKind == Holds.LureWalk)
            {
                Vector2 d = spot - ground;
                if (d.Length() <= Tile * 1.5f)
                {
                    eatLure?.Invoke();
                    eatLure = null;
                    Brain.Hold(Holds.Eat, lure.EatMs, lure.DamageTaken);
                    Location.playSound("eat");
                    nextCrunch = clockMs + 300;
                }
                else
                {
                    d.Normalize();
                    Monster.FacingDirection = zoneDir = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X > 0 ? 1 : 3) : (d.Y > 0 ? 2 : 0);
                    Monster.Position = Clamp(Monster.Position + d * (float)(Def.MoveSpeed * 1.3 * elapsedMs / 16.0));
                }
            }
            else if (Brain.HeldKind == Holds.Eat && clockMs >= nextCrunch)
            {
                nextCrunch = clockMs + 700;
                if (Art is { EatEffect: { } crunch } art)
                {
                    var (dx, dy) = Dir(zoneDir);
                    arts.Broadcast(Location, art, crunch, ground + new Vector2(dx * 1.5f, dy * 0.5f) * Tile);
                }
            }
            return;
        }
        if (Brain.State != BossState.Idle || lurePhase == Brain.Phase || clockMs < nextLureCheck)
            return;
        nextLureCheck = clockMs + 500;
        if (!FindLure(lure, out Vector2 at, out Action consume))
            return;
        if (!Brain.Hold(Holds.Sniff, lure.SniffMs, lure.DamageTaken))
            return;
        lurePhase = Brain.Phase;
        lureAt = at;
        eatLure = consume;
        Vector2 toward = at - BossRenderer.Ground(Monster);
        Monster.FacingDirection = zoneDir = Math.Abs(toward.X) > Math.Abs(toward.Y) ? (toward.X > 0 ? 1 : 3) : (toward.Y > 0 ? 2 : 0);
        Location.playSound("cow");
        Game1.addHUDMessage(new HUDMessage($"{ShortName} smells something tasty...") { noIcon = true });
    }

    private bool FindLure(Core.Bosses.LureDef lure, out Vector2 at, out Action consume)
    {
        Vector2 me = BossRenderer.Ground(Monster);
        float range = (float)(lure.RangeTiles * Tile);
        foreach (var (kind, tile, until) in marks)
        {
            Vector2 p = new(tile.X * Tile + 32, tile.Y * Tile + 48);
            if (kind == "lure" && Vector2.Distance(p, me) <= range)
            {
                var mark = (kind, tile, until);
                at = p;
                consume = () => { marks.Remove(mark); marksDirty = true; };
                return true;
            }
        }
        foreach (var d in Location.debris)
        {
            if (d.item is not StardewValley.Object o || d.Chunks.Count == 0)
                continue;
            if (!lure.Categories.Contains(o.Category) && !lure.Items.Contains(o.QualifiedItemId))
                continue;
            Vector2 p = d.Chunks[0].position.Value + new Vector2(32, 32);
            if (Vector2.Distance(p, me) > range)
                continue;
            var debris = d;
            at = p;
            consume = () => Location.debris.Remove(debris);
            return true;
        }
        at = Vector2.Zero;
        consume = () => { };
        return false;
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

    private int DirectionTo(Farmer target, AttackDef? attack = null)
    {
        Vector2 d = target.getStandingPosition() - Monster.getStandingPosition();
        if (attack?.Axis == "Vertical")
            return d.Y > 0 ? 2 : 0;
        if (attack?.Axis == "Horizontal")
            return d.X > 0 ? 1 : 3;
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
        data[Ids.KeyHeld] = Brain.State == BossState.Held ? Brain.HeldKind : "";
        data[Ids.KeyLead] = lead?.Id ?? "";
        data[Ids.KeyHeldMs] = Brain.HeldMs.ToString();
        if (marksDirty || force)
        {
            marksDirty = false;
            data[Ids.KeyMarks] = string.Join(";", marks.Select(m => $"{m.Kind},{m.Tile.X},{m.Tile.Y}"));
        }
    }

    private static Color ParseTint(string rgb)
    {
        var p = rgb.Split(',').Select(s => int.TryParse(s.Trim(), out int v) ? v : 255).ToArray();
        return p.Length >= 3 ? new Color(p[0], p[1], p[2]) : Color.White;
    }
}
