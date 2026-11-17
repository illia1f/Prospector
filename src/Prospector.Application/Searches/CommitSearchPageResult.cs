using Prospector.Domain.Searches;

namespace Prospector.Application.Searches;

/// <summary>
/// Ids of the prospects the page created, and the search status after it.
/// </summary>
public sealed record CommitSearchPageResult(
    int SearchId,
    int PageNo,
    int Returned,
    IReadOnlyList<int> NewProspectIds,
    SearchStatus Status);
