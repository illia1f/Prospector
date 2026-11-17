using Prospector.Domain.Platforms;
using Prospector.Domain.Searches;

namespace Prospector.Application.Searches;

/// <summary>
/// Tells an agent where a search slice stopped, so it resumes instead of repeating pages.
/// </summary>
public sealed class GetSearchState(ISearchRepository searches, TimeProvider clock)
{
    public async Task<SearchState> HandleAsync(string source, string filtersJson, CancellationToken cancellationToken)
    {
        var filters = SearchFilters.FromJson(filtersJson);
        var search = await searches.FindByHashAsync(PlatformId.From(source), filters.Hash, cancellationToken);
        return search is null ? SearchState.CreateNotStarted(filters) : SearchState.FromSearch(search, clock.GetUtcNow());
    }
}
