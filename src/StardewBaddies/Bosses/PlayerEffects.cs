using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buffs;

namespace StardewBaddies.Bosses;

/// <summary>
/// Effects on players from boss attacks that have to run on that player's own game: a buff, a freeze or a pull on a
/// farmhand only sticks when their game does it, so the host sends them a message.
/// </summary>
internal static class PlayerEffects
{
    private const string MessageSlow = "Slow";
    private const string MessageFreeze = "Freeze";
    private const string MessageGrab = "Grab";
    private const string MessageRelease = "Release";
    private const string MessagePull = "Pull";
    private const string MessageWriggled = "Wriggled";
    private const string BuffId = Ids.Prefix + "_Muddy";
    private const string DizzyId = Ids.Prefix + "_Dizzy";

    /// <summary>Direction presses that wriggle you out of a grab when you're on your own.</summary>
    public const int WrigglePresses = 6;

    private sealed record PullMessage(float X, float Y, int Ms, float Speed, int[] Safe);

    private static IModHelper helper = null!;

    // This player's own game.
    private static bool grabbed;
    private static int grabLeftMs, wriggles;
    private static int pullLeftMs;
    private static Vector2 pullTo;
    private static float pullSpeed;
    private static HashSet<Point> pullSafe = new();

    // Log walls: where this player last stood clear of them, and the walls last read from the boss.
    private static Vector2? clearOfWalls;
    private static string wallsRaw = "";
    private static readonly HashSet<Point> walls = new();

    /// <summary>Host: players who wriggled free since the boss last looked.</summary>
    private static readonly HashSet<long> wriggledFree = new();

    public static void Register(IModHelper modHelper)
    {
        helper = modHelper;
        helper.Events.Multiplayer.ModMessageReceived += OnMessage;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => { grabbed = false; pullLeftMs = 0; wriggledFree.Clear(); };
    }

    /// <summary>Slows <paramref name="who"/> for <paramref name="ms"/> (mud, splashes, ink). Refreshes an existing slow.</summary>
    public static void Slow(Farmer who, int ms)
    {
        if (ms <= 0)
            return;
        if (who.IsLocalPlayer)
            ApplySlow(ms);
        else
            Send(who, ms, MessageSlow);
    }

    /// <summary>Stared at: can't move for <paramref name="ms"/>, then a little dizzy (slow) for as long again.</summary>
    public static void Freeze(Farmer who, int ms)
    {
        if (who.IsLocalPlayer)
            ApplyFreeze(ms);
        else
            Send(who, ms, MessageFreeze);
    }

    /// <summary>Held by a tentacle for up to <paramref name="ms"/>, until <see cref="Release"/> or they wriggle free.</summary>
    public static void Grab(Farmer who, int ms)
    {
        if (who.IsLocalPlayer)
            ApplyGrab(ms);
        else
            Send(who, ms, MessageGrab);
    }

    public static void Release(Farmer who)
    {
        if (who.IsLocalPlayer)
            ApplyRelease();
        else
            Send(who, 0, MessageRelease);
    }

    /// <summary>Drags <paramref name="who"/> toward <paramref name="to"/> (world pixels) for a while, unless they stand on a safe tile.</summary>
    public static void Pull(Farmer who, Vector2 to, int ms, float speed, IEnumerable<Point> safe)
    {
        var msg = new PullMessage(to.X, to.Y, ms, speed, safe.SelectMany(p => new[] { p.X, p.Y }).ToArray());
        if (who.IsLocalPlayer)
            ApplyPull(msg);
        else
            Send(who, msg, MessagePull);
    }

    /// <summary>Host: true once (and forgets it) when this player wriggled out of a grab.</summary>
    public static bool TakeWriggled(Farmer who) => wriggledFree.Remove(who.UniqueMultiplayerID);

    private static void Send<T>(Farmer who, T message, string type)
        => helper.Multiplayer.SendMessage(message, type, new[] { Ids.Prefix }, new[] { who.UniqueMultiplayerID });

