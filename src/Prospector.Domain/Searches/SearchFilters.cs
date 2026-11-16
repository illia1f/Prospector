using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Prospector.Domain.Searches;

/// <summary>
/// Normalised search filters and their hash: the identity of one search slice.
/// "Monzo EMs" and "engineering managers at monzo" map to the same filters, so to the same search and cursor.
/// Normalising: values trimmed and lowercased, arrays sorted, keys sorted, empty values dropped, compact JSON.
/// </summary>
public sealed record SearchFilters
{
    private const int HashLength = 16;

    private static readonly JsonSerializerOptions CompactJson = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = false,
    };

    private SearchFilters(string canonicalJson)
    {
        CanonicalJson = canonicalJson;
        Hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson)))[..HashLength];
    }

    public string CanonicalJson { get; }

    /// <summary>
    /// First 16 hex characters of the SHA-256 of <see cref="CanonicalJson"/>.
    /// </summary>
    public string Hash { get; }

    /// <summary>
    /// Accepts a JSON object whose values are strings or arrays of strings.
    /// </summary>
    public static SearchFilters FromJson(string json)
    {
        var canonical = new JsonObject();
        foreach (var (name, value) in ParseObject(json).OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            var normalized = Normalize(name, value);
            if (normalized is not null)
            {
                canonical[name] = normalized;
            }
        }

        if (canonical.Count == 0)
        {
            throw new DomainException("Search filters are empty.");
        }

        return new SearchFilters(canonical.ToJsonString(CompactJson));
    }

    private static JsonObject ParseObject(string json)
    {
        try
        {
            return JsonNode.Parse(json) as JsonObject ?? throw new DomainException("Search filters must be a JSON object.");
        }
        catch (JsonException e)
        {
            throw new DomainException($"Search filters are not valid JSON: {e.Message}");
        }
    }

    private static JsonNode? Normalize(string name, JsonNode? value) => value switch
    {
        null => null,
        JsonArray array => NormalizeArray(name, array),
        _ => NormalizeText(ReadString(name, value)) is { } text ? JsonValue.Create(text) : null,
    };

    private static JsonArray? NormalizeArray(string name, JsonArray array)
    {
        var items = array
            .Select(item => NormalizeText(ReadString(name, item)))
            .OfType<string>()
            .Order(StringComparer.Ordinal)
            .Select(text => (JsonNode?)JsonValue.Create(text))
            .ToArray();

        return items.Length == 0 ? null : new JsonArray(items);
    }

    private static string ReadString(string name, JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : throw new DomainException($"Filter '{name}' must be a string or an array of strings.");

    private static string? NormalizeText(string text)
    {
        var trimmed = text.Trim().ToLowerInvariant();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
