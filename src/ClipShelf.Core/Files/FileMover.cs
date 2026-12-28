using System.Security.Cryptography;
using ClipShelf.Core.Settings;

namespace ClipShelf.Core.Files;

public sealed class FileMover
{
    public const string PartialExtension = ".clipshelf-part";

    private const int BlockSize = 4 * 1024 * 1024;

    private readonly Func<string, string, bool> _isSameDrive;

    public FileMover()
        : this(IsSameDrive)
    {
    }

    public FileMover(Func<string, string, bool> isSameDrive)
    {
        _isSameDrive = isSameDrive;
    }

    internal bool IsOnSameDrive(string firstPath, string secondPath) => _isSameDrive(firstPath, secondPath);

    public async Task MoveAsync(
        string sourcePath,
        string targetPath,
        Action<double> reportProgress,
        CancellationToken cancellationToken,
        string? identicalPath = null,
        bool keepsSource = false,
        bool needsOwnCopy = false)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(sourcePath))
            throw new IOException(Texts.FileGone);

        if (identicalPath is not null && await HaveSameContentAsync(sourcePath, identicalPath, reportProgress, cancellationToken))
        {
            var isAlreadyThere = string.Equals(identicalPath, targetPath, StringComparison.OrdinalIgnoreCase);
            if (isAlreadyThere || TryLink(targetPath, identicalPath))
            {
                if (!keepsSource)
                    DeleteOriginal(sourcePath, isAlreadyThere ? null : targetPath);

                return;
            }
        }

        if (File.Exists(targetPath))
            throw new IOException(Texts.FileExists);

        Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);

        if (!_isSameDrive(sourcePath, targetPath))
            await CopyAsync(sourcePath, targetPath, keepsSource, reportProgress, cancellationToken);
        else if (!keepsSource)
            File.Move(sourcePath, targetPath);
        else if (needsOwnCopy || !TryLink(targetPath, sourcePath))
            await CopyAsync(sourcePath, targetPath, keepsSource, reportProgress, cancellationToken);
    }

    public static void DeleteLeftovers(ClipShelfSettings settings)
    {
        if (settings.LibraryFolder is { } libraryFolder)
        {
            DeleteLeftovers(libraryFolder, settings.InboxFolderName);
            DeleteLeftovers(libraryFolder, settings.UnusedFolderName);
            DeleteLeftovers(libraryFolder, "");
            if (Directory.Exists(libraryFolder))
            {
                DeleteLeftoversIn(libraryFolder);
                foreach (var gameFolder in Directory.EnumerateDirectories(libraryFolder, "*", new EnumerationOptions { IgnoreInaccessible = true }))
                    DeleteLeftovers(Path.Combine(gameFolder, settings.ProjectsFolderName), settings.FootageFolderName);
            }
        }

        foreach (var recordingFolder in FolderCheck.FindReachable(settings.RecordingFolders))
        {
            DeleteLeftoversIn(recordingFolder);
            DeleteLeftovers(recordingFolder, "");
            DeleteLeftovers(recordingFolder, settings.InboxFolderName);
        }

        if (settings.ArchiveFolder is { } archiveFolder)
            DeleteLeftovers(archiveFolder, "");
    }

    private static void DeleteLeftovers(string parentFolder, string clipsFolderName)
    {
        if (!Directory.Exists(parentFolder))
            return;

        foreach (var childFolder in Directory.EnumerateDirectories(parentFolder, "*", new EnumerationOptions { IgnoreInaccessible = true }))
        {
            var clipsFolder = Path.Combine(childFolder, clipsFolderName);
            if (Directory.Exists(clipsFolder))
                DeleteLeftoversIn(clipsFolder);
        }
    }

    private static void DeleteLeftoversIn(string folder)
    {
        foreach (var leftover in Directory.EnumerateFiles(folder, "*" + PartialExtension, new EnumerationOptions { IgnoreInaccessible = true }))
            TryDelete(leftover);
    }

    private static bool IsSameDrive(string firstPath, string secondPath) =>
        string.Equals(Path.GetPathRoot(Path.GetFullPath(firstPath)), Path.GetPathRoot(Path.GetFullPath(secondPath)), StringComparison.OrdinalIgnoreCase);

    private static bool TryLink(string path, string existingPath)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            HardLink.Create(path, existingPath);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    private static async Task<bool> HaveSameContentAsync(string firstPath, string secondPath, Action<double> reportProgress, CancellationToken cancellationToken)
    {
        var second = new FileInfo(secondPath);
        if (!second.Exists || second.Length != new FileInfo(firstPath).Length)
            return false;

        if (HardLink.IsSameFile(firstPath, secondPath))
            return true;

        var firstHash = await HashAsync(firstPath, progress => reportProgress(progress / 2), cancellationToken);
        var secondHash = await HashAsync(secondPath, progress => reportProgress(0.5 + (progress / 2)), cancellationToken);
        return firstHash.SequenceEqual(secondHash);
    }

    private static async Task CopyAsync(string sourcePath, string targetPath, bool keepsSource, Action<double> reportProgress, CancellationToken cancellationToken)
    {
        var partialPath = targetPath + PartialExtension;
        try
        {
            await using (var input = Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                var sourceHash = await CopyAsync(input, partialPath, reportProgress, cancellationToken);
                reportProgress(0.5);

                var copyHash = await HashAsync(partialPath, progress => reportProgress(0.5 + (progress / 2)), cancellationToken);
                if (!sourceHash.SequenceEqual(copyHash))
                    throw new IOException(Texts.CopyDamaged);

                File.SetCreationTimeUtc(partialPath, File.GetCreationTimeUtc(sourcePath));
                File.SetLastWriteTimeUtc(partialPath, File.GetLastWriteTimeUtc(sourcePath));
                File.Move(partialPath, targetPath);
            }

            if (!keepsSource)
                DeleteOriginal(sourcePath, targetPath);
        }
        catch
        {
            TryDelete(partialPath);
            throw;
        }
    }

    private static async Task<byte[]> CopyAsync(FileStream input, string outputPath, Action<double> reportProgress, CancellationToken cancellationToken)
    {
        await using var output = Open(outputPath, FileMode.Create, FileAccess.Write, FileShare.None);
        output.SetLength(input.Length);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BlockSize];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            reportProgress((input.Position - read) / (double)input.Length / 2);
            hash.AppendData(buffer, 0, read);
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        output.Flush(flushToDisk: true);
        return hash.GetHashAndReset();
    }

    private static async Task<byte[]> HashAsync(string path, Action<double> reportProgress, CancellationToken cancellationToken)
    {
        await using var stream = Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[BlockSize];
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            hash.AppendData(buffer, 0, read);
            reportProgress(stream.Position / (double)stream.Length);
        }

        return hash.GetHashAndReset();
    }

    private static FileStream Open(string path, FileMode mode, FileAccess access, FileShare share) =>
        new(path, mode, access, share, bufferSize: 0, FileOptions.Asynchronous | FileOptions.SequentialScan);

    private static void DeleteOriginal(string originalPath, string? copyPath)
    {
        try
        {
            File.Delete(originalPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            DeleteCopyIfOriginalIsThere(originalPath, copyPath);
            throw;
        }

        if (DeleteCopyIfOriginalIsThere(originalPath, copyPath))
            throw new UnauthorizedAccessException(Texts.OriginalNotRemoved);
    }

    private static bool DeleteCopyIfOriginalIsThere(string originalPath, string? copyPath)
    {
        try
        {
            using var original = Open(originalPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (copyPath is not null)
                TryDelete(copyPath);

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    internal static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
