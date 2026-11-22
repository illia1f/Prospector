using Prospector.Application.Common;
using Prospector.Application.Companies;
using Prospector.Application.People;
using Prospector.Domain.Companies;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Infrastructure.Persistence;
using Prospector.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Tests.Persistence;

public sealed class ConfirmConnectionsPersistenceTests
{
    [Fact]
    public async Task Given_FoundConnectionAndNewcomer_When_HandleAsync_Then_SavesBothAsConnected()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var janeId = await SaveRequestSentAsync(database, "Jane Doe", "jane");
        await using var session = database.CreateContext();

        await Handler(session).HandleAsync([Found(janeId)], [Newcomer("sam", "Sam Roe", "Wise")], CancellationToken.None);

        await using var read = database.CreateContext();
        var people = await read.People.Include(p => p.Profiles).Include(p => p.Company).OrderBy(p => p.Name).ToListAsync();
        people.Select(p => (p.Name, p.Outreach)).ShouldBe(
            [("Jane Doe", OutreachStatus.Connected), ("Sam Roe", OutreachStatus.Connected)]);
        people[1].Profiles.ShouldHaveSingleItem().Key.ShouldBe(Key("sam"));
        people[1].Company.ShouldNotBeNull().Name.ShouldBe("Wise");
    }

    [Fact]
    public async Task Given_NewcomerWhoIsAPersonByNow_When_HandleAsync_Then_GetsConflictAndSavesNothing()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var janeId = await SaveRequestSentAsync(database, "Jane Doe", "jane");
        await SaveRequestSentAsync(database, "Sam Roe", "sam");
        await using var session = database.CreateContext();

        await Should.ThrowAsync<ConflictException>(
            () => Handler(session).HandleAsync([Found(janeId)], [Newcomer("sam", "Sam Roe", "Wise")], CancellationToken.None));

        await using var read = database.CreateContext();
        (await read.People.CountAsync()).ShouldBe(2);
        (await read.People.SingleAsync(p => p.Id == janeId)).Outreach.ShouldBe(OutreachStatus.RequestSent);
        (await read.Companies.CountAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Given_NewcomerAtACompanySavedInAnotherCase_When_HandleAsync_Then_LinksThemToThatCompany()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await using (var context = database.CreateContext())
        {
            context.Companies.Add(Company.Create("Wise", AddedAt));
            await context.SaveChangesAsync();
        }

        await using var session = database.CreateContext();

        await Handler(session).HandleAsync([], [Newcomer("sam", "Sam Roe", "wise")], CancellationToken.None);

        await using var read = database.CreateContext();
        var company = await read.Companies.SingleAsync();
        (await read.People.SingleAsync()).CompanyId.ShouldBe(company.Id);
    }

    #region Initialization

    private static readonly DateOnly ConnectedOn = new(2026, 11, 20);
    private static readonly DateTimeOffset AddedAt = new(2026, 11, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    #endregion

    #region Helpers

    // The use case as the viewer runs it: every collaborator on one session.
    private static ConfirmConnections Handler(ProspectorDbContext session)
    {
        var clock = new FixedTimeProvider(Now);
        return new ConfirmConnections(
            new PersonRepository(session),
            new CompanyDirectory(new CompanyRepository(session), clock),
            new ProfileKeyLookup(session),
            new UnitOfWork(session),
            clock);
    }

    // Someone in my network I sent a request to, known by their LinkedIn slug.
    private static async Task<int> SaveRequestSentAsync(SqliteDatabase database, string name, string slug)
    {
        await using var context = database.CreateContext();
        var person = Person.Create(name, title: null, company: null, location: null, AddedAt);
        person.AddProfile(Key(slug), url: null, AddedAt);
        person.ChangeOutreach(OutreachStatus.RequestSent, AddedAt);
        context.People.Add(person);
        await context.SaveChangesAsync();
        return person.Id;
    }

    private static ProfileKey Key(string slug) => ProfileKey.Create(PlatformId.From("linkedin"), slug);

    private static NewConnection Found(int personId) =>
        new(personId, "Jane Doe", Company: null, OutreachStatus.RequestSent, ConnectedOn);

    private static ReportedConnection Newcomer(string slug, string name, string company) =>
        new(Key(slug), ConnectedOn, name, "Staff Engineer", company, $"https://www.linkedin.com/in/{slug}");

    #endregion
}
