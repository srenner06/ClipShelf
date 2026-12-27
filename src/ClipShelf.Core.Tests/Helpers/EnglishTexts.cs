using System.Runtime.CompilerServices;

namespace ClipShelf.Core.Tests.Helpers;

internal static class EnglishTexts
{
    [ModuleInitializer]
    internal static void Use() => AppLanguage.Use("en");
}
