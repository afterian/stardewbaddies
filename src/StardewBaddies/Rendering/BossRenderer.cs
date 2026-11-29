using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Art;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Rendering;

/// <summary>
/// Draws a boss and its adds. With an art file the boss plays its sprite strips beat by beat; without one it falls
/// back to the placeholder: the vanilla slime, tinted and scaled, with squash-and-stretch poses for each beat.
/// </summary>
internal sealed class BossRenderer
{
    private const float AirHeight = 420;

    private readonly BossRegistry registry;
    private readonly ArtRegistry arts;

    public BossRenderer(BossRegistry registry, ArtRegistry arts)
    {
        this.registry = registry;
        this.arts = arts;
    }

    private static double Now => Game1.currentGameTime.TotalGameTime.TotalMilliseconds;

    /// <summary>Where a monster's feet are, in world pixels (the bottom of its hit box).</summary>
    public static Vector2 Ground(Monster m) => m.getStandingPosition() + new Vector2(0, m.GetBoundingBox().Height / 2f);

    public void Draw(GreenSlime slime, SpriteBatch b)
    {
        var maybe = BossView.Read(slime, registry);
        if (maybe == null)
            return;
        var v = maybe.Value;
        Patches.HitBoxPatch.Ensure(slime, v.Def);
        var art = arts.For(v.Def.Id);
        currentSlime = slime;
        if (v.Marks.Count > 0)
            DrawMarks(b, art, v);
        if (v.HasMeter && art != null)
            DrawMeter(b, art, v);
        if (art != null)
        {
            DrawArt(slime, v, art, b);
            return;
        }

        float t = (float)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 1000.0);
        float sx = 1, sy = 1, rotation = 0, lift = 0;
        Color tint = slime.color.Value;
        Vector2 ground = slime.getStandingPosition();

        switch (v.State)
        {
            case BossState.Asleep:
                sx = 1.1f; sy = 0.8f + 0.03f * MathF.Sin(t * 1.5f);
                tint = Darken(tint, 0.85f);
                break;
            case BossState.Waking:
                sy = 1 + 0.15f * MathF.Sin(t * 20); sx = 2 - sy;
                break;
            case BossState.Staggered:
                rotation = 0.25f * MathF.Sin(t * 9);
                sy = 0.85f;
                break;
            case BossState.Roaring:
                float pulse = 1.2f + 0.08f * MathF.Sin(t * 25);
                sx = sy = pulse;
                break;
            case BossState.Attacking when v.Attack != null:
                double p = v.BeatProgress;
                switch (v.Beat)
                {
                    case Beat.Windup:
                        // Squash down before a jump, puff up before a spit.
                        if (v.Attack.Zone.Tracks) { sx = 1 + 0.3f * (float)p; sy = 1 - 0.3f * (float)p; }
                        else { sx = sy = 1 + 0.15f * (float)p; }
                        break;
                    case Beat.Track:
                    case Beat.Hold:
                        if (v.InAir && v.Zones.Count > 0)
                        {
                            // Airborne: up from where it stood, a hang over the marked circle, then the slam.
                            var (travel, height) = v.Leap;
                            Vector2 over = new(v.Zones[0].X * Game1.tileSize + 32, v.Zones[0].Y * Game1.tileSize + 32);
                            ground = Vector2.Lerp(ground, over, (float)travel);
                            lift = (float)(AirHeight * height);
                            // Stretched on the way up and the way down, round while it hangs.
                            bool hanging = v.Beat == Beat.Hold && height > 0.9;
                            sx = hanging ? 1f : 0.85f; sy = hanging ? 1f : 1.2f;
                        }
                        else
                        {
                            sx = sy = 1.15f + 0.03f * MathF.Sin(t * 30); // cheeks full, trembling
                        }
                        break;
                    case Beat.Strike:
                        if (v.Attack.Zone.Tracks) { sx = 1.4f; sy = 0.6f; }
                        else { sx = 0.95f; sy = 1.05f; }
                        break;
                    case Beat.Recovery:
                        sy = 0.75f + 0.04f * MathF.Sin(t * 6); sx = 1.15f;
                        tint = Darken(tint, 0.7f);
                        break;
                }
                break;
            default:
                sy = 1 + 0.04f * MathF.Sin(t * 3); sx = 2 - sy;
                break;
        }

        float scale = 4f * slime.Scale;
        Vector2 local = Game1.GlobalToLocal(Game1.viewport, ground);
        float depth = Math.Max(0f, slime.StandingPixel.Y / 10000f);

