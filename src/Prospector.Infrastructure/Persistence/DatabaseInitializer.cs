using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Prospector.Infrastructure.Persistence;

/// <summary>
/// Brings the database up to date at startup: backs it up when migrations are pending, applies them, turns on WAL.
/// EF Core locks migrations, so the MCP server and the web app starting together can't apply the same one twice.
/// </summary>
internal sealed class DatabaseInitializer(
    ProspectorDbContext db,
    IOptions<DatabaseOptions> options,
    TimeProvider clock,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var databasePath = RepositoryRoot.Resolve(options.Value.FilePath);
        var existed = File.Exists(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
        {
            if (existed && (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).Any())
            {
                await BackupAsync(cancellationToken);
            }

            logger.LogInformation("Applying {Count} migration(s): {Migrations}", pending.Count, string.Join(", ", pending));
            await db.Database.MigrateAsync(cancellationToken);
        }

        // WAL lets the web app read while the MCP server writes. The mode is stored in the file, so this is idempotent.
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;", cancellationToken);
    }

    private async Task BackupAsync(CancellationToken cancellationToken)
    {
        var directory = RepositoryRoot.Resolve(options.Value.BackupDirectory);
        Directory.CreateDirectory(directory);
        var backupPath = Path.Combine(directory, $"prospector-{clock.GetUtcNow():yyyyMMdd-HHmmss}.db");

        // VACUUM INTO writes a consistent single-file copy, including changes still in the WAL file.
        await db.Database.ExecuteSqlAsync($"VACUUM INTO {backupPath}", cancellationToken);
        logger.LogInformation("Backed up the database to {BackupPath}", backupPath);
    }
}
