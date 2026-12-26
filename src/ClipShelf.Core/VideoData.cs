using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClipShelf.Core;

public sealed record VideoData
{
    public string Name { get; init; } = "";

    public string Title { get; init; } = "";

    public string Description { get; init; } = "";

    public bool UploadToYouTube { get; init; }

    public string YouTubeUrl { get; init; } = "";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Other { get; init; }
}
