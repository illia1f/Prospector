using Prospector.Web.Services;

namespace Prospector.Web.Components.Shared;

/// <summary>
/// How many items a list page shows, so every paged list in the viewer pages alike
/// (<see cref="PagedList{TItem}"/> does the paging).
/// </summary>
internal static class Paging
{
    /// <summary>
    /// Items per page until I pick another size.
    /// </summary>
    public const int PageSize = 10;

    /// <summary>
    /// The sizes the pager offers.
    /// </summary>
    public static readonly int[] PageSizeOptions = [PageSize, 25, 50];

    /// <summary>
    /// The size I picked last, remembered between visits. A saved size the pager no longer offers counts as none.
    /// </summary>
    public static readonly Preference<int> PageSizePreference = new("page-size", PageSize, size => PageSizeOptions.Contains(size));

    /// <summary>
    /// Number of pages for <paramref name="itemCount"/> items at <paramref name="pageSize"/> a page; at least 1, so an
    /// empty list still has a page.
    /// </summary>
    public static int CountPages(int itemCount, int pageSize) => Math.Max(1, (itemCount + pageSize - 1) / pageSize);
}
