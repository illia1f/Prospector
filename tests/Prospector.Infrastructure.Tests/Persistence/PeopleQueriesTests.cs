using Prospector.Application.Common;
using Prospector.Domain.Companies;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Infrastructure.Persistence.Queries;

namespace Prospector.Infrastructure.Tests.Persistence;

public sealed class PeopleQueriesTests
{
    [Fact]
    public async Task Given_PeopleAtSeveralStatuses_When_FindByOutreachAsync_Then_ReturnsOnlyTheAskedOnesWithTheirProfiles()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveAsync(
            database,
            NewPerson("Cy", OutreachStatus.Messaged),
            NewPerson("Bob", OutreachStatus.RequestSent),
            NewPerson("Ann", OutreachStatus.NotContacted));
        await using var context = database.CreateContext();

        var found = await new PeopleQueries(context).FindByOutreachAsync(
            [OutreachStatus.NotContacted, OutreachStatus.RequestSent], CancellationToken.None);

        found.Select(p => p.Name).ShouldBe(["Ann", "Bob"]);
        found[1].Outreach.ShouldBe(OutreachStatus.RequestSent);
        found[1].Profiles.ShouldHaveSingleItem().Key.ShouldBe("linkedin:bob");
    }

    [Fact]
    public async Task Given_PersonAtACompanyContactedLater_When_FindByOutreachAsync_Then_GivesTheirCompanyAndWhenTheStatusChanged()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var ann = Person.Create("Ann", title: null, Company.Create("Monzo", Now), location: null, Now);
        ann.ChangeOutreach(OutreachStatus.RequestSent, Now.AddDays(2));
        await SaveAsync(database, ann);
        await using var context = database.CreateContext();

        var found = await new PeopleQueries(context).FindByOutreachAsync([OutreachStatus.RequestSent], CancellationToken.None);

        var summary = found.ShouldHaveSingleItem();
        summary.Company.ShouldBe("Monzo");
        summary.OutreachChangedAt.ShouldBe(Now.AddDays(2));
    }

    [Fact]
    public async Task Given_MorePeopleThanAListShows_When_FindByOutreachAsync_Then_ReturnsThemAll()
    {
        const int Count = QueryLimits.Max + 1;
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveAsync(database, [.. Enumerable.Range(1, Count).Select(n => NewPerson($"Person {n}", OutreachStatus.RequestSent))]);
        await using var context = database.CreateContext();

        var found = await new PeopleQueries(context).FindByOutreachAsync([OutreachStatus.RequestSent], CancellationToken.None);

        found.Count.ShouldBe(Count);
    }

    [Fact]
    public async Task Given_MorePeopleThanAListShowsAndNoLimit_When_FindAsync_Then_ReturnsThemAll()
    {
        const int Count = QueryLimits.Max + 1;
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveAsync(database, [.. Enumerable.Range(1, Count).Select(n => NewPerson($"Person {n}", OutreachStatus.Connected))]);
        await using var context = database.CreateContext();

        var found = await new PeopleQueries(context).FindAsync(name: null, company: null, limit: null, CancellationToken.None);

        found.Count.ShouldBe(Count);
    }

    [Fact]
    public async Task Given_ALimit_When_FindAsync_Then_ReturnsThatManyByName()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveAsync(
            database,
            NewPerson("Cy", OutreachStatus.NotContacted),
            NewPerson("Bob", OutreachStatus.NotContacted),
            NewPerson("Ann", OutreachStatus.NotContacted));
        await using var context = database.CreateContext();

        var found = await new PeopleQueries(context).FindAsync(name: null, company: null, limit: 2, CancellationToken.None);

        found.Select(p => p.Name).ShouldBe(["Ann", "Bob"]);
    }

    [Fact]
    public async Task Given_NameAndCompanyFragments_When_FindAsync_Then_ReturnsOnlyThoseMatchingBoth()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var monzo = Company.Create("Monzo", Now);
        await SaveAsync(
            database,
            Person.Create("Ann Lee", title: null, monzo, location: null, Now),
            Person.Create("Ann Roe", title: null, Company.Create("Wise", Now), location: null, Now),
            Person.Create("Bob Lee", title: null, monzo, location: null, Now));
        await using var context = database.CreateContext();

        var found = await new PeopleQueries(context).FindAsync("ann", "MONZ", limit: null, CancellationToken.None);

        found.ShouldHaveSingleItem().Name.ShouldBe("Ann Lee");
    }

    [Fact]
    public async Task Given_PersonContactedAfterTheyWereAdded_When_FindAsync_Then_GivesWhenTheyWereAdded()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var ann = Person.Create("Ann", title: null, company: null, location: null, Now);
        ann.ChangeOutreach(OutreachStatus.RequestSent, Now.AddDays(2));
        await SaveAsync(database, ann);
        await using var context = database.CreateContext();

        var found = await new PeopleQueries(context).FindAsync(name: null, company: null, limit: null, CancellationToken.None);

        found.ShouldHaveSingleItem().CreatedAt.ShouldBe(Now);
    }

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
    private static readonly PlatformId LinkedIn = PlatformId.From("linkedin");

    #endregion

    #region Helpers

    private static async Task SaveAsync(SqliteDatabase database, params Person[] people)
    {
        await using var context = database.CreateContext();
        context.People.AddRange(people);
        await context.SaveChangesAsync();
    }

    // Their LinkedIn slug is their name in lower case, spaces as hyphens.
    private static Person NewPerson(string name, OutreachStatus status)
    {
        var person = Person.Create(name, title: null, company: null, location: null, Now);
        person.AddProfile(ProfileKey.Create(LinkedIn, name.ToLowerInvariant().Replace(' ', '-')), url: null, Now);
        if (status != person.Outreach)
        {
            person.ChangeOutreach(status, Now);
        }

        return person;
    }

    #endregion
}
