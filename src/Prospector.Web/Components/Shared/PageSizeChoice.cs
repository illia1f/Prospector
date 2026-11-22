namespace Prospector.Web.Components.Shared;

/// <summary>
/// The page size picked last, kept until the browser tab is reloaded or closed: every <see cref="PagedList{TItem}"/>
/// uses it, and a list that left the screen (another page, a search with no matches) comes back with it.
/// </summary>
internal sealed class PageSizeChoice
{
    public int Value { get; set; } = Paging.PageSize;
}
