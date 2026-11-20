using Prospector.Application.Common;
using Prospector.Domain;
using MudBlazor;

namespace Prospector.Web.Services;

/// <summary>
/// Runs a user action and reports the outcome as a snackbar. Expected failures (a broken rule, a conflict,
/// a missing record) show their message; anything else falls through to Blazor's error UI.
/// </summary>
/// <remarks>
/// Each action gets its use case from a new scope, so it starts with an empty database context. A page's own scope
/// lives as long as the browser tab: there, what a failed action left unsaved would be saved by the next one, and
/// rows loaded earlier would hide changes made in another tab or by the MCP server.
/// </remarks>
internal sealed class UiActions(IServiceScopeFactory scopes, ISnackbar snackbar)
{
    /// <returns>
    /// True when the action succeeded.
    /// </returns>
    public async Task<bool> RunAsync<TUseCase>(Func<TUseCase, CancellationToken, Task> action, string successMessage)
        where TUseCase : notnull
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await action(scope.ServiceProvider.GetRequiredService<TUseCase>(), CancellationToken.None);
            snackbar.Add(successMessage, Severity.Success);
            return true;
        }
        catch (Exception e) when (e is DomainException or ConflictException or NotFoundException)
        {
            snackbar.Add(e.Message, Severity.Error);
            return false;
        }
    }
}
