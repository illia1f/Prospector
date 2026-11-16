namespace Prospector.Domain.Searches;

public enum SearchStatus
{
    /// <summary>
    /// More pages may hold new people.
    /// </summary>
    Active,

    /// <summary>
    /// The source has no more pages, or recent pages held almost no new people.
    /// </summary>
    Exhausted,
}
