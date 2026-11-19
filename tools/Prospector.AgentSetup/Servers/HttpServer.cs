namespace Prospector.AgentSetup.Servers;

/// <summary>A hosted server the agent reaches over streamable HTTP. The agent runs the OAuth login itself.</summary>
internal sealed record HttpServer(string Name, Uri Url) : McpServer(Name);
