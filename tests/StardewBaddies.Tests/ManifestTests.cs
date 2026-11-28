using System.Text.Json;
using StardewBaddies.Core;

namespace StardewBaddies.Tests;

/// <summary>The SMAPI manifest must match the names the code uses.</summary>
public class ManifestTests
{
    private static JsonElement Manifest() => JsonDocument.Parse(File.ReadAllText(RepoPaths.Manifest)).RootElement;

    [Fact]
    public void UniqueIdMatchesBuildInfo() => Assert.Equal(BuildInfo.UniqueId, Manifest().GetProperty("UniqueID").GetString());

    [Fact]
    public void EntryDllMatchesAssembly() => Assert.Equal("StardewBaddies.dll", Manifest().GetProperty("EntryDll").GetString());
}
