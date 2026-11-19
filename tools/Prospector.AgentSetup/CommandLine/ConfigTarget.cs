namespace Prospector.AgentSetup.CommandLine;

/// <summary>The config file to print.</summary>
internal enum ConfigTarget
{
    /// <summary>
    /// Any tool that reads the unofficial <c>.agents/</c> location: <c>.agents/mcp.json</c>, in the same
    /// <c>mcpServers</c> shape as <see cref="Claude"/>. Written on every setup run, whichever agents are installed.
    /// </summary>
    Agents,

    /// <summary>Claude Code: <c>.mcp.json</c>.</summary>
    Claude,

    /// <summary>Claude Code: <c>.claude/settings.json</c>, the tool approvals, guards and MCP server approvals.</summary>
    ClaudeSettings,

    /// <summary>Codex: <c>.codex/config.toml</c>.</summary>
    Codex,
}
