using System.ComponentModel;
using Prospector.Application.Common;
using Prospector.Application.People;
using ModelContextProtocol.Server;

namespace Prospector.Mcp.Tools;

internal sealed class PeopleTools(FindPeople findPeople)
{
    [McpServerTool(Name = "find_people", ReadOnly = true)]
    [Description("Find people already in my network by name and/or current company (case-insensitive, partial match). " +
                 "Use it before a new search: people I already know at a company are the warmest contacts.")]
    public Task<IReadOnlyList<PersonSummary>> FindAsync(
        [Description("Part of the person's name, or null.")] string? name,
        [Description("Part of the company name, or null.")] string? company,
        [Description("Maximum number of people to return (1-200).")] int limit = QueryLimits.Default,
        CancellationToken cancellationToken = default) =>
        ToolErrors.TranslateAsync(() => findPeople.HandleAsync(name, company, limit, cancellationToken));
}
