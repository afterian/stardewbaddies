using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;
using Xunit;

namespace StardewBaddies.Tests;

/// <summary>Doctor Drizzle and the Weather Engine (docs/world-boss-fights.md): the weather dial and the two bodies.</summary>
public class DrizzleTests
{
    private static BossDef Drizzle => TestBosses.Load("Drizzle");

    private static BossBrain Awake(int seed, params string[] conditions)
    {
        var def = Drizzle;
        var b = new BossBrain(def, Difficulty.Normal, seed);
        foreach (string c in conditions)
            b.Conditions.Add(c);
        b.Wake();
        b.Step(def.WakeMs + 10, 4, 1);
        return b;
    }

    private static HashSet<string> Attacks(BossBrain b, int ms, double health)
    {
        var started = new HashSet<string>();
        for (int t = 0; t < ms; t += 16)
            foreach (var e in b.Step(16, 4, health))
                if (e.Kind == BrainEventKind.AttackStarted && b.State == BossState.Attacking)
                    started.Add(e.Attack!.Id);
        return started;
    }

    [Fact]
    public void The_dial_goes_rain_storm_wind_sun_and_warns_first()
    {
        var clock = new WeatherClock(Drizzle.Weather!);
        Assert.Equal("Rain", clock.Current);
        Assert.Equal("Storm", clock.Next);
        var seen = new List<string> { clock.Current };
        bool warned = false;
        for (int t = 0; t < 60_000; t += 100)
            switch (clock.Step(100, 0, haywire: false))
            {
                case WeatherEvent.Warn: warned = true; break;
                case WeatherEvent.Turned: Assert.True(warned); warned = false; seen.Add(clock.Current); break;
            }
        Assert.Equal(new[] { "Rain", "Storm", "Wind", "Sun", "Rain" }, seen);
    }

    [Fact]
    public void Act_2_runs_two_weathers_at_once()
    {
        var clock = new WeatherClock(Drizzle.Weather!);
        Assert.Single(clock.Active(0));
        Assert.Equal(new[] { "Rain", "Storm" }, clock.Active(1));
    }

    [Fact]
    public void Haywire_turns_are_quicker_but_the_sun_stays_longer()
    {
        var def = Drizzle.Weather!;
        var clock = new WeatherClock(def);
        int normal = clock.TurnLength(2, haywire: false);
        Assert.True(clock.TurnLength(2, haywire: true) < normal);
        while (clock.Current != "Sun")
            clock.Step(100_000, 0, false);
        Assert.True(clock.TurnLength(0, haywire: true) > clock.TurnLength(0, haywire: false));
    }

    [Fact]
    public void Rain_brings_circles_and_storms_bring_lightning()
    {
        var rain = Attacks(Awake(3, "Rain", "engine", "partner"), 120_000, 1);
        Assert.Contains("rain-call", rain);
        Assert.DoesNotContain("lightning-chain", rain);
        var storm = Attacks(Awake(3, "Storm", "engine", "partner"), 120_000, 1);
        Assert.Contains("lightning-chain", storm);
        Assert.DoesNotContain("rain-call", storm);
        var sun = Attacks(Awake(3, "Sun", "engine", "partner"), 120_000, 1);
        Assert.Superset(new HashSet<string> { "umbrella", "fan" }, sun); // only gadgets while the Engine overheats
    }

    [Fact]
    public void Broken_parts_end_their_weather_attacks()
    {
        var def = Drizzle;
        var b = new BossBrain(def, Difficulty.Normal, 4) { GroupBroken = g => g == "lightning-rod" };
        b.Conditions.UnionWith(new[] { "Storm", "engine", "partner" });
        b.Wake();
        b.Step(def.WakeMs + 10, 4, 1);
        Assert.DoesNotContain("lightning-chain", Attacks(b, 120_000, 1));
    }

    [Fact]
    public void With_the_engine_down_only_drizzle_fights_and_he_flies()
    {
        var seen = Attacks(Awake(5, "engine-down", "partner"), 200_000, 0.2);
        Assert.Contains("umbrella-flight", seen);
        Assert.DoesNotContain("rain-call", seen);
        Assert.DoesNotContain("twister", seen);
        Assert.All(seen, id => Assert.Equal("doctor", Drizzle.Attacks.Single(a => a.Id == id).Lead));
    }

    [Fact]
    public void With_drizzle_down_his_gadgets_are_gone()
    {
        var seen = Attacks(Awake(6, "Wind", "engine", "partner-down"), 200_000, 0.2);
        Assert.DoesNotContain("fan", seen);
        Assert.DoesNotContain("umbrella", seen);
        Assert.Contains("twister", seen);
    }

    [Fact]
    public void Drizzle_repairs_when_left_alone_and_loves_batteries()
    {
        var def = Drizzle;
        var p = def.Partner!;
        Assert.Equal("doctor", p.Id);
        Assert.Equal(3500, p.Health);
        Assert.Equal(8000, p.RepairAfterMs);
        Assert.Equal(0.02, p.RepairPerSecond);
        Assert.Contains("(O)787", p.LureItems);
        Assert.Equal(15000, p.NoRepairMs);
        Assert.Null(def.Lure);
        Assert.True(def.World!.RainOnly);
    }

    [Fact]
    public void Drizzle_attacks_are_fair_at_every_difficulty()
    {
        foreach (var a in Drizzle.Attacks)
            foreach (var d in new[] { Difficulty.Relaxed, Difficulty.Normal, Difficulty.Souls })
                Assert.True(a.ScaledHold(d.HoldScale) + (a.Zone.Follows ? 0 : a.WindupMs + a.ScaledTrack(d.HoldScale)) >= FairnessRule.RequiredMs(a.Zone.EscapeTiles) || a.Damage <= 0,
                    $"{a.Id} at {d}");
    }
}
