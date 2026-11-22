using System.Globalization;

namespace Prospector.Web.Formatting;

/// <summary>
/// Dates as lists show them: recent ones relative ("yesterday", "3 days ago"), older ones as a date.
/// </summary>
internal static class RelativeTime
{
    private const string DateFormat = "d MMM yyyy";

    public static string FormatSince(DateTimeOffset moment, DateTimeOffset now)
    {
        var days = (now.ToLocalTime().Date - moment.ToLocalTime().Date).Days;
        return days switch
        {
            <= 0 => "today",
            1 => "yesterday",
            < 7 => $"{days} days ago",
            < 14 => "1 week ago",
            < 31 => $"{days / 7} weeks ago",
            _ => FormatDate(moment),
        };
    }

    public static string FormatDate(DateTimeOffset moment) =>
        moment.ToLocalTime().ToString(DateFormat, CultureInfo.CurrentCulture);

    /// <summary>
    /// A day that has no time of day, written like every other date.
    /// </summary>
    public static string FormatDate(DateOnly day) => day.ToString(DateFormat, CultureInfo.CurrentCulture);
}
