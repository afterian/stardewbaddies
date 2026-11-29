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
internal sealed partial class BossController
{
    private const int Tile = Game1.tileSize;

    private readonly IMonitor monitor;
    private readonly ArtRegistry arts;
    private readonly Random random;
    private readonly List<GreenSlime> adds = new();
    private bool moving;
    private readonly List<Point> zoneCenters = new();
    private int zoneDir = 2;
    /// <summary>Where the phase-change adds will appear when the roar ends (marked on the ground until then).</summary>
    private readonly List<Point> addSpots = new();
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

    /// <summary>Hits from friends that free a grabbed player.</summary>
    private const int FreeHits = 3;

    /// <summary>Zone tiles that are safe this attack (behind a rock, in a safe ring).</summary>
    private readonly HashSet<Point> zoneSkip = new();
    private readonly TideClock? tide;
    private Farmer? grabbed;
    private int grabUntil, grabHits;
    private Vector2 grabAt;
    private long riderId;
    private string flinchPart = "";
    private readonly List<GreenSlime> decoys = new();
    private int decoysUntil;

    /// <summary>The boss's meter (the Foreman's dam), where it stands, and the helpers carrying to it.</summary>
    private readonly WorldMeter? meter;
    private readonly Point meterTile;
    private readonly List<GreenSlime> carriers = new();
    private int nextCarrierAt = -1, nextWaterCheck;
    private bool carriersAnnounced;

    /// <summary>Hide and seek: the real bush, the decoy bushes, the leap to come out with, and the shuffle clock.</summary>
    private Point? realBush;
    private readonly List<Point> fakeBushes = new();
    private string? leapAttack;
    private bool shuffling, squirrelSeen;
    private int nextShuffle, nextZzz;

    /// <summary>Fame: the next attack is empowered (Main Character); hits so far on an interruptible attack; the cut-out.</summary>
    private bool empowered;
    private int interruptHits, nextGlow, nextCheer;
    private Point? sidekick;
    private bool fanBonkSeen;

    /// <summary>A part being dug back up (the held boulder), and parts that have ever broken.</summary>
    private string? digPart;
    private readonly HashSet<string> everBroken = new(StringComparer.OrdinalIgnoreCase);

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
        if (def.Tide != null)
        {
            tide = new TideClock(def.Tide);
            Brain.Conditions.Add("high-tide");
        }
        if (def.Meter is { } meterDef)
        {
            meter = new WorldMeter(meterDef);
            meterTile = new Point((int)tile.X + meterDef.OffsetX, (int)tile.Y + meterDef.OffsetY);
        }

