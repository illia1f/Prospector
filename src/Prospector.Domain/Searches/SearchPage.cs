namespace Prospector.Domain.Searches;

/// <summary>
/// One fetched page of a search. (SearchId, PageNo) is unique, which stops two sessions saving the same page.
/// </summary>
public sealed class SearchPage
{
    private SearchPage()
    {
    }

    public int SearchId { get; private set; }

    public int PageNo { get; private set; }

    public string? CursorIn { get; private set; }

    public string? CursorOut { get; private set; }

    public int Returned { get; private set; }

    public int NewCount { get; private set; }

    public bool Restarted { get; private set; }

    public DateTimeOffset FetchedAt { get; private set; }

    public bool HasMore => CursorOut is not null;

    public double NewRate => Returned == 0 ? 0 : (double)NewCount / Returned;

    internal static SearchPage Create(PageFetch fetch, int returned, int newCount, DateTimeOffset fetchedAt) => new()
    {
        PageNo = fetch.PageNo,
        CursorIn = fetch.CursorIn,
        CursorOut = fetch.CursorOut,
        Restarted = fetch.Restarted,
        Returned = returned,
        NewCount = newCount,
        FetchedAt = fetchedAt,
    };
}
