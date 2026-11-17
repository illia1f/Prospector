using Prospector.Application.Common;

namespace Prospector.Application.People;

/// <summary>
/// Looks up people already in my network, e.g. warm contacts at a company before searching for new ones.
/// </summary>
public sealed class FindPeople(IPeopleQueries people)
{
    public Task<IReadOnlyList<PersonSummary>> HandleAsync(string? name, string? company, int limit, CancellationToken cancellationToken) =>
        people.FindAsync(name, company, QueryLimits.Clamp(limit), cancellationToken);
}
