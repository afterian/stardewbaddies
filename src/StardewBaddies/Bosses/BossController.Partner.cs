using Microsoft.Xna.Framework;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Rendering;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Bosses;

/// <summary>
/// A boss's partner (Doctor Drizzle) and its weather dial (the Weather Engine). The partner is a second slime with its
/// own health that our code moves: it hops about near the boss, hops away when hit, repairs the boss when left alone,
/// pockets a dropped battery, and leads its own attacks. Whichever falls first, the other fights on alone in the last
/// act. The dial turns the weather over the fight, and the weather picks the boss's attacks.
/// </summary>
internal sealed partial class BossController
{
    private GreenSlime? partner;
    private bool partnerDown, engineDown, partnerLed;
    private int partnerMax, lastPartnerHealth;
    private int aloneMs, pocketUntil, noRepairUntil, nextRepairTick, hopUntil, partnerLurePhase = -1;
    private Vector2 hopFrom, hopTo;
    private string partnerState = "idle";
    private bool repairing, repairSeen;
    private Vector2? pocketAt;
    private Action? pocketTake;

    private readonly WeatherClock? weather;
    private int windDir = 1, nextWind, nextSunFx, nextRumble;

    /// <summary>The partner's slime, while it's in the fight.</summary>
    public GreenSlime? Partner => partner;

    private bool SunOut => weather != null && !engineDown && weather.IsOn("Sun", Brain.Phase);

    private void SetUpPartner(Vector2 tile, int players)
    {
        if (Def.Partner is not { } pd)
            return;
        partnerMax = Difficulty.ScaleHealth(pd.Health, players);
        partner = new GreenSlime((tile + new Vector2(pd.OffsetX, pd.OffsetY)) * Tile, ParseTint(Def.Tint))
        {
            Health = partnerMax,
            MaxHealth = partnerMax,
            DamageToFarmer = 0,
            ExperienceGained = 10,
            Scale = 1f,
        };
        partner.objectsToDrop.Clear();
        partner.modData[Ids.KeyPartnerOf] = Def.Id;
        Patches.HitBoxPatch.Ensure(partner, pd.HitWidth, pd.HitHeight);
        Location.characters.Add(partner);
        lastPartnerHealth = partnerMax;
    }

    /// <summary>Both bodies' health together; once either is down the fight is in its last act.</summary>
    private double CombinedHealth()
    {
        double engine = engineDown ? 0 : Monster.Health;
        double max = Math.Max(1, Monster.MaxHealth);
        if (partner == null && !partnerDown)
            return engine / max;
        double f = (engine + (partnerDown || partner == null ? 0 : partner.Health)) / (max + partnerMax);
        if ((engineDown || partnerDown) && Def.Phases.Count > 0)
            f = Math.Min(f, Def.Phases[^1].AtHealth - 0.001);
        return f;
    }

    /// <summary>After a hit on the body: while the partner still stands, the Engine breaks down instead of dying.</summary>
    public void GuardDeath()
    {
        if (partner == null || partnerDown || engineDown || Monster.Health > 0)
            return;
        Monster.Health = 1;
        engineDown = true;
        ClearZones();
        Brain.Flinch(1200);
        Location.playSound("explosion");
        if (Art is { } art && art.Parts.FirstOrDefault(p => p.BreakEffect != null) is { } p)
            arts.Broadcast(Location, art, p.BreakEffect!, BossRenderer.Ground(Monster) + new Vector2(0, -40 * art.Scale));
        Game1.addHUDMessage(new HUDMessage($"The Weather Engine breaks down! {Def.Partner!.Name} straps on his umbrella jetpack...") { noIcon = true });
        Write(force: true);
    }

