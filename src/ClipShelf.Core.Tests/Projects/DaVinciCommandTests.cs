using ClipShelf.Core.Clips;
using ClipShelf.Core.Projects;

namespace ClipShelf.Core.Tests.Projects;

public sealed class DaVinciCommandTests
{
    private static Project CreateProject(string name, params string[] clips) => new(
        "Sekiro",
        name,
        @"C:\Library\Sekiro",
        null,
        new ProjectData(),
        [],
        clips.Select((path, index) => new Recording(path, "Sekiro", new DateTime(2026, 1, 10 - index), 3)).ToArray(),
        DateTime.UtcNow,
        null);

    [Fact]
    public void Is_a_single_line_with_the_oldest_clip_first()
    {
        var command = DaVinciCommand.Create(CreateProject("Genichiro", @"C:\Prüfung\new.mp4", @"\\server\share\old.mp4"), "60");

        Assert.DoesNotContain('\n', command);
        Assert.Contains("""local game, name, clips = "Sekiro", "Genichiro", {"\\\\server\\share\\old.mp4", "C:\\Prüfung\\new.mp4"};""", command);
        Assert.Contains("local rate = \"60\";", command);
    }

    [Fact]
    public void Escapes_names_so_they_cannot_change_the_command() =>
        Assert.Contains("""name, clips = "Sekiro", "a\") os.exit() --\\", {};""", DaVinciCommand.Create(CreateProject("""a") os.exit() --\"""), null));

    [Theory]
    [InlineData(60d, "60")]
    [InlineData(59.94, "59.94")]
    [InlineData(29.97, "29.97")]
    [InlineData(23.976, "23.976")]
    [InlineData(144d, null)]
    [InlineData(null, null)]
    public void Uses_a_frame_rate_that_DaVinci_offers(double? clip, string? expected) =>
        Assert.Equal(expected, DaVinciCommand.FindSupportedFrameRate(clip));
}
