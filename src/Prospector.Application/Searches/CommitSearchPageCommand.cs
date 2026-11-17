namespace Prospector.Application.Searches;

public sealed record CommitSearchPageCommand(
    string Source,
    string FiltersJson,
    int PageNo,
    string? CursorIn,
    string? CursorOut,
    bool Restarted,
    int? TargetJobId,
    IReadOnlyList<DiscoveredPerson> Results);
