using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Art;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Rendering;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Monsters;

namespace StardewBaddies.UI;

/// <summary>
/// The boss HUD: an encounter banner when a boss wakes, then its name, health bar and stagger bar at the top of the
/// screen while it's awake nearby. Uses the ui-* frames from the art batch (nine-slice, point-scaled); falls back to
/// plain bars when they're missing. Everything is read from the boss's synced state, so farmhands see the same HUD.
/// </summary>
internal sealed class BossBar
{
    private const int BarScale = 3;
    private const int BannerScale = 4;
    private const double BannerMs = 3200;
    private const double BannerFadeMs = 600;

    private readonly BossRegistry registry;
    private readonly ArtRegistry arts;
    private readonly ITranslationHelper translation;

    /// <summary>When each boss was first seen awake on this screen (drives the banner).</summary>
    private readonly ConditionalWeakTable<Monster, Box> wokeAt = new();
    private sealed class Box { public double Ms; }

    // Rects from artwork/review/shared-combat-01/ui/ui-layout.json.
    private static readonly Rectangle HealthFrame = new(0, 0, 32, 16), HealthTrack = new(0, 18, 4, 6), HealthFill = new(4, 18, 4, 6), HealthRecovery = new(8, 18, 4, 6);
    private static readonly Rectangle StaggerFrame = new(0, 0, 20, 9), StaggerTrack = new(0, 10, 4, 3), StaggerFill = new(4, 10, 4, 3);
    private static readonly Rectangle BannerFrame = new(0, 0, 40, 24);

    public BossBar(BossRegistry registry, ArtRegistry arts, ITranslationHelper translation)
    {
        this.registry = registry;
        this.arts = arts;
        this.translation = translation;
    }

    private static double Now => Game1.currentGameTime.TotalGameTime.TotalMilliseconds;

    public void Draw(SpriteBatch b)
    {
        if (Game1.currentLocation == null || Game1.eventUp)
            return;
        foreach (var npc in Game1.currentLocation.characters)
        {
            if (npc is not Monster m || !BossRegistry.IsBoss(m) || m.Health <= 0)
                continue;
            if (BossView.Read(m, registry) is not { } v || v.State is BossState.Asleep or BossState.Dead)
                continue;
            var seen = wokeAt.GetValue(m, _ => new Box { Ms = Now });
            DrawBar(b, v, m);
            DrawBanner(b, v, Now - seen.Ms);
            return; // one boss HUD at a time
        }
    }

    private void DrawBar(SpriteBatch b, BossView v, Monster m)
    {
        int screenW = Game1.uiViewport.Width;
        int width = Math.Min(640, screenW - 128);
        int centerX = screenW / 2;
        int x = centerX - width / 2;
        int y = 72;

        Vector2 nameSize = Game1.dialogueFont.MeasureString(v.Def.Name);
        Utility.drawTextWithShadow(b, v.Def.Name, Game1.dialogueFont, new Vector2(centerX - nameSize.X / 2, y - nameSize.Y - 4), Game1.textColor);

        if (v.HasTide)
        {
            string tide = (v.TideLow ? "Low tide" : "High tide") + (v.TideWarn ? (v.TideLow ? " (coming in)" : " (going out)") : "");
            Vector2 ts = Game1.smallFont.MeasureString(tide);
            Utility.drawTextWithShadow(b, tide, Game1.smallFont, new Vector2(centerX - ts.X / 2, y + 16 * BarScale + 9 * BarScale + 6),
                v.TideLow ? new Color(240, 210, 120) : new Color(150, 220, 230));
        }

        if (v.HasMeter && v.Def.Meter is { } md)
            DrawMeter(b, v, md, centerX, y + 16 * BarScale + 9 * BarScale + 6);

        if (v.Def.Partner is { } pd)
            DrawPartner(b, v, pd, centerX, y + 16 * BarScale + 9 * BarScale + 6);

        double hp = Math.Clamp(m.Health / (double)Math.Max(1, v.MaxHealth), 0, 1);
        double poise = Math.Clamp(v.Poise, 0, 1);
        bool opening = v.Beat == Beat.Recovery || v.State is BossState.Staggered or BossState.Held;

        Texture2D? health = arts.TryTexture("ui-boss-health");
        Texture2D? stagger = arts.TryTexture("ui-boss-stagger");
        if (health == null || stagger == null)
        {
            DrawPlain(b, x, y, width, hp, poise, opening);
            return;
        }

        // Health: frame border 8,5,8,5 (art px); the bar runs inside it.
        var healthBox = new Rectangle(x, y, width, HealthFrame.Height * BarScale);
        var inner = NineSlice(b, health, HealthFrame, 8, 5, 8, 5, healthBox, BarScale);
        Bar(b, health, HealthTrack, opening ? HealthRecovery : HealthFill, inner, hp, BarScale);

        // Stagger: thinner frame, border 4,3,4,3, just below.
        int sw = width - 64;
        var staggerBox = new Rectangle(centerX - sw / 2, healthBox.Bottom + 2, sw, StaggerFrame.Height * BarScale);
        var sInner = NineSlice(b, stagger, StaggerFrame, 4, 3, 4, 3, staggerBox, BarScale);
        Bar(b, stagger, StaggerTrack, StaggerFill, sInner, poise, BarScale);
    }

