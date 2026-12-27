using System.Text.Json.Serialization;

namespace ClipShelf.Core.Settings;

[JsonConverter(typeof(JsonStringEnumConverter<AppTheme>))]
public enum AppTheme
{
    System,
    Light,
    Dark,
}
