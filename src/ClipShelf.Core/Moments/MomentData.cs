using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClipShelf.Core.Moments;

public sealed record MomentData
{
    public const int CurrentVersion = 1;

    public int Version { get; init; } = CurrentVersion;

    public IReadOnlyDictionary<string, IReadOnlyList<Moment>> Clips { get; init; } = new Dictionary<string, IReadOnlyList<Moment>>();

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Other { get; init; }
}
