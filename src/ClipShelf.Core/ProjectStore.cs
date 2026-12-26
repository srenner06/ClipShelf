using System.Text.Encodings.Web;
using System.Text.Json;

namespace ClipShelf.Core;

public static class ProjectStore
{
    public const string FileName = "project.json";

    private static readonly Lock UpdateLock = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static ProjectData Load(string projectFolder)
    {
        var file = Path.Combine(projectFolder, FileName);
        if (!File.Exists(file))
            return new ProjectData();

        ProjectData? data;
        try
        {
            data = JsonSerializer.Deserialize<ProjectData>(File.ReadAllText(file), JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new SortException($"{FileName} is damaged. Repair or delete it to edit this project.", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SortException($"{FileName} could not be read: {ex.Message}", ex);
        }

        if (data is null || data.Tags.Contains(null!) || data.Videos.Contains(null!))
            throw new SortException($"{FileName} is damaged. Repair or delete it to edit this project.");

        if (data.Version > ProjectData.CurrentVersion)
            throw new SortException($"{FileName} was saved by a newer version of ClipShelf.");

        return data;
    }

    public static void Update(string projectFolder, Func<ProjectData, ProjectData> change)
    {
        lock (UpdateLock)
        {
            var data = change(Load(projectFolder));
            var file = Path.Combine(projectFolder, FileName);
            var temporary = file + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonSerializer.Serialize(data, JsonOptions));
                File.Move(temporary, file, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw FileError.ToSortException("The project could not be saved", ex);
            }
        }
    }
}
