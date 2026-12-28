using ClipShelf.Core.Clips;
using ClipShelf.Core.Files;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Clips;

public sealed class ClipImporterTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly TemporaryFolder _elsewhere = new();
    private readonly TransferQueue _transfers = new(new FileMover());
    private readonly ClipSorter _sorter;
    private readonly ClipImporter _importer;
    private readonly ClipShelfSettings _settings;

    public ClipImporterTests()
    {
        _sorter = new ClipSorter(new FakeRecycleBin(_elsewhere.Path), _transfers);
        _importer = new ClipImporter(_sorter, _transfers);
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
        Directory.CreateDirectory(Path.Combine(_library.Path, "Sekiro", "Projects", "Boss", "Footage"));
    }

    public void Dispose()
    {
        _transfers.StopAsync().Wait(TimeSpan.FromSeconds(10));
        _library.Dispose();
        _elsewhere.Dispose();
    }

    private Project Project => ProjectLibrary.GetProject(_settings, "Sekiro", "Boss");

    private Task WaitAsync() => Task.WhenAll(_transfers.Active.Select(t => t.Completion)).WaitAsync(TimeSpan.FromSeconds(10));

    private IReadOnlyList<Recording> AddVideos(params string[] names) =>
        ClipImporter.FindVideos(names.Select(n => _elsewhere.AddFile(n, size: 3)).ToArray());

    [Fact]
    public void Finds_videos_in_files_and_folders()
    {
        _elsewhere.AddFile("folder/a.mp4");
        _elsewhere.AddFile("folder/deeper/b.mkv");
        _elsewhere.AddFile("folder/notes.txt");

        var videos = ClipImporter.FindVideos([Path.Combine(_elsewhere.Path, "folder"), _elsewhere.AddFile("c.mov"), _elsewhere.AddFile("d.txt")]);

        Assert.Equal(["a.mp4", "b.mkv", "c.mov"], videos.Select(v => v.FileName).Order());
        Assert.Throws<SortException>(() => ClipImporter.FindVideos([_elsewhere.AddFile("d.txt")]));
    }

    [Fact]
    public async Task Moves_videos_to_the_inbox_and_puts_them_back()
    {
        var videos = AddVideos("a.mp4", "b.mp4");

        _importer.AddToInbox(_settings, videos, keepsOriginals: false);

        Assert.Equal(2, InboxScanner.Scan(_settings).Count(c => !c.HasGame));
        Assert.DoesNotContain(videos, v => File.Exists(v.FullPath));
        await _sorter.UndoAsync();
        Assert.All(videos, v => Assert.True(File.Exists(v.FullPath)));
    }

    [Fact]
    public async Task Copies_are_independent_of_the_original()
    {
        var video = AddVideos("a.mp4").Single();

        _importer.AddToInbox(_settings, [video], keepsOriginals: true);
        await WaitAsync();
        File.WriteAllText(video.FullPath, "changed");

        Assert.Equal(3, Assert.Single(InboxScanner.Scan(_settings)).SizeInBytes);
        Assert.Empty(_transfers.Failed);
    }

    [Fact]
    public async Task Undo_removes_copies_and_keeps_the_originals()
    {
        var videos = AddVideos("a.mp4", "b.mp4");

        _importer.AddToInbox(_settings, videos, keepsOriginals: true);
        await WaitAsync();
        var clips = await _sorter.UndoAsync();

        Assert.Equal(2, clips.Count(c => c.IsCopy));
        Assert.Empty(InboxScanner.Scan(_settings));
        Assert.All(videos, v => Assert.True(File.Exists(v.FullPath)));
        Assert.Empty(_sorter.LastSorted);
    }

    [Fact]
    public async Task Undo_keeps_a_copy_without_its_original()
    {
        var video = AddVideos("a.mp4").Single();
        _importer.AddToInbox(_settings, [video], keepsOriginals: true);
        await WaitAsync();
        File.Delete(video.FullPath);

        await Assert.ThrowsAsync<SortException>(() => _sorter.UndoAsync());

        Assert.Single(InboxScanner.Scan(_settings));
        Assert.Empty(_sorter.LastSorted);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Undo_takes_a_finished_video_out_of_the_project(bool keepsOriginals)
    {
        var video = AddVideos("Final cut.mp4").Single();
        _importer.AddExports(_settings, Project, [video], keepsOriginals);
        await WaitAsync();

        await _sorter.UndoAsync(_sorter.LastSorted.Single().Batch);
        await WaitAsync();

        Assert.Empty(Project.Videos);
        Assert.True(File.Exists(video.FullPath));
    }

    [Fact]
    public void Refuses_clips_that_are_already_in_the_library()
    {
        var clip = ClipImporter.FindVideos([_library.AddFile("Sekiro/Raw/a.mp4")]);

        Assert.Throws<SortException>(() => _importer.AddToInbox(_settings, clip, keepsOriginals: true));
        Assert.Throws<SortException>(() => _importer.AddToInbox(_settings, clip, keepsOriginals: false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Adds_footage_to_a_project(bool keepsOriginals)
    {
        var video = AddVideos("a.mp4").Single();

        _importer.AddFootage(_settings, Project, [video], keepsOriginals);
        await WaitAsync();

        Assert.Equal("a.mp4", Assert.Single(Project.Footage).FileName);
        Assert.Equal(keepsOriginals, File.Exists(video.FullPath));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Adds_a_finished_video_to_a_project(bool keepsOriginals)
    {
        var video = AddVideos("Final cut.mp4").Single();

        _importer.AddExports(_settings, Project, [video], keepsOriginals);
        await WaitAsync();

        Assert.Equal("Final cut", Assert.Single(Project.Videos).Name);
        Assert.Equal(keepsOriginals, File.Exists(video.FullPath));
    }

    [Fact]
    public async Task Adds_nothing_when_one_name_is_taken()
    {
        _library.AddFile("Sekiro/Projects/Boss/Footage/b.mp4");
        _library.AddFile("Sekiro/Projects/Boss/Final cut.mp4");
        var videos = AddVideos("a.mp4", "b.mp4");
        var sameNames = AddVideos("one/c.mp4", "two/c.mp4");

        Assert.Throws<SortException>(() => _importer.AddFootage(_settings, Project, videos, keepsOriginals: false));
        Assert.Throws<SortException>(() => _importer.AddFootage(_settings, Project, sameNames, keepsOriginals: true));
        Assert.Throws<SortException>(() => _importer.AddExports(_settings, Project, AddVideos("Final cut.mkv"), keepsOriginals: true));

        await WaitAsync();
        Assert.Single(Project.Footage);
        Assert.Single(Project.Videos);
        Assert.All(videos, v => Assert.True(File.Exists(v.FullPath)));
    }

    [Fact]
    public void Plans_only_the_videos_that_can_be_added()
    {
        var known = _library.AddFile("Sekiro/Raw/known.mp4");
        _library.AddFile("Sekiro/Projects/Boss/Footage/b.mp4");
        _library.AddFile("Sekiro/Projects/Boss/Final cut.mp4");
        var videos = AddVideos("a.mp4", "b.mp4", "one/c.mp4", "two/c.mp4", "Final cut.mkv");

        var inbox = _importer.PlanInbox(_settings, videos.Concat(ClipImporter.FindVideos([known])).ToArray());
        var footage = _importer.PlanFootage(_settings, Project, videos);
        var exports = _importer.PlanExports(_settings, Project, videos);

        Assert.Equal(["Final cut.mkv", "a.mp4", "b.mp4"], inbox.Videos.Select(v => v.FileName).Order(StringComparer.Ordinal));
        Assert.Equal(["Final cut.mkv", "a.mp4"], footage.Videos.Select(v => v.FileName).Order(StringComparer.Ordinal));
        Assert.Equal(["a.mp4", "b.mp4"], exports.Videos.Select(v => v.FileName).Order(StringComparer.Ordinal));
        Assert.All([inbox, footage, exports], p => Assert.Equal(2, p.Problems.Count));
    }

    [Fact]
    public void Says_where_a_recording_already_is()
    {
        var settings = _settings with { ArchiveFolder = Path.Combine(_elsewhere.Path, "archive") };
        var videos = AddVideos("used.mp4", "renamed.mp4", "new.mp4", "unused.mp4", "archived.mp4", "same name.mp4");
        for (var i = 0; i < videos.Count; i++)
        {
            File.WriteAllBytes(videos[i].FullPath, new byte[100 + i]);
            File.SetLastWriteTimeUtc(videos[i].FullPath, new DateTime(2026, 7, 5 + i, 18, 0, 0, DateTimeKind.Utc));
        }

        CopyTo("Projects/Boss/Footage/used.mp4", "used.mp4");
        CopyTo("Raw/boss.mp4", "renamed.mp4");
        CopyTo("Unused/unused.mp4", "unused.mp4");
        _library.AddFile("Sekiro/Raw/same name.mp4", size: 7);
        _elsewhere.AddFile("archive/Sekiro/folder.txt");
        File.Copy(Path.Combine(_elsewhere.Path, "archived.mp4"), Path.Combine(_elsewhere.Path, "archive", "Sekiro", "archived.mp4"));

        var plan = _importer.PlanInbox(settings, ClipImporter.FindVideos(videos.Select(v => v.FullPath).ToArray()));

        Assert.Equal(6, plan.Videos.Count);
        Assert.Equal(4, plan.KnownVideos.Count);
        Assert.Contains(plan.KnownVideos, k => k.Contains("used.mp4") && k.Contains("Boss") && k.Contains("Sekiro"));
        Assert.Contains(plan.KnownVideos, k => k.Contains("renamed.mp4") && k.Contains("boss.mp4"));
        Assert.DoesNotContain(plan.KnownVideos, k => k.Contains("new.mp4") || k.Contains("same name.mp4"));

        void CopyTo(string relativePath, string name)
        {
            var targetPath = Path.Combine(_library.Path, "Sekiro", relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            File.Copy(Path.Combine(_elsewhere.Path, name), targetPath);
        }
    }

    [Fact]
    public void Says_right_away_when_nothing_can_be_added()
    {
        var known = ClipImporter.FindVideos([_library.AddFile("Sekiro/Raw/a.mp4"), _library.AddFile("Sekiro/Raw/b.mp4")]);

        Assert.Throws<SortException>(() => _importer.PlanInbox(_settings, known));
        Assert.Throws<SortException>(() => _importer.PlanInbox(_settings, known.Take(1).ToArray()));
    }

    [Fact]
    public async Task Only_copies_archived_footage_of_a_project()
    {
        var video = AddVideos("a.mp4").Single();
        FootageArchive.Link(_settings, Project, [video.FullPath]);
        Directory.CreateDirectory(Path.Combine(_library.Path, "Sekiro", "Projects", "Other"));
        var otherProject = ProjectLibrary.GetProject(_settings, "Sekiro", "Other");

        Assert.NotNull(_importer.PlanFootage(_settings, otherProject, [video]).MoveProblem);
        Assert.Throws<SortException>(() => _importer.AddFootage(_settings, otherProject, [video], keepsOriginals: false));
        _importer.AddFootage(_settings, otherProject, [video], keepsOriginals: true);
        await WaitAsync();

        Assert.True(File.Exists(video.FullPath));
        Assert.Single(ProjectLibrary.GetProject(_settings, "Sekiro", "Other").Footage);
    }
}
