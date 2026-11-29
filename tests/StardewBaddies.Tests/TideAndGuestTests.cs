using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;
using StardewBaddies.Core.Zones;
using Xunit;

namespace StardewBaddies.Tests;

/// <summary>The Thing Beneath the Tide and the Many-Eyed Guest (docs/world-boss-fights.md), and the engine pieces they brought.</summary>
public class TideAndGuestTests
{
    private static BossDef Tide => TestBosses.Load("Tidebeast");
    private static BossDef Guest => TestBosses.Load("Guest");

    private static List<string> Attacks(BossBrain b, int ms, double distance, double health)
    {
        var started = new List<string>();
        for (int t = 0; t < ms; t += 16)
            foreach (var e in b.Step(16, distance, health))
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    started.Add(e.Attack!.Id);
        return started;
    }

    private static BossBrain Awake(BossDef def, int seed = 3, params string[] conditions)
    {
        var b = new BossBrain(def, Difficulty.Normal, seed);
        foreach (var c in conditions)
            b.Conditions.Add(c);
        b.Wake();
        b.Step(def.WakeMs + 10, 4, 1);
        return b;
    }

    // --- The tide ---

    [Fact]
    public void Tide_starts_high_warns_ahead_then_turns_low()
    {
        var def = new TideDef { CycleMs = new() { 10000 }, LowShare = 0.4, WarnMs = 2000 };
        var clock = new TideClock(def);
        var seen = new List<(int T, TideEvent E)>();
        for (int t = 0; t < 20000; t += 100)
            if (clock.Step(100, 0) is var e && e != TideEvent.None)
                seen.Add((t + 100, e));
        Assert.Equal(new[] { TideEvent.WarnLow, TideEvent.Low, TideEvent.WarnHigh, TideEvent.High, TideEvent.WarnLow, TideEvent.Low }, seen.Select(s => s.E).Take(6));
        Assert.Equal(4000, seen[0].T); // 6 s of high tide, warned 2 s before
        Assert.Equal(6000, seen[1].T);
        Assert.Equal(8000, seen[2].T); // 4 s of low tide
        Assert.Equal(10000, seen[3].T);
    }

    [Fact]
    public void Tides_get_faster_by_phase()
    {
        var def = Tide.Tide!;
        Assert.True(TideClock.ForPhase(def.CycleMs, 2, 0) < TideClock.ForPhase(def.CycleMs, 0, 0));
        Assert.True(TideClock.ForPhase(def.StrandMs, 3, 0) > TideClock.ForPhase(def.StrandMs, 2, 0), "Act 4 strands it for longer");
        Assert.Equal(TideClock.ForPhase(def.CycleMs, 3, 0), TideClock.ForPhase(def.CycleMs, 9, 0));
    }

    [Fact]
    public void The_gaze_beam_only_comes_at_low_tide_and_ink_waves_only_at_high_tide()
    {
        var low = Attacks(Awake(Tide, 5, "low-tide"), 300_000, 4, 0.5).ToHashSet();
        var high = Attacks(Awake(Tide, 5, "high-tide"), 300_000, 4, 0.3).ToHashSet();
        Assert.Contains("gaze-beam", low);
        Assert.DoesNotContain("ink-wave", low);
        Assert.Contains("ink-wave", high);
        Assert.DoesNotContain("gaze-beam", high);
    }

    [Theory]
    [InlineData("low-tide")]
    [InlineData("high-tide")]
    public void Every_act_has_something_to_do_at_either_tide_even_with_every_part_broken(string tide)
    {
        var def = Tide;
        for (int phase = 0; phase <= def.Phases.Count; phase++)
        {
            var b = new BossBrain(def, Difficulty.Normal, 1) { GroupBroken = _ => true };
            b.Conditions.Add(tide);
            int p = phase;
            Assert.True(def.Attacks.Any(a => !a.FollowUpOnly && a.ForceAtHealth <= 0 && p >= a.FromPhase && p <= a.UntilPhase
                && a.NeedsPart == null && (a.When == null || a.When == tide)), $"phase {phase} at {tide}");
        }
    }

