using MudBlazor;

namespace ClipShelf.UI.Appearance;

internal static class ClipShelfTheme
{
    public const string LightBackground = "#F4F5F7";
    public const string DarkBackground = "#15171B";

    private static readonly string[] Fonts = ["Segoe UI Variable Text", "Segoe UI", "system-ui", "sans-serif"];

    public static MudTheme Theme { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#9A5200",
            PrimaryContrastText = "#FFFFFF",
            Background = LightBackground,
            Surface = "#FFFFFF",
            DrawerBackground = "#EAECF0",
            DrawerText = "#474D59",
            DrawerIcon = "#474D59",
            TextPrimary = "#1C1F25",
            TextSecondary = "#565D6A",
            LinesDefault = "#D8DBE1",
            LinesInputs = "#878E9B",
            Divider = "#D8DBE1",
            Error = "#C22F2F",
            Success = "#1F7A4A",
            Warning = "#806000",
            WarningContrastText = "#FFFFFF",
            Info = "#1F65AD",
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#F2B45A",
            PrimaryContrastText = "#1B1712",
            Background = DarkBackground,
            Surface = "#1E2127",
            DrawerBackground = "#1A1C21",
            DrawerText = "#B4B9C3",
            DrawerIcon = "#B4B9C3",
            TextPrimary = "#ECEEF2",
            TextSecondary = "#A0A6B2",
            LinesDefault = "#2B2F37",
            Divider = "#2B2F37",
            Warning = "#F2D43C",
            WarningContrastText = "#1B1712",
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "8px",
            DrawerWidthLeft = "220px",
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = Fonts },
            H5 = new H5Typography { FontFamily = Fonts, FontWeight = "600" },
            Button = new ButtonTypography { FontFamily = Fonts, TextTransform = "none", FontWeight = "600" },
        },
    };
}
