using System.Text.Json.Serialization;

namespace ClipShelf.Core;

[JsonConverter(typeof(JsonStringEnumConverter<UnusedClips>))]
public enum UnusedClips
{
    GameFolder,
    OtherFolder,
    RecycleBin,
}
