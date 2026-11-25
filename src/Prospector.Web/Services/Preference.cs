namespace Prospector.Web.Services;

/// <summary>
/// A choice the viewer remembers between visits (<see cref="UserPreferences"/> keeps it), declared once, next to what
/// it configures. <paramref name="Key"/> names its cookie. <paramref name="IsValid"/> tells which saved values still
/// count: a browser can send anything back, and a value saved earlier may no longer be offered.
/// </summary>
internal sealed record Preference<T>(string Key, T Default, Func<T, bool> IsValid)
    where T : IParsable<T>;
