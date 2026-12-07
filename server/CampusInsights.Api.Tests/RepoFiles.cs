namespace CampusInsights.Api.Tests;

/// <summary>Finds files in the repository (the tests read the seed script and the KPI dictionary to keep code and documents from drifting).</summary>
public static class RepoFiles
{
    public static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CLAUDE.md"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root (the folder with CLAUDE.md) not found above " + AppContext.BaseDirectory);
    }

    public static string Read(string relativePath) => File.ReadAllText(Path.Combine(Root(), relativePath));
}
