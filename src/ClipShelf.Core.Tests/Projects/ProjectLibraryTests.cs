using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Library;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;
using ClipShelf.Core.YouTube;

namespace ClipShelf.Core.Tests.Projects;

public sealed class ProjectLibraryTests : IDisposable
{
    private const string Folder = "Sekiro/Projects/Genichiro/";

    private readonly TemporaryFolder _library = new();
    private readonly ClipShelfSettings _settings;

    public ProjectLibraryTests()
    {
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
        _library.AddFile(Folder + "Footage/2026-01-01 10-00-00.mp4", size: 3);
    }

    private Project Project => ProjectLibrary.GetProject(_settings, "Sekiro", "Genichiro");

    public void Dispose() => _library.Dispose();

    private ProjectVideo Video(string name) => Project.Videos.Single(v => v.Name == name);

    private bool Exists(string name) => File.Exists(Path.Combine(_library.Path, Folder, name));

    private void WriteData(string json) => File.WriteAllText(Path.Combine(_library.Path, Folder, "project.json"), json);

    [Fact]
    public void Reads_a_project_without_a_data_file()
    {
        _library.AddFile(Folder + "Full fight.mov");
        var thumbnail = _library.AddFile(Folder + "full fight.jpg");
        _library.AddFile(Folder + "notes.txt");

        var video = Assert.Single(Project.Videos);

        Assert.Equal("Full fight", video.Name);
        Assert.Equal(VideoStatus.Exported, video.Status);
        Assert.Equal(thumbnail, video.Thumbnail?.FullPath, ignoreCase: true);
        Assert.Equal(new DateTime(2026, 1, 1, 10, 0, 0), Assert.Single(Project.Footage).RecordedAt);
        Assert.False(Exists("project.json"));
    }

    [Fact]
    public void Status_follows_the_videos()
    {
        Assert.Equal(ProjectStatus.ToDo, Project.Status);

        ProjectEditor.AddVideo(Project, "Full fight");
        Assert.Equal(ProjectStatus.ToDo, Project.Status);

        ProjectEditor.SetState(Project, ProjectState.Editing);
        Assert.Equal(ProjectStatus.Editing, Project.Status);

        _library.AddFile(Folder + "Full fight.mov");
        Assert.Equal((ProjectStatus.Done, false), (Project.Status, Project.IsOpen));

        ProjectEditor.AddVideo(Project, "Highlight");
        ProjectEditor.SetState(Project, ProjectState.Automatic);
        Assert.Equal(ProjectStatus.Editing, Project.Status);

        ProjectEditor.SetState(Project, ProjectState.OnHold);
        Assert.Equal(ProjectStatus.OnHold, Project.Status);

        ProjectEditor.SetYouTubeLink(Project, Video("Full fight"), "youtu.be/abc");
        ProjectEditor.SetYouTubeLink(Project, Video("Highlight"), "https://www.youtube.com/watch?v=def");
        Assert.Equal((ProjectStatus.Done, true), (Project.Status, Project.IsOnYouTube));
    }

    [Fact]
    public void Waits_for_the_upload_of_chosen_videos()
    {
        _library.AddFile(Folder + "Full fight.mov");
        _library.AddFile(Folder + "Highlight.mov");

        ProjectEditor.SetUploadToYouTube(Project, Video("Highlight"), true);
        Assert.Equal((VideoStatus.Exported, VideoStatus.ToUpload), (Video("Full fight").Status, Video("Highlight").Status));
        Assert.Equal((ProjectStatus.ToUpload, true, false), (Project.Status, Project.IsOpen, Project.IsOnYouTube));

        ProjectEditor.SetState(Project, ProjectState.OnHold);
        Assert.Equal(ProjectStatus.OnHold, Project.Status);

        ProjectEditor.SetYouTubeLink(Project, Video("Highlight"), "youtu.be/abc");
        Assert.Equal((ProjectStatus.Done, true), (Project.Status, Project.IsOnYouTube));

        ProjectEditor.SetYouTubeLink(Project, Video("Highlight"), "");
        ProjectEditor.SetUploadToYouTube(Project, Video("Highlight"), false);
        Assert.Equal((ProjectStatus.Done, VideoStatus.Exported), (Project.Status, Video("Highlight").Status));
    }

