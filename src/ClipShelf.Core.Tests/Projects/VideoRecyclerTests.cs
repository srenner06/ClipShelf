using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Projects;

public sealed class VideoRecyclerTests : IDisposable
{
    private const string Folder = "Sekiro/Projects/Genichiro/";

    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _bin = new();
    private readonly FakeRecycleBin _recycleBin;
    private readonly VideoRecycler _recycler;
    private readonly ClipShelfSettings _settings;

    public VideoRecyclerTests()
    {
        _recycleBin = new FakeRecycleBin(_bin.Path);
        _recycler = new VideoRecycler(_recycleBin, new TransferQueue(new FileMover()));
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
        _library.AddFile(Folder + "Full fight.mp4");
        _library.AddFile(Folder + "Full fight.jpg");
        _library.AddFile(Folder + "Highlight.mp4");
    }

    private Project Project => ProjectLibrary.GetProject(_settings, "Sekiro", "Genichiro");

    private ProjectVideo Video => Project.Videos.Single(v => v.Name == "Full fight");

    public void Dispose()
    {
        _library.Dispose();
        _bin.Dispose();
    }

    private bool Exists(string name) => File.Exists(Path.Combine(_library.Path, Folder, name));

    [Fact]
    public void Recycles_a_video_with_its_thumbnail_and_entry()
    {
        ProjectEditor.SetUploadToYouTube(Project, Video, true);

        _recycler.Recycle(Project, Video);

        Assert.False(Exists("Full fight.mp4") || Exists("Full fight.jpg"));
        Assert.Equal(2, Directory.GetFiles(_bin.Path).Length);
        Assert.Equal("Highlight", Assert.Single(Project.Videos).Name);
    }

    [Fact]
    public void Keeps_the_entry_of_an_uploaded_video()
    {
        ProjectEditor.SetYouTubeLink(Project, Video, "https://youtu.be/dQw4w9WgXcQ");

        _recycler.Recycle(Project, Video);

        Assert.Null(Video.File);
        Assert.Equal(VideoStatus.Uploaded, Video.Status);
    }

    [Fact]
    public void Keeps_the_thumbnail_while_another_format_is_left()
    {
        _library.AddFile(Folder + "Full fight.mov");

        _recycler.Recycle(Project, Video);

        Assert.NotNull(Video.File);
        Assert.True(Exists("Full fight.jpg"));
    }

    [Theory]
    [InlineData(".mp4")]
    [InlineData(".jpg")]
    public void Keeps_everything_when_a_file_is_refused(string refusedExtension)
    {
        ProjectEditor.SetUploadToYouTube(Project, Video, true);
        _recycleBin.RefusedExtension = refusedExtension;

        Assert.Throws<SortException>(() => _recycler.Recycle(Project, Video));

        Assert.True(Exists("Full fight.mp4") && Exists("Full fight.jpg"));
        Assert.Equal(VideoStatus.ToUpload, Video.Status);
    }

    [Fact]
    public void Leaves_a_video_alone_while_it_is_being_exported()
    {
        using var export = new FileStream(Path.Combine(_library.Path, Folder, "Full fight.mp4"), FileMode.Open, FileAccess.Write, FileShare.Read);

        Assert.Throws<SortException>(() => _recycler.Recycle(Project, Project.Videos.First() with { File = new Recording(export.Name, "Sekiro", DateTime.Now, 1) }));

        Assert.True(Exists("Full fight.mp4"));
    }
}
