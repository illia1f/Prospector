namespace Prospector.Web.Components.Shared;

/// <summary>
/// How many items a list page shows, so every paged list in the viewer pages alike.
/// </summary>
internal static class Paging
{
    public const int PageSize = 10;

    /// <summary>
    /// The sizes a table's pager offers.
    /// </summary>
    public static readonly int[] PageSizeOptions = [PageSize, 25, 50];

    /// <summary>
    /// Number of pages for <paramref name="itemCount"/> items; at least 1, so an empty list still has a page.
    /// </summary>
    public static int CountPages(int itemCount) => Math.Max(1, (itemCount + PageSize - 1) / PageSize);
}
