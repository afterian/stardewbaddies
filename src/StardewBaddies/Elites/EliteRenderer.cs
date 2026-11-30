using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Core.Art;
using StardewBaddies.Core.Elites;
using StardewBaddies.Rendering;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Elites;

/// <summary>
/// Everything players see of elites, on every player's game: the retinted sprite sheet (made on the fly from the
/// vanilla one, so no new monster art), the affix effects on the body (static, embers, frost ...), icons, names and
/// health bars, and the marked hazards on the ground.
/// </summary>
internal sealed class EliteRenderer
{
    private const int Tile = 64;
    public const string TintPrefix = "Mods/" + Ids.Prefix + "/EliteTint/";

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly EliteRegistry registry;
    private readonly ArtRegistry arts;
    private readonly TelegraphRenderer telegraphs;
    private readonly HashSet<string> failed = new();
    private readonly ConditionalWeakTable<Monster, Seen> seen = new();
    private string hazardsRaw = "";
    private List<Hazard> hazardsParsed = new();

    private sealed class Seen { public double At = -1; }

    public EliteRenderer(IModHelper helper, IMonitor monitor, EliteRegistry registry, ArtRegistry arts, TelegraphRenderer telegraphs)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.registry = registry;
        this.arts = arts;
        this.telegraphs = telegraphs;
    }

    public void Register()
    {
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.GameLoop.UpdateTicked += (_, _) => { if (Context.IsWorldReady) ApplyTints(); };
    }

    private static double Now => Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;

    // ---- Retinted sheets ----

    private (AffixDef First, bool Outline)? Look(Monster m)
    {
        var roll = EliteRegistry.RollOf(m);
        if (roll == null)
            return null;
        var first = registry.Get(roll.Affixes[0]);
        return first == null ? null : (first, roll.Tier != EliteTier.Elite);
    }

    /// <summary>Points each elite in this location at its tinted sheet (local only; everyone does it from the synced roll).</summary>
    private void ApplyTints()
    {
        var location = Game1.currentLocation;
        if (location == null)
            return;
        foreach (var npc in location.characters)
        {
            if (npc is not Monster m || m.Sprite == null || Look(m) is not { } look)
                continue;
            string? original = m.Sprite.textureName.Value;
            if (string.IsNullOrEmpty(original) || original.StartsWith(TintPrefix, StringComparison.OrdinalIgnoreCase))
                continue;
            string want = TintAsset(original, look.First.Color, look.Outline, m.Sprite.SpriteWidth, m.Sprite.SpriteHeight);
            if (m.Sprite.overrideTextureName == want || failed.Contains(want))
                continue;
            try
            {
                m.Sprite.LoadTexture(want, syncTextureName: false);
            }
            catch (Exception ex)
            {
                failed.Add(want);
                monitor.LogOnce($"Couldn't tint {original} for an elite: {ex.Message}", LogLevel.Warn);
            }
            if (m.Sprite.overrideTextureName != want)
                failed.Add(want);
        }
    }

    public static string TintAsset(string original, string color, bool outline, int frameW, int frameH)
        => $"{TintPrefix}{color.TrimStart('#')}-{(outline ? "o" : "n")}-{frameW}x{frameH}-{original.Replace('/', '~').Replace('\\', '~')}";

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        string name = e.NameWithoutLocale.BaseName;
        if (!name.StartsWith(TintPrefix, StringComparison.OrdinalIgnoreCase))
            return;
        var parts = name[TintPrefix.Length..].Split('-', 4);
        if (parts.Length != 4)
            return;
        var size = parts[2].Split('x');
        if (size.Length != 2 || !int.TryParse(size[0], out int fw) || !int.TryParse(size[1], out int fh))
            return;
        var rgb = AffixDef.ParseColor("#" + parts[0]);
        bool outline = parts[1] == "o";
        string original = parts[3].Replace('~', '/');
        e.LoadFrom(() =>
        {
            var src = helper.GameContent.Load<Texture2D>(original);
            var data = new Color[src.Width * src.Height];
            src.GetData(data);
            byte[] bytes = MemoryMarshal.AsBytes(data.AsSpan()).ToArray();
            EliteTint.Apply(bytes, src.Width, src.Height, rgb, outline, fw, fh);
            var tex = new Texture2D(Game1.graphics.GraphicsDevice, src.Width, src.Height);
            tex.SetData(MemoryMarshal.Cast<byte, Color>(bytes.AsSpan()).ToArray());
            return tex;
        }, AssetLoadPriority.Exclusive);
    }

    // ---- Hazards on the ground ----

    public List<Hazard> Hazards(GameLocation location)
    {
        string raw = location.modData.TryGetValue(Ids.KeyEliteHazards, out string r) ? r : "";
        if (raw != hazardsRaw)
        {
            hazardsRaw = raw;
            hazardsParsed = Hazard.ParseAll(raw);
        }
        return hazardsParsed;
    }

    public void DrawFloor(GameLocation location, SpriteBatch b)
    {
        var list = Hazards(location);
        if (list.Count == 0)
            return;
        double now = Now;
        foreach (var h in list)
        {
            var phase = h.Phase;
            bool harmless = h.Kind is "rune" or "split";
            if (phase == HazardPhase.Warn)
            {
                telegraphs.DrawZone(b, h.Tiles, h.Fill, false, false, harmless);
                if (h.Kind == "burn")
                    Smoulder(b, h, now);
                if (harmless)
                    Rune(b, h, now, h.Kind == "rune" ? new Color(46, 139, 133) : new Color(111, 191, 90));
            }
            else if (phase == HazardPhase.Strike)
            {
                if (!harmless)
                    telegraphs.DrawZone(b, h.Tiles, 1, false, true, false);
            }
            else if (phase == HazardPhase.Linger && h.Kind == "burn")
                Burn(b, h, now);
        }
    }

    /// <summary>Lightning lines are drawn over the world, after the floor and characters.</summary>
    public void DrawBolts(GameLocation location, SpriteBatch b)
    {
        foreach (var h in Hazards(location))
        {
            if (h.Kind != "bolt" || h.Tiles.Count == 0)
                continue;
            var c = Centre(h);
            Vector2 to = Game1.GlobalToLocal(Game1.viewport, c);
            Vector2 from = Game1.GlobalToLocal(Game1.viewport, new Vector2(h.FromX, h.FromY));
            if (h.Phase == HazardPhase.Strike)
            {
                Bolt(b, from, to, new Color(200, 235, 255), 5, h.Id * 31 + (int)(Now / 40));
                Bolt(b, from, to, Color.White, 2, h.Id * 17 + (int)(Now / 40));
            }
            else if (h.Phase == HazardPhase.Warn && h.Fill > 0.6)
                // The arc it will take, faint, flickering.
                if ((int)(Now / 60) % 3 != 0)
                    Bolt(b, from, to, new Color(120, 200, 255) * 0.35f, 2, h.Id * 13 + (int)(Now / 120));
        }
    }

    private static Vector2 Centre(Hazard h)
    {
        double x = h.Tiles.Average(t => t.X), y = h.Tiles.Average(t => t.Y);
        return new Vector2((float)x * Tile + 32, (float)y * Tile + 32);
    }

    private void Smoulder(SpriteBatch b, Hazard h, double now)
    {
        foreach (var (x, y) in h.Tiles)
            for (int i = 0; i < 3; i++)
            {
                double t = (now / 700 + i * 0.33 + Hash(x, y, i) * 0.1) % 1;
                Vector2 p = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * Tile + 12 + (float)(Hash(x, y, i + 9) * 40), y * Tile + 56 - (float)(t * 40)));
                b.Draw(Game1.staminaRect, new Rectangle((int)p.X, (int)p.Y, 4, 4), new Color(120, 110, 100) * (float)(0.6 * (1 - t)));
            }
    }

    private void Burn(SpriteBatch b, Hazard h, double now)
    {
        var tex = arts.TryTexture("burning-tile");
        foreach (var (x, y) in h.Tiles)
        {
            Vector2 p = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * Tile, y * Tile));
            var rect = new Rectangle((int)p.X, (int)p.Y, Tile, Tile);
            float pulse = 0.5f + 0.5f * MathF.Sin((float)(now / 120 + x + y));
            if (tex != null)
            {
                int frame = (int)(now / 110) % Math.Max(1, tex.Width / 16);
                b.Draw(tex, rect, new Rectangle(frame * 16, 0, 16, 16), Color.White, 0, Vector2.Zero, SpriteEffects.None, 1.3E-05f);
                continue;
            }
            b.Draw(Game1.staminaRect, rect, null, new Color(255, 110, 30) * (0.35f + 0.15f * pulse), 0, Vector2.Zero, SpriteEffects.None, 1E-05f);
            for (int i = 0; i < 4; i++)
            {
                double t = (now / 450 + i * 0.25 + Hash(x, y, i) * 0.2) % 1;
                int fx = (int)(p.X + 8 + Hash(x, y, i + 4) * 44), fy = (int)(p.Y + 54 - t * 34);
                var col = t < 0.5 ? new Color(255, 220, 90) : new Color(255, 120, 30);
                int s = t < 0.5 ? 6 : 4;
                b.Draw(Game1.staminaRect, new Rectangle(fx, fy, s, s), null, col * (float)(1 - t), 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
            }
        }
    }

    private static void Rune(SpriteBatch b, Hazard h, double now, Color color)
    {
        foreach (var (x, y) in h.Tiles)
        {
            Vector2 c = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * Tile + 32, y * Tile + 40));
            float turn = (float)(now / 400);
            for (int i = 0; i < 6; i++)
            {
                float a = turn + i * MathF.PI / 3;
                var p = c + new Vector2(MathF.Cos(a) * 22, MathF.Sin(a) * 11);
                b.Draw(Game1.staminaRect, new Rectangle((int)p.X - 3, (int)p.Y - 3, 6, 6), null, color * (0.5f + 0.5f * (float)h.Fill), 0, Vector2.Zero, SpriteEffects.None, 1.2E-05f);
            }
        }
    }

    // ---- Effects on the elites themselves, icons and names ----

    public void DrawOverlays(GameLocation location, SpriteBatch b)
    {
        double now = Now;
        var icons = arts.TryTexture("ui-elite-icons");
        foreach (var npc in location.characters)
        {
            if (npc is not Monster m || m.Health <= 0 || EliteRegistry.RollOf(m) is not { } roll)
                continue;
            if (m.IsInvisible || !Utility.isOnScreen(m.Position, 128))
                continue;
            var box = m.GetBoundingBox();
            Vector2 center = Game1.GlobalToLocal(Game1.viewport, box.Center.ToVector2()) + new Vector2(0, -m.yJumpOffset);
            float top = Game1.GlobalToLocal(Game1.viewport, new Vector2(0, box.Top)).Y - 24 - Math.Max(0, m.Sprite.SpriteHeight * 4 * m.Scale - box.Height - 24);
            int seed = m.GetHashCode();
            string charge = m.modData.TryGetValue(Ids.KeyEliteCharge, out string ch) ? ch : "";

            foreach (string id in roll.Affixes)
                Effect(b, id, center, box, now, seed, charge, m);

            // Elite wake: a glint the first time you see it.
            var s = seen.GetOrCreateValue(m);
            if (s.At < 0)
            {
                s.At = now;
                Game1.playSound("crystal");
            }
            if (arts.Shared is { } shared && shared.Strips.TryGetValue("elite-wake", out var wake) && now - s.At < wake.DurationMs)
                arts.DrawFrame(b, wake, ArtTiming.FrameAt(wake, now - s.At), new Vector2(center.X, top), 4, Color.White, false, 1f);

            DrawTag(b, m, roll, icons, center.X, top);
        }
    }

    private void DrawTag(SpriteBatch b, Monster m, EliteRoll roll, Texture2D? icons, float cx, float top)
    {
        const float iconScale = 1.5f;
        int iconPx = (int)(16 * iconScale);
        int n = roll.Affixes.Count;
        float x0 = cx - n * iconPx / 2f;
        float y = top - iconPx;
        for (int i = 0; i < n; i++)
        {
            var a = registry.Get(roll.Affixes[i]);
            if (a == null)
                continue;
            var at = new Vector2(x0 + i * iconPx, y);
            if (icons != null)
                b.Draw(icons, at, new Rectangle(a.Icon % 5 * 16, a.Icon / 5 * 16, 16, 16), Color.White, 0, Vector2.Zero, iconScale, SpriteEffects.None, 1f);
            else
                b.Draw(Game1.staminaRect, new Rectangle((int)at.X + 4, (int)at.Y + 4, iconPx - 8, iconPx - 8), ParseXna(a.Color));
        }
        if (roll.Tier == EliteTier.Elite)
            return;

        // Champions and rares: a small health bar, and a rare's name with a crown.
        int barW = Math.Max(48, n * iconPx);
        var bar = new Rectangle((int)(cx - barW / 2f), (int)(y - 10), barW, 6);
        b.Draw(Game1.staminaRect, new Rectangle(bar.X - 2, bar.Y - 2, bar.Width + 4, bar.Height + 4), new Color(40, 20, 30) * 0.85f);
        float frac = Math.Clamp(m.Health / (float)Math.Max(1, m.MaxHealth), 0, 1);
        b.Draw(Game1.staminaRect, new Rectangle(bar.X, bar.Y, (int)(bar.Width * frac), bar.Height), roll.Tier == EliteTier.Rare ? new Color(255, 200, 60) : new Color(220, 70, 60));
        if (roll.Tier == EliteTier.Rare && roll.Name != null)
        {
            Vector2 size = Game1.smallFont.MeasureString(roll.Name) * 0.75f;
            var at = new Vector2(cx - size.X / 2, bar.Y - size.Y - 4);
            Utility.drawTextWithShadow(b, roll.Name, Game1.smallFont, at, new Color(255, 225, 120), 0.75f);
            Crown(b, new Vector2(at.X - 22, at.Y + 2));
        }
    }

    private static void Crown(SpriteBatch b, Vector2 at)
    {
        // A tiny gold crown drawn from pixels until elite-crown.png arrives.
        string[] rows = { "1.1.1", "11111", "11111" };
        for (int r = 0; r < rows.Length; r++)
            for (int c = 0; c < rows[r].Length; c++)
                if (rows[r][c] == '1')
                    b.Draw(Game1.staminaRect, new Rectangle((int)at.X + c * 3, (int)at.Y + r * 3 + 4, 3, 3), new Color(255, 210, 74));
    }

    /// <summary>The little "static effects" each affix wears, drawn over the vanilla sprite.</summary>
    private void Effect(SpriteBatch b, string id, Vector2 c, Rectangle box, double now, int seed, string charge, Monster m)
    {
        float halfW = Math.Max(24, box.Width / 2f + 8), halfH = Math.Max(28, box.Height / 2f + 16);
        switch (id)
        {
            case "volatile":
            {
                bool charging = charge == "bolt";
                int sparks = charging ? 5 : 2;
                int step = (int)(now / (charging ? 50 : 90));
                for (int i = 0; i < sparks; i++)
                {
                    double r1 = Hash(seed, step, i), r2 = Hash(seed, step, i + 7);
                    if (!charging && r1 > 0.7)
                        continue; // flickers on and off
                    var p = c + new Vector2((float)((r1 - 0.5) * 2 * halfW), (float)((r2 - 0.5) * 2 * halfH));
                    var q = p + new Vector2((float)(Hash(seed, step, i + 3) - 0.5) * 30, (float)(Hash(seed, step, i + 5) - 0.5) * 30);
                    Bolt(b, p, q, charging ? Color.White : new Color(120, 210, 255), charging ? 3 : 2, seed + step * 7 + i);
                }
                if (charging)
                    Glow(b, c, halfW * 1.2f, new Color(80, 180, 255) * (0.25f + 0.15f * MathF.Sin((float)now / 40)));
                break;
            }
            case "molten":
                Particles(b, c, halfW, halfH, now, seed, 3, 900, -1, new Color(255, 140, 40), new Color(255, 220, 90), 4);
                break;
            case "frost":
                Particles(b, c, halfW, halfH, now, seed + 1, 3, 1400, 1, new Color(220, 250, 255), new Color(150, 230, 240), 3);
                break;
            case "vampiric":
                Particles(b, c + new Vector2(0, 10), halfW * 0.6f, halfH * 0.4f, now, seed + 2, 2, 1100, 1, new Color(200, 30, 60), new Color(120, 10, 30), 3);
                break;
            case "splitter":
                Particles(b, c, halfW * 0.8f, halfH * 0.6f, now, seed + 3, 2, 1300, -1, new Color(140, 220, 110), new Color(90, 170, 70), 5);
                break;
            case "summoner":
            {
                float turn = (float)(now / 700);
                for (int i = 0; i < 3; i++)
                {
                    float a = turn + i * MathF.Tau / 3;
                    var p = c + new Vector2(MathF.Cos(a) * halfW, MathF.Sin(a) * halfH * 0.35f + halfH * 0.6f);
                    b.Draw(Game1.staminaRect, new Rectangle((int)p.X - 3, (int)p.Y - 3, 6, 6), new Color(60, 190, 180) * 0.8f);
                }
                if (charge == "summon")
                    Glow(b, c, halfW * 1.3f, new Color(46, 139, 133) * 0.35f);
                break;
            }
            case "bulwark":
            {
                float turn = (float)(now / 1600);
                for (int i = 0; i < 4; i++)
                {
                    float a = turn + i * MathF.Tau / 4;
                    var p = c + new Vector2(MathF.Cos(a) * halfW, MathF.Sin(a) * halfH * 0.3f + halfH * 0.5f);
                    b.Draw(Game1.staminaRect, new Rectangle((int)p.X - 4, (int)p.Y - 3, 8, 6), new Color(150, 155, 165));
                    b.Draw(Game1.staminaRect, new Rectangle((int)p.X - 4, (int)p.Y + 3, 8, 2), new Color(90, 95, 105));
                }
                break;
            }
            case "swift":
            {
                Vector2 v = new(m.xVelocity, -m.yVelocity);
                bool moving = m.isMoving() || v.LengthSquared() > 1;
                if (!moving)
                    break;
                for (int i = 0; i < 3; i++)
                {
                    double t = (now / 220 + i / 3.0) % 1;
                    var p = c + new Vector2((float)((Hash(seed, i, 1) - 0.5) * halfW), (float)((Hash(seed, i, 2) - 0.3) * halfH));
                    b.Draw(Game1.staminaRect, new Rectangle((int)(p.X - 12 + t * 24), (int)p.Y, 14, 2), new Color(255, 230, 110) * (float)(0.7 * (1 - t)));
                }
                break;
            }
            case "warded":
                if (m.modData.TryGetValue(Ids.KeyEliteWard, out string up) && up == "1")
                {
                    var bubble = arts.TryTexture("ward-bubble");
                    float r = Math.Max(halfW, halfH) + 4;
                    if (bubble != null)
                        b.Draw(bubble, new Rectangle((int)(c.X - r), (int)(c.Y - r), (int)(2 * r), (int)(2 * r)), new Rectangle(0, 0, 32, 32), Color.White * 0.8f);
                    else
                        for (int i = 0; i < 20; i++)
                        {
                            float a = i * MathF.Tau / 20 + (float)(now / 2000);
                            var p = c + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
                            b.Draw(Game1.staminaRect, new Rectangle((int)p.X - 2, (int)p.Y - 2, 4, 4), new Color(190, 150, 255) * (0.5f + 0.3f * MathF.Sin(a * 3 + (float)now / 200)));
                        }
                }
                break;
            case "brutal":
                if (charge == "smack")
                    Glow(b, c, halfW * 1.2f, new Color(255, 60, 40) * (0.3f + 0.2f * MathF.Sin((float)now / 30)));
                else
                    Particles(b, c + new Vector2(0, -halfH * 0.6f), halfW * 0.4f, halfH * 0.2f, now, seed + 4, 1, 1000, -1, new Color(230, 230, 230), new Color(160, 160, 160), 4);
                break;
        }
    }

    /// <summary>Small squares drifting up (dir -1) or down (dir 1) around the body, fading as they go.</summary>
    private static void Particles(SpriteBatch b, Vector2 c, float halfW, float halfH, double now, int seed, int count, double periodMs, int dir,
        Color start, Color end, int size)
    {
        for (int i = 0; i < count; i++)
        {
            double phase = (now / periodMs + i / (double)count + Hash(seed, i, 0)) % 1;
            int cycle = (int)(now / periodMs + i / (double)count + Hash(seed, i, 0));
            double rx = Hash(seed, cycle, i + 11);
            var p = c + new Vector2((float)((rx - 0.5) * 2 * halfW), (float)(dir * (phase - 0.5) * 2 * halfH));
            var col = Color.Lerp(start, end, (float)phase) * (float)(1 - phase * 0.8);
            b.Draw(Game1.staminaRect, new Rectangle((int)p.X, (int)p.Y, size, size), col);
        }
    }

    private static void Glow(SpriteBatch b, Vector2 c, float r, Color color)
    {
        for (int i = 3; i >= 1; i--)
        {
            float s = r * i / 3f;
            b.Draw(Game1.staminaRect, new Rectangle((int)(c.X - s), (int)(c.Y - s * 0.7f), (int)(2 * s), (int)(1.4f * s)), color * (0.35f / i));
        }
    }

    /// <summary>A jagged line from a to b.</summary>
    private static void Bolt(SpriteBatch b, Vector2 from, Vector2 to, Color color, int width, int seed)
    {
        const int segments = 6;
        Vector2 dir = to - from;
        float len = dir.Length();
        if (len < 1)
            return;
        Vector2 normal = new Vector2(-dir.Y, dir.X) / len;
        Vector2 prev = from;
        for (int i = 1; i <= segments; i++)
        {
            Vector2 next = from + dir * (i / (float)segments);
            if (i < segments)
                next += normal * (float)((Hash(seed, i, 99) - 0.5) * Math.Min(28, len * 0.25));
            Line(b, prev, next, color, width);
            prev = next;
        }
    }

    private static void Line(SpriteBatch b, Vector2 a, Vector2 c, Color color, int width)
    {
        Vector2 d = c - a;
        b.Draw(Game1.staminaRect, a, null, color, MathF.Atan2(d.Y, d.X), new Vector2(0, 0.5f), new Vector2(d.Length(), width), SpriteEffects.None, 1f);
    }

    private static double Hash(int a, int b, int c)
    {
        unchecked
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663) ^ (uint)(c * 83492791);
            h ^= h >> 13;
            h *= 0x5bd1e995;
            h ^= h >> 15;
            return (h & 0xFFFFFF) / (double)0x1000000;
        }
    }

    private static Color ParseXna(string hex)
    {
        var (r, g, bl) = AffixDef.ParseColor(hex);
        return new Color(r, g, bl);
    }
}
