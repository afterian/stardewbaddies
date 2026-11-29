using StardewBaddies.Core.Scaling;
using Xunit;

namespace StardewBaddies.Tests;

public class RespawnTests
{
    [Theory]
    [InlineData(BossRespawn.Daily)]
    [InlineData(BossRespawn.Weekly)]
    [InlineData(BossRespawn.Never)]
    [InlineData(BossRespawn.Seasonal)]
    public void Never_beaten_means_it_is_there(BossRespawn mode) => Assert.True(RespawnRule.IsDue(null, 10, mode));

    [Theory]
    [InlineData(BossRespawn.Daily)]
    [InlineData(BossRespawn.Weekly)]
    [InlineData(BossRespawn.Never)]
    [InlineData(BossRespawn.Seasonal)]
    public void Never_back_on_the_day_it_was_beaten(BossRespawn mode) => Assert.False(RespawnRule.IsDue(10, 10, mode));

    [Fact]
    public void Daily_is_back_the_next_day() => Assert.True(RespawnRule.IsDue(10, 11, BossRespawn.Daily));

    [Fact]
    public void Weekly_waits_for_the_next_week()
    {
        Assert.False(RespawnRule.IsDue(8, 13, BossRespawn.Weekly)); // same week (days 7-13)
        Assert.True(RespawnRule.IsDue(8, 14, BossRespawn.Weekly));
    }

    [Fact]
    public void Never_stays_gone() => Assert.False(RespawnRule.IsDue(10, 500, BossRespawn.Never));

    [Fact]
    public void Seasonal_stays_beaten_for_28_days()
    {
        Assert.False(RespawnRule.IsDue(10, 37, BossRespawn.Seasonal));
        Assert.True(RespawnRule.IsDue(10, 38, BossRespawn.Seasonal));
    }
}
