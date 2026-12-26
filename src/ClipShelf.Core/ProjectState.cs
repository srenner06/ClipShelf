using System.Text.Json.Serialization;

namespace ClipShelf.Core;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectState>))]
public enum ProjectState
{
    Automatic,
    Editing,
    OnHold,
}
