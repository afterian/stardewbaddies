using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buffs;

namespace StardewBaddies.Bosses;

/// <summary>
/// Effects on players from boss attacks that have to run on that player's own game: a buff on a farmhand only
/// sticks when their game adds it, so the host sends them a message.
/// </summary>
internal static class PlayerEffects
{
    private const string MessageSlow = "Slow";
    private const string BuffId = Ids.Prefix + "_Muddy";

    private static IModHelper helper = null!;

    public static void Register(IModHelper modHelper)
    {
        helper = modHelper;
        helper.Events.Multiplayer.ModMessageReceived += OnMessage;
    }

    /// <summary>Slows <paramref name="who"/> for <paramref name="ms"/> (mud, splashes). Refreshes an existing slow.</summary>
    public static void Slow(Farmer who, int ms)
    {
        if (ms <= 0)
            return;
        if (who.IsLocalPlayer)
            ApplySlow(ms);
        else
            helper.Multiplayer.SendMessage(ms, MessageSlow, new[] { Ids.Prefix }, new[] { who.UniqueMultiplayerID });
    }

    private static void OnMessage(object? sender, ModMessageReceivedEventArgs e)
    {
        if (e.FromModID == Ids.Prefix && e.Type == MessageSlow)
            ApplySlow(e.ReadAs<int>());
    }

    private static void ApplySlow(int ms)
    {
        var player = Game1.player;
        if (player.buffs.AppliedBuffs.TryGetValue(BuffId, out var old) && old.millisecondsDuration >= ms)
            return;
        player.applyBuff(new Buff(BuffId, displayName: "Muddy", duration: ms, iconTexture: Game1.buffsIcons, iconSheetIndex: 13,
            effects: new BuffEffects { Speed = { -2 } }, isDebuff: true, description: "Covered in mud. Slower for a moment."));
    }
}