    /// <summary>The partner's name and a thin health bar under the boss's bars, then the weather dial's forecast.</summary>
    private static void DrawPartner(SpriteBatch b, BossView v, Core.Bosses.PartnerDef pd, int centerX, int y)
    {
        const int barW = 200, barH = 10;
        string label = v.Down == "partner" ? $"{pd.Name} (down)" : pd.Name;
        Vector2 ls = Game1.smallFont.MeasureString(label);
        int x = centerX - (int)(ls.X + 8 + barW) / 2;
        Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(x, y), Game1.textColor);
        x += (int)ls.X + 8;
        int by = y + (int)ls.Y / 2 - barH / 2;
        b.Draw(Game1.staminaRect, new Rectangle(x - 2, by - 2, barW + 4, barH + 4), new Color(60, 20, 20));
        double hp = v.PartnerMax > 0 ? Math.Clamp(v.PartnerHealth / (double)v.PartnerMax, 0, 1) : 0;
        b.Draw(Game1.staminaRect, new Rectangle(x, by, (int)(barW * hp), barH), new Color(200, 60, 60));
        if (!v.HasWeather || v.Weather.Count == 0)
            return;
        string sky = $"Weather: {string.Join(" + ", v.Weather)}   Next: {string.Join(" + ", v.NextWeather)}";
        Vector2 ss = Game1.smallFont.MeasureString(sky);
        Color c = v.WeatherWarn && (int)(Now / 300) % 2 == 0 ? new Color(250, 230, 140) : new Color(170, 210, 240);
        Utility.drawTextWithShadow(b, sky, Game1.smallFont, new Vector2(centerX - ss.X / 2, y + ls.Y + 4), c);
    }

    /// <summary>The boss's meter under the bars: its icon, name and a small fill bar, flashing when it's full.</summary>
    private void DrawMeter(SpriteBatch b, BossView v, MeterDef md, int centerX, int y)
    {
        string label = md.Name;
        Vector2 ls = Game1.smallFont.MeasureString(label);
        const int barW = 160, barH = 12;
        int icon = 0;
        var art = arts.For(v.Def.Id);
        StripDef? iconStrip = art?.MeterIcon != null && art.Strips.TryGetValue(art.MeterIcon, out var st) ? st : null;
        if (iconStrip != null)
            icon = iconStrip.FrameWidth * BarScale + 6;
        int total = icon + (int)ls.X + 8 + barW;
        int x = centerX - total / 2;
        if (iconStrip != null)
            arts.DrawFrame(b, iconStrip, 0, new Vector2(x + iconStrip.AnchorX * BarScale, y + 2 + iconStrip.AnchorY * BarScale), BarScale, Color.White, false, 1f);
        x += icon;
        Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(x, y), Game1.textColor);
        x += (int)ls.X + 8;
        int by = y + (int)ls.Y / 2 - barH / 2;
        b.Draw(Game1.staminaRect, new Rectangle(x - 2, by - 2, barW + 4, barH + 4), new Color(60, 40, 30));
        bool full = v.MeterFill >= 0.999;
        Color fill = full && (int)(Now / 250) % 2 == 0 ? new Color(150, 220, 240) : new Color(190, 130, 70);
        b.Draw(Game1.staminaRect, new Rectangle(x, by, (int)(barW * Math.Clamp(v.MeterFill, 0, 1)), barH), fill);
        for (int i = 1; i < md.Sections; i++)
            b.Draw(Game1.staminaRect, new Rectangle(x + barW * i / md.Sections - 1, by, 2, barH), new Color(60, 40, 30));
    }

    private void DrawBanner(SpriteBatch b, BossView v, double shownMs)
    {
        if (shownMs > BannerMs)
            return;
        Texture2D? banner = arts.TryTexture("ui-encounter-banner");
        if (banner == null)
            return;
        float alpha = shownMs > BannerMs - BannerFadeMs ? (float)((BannerMs - shownMs) / BannerFadeMs) : Math.Min(1f, (float)(shownMs / 200));

        string text = translation.Get("banner.awakes", new { name = v.Def.Name.Split(',')[0] }).ToString().ToUpperInvariant();
        Vector2 size = Game1.dialogueFont.MeasureString(text);
        int width = Math.Max(BannerFrame.Width * BannerScale, (int)size.X + 2 * 14 * BannerScale);
        int height = BannerFrame.Height * BannerScale;
        var box = new Rectangle(Game1.uiViewport.Width / 2 - width / 2, (int)(Game1.uiViewport.Height * 0.2f), width, height);
        NineSlice(b, banner, BannerFrame, 9, 6, 9, 6, box, BannerScale, alpha);
        b.DrawString(Game1.dialogueFont, text, new Vector2(box.Center.X - size.X / 2, box.Center.Y - size.Y / 2 + 4), new Color(255, 240, 204) * alpha);
    }

    /// <summary>Draws a nine-slice frame into <paramref name="dest"/>; returns the inner (middle) area on screen.</summary>
    private static Rectangle NineSlice(SpriteBatch b, Texture2D tex, Rectangle src, int l, int t, int r, int bt, Rectangle dest, int scale, float alpha = 1f)
    {
        int L = l * scale, T = t * scale, R = r * scale, B = bt * scale;
        int[] sx = { src.X, src.X + l, src.Right - r, src.Right };
        int[] sy = { src.Y, src.Y + t, src.Bottom - bt, src.Bottom };
        int[] dx = { dest.X, dest.X + L, dest.Right - R, dest.Right };
        int[] dy = { dest.Y, dest.Y + T, dest.Bottom - B, dest.Bottom };
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                var s = new Rectangle(sx[i], sy[j], sx[i + 1] - sx[i], sy[j + 1] - sy[j]);
                var d = new Rectangle(dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]);
                if (s.Width > 0 && s.Height > 0 && d.Width > 0 && d.Height > 0)
                    b.Draw(tex, d, s, Color.White * alpha);
            }
        return new Rectangle(dx[1], dy[1], dx[2] - dx[1], dy[2] - dy[1]);
    }

    /// <summary>Track stretched across the inner area, then the fill cropped to the value.</summary>
    private static void Bar(SpriteBatch b, Texture2D tex, Rectangle track, Rectangle fill, Rectangle inner, double value, int scale)
    {
        var bar = new Rectangle(inner.X, inner.Center.Y - track.Height * scale / 2, inner.Width, track.Height * scale);
        b.Draw(tex, bar, track, Color.White);
        int w = (int)Math.Round(bar.Width * value);
        if (w > 0)
            b.Draw(tex, new Rectangle(bar.X, bar.Y, w, bar.Height), fill, Color.White);
    }

    private static void DrawPlain(SpriteBatch b, int x, int y, int width, double hp, double poise, bool opening)
    {
        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), x - 12, y - 8, width + 24, 40, Color.White, drawShadow: false);
        b.Draw(Game1.staminaRect, new Rectangle(x, y + 4, width, 16), new Color(60, 20, 20));
        b.Draw(Game1.staminaRect, new Rectangle(x, y + 4, (int)(width * hp), 16), opening ? new Color(240, 190, 60) : new Color(200, 40, 40));
        b.Draw(Game1.staminaRect, new Rectangle(x, y + 22, (int)(width * poise), 4), Color.LightYellow);
    }
}
