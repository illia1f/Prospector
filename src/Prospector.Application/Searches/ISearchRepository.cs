using Prospector.Domain.Platforms;
using Prospector.Domain.Searches;

namespace Prospector.Application.Searches;

public interface ISearchRepository
{
    /// <summary>
    /// The search with its pages and hits, or null if this slice never ran.
    /// </summary>
    Task<Search?> FindByHashAsync(PlatformId source, string filtersHash, CancellationToken cancellationToken);

    void Add(Search search);
}