    private static void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID != Ids.Prefix)
            return;
        switch (e.Type)
        {
            case MessageSlow: ApplySlow(e.ReadAs<int>()); break;
            case MessageFreeze: ApplyFreeze(e.ReadAs<int>()); break;
            case MessageGrab: ApplyGrab(e.ReadAs<int>()); break;
            case MessageRelease: ApplyRelease(); break;
            case MessagePull: ApplyPull(e.ReadAs<PullMessage>()); break;
            case MessageWriggled when Context.IsMainPlayer: wriggledFree.Add(e.FromPlayerID); break;
        }
    }

    private static void ApplySlow(int ms)
    {
        var player = Game1.player;
        if (player.buffs.AppliedBuffs.TryGetValue(BuffId, out var old) && old.millisecondsDuration >= ms)
            return;
        player.applyBuff(new Buff(BuffId, displayName: "Muddy", duration: ms, iconTexture: Game1.buffsIcons, iconSheetIndex: 13,
            effects: new BuffEffects { Speed = { -2 } }, isDebuff: true, description: "Covered in mud. Slower for a moment."));
    }

    private static void ApplyFreeze(int ms)
    {
        Game1.player.freezePause = Math.Max(Game1.player.freezePause, ms);
        Game1.player.Halt();
        Game1.player.applyBuff(new Buff(DizzyId, displayName: "Dizzy", duration: ms * 2, iconTexture: Game1.buffsIcons, iconSheetIndex: 26,
            effects: new BuffEffects { Speed = { -1 } }, isDebuff: true, description: "You looked. It looked back."));
    }

    private static void ApplyGrab(int ms)
    {
        grabbed = true;
        grabLeftMs = ms;
        wriggles = 0;
        Game1.player.Halt();
        Game1.addHUDMessage(new HUDMessage($"Grabbed! Press a direction {WrigglePresses} times to wriggle free.") { noIcon = true });
    }

    private static void ApplyRelease()
    {
        if (!grabbed)
            return;
        grabbed = false;
        Game1.player.freezePause = 0;
        Game1.player.CanMove = true;
    }

    private static void ApplyPull(PullMessage msg)
    {
        pullTo = new Vector2(msg.X, msg.Y);
        pullLeftMs = msg.Ms;
        pullSpeed = msg.Speed;
        pullSafe = new HashSet<Point>();
        for (int i = 0; i + 1 < msg.Safe.Length; i += 2)
            pullSafe.Add(new Point(msg.Safe[i], msg.Safe[i + 1]));
    }

    private static void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || !Game1.shouldTimePass())
            return;
        int ms = Math.Clamp(Game1.currentGameTime?.ElapsedGameTime.Milliseconds ?? 16, 1, 100);
        var player = Game1.player;
        if (grabbed)
        {
            grabLeftMs -= ms;
            if (grabLeftMs <= 0)
                ApplyRelease();
            else
                player.freezePause = Math.Max(player.freezePause, 120);
        }
        BlockWalls(player);
        if (pullLeftMs > 0)
        {
            pullLeftMs -= ms;
            Vector2 d = pullTo - player.getStandingPosition();
            if (!pullSafe.Contains(player.TilePoint) && d.Length() > 48)
            {
                d.Normalize();
                player.Position += d * pullSpeed * ms / 16f;
            }
        }
    }

    /// <summary>Log walls (boss marks of kind "wall") can't be walked into: step back to where you were clear of them.</summary>
    private static void BlockWalls(Farmer player)
    {
        string raw = "";
        foreach (var npc in player.currentLocation?.characters ?? new Netcode.NetCollection<NPC>())
            if (npc is StardewValley.Monsters.Monster m && m.modData.TryGetValue(Ids.KeyMarks, out string marks) && (marks.Contains("wall,") || marks.Contains("block,")))
            {
                raw = marks;
                break;
            }
        if (raw != wallsRaw)
        {
            wallsRaw = raw;
            walls.Clear();
            foreach (string mark in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = mark.Split(',');
                if (p.Length == 3 && p[0] is "wall" or "block" && int.TryParse(p[1], out int x) && int.TryParse(p[2], out int y))
                    walls.Add(new Point(x, y));
            }
        }
        if (walls.Count == 0)
        {
            clearOfWalls = null;
            return;
        }
        bool Inside(Rectangle box)
        {
            foreach (var w in walls)
                if (box.Intersects(new Rectangle(w.X * Game1.tileSize + 4, w.Y * Game1.tileSize + 4, Game1.tileSize - 8, Game1.tileSize - 8)))
                    return true;
            return false;
        }
        if (!Inside(player.GetBoundingBox()))
            clearOfWalls = player.Position;
        else if (clearOfWalls is { } back && Vector2.Distance(back, player.Position) < Game1.tileSize)
            player.Position = back; // walked into it: back out (a wall that rose on top of you lets you leave)
    }

    private static void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!grabbed || !IsDirection(e.Button))
            return;
        if (++wriggles < WrigglePresses)
        {
            Game1.playSound("leafrustle");
            return;
        }
        ApplyRelease();
        Game1.playSound("slosh");
        if (Context.IsMainPlayer)
            wriggledFree.Add(Game1.player.UniqueMultiplayerID);
        else
            helper.Multiplayer.SendMessage(0, MessageWriggled, new[] { Ids.Prefix }, new[] { Game1.MasterPlayer.UniqueMultiplayerID });
    }

    private static bool IsDirection(SButton b)
    {
        if (b is SButton.DPadUp or SButton.DPadDown or SButton.DPadLeft or SButton.DPadRight
            or SButton.LeftThumbstickUp or SButton.LeftThumbstickDown or SButton.LeftThumbstickLeft or SButton.LeftThumbstickRight)
            return true;
        if (!b.TryGetKeyboard(out var key))
            return false;
        var o = Game1.options;
        return o.doesInputListContain(o.moveUpButton, key) || o.doesInputListContain(o.moveDownButton, key)
            || o.doesInputListContain(o.moveLeftButton, key) || o.doesInputListContain(o.moveRightButton, key);
    }
}