        // Shadow on the ground (grows as an airborne boss comes down).
        float shadowScale = 3f + slime.Scale - (lift > 0 ? lift / 200f : 0);
        b.Draw(Game1.shadowTexture, local, Game1.shadowTexture.Bounds, Color.White * 0.8f, 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), Math.Max(1f, shadowScale), SpriteEffects.None, depth - 0.0001f);

        Vector2 body = local + new Vector2(0, -lift);
        Rectangle frame = new(0, 0, 16, 24);
        Vector2 origin = new(8, 24);
        b.Draw(slime.Sprite.Texture, body, frame, tint, rotation, origin, new Vector2(scale * sx, scale * sy), SpriteEffects.None, lift > 0 ? 0.99f : depth);
        // Eyes on top, like the vanilla slime.
        b.Draw(slime.Sprite.Texture, body, new Rectangle(32 + (v.State == BossState.Asleep ? 0 : 16), 120, 16, 24), Color.White, rotation, origin,
            new Vector2(scale * sx, scale * sy), SpriteEffects.None, (lift > 0 ? 0.99f : depth) + 0.00001f);
    }

    private static Color Darken(Color c, float f) => new((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f), c.A);

    private void DrawArt(GreenSlime slime, BossView v, ArtDef art, SpriteBatch b, bool decoy = false)
    {
        // Hiding in a bush: only the bush shows.
        if (v.State == BossState.Held && v.Held == Holds.Hiding)
            return;
        string? stripName = null;
        double t = Now;
        double? span = null;
        AttackArt? attackArt = null;

        switch (v.State)
        {
            case BossState.Waking:
                stripName = art.States.GetValueOrDefault("Waking");
                t = v.Elapsed; span = v.Def.WakeMs;
                break;
            case BossState.Staggered:
                stripName = art.States.GetValueOrDefault("Staggered");
                t = v.Elapsed; span = v.Def.StaggerMs;
                break;
            case BossState.Flinching:
                stripName = art.Parts.FirstOrDefault(p => p.Id == v.FlinchPart)?.Flinch ?? art.States.GetValueOrDefault("Flinching");
                t = v.Elapsed; span = v.FlinchMs;
                break;
            case BossState.Attacking or BossState.Roaring when v.Attack != null && art.Attacks.TryGetValue(v.Attack.Id, out attackArt):
                if (v.GroupBroken(v.Attack.WeakenedWithout) && attackArt.BrokenBeats.Count > 0)
                    attackArt = WithBrokenBeats(attackArt);
                if (ArtTiming.ForAttack(attackArt, v.Attack, v.Elapsed, v.HoldScale) is { } pick)
                {
                    stripName = pick.Strip; t = pick.T; span = pick.SpanMs;
                }
                break;
            case BossState.Asleep:
                stripName = art.States.GetValueOrDefault("Asleep");
                break;
            case BossState.Held when art.Holds.TryGetValue(v.Held, out string? holdStrip):
                stripName = holdStrip;
                if (art.Strips.TryGetValue(holdStrip, out var hs) && !hs.Loop)
                {
                    t = v.Elapsed; span = v.HeldMs;
                }
                break;
        }
        string? restName = v.Moving ? StateStrip(art, v, "Moving") ?? StateStrip(art, v, "Idle") : StateStrip(art, v, "Idle");
        stripName ??= restName;
        // A short flinch strip on a hit, while it isn't doing anything bigger.
        if (art.Hurt != null && slime.isInvincible() && v.State is BossState.Idle && (art.Strips.ContainsKey(art.Hurt) || v.Def.Members.Count > 0))
        {
            stripName = art.Hurt; t = Now; span = null;
        }
        // A partner leading the attack plays it; the body idles. A broken-down body is a wreck.
        if (v.Def.Partner != null && string.Equals(v.Lead, v.Def.Partner.Id, StringComparison.OrdinalIgnoreCase) && v.State is BossState.Attacking or BossState.Roaring)
        {
            stripName = restName ?? stripName; t = Now; span = null;
        }
        if (v.Down == "engine" && art.States.TryGetValue("Dead", out string? wreck))
        {
            stripName = wreck; t = 1e7; span = null;
        }
        if (stripName == null)
            return;

        // Facing: side strips face right (mirrored for left, also used facing up unless there's an up strip);
        // front strips face down.
        int facing = v.State is BossState.Attacking or BossState.Held ? v.Dir : v.Facing;

        // Airborne belly-flop: the body hangs over the locked circle and comes down as it fills.
        Vector2 ground = Ground(slime);
        float lift = 0;
        bool diving = v.Attack is { Dive: true } && v.State == BossState.Attacking && v.Beat is Beat.Track or Beat.Hold;
        if (v.InAir && !diving && v.Zones.Count > 0 && v.Attack != null)
        {
            Vector2 zone = new(v.Zones[0].X * Game1.tileSize + 32, v.Zones[0].Y * Game1.tileSize + 48);
            if (!decoy && attackArt?.AirStrip != null && art.Strips.TryGetValue(attackArt.AirStrip, out var air))
            {
                // The mound or shadow that shows where it is. A burrowing boss's mound tunnels from where it dug in.
                Vector2 marker = attackArt.Hidden ? Vector2.Lerp(ground, zone, (float)v.Leap.Travel) : zone;
                arts.DrawFrame(b, air, ArtTiming.FrameAt(air, Now), Game1.GlobalToLocal(Game1.viewport, marker), art.Scale, Color.White, false, Math.Max(0f, marker.Y / 10000f) - 0.0002f);
            }
            if (attackArt is { Hidden: true } || (attackArt?.AirStrip != null && v.Beat == Beat.Track))
            {
                if (!decoy)
                    DrawTiles(b, art, attackArt, v);
                return; // underground, or too high up to see
            }
            // Up from where it stood, a hang over the circle, then the slam (LeapArc).
            var (travel, height) = v.Leap;
            ground = Vector2.Lerp(ground, zone, (float)travel);
            lift = (float)(AirHeight * height);
        }
        else if (attackArt is { Lift: > 0 } && v.Beat == Beat.Hold)
        {
            // A heavy hop: up and back down over the hold.
            lift = attackArt.Lift * art.Scale * MathF.Sin(MathF.PI * (float)v.BeatProgress);
        }

        if (!decoy)
            DrawTiles(b, art, attackArt, v);

        Vector2 local = Game1.GlobalToLocal(Game1.viewport, ground);
        float depth = Math.Max(0f, ground.Y / 10000f);
        float shadow = Math.Max(1.5f, (v.Def.HitWidth > 0 ? (float)v.Def.HitWidth * 1.8f : 4f) - lift / 160f);
        // Reflections have no shadow: that's how you tell them apart. Multi-body bosses get one per body below.
        if (!decoy && !diving && v.Def.Members.Count == 0)
            b.Draw(Game1.shadowTexture, local, Game1.shadowTexture.Bounds, Color.White * 0.7f, 0f,
                new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), shadow, SpriteEffects.None, depth - 0.0001f);

        // Under the body during the windup and hold: the pull's swirl, the stare's glow.
        if (!decoy && attackArt?.Aura != null && v.Beat is Beat.Windup or Beat.Hold && art.Strips.TryGetValue(attackArt.Aura, out var aura))
            arts.DrawFrame(b, aura, ArtTiming.FrameAt(aura, Now), local + new Vector2(0, -24 * art.Scale), art.Scale, Color.White * 0.85f, false, depth - 0.00005f);

        // A short red flash when it takes a hit (vanilla monsters flash the same way).
        Color tint = slime.isInvincible() ? Color.Lerp(Color.White, Color.Red, 0.35f) : Color.White;
        float bodyDepth = lift > 0 ? 0.99f : depth;
        Vector2 at = local + new Vector2(0, -lift);

        if (v.Def.Members.Count > 0)
        {
            // Several bodies in a row, sharing one health bar. Only the one doing the attack plays it.
            foreach (var m in v.Def.Members)
            {
                bool acting = string.IsNullOrEmpty(v.Lead) || string.Equals(v.Lead, m.Id, StringComparison.OrdinalIgnoreCase);
                string name = acting ? stripName : restName ?? stripName;
                double mt = acting ? t : Now + m.Offset * 137;
                double? mspan = acting ? span : null;
                if (!PickStrip(art, art.Resolve(name, m.Id), facing, out var ms, out bool mflip))
                    continue;
                Vector2 mat = at + new Vector2((float)(m.Offset * Game1.tileSize), 0);
                b.Draw(Game1.shadowTexture, mat + new Vector2(0, lift), Game1.shadowTexture.Bounds, Color.White * 0.6f, 0f,
                    new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), Math.Max(1.5f, 3f - lift / 160f), SpriteEffects.None, depth - 0.0001f);
                arts.DrawFrame(b, ms, ArtTiming.FrameAt(ms, mt, mspan), mat, art.Scale, tint, mflip, bodyDepth + (float)(m.Offset * 0.000001));
            }
        }
        else
        {
            if (!PickStrip(art, stripName, facing, out var strip, out bool flip))
                return;
            int frame = ArtTiming.FrameAt(strip, t, span);
            DrawParts(b, art, v, strip, frame, at, flip, tint, bodyDepth, behind: true);
            arts.DrawFrame(b, strip, frame, at, art.Scale, tint, flip, bodyDepth);
            Vector2? alertAt = DrawParts(b, art, v, strip, frame, at, flip, tint, bodyDepth, behind: false);

            if (!decoy)
                DrawExtras(b, art, v, strip, frame, local, at, attackArt, bodyDepth, flip);

            // Gerald pops up with a "!" at the start of every attack while his nest is intact.
            if (alertAt is { } nestTop && art.Alert != null && v.State == BossState.Attacking && v.Beat == Beat.Windup
                && art.Strips.TryGetValue(art.Alert, out var alert))
                arts.DrawFrame(b, alert, ArtTiming.FrameAt(alert, v.Elapsed), nestTop, art.Scale, Color.White, flip, bodyDepth + 0.0001f);
        }

        // Caught in a snare: rope round his feet.
        if (v.State == BossState.Held && v.Held == "snare" && arts.Shared is { } kit && kit.Strips.TryGetValue("snare-hold", out var rope))
            arts.DrawFrame(b, rope, ArtTiming.FrameAt(rope, Now), local, art.Scale * Math.Max(1f, (float)v.Def.HitWidth / 2.5f), Color.White, false, bodyDepth + 0.0001f);

        // Recovery: a soft glint over the body says "now's your chance".
        if (v.Beat == Beat.Recovery && arts.Shared is { } shared && shared.Strips.TryGetValue("recovery-glint", out var glint))
            arts.DrawFrame(b, glint, ArtTiming.FrameAt(glint, Now), local + new Vector2(0, -lift - 30 * art.Scale), shared.Scale, Color.White, false, depth + 0.0001f);

        if (attackArt?.Projectile != null && v.Attack != null && v.Beat == Beat.Hold && art.Strips.TryGetValue(attackArt.Projectile, out var shot))
        {
            // Thrown by the partner when it leads the attack.
            var thrower = v.Def.Partner != null && string.Equals(v.Lead, v.Def.Partner.Id, StringComparison.OrdinalIgnoreCase)
                ? slime.currentLocation?.characters.OfType<GreenSlime>().FirstOrDefault(p => p.modData.GetValueOrDefault(Ids.KeyPartnerOf) == v.Def.Id) : null;
            DrawShots(b, art, shot, v, Ground(thrower ?? slime));
        }
    }

    /// <summary>The strip to draw for a facing: the up or side version when there is one (side mirrored for left).</summary>
    private static bool PickStrip(ArtDef art, string name, int facing, out StripDef strip, out bool flip)
    {
        flip = false;
        if (!art.Strips.TryGetValue(name, out strip!))
            return false;
        if (facing == 0 && strip.Up != null && art.Strips.TryGetValue(strip.Up, out var up))
            strip = up;
        else if (facing != 2 && strip.Side != null && art.Strips.TryGetValue(strip.Side, out var side))
        {
            strip = side;
            flip = facing == 3;
        }
        return true;
    }

    /// <summary>Cracks, beam segments or the arena edge on every zone tile while the zone is up.</summary>
    private void DrawTiles(SpriteBatch b, ArtDef art, AttackArt? attackArt, BossView v)
    {
        if (attackArt?.HoldTiles == null || v.Attack == null || v.Zones.Count == 0 || v.Beat > Beat.Strike
            || !art.Strips.TryGetValue(attackArt.HoldTiles, out var strip))
            return;
        int strikeAt = AttackTimeline.StartOf(v.Attack, Beat.Strike, v.HoldScale);
        int frame = strip.Loop ? ArtTiming.FrameAt(strip, Now) : ArtTiming.FrameAt(strip, v.Elapsed, Math.Max(1, strikeAt));
        var offsets = v.Attack.Zone.Tiles(v.Dir);
        foreach (var c in v.Zones)
            foreach (var (x, y) in offsets)
            {
                Vector2 local = Game1.GlobalToLocal(Game1.viewport, new Vector2((c.X + x) * Game1.tileSize + 32, (c.Y + y) * Game1.tileSize + 48));
                arts.DrawFrame(b, strip, frame, local, art.Scale, Color.White * 0.9f, false, 0.00015f);
            }
    }

    private string? StateStrip(ArtDef art, BossView v, string state, bool body = true)
    {
        if (body && state == "Idle")
        {
            if (v.Down == "partner" && art.Haywire != null)
                return art.Haywire;
            foreach (string w in v.Weather ?? new())
                if (art.WeatherStates.TryGetValue(w, out string? look))
                    return look;
        }
        if (v.Phase > 0 && art.PhaseStates.TryGetValue(v.Phase.ToString(), out var mood) && mood.TryGetValue(state, out string? s))
            return s;
        return art.States.GetValueOrDefault(state);
    }

    private readonly Dictionary<AttackArt, AttackArt> brokenCache = new();

    private AttackArt WithBrokenBeats(AttackArt a)
    {
        if (!brokenCache.TryGetValue(a, out var merged))
        {
            var beats = new Dictionary<string, string>(a.Beats, StringComparer.OrdinalIgnoreCase);
            foreach (var (beat, strip) in a.BrokenBeats)
                beats[beat] = strip;
            brokenCache[a] = merged = new AttackArt { Beats = beats, Projectile = a.Projectile, Impact = a.Impact, Lift = a.Lift, Trail = a.Trail, Cast = a.Cast, Sweep = a.Sweep, Splash = a.Splash, AirStrip = a.AirStrip, Hidden = a.Hidden, HoldTiles = a.HoldTiles, StrikeTiles = a.StrikeTiles };
        }
        return merged;
    }

    /// <summary>Antlers and nest, placed at the frame's head point with the matching pose, intact or broken.</summary>
    /// <returns>The top centre of the alert part (Gerald's nest) on screen, when it's drawn intact.</returns>
    private Vector2? DrawParts(SpriteBatch b, ArtDef art, BossView v, StripDef body, int frame, Vector2 local, bool flip, Color tint, float depth, bool behind)
    {
        Vector2? alertAt = null;
        if (art.Parts.Count == 0)
            return null;
        if (body.Sockets != null)
        {
            DrawSocketParts(b, art, v, body, frame, local, flip, tint, depth, behind);
            return null;
        }
        if (body.Head == null || frame >= body.Head.Length)
            return null;
        int[] head = body.Head[frame];
        bool side = body.File.EndsWith("-side", StringComparison.OrdinalIgnoreCase);
        int i = 0;
        foreach (var part in art.Parts)
        {
            i++;
            if (part.Behind != behind)
                continue;
            string name = v.Broken.Contains(part.Id) && part.Broken != null ? part.Broken : part.Strip;
            if (!art.Strips.TryGetValue(name, out var ps))
                continue;
            int[] off = side ? part.SideOffset : part.Offset;
            // Top-left of the part in body-cel pixels, then mirrored with the whole composition when facing left.
            float x = head[0] - part.RootX + (off.Length > 0 ? off[0] : 0);
            float y = head[1] - part.RootY + (off.Length > 1 ? off[1] : 0);
            if (flip)
                x = body.FrameWidth - x - ps.FrameWidth;
            Vector2 topLeft = local + new Vector2(x - body.AnchorX, y - body.AnchorY) * art.Scale;
            var src = new Rectangle(Math.Clamp(head[2], 0, ps.Frames - 1) * ps.FrameWidth, 0, ps.FrameWidth, ps.FrameHeight);
            b.Draw(arts.Texture(ps), topLeft, src, tint, 0f, Vector2.Zero, art.Scale,
                flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, depth + (behind ? -0.00002f : 0.00002f) + i * 0.000001f);
            if (part.Id == art.AlertPart && !v.Broken.Contains(part.Id))
                alertAt = topLeft + new Vector2(ps.FrameWidth * art.Scale / 2, 2 * art.Scale);
        }
        return alertAt;
    }

    /// <summary>
    /// Parts on named sockets (tentacles, the big eye, the sea star, the Guest's five eyes): each body frame says where
    /// each one sits, which pose or expression it shows and whether it's in view.
    /// </summary>
    private void DrawSocketParts(SpriteBatch b, ArtDef art, BossView v, StripDef body, int frame, Vector2 local, bool flip, Color tint, float depth, bool behind)
    {
        int i = 0;
        foreach (var part in art.Parts)
        {
            i++;
            if (part.Behind != behind || part.Socket == null || body.Sockets == null
                || !body.Sockets.TryGetValue(part.Socket, out var cels) || frame >= cels.Length)
                continue;
            var cel = cels[frame];
            bool broken = v.Broken.Contains(part.Id);
            if (!cel.Visible || broken && part.BrokenHidden)
                continue;
            bool sideBody = part.Side != null && body.File.EndsWith("-side", StringComparison.OrdinalIgnoreCase);
            string name = broken && part.Broken != null ? part.Broken
                : part.States.TryGetValue(cel.State, out string? byState) ? byState : part.Strip;
            if (sideBody)
                name = broken ? part.SideBroken ?? part.Side! : part.Side!;
            int rootX = sideBody ? part.SideRootX : part.RootX, rootY = sideBody ? part.SideRootY : part.RootY;
            if (!art.Strips.TryGetValue(name, out var ps))
                continue;
            int pf = part.Animate || ps.Frames != 4 ? ArtTiming.FrameAt(ps, Now + i * 211) : Math.Clamp(cel.Pose, 0, ps.Frames - 1);
            if (part.Strip == art.Dial)
                pf = DialFrame(v, ps);
            float anchorX = flip ? body.FrameWidth - body.AnchorX : body.AnchorX;
            float px = flip ? body.FrameWidth - cel.X : cel.X;
            Vector2 pivot = local + new Vector2(px - anchorX, cel.Y - body.AnchorY) * art.Scale;
            bool mirror = part.Mirror ^ flip;
            float rotation = part.Rotation * MathF.PI / 180 * (flip ? -1 : 1);
            var origin = new Vector2(mirror ? ps.FrameWidth - rootX : rootX, rootY);
            var src = new Rectangle(pf * ps.FrameWidth, 0, ps.FrameWidth, ps.FrameHeight);
            b.Draw(arts.Texture(ps), pivot, src, tint, rotation, origin, art.Scale * cel.Scale,
                mirror ? SpriteEffects.FlipHorizontally : SpriteEffects.None, depth + (behind ? -0.00002f : 0.00002f) + i * 0.000001f);
        }
    }

    /// <summary>Everything drawn with the boss that isn't the body: moods, bubbles, orbiting eyes, copies, a grabbed friend, the sea star hat.</summary>
    private void DrawExtras(SpriteBatch b, ArtDef art, BossView v, StripDef body, int frame, Vector2 local, Vector2 at, AttackArt? attackArt, float depth, bool flip)
    {
        var location = Game1.currentLocation;
        // Mood: a small loop over the head.
        if (v.Phase > 0 && art.Mood.TryGetValue(v.Phase.ToString(), out string? moodName) && art.Strips.TryGetValue(moodName, out var mood)
            && v.State is not (BossState.Dead or BossState.Asleep))
        {
            float top = body.Head != null && frame < body.Head.Length ? body.Head[frame][1] : body.AnchorY - body.FrameHeight + 8;
            float headX = body.Head != null && frame < body.Head.Length ? (flip ? body.FrameWidth - body.Head[frame][0] : body.Head[frame][0]) : body.FrameWidth / 2f;
            float ax = flip ? body.FrameWidth - body.AnchorX : body.AnchorX;
            Vector2 over = at + new Vector2(headX - ax, top - body.AnchorY - 12) * art.Scale;
            arts.DrawFrame(b, mood, ArtTiming.FrameAt(mood, Now), over, art.Scale * 0.75f, Color.White * 0.9f, false, depth + 0.0002f);
        }

        if (attackArt != null && v.Attack != null && v.State == BossState.Attacking)
        {
            // Where it will come up: bubbles on each zone centre during the hold.
            if (attackArt.ZoneFx != null && v.Beat is Beat.Track or Beat.Hold && art.Strips.TryGetValue(attackArt.ZoneFx, out var zfx))
                foreach (var z in v.Zones)
                    arts.DrawFrame(b, zfx, ArtTiming.FrameAt(zfx, Now), Game1.GlobalToLocal(Game1.viewport, new Vector2(z.X * Game1.tileSize + 32, z.Y * Game1.tileSize + 48)),
                        art.Scale, Color.White, false, Math.Max(0f, (z.Y * Game1.tileSize + 48) / 10000f));

            // Orbiting eyes at the end of each ray.
            if (attackArt.Ray != null && v.Attack.Zone.Shape == Core.Zones.ZoneShape.Rays && v.Beat <= Beat.Strike && art.Strips.TryGetValue(attackArt.Ray, out var rayStrip))
            {
                var zone = v.Attack.Zone;
                int n = Math.Max(1, zone.Rays - v.Fewer(v.Attack));
                double start = Core.Zones.ZoneDef.DirAngle(v.Dir) + zone.RayTurn;
                double spin = v.Beat == Beat.Windup ? (1 - v.BeatProgress) * -40 : 0;
                Vector2 c = Ground(currentSlime) + new Vector2(0, -24);
                for (int k = 0; k < n; k++)
                {
                    double a = (start + spin + k * 360.0 / n) * Math.PI / 180;
                    float r = (float)(Math.Min(3, zone.Length) * Game1.tileSize * (v.Beat == Beat.Windup ? v.BeatProgress : 1));
                    Vector2 p = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    arts.DrawFrame(b, rayStrip, ArtTiming.FrameAt(rayStrip, Now + k * 90), Game1.GlobalToLocal(Game1.viewport, p), art.Scale, Color.White, false, Math.Max(0f, p.Y / 10000f));
                }
            }

            // A stare from behind: a faint copy floats behind each player.
            if (attackArt.Ghost != null && v.Attack.GazeFromBehind && v.Beat is Beat.Windup or Beat.Hold && art.Strips.TryGetValue(attackArt.Ghost, out var ghost))
                foreach (Farmer f in location.farmers)
                {
                    Vector2 spot = BossController.GhostSpot(f.getStandingPosition(), Ground(currentSlime) + new Vector2(0, -32));
                    float alpha = 0.35f + 0.25f * (float)v.BeatProgress;
                    arts.DrawFrame(b, ghost, ArtTiming.FrameAt(ghost, Now), Game1.GlobalToLocal(Game1.viewport, spot + new Vector2(0, 32)), art.Scale, Color.White * alpha, false, Math.Max(0f, spot.Y / 10000f));
                }
        }

        // A tentacle round a grabbed friend.
        if (v.Grabbed != 0 && art.Grab != null && art.Strips.TryGetValue(art.Grab, out var grab)
            && location.farmers.FirstOrDefault(f => f.UniqueMultiplayerID == v.Grabbed) is { } held)
        {
            Vector2 feet = held.getStandingPosition() + new Vector2(0, 24);
            arts.DrawFrame(b, grab, ArtTiming.FrameAt(grab, Now), Game1.GlobalToLocal(Game1.viewport, feet), art.Scale, Color.White, false, held.StandingPixel.Y / 10000f + 0.002f);
        }

        // The freed sea star rides on its rescuer's head.
        if (v.Rider != 0 && art.Rider != null && art.Strips.TryGetValue(art.Rider, out var rider)
            && location.farmers.FirstOrDefault(f => f.UniqueMultiplayerID == v.Rider) is { } wearer)
        {
            Vector2 head = wearer.getStandingPosition() + new Vector2(0, -100 + wearer.yJumpOffset);
            arts.DrawFrame(b, rider, ArtTiming.FrameAt(rider, Now), Game1.GlobalToLocal(Game1.viewport, head), art.Scale * 0.75f, Color.White, false, wearer.StandingPixel.Y / 10000f + 0.003f);
        }
    }

    private GreenSlime currentSlime = null!;

    /// <summary>The dial points at the next weather (one cel per weather, in order).</summary>
    private static int DialFrame(BossView v, StripDef dial)
    {
        if (v.Def.Weather is not { } wd || v.NextWeather == null || v.NextWeather.Count == 0)
            return 0;
        int i = wd.Order.FindIndex(w => string.Equals(w, v.NextWeather[0], StringComparison.OrdinalIgnoreCase));
        return Math.Clamp(i, 0, dial.Frames - 1);
    }

    /// <summary>
    /// A boss's partner (Doctor Drizzle), drawn with the boss's art (its -doctor strips): his own strips while he
    /// repairs, pockets or hops, the boss's attack while he leads it, else his idle or walk.
    /// </summary>
    public bool DrawPartner(GreenSlime slime, SpriteBatch b)
    {
        string? bossId = slime.modData.GetValueOrDefault(Ids.KeyPartnerOf);
        var def = registry.Get(bossId);
        var art = arts.For(bossId);
        if (def?.Partner is not { } pd || art == null)
            return false;
        Patches.HitBoxPatch.Ensure(slime, pd.HitWidth, pd.HitHeight);
        var boss = slime.currentLocation?.characters.OfType<Monster>().FirstOrDefault(m => m.modData.GetValueOrDefault(Ids.KeyBoss) == bossId);
        BossView? maybe = boss != null ? BossView.Read(boss, registry) : null;
        string state = slime.modData.GetValueOrDefault(Ids.KeyPartnerState) ?? "idle";
        string? name = null;
        double t = Now;
        double? span = null;
        int facing = slime.FacingDirection;
        float lift = 0;
        string Own(string? strip) => strip != null && art.Strips.ContainsKey(strip + "-" + pd.Id) ? strip + "-" + pd.Id : "idle-" + pd.Id;

        if (maybe is { } v)
        {
            bool acting = v.State == BossState.Roaring || v.State == BossState.Attacking && state == "attack";
            if (acting && v.Attack != null && art.Attacks.TryGetValue(v.Attack.Id, out var aa) && ArtTiming.ForAttack(aa, v.Attack, v.Elapsed, v.HoldScale) is { } pick)
            {
                name = Own(pick.Strip); t = pick.T; span = pick.SpanMs; facing = v.Dir;
                if (v.Attack.Zone.Tracks && v.Beat is Beat.Track or Beat.Hold)
                    lift = (float)(AirHeight * 0.5f * v.Leap.Height);
            }
            else if (state == "asleep")
                name = Own(art.States.GetValueOrDefault("Asleep"));
            else if (art.PartnerHolds.TryGetValue(state, out string? hold) && art.Strips.TryGetValue(hold, out var hs))
            {
                name = hold;
                if (!hs.Loop)
                    t = Now % Math.Max(1, hs.DurationMs);
            }
            else
                name = Own(StateStrip(art, v, state == "walk" ? "Moving" : "Idle", body: false));
        }
        if (slime.isInvincible() && art.Hurt != null && state != "attack")
        {
            name = Own(art.Hurt); t = Now % 400; span = 400;
        }
        if (!PickStrip(art, name ?? "idle-" + pd.Id, facing, out var strip, out bool flip))
            return false;
        Vector2 ground = Ground(slime);
        Vector2 local = Game1.GlobalToLocal(Game1.viewport, ground);
        float depth = Math.Max(0f, ground.Y / 10000f);
        b.Draw(Game1.shadowTexture, local, Game1.shadowTexture.Bounds, Color.White * 0.6f, 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), Math.Max(1.5f, 2.5f - lift / 160f), SpriteEffects.None, depth - 0.0001f);
        Color tint = slime.isInvincible() ? Color.Lerp(Color.White, Color.Red, 0.35f) : Color.White;
        arts.DrawFrame(b, strip, ArtTiming.FrameAt(strip, t, span), local + new Vector2(0, -lift), art.Scale, tint, flip, lift > 0 ? 0.99f : depth);
        return true;
    }

    /// <summary>A reflection: the boss's idle look (with its eyes) and no shadow.</summary>
    public bool DrawDecoy(GreenSlime slime, SpriteBatch b)
    {
        string? bossId = slime.modData.GetValueOrDefault(Ids.KeyDecoyOf);
        var def = registry.Get(bossId);
        var art = arts.For(bossId);
        if (def == null || art == null)
            return false;
        Patches.HitBoxPatch.Ensure(slime, def);
        var v = new BossView
        {
            Def = def,
            State = BossState.Idle,
            Phase = int.TryParse(slime.modData.GetValueOrDefault(Ids.KeyPhase), out int ph) ? ph : 0,
            Broken = (slime.modData.GetValueOrDefault(Ids.KeyBroken) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.OrdinalIgnoreCase),
            Facing = slime.FacingDirection,
            Dir = slime.FacingDirection,
            Zones = new(),
            Marks = new(),
            ZoneSkip = new(),
            Held = "",
            FlinchPart = "",
            HoldScale = 1,
        };
        currentSlime = slime;
        DrawArt(slime, v, art, b, decoy: true);
        return true;
    }

    /// <summary>The tide: a water line that creeps in and out across the arena, shimmering just before it turns.</summary>
    public void DrawTide(GameLocation location, SpriteBatch b)
    {
        foreach (var npc in location.characters)
        {
            if (npc is not Monster m || !BossRegistry.IsBoss(m) || BossView.Read(m, registry) is not { HasTide: true } v || v.Def.Tide == null)
                continue;
            if (v.State is BossState.Asleep or BossState.Dead || arts.For(v.Def.Id) is not { TideLine: { } lineName } art || !art.Strips.TryGetValue(lineName, out var line))
                continue;
            // High tide: the water reaches past the boss; low tide: it pulls back a few tiles. It creeps in the last bit of each tide.
            const float highRow = -1, lowRow = 5;
            double cycle = Core.Bosses.TideClock.ForPhase(v.Def.Tide.CycleMs, v.Phase, 40000);
            double length = cycle * (v.TideLow ? v.Def.Tide.LowShare : 1 - v.Def.Tide.LowShare);
            double creepFrom = Math.Max(0, 1 - v.Def.Tide.WarnMs / Math.Max(1, length));
            float t = (float)Math.Clamp((v.TideProgress - creepFrom) / Math.Max(0.01, 1 - creepFrom), 0, 1);
            float row = v.TideLow ? MathHelper.Lerp(lowRow, highRow, t) : MathHelper.Lerp(highRow, lowRow, t);
            float y = (v.TideHome.Y + row) * Game1.tileSize;
            int half = (int)Math.Max(10, v.Def.ArenaRadius + 4);
            float scale = Game1.tileSize / (float)line.FrameWidth;
            StripDef? shimmer = v.TideWarn && art.TideShimmer != null && art.Strips.TryGetValue(art.TideShimmer, out var sh) ? sh : null;
            for (int x = v.TideHome.X - half; x <= v.TideHome.X + half; x++)
            {
                Vector2 top = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * Game1.tileSize, y));
                var src = new Rectangle(ArtTiming.FrameAt(line, Now + x * 53) * line.FrameWidth, 0, line.FrameWidth, line.FrameHeight);
                b.Draw(arts.Texture(line), top, src, Color.White * 0.9f, 0, Vector2.Zero, scale, SpriteEffects.None, 1.5E-05f);
                // Shallow water below the line.
                b.Draw(Game1.staminaRect, new Rectangle((int)top.X, (int)top.Y + Game1.tileSize, Game1.tileSize, Game1.tileSize * 3), null,
                    new Color(70, 140, 130) * 0.22f, 0, Vector2.Zero, SpriteEffects.None, 1.4E-05f);
                if (shimmer != null)
                {
                    var ssrc = new Rectangle(ArtTiming.FrameAt(shimmer, Now + x * 71) * shimmer.FrameWidth, 0, shimmer.FrameWidth, shimmer.FrameHeight);
                    b.Draw(arts.Texture(shimmer), top + new Vector2(0, -Game1.tileSize / 2f), ssrc, Color.White, 0, Vector2.Zero, scale, SpriteEffects.None, 1.6E-05f);
                }
            }
        }
    }

    private Texture2D? lightHole;

    /// <summary>Deep Dark: the screen goes dark except for a circle of light round you (bigger with the sea star on your head).</summary>
    public void DrawDark(SpriteBatch b)
    {
        var location = Game1.currentLocation;
        if (location == null)
            return;
        DrawFog(b, location);
        BossView? dark = null;
        foreach (var npc in location.characters)
            if (npc is Monster m && BossRegistry.IsBoss(m) && m.Health > 0 && BossView.Read(m, registry) is { } v
                && v.Phase > 0 && v.Phase <= v.Def.Phases.Count && v.Def.Phases[v.Phase - 1].Dark && v.State != BossState.Dead)
                dark = v;
        if (dark is not { } d)
            return;
        lightHole ??= MakeLightHole();
        float radius = (d.Rider == Game1.player.UniqueMultiplayerID ? 5.5f : 3.5f) * Game1.tileSize;
        Vector2 c = Game1.GlobalToLocal(Game1.viewport, Game1.player.getStandingPosition() + new Vector2(0, -32));
        var hole = new Rectangle((int)(c.X - radius), (int)(c.Y - radius), (int)(radius * 2), (int)(radius * 2));
        var screen = new Rectangle(0, 0, Game1.viewport.Width, Game1.viewport.Height);
        Color shade = Color.Black * 0.82f;
        b.Draw(Game1.staminaRect, new Rectangle(0, 0, screen.Width, Math.Max(0, hole.Top)), shade);
        b.Draw(Game1.staminaRect, new Rectangle(0, hole.Bottom, screen.Width, Math.Max(0, screen.Height - hole.Bottom)), shade);
        b.Draw(Game1.staminaRect, new Rectangle(0, hole.Top, Math.Max(0, hole.Left), hole.Height), shade);
        b.Draw(Game1.staminaRect, new Rectangle(hole.Right, hole.Top, Math.Max(0, screen.Width - hole.Right), hole.Height), shade);
        b.Draw(lightHole, hole, Color.White * 0.82f);
    }

    /// <summary>A light fog drifting over the screen in phases with Fog (Mossfoot's Act 2 on).</summary>
    private void DrawFog(SpriteBatch b, GameLocation location)
    {
        foreach (var npc in location.characters)
        {
            if (npc is not Monster m || !BossRegistry.IsBoss(m) || m.Health <= 0 || BossView.Read(m, registry) is not { } v)
                continue;
            if (v.Phase <= 0 || v.Phase > v.Def.Phases.Count || !v.Def.Phases[v.Phase - 1].Fog || v.State == BossState.Dead)
                continue;
            if (arts.For(v.Def.Id) is not { Fog: { } fogName } art || !art.Strips.TryGetValue(fogName, out var fog))
                continue;
            float scale = art.Scale;
            int size = (int)(fog.FrameWidth * scale);
            // Drifts slowly, anchored to the world so it doesn't follow the camera.
            int ox = (int)((Now / 40) % size), oy = (int)((Now / 90) % size);
            int startX = -((Game1.viewport.X + ox) % size) - size, startY = -((Game1.viewport.Y + oy) % size) - size;
            for (int y = startY; y < Game1.viewport.Height + size; y += size)
                for (int x = startX; x < Game1.viewport.Width + size; x += size)
                {
                    var src = new Rectangle(ArtTiming.FrameAt(fog, Now + x * 7 + y * 13) * fog.FrameWidth, 0, fog.FrameWidth, fog.FrameHeight);
                    b.Draw(arts.Texture(fog), new Rectangle(x, y, size, size), src, Color.White * 0.35f);
                }
            return;
        }
    }

    /// <summary>A black square with a soft round hole in the middle.</summary>
    private static Texture2D MakeLightHole()
    {
        const int size = 128;
        var tex = new Texture2D(Game1.graphics.GraphicsDevice, size, size);
        var data = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f)) / (size / 2f);
                float a = Math.Clamp((d - 0.7f) / 0.3f, 0, 1);
                data[y * size + x] = Color.Black * a;
            }
        tex.SetData(data);
        return tex;
    }

    /// <summary>The boss's meter on the ground (the dam, one log row per section), and Act 2's shallow water round it.</summary>
    private void DrawMeter(SpriteBatch b, ArtDef art, BossView v)
    {
        if (v.State is BossState.Asleep || art.Meter == null || !art.Strips.TryGetValue(art.Meter, out var strip))
            return;
        var md = v.Def.Meter;
        Vector2 at = new(v.MeterTile.X * Game1.tileSize + 32, v.MeterTile.Y * Game1.tileSize + 64);
        if (md != null && md.SlowFromPhase >= 0 && v.Phase >= md.SlowFromPhase)
        {
            int r = md.SlowRadius;
            for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                    if (x * x + y * y <= r * r)
                    {
                        Vector2 top = Game1.GlobalToLocal(Game1.viewport, new Vector2((v.MeterTile.X + x) * Game1.tileSize, (v.MeterTile.Y + y) * Game1.tileSize));
                        b.Draw(Game1.staminaRect, new Rectangle((int)top.X, (int)top.Y, Game1.tileSize, Game1.tileSize), null,
                            new Color(70, 140, 150) * 0.25f, 0, Vector2.Zero, SpriteEffects.None, 1.4E-05f);
                    }
        }
        int frame = Math.Clamp(v.MeterSections, 0, strip.Frames - 1);
        // A full dam glows while the flood is coming.
        Color tint = v.MeterFill >= 0.999 ? Color.Lerp(Color.White, Color.LightSkyBlue, 0.5f + 0.5f * MathF.Sin((float)(Now / 150.0))) : Color.White;
        arts.DrawFrame(b, strip, frame, Game1.GlobalToLocal(Game1.viewport, at), art.Scale, tint, false, Math.Max(0f, at.Y / 10000f));
    }

    /// <summary>Mud patches, snares and lures on the ground around a boss.</summary>
    private void DrawMarks(SpriteBatch b, ArtDef? art, BossView v)
    {
        foreach (var (kind, tile) in v.Marks)
        {
            StripDef? strip = null;
            ArtDef? owner = null;
            if (art != null && art.Marks.TryGetValue(kind, out string? name) && art.Strips.TryGetValue(name, out strip))
                owner = art;
            else if (arts.Shared is { } shared && shared.Strips.TryGetValue(kind + "-placed", out strip))
                owner = shared;
            if (kind == "add-spawn" && (strip == null || owner == null))
            {
                DrawAddWarning(b, tile);
                continue;
            }
            if (strip == null || owner == null)
                continue;
            // Rocks sit between two tiles (across the lane), on the far edge of the near one.
            Vector2 at = kind switch
            {
                "rock" => new Vector2(tile.X * Game1.tileSize + 64, tile.Y * Game1.tileSize + 56),
                "rock-v" => new Vector2(tile.X * Game1.tileSize + 32, tile.Y * Game1.tileSize + 88),
                _ => new Vector2(tile.X * Game1.tileSize + 32, tile.Y * Game1.tileSize + 48),
            };
            Vector2 local = Game1.GlobalToLocal(Game1.viewport, at);
            bool standing = kind is "rock" or "rock-v" or "wall";
            bool upright = standing || kind is "bush" or "bush-s" or "cover";
            float markDepth = upright ? Math.Max(0f, at.Y / 10000f) : 0.0002f;
            arts.DrawFrame(b, strip, ArtTiming.FrameAt(strip, standing ? v.Elapsed : Now + tile.X * 97 + tile.Y * 31, standing ? 400 : null), local, owner.Scale, Color.White, false, markDepth);
        }
    }

    /// <summary>
    /// Where a phase-change add is about to come up: a pulsing red patch with a ring closing in, and a bouncing "!" above.
    /// </summary>
    private static void DrawAddWarning(SpriteBatch b, Point tile)
    {
        double now = Now + tile.X * 131 + tile.Y * 71;
        float pulse = 0.5f + 0.5f * MathF.Sin((float)(now / 110.0));
        Vector2 centre = Game1.GlobalToLocal(Game1.viewport, new Vector2(tile.X * Game1.tileSize + 32, tile.Y * Game1.tileSize + 32));
        var warn = new Color(255, 70, 40);

        int size = (int)(40 + 16 * pulse);
        b.Draw(Game1.staminaRect, new Rectangle((int)centre.X - size / 2, (int)centre.Y - size / 2, size, size), null, warn * (0.25f + 0.3f * pulse), 0, Vector2.Zero, SpriteEffects.None, 1.5E-05f);

        // A square ring shrinking onto the spot, over and over.
        float closing = 1 - (float)(now % 700 / 700.0);
        int ring = (int)(24 + 56 * closing);
        const int w = 3;
        var r = new Rectangle((int)centre.X - ring / 2, (int)centre.Y - ring / 2, ring, ring);
        Color edge = warn * (0.4f + 0.6f * (1 - closing));
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, r.Width, w), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.6E-05f);
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Bottom - w, r.Width, w), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.6E-05f);
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, w, r.Height), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.6E-05f);
        b.Draw(Game1.staminaRect, new Rectangle(r.Right - w, r.Y, w, r.Height), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.6E-05f);

        // The game's own "!" emote, bobbing over the spot.
        if (Game1.emoteSpriteSheet != null)
        {
            int index = 16 + (int)(now / 120) % 4;
            var src = new Rectangle(index * 16 % Game1.emoteSpriteSheet.Width, index * 16 / Game1.emoteSpriteSheet.Width * 16, 16, 16);
            float bob = 6 * MathF.Abs(MathF.Sin((float)(now / 180.0)));
            b.Draw(Game1.emoteSpriteSheet, centre + new Vector2(-32, -88 - bob), src, Color.White, 0, Vector2.Zero, 4f, SpriteEffects.None, 0.99f);
        }
    }

    /// <summary>Cosmetic shots that leave the mouth late in the hold and land on each marked tile as the strike hits.</summary>
    private void DrawShots(SpriteBatch b, ArtDef art, StripDef shot, BossView v, Vector2 ground)
    {
        const double flightShare = 0.45;
        double p = (v.BeatProgress - (1 - flightShare)) / flightShare;
        if (p <= 0)
            return;
        Vector2 from = ground + new Vector2(0, -18 * art.Scale);
        int frame = ArtTiming.FrameAt(shot, Now);
        foreach (var z in v.Zones)
        {
            Vector2 to = new(z.X * Game1.tileSize + 32, z.Y * Game1.tileSize + 32);
            Vector2 at = Vector2.Lerp(from, to, (float)p) + new Vector2(0, -96 * MathF.Sin(MathF.PI * (float)p));
            // Aim along the arc's current direction (the strip points right).
            Vector2 next = Vector2.Lerp(from, to, (float)Math.Min(1, p + 0.05)) + new Vector2(0, -96 * MathF.Sin(MathF.PI * (float)Math.Min(1, p + 0.05)));
            float angle = MathF.Atan2(next.Y - at.Y, next.X - at.X);
            arts.DrawFrame(b, shot, frame, Game1.GlobalToLocal(Game1.viewport, at), art.Scale, Color.White, false, 0.99f, angle);
        }
    }

    /// <summary>A world boss's trail of clues (hoofprints, twigs, a nibbled bush), drawn on the ground.</summary>
    public void DrawClues(GameLocation location, SpriteBatch b)
    {
        foreach (var npc in location.characters)
        {
            if (npc is not Monster m || !m.modData.TryGetValue(Ids.KeyClues, out string raw) || string.IsNullOrEmpty(raw))
                continue;
            var art = arts.For(m.modData.GetValueOrDefault(Ids.KeyBoss));
            if (art == null)
                continue;
            foreach (string entry in raw.Split(';'))
            {
                var p = entry.Split(',');
                if (p.Length != 3 || !int.TryParse(p[0], out int x) || !int.TryParse(p[1], out int y) || !int.TryParse(p[2], out int kind))
                    continue;
                (string name, int frame) = art.Clues.Count > 0
                    ? (art.Clues[kind % art.Clues.Count], x + y)
                    : kind switch { 2 => ("clue-snapped-twigs", (x + y) & 1), 3 => ("clue-nibbled-bush", 0), _ => ("clue-hoofprints", kind) };
                if (!art.Strips.TryGetValue(name, out var strip))
                    continue;
                Vector2 local = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * Game1.tileSize + 32, y * Game1.tileSize + 48));
                arts.DrawFrame(b, strip, art.Clues.Count > 0 ? frame % strip.Frames : Math.Min(frame, strip.Frames - 1), local, art.Scale, Color.White * 0.9f, (x & 1) == 1, 0.0001f);
            }
        }
    }

    /// <summary>Draws a boss's add with the boss's add art. False when there is none (vanilla draws it).</summary>
    public bool DrawAdd(GreenSlime slime, SpriteBatch b)
    {
        AddArt? adds;
        ArtDef? art;
        if (slime.modData.TryGetValue(Ids.KeyCarrierOf, out string carrierOf))
        {
            art = arts.For(carrierOf);
            adds = art?.Carriers;
        }
        else
        {
            art = slime.modData.TryGetValue(Ids.KeyAddOf, out string bossId) ? arts.For(bossId) : null;
            adds = art?.Adds;
        }
        if (art == null || adds == null)
            return false;

        bool moving = slime.modData.TryGetValue(Ids.KeyAddMoving, out string flag) ? flag == "1"
            : slime.isMoving() || Math.Abs(slime.xVelocity) + Math.Abs(slime.yVelocity) > 0.5f || slime.yJumpOffset != 0;
        bool side = slime.FacingDirection is 1 or 3;
        string? name = slime.isInvincible() ? adds.Hurt
            : moving ? (side ? adds.HopSide ?? adds.Hop : adds.Hop)
            : adds.Idle;
        name ??= adds.Idle;
        if (name == null || !art.Strips.TryGetValue(name, out var strip))
            return false;

        Vector2 ground = Ground(slime);
        Vector2 local = Game1.GlobalToLocal(Game1.viewport, ground);
        float depth = Math.Max(0f, ground.Y / 10000f);
        b.Draw(Game1.shadowTexture, local, Game1.shadowTexture.Bounds, Color.White * 0.6f, 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), 2.5f, SpriteEffects.None, depth - 0.0001f);
        // Hopping art already has its lift baked in, so the vanilla jump offset is not added on top.
        bool flip = side && slime.FacingDirection == 3 && (name == adds.HopSide || adds.HopSide == null);
        float hover = adds.Hover * art.Scale * (1 + 0.1f * MathF.Sin((float)(Now / 150.0) + (slime.GetHashCode() & 7)));
        arts.DrawFrame(b, strip, ArtTiming.FrameAt(strip, Now + (slime.GetHashCode() & 1023)), local + new Vector2(0, -hover), art.Scale, Color.White, flip, depth);
        return true;
    }
}
