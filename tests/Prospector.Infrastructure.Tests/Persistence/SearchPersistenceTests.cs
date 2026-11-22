using Prospector.Application.Common;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;
using Prospector.Domain.Searches;
using Prospector.Infrastructure.Persistence;
using Prospector.Infrastructure.Persistence.Queries;
using Prospector.Infrastructure.Persistence.Repositories;

namespace Prospector.Infrastructure.Tests.Persistence;

public sealed class SearchPersistenceTests
{
    [Fact]
    public async Task Given_TwoSessionsSavingTheSamePage_When_SaveChangesAsync_Then_SecondGetsConflict()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveFirstPageAsync(database);
        // Both sessions load the search while it has one page.
        await using var sessionA = database.CreateContext();
        await using var sessionB = database.CreateContext();
        var searchA = await new SearchRepository(sessionA).FindByHashAsync(Clay, Filters.Hash, CancellationToken.None);
        var searchB = await new SearchRepository(sessionB).FindByHashAsync(Clay, Filters.Hash, CancellationToken.None);
        searchB!.RecordPage(new PageFetch(2, "task-2", "task-3", false), Keys("b"), 1, Now);
        await new UnitOfWork(sessionB).SaveChangesAsync(CancellationToken.None);

        searchA!.RecordPage(new PageFetch(2, "task-2", "task-3", false), Keys("a"), 1, Now);

        await Should.ThrowAsync<ConflictException>(() => new UnitOfWork(sessionA).SaveChangesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Given_SavedSearch_When_FindByHashAsync_Then_RestoresPagesAndCursor()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveFirstPageAsync(database);
        await using var context = database.CreateContext();

        var search = await new SearchRepository(context).FindByHashAsync(Clay, Filters.Hash, CancellationToken.None);

        search.ShouldNotBeNull();
        search.NextPageNo.ShouldBe(2);
        (search.LastPage?.CursorOut).ShouldBe("task-2");
        search.Hits.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Given_SameFiltersOnAnotherSource_When_FindByHashAsync_Then_FindsNothing()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await SaveFirstPageAsync(database);
        await using var context = database.CreateContext();

        var search = await new SearchRepository(context).FindByHashAsync(PlatformId.From("apollo"), Filters.Hash, CancellationToken.None);

        search.ShouldBeNull();
    }

    [Fact]
    public async Task Given_ProspectWithSourceAndExternalId_When_SaveChangesAsync_Then_BothRoundTrip()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await using (var context = database.CreateContext())
        {
            context.Prospects.Add(Prospect.Discover(
                ProfileKey.Create(Clay, "c-1"), new ProspectProfile("Jane", null, null, null, null, "c-1"), Clay, null, Now));
            await context.SaveChangesAsync();
        }

        await using var readContext = database.CreateContext();
        var prospect = readContext.Prospects.ShouldHaveSingleItem();

        prospect.Source.ShouldBe(Clay);
        prospect.ExternalId.ShouldBe("c-1");
    }

    [Fact]
    public async Task Given_KnownAndUnknownKeys_When_FindKnownAsync_Then_MatchesProspectsByProfileKey()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var known = ProfileKey.Create(LinkedIn, "known");
        await using (var context = database.CreateContext())
        {
            context.Prospects.Add(Prospect.Discover(known, new ProspectProfile("Known", null, null, null, null, null), Clay, null, Now));
            await context.SaveChangesAsync();
        }

        await using var lookupContext = database.CreateContext();
        var found = await new ProfileKeyLookup(lookupContext).FindKnownAsync(
            [known, ProfileKey.Create(LinkedIn, "unknown")],
            CancellationToken.None);

        found.ShouldHaveSingleItem().ShouldBe(known);
    }

    [Fact]
    public async Task Given_KeyOfAPersonAndKeyOfAProspect_When_FindKnownAsync_Then_MatchesBoth()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        var ofPerson = ProfileKey.Create(LinkedIn, "person");
        var ofProspect = ProfileKey.Create(LinkedIn, "prospect");
        await using (var context = database.CreateContext())
        {
            var person = Person.Create("Jane", title: null, company: null, location: null, Now);
            person.AddProfile(ofPerson, url: null, Now);
            context.People.Add(person);
            context.Prospects.Add(NewProspect("prospect"));
            await context.SaveChangesAsync();
        }

        await using var lookupContext = database.CreateContext();
        var found = await new ProfileKeyLookup(lookupContext).FindKnownAsync(
            [ofPerson, ofProspect, ProfileKey.Create(LinkedIn, "unknown")],
            CancellationToken.None);

        found.ShouldBe([ofPerson, ofProspect], ignoreOrder: true);
    }

    // An import of my connections asks about every one of them at once, and LinkedIn allows a member 30,000.
    [Fact]
    public async Task Given_AsManyKeysAsTheLargestConnectionsList_When_FindKnownAsync_Then_StillFindsTheKnownOne()
    {
        const int LargestList = 30_000;
        await using var database = await SqliteDatabase.CreateAsync();
        await using (var context = database.CreateContext())
        {
            context.Prospects.Add(NewProspect($"member-{LargestList}"));
            await context.SaveChangesAsync();
        }

        await using var lookupContext = database.CreateContext();
        var found = await new ProfileKeyLookup(lookupContext).FindKnownAsync(
            [.. Enumerable.Range(1, LargestList).Select(n => ProfileKey.Create(LinkedIn, $"member-{n}"))],
            CancellationToken.None);

        found.ShouldHaveSingleItem().ShouldBe(ProfileKey.Create(LinkedIn, $"member-{LargestList}"));
    }

    [Fact]
    public async Task Given_SnoozedProspects_When_ListTriageAsync_Then_IncludesThemOnlyAfterTheSnoozeEnds()
    {
        await using var database = await SqliteDatabase.CreateAsync();
        await using (var context = database.CreateContext())
        {
            var dueBack = NewProspect("due-back");
            dueBack.Snooze(Now.AddDays(1), Now);
            var stillSnoozed = NewProspect("still-snoozed");
            stillSnoozed.Snooze(Now.AddDays(30), Now);
            context.Prospects.AddRange(NewProspect("new"), dueBack, stillSnoozed);
            await context.SaveChangesAsync();
        }

        await using var queryContext = database.CreateContext();
        var triage = await new ProspectQueries(queryContext).ListTriageAsync(Now.AddDays(2), 50, CancellationToken.None);

        triage.Select(p => p.ProfileKey).Order().ShouldBe(["linkedin:due-back", "linkedin:new"]);
    }

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly PlatformId Clay = PlatformId.From("clay");
    private static readonly PlatformId LinkedIn = PlatformId.From("linkedin");
    private static readonly SearchFilters Filters = SearchFilters.FromJson("""{"company":"monzo"}""");

    #endregion

    #region Helpers

    private static async Task SaveFirstPageAsync(SqliteDatabase database)
    {
        await using var context = database.CreateContext();
        var search = Search.Start(Clay, Filters, Now);
        search.RecordPage(new PageFetch(1, null, "task-2", false), Keys("first"), 1, Now);
        context.Searches.Add(search);
        await context.SaveChangesAsync();
    }

    private static List<ProfileKey> Keys(string id) => [ProfileKey.Create(Clay, id)];

    private static Prospect NewProspect(string slug) => Prospect.Discover(
        ProfileKey.Create(LinkedIn, slug),
        new ProspectProfile(slug, null, null, null, null, null),
        Clay,
        null,
        Now);

    #endregion
}
