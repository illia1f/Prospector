using Microsoft.AspNetCore.Components;
using Prospector.Application.Common;
using Prospector.Application.People;
using Prospector.Domain.People;
using Prospector.Web.Services;
using Prospector.Web.Theme;

namespace Prospector.Web.Components.Pages;

public sealed partial class People : IDisposable
{
    private readonly SemaphoreSlim _searchGate = new(1, 1);

    [Inject]
    private FindPeople FindPeople { get; set; } = null!;

    [Inject]
    private UiActions Actions { get; set; } = null!;

    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    private IReadOnlyList<PersonSummary>? _people;
    private DateTimeOffset _now;
    private string? _name;
    private string? _company;
    private OutreachStatus? _outreach;
    private int _page;
    private bool _busy;

    private bool IsFiltered => !string.IsNullOrWhiteSpace(_name) || !string.IsNullOrWhiteSpace(_company);

    private IEnumerable<PersonSummary> Visible => (_people ?? []).Where(p => _outreach is null || p.Outreach == _outreach);

    private string? Subtitle => _people switch
    {
        null => null,
        _ when IsFiltered => $"{_people.Count} matching",
        [_] => "1 person in your network",
        _ => $"{_people.Count} people in your network",
    };

    protected override Task OnInitializedAsync() => SearchAsync();

    private Task OnNameChangedAsync(string? value)
    {
        _name = value;
        _page = 0;
        return SearchAsync();
    }

    private Task OnCompanyChangedAsync(string? value)
    {
        _company = value;
        _page = 0;
        return SearchAsync();
    }

    private void OnOutreachChanged(OutreachStatus? status)
    {
        _outreach = status;
        _page = 0;
    }

    // Searches run one at a time: two fields can fire together, and the page's database context allows one operation.
    private async Task SearchAsync()
    {
        await _searchGate.WaitAsync();
        try
        {
            _now = Clock.GetUtcNow();
            _people = await FindPeople.HandleAsync(_name, _company, QueryLimits.Max, CancellationToken.None);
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
        await Actions.RunAsync<ChangeOutreachStatus>(
            (change, ct) => change.HandleAsync(person.Id, status, ct),
            $"{person.Name}: {OutreachStatusStyle.GetLabel(status)}.");
        await SearchAsync();
        _busy = false;
    }

    private int CountIn(OutreachStatus status) => (_people ?? []).Count(p => p.Outreach == status);

    private static string GetInitials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => char.ToUpperInvariant(part[0])));

    public void Dispose() => _searchGate.Dispose();
}
