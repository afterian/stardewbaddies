namespace StardewBaddies.Tests;

/// <summary>Finds the repository root (the folder with StardewBaddies.sln) from the test output folder.</summary>
internal static class RepoPaths
{
    public static string Root { get; } = FindRoot();

    public static string Manifest => Path.Combine(Root, "src", "StardewBaddies", "manifest.json");

    public static string BossData => Path.Combine(Root, "src", "StardewBaddies", "assets", "bosses");

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "StardewBaddies.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Could not find StardewBaddies.sln above " + AppContext.BaseDirectory);
    }
}
