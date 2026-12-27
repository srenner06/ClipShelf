using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ClipShelf.Core.Errors;

public sealed class ErrorLog
{
    public const long MaxSizeInBytes = 1024 * 1024;

    private static readonly string UserFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    private readonly Lock _fileLock = new();
    private readonly string _dataFolder;
    private readonly string _previousPath;
    private readonly string _version;

    public ErrorLog(string dataFolder, string version)
    {
        _dataFolder = dataFolder;
        _version = version;
        _previousPath = Path.Combine(dataFolder, "errors.old.log");
        FilePath = Path.Combine(dataFolder, "errors.log");
    }

    public string FilePath { get; }

    public bool HasEntries => File.Exists(FilePath);

    public ErrorReport Write(Exception exception)
    {
        var report = Describe(exception);
        lock (_fileLock)
        {
            try
            {
                Directory.CreateDirectory(_dataFolder);
                if (new FileInfo(FilePath) is { Exists: true, Length: > MaxSizeInBytes })
                    File.Move(FilePath, _previousPath, overwrite: true);

                File.AppendAllText(FilePath, $"{report.Details}{Environment.NewLine}{Environment.NewLine}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        return report;
    }

    private ErrorReport Describe(Exception exception)
    {
        var time = DateTimeOffset.Now;
        var details = string.Join(
            Environment.NewLine,
            $"{time:yyyy-MM-dd HH:mm:ss zzz}",
            $"ClipShelf {_version}, {RuntimeInformation.OSDescription}, {RuntimeInformation.FrameworkDescription}",
            exception.ToString());

        return new ErrorReport(time, _version, HideUserFolder(details), GetCauses(exception).ToArray());
    }

    private static IEnumerable<ErrorCause> GetCauses(Exception exception)
    {
        for (var cause = exception; cause is not null; cause = cause.InnerException)
            yield return new ErrorCause(cause.GetType().Name, HideUserFolder(cause.Message), GetFrames(cause).ToArray());
    }

    private static IEnumerable<ErrorFrame> GetFrames(Exception exception) =>
        from frame in new StackTrace(exception, fNeedFileInfo: true).GetFrames()
        let method = frame.GetMethod()
        where method is not null
        select new ErrorFrame(method.DeclaringType?.FullName ?? "", method.Name, Path.GetFileName(frame.GetFileName()), frame.GetFileLineNumber());

    private static string HideUserFolder(string text) =>
        UserFolder.Length > 0 ? text.Replace(UserFolder, "%USERPROFILE%", StringComparison.OrdinalIgnoreCase) : text;
}
