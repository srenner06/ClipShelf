using ClipShelf.Core.Library;
using ClipShelf.Core.Projects;
using ClipShelf.Core.Settings;
using ClipShelf.Core.Tests.Helpers;

namespace ClipShelf.Core.Tests.Library;

public sealed class LibraryOverviewTests : IDisposable
{
    private readonly TemporaryFolder _library = new();
    private readonly ClipShelfSettings _settings;

    public LibraryOverviewTests()
    {
        _settings = new ClipShelfSettings { LibraryFolder = _library.Path };
    }

    private LibraryOverview Overview => LibraryOverview.Load(_settings);

    public void Dispose() => _library.Dispose();

    private Project AddProject(string game, string name, int usedDaysAgo, params string[] files)
    {
        _library.AddFile($"{game}/Projects/{name}/Footage/clip.mp4");
        foreach (var file in files)
            _library.AddFile($"{game}/Projects/{name}/{file}");

        Touch(game, name, usedDaysAgo);
        return ProjectLibrary.GetProject(_settings, game, name);
    }

    private void Touch(string game, string name, int usedDaysAgo)
    {
        var folder = Path.Combine(_library.Path, game, "Projects", name);
        var date = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc).AddDays(-usedDaysAgo);
        foreach (var file in Directory.GetFiles(folder))
            File.SetLastWriteTimeUtc(file, date);

        Directory.SetLastWriteTimeUtc(folder, date);
        Directory.SetLastWriteTimeUtc(Path.Combine(folder, "Footage"), date);
    }

    [Fact]
    public void Lists_games_with_unsorted_clips()
    {
        _library.AddFile("Sekiro/Raw/a.mp4");
        _library.AddFile("Sekiro/Raw/b.mp4");
        _library.AddFile("2026-01-01 10-00-00.mp4");
        AddProject("Cuphead", "Insta Death", 1);

        Assert.Equal([("", 1), ("Sekiro", 2)], Overview.ClipsToSort.Select(c => (c.Game, c.Count)));
    }

    [Fact]
    public void Lists_projects_to_edit_with_started_ones_first()
    {
        AddProject("Sekiro", "Old", 3);
        AddProject("Cuphead", "New", 1);
        ProjectEditor.SetState(AddProject("Sekiro", "Started", 9), ProjectState.Editing);
        Touch("Sekiro", "Started", 9);
        ProjectEditor.SetState(AddProject("Sekiro", "Paused", 0), ProjectState.OnHold);
        AddProject("Sekiro", "Done", 0, "Done.mov");

        Assert.Equal(["Started", "New", "Old"], Overview.ProjectsToEdit.Select(p => p.Name));
    }

    [Fact]
    public void Lists_exported_videos_chosen_for_upload()
    {
        var fight = AddProject("Sekiro", "Genichiro", 1, "2026-01-01 10-00-00.mov", "2026-01-02 10-00-00.mov", "Private.mov", "Uploaded.mov");
        foreach (var video in fight.Videos.Where(v => v.Name != "Private"))
            ProjectEditor.SetUploadToYouTube(fight, video, true);

        ProjectEditor.SetYouTubeLink(fight, fight.Videos.Single(v => v.Name == "Uploaded"), "youtu.be/abc");
        ProjectEditor.AddVideo(ProjectLibrary.GetProject(_settings, "Sekiro", "Genichiro"), "Planned");
        var paused = AddProject("Sekiro", "Paused", 0, "Paused.mov");
        ProjectEditor.SetUploadToYouTube(paused, paused.Videos.Single(), true);
        ProjectEditor.SetState(paused, ProjectState.OnHold);

        Assert.Equal(["2026-01-02 10-00-00", "2026-01-01 10-00-00"], Overview.VideosToUpload.Select(v => v.Video.Name));
        Assert.All(Overview.VideosToUpload, v => Assert.Equal("Genichiro", v.Project.Name));
    }

    [Fact]
    public void Lists_all_projects_by_last_use_and_reports_damaged_ones()
    {
        AddProject("Sekiro", "Genichiro", 2);
        AddProject("Cuphead", "Insta Death", 1);
        var damaged = AddProject("Smash", "Mario", 0);
        File.WriteAllText(Path.Combine(damaged.Folder, "project.json"), "{");
        Touch("Smash", "Mario", 0);

        Assert.Equal(["Mario", "Insta Death", "Genichiro"], Overview.RecentProjects.Select(p => p.Name));
        Assert.Equal("Mario", Assert.Single(Overview.DamagedProjects).Name);
    }
}
