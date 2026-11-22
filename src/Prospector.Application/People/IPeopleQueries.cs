using Prospector.Domain.People;

namespace Prospector.Application.People;

public interface IPeopleQueries
{
    /// <summary>
    /// People whose name and current company contain the given fragments (case-insensitive), by name. A null fragment
    /// matches all; a null limit returns everyone who matches.
    /// </summary>
    Task<IReadOnlyList<PersonSummary>> FindAsync(string? name, string? company, int? limit, CancellationToken cancellationToken);

    /// <summary>
    /// Everyone whose outreach is at one of the given statuses, by name. It takes no limit: a check of the whole
    /// network must not miss anyone.
    /// </summary>
    Task<IReadOnlyList<PersonSummary>> FindByOutreachAsync(IReadOnlyCollection<OutreachStatus> statuses, CancellationToken cancellationToken);
}
