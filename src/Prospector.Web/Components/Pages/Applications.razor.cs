using Microsoft.AspNetCore.Components;
using MudBlazor;
using Prospector.Application.JobApplications;
using Prospector.Domain.JobApplications;
using Prospector.Web.Components.Shared;
using Prospector.Web.Services;

namespace Prospector.Web.Components.Pages;

public sealed partial class Applications
{
    private const string AllView = "All";
    private const string ActiveView = "Active";
    private const string SavedView = "Saved";
    private const string ClosedView = "Closed";
    private static readonly string[] Views = [AllView, ActiveView, SavedView, ClosedView];

    [Inject]
    private ListJobApplications ListApplications { get; set; } = null!;

    [Inject]
    private UiActions Actions { get; set; } = null!;

    [Inject]
    private IDialogService Dialogs { get; set; } = null!;

    [Inject]
    private TimeProvider Clock { get; set; } = null!;

    private IReadOnlyList<JobApplicationSummary>? _applications;
    private DateTimeOffset _now;
    private bool _busy;
    private string _view = AllView;
    private int _page = 1;

    private IReadOnlyList<JobApplicationSummary> Visible => [.. (_applications ?? []).Where(a => IsIn(_view, a.Status))];

    private string? Subtitle
    {
        get
        {
            if (_applications is null or [])
            {
                return null;
            }

            var offers = _applications.Count(a => a.Status == JobApplicationStatus.Offer);
            var summary = $"{_applications.Count} tracked · {CountIn(ActiveView)} active";
            return offers > 0 ? $"{summary} · {offers} with an offer" : summary;
        }
    }

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        _now = Clock.GetUtcNow();
        _applications = await ListApplications.HandleAsync(CancellationToken.None);
    }

    private void OnViewChanged(string? view)
    {
        _view = view ?? AllView;
        _page = 1;
    }

    private async Task OpenTrackDialogAsync()
    {
        var options = new DialogOptions { MaxWidth = MaxWidth.Small, FullWidth = true, CloseButton = true };
        var dialog = await Dialogs.ShowAsync<TrackJobDialog>(title: null, options);
        var result = await dialog.Result;
        if (result is { Canceled: false })
        {
            await LoadAsync();
        }
    }

    // One action at a time: the reload uses the page's database context, which doesn't allow parallel operations.
    // The list is reloaded after a failure too: a refused move usually means the row on screen is out of date.
    private async Task ChangeStatusAsync(JobApplicationSummary application, JobApplicationStatus status)
    {
        _busy = true;
        await Actions.RunAsync<ChangeJobApplicationStatus>(
            (change, ct) => change.HandleAsync(application.Id, status, ct),
            $"{application.Title}: {status}.");
        await LoadAsync();
        _busy = false;
    }

    private int CountIn(string view) => (_applications ?? []).Count(a => IsIn(view, a.Status));

    // Views follow the pipeline rules: a status with no next step is closed.
    private static bool IsIn(string view, JobApplicationStatus status) => view switch
    {
        ActiveView => status != JobApplicationStatus.Saved && JobApplicationStatusTransitions.GetNextStatuses(status).Count > 0,
        SavedView => status == JobApplicationStatus.Saved,
        ClosedView => JobApplicationStatusTransitions.GetNextStatuses(status).Count == 0,
        _ => true,
    };
}