    [Fact]
    public void Act_1_is_bursts_and_sweeps_only()
    {
        var seen = Attacks(Awake(Tide, 3, "high-tide"), 120_000, 4, 1).ToHashSet();
        Assert.Subset(new HashSet<string> { "tentacle-burst", "tentacle-sweep" }, seen);
    }

    [Fact]
    public void Freeing_the_sea_star_ends_the_dive()
    {
        var def = Tide;
        var b = Awake(def, 7, "high-tide");
        b.GroupBroken = g => g == "sea-star";
        var seen = Attacks(b, 300_000, 5, 0.5).ToHashSet();
        Assert.DoesNotContain("dive", seen);
        Assert.Contains("grab", seen);
    }

    [Fact]
    public void It_cant_be_hit_while_it_is_under_water()
    {
        var def = Tide;
        var b = Awake(def, 7, "high-tide");
        for (int t = 0; t < 400_000 && !(b.Current?.Id == "dive" && b.Beat == Beat.Hold); t += 16)
            b.Step(16, 5, 0.5);
        Assert.Equal("dive", b.Current?.Id);
        Assert.Equal(0, b.DamageTakenMultiplier);
    }

    [Fact]
    public void Act_4_double_ink_ring_turns_the_gap_round()
    {
        var def = Tide;
        var back = def.Attacks.Single(a => a.Id == "ink-ring-back");
        Assert.Equal(2, back.Turn);
        var seen = Attacks(Awake(def, 2, "high-tide"), 300_000, 4, 0.1);
        for (int i = 0; i < seen.Count; i++)
            if (seen[i] == "ink-ring-double" && i + 1 < seen.Count)
                Assert.Equal("ink-ring-back", seen[i + 1]);
        Assert.Contains("ink-ring-double", seen);
    }

    [Fact]
    public void Deep_dark_is_the_last_act()
    {
        Assert.True(Tide.Phases[^1].Dark);
        Assert.Equal(3, Tide.Phases.Count); // four acts
    }

    // --- The Guest ---

    [Fact]
    public void The_guest_blinks_every_few_attacks_from_the_start()
    {
        var b = Awake(Guest);
        bool blinked = false;
        for (int t = 0; t < 60_000 && !blinked; t += 16)
        {
            b.Step(16, 4, 1);
            blinked = b.State == BossState.Held && b.HeldKind == Holds.Rest;
        }
        Assert.True(blinked);
        Assert.Equal(Guest.RestMs, b.HeldMs);
        Assert.Equal(Guest.RestDamageTaken, b.DamageTakenMultiplier);
    }

    [Fact]
    public void Act_3_blinks_are_longer()
    {
        Assert.True(Guest.Phases[1].RestMs > Guest.RestMs);
    }

    [Fact]
    public void Everything_looks_comes_once_in_three_waves_then_the_long_blink()
    {
        var b = Awake(Guest, 4);
        var seen = new List<string>();
        bool longBlink = false;
        for (int t = 0; t < 200_000; t += 16)
            foreach (var e in b.Step(16, 4, 0.15))
            {
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    seen.Add(e.Attack!.Id);
                if (b.State == BossState.Held && b.HeldMs == 4000)
                    longBlink = true;
            }
        int first = seen.IndexOf("everything-looks");
        Assert.True(first >= 0);
        Assert.Equal(new[] { "everything-looks", "everything-looks-2", "everything-looks-3" }, seen.Skip(first).Take(3));
        Assert.Single(seen, s => s == "everything-looks");
        Assert.True(longBlink);
    }

    [Fact]
    public void Closing_every_eye_swaps_in_the_slower_stare()
    {
        var b = Awake(Guest, 9);
        b.GroupBroken = g => g == "eyes";
        var seen = Attacks(b, 300_000, 4, 0.5).ToHashSet();
        Assert.DoesNotContain("stare", seen);
        Assert.DoesNotContain("double-stare", seen);
        Assert.Contains("slow-stare-blind", seen);
    }

