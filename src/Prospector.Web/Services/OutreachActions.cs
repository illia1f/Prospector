using Prospector.Application.People;
using Prospector.Domain.People;
using Prospector.Web.Theme;

namespace Prospector.Web.Services;

/// <summary>
/// Changing a person's outreach status from the viewer, the same way wherever it is offered: the People table and the
/// snackbar shown after accepting a prospect.
/// </summary>
internal static class OutreachActions
{
    /// <returns>
    /// True when the status was changed.
    /// </returns>
    public static Task<bool> ChangeOutreachAsync(this UiActions actions, int personId, string personName, OutreachStatus status) =>
        actions.RunAsync<ChangeOutreachStatus>(
            (change, ct) => change.HandleAsync(personId, status, ct),
            $"{personName}: {OutreachStatusStyle.GetLabel(status)}.");
}
