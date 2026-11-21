using Prospector.Domain.People;
using MudBlazor;

namespace Prospector.Web.Theme;

/// <summary>
/// How each outreach status looks everywhere it appears: the status chip, the filter chips and the "Update" menu.
/// </summary>
internal static class OutreachStatusStyle
{
    public static string GetLabel(OutreachStatus status) => status switch
    {
        OutreachStatus.NotContacted => "Not contacted",
        OutreachStatus.RequestSent => "Request sent",
        _ => status.ToString(),
    };

    public static Color GetColor(OutreachStatus status) => status switch
    {
        OutreachStatus.RequestSent => Color.Info,
        OutreachStatus.Connected => Color.Secondary,
        OutreachStatus.Messaged => Color.Primary,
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
