using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Projects;

public sealed class ProjectDeleterTests : IDisposable
{
    private const string Folder = "Sekiro/Projects/Genichiro/";

    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _bin = new();
    private readonly TransferQueue _transfers = new(new FileMover());
    private readonly ProjectDeleter _deleter;
    private readonly ClipShelfSettings _settings;
    private readonly string _clip;

    public ProjectDeleterTests()
    {
        _deleter = new ProjectDeleter(new FakeRecycleBin(_bin.Path), _transfers);
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
        _clip = _library.AddFile(Folder + "Footage/2026-01-01 10-00-00.mp4", size: 5);
        _library.AddFile(Folder + "Full fight.mp4", size: 3);
        _library.AddFile(Folder + "Full fight.jpg", size: 1);
        _library.AddFile(Folder + "Music/song.mp3", size: 2);
    }

    private Project Project => ProjectLibrary.GetProject(_settings, "Sekiro", "Genichiro");

    public void Dispose()
    {
        _library.Dispose();
        _bin.Dispose();
    }

    private bool Exists(string path) => Path.Exists(Path.Combine(_library.Path, path));

    [Fact]
    public void Recycles_the_whole_project()
    {
        _deleter.Delete(Project, isPermanent: false);

        Assert.False(Exists(Folder));
        Assert.Equal(4, Directory.GetFiles(_bin.Path, "*", SearchOption.AllDirectories).Length);
    }

    [Fact]
    public void Deletes_the_whole_project_permanently_even_with_write_protected_files()
    {
        File.SetAttributes(_clip, FileAttributes.ReadOnly);

        _deleter.Delete(Project, isPermanent: true);

        Assert.Empty(Directory.GetFileSystemEntries(Path.Combine(_library.Path, "Sekiro/Projects")));
        Assert.Empty(Directory.GetFileSystemEntries(_bin.Path));
    }

    [Fact]
    public void Keeps_recordings_that_another_project_uses()
    {
        new SharedFootage(_transfers).Share(_settings, Project.Footage.Single(), "Other boss");

        _deleter.Delete(Project, isPermanent: true);

        Assert.Equal(5, Assert.Single(ProjectLibrary.GetProject(_settings, "Sekiro", "Other boss").Footage).SizeInBytes);
    }

    [Theory]
    [InlineData(FileAccess.Write, FileShare.Read)]
    [InlineData(FileAccess.Read, FileShare.Read)]
    public void Deletes_nothing_while_a_file_is_open(FileAccess access, FileShare share)
    {
        using (new FileStream(_clip, FileMode.Open, access, share))
            Assert.Throws<SortException>(() => _deleter.Delete(Project, isPermanent: true));

        Assert.Equal(4, Directory.GetFiles(Project.Folder, "*", SearchOption.AllDirectories).Length);
    }

    [Fact]
    public void Counts_files_that_do_not_belong_to_recordings_or_videos()
    {
        ProjectEditor.SetNotes(Project, "phase two");
        var data = new FileInfo(Path.Combine(Project.Folder, "project.json"));

        Assert.Equal(new ProjectContents(1, 11 + data.Length), ProjectContents.Measure(Project));
    }
}
