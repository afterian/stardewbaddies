using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using StardewBaddies.Bosses;
using StardewBaddies.Content;
using StardewBaddies.Core.Scaling;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Monsters;

namespace StardewBaddies;

/// <summary>
/// Stardew Baddies' API for other mods (<c>helper.ModRegistry.GetApi&lt;T&gt;("afterian.StardewBaddies")</c>). It's the
/// boss arena's test hooks: Mod Master's boss trials spawn a boss, force each attack, watch its beats and zones, and
/// check what happens. Everything is host-only (the host runs the bosses); calls on a farmhand do nothing.
/// <para>Keep the signatures stable: Mod Master has its own copy of this interface. Add methods rather than change them.</para>
/// </summary>
public interface IStardewBaddiesApi
{
    /// <summary>Version of this API (bumped when methods are added).</summary>
    int ApiVersion { get; }

    /// <summary>Every boss loaded from assets/bosses.</summary>
    string[] GetBossIds();

    /// <summary>A boss's data as loaded (the boss file with every default filled in), as JSON. Null if unknown.</summary>
    string? GetBossJson(string bossId);

    /// <summary>The difficulty new bosses spawn at: Relaxed, Normal or Souls.</summary>
    string GetDifficulty();

    /// <summary>Sets the difficulty new bosses spawn at, for this session only (not saved to config.json). False if not a level.</summary>
    bool SetDifficulty(string level);

    /// <summary>Spawns a boss (asleep) on a tile. Its drops fall when it dies. Null if unknown.</summary>
    Monster? SpawnBoss(string bossId, GameLocation location, int tileX, int tileY);

    /// <summary>Brings a world boss out today as its day would: its spot, its clue trail, its drops and kill record. Null if not a world boss.</summary>
    Monster? SpawnWorldBoss(string bossId);

    /// <summary>Forgets a boss's last kill, so a mine boss is back on its floor next time.</summary>
    void ResetKill(string bossId);

    /// <summary>True when the host has a kill on record for this boss.</summary>
    bool IsKillRecorded(string bossId);

    /// <summary>True when the local player knows every recipe the boss teaches.</summary>
    bool KnowsRewards(string bossId);

    /// <summary>True when this boss monster is run by Stardew Baddies on this (host) game.</summary>
    bool IsControlled(Monster boss);

    /// <summary>Frozen: no AI, no movement, no contact damage, until unfrozen.</summary>
    void SetFrozen(Monster boss, bool frozen);

    /// <summary>Calm: starts no attack and no phase roar, but still moves, notices lures and walks into snares.</summary>
    void SetCalm(Monster boss, bool calm);

    /// <summary>The next attack (after the usual gap), whatever its phase, range or parts. False if it has no such attack.</summary>
    bool ForceNextAttack(Monster boss, string attackId);

    /// <summary>True when the boss would pick this attack on its own now (phase, parts).</summary>
    bool IsAttackAvailable(Monster boss, string attackId);

    /// <summary>"Asleep", "Idle", "Attacking", "Roaring", "Staggered", "Flinching", "Held:stuck-tree" ...</summary>
    string GetState(Monster boss);

    /// <summary>The attack (or roar) in progress, or "".</summary>
    string GetAttack(Monster boss);

    /// <summary>Its beat: Windup, Track, Hold, Strike, Recovery, or Done between attacks.</summary>
    string GetBeat(Monster boss);

    /// <summary>Phase reached: 0 before the first roar, 1 after it ...</summary>
    int GetPhase(Monster boss);

    /// <summary>Milliseconds since the current state (or attack) began.</summary>
    double GetElapsedMs(Monster boss);

    /// <summary>Multiplier on damage it takes right now (0 = can't be hurt).</summary>
    double GetDamageTakenMultiplier(Monster boss);

    /// <summary>The danger tiles of the attack in progress, as "x,y".</summary>
    string[] GetZoneTiles(Monster boss);

    /// <summary>The part a hit would land on now, or "".</summary>
    string GetExposedPart(Monster boss);

    /// <summary>Hits a part still needs (0 = broken, -1 = no such part).</summary>
    int GetPartHitsLeft(Monster boss, string partId);

    /// <summary>The boss's adds still alive.</summary>
    int GetAddCount(Monster boss);

    /// <summary>Stagger bar, 0 to 1.</summary>
    double GetPoise(Monster boss);

    /// <summary>Empties the stagger bar.</summary>
    void ResetPoise(Monster boss);

    /// <summary>Uses the Snare or Smelly Lure in the player's hand, as the tool button does. True when one went down.</summary>
    bool UseHuntersKit();

    /// <summary>Takes away the boss's marks on the ground (mud patches, snares and lures still lying there).</summary>
    void ClearGroundMarks(Monster boss);

    /// <summary>What's true for its attacks' When right now ("high-tide", "low-tide").</summary>
    string[] GetConditions(Monster boss);

    /// <summary>Stops (true) or restarts the boss's tide, if it has one.</summary>
    void SetTidePaused(Monster boss, bool paused);

    /// <summary>What happened since the last call ("attack-start:belly-flop", "strike:...", "phase:1", "state:Held:rest", "grab" ...). Still works for a moment after it died ("died", "drop:...").</summary>
    string[] TakeEvents(Monster boss);
}

