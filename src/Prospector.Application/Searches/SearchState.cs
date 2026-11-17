using Prospector.Domain.Searches;

namespace Prospector.Application.Searches;

/// <summary>
/// Where a search slice stands: whether it ran, which page comes next and with which cursor.
/// </summary>
public sealed record SearchState(
    bool Exists,
    int? SearchId,
    string FiltersHash,
    string Filters,
    SearchStatus? Status,
    bool CanRun,
    int NextPageNo,
    string? CursorOut,
    int PagesFetched,
    int ReturnedTotal,
    int NewTotal,
    DateTimeOffset? LastRunAt,
    DateTimeOffset? RecheckAfter)
{
    internal static SearchState CreateNotStarted(SearchFilters filters) =>
        new(false, null, filters.Hash, filters.CanonicalJson, null, true, 1, null, 0, 0, 0, null, null);

    internal static SearchState FromSearch(Search search, DateTimeOffset now) => new(
        true,
        search.Id,
        search.FiltersHash,
        search.FiltersJson,
        search.Status,
        search.CanRun(now),
        search.NextPageNo,
        search.LastPage?.CursorOut,
        search.Pages.Count,
        search.Pages.Sum(p => p.Returned),
        search.Pages.Sum(p => p.NewCount),
        search.LastRunAt,
        search.RecheckAfter);
}
