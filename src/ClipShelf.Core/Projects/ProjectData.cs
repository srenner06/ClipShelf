using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClipShelf.Core.Projects;

public sealed record ProjectData
{
    public const int CurrentVersion = 1;

    public int Version { get; init; } = CurrentVersion;

    public ProjectState State { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public string Notes { get; init; } = "";

    public IReadOnlyList<VideoData> Videos { get; init; } = [];

    public IReadOnlyList<string> ArchivedFootage { get; init; } = [];

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Other { get; init; }
}
