# Viewer UI rules

The viewer (`src/Prospector.Web`) uses MudBlazor and one theme. Follow these rules so every page looks like it belongs.

## Where things live

| What | Where |
|---|---|
| Colours (light and dark), fonts, corner radius | `Theme/AppTheme.cs`: the only place colours are defined |
| Colour and icon of each application status | `Theme/ApplicationStatusStyle.cs` |
| Label, colour and icon of each outreach status | `Theme/OutreachStatusStyle.cs` |
| Page title, subtitle, main action and filters | `Components/Shared/PageHeader.razor` |
| Paging of every list: one page of items, and under it the pager with the page-size picker | `Components/Shared/PagedList.razor` (page sizes: `Paging.cs`) |
| A choice the viewer remembers between visits, such as the page size: one cookie each | `Services/UserPreferences.cs`. Declare the choice as a `Preference<T>` next to what it configures (`Paging.PageSizePreference`) |
| What scrolls: the page is as tall as the window and only the list scrolls | The page layout block in `wwwroot/app.css` |
| Running a user action and reporting it in a snackbar, with an optional next-step button | `Services/UiActions.cs` |
| "Nothing here yet" panels | `Components/Shared/EmptyState.razor` |
| Other building blocks (score badge, status chip, prospect card, dialogs) | `Components/Shared/` |
| One component's markup, C# and styles | `Name.razor`, `Name.razor.cs`, `Name.razor.css`, side by side in the same folder |
| The few global styles (navigation, table header, buttons) | `wwwroot/app.css` |

## Rules

1. **Colours come from the theme.** In markup use `Color.Primary`, `Color.Error`, and so on. In CSS use the variables
   MudBlazor generates from the theme, such as `var(--mud-palette-primary)`, `var(--mud-palette-text-secondary)` or
   `var(--mud-palette-lines-default)`. Never write a hex or `rgb()` value outside `AppTheme.cs`. The one exception is
   `wwwroot/favicon.svg`, because browsers can't read CSS variables there.
2. **Muted text** uses the `mud-text-secondary` class. `Color.Secondary` is the teal accent, not grey.
3. **Spacing** uses MudBlazor's utility classes (`pa-4`, `mb-2`, `mt-1`) or a component's own `.razor.css`.
4. **Surfaces are flat.** Use `Elevation="0"` with `Outlined="true"`, or a 1px `lines-default` border. Shadows are only
   for things that float: menus, dialogs, tooltips.
5. **Every page** starts with `<PageHeader>`, which renders the page's `h1`, and shows an `<EmptyState>` when it has
   nothing to list. Put the page's filters and view chips inside `<PageHeader>` so they stay in view while the list
   scrolls. Lists are paged, never endless: wrap the table or card list in `<PagedList>` and render the items it hands
   you.
6. **Styles for one component** go in its `.razor.css`. They reach only plain HTML elements written in that file; to style
   inside a MudBlazor component, wrap it in a plain element and use `::deep`.
7. **Check both modes.** A first visit starts in the operating system's light or dark mode; the button in the top bar
   switches it. The viewer remembers the last mode in a cookie, so a reload opens in it.
8. **C# for a component** with methods or injected services goes in its `.razor.cs` code-behind. The `.razor` file keeps
   markup and directives such as `@page`, `@using` and `@inherits`. Build analyzers skip `@code` blocks, so code there
   misses the naming and async checks. A component that only declares `[Parameter]` properties may keep a short
   `@code` block. Inject services with `[Inject]` properties: components are always public, so their constructor can't
   take the viewer's internal services.

## Changing the look

To change the brand colour, edit `Primary` in both palettes in `AppTheme.cs` (and the fill in `favicon.svg`). Keep text
colours at a contrast of at least 4.5:1 against `Surface` and `Background`.
