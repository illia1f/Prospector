namespace Prospector.AgentSetup.Servers;

/// <summary>The single list of MCP servers Prospector agents use, shaped for the run mode the user picked.</summary>
internal static class ServerCatalog
{
    private static readonly Uri ClayUrl = new("https://api.clay.com/v3/mcp");

    public static IReadOnlyList<McpServer> GetServers(RunMode mode, RepoRoot root) =>
    [
        CreateProspectorServer(mode, root),
        new HttpServer("clay", ClayUrl),
    ];

    // Must match the publish folder in scripts/setup/ and the service name in compose.yaml.
    private static StdioServer CreateProspectorServer(RunMode mode, RepoRoot root) => mode switch
    {
        RunMode.Local => new("prospector", "dotnet", [root.Combine("publish/mcp/Prospector.Mcp.dll")]),
        RunMode.Docker => new("prospector", "docker", ["compose", "-f", root.Combine("compose.yaml"), "run", "--rm", "-T", "mcp"]),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown run mode."),
    };
}
