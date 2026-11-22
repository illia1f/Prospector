using Prospector.Application.Common;
using Prospector.Domain;
using MudBlazor;

namespace Prospector.Web.Services;

/// <summary>
/// Runs a user action and reports the outcome as a snackbar. Expected failures (a broken rule, a conflict,
/// a missing record) show their message; anything else falls through to Blazor's error UI. A follow-up runs from
/// its snackbar, out of that UI's reach, so its unexpected failure is logged and shown as a snackbar too.
/// </summary>
/// <remarks>
/// Each action gets its use case from a new scope, so it starts with an empty database context. A page's own scope
/// lives as long as the browser tab: there, what a failed action left unsaved would be saved by the next one, and
/// rows loaded earlier would hide changes made in another tab or by the MCP server.
/// </remarks>
internal sealed class UiActions(IServiceScopeFactory scopes, ISnackbar snackbar, ILogger<UiActions> logger)
{
    // A snackbar with a follow-up stays longer than a plain one (Program.cs): there is a button to read and reach.
    private const int FollowUpVisibleMilliseconds = 5_000;

    /// <returns>
    /// True when the action succeeded.
    /// </returns>
    public Task<bool> RunAsync<TUseCase>(Func<TUseCase, CancellationToken, Task> action, string successMessage)
        where TUseCase : notnull =>
        TryAsync<TUseCase>(async useCase =>
        {
            await action(useCase, CancellationToken.None);
            snackbar.Add(successMessage, Severity.Success);
        });

    /// <summary>
    /// Runs an action whose result leads to a next step, and offers that step as a button on the success snackbar.
    /// <paramref name="offerFollowUp"/> builds the step from the action's result, e.g. from the id of what it created.
    /// </summary>
    /// <returns>
    /// True when the action succeeded; the follow-up has not run yet.
    /// </returns>
    public Task<bool> RunAsync<TUseCase, TResult>(
        Func<TUseCase, CancellationToken, Task<TResult>> action,
        string successMessage,
        Func<TResult, FollowUp> offerFollowUp)
        where TUseCase : notnull =>
        TryAsync<TUseCase>(async useCase =>
        {
            var followUp = offerFollowUp(await action(useCase, CancellationToken.None));
            snackbar.Add(successMessage, Severity.Success, options => Offer(options, followUp));
        });

    // MudBlazor keeps a snackbar with a button until it is clicked or closed. Here it hides by itself like any other:
    // accepting several prospects in a row would otherwise stack snackbars that never leave.
    private void Offer(SnackbarOptions options, FollowUp followUp)
    {
        options.Action = followUp.Label;
        options.ActionVariant = Variant.Outlined;
        options.RequireInteraction = false;
        options.VisibleStateDuration = FollowUpVisibleMilliseconds;
        options.OnClick = _ => RunFollowUpAsync(followUp);
    }

    // MudBlazor does not await a snackbar's click handler: an exception that left this method would reach nobody,
    // with no error UI and no log entry. A step that goes through RunAsync has already reported its expected
    // failures; anything else is reported here, the last place that can. The snackbar's text is fixed: what such an
    // exception says is for the log.
    private async Task RunFollowUpAsync(FollowUp followUp)
    {
        try
        {
            await followUp.RunAsync(this);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Follow-up {Label} failed", followUp.Label);
            snackbar.Add($"\"{followUp.Label}\" failed.", Severity.Error);
        }
    }

    private async Task<bool> TryAsync<TUseCase>(Func<TUseCase, Task> run)
        where TUseCase : notnull
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await run(scope.ServiceProvider.GetRequiredService<TUseCase>());
            return true;
        }
        catch (Exception e) when (e is DomainException or ConflictException or NotFoundException)
        {
            snackbar.Add(e.Message, Severity.Error);
            return false;
        }
    }
}