    /// <summary>A hit on the partner lands unless his umbrella faces the swing or he's up in the air.</summary>
    public bool PartnerTakesHit(Farmer? who)
    {
        if (partner == null)
            return true;
        if (partnerLed && Brain.State == BossState.Attacking && Brain.Current is { } a)
        {
            if (a.Zone.Tracks && Brain.Beat is Beat.Track or Beat.Hold)
                return false; // floating overhead
            if (a.PartnerShield && Brain.Beat < Beat.Recovery && who != null)
            {
                Vector2 to = who.getStandingPosition() - partner.getStandingPosition();
                var (fx, fy) = Dir(partner.FacingDirection);
                if (to.LengthSquared() > 1)
                {
                    to.Normalize();
                    if (fx * to.X + fy * to.Y > 0.2f)
                    {
                        Location.playSound("clank");
                        return false;
                    }
                }
            }
        }
        return true;
    }

    private void CheckPartnerAlive()
    {
        if (partner == null || partnerDown)
            return;
        if (partner.Health > 0 && Location.characters.Contains(partner))
            return;
        partnerDown = true;
        Location.characters.Remove(partner);
        Vector2 at = BossRenderer.Ground(partner);
        if (Art is { } art && art.States.TryGetValue("Dead", out string? death))
            arts.Broadcast(Location, art, art.Resolve(death, Def.Partner!.Id), at);
        if (partnerLed)
            ClearZones();
        if (engineDown)
        {
            // Both down: the fight ends where he fell.
            Monster.Position = partner.Position;
            Location.characters.Remove(Monster);
            return;
        }
        Location.playSound("slimedead");
        Game1.addHUDMessage(new HUDMessage($"{Def.Partner!.Name} is down! The Weather Engine goes haywire...") { noIcon = true });
        partner = null;
        Write(force: true);
    }

    private void RemovePartner()
    {
        if (partner != null)
            Location.characters.Remove(partner);
        partner = null;
    }

