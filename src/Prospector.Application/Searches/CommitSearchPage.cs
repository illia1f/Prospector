using Prospector.Application.Common;
using Prospector.Application.Platforms;
using Prospector.Application.Prospects;
using Prospector.Domain.Platforms;
using Prospector.Domain.Prospects;
using Prospector.Domain.Searches;

namespace Prospector.Application.Searches;

/// <summary>
/// Saves one fetched page in a single transaction: the page and its cursor, the search hits,
/// and a New prospect for every person not already known. Nothing is half-saved after a crash.
/// </summary>
public sealed class CommitSearchPage(
    ISearchRepository searches,
    IProfileKeyLookup knownProfiles,
    IProspectRepository prospects,
    ProfileKeyResolver profileKeys,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    /// <exception cref="ConflictException">
    /// Another session saved this page (or started this search) first.
    /// </exception>
    public async Task<CommitSearchPageResult> HandleAsync(CommitSearchPageCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var source = PlatformId.From(command.Source);
        var search = await FindOrStartSearchAsync(source, SearchFilters.FromJson(command.FiltersJson), now, cancellationToken);

        var returned = command.Results
            .Select(person => (Person: person, Key: profileKeys.Resolve(source, person.ProfileUrl, person.ExternalId)))
            .DistinctBy(entry => entry.Key)
            .ToList();
        var returnedKeys = returned.Select(entry => entry.Key).ToList();
        var known = await knownProfiles.FindKnownAsync(returnedKeys, cancellationToken);

        var discovered = returned
            .Where(entry => !known.Contains(entry.Key))
            .Select(entry => Prospect.Discover(entry.Key, ToProfile(entry.Person), source, command.TargetJobId, now))
            .ToList();

        search.RecordPage(new PageFetch(command.PageNo, command.CursorIn, command.CursorOut, command.Restarted), returnedKeys, discovered.Count, now);
        prospects.AddRange(discovered);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CommitSearchPageResult(search.Id, command.PageNo, returnedKeys.Count, discovered.Select(p => p.Id).ToList(), search.Status);
    }

    private async Task<Search> FindOrStartSearchAsync(PlatformId source, SearchFilters filters, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var search = await searches.FindByHashAsync(source, filters.Hash, cancellationToken);
        if (search is not null)
        {
            return search;
        }

        search = Search.Start(source, filters, now);
        searches.Add(search);
        return search;
    }

    private static ProspectProfile ToProfile(DiscoveredPerson person) =>
        new(person.Name, person.Title, person.Company, person.Location, person.ProfileUrl, person.ExternalId);
}
