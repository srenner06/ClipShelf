using System.Text.Encodings.Web;
using System.Text.Json;

namespace ClipShelf.Core;

internal static class JsonFile
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        RespectNullableAnnotations = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static T? Load<T>(string path)
        where T : class
    {
        if (!File.Exists(path))
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions) ?? throw Damaged(path);
        }
        catch (JsonException ex)
        {
            throw Damaged(path, ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SortException($"{Path.GetFileName(path)} could not be read: {ex.Message}", ex);
        }
    }

    public static void Save<T>(string path, T data, string problem)
    {
        var temporaryPath = path + ".tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(data, JsonOptions));
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(problem, ex);
        }
    }

    public static SortException Damaged(string path, Exception? exception = null) =>
        new($"{Path.GetFileName(path)} is damaged. Repair or delete it to make changes.", exception);

    public static SortException Newer(string path) =>
        new($"{Path.GetFileName(path)} was saved by a newer version of ClipShelf.");
}
