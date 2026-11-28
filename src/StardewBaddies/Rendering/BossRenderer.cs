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
        if (v.Marks.Count > 0)
            DrawMarks(b, art, v);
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
                            // Airborne: hangs over the marked circle and drops as the zone fills.
                            double fill = AttackTimeline.ZoneFill(v.Attack, v.Elapsed, v.HoldScale);
                            ground = new Vector2(v.Zones[0].X * Game1.tileSize + 32, v.Zones[0].Y * Game1.tileSize + 32);
                            lift = v.Beat == Beat.Track ? AirHeight : (float)(AirHeight * (1 - fill));
                            sx = 0.9f; sy = 1.1f;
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

    private void DrawArt(GreenSlime slime, BossView v, ArtDef art, SpriteBatch b)
    {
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
                stripName = art.States.GetValueOrDefault("Flinching");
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
        if (stripName == null)
            return;

        // Facing: side strips face right (mirrored for left, also used facing up unless there's an up strip);
        // front strips face down.
        int facing = v.State is BossState.Attacking or BossState.Held ? v.Dir : v.Facing;

        // Airborne belly-flop: the body hangs over the locked circle and comes down as it fills.
        Vector2 ground = Ground(slime);
        float lift = 0;
        bool airborne = v.InAir && v.Zones.Count > 0 && v.Attack != null;
        if (airborne)
        {
            Vector2 zone = new(v.Zones[0].X * Game1.tileSize + 32, v.Zones[0].Y * Game1.tileSize + 48);
            if (attackArt?.AirStrip != null && art.Strips.TryGetValue(attackArt.AirStrip, out var air))
            {
                // The mound or shadow that shows where it is.
                arts.DrawFrame(b, air, ArtTiming.FrameAt(air, Now), Game1.GlobalToLocal(Game1.viewport, zone), art.Scale, Color.White, false, Math.Max(0f, zone.Y / 10000f) - 0.0002f);
            }
            if (attackArt is { Hidden: true } || (attackArt?.AirStrip != null && v.Beat == Beat.Track))
            {
                DrawTiles(b, art, attackArt, v);
                return; // underground, or too high up to see
            }
            ground = zone;
            lift = v.Beat == Beat.Track ? AirHeight : (float)(AirHeight * (1 - AttackTimeline.ZoneFill(v.Attack!, v.Elapsed, v.HoldScale)));
        }
        else if (attackArt is { Lift: > 0 } && v.Beat == Beat.Hold)
        {
            // A heavy hop: up and back down over the hold.
            lift = attackArt.Lift * art.Scale * MathF.Sin(MathF.PI * (float)v.BeatProgress);
        }

        DrawTiles(b, art, attackArt, v);

        Vector2 local = Game1.GlobalToLocal(Game1.viewport, ground);
        float depth = Math.Max(0f, ground.Y / 10000f);
        float shadow = Math.Max(1.5f, (v.Def.HitWidth > 0 && v.Def.Members.Count == 0 ? (float)v.Def.HitWidth * 1.8f : 4f) - lift / 160f);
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
                double mt = acting ? t : Now;
                double? mspan = acting ? span : null;
                if (!PickStrip(art, art.Resolve(name, m.Id), facing, out var ms, out bool mflip))
                    continue;
                Vector2 mat = at + new Vector2((float)(m.Offset * Game1.tileSize), 0);
                b.Draw(Game1.shadowTexture, mat + new Vector2(0, lift), Game1.shadowTexture.Bounds, Color.White * 0.6f, 0f,
                    new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), Math.Max(1.5f, 3f - lift / 160f), SpriteEffects.None, depth - 0.0001f);
                arts.DrawFrame(b, ms, ArtTiming.FrameAt(ms, mt + (acting ? 0 : m.Offset * 137), mspan), mat, art.Scale, tint, mflip, bodyDepth + (float)(m.Offset * 0.000001));
            }
        }
        else
        {
            if (!PickStrip(art, stripName, facing, out var strip, out bool flip))
                return;
            b.Draw(Game1.shadowTexture, local, Game1.shadowTexture.Bounds, Color.White * 0.7f, 0f,
                new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), shadow, SpriteEffects.None, depth - 0.0001f);
            int frame = ArtTiming.FrameAt(strip, t, span);
            DrawParts(b, art, v, strip, frame, at, flip, tint, bodyDepth, behind: true);
            arts.DrawFrame(b, strip, frame, at, art.Scale, tint, flip, bodyDepth);
            Vector2? alertAt = DrawParts(b, art, v, strip, frame, at, flip, tint, bodyDepth, behind: false);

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
            DrawShots(b, art, shot, v, Ground(slime));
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

    private string? StateStrip(ArtDef art, BossView v, string state)
    {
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
        if (art.Parts.Count == 0 || body.Head == null || frame >= body.Head.Length)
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
            if (strip == null || owner == null)
                continue;
            Vector2 local = Game1.GlobalToLocal(Game1.viewport, new Vector2(tile.X * Game1.tileSize + 32, tile.Y * Game1.tileSize + 48));
            arts.DrawFrame(b, strip, ArtTiming.FrameAt(strip, Now + tile.X * 97 + tile.Y * 31), local, owner.Scale, Color.White, false, 0.0002f);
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
                (string name, int frame) = kind switch { 2 => ("clue-snapped-twigs", (x + y) & 1), 3 => ("clue-nibbled-bush", 0), _ => ("clue-hoofprints", kind) };
                if (!art.Strips.TryGetValue(name, out var strip))
                    continue;
                Vector2 local = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * Game1.tileSize + 32, y * Game1.tileSize + 48));
                arts.DrawFrame(b, strip, Math.Min(frame, strip.Frames - 1), local, art.Scale, Color.White * 0.9f, (x & 1) == 1, 0.0001f);
            }
        }
    }

    /// <summary>Draws a boss's add with the boss's add art. False when there is none (vanilla draws it).</summary>
    public bool DrawAdd(GreenSlime slime, SpriteBatch b)
    {
        if (!slime.modData.TryGetValue(Ids.KeyAddOf, out string bossId) || arts.For(bossId) is not { Adds: { } adds } art)
            return false;

        bool moving = slime.isMoving() || Math.Abs(slime.xVelocity) + Math.Abs(slime.yVelocity) > 0.5f || slime.yJumpOffset != 0;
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
