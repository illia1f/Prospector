using Prospector.Domain.JobApplications;
using MudBlazor;

namespace Prospector.Web.Theme;

/// <summary>
/// How each application status looks everywhere it appears: the status chip and the "Move to" menu.
/// </summary>
internal static class ApplicationStatusStyle
{
    public static Color GetColor(JobApplicationStatus status) => status switch
    {
        JobApplicationStatus.Applied => Color.Info,
        JobApplicationStatus.Screening => Color.Secondary,
        JobApplicationStatus.Interviewing => Color.Primary,
        JobApplicationStatus.Offer => Color.Warning,
        JobApplicationStatus.Accepted => Color.Success,
        JobApplicationStatus.Rejected => Color.Error,
        JobApplicationStatus.Ghosted => Color.Dark,
        _ => Color.Default,
    };

    public static string GetIcon(JobApplicationStatus status) => status switch
    {
        JobApplicationStatus.Saved => Icons.Material.Rounded.BookmarkBorder,
        JobApplicationStatus.Applied => Icons.Material.Rounded.Send,
        JobApplicationStatus.Screening => Icons.Material.Rounded.Call,
        JobApplicationStatus.Interviewing => Icons.Material.Rounded.Forum,
        JobApplicationStatus.Offer => Icons.Material.Rounded.EmojiEvents,
        JobApplicationStatus.Accepted => Icons.Material.Rounded.CheckCircle,
        JobApplicationStatus.Rejected => Icons.Material.Rounded.Cancel,
        JobApplicationStatus.Ghosted => Icons.Material.Rounded.SpeakerNotesOff,
        JobApplicationStatus.Withdrawn => Icons.Material.Rounded.Undo,
        _ => Icons.Material.Rounded.HelpOutline,
    };
}
