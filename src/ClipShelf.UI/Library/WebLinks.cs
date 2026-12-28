using System.Globalization;

namespace ClipShelf.UI.Library;

internal static class WebLinks
{
    public static readonly Uri ObsGuide = new("https://github.com/srenner06/ClipShelf#recording-with-obs");

    public static Uri CreateQuestionsLink(string version) =>
        new($"https://srenner06.github.io/ClipShelf/{(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "de/" : "")}faq.html?version={Uri.EscapeDataString(version)}");
}
