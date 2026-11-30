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

    /// <summary>The tide: "low" or "high", then ",warn" while it's about to turn, then the progress through it (0-100).</summary>
    public const string KeyTide = Prefix + "/Tide";

    /// <summary>Zone tiles that are safe this attack ("x,y;..."): behind rocks, in safe rings.</summary>
    public const string KeyZoneSkip = Prefix + "/ZoneSkip";

    /// <summary>The player held by a grab (multiplayer id), or empty.</summary>
    public const string KeyGrab = Prefix + "/Grab";

    /// <summary>The player wearing the freed part (the sea star on their head).</summary>
    public const string KeyRider = Prefix + "/Rider";

    /// <summary>The part whose break caused the current flinch.</summary>
    public const string KeyFlinchPart = Prefix + "/FlinchPart";

    /// <summary>On a reflection: the boss id it copies (drawn like the boss, pops when hit).</summary>
    public const string KeyDecoyOf = Prefix + "/DecoyOf";

    /// <summary>On a world boss: clue tiles ("x,y,kind;...") leading to it.</summary>
    public const string KeyClues = Prefix + "/Clues";

    /// <summary>On a boss's add: the boss id it belongs to (its art draws the add).</summary>
    public const string KeyAddOf = Prefix + "/AddOf";

    /// <summary>On a helper carrying to a boss's meter (a beaver apprentice): the boss id.</summary>
    public const string KeyCarrierOf = Prefix + "/CarrierOf";

    /// <summary>A boss's meter: "percent,sections,tileX,tileY" (the Foreman's dam).</summary>
    public const string KeyMeter = Prefix + "/Meter";

    /// <summary>On a helper our code moves: "1" while it walks, "0" while it stands (cheering).</summary>
    public const string KeyAddMoving = Prefix + "/AddMoving";

    /// <summary>On a boss's partner (Doctor Drizzle): the boss id. Our code moves it and BossRenderer draws it.</summary>
    public const string KeyPartnerOf = Prefix + "/PartnerOf";

    /// <summary>On a partner: what it's doing (idle, walk, hop, repair, pocket).</summary>
    public const string KeyPartnerState = Prefix + "/PartnerState";

    /// <summary>On a boss with a partner: "engine" or "partner" once that one is down, else empty.</summary>
    public const string KeyDown = Prefix + "/Down";

    /// <summary>On a boss with a partner: the partner's "health,max", for the name bar.</summary>
    public const string KeyPartnerHealth = Prefix + "/PartnerHealth";

    /// <summary>On a boss with a weather dial: "Rain+Storm;Wind;warn;percent" (on now, next, about to turn, progress).</summary>
    public const string KeyWeather = Prefix + "/Weather";

    /// <summary>
    /// For outside tools (Mod Master's fight bot): every tile the current attack will hit ("x,y;..."), empty when
    /// there's no attack, and the beat with the ms left in it ("Hold,640"; "Done,0" when there's no attack). Keep
    /// these names and formats stable.
    /// </summary>
    public const string KeyZoneTiles = Prefix + "/ZoneTiles";
    public const string KeyBeat = Prefix + "/Beat";

    // Elites (host writes, everyone reads).
    /// <summary>On a monster: "" = rolled normal, else the elite roll ("volatile,frost|Name").</summary>
    public const string KeyElite = Prefix + "/Elite";

    /// <summary>On a monster our code made (a split copy, a summoned friend): never rolls as an elite.</summary>
    public const string KeyEliteSpawned = Prefix + "/EliteSpawned";

    /// <summary>On a warded elite: "1" while its bubble is up.</summary>
    public const string KeyEliteWard = Prefix + "/EliteWard";

    /// <summary>On a volatile elite: "1" while it charges a bolt.</summary>
    public const string KeyEliteCharge = Prefix + "/EliteCharge";

    /// <summary>On a location: its elite hazards (see Core.Elites.Hazard.SerializeAll).</summary>
    public const string KeyEliteHazards = Prefix + "/EliteHazards";

    public const string EliteEssence = "(O)" + Prefix + "_EliteEssence";

    /// <summary>Hunter's kit items.</summary>
    public const string SnareItem = "(O)" + Prefix + "_Snare";
    public const string LureItem = "(O)" + Prefix + "_SmellyLure";

    // Save data on the main player.
    public static string KeyLastKill(string bossId) => $"{Prefix}/LastKill/{bossId}";

    /// <summary>Main player: the world boss due on a day ("day:bossId").</summary>
    public const string KeyWorldBossDay = Prefix + "/WorldBossDay";
}
