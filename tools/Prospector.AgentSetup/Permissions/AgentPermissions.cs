using System.Text.Json;

namespace Prospector.AgentSetup.Permissions;

/// <summary>
/// The permission rules in <c>.agents/permissions.json</c>, the single home of tool approvals for every agent.
/// The rules use Claude Code's syntax. The file holds one <c>permissions</c> object with the <c>allow</c>, <c>ask</c>
/// and <c>deny</c> lists and nothing else: any other key would not reach the agents, so it is refused.
/// </summary>
internal sealed record AgentPermissions(IReadOnlyList<string> Allow, IReadOnlyList<string> Ask, IReadOnlyList<string> Deny)
{
    public static AgentPermissions None { get; } = new([], [], []);

    private static readonly string[] ListNames = ["allow", "ask", "deny"];

    /// <summary>
    /// Reads the <c>permissions</c> lists; a list that is left out is empty.
    /// Anything else throws <see cref="JsonException"/>: malformed JSON, empty input, no <c>permissions</c> object,
    /// an unknown key in it, or a list that isn't an array of strings. Guessing could drop a deny rule.
    /// </summary>
    public static AgentPermissions Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new JsonException("The permissions file is empty.");
        }

        using var document = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            AllowTrailingCommas = true,
            CommentHandling = JsonCommentHandling.Skip,
        });

        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("The permissions file must hold a JSON object.");
        }

        if (!root.TryGetProperty("permissions", out var permissions) || permissions.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("""The permissions file must hold a "permissions" object.""");
        }

        // A mistyped list name ("denny") would otherwise lose its rules without a word.
        var unknown = permissions.EnumerateObject().Select(p => p.Name).FirstOrDefault(name => !ListNames.Contains(name, StringComparer.Ordinal));
        if (unknown is not null)
        {
            throw new JsonException($"""Unknown key "{unknown}" in "permissions". Expected: {string.Join(", ", ListNames)}.""");
        }

        return new(ReadRules(permissions, "allow"), ReadRules(permissions, "ask"), ReadRules(permissions, "deny"));
    }

    private static string[] ReadRules(JsonElement permissions, string listName)
    {
        if (!permissions.TryGetProperty(listName, out var list))
        {
            return [];
        }

        if (list.ValueKind != JsonValueKind.Array || list.EnumerateArray().Any(rule => rule.ValueKind != JsonValueKind.String))
        {
            throw new JsonException($"""The "{listName}" list must be an array of strings.""");
        }

        return [.. list.EnumerateArray().Select(rule => rule.GetString()!)];
    }
}
