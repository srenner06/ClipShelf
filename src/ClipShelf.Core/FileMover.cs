using System.Security.Cryptography;

namespace ClipShelf.Core;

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

    public async Task MoveAsync(string source, string target, Action<double> reportProgress, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(source))
            throw new IOException("It is no longer there.");

        if (File.Exists(target))
            throw new IOException("A file with that name already exists there.");

        Directory.CreateDirectory(Path.GetDirectoryName(target)!);

        if (_isSameDrive(source, target))
            File.Move(source, target);
        else
            await CopyAndDeleteAsync(source, target, reportProgress, cancellationToken);
    }

    public static void DeleteLeftovers(ClipShelfSettings settings)
    {
        if (settings.LibraryFolder is { } library)
            DeleteLeftovers(library, settings.InboxFolderName);

        if (settings.OtherUnusedFolder is { } unused)
            DeleteLeftovers(unused, "");
    }

    private static void DeleteLeftovers(string folder, string subfolder)
    {
        if (!Directory.Exists(folder))
            return;

        var options = new EnumerationOptions { IgnoreInaccessible = true };
        foreach (var gameFolder in Directory.EnumerateDirectories(folder, "*", options))
        {
            var leftovers = Path.Combine(gameFolder, subfolder);
            if (!Directory.Exists(leftovers))
                continue;

            foreach (var file in Directory.EnumerateFiles(leftovers, "*" + PartialExtension, options))
                TryDelete(file);
        }
    }

    private static bool IsSameDrive(string source, string target) =>
        string.Equals(Path.GetPathRoot(Path.GetFullPath(source)), Path.GetPathRoot(Path.GetFullPath(target)), StringComparison.OrdinalIgnoreCase);

    private static async Task CopyAndDeleteAsync(string source, string target, Action<double> reportProgress, CancellationToken cancellationToken)
    {
        var partial = target + PartialExtension;
        try
        {
            await using (var input = Open(source, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                var sourceHash = await CopyAsync(input, partial, reportProgress, cancellationToken);
                reportProgress(0.5);

                var copyHash = await HashAsync(partial, reportProgress, cancellationToken);
                if (!sourceHash.SequenceEqual(copyHash))
                    throw new IOException("The copy was damaged on the way.");

                File.SetLastWriteTimeUtc(partial, File.GetLastWriteTimeUtc(source));
                File.Move(partial, target);
            }

            DeleteSource(source, target);
        }
        catch
        {
            TryDelete(partial);
            throw;
        }
    }

    private static async Task<byte[]> CopyAsync(FileStream input, string partial, Action<double> reportProgress, CancellationToken cancellationToken)
    {
        await using var output = Open(partial, FileMode.Create, FileAccess.Write, FileShare.None);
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
            reportProgress(0.5 + (stream.Position / (double)stream.Length / 2));
        }

        return hash.GetHashAndReset();
    }

    private static FileStream Open(string path, FileMode mode, FileAccess access, FileShare share) =>
        new(path, mode, access, share, bufferSize: 0, FileOptions.Asynchronous | FileOptions.SequentialScan);

    private static void DeleteSource(string source, string target)
    {
        try
        {
            File.Delete(source);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            DeleteCopyIfOriginalIsThere(source, target);
            throw;
        }

        if (DeleteCopyIfOriginalIsThere(source, target))
            throw new UnauthorizedAccessException("The original could not be removed.");
    }

    private static bool DeleteCopyIfOriginalIsThere(string source, string target)
    {
        try
        {
            using var original = Open(source, FileMode.Open, FileAccess.Read, FileShare.Read);
            TryDelete(target);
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
