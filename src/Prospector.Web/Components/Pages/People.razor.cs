using Microsoft.AspNetCore.Components;
using Prospector.Application.Common;
using Prospector.Application.People;

namespace Prospector.Web.Components.Pages;

public sealed partial class People : IDisposable
{
    private readonly SemaphoreSlim _searchGate = new(1, 1);

    [Inject]
    private FindPeople FindPeople { get; set; } = null!;

    private IReadOnlyList<PersonSummary>? _people;
    private string? _name;
    private string? _company;
    private int _page;

    private bool IsFiltered => !string.IsNullOrWhiteSpace(_name) || !string.IsNullOrWhiteSpace(_company);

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

    // Searches run one at a time: two fields can fire together, and the page's database context allows one operation.
    private async Task SearchAsync()
    {
        await _searchGate.WaitAsync();
        try
        {
            _people = await FindPeople.HandleAsync(_name, _company, QueryLimits.Max, CancellationToken.None);
        }
        finally
        {
            _searchGate.Release();
        }
    }

    private static string GetInitials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(part => char.ToUpperInvariant(part[0])));

    public void Dispose() => _searchGate.Dispose();
}
