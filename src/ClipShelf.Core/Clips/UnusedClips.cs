using System.Text.Json.Serialization;

namespace ClipShelf.Core.Clips;

[JsonConverter(typeof(JsonStringEnumConverter<UnusedClips>))]
public enum UnusedClips
{
    GameFolder,
    Archive,

    [JsonStringEnumMemberName("RecycleBin")]
    Delete,
}
