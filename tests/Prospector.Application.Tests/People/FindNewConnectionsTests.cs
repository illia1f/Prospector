using Prospector.Application.People;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Application.Tests.People;

public sealed class FindNewConnectionsTests
{
    [Theory]
    [InlineData(OutreachStatus.NotContacted)]
    [InlineData(OutreachStatus.RequestSent)]
    public async Task Given_PersonNotConnectedYetInTheList_When_HandleAsync_Then_FindsThemWithTheDayWeConnected(OutreachStatus status)
    {
        var jane = NewPerson(1, "Jane Doe", status, "linkedin:jane");

        var result = await Finder(jane).HandleAsync([Reported("jane")], CancellationToken.None);

        var found = result.People.ShouldHaveSingleItem();
        found.PersonId.ShouldBe(1);
        found.Name.ShouldBe("Jane Doe");
        found.Company.ShouldBe("Monzo");
        found.Outreach.ShouldBe(status);
        found.ConnectedOn.ShouldBe(ConnectedOn);
    }

    [Theory]
    [InlineData(OutreachStatus.Connected)]
    [InlineData(OutreachStatus.Messaged)]
    [InlineData(OutreachStatus.Replied)]
    public async Task Given_PersonAlreadyConnectedOrFurtherInTheList_When_HandleAsync_Then_LeavesThemOut(OutreachStatus status)
    {
        var jane = NewPerson(1, "Jane Doe", status, "linkedin:jane");

        var result = await Finder(jane).HandleAsync([Reported("jane")], CancellationToken.None);

        result.People.ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_RequestsMissingFromTheList_When_HandleAsync_Then_CountsThemAsStillWaiting()
    {
        var accepted = NewPerson(1, "Jane Doe", OutreachStatus.RequestSent, "linkedin:jane");
        var waiting = NewPerson(2, "Sam Roe", OutreachStatus.RequestSent, "linkedin:sam");
        var untouched = NewPerson(3, "Kim Poe", OutreachStatus.NotContacted, "linkedin:kim");

        var result = await Finder(accepted, waiting, untouched).HandleAsync([Reported("jane")], CancellationToken.None);

        result.People.ShouldHaveSingleItem().PersonId.ShouldBe(1);
        result.RequestsStillWaiting.ShouldBe(1);
    }

    [Fact]
    public async Task Given_PersonWithSeveralProfiles_When_HandleAsync_Then_MatchesAnyOfThem()
    {
        var jane = NewPerson(1, "Jane Doe", OutreachStatus.RequestSent, "clay:c-1", "linkedin:jane");

        var result = await Finder(jane).HandleAsync([Reported("jane")], CancellationToken.None);

        result.People.ShouldHaveSingleItem().PersonId.ShouldBe(1);
    }

    [Fact]
    public async Task Given_PeopleConnectedOnDifferentDays_When_HandleAsync_Then_GivesEachTheirOwnDay()
    {
        var jane = NewPerson(1, "Jane Doe", OutreachStatus.RequestSent, "linkedin:jane");
        var sam = NewPerson(2, "Sam Roe", OutreachStatus.RequestSent, "linkedin:sam");
        var earlier = ConnectedOn.AddDays(-3);

        var result = await Finder(jane, sam).HandleAsync(
            [Reported("jane"), Reported("sam", connectedOn: earlier)], CancellationToken.None);

        result.People.Select(found => (found.PersonId, found.ConnectedOn)).ShouldBe([(1, ConnectedOn), (2, earlier)]);
    }

    [Fact]
    public async Task Given_SameProfileListedTwice_When_HandleAsync_Then_FindsThePersonOnceByItsFirstEntry()
    {
        var jane = NewPerson(1, "Jane Doe", OutreachStatus.RequestSent, "linkedin:jane");

        var result = await Finder(jane).HandleAsync(
            [Reported("jane"), Reported("jane", connectedOn: ConnectedOn.AddDays(-3))], CancellationToken.None);

        result.People.ShouldHaveSingleItem().ConnectedOn.ShouldBe(ConnectedOn);
    }

    [Fact]
    public async Task Given_ConnectionNobodyKnows_When_HandleAsync_Then_ListsThemAsNewcomer()
    {
        var jane = NewPerson(1, "Jane Doe", OutreachStatus.Connected, "linkedin:jane");

        var result = await Finder(jane).HandleAsync([Reported("jane"), Reported("sam", "Sam Roe")], CancellationToken.None);

        result.Newcomers.ShouldHaveSingleItem().ShouldBe(Reported("sam", "Sam Roe"));
        result.People.ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_ConnectionKnownAsProspect_When_HandleAsync_Then_LeavesThemToTriage()
    {
        _prospects.Add(Key("sam"));

        var result = await Finder().HandleAsync([Reported("sam", "Sam Roe")], CancellationToken.None);

        result.Newcomers.ShouldBeEmpty();
        result.NamelessNewcomers.ShouldBe(0);
    }

    [Fact]
    public async Task Given_NamelessConnectionKnownAsProspect_When_HandleAsync_Then_DoesNotCountThemAsNewcomer()
    {
        _prospects.Add(Key("sam"));

        var result = await Finder().HandleAsync([Reported("sam", name: null)], CancellationToken.None);

        result.NamelessNewcomers.ShouldBe(0);
    }

    [Fact]
    public async Task Given_NewcomerWithoutAName_When_HandleAsync_Then_CountsThemInsteadOfListingThem()
    {
        var result = await Finder().HandleAsync([Reported("sam", name: null), Reported("kim", "Kim Poe")], CancellationToken.None);

        result.Newcomers.ShouldHaveSingleItem().Name.ShouldBe("Kim Poe");
        result.NamelessNewcomers.ShouldBe(1);
    }

    [Fact]
    public async Task Given_SeveralNewcomersOneListedTwice_When_HandleAsync_Then_ListsEachOnceByName()
    {
        var result = await Finder().HandleAsync(
            [Reported("sam", "Sam Roe"), Reported("kim", "Kim Poe"), Reported("sam", "Sam Roe")], CancellationToken.None);

        result.Newcomers.Select(newcomer => newcomer.Name).ShouldBe(["Kim Poe", "Sam Roe"]);
    }

    #region Initialization

    private static readonly DateOnly ConnectedOn = new(2026, 11, 20);
    private static readonly DateTimeOffset Now = new(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);

    private readonly List<ProfileKey> _prospects = [];

    #endregion

    #region Helpers

    // Everyone in the network is known by their profiles; so is each prospect.
    private FindNewConnections Finder(params PersonSummary[] network)
    {
        var known = new FakeKnownProfiles();
        known.Keys.UnionWith(network.SelectMany(person => person.Profiles).Select(profile => ProfileKey.Parse(profile.Key)));
        known.Keys.UnionWith(_prospects);
        return new FindNewConnections(new FakePeople(network), known);
    }

    private static ProfileKey Key(string slug) => ProfileKey.Create(PlatformId.From("linkedin"), slug);

    private static ReportedConnection Reported(string slug, string? name = "Jane Doe", DateOnly? connectedOn = null) => new(
        Key(slug),
        connectedOn ?? ConnectedOn,
        name,
        Title: "Engineer",
        Company: "Monzo",
        ProfileUrl: $"https://www.linkedin.com/in/{slug}");

    private static PersonSummary NewPerson(int id, string name, OutreachStatus outreach, params string[] profileKeys) => new(
        id,
        name,
        Title: null,
        Company: "Monzo",
        Location: null,
        [.. profileKeys.Select(key => new ProfileSummary(key, ProfileKey.Parse(key).Platform.Value, Url: null))],
        outreach,
        OutreachChangedAt: Now,
        CreatedAt: Now);

    // A fake, not a substitute: it applies the status filter it is given, so asking for the wrong statuses shows.
    private sealed class FakePeople(IReadOnlyList<PersonSummary> network) : IPeopleQueries
    {
        public Task<IReadOnlyList<PersonSummary>> FindAsync(string? name, string? company, int? limit, CancellationToken cancellationToken) =>
            Task.FromResult(network);

        public Task<IReadOnlyList<PersonSummary>> FindByOutreachAsync(
            IReadOnlyCollection<OutreachStatus> statuses, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PersonSummary>>([.. network.Where(p => statuses.Contains(p.Outreach))]);
    }

    #endregion
}
