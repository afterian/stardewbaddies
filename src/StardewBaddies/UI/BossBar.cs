using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewBaddies.Bosses;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Rendering;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Monsters;

namespace StardewBaddies.UI;

/// <summary>Boss name, health bar and thin stagger bar at the top of the screen while a boss is awake nearby.</summary>
internal sealed class BossBar
{
    private readonly BossRegistry registry;

    public BossBar(BossRegistry registry) => this.registry = registry;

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
            DrawBar(b, v, m);
            return; // one bar at a time
        }
    }

    private static void DrawBar(SpriteBatch b, BossView v, Monster m)
    {
        int screenW = Game1.uiViewport.Width;
        int width = Math.Min(640, screenW - 128);
        int centerX = screenW / 2;
        int x = centerX - width / 2;
        int y = 72;

        Vector2 nameSize = Game1.dialogueFont.MeasureString(v.Def.Name);
        Utility.drawTextWithShadow(b, v.Def.Name, Game1.dialogueFont, new Vector2(centerX - nameSize.X / 2, y - nameSize.Y - 4), Game1.textColor);

        IClickableMenu.drawTextureBox(b, Game1.menuTexture, new Rectangle(0, 256, 60, 60), x - 12, y - 8, width + 24, 40, Color.White, drawShadow: false);
        double hp = Math.Clamp(m.Health / (double)Math.Max(1, v.MaxHealth), 0, 1);
        b.Draw(Game1.staminaRect, new Rectangle(x, y + 4, width, 16), new Color(60, 20, 20));
        Color fill = v.Beat == StardewBaddies.Core.Combat.Beat.Recovery || v.State == BossState.Staggered ? new Color(240, 190, 60) : new Color(200, 40, 40);
        b.Draw(Game1.staminaRect, new Rectangle(x, y + 4, (int)(width * hp), 16), fill);
        b.Draw(Game1.staminaRect, new Rectangle(x, y + 22, (int)(width * Math.Clamp(v.Poise, 0, 1)), 4), Color.LightYellow);
    }
}
