using StardewBaddies.Core;

namespace StardewBaddies;

/// <summary>Item IDs and modData keys. Everything is prefixed with the mod's unique ID.</summary>
internal static class Ids
{
    public const string Prefix = BuildInfo.UniqueId;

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
    public const string KeyPhase = Prefix + "/Phase";
    public const string KeyBroken = Prefix + "/Broken";
    public const string KeyFlinchMs = Prefix + "/FlinchMs";
    public const string KeyDashFrom = Prefix + "/DashFrom";

    /// <summary>Multi-body bosses: the member doing the current attack (empty = all of them).</summary>
    public const string KeyLead = Prefix + "/Lead";

    public const string KeyHeld = Prefix + "/Held";
    public const string KeyHeldMs = Prefix + "/HeldMs";

    /// <summary>Marks on the ground near a boss ("kind,x,y;..."): mud patches, placed snares and lures.</summary>
    public const string KeyMarks = Prefix + "/Marks";

    /// <summary>On a world boss: clue tiles ("x,y,kind;...") leading to it.</summary>
    public const string KeyClues = Prefix + "/Clues";

    /// <summary>On a boss's add: the boss id it belongs to (its art draws the add).</summary>
    public const string KeyAddOf = Prefix + "/AddOf";

    /// <summary>Hunter's kit items.</summary>
    public const string SnareItem = "(O)" + Prefix + "_Snare";
    public const string LureItem = "(O)" + Prefix + "_SmellyLure";

    // Save data on the main player.
    public static string KeyLastKill(string bossId) => $"{Prefix}/LastKill/{bossId}";

    /// <summary>Main player: the world boss due on a day ("day:bossId").</summary>
    public const string KeyWorldBossDay = Prefix + "/WorldBossDay";
}
