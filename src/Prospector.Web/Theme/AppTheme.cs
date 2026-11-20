using MudBlazor;

namespace Prospector.Web.Theme;

/// <summary>
/// The viewer's single source of colour, type and shape (rules: docs/guide/ui.md).
/// Components take colours from it through <see cref="Color"/>; custom CSS reads the variables MudBlazor generates
/// from it (<c>var(--mud-palette-primary)</c>, <c>var(--mud-default-borderradius)</c>, ...), never colour literals.
/// </summary>
internal static class AppTheme
{
    // System UI fonts: native on every OS, no web-font download.
    private static readonly string[] FontFamily =
        ["Segoe UI Variable Text", "Segoe UI", "-apple-system", "BlinkMacSystemFont", "Inter", "Roboto", "Helvetica Neue", "Arial", "sans-serif"];

    public static MudTheme Value { get; } = new()
    {
        // Both palettes: one cool slate neutral ramp, an indigo accent that shares its blue undertone, and cool-leaning
        // semantics (emerald, rose) so no hue fights the accent. Text colours meet WCAG AA (4.5:1) on Surface and Background.
        PaletteLight = new PaletteLight
        {
            Primary = "#4F46E5",
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#0F766E",
            SecondaryContrastText = "#FFFFFF",
            Tertiary = "#7C3AED",
            Info = "#0369A1",
            Success = "#047857",
            Warning = "#B45309",
            Error = "#E11D48",
            Dark = "#334155",
            TextPrimary = "#0F172A",
            TextSecondary = "#64748B",
            TextDisabled = "#94A3B8",
            ActionDefault = "#64748B",
            ActionDisabled = "#CBD5E1",
            Background = "#F8FAFC",
            BackgroundGray = "#F1F5F9",
            Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#0F172A",
            DrawerBackground = "#FFFFFF",
            DrawerText = "#334155",
            DrawerIcon = "#64748B",
            LinesDefault = "#E2E8F0",
            LinesInputs = "#CBD5E1",
            TableLines = "#E2E8F0",
            TableHover = "#F8FAFC",
            Divider = "#E2E8F0",
            DividerLight = "#F1F5F9",
        },

        // Dark: every neutral from the same slate hue (no neutral-grey surfaces on a blue-black page), accents one step
        // softer than full saturation; filled buttons use the page colour as text on the light accents.
        PaletteDark = new PaletteDark
        {
            Primary = "#818CF8",
            PrimaryContrastText = "#0B1020",
            Secondary = "#2DD4BF",
            SecondaryContrastText = "#0B1020",
            Tertiary = "#A78BFA",
            Info = "#38BDF8",
            InfoContrastText = "#0B1020",
            Success = "#34D399",
            SuccessContrastText = "#0B1020",
            Warning = "#FBBF24",
            WarningContrastText = "#0B1020",
            Error = "#FB7185",
            ErrorContrastText = "#0B1020",
            Dark = "#CBD5E1",
            TextPrimary = "#E2E8F0",
            TextSecondary = "#94A3B8",
            TextDisabled = "#56637A",
            ActionDefault = "#94A3B8",
            ActionDisabled = "#3A475E",
            Background = "#0B1020",
            BackgroundGray = "#182135",
            Surface = "#131A2B",
            AppbarBackground = "#131A2B",
            AppbarText = "#E2E8F0",
            DrawerBackground = "#131A2B",
            DrawerText = "#CBD5E1",
            DrawerIcon = "#94A3B8",
            LinesDefault = "#222C42",
            LinesInputs = "#334059",
            TableLines = "#222C42",
            TableHover = "#182135",
            Divider = "#222C42",
            DividerLight = "#1A2236",
        },

        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = FontFamily, FontSize = ".875rem", LineHeight = "1.5", LetterSpacing = "normal" },
            H4 = new H4Typography { FontFamily = FontFamily, FontSize = "1.75rem", FontWeight = "700", LineHeight = "1.25", LetterSpacing = "-.02em" },
            H5 = new H5Typography { FontFamily = FontFamily, FontSize = "1.5rem", FontWeight = "700", LineHeight = "1.3", LetterSpacing = "-.015em" },
            H6 = new H6Typography { FontFamily = FontFamily, FontSize = "1.0625rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "-.01em" },
            Subtitle1 = new Subtitle1Typography { FontFamily = FontFamily, FontSize = ".9375rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "normal" },
            Subtitle2 = new Subtitle2Typography { FontFamily = FontFamily, FontSize = ".8125rem", FontWeight = "600", LineHeight = "1.4", LetterSpacing = "normal" },
            Body1 = new Body1Typography { FontFamily = FontFamily, FontSize = ".9375rem", FontWeight = "400", LineHeight = "1.55", LetterSpacing = "normal" },
            Body2 = new Body2Typography { FontFamily = FontFamily, FontSize = ".875rem", FontWeight = "400", LineHeight = "1.5", LetterSpacing = "normal" },
            Caption = new CaptionTypography { FontFamily = FontFamily, FontSize = ".75rem", FontWeight = "400", LineHeight = "1.45", LetterSpacing = "normal" },
            Overline = new OverlineTypography { FontFamily = FontFamily, FontSize = ".6875rem", FontWeight = "600", LineHeight = "1.5", LetterSpacing = ".08em" },
            Button = new ButtonTypography { FontFamily = FontFamily, FontSize = ".875rem", FontWeight = "600", LineHeight = "1.5", LetterSpacing = "normal", TextTransform = "none" },
        },

        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "10px",
            DrawerWidthLeft = "232px",
            AppbarHeight = "60px",
        },
    };
}
