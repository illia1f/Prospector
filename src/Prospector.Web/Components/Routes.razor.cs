using Microsoft.AspNetCore.Components;
using Prospector.Web.Services;

namespace Prospector.Web.Components;

public sealed partial class Routes
{
    [Inject]
    private UserPreferences Preferences { get; set; } = null!;

    // Set only while the server prerenders; the interactive render has no HTTP request.
    [CascadingParameter]
    private HttpContext? HttpContext { get; set; }

    /// <summary>
    /// The remembered choices (<see cref="UserPreferences"/>). Read from the cookies during prerendering and carried
    /// to the interactive render, so every page starts with them whichever page was opened first.
    /// </summary>
    [PersistentState]
    public Dictionary<string, string>? SavedPreferences { get; set; }

    protected override void OnInitialized()
    {
        SavedPreferences ??= HttpContext is null ? [] : UserPreferences.ReadCookies(HttpContext.Request.Cookies);
        Preferences.Load(SavedPreferences);
    }
}
