using StardewBaddies.Core;

namespace StardewBaddies.Tests;

/// <summary>Core must never reference the game, so its logic runs in CI and a plain shell.</summary>
public class CoreIsGameIndependentTests
{
    private static readonly string[] Forbidden =
    {
        "Stardew Valley", "StardewValley", "StardewModdingAPI",
        "MonoGame.Framework", "xTile", "0Harmony", "SMAPI.Toolkit",
    };

    [Fact]
    public void CoreReferencesNoGameAssemblies()
    {
        var refs = typeof(BuildInfo).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? "").ToList();
        var bad = refs.Where(r => Forbidden.Any(f => r.StartsWith(f, StringComparison.OrdinalIgnoreCase))).ToList();
        Assert.True(bad.Count == 0, "StardewBaddies.Core references game assemblies: " + string.Join(", ", bad));
    }
}