    /// <summary>The partner hops about, hops away, repairs the boss when left alone, and pockets a dropped battery.</summary>
    private void UpdatePartner(int elapsedMs)
    {
        if (partner == null || partnerDown || Def.Partner is not { } pd)
            return;
        Vector2 me = partner.getStandingPosition();
        bool hit = partner.Health < lastPartnerHealth;
        lastPartnerHealth = partner.Health;
        if (Brain.State is BossState.Asleep or BossState.Waking)
        {
            SetPartnerState(Brain.State == BossState.Asleep ? "asleep" : "idle");
            return;
        }
        aloneMs += elapsedMs;
        if (hit)
        {
            aloneMs = 0;
            if (repairing)
            {
                repairing = false;
                Game1.addHUDMessage(new HUDMessage($"Repairs interrupted!") { noIcon = true });
            }
        }

        // Leading an attack: he stands and does it (and floats over the shadow while flying).
        if (partnerLed && Brain.State is BossState.Attacking or BossState.Roaring)
        {
            repairing = false;
            if (Brain.Current is { Zone.Tracks: true } && Brain.Beat is Beat.Track or Beat.Hold && zoneCenters.Count > 0)
                partner.Position = Clamp(new Vector2(zoneCenters[0].X * Tile, zoneCenters[0].Y * Tile));
            SetPartnerState("attack");
            return;
        }

        if (clockMs < hopUntil)
        {
            float p = 1 - (hopUntil - clockMs) / (float)Math.Max(1, pd.HopMs);
            partner.Position = Vector2.Lerp(hopFrom, hopTo, Math.Clamp(p, 0, 1));
            SetPartnerState("hop");
            return;
        }

        if (clockMs < pocketUntil)
        {
            SetPartnerState("pocket");
            return;
        }

        Farmer? near = NearestTo(me, out double nearTiles);
        if (hit || near != null && nearTiles < pd.HopFromTiles && !repairing)
        {
            // Slippery: away from whoever's closest.
            Vector2 away = near != null ? me - near.getStandingPosition() : new Vector2(1, 0);
            if (away.LengthSquared() < 1) away = new Vector2(1, 0);
            away.Normalize();
            away = Vector2.Transform(away, Matrix.CreateRotationZ((float)(random.NextDouble() - 0.5)));
            hopFrom = partner.Position;
            hopTo = Clamp(partner.Position + away * (float)(pd.HopTiles * Tile));
            hopUntil = clockMs + pd.HopMs;
            FaceAlong(partner, away);
            repairing = false;
            Location.playSound("slimeHit");
            SetPartnerState("hop");
            return;
        }

        // A dropped battery: off he goes to pocket it, once per act.
        if (pocketAt == null && partnerLurePhase != Brain.Phase && pd.LureItems.Count > 0)
            FindBattery(pd, me);
        if (pocketAt is { } battery)
        {
            if (Walk(battery, pd.MoveSpeed * 1.3, elapsedMs, 0.8f))
            {
                pocketTake?.Invoke();
                pocketAt = null;
                pocketTake = null;
                pocketUntil = clockMs + pd.LureMs;
                noRepairUntil = clockMs + pd.NoRepairMs;
                repairing = false;
                Location.playSound("coin");
                SetPartnerState("pocket");
            }
            return;
        }

        // Left alone too long: he runs to the Engine and fixes it.
        if (!engineDown && aloneMs >= pd.RepairAfterMs && clockMs >= noRepairUntil && Monster.Health < Monster.MaxHealth)
        {
            Vector2 side = BossRenderer.Ground(Monster) + new Vector2((float)(Def.HitWidth / 2 + 0.6) * Tile * (me.X < Monster.getStandingPosition().X ? -1 : 1), 0);
            if (!Walk(side, pd.MoveSpeed * 1.2, elapsedMs, 0.6f))
                return;
            if (!repairing)
            {
                repairing = true;
                nextRepairTick = clockMs + 1000;
                Location.playSound("hammer");
                Game1.addHUDMessage(new HUDMessage(repairSeen ? $"{pd.Name} is repairing the Engine again!" : $"{pd.Name} is repairing the Engine! Hit him to stop it.") { noIcon = true });
                repairSeen = true;
            }
            FaceAlong(partner, Monster.getStandingPosition() - me);
            SetPartnerState("repair");
            if (clockMs >= nextRepairTick)
            {
                nextRepairTick = clockMs + 1000;
                Monster.Health = Math.Min(Monster.MaxHealth, Monster.Health + Math.Max(1, (int)(Monster.MaxHealth * pd.RepairPerSecond)));
                Location.playSound("hammer");
                if (Art is { RepairFx: { } sparkle } art)
                    arts.Broadcast(Location, art, sparkle, BossRenderer.Ground(Monster) + new Vector2(random.Next(-40, 41), -30 * art.Scale));
            }
            return;
        }
        repairing = false;

        // Otherwise he keeps near the Engine (or, alone, a few tiles from the nearest player).
        Vector2 goal = engineDown
            ? near == null ? me : near.getStandingPosition() + Vector2.Normalize(me - near.getStandingPosition() + new Vector2(0.01f, 0)) * 4 * Tile
            : Monster.getStandingPosition() + new Vector2(pd.OffsetX * Tile * (me.X < Monster.getStandingPosition().X ? -1 : 1), pd.OffsetY * Tile);
        if (!Walk(goal, pd.MoveSpeed * 0.7, elapsedMs, 1f))
            return;
        if (near != null)
            FaceAlong(partner, near.getStandingPosition() - me);
        SetPartnerState("idle");
    }

    /// <summary>Steps the partner toward a spot. True once it's there.</summary>
    private bool Walk(Vector2 to, double speed, int elapsedMs, float withinTiles)
    {
        Vector2 d = to - partner!.getStandingPosition();
        if (d.Length() <= withinTiles * Tile)
            return true;
        d.Normalize();
        partner.Position = Clamp(partner.Position + d * (float)(speed * elapsedMs / 16.0));
        FaceAlong(partner, d);
        SetPartnerState("walk");
        return false;
    }

    private static void FaceAlong(Character c, Vector2 d)
    {
        if (d.LengthSquared() > 0.01f)
            c.FacingDirection = Math.Abs(d.X) > Math.Abs(d.Y) ? (d.X > 0 ? 1 : 3) : (d.Y > 0 ? 2 : 0);
    }

