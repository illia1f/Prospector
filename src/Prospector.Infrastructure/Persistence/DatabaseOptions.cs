namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// Where the SQLite database lives. Bound from the <c>Database</c> configuration section.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>
    /// The SQLite file. Relative paths resolve against the repository root (the folder with <c>Prospector.slnx</c>).
    /// </summary>
    public string FilePath { get; set; } = "data/prospector.db";

    /// <summary>
    /// Where a copy of the database goes before migrations run. Relative to the repository root.
    /// </summary>
    public string BackupDirectory { get; set; } = "data/backups";
}
