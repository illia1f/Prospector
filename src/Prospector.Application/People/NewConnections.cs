namespace Prospector.Application.People;

/// <summary>
/// How a connections list compares with my network.
/// </summary>
/// <param name="People">
/// Everyone the list shows I am connected to whose outreach status doesn't say so yet, by name.
/// </param>
/// <param name="Newcomers">
/// Everyone in the list who is neither in my network nor a prospect, by name. Confirming adds them as connected.
/// </param>
/// <param name="RequestsStillWaiting">
/// How many people I sent a request to are not in the list.
/// </param>
/// <param name="NamelessNewcomers">
/// How many more would be newcomers if the list gave their name.
/// </param>
public sealed record NewConnections(
    IReadOnlyList<NewConnection> People,
    IReadOnlyList<ReportedConnection> Newcomers,
    int RequestsStillWaiting,
    int NamelessNewcomers);
