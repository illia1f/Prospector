using Prospector.AgentSetup.CommandLine;

namespace Prospector.AgentSetup.Servers;

/// <summary>The single list of MCP servers Prospector agents use, shaped for the run mode the user picked.</summary>
internal static class ServerCatalog
{
    private static readonly Uri ClayUrl = new("https://api.clay.com/v3/mcp");

    public static IReadOnlyList<McpServer> GetServers(
        RunMode mode, RepoRoot root, ConfigTarget target = ConfigTarget.Agents, bool useHostedClay = false,
        string? mcpDirectory = null)
    {
        var mcpAssembly = root.Combine($"{mcpDirectory ?? "publish/mcp"}/Prospector.Mcp.dll");
        return
        [
            CreateProspectorServer(mode, root, mcpAssembly),
            CreateClayServer(mcpAssembly, useBridge: target == ConfigTarget.Codex && !useHostedClay),
        ];
    }

    private static McpServer CreateClayServer(string mcpAssembly, bool useBridge) => useBridge
        ? new StdioServer("clay", "dotnet", [mcpAssembly, "--clay-bridge", ClayUrl.AbsoluteUri],
            StartupTimeoutSeconds: 150,
            InheritedEnvironmentVariables: ["DISPLAY", "WAYLAND_DISPLAY", "XAUTHORITY", "XDG_RUNTIME_DIR", "DBUS_SESSION_BUS_ADDRESS"])
        : new HttpServer("clay", ClayUrl);

    // Docker uses the MCP service name in compose.yaml.
    private static StdioServer CreateProspectorServer(RunMode mode, RepoRoot root, string mcpAssembly) => mode switch
    {
        RunMode.Local => new("prospector", "dotnet", [mcpAssembly]),
        RunMode.Docker => new("prospector", "docker", ["compose", "-f", root.Combine("compose.yaml"), "run", "--rm", "-T", "mcp"]),
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown run mode."),
    };
}
