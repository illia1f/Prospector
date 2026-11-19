namespace Prospector.AgentSetup.Servers;

/// <summary>An MCP server agents use. The subtypes are the MCP transports: stdio and streamable HTTP.</summary>
internal abstract record McpServer(string Name);
