using Prospector.Domain.People;
using Prospector.Domain.Platforms;

namespace Prospector.Domain.Searches;

/// <summary>
/// One search slice (source + normalised filters) and its page log. The latest page's <see cref="SearchPage.CursorOut"/>
/// is where the next session continues, so no session repeats a path another one already walked.
/// </summary>
public sealed class Search
{
    /// <summary>
    /// A page whose share of new people is below this counts as low yield.
    /// </summary>
    public const double LowYieldRate = 0.2;

    /// <summary>
    /// This many low-yield pages in a row exhaust a search.
    /// </summary>
    public const int LowYieldPagesToExhaust = 2;

    /// <summary>
    /// How long an exhausted search rests before it may run again (people change jobs).
    /// </summary>
    public static readonly TimeSpan RecheckInterval = TimeSpan.FromDays(60);

    private readonly List<SearchPage> _pages = [];
    private readonly List<SearchHit> _hits = [];

    private Search()
    {
    }

    public int Id { get; private set; }

    public PlatformId Source { get; private set; } = null!;

    public string FiltersJson { get; private set; } = null!;

    public string FiltersHash { get; private set; } = null!;

    public SearchStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? LastRunAt { get; private set; }

    public DateTimeOffset? RecheckAfter { get; private set; }

    public IReadOnlyCollection<SearchPage> Pages => _pages;

    public IReadOnlyCollection<SearchHit> Hits => _hits;

    public SearchPage? LastPage => _pages.MaxBy(p => p.PageNo);

    public int NextPageNo => (LastPage?.PageNo ?? 0) + 1;

    public static Search Start(PlatformId source, SearchFilters filters, DateTimeOffset createdAt) => new()
    {
        Source = source,
        FiltersJson = filters.CanonicalJson,
        FiltersHash = filters.Hash,
        Status = SearchStatus.Active,
        CreatedAt = createdAt,
    };

    public bool CanRun(DateTimeOffset now) => Status == SearchStatus.Active || RecheckAfter <= now;

    /// <param name="fetch">
    /// The page and its cursors.
    /// </param>
    /// <param name="returnedKeys">
    /// Every profile the page returned, new or already known.
    /// </param>
    /// <param name="newCount">
    /// How many of them were new to the whole database.
    /// </param>
    /// <param name="fetchedAt">
    /// When the page was fetched.
    /// </param>
    public void RecordPage(PageFetch fetch, IReadOnlyCollection<ProfileKey> returnedKeys, int newCount, DateTimeOffset fetchedAt)
    {
        if (!CanRun(fetchedAt))
        {
            throw new DomainException($"Search {FiltersHash} is exhausted until {RecheckAfter:yyyy-MM-dd}. Try a different slice.");
        }

        if (fetch.PageNo != NextPageNo)
        {
            throw new DomainException(
                $"Expected page {NextPageNo} of search {FiltersHash}, got {fetch.PageNo}. Another session may have saved it; reload the search state.");
        }

        if (newCount < 0 || newCount > returnedKeys.Count)
        {
            throw new DomainException($"New count {newCount} must be between 0 and the {returnedKeys.Count} returned profiles.");
        }

        _pages.Add(SearchPage.Create(fetch, returnedKeys.Count, newCount, fetchedAt));
        AddHits(returnedKeys, fetchedAt);
        LastRunAt = fetchedAt;
        UpdateStatus(fetchedAt);
    }

    private void AddHits(IEnumerable<ProfileKey> keys, DateTimeOffset seenAt)
    {
        foreach (var key in keys.Distinct().Where(key => _hits.All(h => h.Key != key)))
        {
            _hits.Add(SearchHit.Create(key, seenAt));
        }
    }

    private void UpdateStatus(DateTimeOffset now)
    {
        if (IsExhausted())
        {
            Status = SearchStatus.Exhausted;
            RecheckAfter = now + RecheckInterval;
        }
        else
        {
            Status = SearchStatus.Active;
            RecheckAfter = null;
        }
    }

    private bool IsExhausted()
    {
        if (LastPage is { HasMore: false })
        {
            return true;
        }

        var recent = _pages.OrderByDescending(p => p.PageNo).Take(LowYieldPagesToExhaust).ToList();
        return recent.Count == LowYieldPagesToExhaust && recent.All(p => p.NewRate < LowYieldRate);
    }
}
