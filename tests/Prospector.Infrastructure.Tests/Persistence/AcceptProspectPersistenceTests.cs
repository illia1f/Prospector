using Prospector.Application.Companies;
using Prospector.Application.Prospects;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;
using Prospector.Infrastructure.Persistence;
using Prospector.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Tests.Persistence;

public sealed class AcceptProspectPersistenceTests
{
    [Fact]
    public async Task Given_PeopleSavedBeforeTheProspect_When_HandleAsync_Then_ReturnsTheIdOfThePersonItAdded()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var prospectId = await SaveProspectAfterTwoPeopleAsync(database);
        await using var session = database.CreateContext();

        var personId = await Handler(session).HandleAsync(prospectId, CancellationToken.None);

        await using var read = database.CreateContext();
        var added = await read.People.Include(p => p.Profiles).SingleAsync(p => p.Id == personId);
        added.Name.ShouldBe("Jane Doe");
        added.Profiles.ShouldHaveSingleItem().Key.ShouldBe(Jane);
    }

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
    private static readonly PlatformId Clay = PlatformId.From("clay");
    private static readonly ProfileKey Jane = ProfileKey.Create(PlatformId.From("linkedin"), "jane");

    #endregion

    #region Helpers

    private static AcceptProspect Handler(ProspectorDbContext session)
    {
        var clock = new FixedTimeProvider(Now);
        return new AcceptProspect(
            new ProspectRepository(session),
            new CompanyDirectory(new CompanyRepository(session), clock),
            new PersonRepository(session),
            new UnitOfWork(session),
            clock);
    }

    // Two people come first, so the id of the next person differs from the prospect's: returning the wrong one shows.
    private static async Task<int> SaveProspectAfterTwoPeopleAsync(SqliteDatabase database)
    {
        await using var context = database.CreateContext();
        context.People.AddRange(
            Person.Create("Ann", title: null, company: null, location: null, Now),
            Person.Create("Bob", title: null, company: null, location: null, Now));
        var prospect = Prospect.Discover(
            Jane, new ProspectProfile("Jane Doe", null, null, null, "https://www.linkedin.com/in/jane", null), Clay, null, Now);
        context.Prospects.Add(prospect);
        await context.SaveChangesAsync();
        return prospect.Id;
    }

    #endregion
}
