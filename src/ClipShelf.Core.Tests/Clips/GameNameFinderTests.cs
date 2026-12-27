using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Tests.Clips;

public sealed class GameNameFinderTests
{
    private static readonly string[] Games = ["Hades", "Hollow Knight", "Hollow Knight Silksong", "Assassin's Creed"];

    [Theory]
    [InlineData("Elden Ring 2026-12-26 10-00-00.mp4", "Elden Ring")]
    [InlineData("Elden Ring 2026.12.26 - 10.00.00.02.DVR.mp4", "Elden Ring")]
    [InlineData("ELDEN RING™ 12_26_2026 10_00_00 AM.mp4", "ELDEN RING")]
    [InlineData("Elden Ring 26.12.2026 10-00-00.mp4", "Elden Ring")]
    [InlineData("Elden_Ring_2026.12.26-10.00.mp4", "Elden Ring")]
    [InlineData("Elden Ring_replay_2026.12.26-10.00.mp4", "Elden Ring")]
    [InlineData("Elden Ring - Replay 2026-12-26 10-00-00.mp4", "Elden Ring")]
    [InlineData("Elden Ring 20261226100000.mp4", "Elden Ring")]
    [InlineData("Counter-Strike 2 2026-12-26 10-00-00.mp4", "Counter-Strike 2")]
    [InlineData("Cyberpunk 2077 2026-12-26 10-00-00.mp4", "Cyberpunk 2077")]
    [InlineData("Battlefield 2042 10.01.2026 10-00-00.mp4", "Battlefield 2042")]
    [InlineData("Desktop Dungeons 2026-12-26 10-00-00.mp4", "Desktop Dungeons")]
    public void Takes_a_new_game_from_the_text_before_the_date(string fileName, string expected) =>
        Assert.Equal(expected, GameNameFinder.Find(fileName, Games));

    [Theory]
    [InlineData("HADES 2026-12-26 10-00-00.mp4", "Hades")]
    [InlineData("hollow_knight-silksong_2026.12.26-10.00.mp4", "Hollow Knight Silksong")]
    [InlineData("HollowKnight 2026-12-26 10-00-00.mp4", "Hollow Knight")]
    [InlineData("Assassins Creed 2026-12-26 10-00-00.mp4", "Assassin's Creed")]
    [InlineData("Replay 2026-12-26 10-00-00 - Hades.mp4", "Hades")]
    [InlineData("2026.12.26_10-00-00_Hollow Knight Silksong.mp4", "Hollow Knight Silksong")]
    [InlineData("best hades run.mp4", "Hades")]
    public void Finds_an_existing_game(string fileName, string expected) =>
        Assert.Equal(expected, GameNameFinder.Find(fileName, Games));

    [Fact]
    public void Does_not_mistake_a_sequel_for_an_existing_game() =>
        Assert.Equal("Hades 2", GameNameFinder.Find("Hades 2 2026-12-26 10-00-00.mp4", Games));

    [Theory]
    [InlineData("2026-12-26 10-00-00.mp4")]
    [InlineData("2026-12-26 10-00-00 (2).mp4")]
    [InlineData("2026-12-26 10-00-00 boss.mp4")]
    [InlineData("Replay 2026-12-26 10-00-00.mp4")]
    [InlineData("unknown_2025.08.17-22.14.mp4")]
    [InlineData("Replay_2026-12-26_10-00-00_trimmed.mp4")]
    [InlineData("Desktop 2026.12.26 - 10.00.00.02.DVR.mp4")]
    [InlineData("Desktop - Replay 2026-12-26 10-00-00.mp4")]
    [InlineData("01 2026-12-26 10-00-00.mp4")]
    [InlineData("shades of a boss fight.mp4")]
    public void Finds_nothing_without_a_name(string fileName) => Assert.Null(GameNameFinder.Find(fileName, Games));
}
