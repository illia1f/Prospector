using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Tests.Persistence;

public sealed class MigrationsTests
{
    [Fact]
    public async Task Given_EmptyDatabase_When_MigrateAsync_Then_AppliesEveryMigration()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await using var context = database.CreateContext();

        (await context.Database.GetPendingMigrationsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_CurrentModel_When_HasPendingModelChanges_Then_NoMigrationIsMissing()
    {
        // Fails when an entity or configuration changed without `dotnet ef migrations add`.
        await using var database = await SqliteDatabase.CreateAsync();
        await using var context = database.CreateContext();

        context.Database.HasPendingModelChanges().ShouldBeFalse();
    }
}
