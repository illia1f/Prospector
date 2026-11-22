using System.Text;

namespace Prospector.Application.Common;

/// <summary>
/// Splits comma-separated text into rows of fields, the way RFC 4180 writes them: a field in double quotes may hold
/// commas, line breaks and doubled quotes.
/// </summary>
internal static class Csv
{
    private const char Quote = '"';
    private const char Comma = ',';
    private const char LineFeed = '\n';
    private const char CarriageReturn = '\r';

    /// <summary>
    /// The rows of <paramref name="text"/> in order. Blank lines are not rows.
    /// </summary>
    public static IEnumerable<IReadOnlyList<string>> ReadRows(string text)
    {
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var at = 0; at < text.Length; at++)
        {
            var current = text[at];
            if (inQuotes)
            {
                if (current != Quote)
                {
                    field.Append(current);
                }
                else if (at + 1 < text.Length && text[at + 1] == Quote)
                {
                    // A doubled quote inside quotes is one literal quote.
                    field.Append(Quote);
                    at++;
                }
                else
                {
                    inQuotes = false;
                }
            }
            else if (current == Quote)
            {
                inQuotes = true;
            }
            else if (current == Comma)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (current == LineFeed)
            {
                if (TryEndRow(row, field) is { } ended)
                {
                    yield return ended;
                    row = [];
                }
            }
            else if (current != CarriageReturn)
            {
                field.Append(current);
            }
        }

        if (TryEndRow(row, field) is { } last)
        {
            yield return last;
        }
    }

    // Closes the row at a line's end; null when the line held nothing.
    private static List<string>? TryEndRow(List<string> row, StringBuilder field)
    {
        if (row.Count == 0 && field.Length == 0)
        {
            return null;
        }

        row.Add(field.ToString());
        field.Clear();
        return row;
    }
}