    [Fact]
    public void Eye_orbit_turns_one_way_in_three_steps()
    {
        var def = Guest;
        var steps = new[] { "eye-orbit", "eye-orbit-2", "eye-orbit-3" }.Select(id => def.Attacks.Single(a => a.Id == id)).ToList();
        Assert.Equal(new[] { 0, 24, 48 }, steps.Select(s => s.Zone.RayTurn));
        Assert.Equal("eye-orbit-2", steps[0].FollowUp);
        Assert.Equal("eye-orbit-3", steps[1].FollowUp);
        Assert.All(steps.Skip(1), s => Assert.Equal(0, s.Turn));
    }

    [Fact]
    public void The_stare_is_a_gaze_with_a_hidden_zone_and_a_long_enough_chime()
    {
        foreach (var a in Guest.Attacks.Where(a => a.Gaze))
        {
            Assert.True(a.Zone.Hidden, a.Id);
            Assert.True(a.HoldMs >= 1500, a.Id);
            Assert.Equal(0, a.Damage);
        }
        Assert.True(Guest.Attacks.Single(a => a.Id == "stare-behind").GazeFromBehind);
    }

    // --- Zones ---

    [Fact]
    public void Rays_lose_one_line_per_broken_eye()
    {
        var zone = new ZoneDef { Shape = ZoneShape.Rays, Rays = 5, Length = 6 };
        Assert.Equal(30, zone.Tiles(2).Count);
        Assert.InRange(zone.Tiles(2, fewer: 2).Count, 15, 18); // three rays (they can share a tile by the body)
        Assert.Equal(6, zone.Tiles(2, fewer: 9).Count); // never fewer than one ray
        Assert.Contains((0, 3), zone.Tiles(2)); // the first ray points the zone's way (down)
    }

    [Fact]
    public void A_ring_gap_is_safe_and_points_the_zones_way()
    {
        var zone = new ZoneDef { Shape = ZoneShape.Ring, Radius = 5, InnerRadius = 2, GapDegrees = 70 };
        var right = zone.Tiles(1).ToHashSet();
        Assert.DoesNotContain((4, 0), right);
        Assert.Contains((-4, 0), right);
        var down = zone.Tiles(2).ToHashSet();
        Assert.DoesNotContain((0, 4), down);
        Assert.Contains((4, 0), down);
        var full = new ZoneDef { Shape = ZoneShape.Ring, Radius = 5, InnerRadius = 2 }.Tiles(1).Count;
        Assert.InRange(right.Count, full * 0.7, full * 0.85);
    }

    [Fact]
    public void Lanes_leave_safe_gaps_between_them()
    {
        var zone = new ZoneDef { Shape = ZoneShape.Lanes, Radius = 2, Spacing = 3, Width = 1, Length = 4 };
        var tiles = zone.Tiles(2).ToHashSet();
        Assert.Equal(5 * 9, tiles.Count);
        Assert.Contains((3, 0), tiles);
        Assert.DoesNotContain((1, 0), tiles);
        Assert.DoesNotContain((2, 0), tiles);
    }

    [Fact]
    public void New_attacks_are_fair_at_every_difficulty()
    {
        foreach (var def in new[] { Tide, Guest })
            foreach (var a in def.Attacks)
                foreach (var d in new[] { Difficulty.Relaxed, Difficulty.Normal, Difficulty.Souls })
                    Assert.True(a.ScaledHold(d.HoldScale) + (a.Zone.Follows ? 0 : a.WindupMs + a.ScaledTrack(d.HoldScale)) >= FairnessRule.RequiredMs(a.Zone.EscapeTiles) || a.Damage <= 0,
                        $"{def.Id}/{a.Id} at {d}");
    }
}
