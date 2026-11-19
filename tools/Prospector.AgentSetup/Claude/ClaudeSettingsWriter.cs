using System.Buffers;
using System.Text;
using System.Text.Json;
using Prospector.AgentSetup.Permissions;
using Prospector.AgentSetup.Servers;

namespace Prospector.AgentSetup.Claude;

/// <summary>
/// Writes Claude Code's project settings, <c>.claude/settings.json</c>: the shared permission rules, passed through
/// unchanged, the Claude-only guards every session in this repository runs under, and the approval of the
/// <c>.mcp.json</c> servers (<see cref="ClaudeConfigWriter"/>).
/// </summary>
internal static class ClaudeSettingsWriter
{
    /// <summary>The file content. The default JSON encoder escapes non-ASCII characters, so the output is ASCII-only.</summary>
    public static string Write(AgentPermissions permissions, IReadOnlyList<McpServer> servers)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions { Indented = true, NewLine = "\n" }))
        {
            json.WriteStartObject();

            json.WriteStartObject("permissions");
            // Reads outside the repository stay unblocked on purpose: blocking them makes Claude Code prompt for
            // every shell command it can't trace.
            json.WriteBoolean("blockWritesOutsideWorkingDirectories", true);
            WriteRules(json, "allow", permissions.Allow);
            WriteRules(json, "ask", permissions.Ask);
            WriteRules(json, "deny", permissions.Deny);
            json.WriteEndObject();

            json.WriteStartObject("sandbox");
            json.WriteBoolean("enabled", true);
            json.WriteEndObject();

            // Approves the servers setup wrote to .mcp.json, so Claude Code doesn't ask about them on its next start.
            json.WriteStartArray("enabledMcpjsonServers");
            foreach (var server in servers)
            {
                json.WriteStringValue(server.Name);
            }

            json.WriteEndArray();

            json.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.WrittenSpan) + "\n";
    }

    private static void WriteRules(Utf8JsonWriter json, string listName, IReadOnlyList<string> rules)
    {
        json.WriteStartArray(listName);
        foreach (var rule in rules)
        {
            json.WriteStringValue(rule);
        }

        json.WriteEndArray();
    }
}