        int players = Math.Max(1, location.farmers.Count);
        int health = difficulty.ScaleHealth(def.Health, players);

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
        SetUpPartner(tile, players);
        if (def.Weather != null)
            weather = new WeatherClock(def.Weather);
        Write(force: true);
    }

    /// <summary>Damage multiplier for a hit landing now (0 = invulnerable).</summary>
    public double DamageTakenMultiplier
    {
        get
        {
            if (InAir || engineDown)
                return 0; // up in the air or underground (or broken down): nothing to hit
            double m = Brain.DamageTakenMultiplier;
            if (SunOut)
                m *= Def.Weather!.SunDamageTaken; // overheating
            // High tide: the body is out of reach. Full damage only while it's open (a tentacle down after an attack).
            bool open = Brain.State is BossState.Held or BossState.Staggered || Brain.Beat == Beat.Recovery;
            if (tide is { IsLow: false } && !open)
                m *= Def.Tide!.HighDamageTaken;
            return m;
        }
    }

    /// <summary>A ring round the boss with a safe middle (the ice ring): standing next to it mustn't hurt.</summary>
    private bool SafeCentre => Brain.State == BossState.Attacking && Brain.Current is { Zone: { Shape: Core.Zones.ZoneShape.Ring, OnSelf: true, InnerRadius: > 0 } }
        && Brain.Beat < Beat.Recovery;

    /// <summary>Up in the air or underground: swings at the empty spot don't even clank.</summary>
    public bool Untouchable => InAir || engineDown;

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

    public void OnHit(Farmer? who = null)
    {
        if (grabbed != null && who != null && who != grabbed && ++grabHits >= FreeHits)
            ReleaseGrab(freedBy: who);
        if (Brain.State == BossState.Held && Brain.HeldKind == Holds.Hiding)
        {
            // Found him: he tumbles out of his bush, open.
            EndHiding(leap: false);
            Brain.Hold(Holds.Flushed, Def.StaggerMs, Def.StaggerDamageTaken);
            Location.playSound("leafrustle");
            Game1.addHUDMessage(new HUDMessage($"Found him! {ShortName} tumbles out of the bush.") { noIcon = true });
            Write(force: true);
            return;
        }
        if (Def.NapWakeAttack != null && Brain.State == BossState.Held && Brain.HeldKind == Holds.Rest && Brain.Elapsed >= Def.NapWakeMs)
        {
            Brain.Release();
            Brain.Queue(Def.NapWakeAttack);
            Game1.addHUDMessage(new HUDMessage($"You woke {ShortName} up. He's grumpy...") { noIcon = true });
        }
        if (Brain.State == BossState.Attacking && Brain.Current is { InterruptHits: > 0 } talk && Brain.Beat < Beat.Strike && ++interruptHits >= talk.InterruptHits)
            Interrupt(talk);
        bool held = Brain.State == BossState.Held;
        var broke = Parts.Hit(held ? Brain.HeldKind : Brain.Current?.Id, held || Brain.Beat == Beat.Recovery);
        Brain.OnHit(1);
        if (broke != null)
        {
            if (Art is { RiderPart: { } rider } && rider == broke.Id && who != null)
                riderId = who.UniqueMultiplayerID;
            BreakPart(broke);
        }
        Write(force: true);
    }

    /// <summary>Hit enough mid-speech: the attack is off, he loses fame, and he may trip over his cape.</summary>
    private void Interrupt(AttackDef talk)
    {
        interruptHits = 0;
        ClearZones();
        Location.playSound("cancel");
        if (talk.InterruptLoss > 0)
            AddMeter(-talk.InterruptLoss);
        if (Brain.State == BossState.Held)
            return; // the meter emptied: an identity crisis took over
        if (talk.InterruptHold != null && (talk.InterruptNeedsPart == null || !Parts.GroupBroken(talk.InterruptNeedsPart)))
        {
            Brain.Hold(talk.InterruptHold, talk.InterruptHoldMs, 1.5);
            Game1.addHUDMessage(new HUDMessage($"Interrupted! {ShortName} trips over his cape.") { noIcon = true });
        }
        else
        {
            Brain.Flinch(900);
            flinchPart = "";
            Monster.modData[Ids.KeyFlinchMs] = "900";
            Game1.addHUDMessage(new HUDMessage($"Interrupted! {ShortName} loses his place.") { noIcon = true });
        }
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
        ClearZones();
        everBroken.Add(part.Id);
        if (part.MeterLoss > 0)
            AddMeter(-part.MeterLoss);
        if (part.RegrowMs > 0)
            digPart = part.Id;
        Brain.Flinch(part.FlinchMs);
        flinchPart = part.Id;
        Monster.modData[Ids.KeyFlinchMs] = part.FlinchMs.ToString();
        Game1.addHUDMessage(new HUDMessage(BreakMessage(part)) { noIcon = true });
    }

    private string BreakMessage(PartDef part) => part.Group switch
    {
        "antlers" when Parts.GroupBroken("antlers") => $"{Def.Name}'s antlers are broken!",
        "sea-star" => $"The sea star is free! It hops onto your head. {ShortName} looks confused.",
        "eyes" when Parts.GroupBroken("eyes") => $"All of {ShortName}'s eyes are shut. It looks very sleepy.",
        "eyes" => $"You closed one of {ShortName}'s eyes for good.",
        "tentacles" => $"A tentacle slinks back into the sea.",
        "big-eye" => $"{ShortName}'s big eye squeezes shut. No more gaze beam!",
        _ => $"You broke {Def.Name}'s {part.Id.Replace('-', ' ')}!",
    };

    public void Update(int elapsedMs)
    {
        if (Finished)
            return;

        CheckAdds();
        UpdateDecoys();
        CheckPartnerAlive();
        if (Monster.Health <= 0 || !Location.characters.Contains(Monster))
        {
            if (grabbed != null)
                ReleaseGrab(null);
            RemoveDecoys();
            RemoveCarriers();
            RemovePartner();
            Brain.Kill();
            if (!engineDown && Art is { } art && art.States.TryGetValue("Dead", out string? death))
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
        double health = CombinedHealth();
        UpdateWeather(elapsedMs);
        foreach (var ev in Brain.Step(elapsedMs, target == null ? 999 : distance, health))
            Handle(ev, target);

        UpdateTide(elapsedMs);
        UpdateMarks();
        UpdateLure(elapsedMs);
        UpdateMeter(elapsedMs);
        UpdateHiding();
        CheckSnare();
        UpdateGrab();
        UpdatePartner(elapsedMs);

        if (Brain.ZoneTracking && target != null)
            AimZones(Brain.Current!, target, keepSpread: true);

        UpdateDash();
        // Touching a boss never hurts: every hit comes from an attack marked on the ground.
        Monster.DamageToFarmer = 0;

        bool wasMoving = moving;
        double reach = Def.HitWidth > 0 ? Def.HitWidth / 2 + 0.5 : 1.5;
        if (Brain.State == BossState.Held && Brain.HeldKind == Holds.LureWalk)
            moving = true; // UpdateLure walks him
        else
            moving = !engineDown && Brain.CanMove && target != null && distance > reach && MoveToward(target, elapsedMs);

        Write(force: moving != wasMoving);
    }

    /// <summary>The belly-flop's airborne part: the body leaves its spot and lands on the zone.</summary>
    private Core.Art.ArtDef? Art => arts.For(Def.Id);

    private bool InAir => !partnerLed && Brain.State == BossState.Attacking && Brain.Current?.Zone.Tracks == true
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
                int lastDir = zoneDir;
                ClearZones();
                lead = PickLead(ev.Attack!);
                partnerLed = partner != null && !partnerDown && (engineDown || string.Equals(ev.Attack!.Lead, Def.Partner!.Id, StringComparison.OrdinalIgnoreCase));
                interruptHits = 0;
                if (ev.Attack!.Announce != null)
                    Game1.addHUDMessage(new HUDMessage(string.Format(ev.Attack.Announce, ShortName, Def.Partner?.Name ?? ShortName)) { noIcon = true });
                if (ev.Attack!.Lines.Count > 0)
                    Game1.addHUDMessage(new HUDMessage($"{ShortName}: \"{ev.Attack.Lines[random.Next(ev.Attack.Lines.Count)]}\"") { noIcon = true });
                if (ev.Attack!.Zone.OnSelf || target == null)
                {
                    if (ev.Attack.Turn is { } turn)
                        zoneDir = (lastDir + turn) % 4;
                    else if (ev.Attack.AimRandom)
                        zoneDir = random.Next(4);
                    else if (target != null)
                        zoneDir = DirectionTo(target, ev.Attack);
                    if (target != null && !ev.Attack.AimRandom && ev.Attack.Turn == null)
                    {
                        if (partnerLed)
                            partner!.FacingDirection = zoneDir;
                        else
                            Monster.FacingDirection = zoneDir;
                    }
                    zoneCenters.Add(SelfTile());
                }
                else
                    AimZones(ev.Attack, target, keepSpread: false);
                if (ev.Attack.Chain)
                    ChainZones();
                if (ev.Attack.Rocks > 0)
                    RaiseRocks(ev.Attack);
                if (ev.Attack.SafeSpots > 0)
                    PlaceSafeSpots(ev.Attack);
                if (ev.Attack.Zone.Shape == Core.Zones.ZoneShape.Lanes)
                {
                    ShieldLanes(ev.Attack);
                    if (ev.Attack.OneGap)
                        LeaveOneGap(ev.Attack);
                }
                if (meter != null && ev.Attack.Id == Def.Meter!.FullAttack)
                    Game1.addHUDMessage(new HUDMessage($"{ShortName} blows his whistle. The dam glows... get to high ground!") { noIcon = true });
                if (ev.Attack.Gaze)
                {
                    Location.playSound("crystal", null, ev.Attack.GazeFromBehind ? 1800 : 1200);
                    if (ev.Attack.FollowUpOnly)
                        Game1.addHUDMessage(new HUDMessage($"Again! Turn round!") { noIcon = true });
                    else
                        Game1.addHUDMessage(new HUDMessage($"{ShortName}'s eyes glow... look away!") { noIcon = true });
                }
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
                if (ev.Attack.Pull > 0)
                    StartPull(ev.Attack);
                if (ev.Attack.Dive)
                    Location.playSound("dropItemInWater");
                break;

            case BrainEventKind.Strike:
                Strike(ev.Attack!);
                ReleaseAdds();
                break;

            case BrainEventKind.AttackEnded:
                ReleaseAdds();
                ClearZones();
                lead = null;
                partnerLed = false;
                if (grabbed != null)
                    ReleaseGrab(null);
                break;

            case BrainEventKind.HoldEnded when ev.HoldKind == Holds.Sniff && lureAt != null && Def.Lure is { Walk: true }:
                Brain.Hold(Holds.LureWalk, 5000, Def.Lure?.DamageTaken ?? 1);
                break;

            case BrainEventKind.HoldEnded when ev.HoldKind == Holds.Sniff && lureAt != null && Def.Lure is { Walk: false } reach:
                // A tentacle reaches out and grabs it where it lies, and stays put while it eats.
                eatLure?.Invoke();
                eatLure = null;
                Brain.Hold(Holds.Eat, reach.EatMs, reach.DamageTaken);
                Location.playSound("slosh");
                nextCrunch = clockMs;
                break;

            case BrainEventKind.HoldEnded when ev.HoldKind == Holds.Hiding:
                EndHiding(leap: true);
                break;

            case BrainEventKind.HoldEnded when ev.HoldKind == Holds.Dig && digPart != null:
                Parts.Restore(digPart);
                digPart = null;
                Location.playSound("hammer");
                break;

            case BrainEventKind.FlinchEnded when digPart != null && Def.Parts.FirstOrDefault(p => p.Id == digPart) is { } regrow:
                Brain.Hold(Holds.Dig, regrow.RegrowMs, 1.25);
                Game1.addHUDMessage(new HUDMessage($"{ShortName} digs for a new {regrow.Id.Replace('-', ' ')}. Free hits!") { noIcon = true });
                break;

            case BrainEventKind.HoldEnded:
                lureAt = null;
                eatLure = null;
                break;

            case BrainEventKind.PhaseStarted:
                Location.playSound("slimeHit");
                string message = Def.Phases[ev.Phase - 1].Message;
                Game1.addHUDMessage(new HUDMessage(string.IsNullOrWhiteSpace(message) ? $"{Def.Name} is furious!" : string.Format(message, ShortName)) { noIcon = true });
                WarnAdds(Def.Phases[ev.Phase - 1].Adds);
                break;

            case BrainEventKind.Staggered:
                ClearZones();
                if (grabbed != null)
                    ReleaseGrab(null);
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
        if (attack.Zone.Away > 0 && !keepSpread)
        {
            double a = random.NextDouble() * Math.PI * 2;
            center = new Point(center.X + (int)Math.Round(Math.Cos(a) * attack.Zone.Away), center.Y + (int)Math.Round(Math.Sin(a) * attack.Zone.Away));
            Vector2 c = Clamp(new Vector2(center.X, center.Y) * Tile);
            center = new Point((int)(c.X / Tile), (int)(c.Y / Tile));
        }
        if (!keepSpread || zoneCenters.Count == 0)
        {
            zoneCenters.Clear();
            zoneCenters.Add(center);
            // Rays lose one per broken part; copies (bursts) do too, down to one.
            int count = attack.Zone.Shape == Core.Zones.ZoneShape.Rays ? attack.Zone.Count : Math.Max(1, attack.Zone.Count - Fewer(attack));
            for (int i = 1; i < count; i++)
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
        if (partnerLed && partner != null)
            return partner.TilePoint;
        Point t = Monster.TilePoint;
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
        if (attack.Gaze)
        {
            GazeStrike(attack);
            return;
        }
        var tiles = ZoneTiles(attack).ToList();
        // A charge stops at the first tree in its lane: hiding behind the tree is safe.
        stuckAt = attack.Dash && attack.StopsAtTrees && zoneCenters.Count > 0 && !Parts.GroupBroken("antlers") ? FirstObstacle(attack) : null;
        if (stuckAt is { } blocker)
        {
            int stop = Along(blocker);
            tiles.RemoveAll(t => Along(t) >= stop);
        }
        if (!attack.Dash && Art is { } art && art.Attacks.TryGetValue(attack.Id, out var attackArt) && attackArt.Impact != null)
        {
            float turn = attackArt.ImpactTurns ? (float)(Core.Zones.ZoneDef.DirAngle(zoneDir) * Math.PI / 180) : 0;
            if (attack.MoveToZone)
                arts.Broadcast(Location, art, attackArt.Impact, BossRenderer.Ground(Monster)); // where it was
            foreach (var c in zoneCenters)
                arts.Broadcast(Location, art, attackArt.Impact, new Vector2(c.X * Tile + 32, c.Y * Tile + 48), rotation: turn);
        }
        bool hasArt = Art != null;

        if ((attack.Zone.Tracks || attack.MoveToZone) && zoneCenters.Count > 0)
        {
            // Belly-flop lands on the locked spot; a dive surfaces there; a blink reappears there.
            if (partnerLed && partner != null)
                partner.Position = Clamp(new Vector2(zoneCenters[0].X * Tile, zoneCenters[0].Y * Tile));
            else
                Monster.Position = Clamp(new Vector2(zoneCenters[0].X * Tile, zoneCenters[0].Y * Tile));
            Location.playSound(attack.Dive ? "waterSlosh" : attack.MoveToZone ? "wand" : "slimedead");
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
        bool big = empowered && attack.Damage > 0 && Brain.State == BossState.Attacking;
        if (big)
            scale *= Def.Meter?.EmpowerDamage ?? 1.5;
        int damage = Difficulty.ScaleDamage((int)Math.Round(attack.Damage * scale));
        int playersHit = 0;
        bool slows = attack.SlowMs > 0 && Brain.Phase >= attack.SlowFromPhase;
        foreach (Farmer f in Location.farmers)
        {
            Rectangle box = f.GetBoundingBox();
            bool inside = tiles.Any(t => box.Intersects(new Rectangle(t.X * Tile, t.Y * Tile, Tile, Tile)));
            if (!inside)
                continue;
            if (damage > 0)
            {
                f.takeDamage(damage, false, Monster);
                playersHit++;
            }
            if (attack.Grab && grabbed == null)
                StartGrab(f, attack);
            else if (attack.Knockback > 0 || damage <= 0)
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

        if (attack.Decoys > 0)
            SpawnDecoys(attack);

        if (attack.LeavesMark != null || attack.Dries)
            WeatherMarks(attack, tiles);

        if (big)
        {
            empowered = false;
            meter?.Reset();
        }
        if (meter != null && Def.Meter!.HitGain > 0 && playersHit > 0)
            AddMeter(Def.Meter.HitGain * playersHit);
        if (meter != null && attack.MeterGain > 0)
            AddMeter(attack.MeterGain);
        if (attack.Sidekick)
        {
            var (kx, ky) = Dir(zoneDir);
            Vector2 at = Clamp((Monster.Position / Tile + new Vector2(-ky, kx) * 2) * Tile);
            sidekick = new Point((int)(at.X / Tile), (int)(at.Y / Tile));
            marks.RemoveAll(m => m.Kind == "sidekick");
            marks.Add(("sidekick", sidekick.Value, 0));
            marksDirty = true;
            Location.playSound("woodyStep");
        }

        if (attack.HideBushes > 0)
            Hide(attack);

        if (attack.Cover && zoneCenters.Count > 0)
            LeaveCover(attack);

        if (attack.WallMs > 0)
        {
            foreach (var t in tiles)
                marks.Add(("wall", t, clockMs + attack.WallMs));
            marksDirty = true;
            Location.playSound("woodyStep");
        }

        if (meter != null && attack.Id == Def.Meter!.FullAttack)
        {
            meter.Reset();
            Game1.addHUDMessage(new HUDMessage($"The dam bursts! {ShortName} will have to start again.") { noIcon = true });
        }

        if (attack.Fells && meter != null && ZoneTilesAll(attack).Any(OnMeter))
        {
            // His own tree lands on his dam.
            var md = Def.Meter!;
            meter.Add(-md.SmashLoss);
            Location.playSound("treethud");
            if (Art is { MeterSmash: { } smash } smashArt)
                arts.Broadcast(Location, smashArt, smash, MeterCenter + new Vector2(0, 16));
            Game1.addHUDMessage(new HUDMessage($"The tree smashed the dam! {ShortName} sulks.") { noIcon = true });
            Brain.Hold(Holds.Sulk, md.SulkMs, md.SulkDamageTaken);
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
                    arts.Broadcast(Location, art, crunch, lure.Walk ? ground + new Vector2(dx * 1.5f, dy * 0.5f) * Tile : spot);
                    if (!lure.Walk)
                        nextCrunch = clockMs + (art.Strips.TryGetValue(crunch, out var st) ? Math.Max(400, st.DurationMs) : 700);
                }
            }
            return;
        }
        bool hiding = Brain.State == BossState.Held && Brain.HeldKind == Holds.Hiding;
        if (Brain.State != BossState.Idle && !hiding || lurePhase == Brain.Phase || clockMs < nextLureCheck)
            return;
        nextLureCheck = clockMs + 500;
        if (!FindLure(lure, out Vector2 at, out Action consume))
            return;
        if (!Brain.Hold(Holds.Sniff, lure.SniffMs, lure.DamageTaken))
            return;
        if (hiding)
            EndHiding(leap: false); // out he comes, sheepish
        lurePhase = Brain.Phase;
        lureAt = at;
        eatLure = meter != null && lure.MeterGain > 0 ? () => { consume(); AddMeter(lure.MeterGain); } : consume;
        Vector2 toward = at - BossRenderer.Ground(Monster);
        Monster.FacingDirection = zoneDir = Math.Abs(toward.X) > Math.Abs(toward.Y) ? (toward.X > 0 ? 1 : 3) : (toward.Y > 0 ? 2 : 0);
        Location.playSound("cow");
        Game1.addHUDMessage(new HUDMessage(string.Format(lure.Message, ShortName)) { noIcon = true });
    }

    private bool FindLure(Core.Bosses.LureDef lure, out Vector2 at, out Action consume)
    {
        Vector2 me = BossRenderer.Ground(Monster);
        float range = (float)(lure.RangeTiles * Tile);
        if (lure.Held)
        {
            foreach (Farmer f in Location.farmers)
                if (f.ActiveObject is { } held && lure.Items.Contains(held.QualifiedItemId) && Vector2.Distance(f.getStandingPosition(), me) <= range)
                {
                    at = f.getStandingPosition();
                    consume = () => { };
                    return true;
                }
            at = Vector2.Zero;
            consume = () => { };
            return false;
        }
        foreach (var (kind, tile, until) in lure.KitLure ? marks : Enumerable.Empty<(string, Point, int)>())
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

    /// <summary>Drops the zones, the safe tiles and whatever marked them (rocks, safe rings).</summary>
    private void ClearZones()
    {
        zoneCenters.Clear();
        dashFrom = dashTo = null;
        stuckAt = null;
        zoneSkip.Clear();
        if (marks.RemoveAll(m => m.Kind is "rock" or "rock-v" or "safe") > 0)
            marksDirty = true;
    }

    /// <summary>Tiles across the boss's facing, from the zone centre (left/right of the lane).</summary>
    private int Across(Point t)
    {
        Point from = zoneCenters.Count > 0 ? zoneCenters[0] : Monster.TilePoint;
        return zoneDir is 0 or 2 ? t.X - from.X : t.Y - from.Y;
    }

    /// <summary>The gaze beam's rocks: each blocks two columns of the lane, and everything behind it is safe.</summary>
    private void RaiseRocks(AttackDef attack)
    {
        if (zoneCenters.Count == 0)
            return;
        var all = attack.Zone.Tiles(zoneDir).Select(o => new Point(zoneCenters[0].X + o.X, zoneCenters[0].Y + o.Y)).ToList();
        int length = Math.Max(4, attack.Zone.Length + attack.Zone.Offset);
        int half = attack.Zone.Width / 2;
        var (dx, dy) = Dir(zoneDir);
        for (int i = 0; i < attack.Rocks; i++)
        {
            int along = 3 + i * Math.Max(1, (length - 4) / attack.Rocks) + random.Next(2);
            int a = random.Next(-half, Math.Max(-half, half - 1) + 1);
            // The corner tile with the lower across value: rocks sit between two columns.
            Point corner = zoneDir is 0 or 2
                ? new Point(zoneCenters[0].X + a, zoneCenters[0].Y + dy * along)
                : new Point(zoneCenters[0].X + dx * along, zoneCenters[0].Y + a);
            marks.Add((zoneDir is 0 or 2 ? "rock" : "rock-v", corner, 0));
            foreach (var t in all)
                if (Along(t) >= along && Across(t) >= a && Across(t) <= a + 1)
                    zoneSkip.Add(t);
        }
        marksDirty = true;
        Location.playSound("boulderBreak");
    }

    /// <summary>The pull's safe rings: a tile and its four neighbours, spread round the boss.</summary>
    private void PlaceSafeSpots(AttackDef attack)
    {
        Point c = Monster.TilePoint;
        double start = random.NextDouble() * Math.PI * 2;
        int r = Math.Max(2, attack.Zone.Radius - 2);
        for (int i = 0; i < attack.SafeSpots; i++)
        {
            double a = start + i * Math.PI * 2 / attack.SafeSpots;
            var spot = new Point(c.X + (int)Math.Round(Math.Cos(a) * r), c.Y + (int)Math.Round(Math.Sin(a) * r));
            marks.Add(("safe", spot, 0));
            foreach (var (ox, oy) in new[] { (0, 0), (1, 0), (-1, 0), (0, 1), (0, -1) })
                zoneSkip.Add(new Point(spot.X + ox, spot.Y + oy));
        }
        marksDirty = true;
    }

    /// <summary>The pull: everyone near drifts toward the boss over the hold, unless they're in a safe ring.</summary>
    private void StartPull(AttackDef attack)
    {
        int ms = AttackTimeline.StartOf(attack, Beat.Strike, Brain.HoldScale) - AttackTimeline.StartOf(attack, Beat.Hold, Brain.HoldScale);
        Vector2 to = BossRenderer.Ground(Monster);
        float range = (attack.Zone.Radius + 3) * Tile;
        foreach (Farmer f in Location.farmers)
            if (Vector2.Distance(f.getStandingPosition(), to) <= range)
                PlayerEffects.Pull(f, to, ms, (float)attack.Pull, zoneSkip);
    }

    /// <summary>The stare: anyone in range looking at the eyes (or, from behind, at the copy) is frozen.</summary>
    private void GazeStrike(AttackDef attack)
    {
        Location.playSound("crystal", null, attack.GazeFromBehind ? 2000 : 1500);
        var tiles = ZoneTiles(attack).ToHashSet();
        Vector2 eyes = BossRenderer.Ground(Monster) + new Vector2(0, -32);
        foreach (Farmer f in Location.farmers)
        {
            if (!tiles.Contains(f.TilePoint))
                continue;
            Vector2 me = f.getStandingPosition();
            Vector2 from = attack.GazeFromBehind ? GhostSpot(me, eyes) : eyes;
            Vector2 to = from - me;
            if (to.LengthSquared() < 1)
                continue;
            to.Normalize();
            var (fx, fy) = Dir(f.FacingDirection);
            if (fx * to.X + fy * to.Y <= 0.3f)
                continue; // looking away: fine
            PlayerEffects.Freeze(f, attack.FreezeMs);
            if (Art is { Stared: { } stared } art)
                for (int i = 0; i < 3; i++)
                    arts.Broadcast(Location, art, stared, me + new Vector2(0, -112 - i * 4));
            if (f.IsLocalPlayer)
                Game1.addHUDMessage(new HUDMessage("You looked! It looked back.") { noIcon = true });
        }
    }

    /// <summary>Where the copy floats for a stare from behind: three tiles behind the player, away from the boss.</summary>
    public static Vector2 GhostSpot(Vector2 player, Vector2 boss)
    {
        Vector2 away = player - boss;
        if (away.LengthSquared() < 1)
            away = new Vector2(0, 1);
        away.Normalize();
        return player + away * 3 * Tile;
    }

    private void StartGrab(Farmer f, AttackDef attack)
    {
        grabbed = f;
        grabHits = 0;
        grabUntil = clockMs + attack.GrabMs;
        grabAt = f.Position;
        PlayerEffects.Grab(f, attack.GrabMs);
        Location.playSound("slimeHit");
        if (Location.farmers.Count > 1)
            Game1.addHUDMessage(new HUDMessage($"{f.Name} is grabbed! Hit {ShortName} to free them.") { noIcon = true });
    }

    private void UpdateGrab()
    {
        if (grabbed is not { } f)
            return;
        if (!Location.farmers.Contains(f) || clockMs >= grabUntil || Brain.Current?.Grab != true)
            ReleaseGrab(null);
        else if (PlayerEffects.TakeWriggled(f))
            ReleaseGrab(f);
    }

    private void ReleaseGrab(Farmer? freedBy)
    {
        if (grabbed is not { } f)
            return;
        grabbed = null;
        PlayerEffects.Release(f);
        if (Art is { GrabFree: { } free } art)
            arts.Broadcast(Location, art, free, f.getStandingPosition() + new Vector2(0, 16));
        if (freedBy != null)
        {
            Location.playSound("slosh");
            if (freedBy != f)
                Game1.addHUDMessage(new HUDMessage($"{freedBy.Name} freed {f.Name}!") { noIcon = true });
        }
        Write(force: true);
    }

    /// <summary>Reflections: the boss blinks to one of three spots round the target and copies fill the other two.</summary>
    private void SpawnDecoys(AttackDef attack)
    {
        RemoveDecoys();
        Farmer? target = NearestFarmer(out _);
        Vector2 around = target?.getStandingPosition() ?? Monster.getStandingPosition();
        double start = random.NextDouble() * Math.PI * 2;
        int count = attack.Decoys + 1;
        var spots = Enumerable.Range(0, count)
            .Select(i => Clamp(around + new Vector2((float)Math.Cos(start + i * Math.PI * 2 / count), (float)Math.Sin(start + i * Math.PI * 2 / count)) * 4.5f * Tile - new Vector2(32, 32)))
            .ToList();
        int real = random.Next(count);
        if (Art is { DecoyPop: { } pop } art)
            arts.Broadcast(Location, art, pop, BossRenderer.Ground(Monster));
        Monster.Position = spots[real];
        for (int i = 0; i < count; i++)
        {
            if (i == real)
                continue;
            var copy = new GreenSlime(spots[i], ParseTint(Def.Tint))
            {
                Health = 1,
                MaxHealth = 1,
                DamageToFarmer = 0,
                ExperienceGained = 0,
                Scale = Monster.Scale,
                FacingDirection = Monster.FacingDirection,
            };
            copy.objectsToDrop.Clear();
            copy.modData[Ids.KeyDecoyOf] = Def.Id;
            copy.modData[Ids.KeyPhase] = Brain.Phase.ToString();
            copy.modData[Ids.KeyBroken] = Parts.BrokenList;
            Patches.HitBoxPatch.Ensure(copy, Def);
            Location.characters.Add(copy);
            decoys.Add(copy);
        }
        decoysUntil = clockMs + 12000;
        Location.playSound("wand");
    }

    /// <summary>Copies pop when hit, and fade after a while.</summary>
    private void UpdateDecoys()
    {
        if (decoys.Count == 0)
            return;
        bool expired = clockMs >= decoysUntil;
        for (int i = decoys.Count - 1; i >= 0; i--)
        {
            var d = decoys[i];
            bool gone = d.Health <= 0 || !Location.characters.Contains(d);
            if (!gone && !expired)
                continue;
            decoys.RemoveAt(i);
            Location.characters.Remove(d);
            if (Art is { DecoyPop: { } pop } art)
                arts.Broadcast(Location, art, pop, BossRenderer.Ground(d));
            if (gone)
                Location.playSound("fishSlap");
        }
    }

    private void RemoveDecoys()
    {
        foreach (var d in decoys)
            Location.characters.Remove(d);
        decoys.Clear();
    }

    /// <summary>The tide: announced ahead, stranded on the sand at low tide, out of reach at high tide.</summary>
    private void UpdateTide(int elapsedMs)
    {
        if (tide == null || Brain.State is BossState.Asleep or BossState.Waking or BossState.Dead)
            return;
        var tideDef = Def.Tide!;
        switch (tide.Step(elapsedMs, Brain.Phase))
        {
            case TideEvent.WarnLow:
                Location.playSound("waterSlosh");
                Game1.addHUDMessage(new HUDMessage("The tide is going out...") { noIcon = true });
                break;
            case TideEvent.WarnHigh:
                Location.playSound("waterSlosh");
                Game1.addHUDMessage(new HUDMessage("The tide is coming in...") { noIcon = true });
                break;
            case TideEvent.Low:
                Brain.Conditions.Remove("high-tide");
                Brain.Conditions.Add("low-tide");
                Location.playSound("dropItemInWater");
                if (Brain.State is BossState.Idle or BossState.Attacking && Brain.Hold(Holds.Stranded, TideClock.ForPhase(tideDef.StrandMs, Brain.Phase, 2500), tideDef.StrandDamageTaken))
                {
                    ClearZones();
                    if (grabbed != null)
                        ReleaseGrab(null);
                    Game1.addHUDMessage(new HUDMessage($"Low tide! {ShortName} is stranded on the sand.") { noIcon = true });
                }
                break;
            case TideEvent.High:
                Brain.Conditions.Remove("low-tide");
                Brain.Conditions.Add("high-tide");
                Location.playSound("waterSlosh");
                Game1.addHUDMessage(new HUDMessage($"High tide! Only {ShortName}'s tentacles reach the shore.") { noIcon = true });
                break;
        }
    }

    /// <summary>Hide and seek: bushes round him shake, footprints lead to his, and he's in it (hit it to flush him out).</summary>
    private void Hide(AttackDef attack)
    {
        Point c = Monster.TilePoint;
        fakeBushes.Clear();
        double start = random.NextDouble() * Math.PI * 2;
        var spots = new List<Point>();
        for (int i = 0; i < attack.HideBushes; i++)
        {
            double a = start + i * Math.PI * 2 / attack.HideBushes;
            int r = 4 + random.Next(2);
            Vector2 at = Clamp(new Vector2(c.X + (float)Math.Round(Math.Cos(a) * r), c.Y + (float)Math.Round(Math.Sin(a) * r)) * Tile);
            spots.Add(new Point((int)(at.X / Tile), (int)(at.Y / Tile)));
        }
        int real = random.Next(spots.Count);
        realBush = spots[real];
        fakeBushes.AddRange(spots.Where((_, i) => i != real));
        leapAttack = attack.LeapAttack;
        shuffling = attack.Shuffle;
        nextShuffle = clockMs + 1000;
        // Footprints from where he stood to his bush.
        Point to = realBush.Value;
        int steps = Math.Max(Math.Abs(to.X - c.X), Math.Abs(to.Y - c.Y));
        for (int i = 1; i < steps; i++)
            marks.Add(("print", new Point(c.X + (to.X - c.X) * i / steps, c.Y + (to.Y - c.Y) * i / steps), 0));
        WriteBushes();
        ClearZones();
        Monster.Position = new Vector2(to.X, to.Y) * Tile;
        Brain.Hold(Holds.Hiding, attack.HideMs, 0.25);
        Location.playSound("leafrustle");
        Game1.addHUDMessage(new HUDMessage(shuffling ? $"{ShortName} hid, and the bushes are moving! Watch the footprints." : $"{ShortName} hid in a bush! Follow the footprints.") { noIcon = true });
    }

    private void WriteBushes()
    {
        marks.RemoveAll(m => m.Kind is "bush" or "bush-s");
        string kind = shuffling ? "bush-s" : "bush";
        foreach (var b in fakeBushes)
            marks.Add((kind, b, 0));
        if (realBush is { } r)
            marks.Add((kind, r, 0));
        marksDirty = true;
    }

    /// <summary>Out of hiding: the bushes go still. A leap comes next unless he was found or lured out.</summary>
    private void EndHiding(bool leap)
    {
        if (realBush == null)
            return;
        realBush = null;
        fakeBushes.Clear();
        marks.RemoveAll(m => m.Kind is "bush" or "bush-s" or "print");
        marksDirty = true;
        if (leap && leapAttack != null)
            Brain.Queue(leapAttack);
        leapAttack = null;
    }

    /// <summary>Wrong bushes pop out a squirrel when someone swings at them; shuffled bushes swap places; naps snore.</summary>
    private void UpdateHiding()
    {
        if (Brain.State == BossState.Held && Brain.HeldKind == Holds.Rest && Def.NapWakeAttack != null && clockMs >= nextZzz && Art is { NapEffect: { } zzz } napArt)
        {
            nextZzz = clockMs + 1100;
            arts.Broadcast(Location, napArt, zzz, BossRenderer.Ground(Monster) + new Vector2(24, -40 * napArt.Scale));
        }
        if (realBush is not { } real)
            return;
        if (Brain.State != BossState.Held || Brain.HeldKind != Holds.Hiding)
        {
            EndHiding(leap: false);
            return;
        }
        foreach (Farmer f in Location.farmers)
        {
            if (!f.UsingTool || f.CurrentTool == null)
                continue;
            Vector2 tl = f.GetToolLocation();
            Point tt = new((int)(tl.X / Tile), (int)(tl.Y / Tile));
            int i = fakeBushes.FindIndex(b => Math.Abs(b.X - tt.X) <= 1 && Math.Abs(b.Y - tt.Y) <= 1);
            if (i < 0)
                continue;
            Point bush = fakeBushes[i];
            fakeBushes.RemoveAt(i);
            WriteBushes();
            Location.playSound("leafrustle");
            Vector2 at = new(bush.X * Tile + 32, bush.Y * Tile + 48);
            if (Art is { WrongBush: { } pop } art)
                arts.Broadcast(Location, art, pop, at);
            if (random.NextDouble() < 0.3)
                Game1.createItemDebris(ItemRegistry.Create("(O)408"), at, random.Next(4), Location);
            if (!squirrelSeen)
            {
                squirrelSeen = true;
                Game1.addHUDMessage(new HUDMessage("Just a squirrel. It chatters at you.") { noIcon = true });
            }
        }
        if (shuffling && clockMs >= nextShuffle && fakeBushes.Count > 0)
        {
            nextShuffle = clockMs + 1000;
            int i = random.Next(fakeBushes.Count);
            if (random.Next(3) > 0)
            {
                // The real bush trades places with a decoy; he moves with it, and so do the footprints.
                (realBush, fakeBushes[i]) = (fakeBushes[i], real);
                Monster.Position = new Vector2(realBush.Value.X, realBush.Value.Y) * Tile;
                marks.RemoveAll(m => m.Kind == "print");
                marks.Add(("print", new Point(realBush.Value.X, realBush.Value.Y + 1), 0));
                marks.Add(("print", new Point(realBush.Value.X - 1, realBush.Value.Y + 1), 0));
            }
            else if (fakeBushes.Count > 1)
            {
                int j = (i + 1) % fakeBushes.Count;
                (fakeBushes[i], fakeBushes[j]) = (fakeBushes[j], fakeBushes[i]);
            }
            WriteBushes();
            Location.playSound("leafrustle");
        }
    }

    /// <summary>A rock slide's gap: one lane at random is left out.</summary>
    private void LeaveOneGap(AttackDef attack)
    {
        var z = attack.Zone;
        int k = random.Next(-z.Radius, z.Radius + 1);
        int from = k * z.Spacing - z.Width / 2 + z.Shift;
        foreach (var t in ZoneTilesAll(attack))
        {
            int across = Across(t);
            if (across >= from && across < from + Math.Max(1, z.Width))
                zoneSkip.Add(t);
        }
    }

    /// <summary>The big boulder stops in the middle of its path and stays as cover, unless it cracks in half.</summary>
    private void LeaveCover(AttackDef attack)
    {
        var (dx, dy) = Dir(zoneDir);
        int mid = attack.Zone.Offset + attack.Zone.Length / 2;
        Vector2 stopAt = Clamp(new Vector2(zoneCenters[0].X + dx * mid, zoneCenters[0].Y + dy * mid) * Tile);
        Point stop = new((int)(stopAt.X / Tile), (int)(stopAt.Y / Tile));
        Vector2 world = new(stop.X * Tile + 32, stop.Y * Tile + 48);
        bool cracked = Def.Parts.Any(p => p.RegrowMs > 0 && everBroken.Contains(p.Id));
        if (cracked)
        {
            if (Art is { } art && art.Strips.ContainsKey("big-boulder-crack"))
                arts.Broadcast(Location, art, "big-boulder-crack", world);
            Location.playSound("boulderBreak");
            Game1.addHUDMessage(new HUDMessage("The big boulder cracks in half!") { noIcon = true });
            return;
        }
        marks.Add(("cover", stop, 0));
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 0; y++)
                marks.Add(("block", new Point(stop.X + x, stop.Y + y), 0));
        marksDirty = true;
        Location.playSound("boulderCrack");
    }

    /// <summary>The meter's middle, in world pixels.</summary>
    private Vector2 MeterCenter => new(meterTile.X * Tile + 32, meterTile.Y * Tile + 32);

    /// <summary>True when the tile is part of the meter's footprint (the dam).</summary>
    private bool OnMeter(Point t)
    {
        if (Def.Meter is not { } md)
            return false;
        int hw = Math.Max(0, md.Width / 2), hh = Math.Max(0, md.Height / 2);
        return Math.Abs(t.X - meterTile.X) <= hw && t.Y - meterTile.Y >= -hh && t.Y - meterTile.Y <= Math.Max(0, md.Height - 1 - hh);
    }

    /// <summary>Adds to the meter; when that fills it, the boss's full attack comes next.</summary>
    private void AddMeter(double amount)
    {
        if (meter == null)
            return;
        var md = Def.Meter!;
        if (meter.Add(amount))
        {
            if (md.FullAttack is { } full)
            {
                Brain.Queue(full);
                Location.playSound("waterSlosh");
                Game1.addHUDMessage(new HUDMessage($"The dam is finished! {ShortName} is about to flood the lake...") { noIcon = true });
            }
            if (md.Empower && !empowered)
            {
                empowered = true;
                Location.playSound("yoba");
                Game1.addHUDMessage(new HUDMessage($"{ShortName} is the MAIN CHARACTER! His next move is a big one.") { noIcon = true });
            }
        }
        if (amount < 0 && meter.Value <= 0 && md.EmptyHoldFromPhase >= 0 && Brain.Phase >= md.EmptyHoldFromPhase
            && Brain.Hold(md.EmptyHold, md.EmptyHoldMs, 1.5))
        {
            ClearZones();
            meter.Add(md.AfterEmpty);
            Game1.addHUDMessage(new HUDMessage($"{ShortName} sits down on the fountain. \"Am I even a hero?\"") { noIcon = true });
        }
        Write(force: true);
    }

    /// <summary>The dam: apprentices set off for it, carry their sticks there, and Act 2's shallow water slows you near it.</summary>
    private void UpdateMeter(int elapsedMs)
    {
        if (meter == null || Brain.State is BossState.Asleep or BossState.Waking or BossState.Dead)
            return;
        var md = Def.Meter!;
        int every = TideClock.ForPhase(md.CarrierEveryMs, Brain.Phase, 0);
        if (nextCarrierAt < 0)
            nextCarrierAt = clockMs + 4000;
        if (every <= 0)
            nextCarrierAt = Math.Max(nextCarrierAt, clockMs + 1000);
        else if (clockMs >= nextCarrierAt && carriers.Count < md.CarrierMax)
        {
            SpawnCarriers(md);
            nextCarrierAt = clockMs + every;
        }
        MoveCarriers(md, elapsedMs);
        if (md.CarriersCheer && clockMs >= nextCheer)
        {
            nextCheer = clockMs + 1000;
            int cheering = carriers.Count(c => c.modData.GetValueOrDefault(Ids.KeyAddMoving) == "0");
            if (cheering > 0)
                AddMeter(cheering * md.CheerGain);
        }
        UpdateFame();

        if (md.SlowFromPhase >= 0 && Brain.Phase >= md.SlowFromPhase && clockMs >= nextWaterCheck)
        {
            nextWaterCheck = clockMs + 500;
            foreach (Farmer f in Location.farmers)
                if (Vector2.Distance(f.getStandingPosition(), MeterCenter) <= md.SlowRadius * Tile)
                    PlayerEffects.Slow(f, 800);
        }
    }

    /// <summary>Main Character glow, and players knocking the cut-out flat.</summary>
    private void UpdateFame()
    {
        if (empowered && clockMs >= nextGlow && Art is { Empowered: { } glow } glowArt)
        {
            nextGlow = clockMs + 700;
            arts.Broadcast(Location, glowArt, glow, BossRenderer.Ground(Monster));
        }
        if (sidekick is not { } kid)
            return;
        foreach (Farmer f in Location.farmers)
        {
            if (!f.UsingTool || f.CurrentTool == null)
                continue;
            Vector2 tl = f.GetToolLocation();
            if (Math.Abs((int)(tl.X / Tile) - kid.X) > 1 || Math.Abs((int)(tl.Y / Tile) - kid.Y) > 1)
                continue;
            sidekick = null;
            marks.RemoveAll(m => m.Kind == "sidekick");
            marksDirty = true;
            Location.playSound("woodyHit");
            if (Art is { SidekickFlat: { } flat } art)
                arts.Broadcast(Location, art, flat, new Vector2(kid.X * Tile + 32, kid.Y * Tile + 48));
            break;
        }
    }

    private void SpawnCarriers(MeterDef md)
    {
        double start = random.NextDouble() * Math.PI * 2;
        for (int i = 0; i < md.CarrierCount; i++)
        {
            double a = start + (i - (md.CarrierCount - 1) / 2.0) * 0.5;
            Vector2 from = md.CarriersCheer ? BossRenderer.Ground(Monster) : MeterCenter;
            Vector2 at = from + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * md.CarrierFromTiles * Tile;
            if (!Location.isTileOnMap(new Vector2((int)(at.X / Tile), (int)(at.Y / Tile))))
                continue;
            var c = new GreenSlime(at - new Vector2(32, 32), ParseTint(Def.Tint))
            {
                Health = 1,
                MaxHealth = 1,
                DamageToFarmer = 0,
                ExperienceGained = 0,
                Scale = 0.6f,
            };
            c.objectsToDrop.Clear();
            c.modData[Ids.KeyCarrierOf] = Def.Id;
            Location.characters.Add(c);
            carriers.Add(c);
            if (Art is { } art && art.Strips.ContainsKey("wood-chips"))
                arts.Broadcast(Location, art, "wood-chips", BossRenderer.Ground(c));
        }
        if (!carriersAnnounced)
        {
            carriersAnnounced = true;
            Game1.addHUDMessage(new HUDMessage(md.CarriersCheer ? $"{ShortName}'s fan club is here! Their cheering makes him stronger." : "Apprentices are carrying sticks to the dam! Bonk them.") { noIcon = true });
        }
    }

    private void MoveCarriers(MeterDef md, int elapsedMs)
    {
        for (int i = carriers.Count - 1; i >= 0; i--)
        {
            var c = carriers[i];
            if (c.Health <= 0 || !Location.characters.Contains(c))
            {
                // Bonked: drops its stick and runs off.
                carriers.RemoveAt(i);
                Location.characters.Remove(c);
                if (Art is { CarrierDrop: { } drop } art)
                    arts.Broadcast(Location, art, drop, BossRenderer.Ground(c));
                Location.playSound("woodyHit");
                if (md.CarriersCheer && md.BonkLoss > 0)
                {
                    AddMeter(-md.BonkLoss);
                    if (!fanBonkSeen)
                    {
                        fanBonkSeen = true;
                        Game1.addHUDMessage(new HUDMessage("The fan runs off, embarrassed.") { noIcon = true });
                    }
                }
                continue;
            }
            if (md.CarriersCheer)
            {
                // Fans walk up to him (or his cut-out) and cheer.
                Vector2 me = BossRenderer.Ground(Monster);
                Vector2 goal = sidekick is { } kid && Vector2.Distance(new Vector2(kid.X * Tile + 32, kid.Y * Tile + 48), c.getStandingPosition()) < Vector2.Distance(me, c.getStandingPosition())
                    ? new Vector2(kid.X * Tile + 32, kid.Y * Tile + 48) : me;
                Vector2 g = goal - c.getStandingPosition();
                bool walking = g.Length() > 2.5f * Tile;
                c.modData[Ids.KeyAddMoving] = walking ? "1" : "0";
                if (walking)
                {
                    g.Normalize();
                    c.Position += g * (float)(md.CarrierSpeed * elapsedMs / 16.0);
                    c.FacingDirection = Math.Abs(g.X) > Math.Abs(g.Y) ? (g.X > 0 ? 1 : 3) : (g.Y > 0 ? 2 : 0);
                }
                else
                    c.FacingDirection = Math.Abs(g.X) > Math.Abs(g.Y) ? (g.X > 0 ? 1 : 3) : (g.Y > 0 ? 2 : 0);
                continue;
            }
            Vector2 d = MeterCenter - c.getStandingPosition();
            if (d.Length() <= Tile)
            {
                carriers.RemoveAt(i);
                Location.characters.Remove(c);
                if (Art is { Carriers.Vanish: { } poof } art)
                    arts.Broadcast(Location, art, poof, BossRenderer.Ground(c));
                Location.playSound("woodyStep");
                AddMeter(md.CarryGain);
                continue;
            }
            d.Normalize();
            c.Position += d * (float)(md.CarrierSpeed * elapsedMs / 16.0);
            c.FacingDirection = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X > 0 ? 1 : 3) : (d.Y > 0 ? 2 : 0);
        }
    }

    private void RemoveCarriers()
    {
        foreach (var c in carriers)
            Location.characters.Remove(c);
        carriers.Clear();
    }

    /// <summary>A log wall shields the tiles behind it (away from the boss) from a log roll.</summary>
    private void ShieldLanes(AttackDef attack)
    {
        var walls = marks.Where(m => m.Kind == "wall").Select(m => m.Tile).ToList();
        if (walls.Count == 0)
            return;
        var all = ZoneTilesAll(attack).ToList();
        foreach (var w in walls)
        {
            int wa = Along(w), wx = Across(w);
            foreach (var t in all)
                if (Across(t) == wx && (wa >= 0 ? Along(t) >= wa : Along(t) <= wa))
                    zoneSkip.Add(t);
        }
    }

    /// <summary>Zone tiles without any safe-tile cut-outs.</summary>
    private IEnumerable<Point> ZoneTilesAll(AttackDef attack)
    {
        var offsets = attack.Zone.Tiles(zoneDir, Fewer(attack));
        foreach (var c in zoneCenters)
            foreach (var (x, y) in offsets)
                yield return new Point(c.X + x, c.Y + y);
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
        var offsets = attack.Zone.Tiles(zoneDir, Fewer(attack));
        foreach (var c in zoneCenters)
            foreach (var (x, y) in offsets)
            {
                var t = new Point(c.X + x, c.Y + y);
                if (!zoneSkip.Contains(t))
                    yield return t;
            }
    }

    /// <summary>Rays lost to broken parts (one line per open eye).</summary>
    private int Fewer(AttackDef attack)
        => attack.FewerWith == null ? 0 : Parts.Parts.Count(p => string.Equals(p.Group, attack.FewerWith, StringComparison.OrdinalIgnoreCase) && Parts.IsBroken(p.Id));

    private void PushAway(Farmer f, int strength)
    {
        Vector2 d = f.getStandingPosition() - (partnerLed && partner != null ? partner.getStandingPosition() : Monster.getStandingPosition());
        if (d == Vector2.Zero) d = new Vector2(0, 1);
        d.Normalize();
        f.setTrajectory((int)(d.X * strength), (int)(-d.Y * strength));
    }

    /// <summary>
    /// A phase change's adds: marks the spots they will come up on, with a call for help and a glow, and holds them
    /// back until the roar ends (<see cref="Core.Combat.AddWarning"/>).
    /// </summary>
    private void WarnAdds(int count)
    {
        ReleaseAdds();
        if (count <= 0)
            return;
        Point home = Monster.TilePoint;
        for (int tries = 0; addSpots.Count < count && tries < 60; tries++)
        {
            double angle = random.NextDouble() * Math.PI * 2;
            double reach = 2 + random.NextDouble() * 1.5;
            var spot = new Point(home.X + (int)Math.Round(Math.Cos(angle) * reach), home.Y + (int)Math.Round(Math.Sin(angle) * reach));
            var tile = new Vector2(spot.X, spot.Y);
            if (addSpots.Contains(spot) || !Location.isTileOnMap(tile) || !Location.CanSpawnCharacterHere(tile))
                continue;
            addSpots.Add(spot);
        }
        while (addSpots.Count < count)
            addSpots.Add(home);
        foreach (var spot in addSpots.Distinct())
            marks.Add(("add-spawn", spot, 0));
        marksDirty = true;
        Location.playSound("shadowpeep");
        Game1.screenGlowOnce(new Color(255, 90, 40), false, 0.008f, 0.35f);
        Game1.addHUDMessage(new HUDMessage(count == 1 ? $"{ShortName} calls for help. Something is coming!" : $"{ShortName} calls for help. {count} adds are coming!") { noIcon = true });
    }

    /// <summary>The marked adds come up now (the roar has ended, or the boss was interrupted).</summary>
    private void ReleaseAdds()
    {
        if (addSpots.Count == 0)
            return;
        var spots = addSpots.ToList();
        addSpots.Clear();
        if (marks.RemoveAll(m => m.Kind == "add-spawn") > 0)
            marksDirty = true;
        if (Monster.Health > 0)
        {
            Location.playSound("slimeHit");
            SpawnAdds(spots.Count, spots);
        }
    }

    private void SpawnAdds(int count, List<Point>? at = null)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 where = at != null && i < at.Count ? new Vector2(at[i].X * Game1.tileSize, at[i].Y * Game1.tileSize)
                : Monster.Position + new Vector2(random.Next(-96, 97), random.Next(-96, 97));
            var add = new GreenSlime(where, ParseTint(Def.Tint))
            {
                Scale = 0.7f,
                Health = Def.AddHealth,
                MaxHealth = Def.AddHealth,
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
        Vector2 from = partnerLed && partner != null ? partner.getStandingPosition() : Monster.getStandingPosition();
        Vector2 d = target.getStandingPosition() - from;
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
        data[Ids.KeyLead] = partnerLed ? Def.Partner!.Id : lead?.Id ?? "";
        WritePartner(data);
        data[Ids.KeyHeldMs] = Brain.HeldMs.ToString();
        if (tide != null)
            data[Ids.KeyTide] = FormattableString.Invariant($"{(tide.IsLow ? "low" : "high")},{(tide.Warning ? "warn" : "")},{(int)(tide.Progress(Brain.Phase) * 100)},{(int)(home.X / Tile)},{(int)(home.Y / Tile)}");
        data[Ids.KeyZoneSkip] = string.Join(";", zoneSkip.Select(t => $"{t.X},{t.Y}"));
        bool striking = Brain.State is BossState.Attacking or BossState.Roaring && Brain.Current != null;
        Beat beat = striking ? Brain.Beat : Beat.Done;
        data[Ids.KeyZoneTiles] = striking && beat <= Beat.Strike ? string.Join(";", ZoneTiles(Brain.Current!).Distinct().Select(t => $"{t.X},{t.Y}")) : "";
        int beatLeft = beat == Beat.Done ? 0 : Math.Max(0, AttackTimeline.StartOf(Brain.Current!, beat + 1, Brain.HoldScale) - elapsed);
        data[Ids.KeyBeat] = $"{beat},{beatLeft}";
        data[Ids.KeyGrab] = grabbed?.UniqueMultiplayerID.ToString() ?? "";
        data[Ids.KeyRider] = riderId != 0 ? riderId.ToString() : "";
        data[Ids.KeyFlinchPart] = flinchPart;
        if (meter != null)
            data[Ids.KeyMeter] = $"{(int)Math.Round(meter.Fraction * 100)},{meter.SectionsBuilt},{meterTile.X},{meterTile.Y}";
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
