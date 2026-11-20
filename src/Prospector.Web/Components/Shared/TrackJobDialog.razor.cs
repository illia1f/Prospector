using Microsoft.AspNetCore.Components;
using MudBlazor;
using Prospector.Application.JobApplications;
using Prospector.Web.Services;

namespace Prospector.Web.Components.Shared;

public sealed partial class TrackJobDialog
{
    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = null!;

    [Inject]
    private UiActions Actions { get; set; } = null!;

    private MudForm _form = null!;
    private bool _busy;
    private string? _company;
    private string? _title;
    private string? _url;
    private string? _location;

    private void Cancel() => Dialog.Cancel();

    // Closes only after a successful save, so a rejected entry keeps what was typed.
    private async Task SaveAsync()
    {
        await _form.ValidateAsync();
        if (!_form.IsValid)
        {
            return;
        }

        _busy = true;
        var command = new TrackJobCommand(_company!, _title!, NullIfBlank(_url), NullIfBlank(_location));
        var saved = await Actions.RunAsync<TrackJob>((track, ct) => track.HandleAsync(command, ct), $"Tracking {_title} at {_company}.");
        _busy = false;

        if (saved)
        {
            Dialog.Close(DialogResult.Ok(true));
        }
    }

    private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
