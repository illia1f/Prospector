namespace Prospector.Web.Formatting;

/// <summary>
/// How many of the people a page lists arrived today, as the note its subtitle ends with.
/// </summary>
internal static class TodayCount
{
    public static string FormatNote(int count, string verb) => $" · {count} {verb} today";
}
