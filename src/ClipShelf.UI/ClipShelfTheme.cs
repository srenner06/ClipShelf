using MudBlazor;

namespace ClipShelf.UI;

internal static class ClipShelfTheme
{
    private static readonly string[] Fonts = ["Segoe UI Variable Text", "Segoe UI", "system-ui", "sans-serif"];

    public static MudTheme Theme { get; } = new()
    {
        PaletteDark = new PaletteDark
        {
            Primary = "#F2B45A",
            PrimaryContrastText = "#1B1712",
            Background = "#15171B",
            Surface = "#1E2127",
            DrawerBackground = "#1A1C21",
            DrawerText = "#B4B9C3",
            DrawerIcon = "#B4B9C3",
            TextPrimary = "#ECEEF2",
            TextSecondary = "#A0A6B2",
            LinesDefault = "#2B2F37",
            Divider = "#2B2F37",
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
