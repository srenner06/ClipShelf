using System.Runtime.CompilerServices;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Tests.Helpers;

internal static class EnglishTexts
{
    [ModuleInitializer]
    internal static void Use() => AppLanguage.Use("en");
}
