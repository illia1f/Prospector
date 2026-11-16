using Prospector.Domain.People;
using Prospector.Domain.Platforms;
using Prospector.Domain.Searches;

namespace Prospector.Domain.Tests.Searches;

public sealed class SearchTests
{
    [Fact]
    public void Given_GoodYield_When_RecordPage_Then_StaysActiveAndAdvancesTheCursor()
    {
        var search = NewSearch();

        search.RecordPage(new PageFetch(1, null, "task-2", Restarted: false), Keys(10), newCount: 8, Now);

        search.Status.ShouldBe(SearchStatus.Active);
        search.NextPageNo.ShouldBe(2);
        (search.LastPage?.CursorOut).ShouldBe("task-2");
        search.Hits.Count.ShouldBe(10);
    }

    [Fact]
    public void Given_SourceHasNoMorePages_When_RecordPage_Then_ExhaustsUntilTheRecheck()
    {
        var search = NewSearch();

        search.RecordPage(new PageFetch(1, null, CursorOut: null, Restarted: false), Keys(10), newCount: 10, Now);

        search.Status.ShouldBe(SearchStatus.Exhausted);
        search.RecheckAfter.ShouldBe(Now + Search.RecheckInterval);
        search.CanRun(Now).ShouldBeFalse();
        search.CanRun(Now + Search.RecheckInterval).ShouldBeTrue();
    }

    [Fact]
    public void Given_OneLowYieldPage_When_RecordPage_Then_StaysActive()
    {
        var search = NewSearch();

        search.RecordPage(new PageFetch(1, null, "task-2", false), Keys(10), newCount: 1, Now);

        search.Status.ShouldBe(SearchStatus.Active);
    }

    [Fact]
    public void Given_TwoLowYieldPagesInARow_When_RecordPage_Then_Exhausts()
    {
        var search = NewSearch();
        search.RecordPage(new PageFetch(1, null, "task-2", false), Keys(10), newCount: 1, Now);

        search.RecordPage(new PageFetch(2, "task-2", "task-3", false), Keys(10, offset: 10), newCount: 1, Now);

        search.Status.ShouldBe(SearchStatus.Exhausted);
    }

    [Fact]
    public void Given_WrongPageNumber_When_RecordPage_Then_Throws()
    {
        var search = NewSearch();
        search.RecordPage(new PageFetch(1, null, "task-2", false), Keys(5), newCount: 5, Now);

        Should.Throw<DomainException>(() => search.RecordPage(new PageFetch(1, null, "task-2", false), Keys(5), newCount: 0, Now));
    }

    [Fact]
    public void Given_ExhaustedSearch_When_RecordPage_Then_Throws()
    {
        var search = NewSearch();
        search.RecordPage(new PageFetch(1, null, CursorOut: null, false), Keys(5), newCount: 5, Now);

        Should.Throw<DomainException>(() => search.RecordPage(new PageFetch(2, null, null, true), Keys(5), newCount: 0, Now));
    }

    [Fact]
    public void Given_NewCountAboveReturned_When_RecordPage_Then_Throws() =>
        Should.Throw<DomainException>(() => NewSearch().RecordPage(new PageFetch(1, null, "t", false), Keys(2), newCount: 3, Now));

    #region Initialization

    private static readonly DateTimeOffset Now = new(2026, 11, 18, 12, 0, 0, TimeSpan.Zero);
    private static readonly PlatformId Clay = PlatformId.From("clay");

    #endregion

    #region Helpers

    private static Search NewSearch() =>
        Search.Start(Clay, SearchFilters.FromJson("""{"company":"monzo"}"""), Now);

    private static List<ProfileKey> Keys(int count, int offset = 0) =>
        Enumerable.Range(offset, count).Select(i => ProfileKey.Create(Clay, $"c{i}")).ToList();

    #endregion
}
