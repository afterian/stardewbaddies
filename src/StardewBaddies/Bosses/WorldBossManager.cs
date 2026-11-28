using Microsoft.Xna.Framework;
using StardewValley.Extensions;
using StardewBaddies.Core.Bosses;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace StardewBaddies.Bosses;

/// <summary>
/// World bosses: each evening the host may roll one for tomorrow. Everyone gets the sighting letter in the morning,
/// the boss grazes in its spot all day with a trail of clues leading to it, and it's gone (removed before saving)
/// at the end of the day. Only one at a time; the fight is optional.
/// </summary>
internal sealed class WorldBossManager
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly Func<ModConfig> config;
    private readonly BossRegistry registry;
    private readonly BossManager manager;
    private BossController? today;

    /// <summary>Due today but only comes out later (at night).</summary>
    private BossDef? waiting;

    public WorldBossManager(IModHelper helper, IMonitor monitor, Func<ModConfig> config, BossRegistry registry, BossManager manager)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.config = config;
        this.registry = registry;
        this.manager = manager;
    }

    public static string MailKey(string bossId) => $"{Ids.Prefix}_Sighting_{bossId}";

    public IEnumerable<BossDef> WorldBosses => registry.All.Where(b => b.World != null);

    public void Register()
    {
        helper.Events.GameLoop.DayStarted += (_, _) => OnDayStarted();
        helper.Events.GameLoop.DayEnding += (_, _) => OnDayEnding();
        helper.Events.GameLoop.TimeChanged += (_, e) =>
        {
            if (waiting is { } def && Context.IsMainPlayer && e.NewTime >= def.World!.FromTime)
            {
                waiting = null;
                SpawnToday(def);
            }
        };
        helper.Events.Content.AssetRequested += OnAssetRequested;
    }

    private static int Today => Game1.Date.TotalDays;

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo("Data/Mail"))
            return;
        e.Edit(asset =>
        {
            var data = asset.AsDictionary<string, string>().Data;
            foreach (var b in WorldBosses.Where(b => !string.IsNullOrWhiteSpace(b.World!.Letter)))
                data[MailKey(b.Id)] = b.World!.Letter;
        });
    }

    /// <summary>"day:bossId" scheduled on the main player.</summary>
    private (int Day, string Boss)? Scheduled
    {
        get
        {
            if (!Game1.MasterPlayer.modData.TryGetValue(Ids.KeyWorldBossDay, out string raw))
                return null;
            var p = raw.Split(':');
            return p.Length == 2 && int.TryParse(p[0], out int day) ? (day, p[1]) : null;
        }
        set
        {
            if (value is { } v)
                Game1.MasterPlayer.modData[Ids.KeyWorldBossDay] = $"{v.Day}:{v.Boss}";
            else
                Game1.MasterPlayer.modData.Remove(Ids.KeyWorldBossDay);
        }
    }

    private double DailyChance => config().WorldBossFrequency switch
    {
        WorldBossFrequency.Rare => 1 / 28.0,
        WorldBossFrequency.Frequent => 4 / 28.0,
        _ => 2 / 28.0,
    };

    private bool Unlocked(BossDef def) => Game1.MasterPlayer.deepestMineLevel >= def.World!.UnlockMineLevel;

    private void OnDayEnding()
    {
        if (!Context.IsMainPlayer || !config().Enabled || !config().WorldBosses)
            return;
        if (Scheduled is { } s && s.Day > Today)
            return; // one is already on its way
        int day = Game1.dayOfMonth % 28 + 1;
        Season season = day == 1 ? (Season)(((int)Game1.season + 1) % 4) : Game1.season;
        if (Utility.isFestivalDay(day, season))
            return;
        bool rainTomorrow = Game1.weatherForTomorrow is Game1.weather_rain or Game1.weather_lightning;
        var candidates = WorldBosses.Where(b => Unlocked(b) && (!b.World!.RainOnly || rainTomorrow)).ToList();
        if (candidates.Count == 0 || Game1.random.NextDouble() >= DailyChance)
            return;
        var pick = candidates[Game1.random.Next(candidates.Count)];
        Schedule(pick, Today + 1);
    }

    /// <summary>Queues a boss for a day, with the letter for everyone the morning it arrives.</summary>
    public void Schedule(BossDef def, int day)
    {
        Scheduled = (day, def.Id);
        Game1.addMailForTomorrow(MailKey(def.Id), noLetter: false, sendToEveryone: true);
        monitor.Log($"{def.Id} will show up on day {day}.", LogLevel.Trace);
    }

    private void OnDayStarted()
    {
        today = null;
        waiting = null;
        if (!Context.IsMainPlayer || !config().Enabled)
            return;
        if (Scheduled is not { } s)
            return;
        if (s.Day < Today)
        {
            Scheduled = null;
            return;
        }
        if (s.Day == Today && registry.Get(s.Boss) is { World: not null } def)
        {
            if (def.World.FromTime > Game1.timeOfDay)
                waiting = def;
            else
                SpawnToday(def);
        }
    }

    /// <summary>Puts the boss in its location now. Returns null when the location doesn't exist.</summary>
    public BossController? SpawnToday(BossDef def)
    {
        if (today is { Finished: false } && today.Def.Id == def.Id)
            return today;
        var location = Game1.getLocationFromName(def.World!.Location);
        if (location == null)
        {
            monitor.Log($"{def.Id}: no location named {def.World.Location}.", LogLevel.Warn);
            return null;
        }
        Vector2 tile = FindOpenSpot(location, new Point(def.World.TileX, def.World.TileY));
        waiting = null;
        var c = manager.Spawn(def, location, tile);
        c.Died += x =>
        {
            x.DropLoot();
            manager.RecordKill(x.Def.Id);
            Scheduled = null;
        };
        c.Monster.modData[Ids.KeyClues] = Clues(location, tile);
        today = c;
        monitor.Log($"{def.Id} is grazing in {location.Name} at {tile} today.", LogLevel.Trace);
        return c;
    }

    /// <summary>The open tile near <paramref name="hint"/> with the most open ground around it.</summary>
    private static Vector2 FindOpenSpot(GameLocation location, Point hint)
    {
        var back = location.map.RequireLayer("Back");
        Vector2 best = new(hint.X, hint.Y);
        double bestScore = double.MaxValue;
        for (int y = 3; y < back.LayerHeight - 3; y += 2)
            for (int x = 3; x < back.LayerWidth - 3; x += 2)
            {
                var t = new Vector2(x, y);
                double dist = Vector2.Distance(t, new Vector2(hint.X, hint.Y));
                if (dist > 40 || !Open(location, t))
                    continue;
                int open = 0;
                for (int dy = -4; dy <= 4; dy += 2)
                    for (int dx = -4; dx <= 4; dx += 2)
                        if (Open(location, new Vector2(x + dx, y + dy)))
                            open++;
                double score = dist * 0.3 - open;
                if (score < bestScore) { bestScore = score; best = t; }
            }
        return best;
    }

    private static bool Open(GameLocation location, Vector2 tile) => location.isTileOnMap(tile) && location.CanSpawnCharacterHere(tile);

    /// <summary>A trail of clues north of the boss (toward the farm): hoofprints, snapped twigs, a nibbled bush.</summary>
    private static string Clues(GameLocation location, Vector2 boss)
    {
        var random = new Random((int)(boss.X * 31 + boss.Y) ^ Game1.Date.TotalDays);
        var list = new List<string>();
        Vector2 at = boss;
        for (int i = 0; i < 9; i++)
        {
            at += new Vector2(random.Next(-2, 3), -3 - random.Next(2));
            if (!location.isTileOnMap(at))
                break;
            if (!Open(location, at))
                continue;
            int kind = i % 4 == 3 ? 2 + random.Next(2) : random.Next(2); // 0-1 hoofprints, 2 twigs, 3 bush
            list.Add($"{(int)at.X},{(int)at.Y},{kind}");
        }
        return string.Join(";", list);
    }

}

/// <summary>How often a world boss shows up.</summary>
public enum WorldBossFrequency { Rare, Normal, Frequent }
