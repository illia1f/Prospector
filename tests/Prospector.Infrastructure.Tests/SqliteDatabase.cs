using Prospector.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Tests;

/// <summary>
/// An in-memory SQLite database with all migrations applied. Lives as long as its connection stays open.
/// </summary>
internal sealed class SqliteDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    private SqliteDatabase()
    {
    }

    public static async Task<SqliteDatabase> CreateAsync()
    {
        var database = new SqliteDatabase();
        await database._connection.OpenAsync();
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    /// <summary>
    /// A fresh context on the same database, like a second session.
    /// </summary>
    public ProspectorDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ProspectorDbContext>().UseSqlite(_connection).Options);

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
}
