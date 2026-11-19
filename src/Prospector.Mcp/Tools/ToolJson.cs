using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol;

namespace Prospector.Mcp.Tools;

/// <summary>
/// JSON settings for tool inputs and results: the SDK defaults, with enums as names ("Exhausted", not 1).
/// </summary>
internal static class ToolJson
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions);
        options.Converters.Add(new JsonStringEnumConverter());
        options.MakeReadOnly();
        return options;
    }
}
