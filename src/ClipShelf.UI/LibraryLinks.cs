namespace ClipShelf.UI;

internal static class LibraryLinks
{
    public const string Library = "/library";

    public const string Board = "/library/board";

    public const string AllClips = "/inbox";

    public static string Inbox(string game) => $"{AllClips}?game={Uri.EscapeDataString(game)}";

    public static string Game(string game) => $"/library/game?name={Uri.EscapeDataString(game)}";

    public static string Project(string game, string project) =>
        $"/library/project?game={Uri.EscapeDataString(game)}&name={Uri.EscapeDataString(project)}";
}
