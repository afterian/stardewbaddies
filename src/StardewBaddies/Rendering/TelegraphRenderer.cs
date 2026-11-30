using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Art;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Zones;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Rendering;

/// <summary>
/// Draws danger zones on the floor, under characters. While a zone is tracking it shows a pulsing dotted outline;
/// once locked it fills from faint to solid until the strike. Borders come from the zone atlases in assets/sprites
/// (16 tiles each, one per edge mask: N=1, E=2, S=4, W=8), drawn over a plain fill that shows the hold's progress.
/// If an atlas is missing, plain coloured edges are drawn instead.
/// </summary>
internal sealed class TelegraphRenderer
{
    private const int Tile = 64;
    private const int ArtTile = 16;

    private readonly BossRegistry registry;
    private readonly ArtRegistry arts;
    private readonly Func<ModConfig> config;

    public bool Debug { get; set; }

    public TelegraphRenderer(BossRegistry registry, ArtRegistry arts, Func<ModConfig> config)
    {
        this.registry = registry;
        this.arts = arts;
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

            bool tracking = v.Attack.Zone.Follows && beat is Beat.Windup or Beat.Track;
            double fill = tracking ? 0 : AttackTimeline.ZoneFill(v.Attack, v.Elapsed, v.HoldScale);
            bool knockbackOnly = v.Attack.Damage <= 0;
            var tiles = Tiles(v);
            if (!v.Attack.Zone.Hidden)
                DrawZone(b, tiles, fill, tracking, beat == Beat.Strike, knockbackOnly);
            // Beams, ink and eye lines on every zone tile as it hits.
            if (beat == Beat.Strike && arts.For(v.Def.Id) is { } art && art.Attacks.TryGetValue(v.Attack.Id, out var aa)
                && aa.TileFx != null && art.Strips.TryGetValue(aa.TileFx, out var fx))
            {
                int frame = ArtTiming.FrameAt(fx, Game1.currentGameTime.TotalGameTime.TotalMilliseconds);
                float scale = Tile / (float)Math.Max(fx.FrameWidth, fx.FrameHeight);
                // Beams and waves are drawn running sideways; turn them for lanes running up and down.
                float turn = v.Attack.Zone.Shape is ZoneShape.Line or ZoneShape.Lanes && v.Dir is 0 or 2 ? MathF.PI / 2 : 0;
                foreach (var (x, y) in tiles)
                    arts.DrawFrame(b, fx, frame, Game1.GlobalToLocal(Game1.viewport, new Vector2(x * Tile + 32 + (fx.AnchorX - fx.FrameWidth / 2f) * scale, y * Tile + 32 + (fx.AnchorY - fx.FrameHeight / 2f) * scale)),
                        scale, Color.White, false, 1.3E-05f, turn);
            }

            if (Debug)
            {
                Vector2 at = Game1.GlobalToLocal(Game1.viewport, new Vector2(v.Zones[0].X * 64, v.Zones[0].Y * 64 - 32));
                b.DrawString(Game1.smallFont, $"{v.Attack.Id} {beat} {v.Elapsed:0}ms", at, Color.White);
            }
        }
    }

    /// <summary>The zone's tiles, as the host will hit them: fewer rays for broken eyes, minus the safe tiles.</summary>
    public static List<(int X, int Y)> Tiles(BossView v)
    {
        var offsets = v.Attack!.Zone.Tiles(v.Dir, v.Fewer(v.Attack));
        var skip = v.ZoneSkip;
        return v.Zones.SelectMany(c => offsets.Select(o => (c.X + o.X, c.Y + o.Y))).Where(t => !skip.Contains(new Point(t.Item1, t.Item2))).Distinct().ToList();
    }

    internal void DrawZone(SpriteBatch b, List<(int X, int Y)> tiles, double fill, bool tracking, bool striking, bool knockbackOnly)
    {
        var masks = ZoneDef.EdgeMasks(tiles);
        bool colorBlind = config().ColorBlindZones;

        // Border atlas for the phase. Knockback-only zones (no damage) always use the warm double rail.
        string atlasName = knockbackOnly ? "zone-knockback" : striking ? "zone-strike" : tracking ? "zone-tracking" : "zone-danger";
        Texture2D? atlas = arts.TryTexture(atlasName);
        Texture2D? hatch = colorBlind && !knockbackOnly ? arts.TryTexture("zone-accessible") : null;

        Color baseColor = knockbackOnly ? new Color(255, 230, 120)
            : colorBlind ? new Color(220, 0, 200) : new Color(255, 80, 40);
        float pulse = 0.5f + 0.5f * MathF.Sin((float)Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 90f);
        float fillAlpha = striking ? 0.6f : tracking ? 0.06f + 0.04f * pulse : 0.1f + 0.4f * (float)fill;
        float edgeAlpha = tracking ? 0.55f + 0.45f * pulse : 1f;

        foreach (var (pos, mask) in masks)
        {
            Vector2 local = Game1.GlobalToLocal(Game1.viewport, new Vector2(pos.X * Tile, pos.Y * Tile));
            var rect = new Rectangle((int)local.X, (int)local.Y, Tile, Tile);

            // Fill: shows how close the strike is.
            b.Draw(Game1.staminaRect, rect, null, baseColor * fillAlpha, 0, Vector2.Zero, SpriteEffects.None, 1E-05f);

            // Colour-blind mode: pink hatching under the phase border, so the zone reads without colour.
            if (hatch != null)
                b.Draw(hatch, rect, new Rectangle(mask * ArtTile, 0, ArtTile, ArtTile), Color.White * (tracking ? edgeAlpha : 0.9f), 0, Vector2.Zero, SpriteEffects.None, 1.1E-05f);
            else if (colorBlind && ((pos.X + pos.Y) & 1) == 0)
                b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y + 24, Tile, 16), null, Color.White * (fillAlpha * 0.6f), 0, Vector2.Zero, SpriteEffects.None, 1.1E-05f);

            if (atlas != null)
                b.Draw(atlas, rect, new Rectangle(mask * ArtTile, 0, ArtTile, ArtTile), Color.White * edgeAlpha, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
            else
                DrawPlainEdges(b, rect, mask, baseColor * edgeAlpha);
        }
    }

    private static void DrawPlainEdges(SpriteBatch b, Rectangle rect, int mask, Color edge)
    {
        const int w = 4;
        if ((mask & 1) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, Tile, w), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
        if ((mask & 2) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.Right - w, rect.Y, w, Tile), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
        if ((mask & 4) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Bottom - w, Tile, w), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
        if ((mask & 8) != 0) b.Draw(Game1.staminaRect, new Rectangle(rect.X, rect.Y, w, Tile), null, edge, 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
    }
}
