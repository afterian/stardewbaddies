using StardewBaddies.Core.Zones;

namespace StardewBaddies.Tests;

public class ZoneTests
{
    [Fact]
    public void RadiusOneCircleIsThreeByThree() => Assert.Equal(9, new ZoneDef { Radius = 1 }.Tiles().Count);

    [Fact]
    public void RadiusZeroIsOneTile() => Assert.Equal(new[] { (0, 0) }, new ZoneDef { Radius = 0 }.Tiles());

    [Fact]
    public void RingLeavesTheMiddleSafe()
    {
        var tiles = new ZoneDef { Shape = ZoneShape.Ring, Radius = 2, InnerRadius = 1 }.Tiles();
        Assert.DoesNotContain((0, 0), tiles);
        Assert.Contains((2, 0), tiles);
        Assert.Contains((1, 0), tiles);
    }

    [Fact]
    public void LinePointsTheRightWay()
    {
        var right = new ZoneDef { Shape = ZoneShape.Line, Length = 3, Width = 1 }.Tiles(1);
        Assert.Equal(4, right.Count);
        Assert.Contains((3, 0), right);
        var up = new ZoneDef { Shape = ZoneShape.Line, Length = 3, Width = 1 }.Tiles(0);
        Assert.Contains((0, -3), up);
    }

    [Fact]
    public void EdgeMasksMarkTheOutline()
    {
        var masks = ZoneDef.EdgeMasks(new ZoneDef { Radius = 1 }.Tiles());
        Assert.Equal(0, masks[(0, 0)]);       // middle: no edges
        Assert.Equal(1 | 8, masks[(-1, -1)]); // top-left corner: north and west
        Assert.Equal(15, ZoneDef.EdgeMasks(new[] { (0, 0) })[(0, 0)]);
    }
}
