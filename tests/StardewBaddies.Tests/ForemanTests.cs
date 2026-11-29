using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;
using StardewBaddies.Core.Zones;
using Xunit;

namespace StardewBaddies.Tests;

/// <summary>The Dam Foreman (docs/world-boss-fights.md) and the engine pieces he brought: the meter, queued attacks, walls.</summary>
public class ForemanTests
{
    private static BossDef Foreman => TestBosses.Load("Foreman");

    private static BossBrain Awake(int seed = 3, Func<string, bool>? broken = null)
    {
        var def = Foreman;
        var b = new BossBrain(def, Difficulty.Normal, seed);
        if (broken != null)
            b.GroupBroken = broken;
        b.Wake();
        b.Step(def.WakeMs + 10, 4, 1);
        return b;
    }

    private static List<string> Attacks(BossBrain b, int ms, double distance, double health)
    {
        var started = new List<string>();
        for (int t = 0; t < ms; t += 16)
            foreach (var e in b.Step(16, distance, health))
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    started.Add(e.Attack!.Id);
        return started;
    }

    [Fact]
    public void The_dam_starts_at_one_section_and_fills_in_three()
    {
        var def = Foreman.Meter!;
        var m = new WorldMeter(def);
        Assert.Equal(1, m.SectionsBuilt);
        Assert.False(m.Full);
        int deliveries = 0;
        while (!m.Add(def.CarryGain))
            deliveries++;
        Assert.InRange(deliveries, 4, 8); // a handful of apprentices finish it
        Assert.Equal(3, m.SectionsBuilt);
        m.Add(-def.SmashLoss);
        Assert.Equal(2, m.SectionsBuilt); // one section knocked off
        m.Reset();
        Assert.Equal(1, m.SectionsBuilt);
    }

    [Fact]
    public void The_meter_never_goes_below_empty_or_past_full()
    {
        var m = new WorldMeter(new MeterDef { Max = 100, Start = 10 });
        m.Add(-50);
        Assert.Equal(0, m.Value);
        Assert.True(m.Add(500));
        Assert.Equal(100, m.Value);
        Assert.False(m.Add(5)); // already full: it only fills once
    }

    [Fact]
    public void A_finished_dam_queues_the_flood_next_whatever_the_act()
    {
        var b = Awake();
        b.Queue("flood");
        var seen = Attacks(b, 6000, 4, 1);
        Assert.Equal("flood", seen.First());
        Assert.Null(b.Queued);
        Assert.DoesNotContain("flood", Attacks(Awake(5), 200_000, 4, 0.5)); // never on its own
    }

    [Fact]
    public void Act_1_is_trees_walls_and_tail_slaps()
    {
        var seen = Attacks(Awake(), 120_000, 4, 1).ToHashSet();
        Assert.Subset(new HashSet<string> { "gnaw", "log-wall", "tail-slap" }, seen);
        Assert.Superset(seen, new HashSet<string> { "gnaw", "log-wall", "tail-slap" });
    }

    [Fact]
    public void No_more_trees_once_the_hard_hat_breaks()
    {
        var seen = Attacks(Awake(7, g => g == "hard-hat"), 200_000, 4, 0.5).ToHashSet();
        Assert.DoesNotContain("gnaw", seen);
        Assert.Contains("log-roll", seen);
    }

    [Fact]
    public void Log_rolls_step_across_three_times()
    {
        var def = Foreman;
        var steps = new[] { "log-roll", "log-roll-2", "log-roll-3" }.Select(id => def.Attacks.Single(a => a.Id == id)).ToList();
        Assert.Equal(new[] { 0, 1, 2 }, steps.Select(s => s.Zone.Shift));
        Assert.Equal("log-roll-2", steps[0].FollowUp);
        Assert.Equal("log-roll-3", steps[1].FollowUp);
        var seen = Attacks(Awake(2), 300_000, 4, 0.5);
        int i = seen.IndexOf("log-roll");
        Assert.True(i >= 0);
        Assert.Equal(new[] { "log-roll", "log-roll-2", "log-roll-3" }, seen.Skip(i).Take(3));
    }

    [Fact]
    public void Shifted_lanes_move_sideways()
    {
        var lanes = new ZoneDef { Shape = ZoneShape.Lanes, Radius = 0, Width = 1, Length = 2 };
        Assert.Contains((0, 0), lanes.Tiles(2));
        lanes.Shift = 1;
        Assert.Contains((1, 0), lanes.Tiles(2));
        Assert.DoesNotContain((0, 0), lanes.Tiles(2));
    }

    [Fact]
    public void The_gnaw_dash_ends_dizzy_unless_the_tail_is_broken()
    {
        bool Dizzy(Func<string, bool>? broken)
        {
            var b = Awake(4, broken);
            for (int t = 0; t < 300_000; t += 16)
            {
                b.Step(16, 4, 0.5);
                if (b.State == BossState.Held && b.HeldKind == Holds.Dizzy)
                    return true;
            }
            return false;
        }
        Assert.True(Dizzy(null));
        Assert.False(Dizzy(g => g == "tail"));
    }

    [Fact]
    public void Act_3_coffee_breaks_last_four_seconds()
    {
        var def = Foreman;
        Assert.Equal(3, def.Phases[1].RestEvery);
        Assert.Equal(4000, def.Phases[1].RestMs);
        Assert.Equal(0, def.Meter!.CarrierEveryMs[^1]); // no new apprentices
    }

    [Fact]
    public void Only_wood_lures_him()
    {
        var lure = Foreman.Lure!;
        Assert.Empty(lure.Categories);
        Assert.False(lure.KitLure);
        Assert.Contains("(O)388", lure.Items);
        Assert.True(lure.MeterGain > 0);
    }

    [Fact]
    public void The_tree_line_can_reach_the_dam()
    {
        var def = Foreman;
        var gnaw = def.Attacks.Single(a => a.Id == "gnaw");
        Assert.True(gnaw.Fells);
        double toDam = Math.Sqrt(def.Meter!.OffsetX * def.Meter.OffsetX + def.Meter.OffsetY * def.Meter.OffsetY);
        Assert.True(gnaw.Zone.Length + gnaw.Zone.Offset + def.ArenaRadius >= toDam);
    }

    [Fact]
    public void Foreman_attacks_are_fair_at_every_difficulty()
    {
        foreach (var a in Foreman.Attacks)
            foreach (var d in new[] { Difficulty.Relaxed, Difficulty.Normal, Difficulty.Souls })
                Assert.True(a.ScaledHold(d.HoldScale) + (a.Zone.Follows ? 0 : a.WindupMs + a.ScaledTrack(d.HoldScale)) >= FairnessRule.RequiredMs(a.Zone.EscapeTiles) || a.Damage <= 0,
                    $"{a.Id} at {d}");
    }
}
