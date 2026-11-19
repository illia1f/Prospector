using System.Buffers;
using System.Text;
using System.Text.Json;
using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.Claude;

/// <summary>
/// Writes Claude Code's project MCP config, <c>.mcp.json</c>. Tool approvals go to <c>.claude/settings.json</c> (<see cref="ClaudeSettingsWriter"/>).
/// Setup also writes the same <c>mcpServers</c> shape to <c>.agents/mcp.json</c>.
/// </summary>
internal static class ClaudeConfigWriter
{
    /// <summary>The file content. The default JSON encoder escapes non-ASCII characters, so the output is ASCII-only.</summary>
    public static string Write(IReadOnlyList<McpServer> servers)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            json.WriteStartObject();
            json.WriteStartObject("mcpServers");
            foreach (var server in servers)
            {
                json.WriteStartObject(server.Name);
                WriteTransport(json, server);
                json.WriteEndObject();
            }

            json.WriteEndObject();
            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan) + "\n";
    }

    private static void WriteTransport(Utf8JsonWriter json, McpServer server)
    {
        switch (server)
        {
            case StdioServer stdio:
                json.WriteString("command", stdio.Command);
                json.WriteStartArray("args");
                foreach (var arg in stdio.Args)
                {
                    json.WriteStringValue(arg);
                }

                json.WriteEndArray();
                break;

            case HttpServer http:
                json.WriteString("type", "http");
                json.WriteString("url", http.Url.AbsoluteUri);
                break;

            default:
                throw new InvalidOperationException($"No .mcp.json shape for {server.GetType().Name}.");
        }
    }
}
