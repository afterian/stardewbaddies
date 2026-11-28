using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Art;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StardewBaddies.Rendering;

/// <summary>
/// Boss art: loads assets/art/*.json, serves the sprite strips through the content pipeline (so other mods can
/// recolour them and effects can be broadcast to farmhands by asset name), and draws single frames.
/// A boss without an art file, or with missing PNGs, keeps the placeholder look.
/// </summary>
internal sealed class ArtRegistry
{
    public const string AssetPrefix = "Mods/" + Ids.Prefix + "/Sprites/";

    private readonly Dictionary<string, ArtDef> arts = new(StringComparer.OrdinalIgnoreCase);
    private IModHelper helper = null!;
    private IMonitor monitor = null!;

    public void Load(IModHelper helper, IMonitor monitor, BossRegistry bosses)
    {
        this.helper = helper;
        this.monitor = monitor;
        helper.Events.Content.AssetRequested += OnAssetRequested;

        string dir = Path.Combine(helper.DirectoryPath, "assets", "art");
        if (!Directory.Exists(dir))
            return;
        foreach (string file in Directory.GetFiles(dir, "*.json"))
        {
            try
            {
                var art = ArtLoader.Parse(File.ReadAllText(file));
                var problems = ArtLoader.Validate(art, bosses.Get(art.Boss));
                foreach (var strip in art.Strips.Values)
                    if (!File.Exists(SpritePath(strip.File)))
                        problems.Add($"missing sprite assets/sprites/{strip.File}.png.");
                foreach (string p in problems)
                    monitor.Log($"{Path.GetFileName(file)}: {p}", LogLevel.Warn);
                if (problems.Count == 0)
                    arts[art.Boss] = art;
                else
                    monitor.Log($"{Path.GetFileName(file)}: using placeholder art for {art.Boss} until that's fixed.", LogLevel.Warn);
            }
            catch (Exception ex)
            {
                monitor.Log($"Could not load {Path.GetFileName(file)}: {ex.Message}", LogLevel.Error);
            }
        }
        monitor.Log($"Loaded art for: {string.Join(", ", arts.Keys)}.", LogLevel.Trace);
    }

    /// <summary>Effects shared by every boss (assets/art/shared.json).</summary>
    public ArtDef? Shared => For("shared");

    public ArtDef? For(string? bossId) => bossId != null && arts.TryGetValue(bossId, out var a) ? a : null;

    public static string AssetName(StripDef strip) => AssetPrefix + strip.File;

    public Texture2D Texture(StripDef strip) => Game1.content.Load<Texture2D>(AssetName(strip));

    /// <summary>A sprite from assets/sprites by file name (no ".png"), or null when the file isn't there.</summary>
    public Texture2D? TryTexture(string file)
    {
        if (!sheetCache.TryGetValue(file, out bool exists))
            sheetCache[file] = exists = File.Exists(SpritePath(file));
        return exists ? Game1.content.Load<Texture2D>(AssetPrefix + file) : null;
    }

    private readonly Dictionary<string, bool> sheetCache = new();

    /// <summary>Draws one frame with its anchor at <paramref name="local"/> (screen position).</summary>
    public void DrawFrame(SpriteBatch b, StripDef strip, int frame, Vector2 local, float scale, Color color, bool flip, float depth, float rotation = 0, Vector2? stretch = null)
    {
        var src = new Rectangle((strip.Start + frame) * strip.FrameWidth, 0, strip.FrameWidth, strip.FrameHeight);
        Vector2 s = (stretch ?? Vector2.One) * scale;
        Vector2 origin = new(flip ? strip.FrameWidth - strip.AnchorX : strip.AnchorX, strip.AnchorY);
        b.Draw(Texture(strip), local, src, color, rotation, origin, s, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, depth);
    }

    /// <summary>Plays a one-shot strip at a world position for every player in the location (host only).</summary>
    public void Broadcast(GameLocation location, ArtDef art, string stripName, Vector2 worldAnchor, bool flip = false, Color? color = null, float rotation = 0, float scale = 1)
    {
        if (!art.Strips.TryGetValue(stripName, out var strip) || strip.Frames == 0)
            return;
        // Temporary sprites use one interval for every frame: use the strip's average.
        float interval = strip.DurationMs / (float)strip.Frames;
        scale *= art.Scale * strip.Scale;
        Vector2 topLeft = worldAnchor - new Vector2(strip.AnchorX, strip.AnchorY) * scale;
        var sprite = new TemporaryAnimatedSprite(AssetName(strip), new Rectangle(strip.Start * strip.FrameWidth, 0, strip.FrameWidth, strip.FrameHeight),
            interval, strip.Frames, 0, topLeft, false, flip)
        {
            scale = scale,
            color = color ?? Color.White,
            layerDepth = Math.Max(0f, (worldAnchor.Y + 4) / 10000f),
            rotation = rotation,
        };
        Game1.Multiplayer.broadcastSprites(location, sprite);
    }

    private string SpritePath(string file) => Path.Combine(helper.DirectoryPath, "assets", "sprites", file + ".png");

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.BaseName.StartsWith(AssetPrefix, StringComparison.OrdinalIgnoreCase))
            return;
        string file = e.NameWithoutLocale.BaseName[AssetPrefix.Length..];
        if (file.IndexOfAny(new[] { '/', '\\' }) >= 0 || !File.Exists(SpritePath(file)))
            return;
        e.LoadFromModFile<Texture2D>($"assets/sprites/{file}.png", AssetLoadPriority.Exclusive);
    }
}
