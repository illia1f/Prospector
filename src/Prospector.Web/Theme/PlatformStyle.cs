using MudBlazor;

namespace Prospector.Web.Theme;

/// <summary>
/// How a platform's profile link looks. Platforms without an entry still work: they get a plain link icon.
/// Add an entry when a platform deserves its own name and brand icon.
/// </summary>
internal static class PlatformStyle
{
    private static readonly Dictionary<string, (string Name, string Icon)> Known = new()
    {
        ["linkedin"] = ("LinkedIn", Icons.Custom.Brands.LinkedIn),
    };

    /// <summary>
    /// The platform's display name, or null when it has no entry.
    /// </summary>
    public static string? FindName(string platform) => Known.TryGetValue(platform, out var style) ? style.Name : null;

    public static string GetIcon(string platform) =>
        Known.TryGetValue(platform, out var style) ? style.Icon : Icons.Material.Rounded.Link;
}