/// <inheritdoc />
public sealed class BaddiesApi : IStardewBaddiesApi
{
    private readonly Func<ModConfig> config;
    private readonly BossRegistry registry;
    private readonly BossManager manager;
    private readonly WorldBossManager worldBosses;
    private readonly RewardRegistry rewards;
    private readonly HuntersKit kit;

    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };

    internal BaddiesApi(Func<ModConfig> config, BossRegistry registry, BossManager manager, WorldBossManager worldBosses, RewardRegistry rewards, HuntersKit kit)
    {
        this.config = config;
        this.registry = registry;
        this.manager = manager;
        this.worldBosses = worldBosses;
        this.rewards = rewards;
        this.kit = kit;
    }

    public int ApiVersion => 1;

    public string[] GetBossIds() => registry.All.Select(b => b.Id).ToArray();

    public string? GetBossJson(string bossId) => registry.Get(bossId) is { } def ? JsonSerializer.Serialize(def, Json) : null;

    public string GetDifficulty() => config().Difficulty.ToString();

    public bool SetDifficulty(string level)
    {
        if (!Enum.TryParse(level, ignoreCase: true, out DifficultyLevel parsed))
            return false;
        config().Difficulty = parsed;
        return true;
    }

    public Monster? SpawnBoss(string bossId, GameLocation location, int tileX, int tileY)
    {
        if (!Context.IsMainPlayer || registry.Get(bossId) is not { } def)
            return null;
        var c = manager.Spawn(def, location, new Vector2(tileX, tileY));
        c.Died += b => b.DropLoot();
        return c.Monster;
    }

    public Monster? SpawnWorldBoss(string bossId)
        => Context.IsMainPlayer && registry.Get(bossId) is { World: not null } def ? worldBosses.SpawnToday(def)?.Monster : null;

    public void ResetKill(string bossId)
    {
        if (Context.IsMainPlayer)
            manager.ResetKill(bossId);
    }

    public bool IsKillRecorded(string bossId) => Game1.MasterPlayer.modData.ContainsKey(Ids.KeyLastKill(bossId));

    public bool KnowsRewards(string bossId)
    {
        var set = rewards.ForBoss(bossId);
        return set != null && set.Items.Where(i => i.Recipe.Count > 0).All(i => Game1.player.craftingRecipes.ContainsKey(RewardRegistry.RecipeKey(i)));
    }

    private BossController? C(Monster boss) => boss == null ? null : manager.ControllerFor(boss);

    public bool IsControlled(Monster boss) => C(boss) != null;

    public void SetFrozen(Monster boss, bool frozen)
    {
        if (C(boss) is { } c)
            c.Frozen = frozen;
    }

    public void SetCalm(Monster boss, bool calm)
    {
        if (C(boss) is { } c)
            c.Brain.Calm = calm;
    }

    public bool ForceNextAttack(Monster boss, string attackId) => C(boss)?.Brain.ForceNext(attackId) ?? false;

    public bool IsAttackAvailable(Monster boss, string attackId)
        => C(boss) is { } c && c.Def.Attacks.FirstOrDefault(a => a.Id.Equals(attackId, StringComparison.OrdinalIgnoreCase)) is { } a
           && !a.FollowUpOnly && c.Brain.Available(a);

    public string GetState(Monster boss) => C(boss)?.StateText ?? "";

    public string GetAttack(Monster boss) => C(boss)?.Brain.Current?.Id ?? "";

    public string GetBeat(Monster boss) => C(boss)?.Brain.Beat.ToString() ?? "";

    public int GetPhase(Monster boss) => C(boss)?.Brain.Phase ?? 0;

    public double GetElapsedMs(Monster boss) => C(boss)?.Brain.Elapsed ?? 0;

    public double GetDamageTakenMultiplier(Monster boss) => C(boss)?.DamageTakenMultiplier ?? 1;

    public string[] GetZoneTiles(Monster boss) => C(boss)?.ZoneTilesNow().Select(p => $"{p.X},{p.Y}").ToArray() ?? Array.Empty<string>();

    public string GetExposedPart(Monster boss) => C(boss)?.ExposedPart?.Id ?? "";

    public int GetPartHitsLeft(Monster boss, string partId) => C(boss)?.Parts.HitsLeft(partId) ?? -1;

    public int GetAddCount(Monster boss) => C(boss)?.AddCount ?? 0;

    public double GetPoise(Monster boss) => C(boss)?.Brain.Stagger.Fraction ?? 0;

    public void ResetPoise(Monster boss) => C(boss)?.Brain.Stagger.Reset();

    public bool UseHuntersKit() => Context.IsWorldReady && kit.TryUse();

    public string[] GetConditions(Monster boss) => C(boss)?.Brain.Conditions.ToArray() ?? Array.Empty<string>();

    public void SetTidePaused(Monster boss, bool paused)
    {
        if (C(boss) is { } c)
            c.TidePaused = paused;
    }

    public void ClearGroundMarks(Monster boss) => C(boss)?.ClearMarks();

    public string[] TakeEvents(Monster boss) => (boss == null ? null : manager.ControllerOrRecentFor(boss))?.TakeEvents() ?? Array.Empty<string>();
}