    private void SetPartnerState(string state)
    {
        partnerState = state;
        if (partner != null && partner.modData.GetValueOrDefault(Ids.KeyPartnerState) != state)
            partner.modData[Ids.KeyPartnerState] = state;
    }

    private void FindBattery(Core.Bosses.PartnerDef pd, Vector2 me)
    {
        foreach (var d in Location.debris)
        {
            if (d.item is not StardewValley.Object o || d.Chunks.Count == 0 || !pd.LureItems.Contains(o.QualifiedItemId))
                continue;
            Vector2 p = d.Chunks[0].position.Value + new Vector2(32, 32);
            if (Vector2.Distance(p, me) > pd.LureRangeTiles * Tile)
                continue;
            var debris = d;
            pocketAt = p;
            pocketTake = () => Location.debris.Remove(debris);
            partnerLurePhase = Brain.Phase;
            Game1.addHUDMessage(new HUDMessage(string.Format(pd.LureMessage, pd.Name)) { noIcon = true });
            return;
        }
    }

    private Farmer? NearestTo(Vector2 at, out double tiles)
    {
        Farmer? best = null;
        tiles = double.MaxValue;
        foreach (Farmer f in Location.farmers)
        {
            double d = Vector2.Distance(f.getStandingPosition(), at) / Tile;
            if (d < tiles) { tiles = d; best = f; }
        }
        return best;
    }

    /// <summary>Lightning: the circle also lands on every other player and every puddle.</summary>
    private void ChainZones()
    {
        foreach (Farmer f in Location.farmers)
            if (!zoneCenters.Contains(f.TilePoint) && Vector2.Distance(f.getStandingPosition(), home) <= (Def.ArenaRadius + 4) * Tile)
                zoneCenters.Add(f.TilePoint);
        foreach (var (kind, tile, _) in marks)
            if (kind is "puddle" or "big-puddle" && !zoneCenters.Contains(tile) && zoneCenters.Count < 10)
                zoneCenters.Add(tile);
    }

    /// <summary>Puddles left by rain and bombs, and picked up by twisters.</summary>
    private void WeatherMarks(AttackDef attack, List<Point> tiles)
    {
        if (attack.Dries)
        {
            var set = tiles.ToHashSet();
            if (marks.RemoveAll(m => m.Kind is "puddle" or "big-puddle" && set.Contains(m.Tile)) > 0)
                Location.playSound("dropItemInWater");
        }
        if (attack.LeavesMark is { } kind)
        {
            foreach (var c in zoneCenters)
                if (!marks.Any(m => m.Tile == c && m.Kind is "puddle" or "big-puddle"))
                    marks.Add((kind, c, 0));
            // Never more than a dozen puddles about: the oldest soak away.
            while (marks.Count(m => m.Kind is "puddle" or "big-puddle") > 12)
                marks.RemoveAt(marks.FindIndex(m => m.Kind is "puddle" or "big-puddle"));
        }
        marksDirty = true;
    }

