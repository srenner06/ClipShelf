using System.Globalization;

namespace ClipShelf.Core;

public static class TextFormat
{
    public static string With(this string text, params object?[] values) => string.Format(CultureInfo.CurrentCulture, text, values);
}
