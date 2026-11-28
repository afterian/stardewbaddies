using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Parts;
using StardewBaddies.Core.Scaling;
using StardewBaddies.Core.Zones;
using Xunit;

namespace StardewBaddies.Tests;

public class BartholomewTests
{
    private static BossDef Moose => TestBosses.Load("Bartholomew");

    [Fact]
    public void Is_a_world_boss_in_cindersap_after_floor_40()
    {
        var m = Moose;
        Assert.NotNull(m.World);
        Assert.Equal("Forest", m.World!.Location);
        Assert.Equal(40, m.World.UnlockMineLevel);
        Assert.Equal(0, m.MineLevel);
        Assert.False(string.IsNullOrWhiteSpace(m.World.Letter));
    }

    [Fact]
    public void Antlers_take_hits_only_while_stuck_after_a_charge()
    {
        var parts = new PartTracker(Moose.Parts);
        Assert.Null(parts.Exposed("antler-charge", inRecovery: false));
        Assert.NotEqual("antlers", parts.Exposed("belly-flop", inRecovery: true)?.Group);
        Assert.Equal("antler-left", parts.Exposed("antler-charge", inRecovery: true)!.Id);
    }

    [Fact]
    public void Left_antler_breaks_then_right_then_the_group_is_broken()
    {
        var def = Moose;
        var parts = new PartTracker(def.Parts);
        int hits = def.Parts.First(p => p.Id == "antler-left").Hits;
        PartDef? broke = null;
        for (int i = 0; i < hits; i++)
            broke = parts.Hit("antler-charge", true);
        Assert.Equal("antler-left", broke?.Id);
        Assert.False(parts.GroupBroken("antlers"));
        for (int i = 0; i < def.Parts.First(p => p.Id == "antler-right").Hits; i++)
            broke = parts.Hit("antler-charge", true);
        Assert.Equal("antler-right", broke?.Id);
        Assert.True(parts.GroupBroken("antlers"));
        Assert.Equal("antler-left,antler-right", parts.BrokenList);
        Assert.Null(parts.Hit("antler-charge", true)); // nothing left to break there
    }

    [Fact]
    public void Nest_is_exposed_during_the_flop_and_bellow_recoveries()
    {
        var parts = new PartTracker(Moose.Parts);
        Assert.Equal("nest", parts.Exposed("belly-flop", true)!.Id);
        Assert.Equal("nest", parts.Exposed("bellow", true)!.Id);
    }

    [Fact]
    public void Flinch_cancels_the_attack_and_returns_to_idle()
    {
        var b = new BossBrain(Moose, Difficulty.Normal, seed: 1);
        b.Wake();
        b.Step(Moose.WakeMs + 10, 2, 1);
        b.Step(Moose.GapMs + 10, 4, 1);
        Assert.Equal(BossState.Attacking, b.State);
        b.Flinch(1500);
        Assert.Equal(BossState.Flinching, b.State);
        Assert.Null(b.Current);
        var ev = b.Step(1600, 4, 1);
        Assert.Contains(ev, e => e.Kind == BrainEventKind.FlinchEnded);
        Assert.Equal(BossState.Idle, b.State);
    }

    [Fact]
    public void Cone_widens_away_from_the_boss_and_starts_at_the_offset()
    {
        var z = new ZoneDef { Shape = ZoneShape.Cone, Length = 6, Width = 5, Offset = 2 };
        var tiles = z.Tiles(1); // pointing right
        Assert.DoesNotContain((0, 0), tiles);
        Assert.DoesNotContain((1, 0), tiles);
        Assert.Contains((2, 0), tiles);
        Assert.Equal(1, tiles.Count(t => t.X == 2));
        Assert.Equal(5, tiles.Count(t => t.X == 8));
        Assert.All(tiles, t => Assert.True(t.X >= 2 && t.X <= 8));
    }

    [Fact]
    public void Line_offset_shifts_the_lane()
    {
        var z = new ZoneDef { Shape = ZoneShape.Line, Length = 3, Width = 1, Offset = 1 };
        Assert.Equal(new[] { (0, 1), (0, 2), (0, 3), (0, 4) }, z.Tiles(2).OrderBy(t => t.Y).ToArray());
    }
}
