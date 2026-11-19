using System.Globalization;
using System.Text;

namespace Prospector.AgentSetup.Codex;

/// <summary>
/// Encodes the few TOML value shapes the Codex config needs (https://toml.io/en/v1.0.0#string).
/// Output is ASCII-only, so it survives any console code page on its way into the file.
/// </summary>
internal static class Toml
{
    /// <summary>A basic string: quotes, backslashes, control and non-ASCII characters escaped.</summary>
    public static string Quote(string value)
    {
        var quoted = new StringBuilder(value.Length + 2).Append('"');
        foreach (var rune in value.EnumerateRunes())
        {
            quoted.Append(rune.Value switch
            {
                '"' => "\\\"",
                '\\' => "\\\\",
                '\b' => "\\b",
                '\t' => "\\t",
                '\n' => "\\n",
                '\f' => "\\f",
                '\r' => "\\r",
                < 0x20 or 0x7F => Escape(rune),
                < 0x80 => rune.ToString(),
                _ => Escape(rune),
            });
        }

        return quoted.Append('"').ToString();
    }

    /// <summary>A key: bare when TOML allows it (<c>A-Za-z0-9_-</c>), quoted otherwise.</summary>
    public static string QuoteKey(string key) =>
        key.Length > 0 && key.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') ? key : Quote(key);

    /// <summary>An inline array of strings.</summary>
    public static string QuoteAll(IEnumerable<string> values) => $"[{string.Join(", ", values.Select(Quote))}]";

    // TOML escapes Unicode scalar values, not UTF-16 surrogates: \uXXXX up to U+FFFF, \UXXXXXXXX above.
    private static string Escape(Rune rune) => rune.Value <= 0xFFFF
        ? string.Create(CultureInfo.InvariantCulture, $"\\u{rune.Value:X4}")
        : string.Create(CultureInfo.InvariantCulture, $"\\U{rune.Value:X8}");
}
