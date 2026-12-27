using System.Text.Json;
using System.Text.Json.Serialization;
using ClipShelf.Core.YouTube;

namespace ClipShelf.Core.Projects;

public sealed record VideoData
{
    public string Name { get; init; } = "";

    public bool UploadToYouTube { get; init; }

    public string YouTubeUrl { get; init; } = "";

    public YouTubeSnapshot? YouTube { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Other { get; init; }
}
