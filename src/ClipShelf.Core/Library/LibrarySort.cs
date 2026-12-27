using System.Text.Json.Serialization;

namespace ClipShelf.Core.Library;

[JsonConverter(typeof(JsonStringEnumConverter<LibrarySort>))]
public enum LibrarySort
{
    LastUsed,
    Name,
}
