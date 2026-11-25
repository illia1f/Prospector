using System.Globalization;
using Microsoft.JSInterop;

namespace Prospector.Web.Services;

/// <summary>
/// The choices made in this browser that the viewer remembers between visits, such as the page size: one cookie each.
/// A cookie is the only store the server can read while it prerenders a page, so the page opens with the choice applied.
/// </summary>
/// <remarks>
/// Cookies come with an HTTP request, and an interactive page has none: <see cref="Components.Routes"/> reads them
/// while the server prerenders and hands them over with <see cref="Load"/>.
/// </remarks>
internal sealed class UserPreferences(IJSRuntime js)
{
    private const string CookiePrefix = "prospector-";
    private const int CookieMaxAgeSeconds = 365 * 24 * 60 * 60;

    private Dictionary<string, string> _saved = [];

    /// <summary>
    /// The saved values among <paramref name="cookies"/>, by preference key.
    /// </summary>
    public static Dictionary<string, string> ReadCookies(IRequestCookieCollection cookies) => cookies
        .Where(cookie => cookie.Key.StartsWith(CookiePrefix, StringComparison.Ordinal))
        .ToDictionary(cookie => cookie.Key[CookiePrefix.Length..], cookie => cookie.Value);

    /// <summary>
    /// Starts from <paramref name="saved"/> and keeps writing to it: whoever handed it over persists later choices
    /// too, so a session resumed after a long break opens with them.
    /// </summary>
    public void Load(Dictionary<string, string> saved) => _saved = saved;

    /// <summary>
    /// The saved value, or the default when nothing valid is saved.
    /// </summary>
    public T Get<T>(Preference<T> preference)
        where T : IParsable<T> =>
        _saved.TryGetValue(preference.Key, out var text)
        && T.TryParse(text, CultureInfo.InvariantCulture, out var value)
        && preference.IsValid(value)
            ? value
            : preference.Default;

    /// <summary>
    /// Remembers <paramref name="value"/>: at once for this page, and in the cookie for later visits.
    /// </summary>
    public async Task SetAsync<T>(Preference<T> preference, T value)
        where T : IParsable<T>
    {
        var text = string.Create(CultureInfo.InvariantCulture, $"{value}");
        _saved[preference.Key] = text;

        var cookie = $"{CookiePrefix}{preference.Key}={Uri.EscapeDataString(text)}; path=/; max-age={CookieMaxAgeSeconds}; samesite=lax";
        try
        {
            await js.SetValueAsync("document.cookie", cookie);
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone; the cookie it last saved stands.
        }
    }
}
