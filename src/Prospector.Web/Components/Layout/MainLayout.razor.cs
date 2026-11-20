using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Prospector.Web.Components.Layout;

public sealed partial class MainLayout : IAsyncDisposable
{
    private const string ColorModeCookie = "prospector-color-mode";
    private const string DarkValue = "dark";
    private const string LightValue = "light";

    private MudThemeProvider _themeProvider = null!;
    private IJSObjectReference? _module;
    private bool _isDarkMode;
    private bool _drawerOpen = true;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    // Set only while the server prerenders; the interactive render has no HTTP request.
    [CascadingParameter]
    private HttpContext? HttpContext { get; set; }

    /// <summary>
    /// The remembered colour mode, or null on a first visit. Read from the cookie during prerendering and carried to
    /// the interactive render, so both paint the same mode and the page does not flash light before turning dark.
    /// </summary>
    [PersistentState]
    public bool? RememberedDarkMode { get; set; }

    protected override void OnInitialized()
    {
        RememberedDarkMode ??= ReadColorModeCookie();
        _isDarkMode = RememberedDarkMode ?? false;
    }

    // A first visit starts in the operating system's mode; later visits start in the remembered one.
    // A change of the system mode while the page is open still switches it.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            _module = await Js.InvokeAsync<IJSObjectReference>("import", "./Components/Layout/MainLayout.razor.js");
        }
        catch (JSDisconnectedException)
        {
            // The browser left before the page became interactive; there is nobody to set a mode for.
            return;
        }

        if (RememberedDarkMode is null)
        {
            await SetDarkModeAsync(await _themeProvider.GetSystemDarkModeAsync());
            StateHasChanged();
        }

        await _themeProvider.WatchSystemDarkModeAsync(OnSystemDarkModeChangedAsync);
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone, and the module with it.
        }
    }

    private async Task OnSystemDarkModeChangedAsync(bool isDarkMode)
    {
        await SetDarkModeAsync(isDarkMode);
        StateHasChanged();
    }

    private Task ToggleDarkModeAsync() => SetDarkModeAsync(!_isDarkMode);

    private async Task SetDarkModeAsync(bool isDarkMode)
    {
        _isDarkMode = isDarkMode;
        RememberedDarkMode = isDarkMode;

        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("saveColorMode", ColorModeCookie, isDarkMode ? DarkValue : LightValue);
        }
        catch (JSDisconnectedException)
        {
            // The browser is gone; the mode it last saved stands.
        }
    }

    private bool? ReadColorModeCookie() => HttpContext?.Request.Cookies[ColorModeCookie] switch
    {
        DarkValue => true,
        LightValue => false,
        _ => null,
    };

    private void ToggleDrawer() => _drawerOpen = !_drawerOpen;
}
