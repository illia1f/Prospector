using Prospector.Application.Searches;
using Prospector.Domain.Platforms;
using Prospector.Domain.Searches;
using Microsoft.EntityFrameworkCore;

namespace Prospector.Infrastructure.Persistence.Repositories;

internal sealed class SearchRepository(ProspectorDbContext db) : ISearchRepository
{
    public Task<Search?> FindByHashAsync(PlatformId source, string filtersHash, CancellationToken cancellationToken) =>
        db.Searches
            .Include(s => s.Pages)
            .Include(s => s.Hits)
            .AsSplitQuery()
            .SingleOrDefaultAsync(s => s.Source == source && s.FiltersHash == filtersHash, cancellationToken);

    public void Add(Search search) => db.Searches.Add(search);
}
