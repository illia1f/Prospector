using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Prospector.Application.Common;
using Prospector.Application.Prospects;
using Prospector.Domain.Prospects;
using Prospector.Web.Components.Shared;
using Prospector.Web.Services;

namespace Prospector.Web.Components.Pages;

public sealed partial class Triage
{
    private const int SnoozeDays = 30;

    [Inject]
    private GetTriageQueue TriageQueue { get; set; } = null!;

    [Inject]
    private UiActions Actions { get; set; } = null!;

    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private IReadOnlyList<ProspectSummary>? _prospects;
    private DateTimeOffset _now;
    private int? _pendingId;
    private string? _filter;
    private int _page = 1;

    private string? Subtitle => _prospects switch
    {
        null or [] => null,
        [_] => "1 person waiting for your decision",
        _ => $"{_prospects.Count} people waiting for your decision, best matches first",
    };

    private List<ProspectSummary> Visible => string.IsNullOrWhiteSpace(_filter)
        ? [.. _prospects ?? []]
        : [.. (_prospects ?? []).Where(p => Matches(p, _filter.Trim()))];

    private int PageCount => Paging.CountPages(Visible.Count);

    private IEnumerable<ProspectSummary> CurrentPage => Visible.Skip((_page - 1) * Paging.PageSize).Take(Paging.PageSize);

    protected override Task OnInitializedAsync() => LoadAsync();

    // After a decision the queue shrinks; stay on the same page unless it no longer exists.
    private async Task LoadAsync()
    {
        _now = Clock.GetUtcNow();
        _prospects = await TriageQueue.HandleAsync(QueryLimits.Max, CancellationToken.None);
        _page = Math.Min(_page, PageCount);
    }

    private void OnFilterChanged(string? value)
    {
        _filter = value;
        _page = 1;
    }

    // The pager sits under the list, so a new page starts scrolled to its first card.
    private async Task OnPageChangedAsync(int page)
    {
        _page = page;
        try
        {
            await JS.InvokeVoidAsync("scrollTo", 0, 0);
        }
        catch (JSDisconnectedException)
        {
            // The tab closed or lost its connection; there is nothing left to scroll.
        }
    }

    private Task AcceptAsync(ProspectSummary prospect) =>
        DecideAsync<AcceptProspect>(prospect, (accept, ct) => accept.HandleAsync(prospect.Id, ct), $"{prospect.Name} added to your network.");

    private Task RejectAsync(ProspectSummary prospect) =>
        DecideAsync<RejectProspect>(prospect, (reject, ct) => reject.HandleAsync(prospect.Id, RejectScope.Person, note: null, ct),
            $"{prospect.Name} rejected.");

    private Task SnoozeAsync(ProspectSummary prospect) =>
        DecideAsync<SnoozeProspect>(prospect, (snooze, ct) => snooze.HandleAsync(prospect.Id, TimeSpan.FromDays(SnoozeDays), ct),
            $"{prospect.Name} snoozed for {SnoozeDays} days.");

    // One decision at a time: the reload uses the page's database context, which doesn't allow parallel operations.
    // The queue is reloaded after a failure too: a refused decision usually means the card on screen is out of date.
    private async Task DecideAsync<TUseCase>(ProspectSummary prospect, Func<TUseCase, CancellationToken, Task> action, string successMessage)
        where TUseCase : notnull
    {
        _pendingId = prospect.Id;
        await Actions.RunAsync(action, successMessage);
        await LoadAsync();
        _pendingId = null;
    }

    private static bool Matches(ProspectSummary prospect, string text) =>
        Contains(prospect.Name, text) || Contains(prospect.Title, text) || Contains(prospect.Company, text);

    private static bool Contains(string? value, string text) =>
        value?.Contains(text, StringComparison.CurrentCultureIgnoreCase) == true;
}
