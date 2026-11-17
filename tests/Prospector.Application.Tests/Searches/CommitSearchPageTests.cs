using Prospector.Application.Common;
using Prospector.Application.Platforms;
using Prospector.Application.Platforms.LinkedIn;
using Prospector.Application.Prospects;
using Prospector.Application.Searches;
using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;
using Prospector.Domain.Searches;

namespace Prospector.Application.Tests.Searches;

public sealed class CommitSearchPageTests
{
    [Fact]
    public async Task Given_KnownAndUnknownPeople_When_HandleAsync_Then_CreatesProspectsOnlyForUnknownPeople()
    {
        _known.Keys.Add(ProfileKey.Create(PlatformId.From("linkedin"), "already-known"));

        var result = await Handler().HandleAsync(
            Page(1, cursorOut: "task-2", Person("Known", "linkedin.com/in/already-known"), Person("New One", "linkedin.com/in/new-one")),
            CancellationToken.None);

        result.Returned.ShouldBe(2);
        result.NewProspectIds.ShouldHaveSingleItem();
        var prospect = _prospects.Added.ShouldHaveSingleItem();
        prospect.Key.Value.ShouldBe("linkedin:new-one");
        prospect.Status.ShouldBe(ProspectStatus.New);
    }

    [Fact]
    public async Task Given_PageOfPeople_When_HandleAsync_Then_SavesOnce()
    {
        await Handler().HandleAsync(
            Page(1, cursorOut: "task-2", Person("Jane", "linkedin.com/in/jane"), Person("John", "linkedin.com/in/john")),
            CancellationToken.None);

        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Given_SamePersonTwiceOnOnePage_When_HandleAsync_Then_CountsThemOnce()
    {
        var result = await Handler().HandleAsync(
            Page(1, cursorOut: "task-2", Person("Jane", "linkedin.com/in/jane"), Person("Jane D.", "https://www.linkedin.com/in/JANE/")),
            CancellationToken.None);

        result.Returned.ShouldBe(1);
        _prospects.Added.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Given_FirstPage_When_HandleAsync_Then_StartsTheSearchAndStoresTheCursor()
    {
        await Handler().HandleAsync(Page(1, cursorOut: "task-2", Person("Jane", "linkedin.com/in/jane")), CancellationToken.None);

        var search = _searches.Added.ShouldHaveSingleItem();
        search.FiltersHash.ShouldBe("9e6ff40a3d3da2ee");
        (search.LastPage?.CursorOut).ShouldBe("task-2");
    }

    [Fact]
    public async Task Given_SameFiltersOnTwoSources_When_HandleAsync_Then_StartsTwoSearches()
    {
        await Handler().HandleAsync(Page(1, cursorOut: "t", Person("Jane", "linkedin.com/in/jane")) with { Source = "clay" }, CancellationToken.None);
        await Handler().HandleAsync(Page(1, cursorOut: "t", Person("John", "linkedin.com/in/john")) with { Source = "apollo" }, CancellationToken.None);

        _searches.Added.Select(s => s.Source.Value).ShouldBe(["clay", "apollo"]);
    }

    [Fact]
    public async Task Given_SourceSpelledDifferently_When_HandleAsync_Then_ContinuesTheSameSearch()
    {
        await Handler().HandleAsync(Page(1, cursorOut: "t", Person("Jane", "linkedin.com/in/jane")), CancellationToken.None);
        await Handler().HandleAsync(Page(2, cursorOut: "u", Person("John", "linkedin.com/in/john")) with { Source = " Clay " }, CancellationToken.None);

        _searches.Added.ShouldHaveSingleItem().Pages.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Given_PersonWithOnlyAnExternalId_When_HandleAsync_Then_KeysThemByTheSource()
    {
        await Handler().HandleAsync(
            Page(1, cursorOut: "t", new DiscoveredPerson("Jane", null, null, null, ProfileUrl: null, ExternalId: "c-1")),
            CancellationToken.None);

        var prospect = _prospects.Added.ShouldHaveSingleItem();
        prospect.Key.Value.ShouldBe("clay:c-1");
        prospect.ExternalId.ShouldBe("c-1");
        prospect.Source.Value.ShouldBe("clay");
    }

    #region Initialization

    private const string Filters = """{"company":"monzo","titles":["engineering manager"]}""";

    private readonly FakeSearches _searches = new();
    private readonly FakeKnownProfiles _known = new();
    private readonly FakeProspects _prospects = new();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    #endregion

    #region Helpers

    private CommitSearchPage Handler() => new(
        _searches,
        _known,
        _prospects,
        new ProfileKeyResolver([new LinkedInProfileIdentifier()]),
        _unitOfWork,
        new FixedTimeProvider(new DateTimeOffset(2026, 11, 18, 12, 0, 0, TimeSpan.Zero)));

    private static CommitSearchPageCommand Page(int pageNo, string? cursorOut, params DiscoveredPerson[] people) =>
        new("clay", Filters, pageNo, CursorIn: null, cursorOut, Restarted: false, TargetJobId: null, people);

    private static DiscoveredPerson Person(string name, string profileUrl) =>
        new(name, Title: null, Company: "Monzo", Location: null, profileUrl, ExternalId: null);

    // Fakes, not substitutes: each keeps what the handler stored so a later call or assertion can read it back.
    private sealed class FakeSearches : ISearchRepository
    {
        public List<Search> Added { get; } = [];

        public Task<Search?> FindByHashAsync(PlatformId source, string filtersHash, CancellationToken cancellationToken) =>
            Task.FromResult(Added.SingleOrDefault(s => s.Source == source && s.FiltersHash == filtersHash));

        public void Add(Search search) => Added.Add(search);
    }

    private sealed class FakeKnownProfiles : IProfileKeyLookup
    {
        public HashSet<ProfileKey> Keys { get; } = [];

        public Task<IReadOnlySet<ProfileKey>> FindKnownAsync(IReadOnlyCollection<ProfileKey> keys, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<ProfileKey>>(keys.Where(Keys.Contains).ToHashSet());
    }

    private sealed class FakeProspects : IProspectRepository
    {
        public List<Prospect> Added { get; } = [];

        public Task<Prospect?> FindAsync(int id, CancellationToken cancellationToken) => Task.FromResult<Prospect?>(null);

        public void AddRange(IEnumerable<Prospect> prospects) => Added.AddRange(prospects);
    }

    #endregion
}
