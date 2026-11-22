namespace Prospector.Application.People;

/// <summary>
/// Lists my network for a view that counts and filters the whole list itself: everyone who matches, with no limit.
/// Agents look people up with <see cref="FindPeople"/>, which caps what it returns.
/// </summary>
public sealed class BrowsePeople(IPeopleQueries people)
{
    public Task<IReadOnlyList<PersonSummary>> HandleAsync(string? name, string? company, CancellationToken cancellationToken) =>
        people.FindAsync(name, company, limit: null, cancellationToken);
}
