using System.Globalization;

namespace ClipShelf.Core.Settings;

public static class AppLanguage
{
    public static IReadOnlyList<CultureInfo> Available { get; } = [CultureInfo.GetCultureInfo("en"), CultureInfo.GetCultureInfo("de")];

    public static string Current => Find(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)?.Name ?? Available[0].Name;

    public static void Use(string? language) => CultureInfo.DefaultThreadCurrentUICulture = Find(language);

    private static CultureInfo? Find(string? language) => Available.FirstOrDefault(l => l.Name == language);
}
