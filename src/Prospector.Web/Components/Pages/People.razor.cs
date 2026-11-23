using Microsoft.AspNetCore.Components;
using MudBlazor;
using Prospector.Application.People;
using Prospector.Domain.People;
using Prospector.Web.Components.Shared;
using Prospector.Web.Formatting;
using Prospector.Web.Services;

namespace Prospector.Web.Components.Pages;

public sealed partial class People : IDisposable
{
    private readonly SemaphoreSlim _searchGate = new(1, 1);

    [Inject]
    private BrowsePeople BrowsePeople { get; set; } = null!;

    [Inject]
    private UiActions Actions { get; set; } = null!;

    [Inject]
    private IDialogService Dialogs { get; set; } = null!;

    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    private IReadOnlyList<PersonSummary>? _people;
    private DateTimeOffset _now;
    private string? _name;
    private string? _company;
    private OutreachStatus? _outreach;
    private int _page = 1;
    private bool _busy;

    private bool IsFiltered => !string.IsNullOrWhiteSpace(_name) || !string.IsNullOrWhiteSpace(_company);

    private IReadOnlyList<PersonSummary> Visible => [.. (_people ?? []).Where(p => _outreach is null || p.Outreach == _outreach)];

    private string? Subtitle => _people switch
    {
        null => null,
        _ when IsFiltered => $"{_people.Count} matching",
        [_] => $"1 person in your network{AddedTodayNote}",
        _ => $"{_people.Count} people in your network{AddedTodayNote}",
    };

    private string AddedTodayNote =>
        TodayCount.FormatNote((_people ?? []).Count(p => RelativeTime.IsToday(p.CreatedAt, _now)), "added");

    protected override Task OnInitializedAsync() => SearchAsync();

    private Task OnNameChangedAsync(string? value)
    {
        _name = value;
        _page = 1;
        return SearchAsync();
    }

    private Task OnCompanyChangedAsync(string? value)
    {
        _company = value;
        _page = 1;
        return SearchAsync();
    }

    private void OnOutreachChanged(OutreachStatus? status)
    {
        _outreach = status;
        _page = 1;
    }

    // Searches run one at a time: two fields can fire together, and the page's database context allows one operation.
    private async Task SearchAsync()
    {
        await _searchGate.WaitAsync();
        try
        {
            _now = Clock.GetUtcNow();
            _people = await BrowsePeople.HandleAsync(_name, _company, CancellationToken.None);
        }
        finally
        {
            _searchGate.Release();
        }
    }

    // One change at a time; the list is reloaded after a failure too, since a refused change usually means the row is stale.
    private async Task ChangeOutreachAsync(PersonSummary person, OutreachStatus status)
    {
        _busy = true;
        await Actions.ChangeOutreachAsync(person.Id, person.Name, status);
        await SearchAsync();
        _busy = false;
    }

    private async Task OpenImportDialogAsync()
    {
        var options = new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true, CloseButton = true };
        var dialog = await Dialogs.ShowAsync<ImportConnectionsDialog>(title: null, options);
        await dialog.Result;

        // Reloaded however the dialog closed: an import it refused means the list on screen is stale too.
        await SearchAsync();
    }

    private int CountIn(OutreachStatus status) => (_people ?? []).Count(p => p.Outreach == status);

    private static string GetInitials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => char.ToUpperInvariant(part[0])));

    public void Dispose() => _searchGate.Dispose();
}
