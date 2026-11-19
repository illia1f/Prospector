namespace Prospector.AgentSetup.Permissions;

/// <summary>
/// One MCP server's tool approvals, derived from the shared permission rules so Codex asks for the same tools Claude asks for.
/// Claude's precedence holds: deny beats ask, ask beats allow. A tool on no list needs approval.
/// </summary>
internal sealed record ToolPolicy(
    bool ServerDenied,
    bool ServerAllowed,
    IReadOnlyList<string> AllowedTools,
    IReadOnlyList<string> AskTools,
    IReadOnlyList<string> DeniedTools)
{
    /// <summary>
    /// Reads the rules that name <paramref name="serverName"/>: <c>mcp__clay</c> or <c>mcp__clay__*</c> for the whole server,
    /// <c>mcp__clay__search-contacts</c> for one tool. Rules for other servers and other Claude tools are ignored.
    /// </summary>
    public static ToolPolicy Create(string serverName, AgentPermissions permissions)
    {
        var toolPrefix = $"mcp__{serverName}__";
        var serverRules = new[] { $"mcp__{serverName}", $"{toolPrefix}*" };

        bool IsServerRule(string rule) => serverRules.Contains(rule, StringComparer.Ordinal);

        IEnumerable<string> ExtractTools(IEnumerable<string> rules) => rules
            .Where(rule => rule.StartsWith(toolPrefix, StringComparison.Ordinal) && !IsServerRule(rule))
            .Select(rule => rule[toolPrefix.Length..])
            .Distinct(StringComparer.Ordinal);

        var serverAsked = permissions.Ask.Any(IsServerRule);
        string[] denied = [.. ExtractTools(permissions.Deny)];
        string[] ask = [.. ExtractTools(permissions.Ask).Except(denied, StringComparer.Ordinal)];

        // An ask rule for the whole server covers every tool, so it also beats an allow rule for one tool.
        string[] allowed = serverAsked
            ? []
            : [.. ExtractTools(permissions.Allow).Except(denied, StringComparer.Ordinal).Except(ask, StringComparer.Ordinal)];

        // Codex names tools exactly. A pattern would be written as a tool that doesn't exist, so a deny or ask would guard nothing.
        var pattern = denied.Concat(ask).Concat(allowed).FirstOrDefault(tool => tool.Contains('*', StringComparison.Ordinal));
        if (pattern is not null)
        {
            throw new NotSupportedException(
                $"Codex can't follow the wildcard rule '{toolPrefix}{pattern}'. List the tools one by one, or use '{serverRules[0]}' for the whole server.");
        }

        return new(
            ServerDenied: permissions.Deny.Any(IsServerRule),
            ServerAllowed: permissions.Allow.Any(IsServerRule) && !serverAsked,
            AllowedTools: allowed,
            AskTools: ask,
            DeniedTools: denied);
    }
}
