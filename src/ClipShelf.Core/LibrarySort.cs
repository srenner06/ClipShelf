using System.Text.Json.Serialization;

namespace ClipShelf.Core;

[JsonConverter(typeof(JsonStringEnumConverter<LibrarySort>))]
public enum LibrarySort
{
    LastUsed,
    Name,
}
