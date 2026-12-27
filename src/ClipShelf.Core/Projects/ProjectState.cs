using System.Text.Json.Serialization;

namespace ClipShelf.Core.Projects;

[JsonConverter(typeof(JsonStringEnumConverter<ProjectState>))]
public enum ProjectState
{
    Automatic,
    Editing,
    OnHold,
}
