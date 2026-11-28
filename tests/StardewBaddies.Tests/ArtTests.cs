using StardewBaddies.Core.Art;
using StardewBaddies.Core.Combat;
using StardewBaddies.Core.Scaling;
using Xunit;

namespace StardewBaddies.Tests;

public class ArtTests
{
    private static string ArtDir => Path.Combine(RepoPaths.Root, "src", "StardewBaddies", "assets", "art");
    private static string Exports => Path.Combine(RepoPaths.Root, "artwork", "exports");

    public static IEnumerable<object[]> ArtFiles() => Directory.GetFiles(ArtDir, "*.json").Select(f => new object[] { Path.GetFileName(f) });

    private static ArtDef Load(string file) => ArtLoader.Parse(File.ReadAllText(Path.Combine(ArtDir, file)));

    [Theory]
    [MemberData(nameof(ArtFiles))]
    public void Art_file_is_valid_for_its_boss(string file)
    {
        var art = Load(file);
        var boss = art.Boss == "shared" ? null : TestBosses.Load(art.Boss);
        Assert.Empty(ArtLoader.Validate(art, boss));
    }

    [Theory]
    [MemberData(nameof(ArtFiles))]
    public void Every_strip_png_exists_with_the_right_size(string file)
    {
        foreach (var (name, strip) in Load(file).Strips)
        {
            string png = Path.Combine(Exports, strip.File + ".png");
            Assert.True(File.Exists(png), $"{name}: missing {png}");
            var (w, h) = PngSize(png);
            // A strip can be a slice of a longer file (Start, e.g. one swing of a combo); otherwise it's the whole file.
            bool sliced = strip.Start > 0 || (strip.Start + strip.Frames) * strip.FrameWidth < w;
            bool fits = sliced ? (strip.Start + strip.Frames) * strip.FrameWidth <= w && w % strip.FrameWidth == 0 : w == strip.Frames * strip.FrameWidth;
            Assert.True(fits && h == strip.FrameHeight,
                $"{name}: {w}x{h} px, expected {strip.Frames} frames of {strip.FrameWidth}x{strip.FrameHeight} from frame {strip.Start}.");
        }
    }

    [Theory]
    [InlineData("zone-tracking")]
    [InlineData("zone-danger")]
    [InlineData("zone-strike")]
    [InlineData("zone-knockback")]
    [InlineData("zone-accessible")]
    public void Zone_atlas_has_one_16px_tile_per_edge_mask(string name)
    {
        string png = Path.Combine(Exports, name + ".png");
        Assert.True(File.Exists(png), $"missing {png}");
        Assert.Equal((16 * 16, 16), PngSize(png));
    }

    [Fact]
    public void Looping_strip_wraps_at_authored_speed()
    {
        var s = new StripDef { FrameMs = new[] { 100, 100, 200 }, Loop = true };
        Assert.Equal(0, ArtTiming.FrameAt(s, 50));
        Assert.Equal(2, ArtTiming.FrameAt(s, 250));
        Assert.Equal(0, ArtTiming.FrameAt(s, 410));
        Assert.Equal(0, ArtTiming.FrameAt(s, 410, spanMs: 10_000)); // span is ignored for loops
    }

    [Fact]
    public void One_shot_strip_stretches_to_its_span_and_holds_the_last_frame()
    {
        var s = new StripDef { FrameMs = new[] { 100, 100 } };
        Assert.Equal(0, ArtTiming.FrameAt(s, 150, spanMs: 400));
        Assert.Equal(1, ArtTiming.FrameAt(s, 250, spanMs: 400));
        Assert.Equal(1, ArtTiming.FrameAt(s, 5000, spanMs: 400));
    }

    [Fact]
    public void Mud_spit_windup_covers_windup_and_hold_at_every_difficulty()
    {
        var art = Load("mudmaw.json").Attacks["mud-spit"];
        var spit = TestBosses.Load("Mudmaw").Attacks.Single(a => a.Id == "mud-spit");
        foreach (var d in new[] { Difficulty.Relaxed, Difficulty.Normal, Difficulty.Souls })
        {
            int hold = AttackTimeline.StartOf(spit, Beat.Strike, d.HoldScale);
            var pick = ArtTiming.ForAttack(art, spit, hold - 1, d.HoldScale)!.Value;
            Assert.Equal("mud-spit-windup", pick.Strip);
            Assert.Equal(hold, pick.SpanMs);
            var strike = ArtTiming.ForAttack(art, spit, hold + 1, d.HoldScale)!.Value;
            Assert.Equal("mud-spit-release", strike.Strip);
            Assert.Equal(spit.StrikeMs, strike.SpanMs);
        }
    }

    [Fact]
    public void Belly_flop_air_runs_from_tracking_to_the_landing()
    {
        var art = Load("mudmaw.json").Attacks["belly-flop"];
        var flop = TestBosses.Load("Mudmaw").Attacks.Single(a => a.Id == "belly-flop");
        int track = AttackTimeline.StartOf(flop, Beat.Track);
        int strike = AttackTimeline.StartOf(flop, Beat.Strike);
        var pick = ArtTiming.ForAttack(art, flop, track + 10, 1.0)!.Value;
        Assert.Equal("belly-flop-air", pick.Strip);
        Assert.Equal(10, pick.T);
        Assert.Equal(strike - track, pick.SpanMs);
    }

    internal static (int W, int H) PngSize(string path)
    {
        var b = new byte[24];
        using (var f = File.OpenRead(path))
            f.ReadExactly(b);
        int Be(int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
        return (Be(16), Be(20));
    }
}
