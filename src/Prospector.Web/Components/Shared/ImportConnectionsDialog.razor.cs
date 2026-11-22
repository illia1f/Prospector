using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using Prospector.Application.People;
using Prospector.Application.Platforms.LinkedIn;
using Prospector.Domain.People;
using Prospector.Web.Services;
using Prospector.Web.Theme;

namespace Prospector.Web.Components.Shared;

public sealed partial class ImportConnectionsDialog
{
    // LinkedIn caps a member at 30,000 connections and a row is well under 200 bytes, so the real file stays far below.
    private const int MaxFileMegabytes = 10;
    private const long MaxFileBytes = MaxFileMegabytes * 1024L * 1024L;

    private const string NotTheExportError = "That isn't LinkedIn's Connections.csv. Choose the file from the data export, unchanged.";
    private const string NoReadableRowsError =
        "No row in that file could be read. Choose the Connections.csv from the data export, unchanged: saving it from a spreadsheet changes its dates.";
    private const string RefusedError = "Nothing was saved: your network changed since the file was compared. Choose the file again.";
    private static readonly string TooLargeError = $"That file is over {MaxFileMegabytes} MB, far more than a Connections.csv holds.";

    // The status as it is named everywhere, and as it reads inside a sentence.
    private static readonly string Connected = OutreachStatusStyle.GetLabel(OutreachStatus.Connected);
    private static readonly string ConnectedInText = Connected.ToLowerInvariant();

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = null!;

    [Inject]
    private LinkedInConnectionsExport Export { get; set; } = null!;

    [Inject]
    private FindNewConnections FindNewConnections { get; set; } = null!;

    [Inject]
    private UiActions Actions { get; set; } = null!;

    // The preview shows this many rows at most: a member can have 30,000 connections, and nobody reads that many.
    private const int PreviewLimit = 200;

    // From this many rows on, the preview scrolls inside the dialog instead of stretching it.
    private const int ScrollFromRows = 8;

    private MudFileUpload<IBrowserFile> _upload = null!;
    private ConnectionsReport? _report;
    private NewConnections? _found;
    private IReadOnlyList<PreviewRow> _rows = [];
    private string? _error;
    private bool _busy;

    private string Summary
    {
        get
        {
            var parts = new List<string> { $"{FormatCount(_report!.Connections.Count, "connection")} in the file" };
            if (_report.UnreadableRows > 0)
            {
                parts.Add($"{FormatCount(_report.UnreadableRows, "row")} skipped: no profile link or date");
            }

            if (_found!.NamelessNewcomers > 0)
            {
                parts.Add($"{FormatCount(_found.NamelessNewcomers, "connection")} not added: no name");
            }

            if (_found.RequestsStillWaiting > 0)
            {
                parts.Add($"{FormatCount(_found.RequestsStillWaiting, "request")} still waiting");
            }

            return string.Join(" · ", parts);
        }
    }

    private string TableHeight => _rows.Count >= ScrollFromRows ? "340px" : string.Empty;

    private string ConfirmLabel => (_found!.Newcomers.Count, _found.People.Count) switch
    {
        (0, var marked) => $"Mark {marked} as {ConnectedInText}",
        (var added, 0) => $"Add {FormatPeople(added)}",
        var (added, marked) => $"Add {added} and mark {marked} as {ConnectedInText}",
    };

    private void Cancel() => Dialog.Cancel();

    // Reads the file and compares it with the network. Nothing changes until the comparison is confirmed.
    private async Task OnFileChosenAsync(IBrowserFile? file)
    {
        if (file is null)
        {
            return;
        }

        _busy = true;
        _error = null;
        var report = file.Size > MaxFileBytes ? null : Export.TryRead(await ReadTextAsync(file));
        if (report is { IsReadable: true })
        {
            _found = await FindNewConnections.HandleAsync(report.Connections, CancellationToken.None);
            _rows = BuildRows(_found);
            _report = report;
        }
        else
        {
            _error = GetRefusal(file, report);

            // Forgets the refused file, so choosing it again after fixing it is noticed.
            await _upload.ClearAsync();
        }

        _busy = false;
    }

    private static string GetRefusal(IBrowserFile file, ConnectionsReport? report) => report switch
    {
        not null => NoReadableRowsError,
        null when file.Size > MaxFileBytes => TooLargeError,
        null => NotTheExportError,
    };

    // Closes only after a successful save. A refused one means somebody changed since the comparison, so it starts
    // over and says so.
    private async Task ConfirmAsync()
    {
        var found = _found!;
        _busy = true;
        var confirmed = await Actions.RunAsync<ConfirmConnections>(
            (confirm, ct) => confirm.HandleAsync(found.People, found.Newcomers, ct), GetSuccessMessage(found));
        _busy = false;

        if (confirmed)
        {
            Dialog.Close(DialogResult.Ok(true));
        }
        else
        {
            _error = RefusedError;
            _found = null;
            _rows = [];
            _report = null;
        }
    }

    private static async Task<string> ReadTextAsync(IBrowserFile file)
    {
        await using var stream = file.OpenReadStream(MaxFileBytes);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    // People already in my network come first: they are the ones I was waiting to hear from.
    private static List<PreviewRow> BuildRows(NewConnections found) =>
    [
        .. found.People.Select(person => new PreviewRow(person.Name, person.Company, person.Outreach, person.ConnectedOn)),
        .. found.Newcomers.Select(newcomer => new PreviewRow(
            newcomer.Name ?? string.Empty, FormatJob(newcomer.Title, newcomer.Company), Outreach: null, newcomer.ConnectedOn)),
    ];

    private static string? FormatJob(string? title, string? company) => (title, company) switch
    {
        (null, _) => company,
        (_, null) => title,
        _ => $"{title} · {company}",
    };

    private static string GetSuccessMessage(NewConnections found)
    {
        var marked = found.People is [var only] ? only.Name : FormatPeople(found.People.Count);
        var added = found.Newcomers is [var newcomer] ? newcomer.Name : FormatPeople(found.Newcomers.Count);
        return (found.Newcomers.Count, found.People.Count) switch
        {
            (0, _) => $"{marked}: {Connected}.",
            (_, 0) => $"{added} added to your network.",
            _ => $"{added} added to your network. {marked}: {Connected}.",
        };
    }

    private static string FormatCount(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";

    private static string FormatPeople(int count) => count == 1 ? "1 person" : $"{count} people";

    // One line of the preview: someone in my network who becomes connected, or (without a status) a newcomer.
    private sealed record PreviewRow(string Name, string? Detail, OutreachStatus? Outreach, DateOnly ConnectedOn);
}
