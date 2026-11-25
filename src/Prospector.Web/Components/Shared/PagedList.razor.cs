using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Prospector.Web.Services;

namespace Prospector.Web.Components.Shared;

/// <summary>
/// Shows one page of a list, with the pager under it: which items are shown, how many a page holds, and the pages.
/// The pager stays at the bottom of the window and the items scroll above it (layout: <c>wwwroot/app.css</c>).
/// </summary>
public sealed partial class PagedList<TItem>
{
    /// <summary>
    /// The whole list, after the page's own filters.
    /// </summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>
    /// The page to show, starting at 1. A page past the end shows the last one, and <see cref="PageChanged"/> reports it.
    /// </summary>
    [Parameter, EditorRequired]
    public int Page { get; set; } = 1;

    [Parameter]
    public EventCallback<int> PageChanged { get; set; }

    /// <summary>
    /// Renders the items of the current page.
    /// </summary>
    [Parameter, EditorRequired]
    public RenderFragment<IReadOnlyList<TItem>> ChildContent { get; set; } = null!;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    [Inject]
    private UserPreferences Preferences { get; set; } = null!;

    private int PageSize { get; set; }

    private int PageCount => Paging.CountPages(Items.Count, PageSize);

    private int CurrentPage => Math.Clamp(Page, 1, PageCount);

    private int FirstIndex => (CurrentPage - 1) * PageSize;

    private IReadOnlyList<TItem> PageItems => [.. Items.Skip(FirstIndex).Take(PageSize)];

    // A list that fits on one page has no range worth showing: "1–21 of 21" says the same number twice.
    private string Range => PageCount == 1
        ? $"{Items.Count} total"
        : $"{FirstIndex + 1}–{Math.Min(FirstIndex + PageSize, Items.Count)} of {Items.Count}";

    protected override void OnInitialized() => PageSize = Preferences.Get(Paging.PageSizePreference);

    // The list can shrink under the page I am on (a decision, a filter). Whoever bound Page then hears which page is
    // shown: otherwise a list that grows back later would jump to the page that had gone.
    protected override Task OnParametersSetAsync() =>
        Page == CurrentPage ? Task.CompletedTask : PageChanged.InvokeAsync(CurrentPage);

    // Stay on the item that was first on the page, whichever page it lands on.
    // Saving waits for the browser, so it comes last: the list is redrawn once, with the new size and page together.
    private async Task ChangePageSizeAsync(int pageSize)
    {
        var firstIndex = FirstIndex;
        PageSize = pageSize;
        await PageChanged.InvokeAsync(firstIndex / pageSize + 1);
        await Preferences.SetAsync(Paging.PageSizePreference, pageSize);
    }

    // On a window too short to pin the pager, the whole page scrolls and the pager sits under the list:
    // a new page then starts scrolled to its first item.
    private async Task OnPageSelectedAsync(int page)
    {
        await PageChanged.InvokeAsync(page);
        try
        {
            await Js.InvokeVoidAsync("scrollTo", 0, 0);
        }
        catch (JSDisconnectedException)
        {
            // The tab closed or lost its connection; there is nothing left to scroll.
        }
    }
}
