using System.Text.RegularExpressions;
using System.Xml.Linq;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Tests;

[CollectionDefinition(nameof(LanguageCollection), DisableParallelization = true)]
public sealed class LanguageCollection;

[Collection(nameof(LanguageCollection))]
public sealed partial class TextsTests
{
    public static TheoryData<string, string> Translations
    {
        get
        {
            var translations = new TheoryData<string, string>();
            foreach (var project in Directory.GetDirectories(Path.Combine(AppContext.BaseDirectory, "Texts")))
            {
                foreach (var language in AppLanguage.Available.Select(l => l.Name).Where(n => n != "en"))
                    translations.Add(Path.GetFileName(project), language);
            }

            return translations;
        }
    }

    [Theory]
    [MemberData(nameof(Translations))]
    public void Every_text_is_translated_with_the_same_placeholders(string project, string language)
    {
        var english = Load(project, "Texts.resx");
        var translated = Load(project, $"Texts.{language}.resx");

        Assert.NotEmpty(english);
        Assert.Equal(english.Keys.Order(), translated.Keys.Order());
        Assert.All(translated, text =>
        {
            Assert.False(string.IsNullOrWhiteSpace(text.Value));
            Assert.Equal(GetPlaceholders(english[text.Key]), GetPlaceholders(text.Value));
        });
    }

    [Fact]
    public async Task Messages_use_the_chosen_language()
    {
        try
        {
            AppLanguage.Use("de");
            Assert.Equal("Gib einen Namen ein.", await Task.Run(() => ItemName.GetError("")));
            Assert.Equal("de", AppLanguage.Current);
        }
        finally
        {
            AppLanguage.Use("en");
        }

        Assert.Equal("Enter a name.", ItemName.GetError(""));
    }

    private static Dictionary<string, string> Load(string project, string fileName) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Texts", project, fileName))
            .Root!
            .Elements("data")
            .ToDictionary(e => e.Attribute("name")!.Value, e => e.Element("value")!.Value);

    private static IEnumerable<string> GetPlaceholders(string text) => PlaceholderRegex().Matches(text).Select(m => m.Value).Distinct().Order();

    [GeneratedRegex(@"\{\w+\}")]
    private static partial Regex PlaceholderRegex();
}