    [Fact]
    public void Removing_the_link_waits_for_the_upload_again()
    {
        _library.AddFile(Folder + "Full fight.mov");
        WriteData("""{"Videos":[{"Name":"Full fight","YouTubeUrl":"https://youtu.be/abc"}]}""");
        Assert.Equal(VideoStatus.Uploaded, Video("Full fight").Status);

        ProjectEditor.SetYouTubeLink(Project, Video("Full fight"), "");

        Assert.Equal(VideoStatus.ToUpload, Video("Full fight").Status);
    }

    [Fact]
    public void Texts_from_YouTube_belong_to_their_link()
    {
        _library.AddFile(Folder + "Full fight.mov");
        ProjectEditor.SetYouTubeLink(Project, Video("Full fight"), "youtu.be/abc");

        ProjectEditor.SetYouTubeDetails(Project, Video("Full fight"), new YouTubeDetails("Größter Boss", "Line 1\nLine 2"));
        ProjectEditor.SetYouTubeDetails(Project, Video("Full fight"), new YouTubeDetails("New title", null));
        Assert.Equal(("New title", "Line 1\nLine 2"), (Video("Full fight").Data.YouTube?.Title, Video("Full fight").Data.YouTube?.Description));

        ProjectEditor.SetYouTubeLink(Project, Video("Full fight"), "youtu.be/other");
        Assert.Null(Video("Full fight").Data.YouTube);

        ProjectEditor.SetYouTubeDetails(Project, Video("Full fight"), new YouTubeDetails("Title", null));
        Assert.Equal("", Video("Full fight").Data.YouTube?.Description);

        ProjectEditor.SetYouTubeLink(Project, Video("Full fight"), "");
        Assert.Null(Video("Full fight").Data.YouTube);
    }

    [Theory]
    [InlineData("Timeline 1", "Full fight")]
    [InlineData("Full fight", "Timeline 1")]
    public void Joining_an_export_keeps_the_upload_choice(string from, string to)
    {
        ProjectEditor.AddVideo(Project, "Full fight");
        ProjectEditor.SetUploadToYouTube(Project, Video("Full fight"), true);
        _library.AddFile(Folder + "Timeline 1.mov");

        ProjectEditor.RenameVideo(Project, Video(from), to);

        Assert.Equal(VideoStatus.ToUpload, Assert.Single(Project.Videos).Status);
    }

    [Theory]
    [InlineData(ProjectState.Automatic, ProjectStatus.ToDo, true)]
    [InlineData(ProjectState.Editing, ProjectStatus.Editing, true)]
    [InlineData(ProjectState.OnHold, ProjectStatus.OnHold, false)]
    public void A_chosen_state_keeps_the_automatic_status(ProjectState state, ProjectStatus expected, bool isOpen)
    {
        ProjectEditor.SetState(Project, state);

        Assert.Equal((expected, ProjectStatus.ToDo, isOpen), (Project.Status, Project.AutomaticStatus, Project.IsOpen));
        Assert.Equal(isOpen ? 1 : 0, GameLibrary.GetGame(_settings, "Sekiro").OpenProjects);
    }

