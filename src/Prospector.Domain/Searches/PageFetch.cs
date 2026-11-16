namespace Prospector.Domain.Searches;

/// <summary>
/// Which page was fetched and the source's cursors around it. Cursors are stored verbatim, never built or edited.
/// <paramref name="CursorOut"/> is null when the source says there are no more pages.
/// </summary>
public sealed record PageFetch(int PageNo, string? CursorIn, string? CursorOut, bool Restarted);
