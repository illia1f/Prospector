namespace Prospector.Application.People;

public interface IPeopleQueries
{
    /// <summary>
    /// People whose name and current company contain the given fragments (case-insensitive). Null matches all.
    /// </summary>
    Task<IReadOnlyList<PersonSummary>> FindAsync(string? name, string? company, int limit, CancellationToken cancellationToken);
}
