namespace Prospector.Web.Services;

/// <summary>
/// A next step offered as a button on the snackbar that reports a finished action. <paramref name="RunAsync"/> does
/// the step with the actions it is handed. The snackbar outlives the page that showed it, so it must not use that
/// page's state.
/// </summary>
internal sealed record FollowUp(string Label, Func<UiActions, Task> RunAsync);
