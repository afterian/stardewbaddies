using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Zones;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Rendering;

/// <summary>
/// Draws danger zones on the floor, under characters. While a zone is tracking it shows a pulsing outline; once
/// locked it fills from faint to solid until the strike. Until zone-danger.png exists the tiles are drawn as plain rectangles.
/// </summary>
internal sealed class TelegraphRenderer
{
    private readonly BossRegistry registry;
    private readonly Func<ModConfig> config;

    public bool Debug { get; set; }

    public TelegraphRenderer(BossRegistry registry, Func<ModConfig> config)
    {
        this.registry = registry;
        this.config = config;
    }

    public void Draw(GameLocation location, SpriteBatch b)
    {
        foreach (var npc in location.characters)
        {
            if (npc is not Monster m || !BossRegistry.IsBoss(m))
                continue;
            var view = BossView.Read(m, registry);
            if (view is not { } v || v.Attack == null || v.Zones.Count == 0 || v.State is not (BossState.Attacking or BossState.Roaring))
                continue;
            var beat = v.Beat;
            if (beat >= Beat.Recovery)
                continue;

            bool tracking = v.Attack.Zone.Tracks && beat is Beat.Windup or Beat.Track;
            double fill = tracking ? 0 : AttackTimeline.ZoneFill(v.Attack, v.Elapsed, v.HoldScale);
            bool knockbackOnly = v.Attack.Damage <= 0;
            DrawZone(b, v.Attack.Zone, v.Zones, v.Dir, fill, tracking, beat == Beat.Strike, knockbackOnly);

            if (Debug)
            {
                Vector2 at = Game1.GlobalToLocal(Game1.viewport, new Vector2(v.Zones[0].X * 64, v.Zones[0].Y * 64 - 32));
                b.DrawString(Game1.smallFont, $"{v.Attack.Id} {beat} {v.Elapsed:0}ms", at, Color.White);
            }
        }
    }

    private void DrawZone(SpriteBatch b, ZoneDef zone, List<Point> centers, int dir, double fill, bool tracking, bool striking, bool knockbackOnly)
    {
        var offsets = zone.Tiles(dir);
        var tiles = centers.SelectMany(c => offsets.Select(o => (c.X + o.X, c.Y + o.Y))).ToList();
        var masks = ZoneDef.EdgeMasks(tiles);

        Color baseColor = knockbackOnly ? new Color(255, 230, 120)
            : config().ColorBlindZones ? new Color(220, 0, 200) : new Color(255, 80, 40);
        float pulse = 0.5f + 0.5f * MathF.Sin((float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 90f);
        float fillAlpha = striking ? 0.75f : tracking ? 0.08f + 0.05f * pulse : 0.12f + 0.5f * (float)fill;
        float edgeAlpha = tracking ? 0.45f + 0.35f * pulse : 0.9f;
        int stripe = 0;

        foreach (var (pos, mask) in masks)
        {
            Vector2 local = Game1.GlobalToLocal(Game1.viewport, new Vector2(pos.X * 64, pos.Y * 64));
            var rect = new Rectangle((int)local.X, (int)local.Y, 64, 64);
            b.Draw(Game1.staminaRect, rect, null, baseColor * fillAlpha, 0, Vector2.Zero, SpriteEffects.None, 1E-05f);
            if (config().ColorBlindZones && ((pos.X + pos.Y + stripe) & 1) == 0)
                b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y + 24, 64, 16), null, Color.White * (fillAlpha * 0.6f), 0, Vector2.Zero, SpriteEffects.None, 1.1E-05f);
            Color edge = baseColor * edgeAlpha;
            const int w = 4;
            if ((mask & 1) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, 64, w), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
            if ((mask & 2) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.Right - w, rect.Y, w, 64), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
            if ((mask & 4) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Bottom - w, 64, w), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
            if ((mask & 8) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, w, 64), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
        }
    }
}
