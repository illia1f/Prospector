namespace Prospector.Application.People;

/// <summary>
/// What could be read from a platform's list of my connections.
/// </summary>
/// <param name="Connections">
/// The entries that name a profile and a day.
/// </param>
/// <param name="UnreadableRows">
/// How many rows were left out because they lack a recognised profile link or a readable day.
/// </param>
public sealed record ConnectionsReport(IReadOnlyList<ReportedConnection> Connections, int UnreadableRows)
{
    /// <summary>
    /// Whether the list could be read at all. A list without rows could: it says I have no connections. One whose
    /// every row was left out could not, and comparing it with my network would wrongly find nothing to change.
    /// </summary>
    public bool IsReadable => Connections.Count > 0 || UnreadableRows == 0;
}
