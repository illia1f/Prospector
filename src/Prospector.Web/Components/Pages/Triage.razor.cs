using Microsoft.AspNetCore.Components;
using Prospector.Application.Common;
using Prospector.Application.Prospects;
using Prospector.Domain.People;
using Prospector.Domain.Prospects;
using Prospector.Web.Formatting;
using Prospector.Web.Services;
using Prospector.Web.Theme;

namespace Prospector.Web.Components.Pages;

public sealed partial class Triage
{
    private const int SnoozeDays = 30;

    // The step that usually follows accepting someone: I send them a connection request.
    private const OutreachStatus StatusAfterAccept = OutreachStatus.RequestSent;

    [Inject]
    private GetTriageQueue TriageQueue { get; set; } = null!;

    [Inject]
    private UiActions Actions { get; set; } = null!;

    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    private IReadOnlyList<ProspectSummary>? _prospects;
    private DateTimeOffset _now;
    private int? _pendingId;
    private string? _filter;
    private int _page = 1;

    private string? Subtitle => _prospects switch
    {
        null or [] => null,
        [_] => $"1 person waiting for your decision{NewTodayNote}",
        _ => $"{_prospects.Count} people waiting for your decision, best matches first{NewTodayNote}",
    };

    private string NewTodayNote =>
        TodayCount.FormatNote((_prospects ?? []).Count(p => RelativeTime.IsToday(p.DiscoveredAt, _now)), "new");

    private IReadOnlyList<ProspectSummary> Visible => string.IsNullOrWhiteSpace(_filter)
        ? _prospects ?? []
        : [.. (_prospects ?? []).Where(p => Matches(p, _filter.Trim()))];

    protected override Task OnInitializedAsync() => LoadAsync();

    // Runs when the page opens, after every decision, and from Refresh: prospects an agent saved since then show up.
    private async Task LoadAsync()
    {
        _now = Clock.GetUtcNow();
        _prospects = await TriageQueue.HandleAsync(QueryLimits.Max, CancellationToken.None);
    }

    private void OnFilterChanged(string? value)
    {
        _filter = value;
        _page = 1;
    }

    // The snackbar offers the next step, so marking the request as sent needs no trip to the People page.
    private Task AcceptAsync(ProspectSummary prospect) =>
        DecideAsync(prospect, () => Actions.RunAsync<AcceptProspect, int>(
            (accept, ct) => accept.HandleAsync(prospect.Id, ct),
            $"{prospect.Name} added to your network.",
            personId => new FollowUp(
                $"Mark as {OutreachStatusStyle.GetLabel(StatusAfterAccept).ToLowerInvariant()}",
                actions => actions.ChangeOutreachAsync(personId, prospect.Name, StatusAfterAccept))));

    private Task RejectAsync(ProspectSummary prospect) =>
        DecideAsync(prospect, () => Actions.RunAsync<RejectProspect>(
            (reject, ct) => reject.HandleAsync(prospect.Id, RejectScope.Person, note: null, ct),
            $"{prospect.Name} rejected."));

    private Task SnoozeAsync(ProspectSummary prospect) =>
        DecideAsync(prospect, () => Actions.RunAsync<SnoozeProspect>(
            (snooze, ct) => snooze.HandleAsync(prospect.Id, TimeSpan.FromDays(SnoozeDays), ct),
            $"{prospect.Name} snoozed for {SnoozeDays} days."));

    // One decision at a time: the reload uses the page's database context, which doesn't allow parallel operations.
    // The queue is reloaded after a failure too: a refused decision usually means the card on screen is out of date.
    private async Task DecideAsync(ProspectSummary prospect, Func<Task> decide)
    {
        _pendingId = prospect.Id;
        await decide();
        await LoadAsync();
        _pendingId = null;
    }

    private static bool Matches(ProspectSummary prospect, string text) =>
        Contains(prospect.Name, text) || Contains(prospect.Title, text) || Contains(prospect.Company, text);

    private static bool Contains(string? value, string text) =>
        value?.Contains(text, StringComparison.CurrentCultureIgnoreCase) == true;
}
