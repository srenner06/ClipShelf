using System.Text.Encodings.Web;
using System.Text.Json;
using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Files;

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
            throw new SortException(Texts.FileNotRead.With(Path.GetFileName(path), FileError.Describe(ex)), ex);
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

    public static void Delete(string path, string problem)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw FileError.ToSortException(problem, ex);
        }
    }

    public static SortException Damaged(string path, Exception? exception = null) =>
        new(Texts.FileDamaged.With(Path.GetFileName(path)), exception);

    public static SortException Newer(string path) =>
        new(Texts.FileNewer.With(Path.GetFileName(path)));
}
