namespace ClipShelf.Core.Tests.Helpers;

public sealed class TemporaryFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("clipshelf-tests-").FullName;

    public string AddFile(string relativePath, int size = 0)
    {
        var file = System.IO.Path.GetFullPath(relativePath, Path);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, new byte[size]);
        return file;
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
