using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Prospector.Mcp.Clay;

internal static class ClayToolRelay
{
    public static async Task RunAsync(ClayUpstreamSession upstream, ITransport? transport)
    {
        var options = new McpServerOptions
        {
            ServerInfo = new Implementation { Name = ClayBridge.Name, Version = "1.0" },
            Handlers = new McpServerHandlers
            {
                // Each connection negotiates its own MCP version.
                ListToolsHandler = async (request, token) => await upstream.ListToolsAsync(
                    new ListToolsRequestParams { Cursor = request.Params?.Cursor }, token),
                CallToolHandler = async (request, token) => await upstream.CallToolAsync(
                    new CallToolRequestParams
                    {
                        Name = request.Params!.Name,
                        Arguments = request.Params.Arguments,
                    }, token),
            },
        };
        await using var server = McpServer.Create(transport ?? new StdioServerTransport(options), options);
        await server.RunAsync();
    }
}