    /// <summary>The weather dial: turns, announces what's next, and sets which attacks the weather allows.</summary>
    private void UpdateWeather(int elapsedMs)
    {
        if (Def.Partner != null)
        {
            SetCondition("engine", !engineDown);
            SetCondition("engine-down", engineDown);
            SetCondition("partner", !partnerDown);
            SetCondition("partner-down", partnerDown);
        }
        if (weather == null)
            return;
        var wd = Def.Weather!;
        if (engineDown || Brain.State is BossState.Asleep or BossState.Waking or BossState.Dead)
        {
            foreach (string w in wd.Order)
                Brain.Conditions.Remove(w);
            return;
        }
        switch (weather.Step(elapsedMs, Brain.Phase, partnerDown))
        {
            case WeatherEvent.Warn:
                Location.playSound("tinyWhip");
                Game1.addHUDMessage(new HUDMessage($"The dial ticks round... {string.Join(" and ", NextWeathers())} next!") { noIcon = true });
                break;
            case WeatherEvent.Turned:
                windDir = random.Next(4);
                var on = weather.Active(Brain.Phase);
                Location.playSound(on.Contains("Storm") ? "thunder" : on.Contains("Sun") ? "yoba" : "button1");
                string extra = on.Contains("Sun") ? " The Engine is overheating: hit it!" : on.Contains("Storm") ? " Spread out, and keep off the puddles." : on.Contains("Wind") ? " Hold on to your hat." : "";
                Game1.addHUDMessage(new HUDMessage($"{string.Join(" and ", on)}!{extra}") { noIcon = true });
                if (on.Contains("Sun") && marks.RemoveAll(m => m.Kind is "puddle" or "big-puddle") > 0)
                    marksDirty = true; // the sun dries the puddles
                break;
        }
        foreach (string w in wd.Order)
            SetCondition(w, weather.IsOn(w, Brain.Phase));

        if (weather.IsOn("Wind", Brain.Phase) && clockMs >= nextWind)
        {
            // A steady push one way, with arrows on the ground.
            nextWind = clockMs + 1000;
            var (dx, dy) = Dir(windDir);
            Vector2 push = new(dx, dy);
            foreach (Farmer f in Location.farmers)
            {
                if (Vector2.Distance(f.getStandingPosition(), home) > (Def.ArenaRadius + 4) * Tile)
                    continue;
                PlayerEffects.Pull(f, f.getStandingPosition() + push * 40 * Tile, 1050, (float)wd.WindPush, Array.Empty<Point>());
                if (Art is { WindFx: { } arrows } art)
                {
                    float turn = windDir switch { 0 => -MathF.PI / 2, 2 => MathF.PI / 2, 3 => MathF.PI, _ => 0 };
                    Vector2 at = f.getStandingPosition() + new Vector2(random.Next(-3, 4), random.Next(-3, 4)) * Tile;
                    arts.Broadcast(Location, art, arrows, at, rotation: turn);
                }
            }
        }
        if (SunOut && clockMs >= nextSunFx && Art is { SunFx: { } glare } sunArt)
        {
            nextSunFx = clockMs + 1500;
            arts.Broadcast(Location, sunArt, glare, BossRenderer.Ground(Monster) + new Vector2(0, -60 * sunArt.Scale));
        }
        if (weather.IsOn("Storm", Brain.Phase) && Parts.GroupBroken("lightning-rod") && clockMs >= nextRumble)
        {
            nextRumble = clockMs + 4000;
            Location.playSound("thunder_small"); // no rod: the storm just rumbles
        }
    }

    private IEnumerable<string> NextWeathers()
    {
        var order = Def.Weather!.Order;
        int n = Def.Weather.DoubleFromPhase >= 0 && Brain.Phase >= Def.Weather.DoubleFromPhase ? 2 : 1;
        for (int i = 1; i <= n; i++)
            yield return order[(weather!.Turn + i) % order.Count];
    }

    private void SetCondition(string name, bool on)
    {
        if (on)
            Brain.Conditions.Add(name);
        else
            Brain.Conditions.Remove(name);
    }

    private void WritePartner(StardewValley.Mods.ModDataDictionary data)
    {
        if (Def.Partner != null)
        {
            data[Ids.KeyDown] = engineDown ? "engine" : partnerDown ? "partner" : "";
            data[Ids.KeyPartnerHealth] = partner != null && !partnerDown ? $"{Math.Max(0, partner.Health)},{partnerMax}" : $"0,{partnerMax}";
        }
        if (weather != null)
        {
            var on = engineDown ? Array.Empty<string>() : weather.Active(Brain.Phase);
            data[Ids.KeyWeather] = $"{string.Join("+", on)};{string.Join("+", NextWeathers())};{(weather.Warning ? "warn" : "")};{(int)(weather.Progress(Brain.Phase, partnerDown) * 100)}";
        }
    }
}
