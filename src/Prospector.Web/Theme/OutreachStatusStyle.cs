using Prospector.Domain.People;
using MudBlazor;

namespace Prospector.Web.Theme;

/// <summary>
/// How each outreach status looks and is named everywhere it appears: the status chip, the filter chips, the "Update"
/// menu and the snackbar after a change.
/// </summary>
internal static class OutreachStatusStyle
{
    public static string GetLabel(OutreachStatus status) => status switch
    {
        OutreachStatus.NotContacted => "Not contacted",
        OutreachStatus.RequestSent => "Request sent",
        _ => status.ToString(),
    };

    // One hue per step, far apart, so a column of chips reads at a glance: grey = nothing done, amber = waiting on
    // them, sky = connected, purple = waiting on an answer, green = they answered.
    public static Color GetColor(OutreachStatus status) => status switch
    {
        OutreachStatus.RequestSent => Color.Warning,
        OutreachStatus.Connected => Color.Info,
        OutreachStatus.Messaged => Color.Tertiary,
        OutreachStatus.Replied => Color.Success,
        _ => Color.Default,
    };

    public static string GetIcon(OutreachStatus status) => status switch
    {
        OutreachStatus.NotContacted => Icons.Material.Rounded.PersonOutline,
        OutreachStatus.RequestSent => Icons.Material.Rounded.PersonAdd,
        OutreachStatus.Connected => Icons.Material.Rounded.Link,
        OutreachStatus.Messaged => Icons.Material.Rounded.ChatBubbleOutline,
        OutreachStatus.Replied => Icons.Material.Rounded.MarkChatRead,
        _ => Icons.Material.Rounded.HelpOutline,
    };
}
