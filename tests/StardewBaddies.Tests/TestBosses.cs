using StardewBaddies.Core.Bosses;
using StardewBaddies.Core.Data;

namespace StardewBaddies.Tests;

internal static class TestBosses
{
    public static BossDef Load(string id) => BossLoader.Parse(File.ReadAllText(Path.Combine(RepoPaths.BossData, id.ToLowerInvariant() + ".json")));

    public static IEnumerable<object[]> AllFiles() => Directory.GetFiles(RepoPaths.BossData, "*.json").Select(f => new object[] { Path.GetFileName(f) });
}
