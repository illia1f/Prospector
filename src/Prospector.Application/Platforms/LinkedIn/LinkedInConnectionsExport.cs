using System.Globalization;
using Prospector.Application.Common;
using Prospector.Application.People;

namespace Prospector.Application.Platforms.LinkedIn;

/// <summary>
/// Reads <c>Connections.csv</c> from LinkedIn's data export ("Get a copy of your data"): a few lines of notes, a header
/// row, then one row per connection with their name, job, profile URL and the day we connected.
/// </summary>
public sealed class LinkedInConnectionsExport(ProfileKeyResolver keys)
{
    private const string UrlColumn = "URL";
    private const string ConnectedOnColumn = "Connected On";
    private const string FirstNameColumn = "First Name";
    private const string LastNameColumn = "Last Name";
    private const string CompanyColumn = "Company";
    private const string PositionColumn = "Position";

    // The export writes days as "20 Nov 2026".
    private const string DayFormat = "d MMM yyyy";

    /// <returns>
    /// The connections in the file, or null when the text is not that file: it has no header row that names both
    /// the profile link column and the connection day column.
    /// </returns>
    public ConnectionsReport? TryRead(string content)
    {
        var rows = Csv.ReadRows(content).ToList();
        var headerAt = rows.FindIndex(row => FindColumn(row, UrlColumn) >= 0 && FindColumn(row, ConnectedOnColumn) >= 0);
        if (headerAt < 0)
        {
            return null;
        }

        var header = rows[headerAt];
        var connections = new List<ReportedConnection>();
        var unreadableRows = 0;
        foreach (var row in rows.Skip(headerAt + 1))
        {
            if (TryReadRow(row, header) is { } connection)
            {
                connections.Add(connection);
            }
            else
            {
                unreadableRows++;
            }
        }

        return new ConnectionsReport(connections, unreadableRows);
    }

    // A row counts when it names a profile and a day. Name, job and company are kept when the row has them.
    private ReportedConnection? TryReadRow(IReadOnlyList<string> row, IReadOnlyList<string> header)
    {
        var url = ReadCell(row, header, UrlColumn);
        var profile = url is null ? null : keys.TryIdentify(url);
        var hasDay = DateOnly.TryParseExact(
            ReadCell(row, header, ConnectedOnColumn), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var connectedOn);
        if (profile is null || !hasDay)
        {
            return null;
        }

        string?[] nameParts = [ReadCell(row, header, FirstNameColumn), ReadCell(row, header, LastNameColumn)];
        var name = string.Join(' ', nameParts.Where(part => part is not null));
        return new ReportedConnection(
            profile,
            connectedOn,
            name.Length > 0 ? name : null,
            ReadCell(row, header, PositionColumn),
            ReadCell(row, header, CompanyColumn),
            url);
    }

    // A cell by the name of its column, trimmed. Null when the file has no such column, the row ends before it, or
    // the cell is blank.
    private static string? ReadCell(IReadOnlyList<string> row, IReadOnlyList<string> header, string column)
    {
        var at = FindColumn(header, column);
        if (at < 0 || at >= row.Count)
        {
            return null;
        }

        var value = row[at].Trim();
        return value.Length > 0 ? value : null;
    }

    // Columns are found by name, so a column LinkedIn adds or moves doesn't break the reading.
    private static int FindColumn(IReadOnlyList<string> header, string column)
    {
        for (var at = 0; at < header.Count; at++)
        {
            if (header[at].Trim().Equals(column, StringComparison.OrdinalIgnoreCase))
            {
                return at;
            }
        }

        return -1;
    }
}
