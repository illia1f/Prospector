namespace Prospector.AgentSetup.Servers;

/// <summary>A server the agent starts as a child process and talks to over stdin and stdout.</summary>
internal sealed record StdioServer(
    string Name, string Command, IReadOnlyList<string> Args, int? StartupTimeoutSeconds = null,
    IReadOnlyList<string>? InheritedEnvironmentVariables = null) : McpServer(Name);
