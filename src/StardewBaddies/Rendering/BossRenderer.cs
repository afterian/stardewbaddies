using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Rendering;

/// <summary>
/// Draws a boss. Until its sprite strips exist this is the placeholder: the vanilla slime, tinted and scaled, with
/// squash-and-stretch poses for each beat so the attacks still read (wind-up squash, airborne drop, recovery slump).
/// </summary>
internal sealed class BossRenderer
{
    private readonly BossRegistry registry;

    public BossRenderer(BossRegistry registry) => this.registry = registry;

    public void Draw(GreenSlime slime, SpriteBatch b)
    {
        var maybe = BossView.Read(slime, registry);
        if (maybe == null)
            return;
        var v = maybe.Value;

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
                            lift = v.Beat == Beat.Track ? 420 : (float)(420 * (1 - fill));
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
}
