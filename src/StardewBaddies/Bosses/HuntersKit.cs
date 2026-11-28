using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies.Bosses;

/// <summary>
/// The Snare and the Smelly Lure: use one (the tool or action button while holding it) next to a world boss and it
/// goes down on the tile in front of you. The host's boss handles the rest (see BossController.PlaceKit).
/// </summary>
internal sealed class HuntersKit
{
    private const string MessageType = "PlaceKit";

    private sealed record KitMessage(string Location, string Kind, int X, int Y);

    private readonly IModHelper helper;
    private readonly BossRegistry registry;
    private readonly BossManager manager;

    public HuntersKit(IModHelper helper, BossRegistry registry, BossManager manager)
    {
        this.helper = helper;
        this.registry = registry;
        this.manager = manager;
    }

    public void Register()
    {
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.Multiplayer.ModMessageReceived += OnMessage;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Context.IsPlayerFree || !(e.Button.IsUseToolButton() || e.Button.IsActionButton()))
            return;
        if (KindInHand() == null)
            return;
        helper.Input.Suppress(e.Button);
        TryUse();
    }

    private static string? KindInHand() => Game1.player.ActiveObject?.QualifiedItemId switch
    {
        Ids.SnareItem => "snare",
        Ids.LureItem => "lure",
        _ => null,
    };

    /// <summary>
    /// Uses the Snare or Smelly Lure in the player's hand: it goes down on the tile in front of them, if a world boss
    /// is around. What the button does; the play-tester's boss trials call it too. True when one was put down.
    /// </summary>
    public bool TryUse()
    {
        string? kind = KindInHand();
        if (kind == null)
            return false;
        GameLocation location = Game1.currentLocation;
        if (!location.characters.Any(c => c is Monster m && registry.DefOf(m)?.World != null))
        {
            Game1.showRedMessage(kind == "snare" ? "Save it for something big." : "Nothing big around to lure.");
            return false;
        }
        Point tile = Game1.player.TilePoint + Game1.player.FacingDirection switch
        {
            0 => new Point(0, -1),
            1 => new Point(1, 0),
            3 => new Point(-1, 0),
            _ => new Point(0, 1),
        };
        Game1.player.reduceActiveItemByOne();
        location.playSound("dirtyHit");
        if (Context.IsMainPlayer)
            Place(location, kind, tile);
        else
            helper.Multiplayer.SendMessage(new KitMessage(location.NameOrUniqueName, kind, tile.X, tile.Y), MessageType,
                new[] { Ids.Prefix }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
        return true;
    }

    private void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Context.IsMainPlayer || e.FromModID != Ids.Prefix || e.Type != MessageType)
            return;
        var msg = e.ReadAs<KitMessage>();
        if (Game1.getLocationFromName(msg.Location) is { } location)
            Place(location, msg.Kind, new Point(msg.X, msg.Y));
    }

    private void Place(GameLocation location, string kind, Point tile)
        => manager.Live.FirstOrDefault(c => c.Location == location && c.Def.World != null && !c.Finished)?.PlaceKit(kind, tile);
}
