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

    public static T? Load<T>(string file)
        where T : class
    {
        if (!File.Exists(file))
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(file), JsonOptions) ?? throw Damaged(file);
        }
        catch (JsonException ex)
        {
            throw Damaged(file, ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SortException($"{Path.GetFileName(file)} could not be read: {ex.Message}", ex);
        }
    }

    public static void Save<T>(string file, T data, string problem)
    {
        var temporary = file + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(data, JsonOptions));
            File.Move(temporary, file, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(problem, ex);
        }
    }

    public static SortException Damaged(string file, Exception? exception = null) =>
        new($"{Path.GetFileName(file)} is damaged. Repair or delete it to make changes.", exception);

    public static SortException Newer(string file) =>
        new($"{Path.GetFileName(file)} was saved by a newer version of ClipShelf.");
}
