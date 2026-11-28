using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Scaling;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Extensions;
using StardewValley.Locations;
using StardewValley.Monsters;
using StardewValley.Objects;

namespace StardewBaddies.Bosses;

/// <summary>Host-side: spawns mine bosses, seals and restores their chests, runs every live boss, records kills.</summary>
internal sealed class BossManager
{
    private readonly IMonitor monitor;
    private readonly Func<ModConfig> config;
    private readonly BossRegistry registry;
    private readonly Rendering.ArtRegistry arts;
    private readonly List<BossController> live = new();
    private readonly ConditionalWeakTable<MineShaft, FloorState> floors = new();

    private sealed class FloorState
    {
        public BossController? Boss;
        public readonly Dictionary<Vector2, StardewValley.Object> SealedChests = new();
    }

    public BossManager(IMonitor monitor, Func<ModConfig> config, BossRegistry registry, Rendering.ArtRegistry arts)
    {
        this.arts = arts;
        this.monitor = monitor;
        this.config = config;
        this.registry = registry;
    }

    public IReadOnlyList<BossController> Live => live;

    /// <summary>Any boss this manager spawned has died (after its own Died handlers). Rewards hook in here.</summary>
    public event Action<BossController>? Killed;

    public BossController? ControllerFor(Monster m) => live.FirstOrDefault(c => c.Monster == m);

    /// <summary>The last few bosses that finished (died or left), so a test can still read what happened at the end.</summary>
    private readonly List<BossController> recent = new();

    /// <summary>The live controller, or one that just finished (its event log: "died", its drops).</summary>
    public BossController? ControllerOrRecentFor(Monster m) => ControllerFor(m) ?? recent.LastOrDefault(c => c.Monster == m);

    /// <summary>Call every tick on the host.</summary>
    public void Update(int elapsedMs)
    {
        if (!Context.IsMainPlayer || !config().Enabled)
            return;

        if (config().MineBosses)
            foreach (MineShaft mine in MineShaft.activeMines.ToList())
                if (mine.farmers.Any())
                    CheckMineFloor(mine);

        foreach (var c in live.ToList())
        {
            if (!c.Location.farmers.Any())
                continue; // nobody watching: pause
            c.Update(elapsedMs);
            if (c.Finished)
            {
                live.Remove(c);
                recent.Add(c);
                if (recent.Count > 8)
                    recent.RemoveAt(0);
            }
        }
    }

    private void CheckMineFloor(MineShaft mine)
    {
        if (floors.TryGetValue(mine, out _))
            return;
        var state = floors.GetOrCreateValue(mine);
        BossDef? def = registry.ForMineLevel(mine.mineLevel);
        if (def == null || !IsDue(def))
            return;

        // Seal the vanilla treasure chest(s) until the boss dies.
        foreach (var pair in mine.objects.Pairs.ToList())
            if (pair.Value is Chest { playerChest.Value: false })
            {
                state.SealedChests[pair.Key] = pair.Value;
                mine.objects.Remove(pair.Key);
            }

        Vector2 tile = FindArenaTile(mine);
        state.Boss = Spawn(def, mine, tile);
        state.Boss.Died += c => OnMineBossDied(c, mine, state);
        if (state.SealedChests.Count > 0)
            Game1.addHUDMessage(new HUDMessage($"{def.Name.Split(',')[0]} is guarding the treasure chest.") { noIcon = true });
        monitor.Log($"Spawned {def.Id} on mine floor {mine.mineLevel} at {tile}; sealed {state.SealedChests.Count} chest(s).", LogLevel.Trace);
    }

    public BossController Spawn(BossDef def, GameLocation location, Vector2 tile)
    {
        var c = new BossController(monitor, arts, def, Difficulty.For(config().Difficulty), location, tile, seed: Game1.random.Next());
        live.Add(c);
        c.Died += x => Killed?.Invoke(x);
        return c;
    }

    private void OnMineBossDied(BossController c, MineShaft mine, FloorState state)
    {
        c.DropLoot();
        foreach (var (tile, chest) in state.SealedChests)
        {
            mine.objects[tile] = chest;
            Game1.Multiplayer.broadcastSprites(mine, new TemporaryAnimatedSprite(10, tile * Game1.tileSize, Color.SaddleBrown) { interval = 80f });
        }
        if (state.SealedChests.Count > 0)
        {
            mine.playSound("newArtifact");
            Game1.addHUDMessage(new HUDMessage("The treasure chest is free.") { noIcon = true });
        }
        state.SealedChests.Clear();
        RecordKill(c.Def.Id);
    }

    private static int Today => Game1.Date.TotalDays;

    public bool IsDue(BossDef def)
    {
        int? last = Game1.MasterPlayer.modData.TryGetValue(Ids.KeyLastKill(def.Id), out string raw) && int.TryParse(raw, out int day) ? day : null;
        return RespawnRule.IsDue(last, Today, config().BossRespawn);
    }

    public void RecordKill(string bossId) => Game1.MasterPlayer.modData[Ids.KeyLastKill(bossId)] = Today.ToString();

    public void ResetKill(string bossId) => Game1.MasterPlayer.modData.Remove(Ids.KeyLastKill(bossId));

    /// <summary>The open tile nearest the map's centre, so the fight has room.</summary>
    private static Vector2 FindArenaTile(GameLocation location)
    {
        var back = location.map.RequireLayer("Back");
        Vector2 center = new(back.LayerWidth / 2, back.LayerHeight / 2);
        Vector2 best = Game1.player.Tile;
        double bestScore = double.MaxValue;
        for (int y = 1; y < back.LayerHeight - 1; y++)
            for (int x = 1; x < back.LayerWidth - 1; x++)
            {
                var t = new Vector2(x, y);
                if (!IsOpen(location, t))
                    continue;
                int open = 0;
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (IsOpen(location, new Vector2(x + dx, y + dy)))
                            open++;
                double score = Vector2.Distance(t, center) - open * 0.6;
                if (score < bestScore) { bestScore = score; best = t; }
            }
        return best;
    }

    private static bool IsOpen(GameLocation location, Vector2 tile)
        => location.isTileOnMap(tile) && location.CanSpawnCharacterHere(tile);

    /// <summary>Forgets all floors and bosses (new day, returning to title).</summary>
    public void Clear()
    {
        live.Clear();
        floors.Clear();
    }
}
