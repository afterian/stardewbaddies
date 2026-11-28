using StardewBaddies.Core;

namespace StardewBaddies;

/// <summary>Item IDs and modData keys. Everything is prefixed with the mod's unique ID.</summary>
internal static class Ids
{
    public const string Prefix = BuildInfo.UniqueId;

    public const string MudmawCore = Prefix + "_MudmawCore";
    public const string EliteEssence = Prefix + "_EliteEssence";

    // Synced boss state on the monster's modData (host writes, everyone reads).
    public const string KeyBoss = Prefix + "/Boss";
    public const string KeyState = Prefix + "/State";
    public const string KeyAttack = Prefix + "/Attack";
    public const string KeyElapsed = Prefix + "/Elapsed";
    public const string KeyZones = Prefix + "/Zones";
    public const string KeyDir = Prefix + "/Dir";
    public const string KeyMaxHealth = Prefix + "/MaxHealth";
    public const string KeyPoise = Prefix + "/Poise";
    public const string KeyAir = Prefix + "/Air";
    public const string KeyHoldScale = Prefix + "/HoldScale";
    public const string KeyMoving = Prefix + "/Moving";

    /// <summary>On a boss's add: the boss id it belongs to (its art draws the add).</summary>
    public const string KeyAddOf = Prefix + "/AddOf";

    // Save data on the main player.
    public static string KeyLastKill(string bossId) => $"{Prefix}/LastKill/{bossId}";
}
