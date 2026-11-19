using System.ComponentModel;
using Prospector.Application.Common;
using Prospector.Application.Prospects;
using Prospector.Domain.Prospects;
using ModelContextProtocol.Server;

namespace Prospector.Mcp.Tools;

internal sealed class ProspectTools(ListProspects listProspects, EvaluateProspect evaluateProspect)
{
    [McpServerTool(Name = "list_prospects", ReadOnly = true)]
    [Description("List prospects by status, best score first. With no statuses, returns the New ones waiting to be scored.")]
    public Task<IReadOnlyList<ProspectSummary>> ListAsync(
        [Description("Any of: New, Evaluated, Accepted, Rejected, Snoozed. Empty means New.")] ProspectStatus[]? statuses,
        [Description("Maximum number of prospects to return (1-200).")] int limit = QueryLimits.Default,
        CancellationToken cancellationToken = default) =>
        ToolErrors.TranslateAsync(() => listProspects.HandleAsync(statuses ?? [], limit, cancellationToken));

    [McpServerTool(Name = "evaluate_prospect", Idempotent = true)]
    [Description("Store the rubric score and reasons for one New or Evaluated prospect. Accepting or rejecting is the user's decision, not a tool.")]
    public Task<string> EvaluateAsync(
        [Description("Prospect id from commit_search_page or list_prospects.")] int prospectId,
        [Description("Score from 0 to 10, from the rubric.")] int score,
        [Description("Why, in at most 20 words.")] string reasons,
        CancellationToken cancellationToken) =>
        ToolErrors.TranslateAsync(async () =>
        {
            await evaluateProspect.HandleAsync(prospectId, score, reasons, cancellationToken);
            return $"Prospect {prospectId} scored {score}.";
        });
}
