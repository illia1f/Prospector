using System.ComponentModel;
using System.Text.Json;
using Prospector.Application.Searches;
using ModelContextProtocol.Server;

namespace Prospector.Mcp.Tools;

internal sealed class SearchTools(GetSearchState getSearchState, CommitSearchPage commitSearchPage)
{
    private const string SourceDescription =
        "Platform the search runs on, as a short lowercase name, e.g. \"clay\". Use the name the platform's skill gives; " +
        "the same filters on another source are a different search.";

    private const string FiltersDescription =
        "Structured search filters as a JSON object of strings or string arrays, " +
        "e.g. {\"company\":\"monzo\",\"titles\":[\"engineering manager\"]}. The server normalises them; " +
        "the same filters always map to the same search.";

    [McpServerTool(Name = "get_search_state", ReadOnly = true)]
    [Description(
        "Call before every search on a source. Returns whether this filter slice ran before, whether it can run now, " +
        "the next page number and the cursor (cursorOut) to continue from. If canRun is false, the slice is exhausted: pick another slice.")]
    public Task<SearchState> GetStateAsync(
        [Description(SourceDescription)] string source,
        [Description(FiltersDescription)] JsonElement filters,
        CancellationToken cancellationToken) =>
        ToolErrors.TranslateAsync(() => getSearchState.HandleAsync(source, filters.GetRawText(), cancellationToken));

    [McpServerTool(Name = "commit_search_page", Destructive = false)]
    [Description(
        "Save one fetched page immediately, before evaluating anyone. In one transaction it stores the page and its cursor, " +
        "records every returned profile, and creates a New prospect for each person not already known. " +
        "Returns the new prospect ids and the search status. A conflict error means another session saved this page: call get_search_state again.")]
    public Task<CommitSearchPageResult> CommitPageAsync(
        [Description(SourceDescription)] string source,
        [Description(FiltersDescription)] JsonElement filters,
        [Description("Page number from get_search_state (nextPageNo).")] int pageNo,
        [Description("Cursor sent to the source for this page (the previous cursorOut), verbatim. Null for the first page.")] string? cursorIn,
        [Description("Cursor the source returned for the next page, verbatim. Null when the source has no more pages.")] string? cursorOut,
        [Description("True when a rejected cursor forced a restart from the source's first page.")] bool restarted,
        [Description("Job id these people are being found for, if any.")] int? targetJobId,
        [Description(
            "Every person on the page. Each needs profileUrl (a profile link, e.g. LinkedIn) or externalId " +
            "(the source's own id for the person); send both when the source gives both.")]
        IReadOnlyList<DiscoveredPerson> results,
        CancellationToken cancellationToken) =>
        ToolErrors.TranslateAsync(() => commitSearchPage.HandleAsync(
            new CommitSearchPageCommand(source, filters.GetRawText(), pageNo, cursorIn, cursorOut, restarted, targetJobId, results),
            cancellationToken));
}