    [Fact]
    public void Saves_all_details()
    {
        ProjectEditor.AddVideo(Project, " Full fight ");
        ProjectEditor.SetYouTubeLink(Project, Video("Full fight"), "https://youtu.be/abc");
        ProjectEditor.SetYouTubeDetails(Project, Video("Full fight"), new YouTubeDetails("Größter Boss", "Line 1\nLine 2"));
        ProjectEditor.SetTags(Project, [" Boss", "boss", "", "Funny"]);
        ProjectEditor.SetNotes(Project, "Use the last try");

        var project = Project;
        Assert.Equal(["Boss", "Funny"], project.Data.Tags);
        Assert.Equal("Use the last try", project.Data.Notes);
        Assert.Equal("Größter Boss", project.Videos.Single().Data.YouTube?.Title);
        Assert.Equal("Line 1\nLine 2", project.Videos.Single().Data.YouTube?.Description);
        Assert.Contains("Größter", File.ReadAllText(Path.Combine(project.Folder, "project.json")), StringComparison.Ordinal);
    }

    [Fact]
    public void Keeps_unknown_fields()
    {
        WriteData("""{ "Version": 1, "Future": 5, "Videos": [{ "Name": "A", "Title": "Old", "Later": "x" }] }""");

        ProjectEditor.SetNotes(Project, "Hi");
        ProjectEditor.SetUploadToYouTube(Project, Video("A"), true);

        var json = File.ReadAllText(Path.Combine(Project.Folder, "project.json"));
        Assert.Contains("\"Future\": 5", json, StringComparison.Ordinal);
        Assert.Contains("\"Later\": \"x\"", json, StringComparison.Ordinal);
        Assert.Contains("\"Title\": \"Old\"", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("null")]
    [InlineData("""{ "Tags": null }""")]
    [InlineData("""{ "Videos": [null] }""")]
    [InlineData("""{ "Version": 99 }""")]
    public void Never_overwrites_a_file_it_cannot_read(string json)
    {
        WriteData(json);
        _library.AddFile(Folder + "Full fight.mov");

        Assert.NotNull(Project.Error);
        Assert.Single(Project.Videos);
        Assert.Throws<SortException>(() => ProjectEditor.SetNotes(Project, "Hi"));
        Assert.Throws<SortException>(() => ProjectEditor.RenameVideo(Project, Video("Full fight"), "Other"));

        Assert.Equal(json, File.ReadAllText(Path.Combine(Project.Folder, "project.json")));
        Assert.True(Exists("Full fight.mov"));
    }

    [Theory]
    [InlineData("https://example.com/watch?v=a")]
    [InlineData("https://youtube.com@example.com/a")]
    [InlineData("http://youtube.com/watch?v=a")]
    [InlineData("https://notyoutube.com/a")]
    [InlineData("file:///C:/Windows/notepad.exe")]
    [InlineData("https://youtube.com")]
    public void Rejects_other_links(string link)
    {
        ProjectEditor.AddVideo(Project, "Full fight");

        Assert.Throws<SortException>(() => ProjectEditor.SetYouTubeLink(Project, Video("Full fight"), link));
        Assert.Equal(VideoStatus.Planned, Video("Full fight").Status);
    }

    [Fact]
    public void Renames_a_video_with_its_files()
    {
        _library.AddFile(Folder + "Timeline 1.mov", size: 4);
        _library.AddFile(Folder + "Timeline 1.jpg");

        ProjectEditor.RenameVideo(Project, Video("Timeline 1"), "Highlight");

        Assert.Equal("Highlight", Assert.Single(Project.Videos).Name);
        Assert.True(Exists("Highlight.mov") && Exists("Highlight.jpg"));
        Assert.False(Exists("Timeline 1.mov"));
    }

    [Theory]
    [InlineData("Timeline 1", "Full fight")]
    [InlineData("Full fight", "Timeline 1")]
    public void Renaming_joins_an_export_with_its_planned_video(string from, string to)
    {
        ProjectEditor.AddVideo(Project, "Full fight");
        _library.AddFile(Folder + "Timeline 1.mov");

        ProjectEditor.RenameVideo(Project, Video(from), to);

        var video = Assert.Single(Project.Videos);
        Assert.Equal((to, VideoStatus.Exported), (video.Name, video.Status));
    }

    [Fact]
    public void Never_replaces_another_video_when_renaming()
    {
        _library.AddFile(Folder + "A.mov", size: 1);
        _library.AddFile(Folder + "B.mov", size: 2);

        Assert.Throws<SortException>(() => ProjectEditor.RenameVideo(Project, Video("A"), "b"));

        Assert.Equal([1, 2], Project.Videos.Select(v => (int)v.File!.SizeInBytes));
    }

    [Fact]
    public void Names_the_file_that_is_in_the_way_when_renaming()
    {
        _library.AddFile(Folder + "A.mov");
        _library.AddFile(Folder + "A.jpg");
        _library.AddFile(Folder + "B.jpg", size: 2);

        var error = Assert.Throws<SortException>(() => ProjectEditor.RenameVideo(Project, Video("A"), "b"));

        Assert.Contains("b.jpg", error.Message);
        Assert.True(Exists("A.mov") && Exists("A.jpg"));
    }

    [Theory]
    [InlineData("A", true)]
    [InlineData("a", true)]
    [InlineData("C", true)]
    [InlineData("b", false)]
    public void Knows_in_advance_whether_a_video_name_is_free(string name, bool isFree)
    {
        _library.AddFile(Folder + "A.mov");
        _library.AddFile(Folder + "B.mov");

        Assert.Equal(isFree, ProjectEditor.FindNameProblem(Project, name, Video("A")) is null);
    }

    [Theory]
    [InlineData("genichiro", true)]
    [InlineData("Isshin", true)]
    [InlineData("owl", false)]
    public void Knows_in_advance_whether_a_project_name_is_free(string name, bool isFree)
    {
        ProjectLibrary.Create(_settings, "Sekiro", "Owl");

        Assert.Equal(isFree, ProjectLibrary.FindNameProblem(_settings, Project, name) is null);
    }

    [Fact]
    public void Puts_files_back_when_only_some_can_be_renamed()
    {
        _library.AddFile(Folder + "A.jpg");
        var locked = _library.AddFile(Folder + "A.mov");
        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.Throws<SortException>(() => ProjectEditor.RenameVideo(Project, Video("A"), "B"));

        Assert.True(Exists("A.jpg") && Exists("A.mov"));
        Assert.Equal("A", Assert.Single(Project.Videos).Name);
    }

    [Fact]
    public void Removes_only_videos_without_a_file()
    {
        ProjectEditor.AddVideo(Project, "Planned");
        _library.AddFile(Folder + "Exported.mov");

        ProjectEditor.RemoveVideo(Project, Video("Planned"));
        Assert.Throws<SortException>(() => ProjectEditor.RemoveVideo(Project, Video("Exported")));

        Assert.Equal("Exported", Assert.Single(Project.Videos).Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    [InlineData("Cover")]
    [InlineData("full FIGHT")]
    public void Rejects_unusable_video_names(string name)
    {
        ProjectEditor.AddVideo(Project, "Full fight");

        Assert.Throws<SortException>(() => ProjectEditor.AddVideo(Project, name));
        Assert.Single(Project.Videos);
    }

    [Fact]
    public void Creates_and_renames_projects()
    {
        ProjectLibrary.Create(_settings, "Sekiro", "Owl");
        Assert.Throws<SortException>(() => ProjectLibrary.Create(_settings, "Sekiro", "owl"));
        Assert.Throws<SortException>(() => ProjectLibrary.Rename(_settings, Project, "Owl"));

        ProjectLibrary.Rename(_settings, ProjectLibrary.GetProject(_settings, "Sekiro", "Owl"), "OWL");
        ProjectLibrary.Rename(_settings, Project, "Genichiro Ashina");

        Assert.Equal(["Genichiro Ashina", "OWL"], ProjectLibrary.GetProjects(_settings, "Sekiro").Select(p => p.Name).Order());
        Assert.Single(ProjectLibrary.GetProject(_settings, "Sekiro", "Genichiro Ashina").Footage);
    }

    [Fact]
    public void Lists_the_last_used_project_first()
    {
        foreach (var (name, day) in new[] { ("Owl", 3), ("Isshin", 2), ("Genichiro", 1) })
        {
            var project = Path.Combine(_library.Path, "Sekiro", "Projects", name);
            Directory.CreateDirectory(Path.Combine(project, "Footage"));
            Directory.SetLastWriteTimeUtc(Path.Combine(project, "Footage"), new DateTime(2026, 1, day, 0, 0, 0, DateTimeKind.Utc));
            Directory.SetLastWriteTimeUtc(project, new DateTime(2026, 1, day, 0, 0, 0, DateTimeKind.Utc));
        }

        Assert.Equal(["Owl", "Isshin", "Genichiro"], ProjectLibrary.GetChoices(_settings, "Sekiro").Select(p => p.Name));

        _library.AddFile(Folder + "Footage/2026-01-02 10-00-00.mp4");

        Assert.Equal(["Genichiro", "Owl", "Isshin"], ProjectLibrary.GetChoices(_settings, "Sekiro").Select(p => p.Name));
    }

    [Fact]
    public void Counts_every_change_to_a_project_as_use()
    {
        var export = _library.AddFile(Folder + "Export.mov");
        AssertCountsAsUse(() => ProjectEditor.SetState(Project, ProjectState.Editing));
        AssertCountsAsUse(() => ProjectEditor.SetNotes(Project, "Music"));
        AssertCountsAsUse(() => _library.AddFile(Folder + "Export.jpg"));
        AssertCountsAsUse(() => File.WriteAllBytes(export, [1, 2]));
        AssertCountsAsUse(() => FolderActivity.MarkUsed(Path.Combine(Project.Folder, "Footage")));

        MakeOld();
        ProjectLibrary.Rename(_settings, Project, "Renamed");
        Assert.True(ProjectLibrary.GetProject(_settings, "Sekiro", "Renamed").LastUsed > DateTime.UtcNow.AddMinutes(-5));
    }

    private void AssertCountsAsUse(Action change)
    {
        MakeOld();
        Assert.True(Project.LastUsed < DateTime.UtcNow.AddYears(-1));

        change();
        Assert.True(Project.LastUsed > DateTime.UtcNow.AddMinutes(-5));
    }

    private void MakeOld()
    {
        var date = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var file in Directory.GetFiles(Project.Folder))
            File.SetLastWriteTimeUtc(file, date);

        Directory.SetLastWriteTimeUtc(Path.Combine(Project.Folder, "Footage"), date);
        Directory.SetLastWriteTimeUtc(Project.Folder, date);
    }

    [Fact]
    public void Waits_until_an_export_is_finished()
    {
        var file = _library.AddFile(Folder + "Unfinished.mov");
        using (new FileStream(file, FileMode.Open, FileAccess.Write, FileShare.Read))
        {
            var exporting = Project.Videos.Single(v => v.Name == "Unfinished");
            Assert.Equal((true, VideoStatus.Planned), (exporting.IsExporting, exporting.Status));
            Assert.True(Project.IsExporting);
        }

        var finished = Project.Videos.Single(v => v.Name == "Unfinished");
        Assert.Equal((false, VideoStatus.Exported), (finished.IsExporting, finished.Status));
    }

    [Fact]
    public async Task Sends_footage_back_to_the_inbox()
    {
        var sorter = new ClipSorter(new FakeRecycleBin(_library.Path), new TransferQueue(new FileMover()));

        sorter.MoveToInbox(_settings, [Project.Footage.Single()]);
        Assert.Empty(Project.Footage);
        Assert.Equal("2026-01-01 10-00-00.mp4", Assert.Single(InboxScanner.ScanLibrary(_library.Path, "Raw", "Projects")).FileName);

        await sorter.UndoAsync();
        Assert.Single(Project.Footage);
    }
}
