using ClipShelf.Core.Clips;
using System.Globalization;
using ClipShelf.Core;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Storage;

namespace ClipShelf.UI;

internal static class Format
{
    public static string Undone(IReadOnlyList<UndoneClip> clips)
    {
        var names = clips.Count == 1 ? clips.Single().FileName : Count(clips.Count, Texts.ClipCountOne, Texts.ClipCountMany);
        if (clips.All(c => c.IsCopy))
            return (clips.Count == 1 ? Texts.CopyRemoved : Texts.CopiesRemoved).With(names);

        return (clips.All(c => c.IsBack) ? Texts.PutBackDone : Texts.PuttingBack).With(names);
    }

    public static string FileSize(long bytes) => bytes switch
    {
        >= 1L << 40 => string.Create(CultureInfo.CurrentCulture, $"{bytes / (double)(1L << 40):0.0} TB"),
        >= 1L << 30 => string.Create(CultureInfo.CurrentCulture, $"{bytes / (double)(1L << 30):0.0} GB"),
        >= 1L << 20 => string.Create(CultureInfo.CurrentCulture, $"{bytes / (double)(1L << 20):0} MB"),
        _ => string.Create(CultureInfo.CurrentCulture, $"{Math.Ceiling(bytes / 1024d):0} KB"),
    };

    public static string Time(TimeSpan time) => time.ToString(time.TotalHours >= 1 ? @"h\:mm\:ss" : @"m\:ss", CultureInfo.InvariantCulture);

    public static string Count(int count, string textForOne, string textForMany) => (count == 1 ? textForOne : textForMany).With(count);

    public static string Contents(Game game)
    {
        var projects = Count(game.Projects, Texts.ProjectCountOne, Texts.ProjectCountMany);
        return game.UnsortedClips > 0 ? $"{projects} · {Texts.UnsortedCount.With(game.UnsortedClips)}" : projects;
    }

    public static string GameName(string game) => game.Length == 0 ? Texts.NoGameYet : game;

    public static string FolderName(string folder) => Path.GetFileName(folder) is { Length: > 0 } name ? name : folder;

    public static string Total(LibrarySpace space)
    {
        var games = space.Games.Count(g => g.IsGame);
        if (games == 0)
            return FileSize(space.Total);

        return (games == 1 ? Texts.StorageUsedOne : Texts.StorageUsedMany).With(FileSize(space.Total), games);
    }

    public static string FolderError(Exception exception) => exception switch
    {
        DirectoryNotFoundException => Texts.FolderMissing,
        UnauthorizedAccessException => Texts.FolderNoPermission,
        _ => FileError.Describe(exception),
    };
}
