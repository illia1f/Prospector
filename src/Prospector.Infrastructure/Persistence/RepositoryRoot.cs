namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// Resolves paths against the repository root, so the MCP server (started from the repo root by Claude Code)
/// and the web app (started from its project folder) open the same database file.
/// </summary>
internal static class RepositoryRoot
{
    private const string Marker = "Prospector.slnx";

    public static string Resolve(string path) =>
        Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(Find(), path));

    private static string Find() =>
        FindAbove(Directory.GetCurrentDirectory())
        ?? FindAbove(AppContext.BaseDirectory)
        ?? throw new InvalidOperationException(
            $"Can't find {Marker} above the working directory or the app folder. " +
            $"Set {DatabaseOptions.SectionName}:{nameof(DatabaseOptions.FilePath)} to an absolute path.");

    private static string? FindAbove(string start)
    {
        for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, Marker)))
            {
                return directory.FullName;
            }
        }

        return null;
    }
}
