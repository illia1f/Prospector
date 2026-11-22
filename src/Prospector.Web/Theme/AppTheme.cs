using MudBlazor;

namespace Prospector.Web.Theme;

/// <summary>
/// The viewer's single source of colour, type and shape (rules: docs/guide/developing/viewer-ui-rules.md).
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
        // Both palettes: a near-neutral grey ramp with only a hint of blue, so the page itself has no colour. Indigo is
        // the main accent: what I can act on or have selected. The semantic colours are spread around the colour wheel
        // (sky, teal, purple, green, amber, red) so statuses are easy to tell apart; teal and green sit closest.
        // TextPrimary and TextSecondary meet WCAG AA (4.5:1) on Surface and Background. TextDisabled does not.
        PaletteLight = new PaletteLight
        {
            Primary = "#4F46E5",
            PrimaryContrastText = "#FFFFFF",
            Secondary = "#0F766E",
            SecondaryContrastText = "#FFFFFF",
            Tertiary = "#9333EA",
            Info = "#0369A1",
            Success = "#047857",
            Warning = "#B45309",
            Error = "#DC2626",
            Dark = "#374151",
            TextPrimary = "#111827",
            TextSecondary = "#667085",
            TextDisabled = "#9CA3AF",
            ActionDefault = "#667085",
            ActionDisabled = "#D0D5DD",
            Background = "#F7F8FA",
            BackgroundGray = "#F0F2F5",
            Surface = "#FFFFFF",
            AppbarBackground = "#FFFFFF",
            AppbarText = "#111827",
            DrawerBackground = "#FFFFFF",
            DrawerText = "#374151",
            DrawerIcon = "#667085",
            LinesDefault = "#E4E7EC",
            LinesInputs = "#D0D5DD",
            TableLines = "#EAECF0",
            TableHover = "#F7F8FA",
            Divider = "#E4E7EC",
            DividerLight = "#F0F2F5",
        },

        // Dark: graphite, three steps apart (page, surface, raised) so a card reads as a card without a shadow. Accents
        // one step softer than full saturation; filled buttons use the page colour as text on the light accents.
        PaletteDark = new PaletteDark
        {
            Primary = "#818CF8",
            PrimaryContrastText = "#0F1115",
            Secondary = "#2DD4BF",
            SecondaryContrastText = "#0F1115",
            Tertiary = "#C084FC",
            TertiaryContrastText = "#0F1115",
            Info = "#38BDF8",
            InfoContrastText = "#0F1115",
            Success = "#34D399",
            SuccessContrastText = "#0F1115",
            Warning = "#FBBF24",
            WarningContrastText = "#0F1115",
            Error = "#F87171",
            ErrorContrastText = "#0F1115",
            Dark = "#C9CDD6",
            DarkContrastText = "#0F1115",
            TextPrimary = "#E6E8EC",
            TextSecondary = "#9AA1AE",
            TextDisabled = "#5F6673",
            ActionDefault = "#9AA1AE",
            ActionDisabled = "#474D59",
            Background = "#0F1115",
            BackgroundGray = "#1D2027",
            Surface = "#16181D",
            AppbarBackground = "#16181D",
            AppbarText = "#E6E8EC",
            DrawerBackground = "#16181D",
            DrawerText = "#C9CDD6",
            DrawerIcon = "#9AA1AE",
            LinesDefault = "#272B33",
            LinesInputs = "#3B404B",
            TableLines = "#23262D",
            TableHover = "#1B1E24",
            Divider = "#272B33",
            DividerLight = "#1E2128",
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
