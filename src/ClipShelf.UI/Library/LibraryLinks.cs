namespace ClipShelf.UI.Library;

internal static class LibraryLinks
{
    public const string Games = "/games";

    public const string Storage = "/games/storage";

    public const string Projects = "/projects";

    public const string Board = "/projects/board";

    public const string WhatsNew = "/whats-new";

    public const string ProjectPage = "/project";

    public const string AllClips = "/inbox";

    public static bool IsProjectPage(string uri) => new Uri(uri).AbsolutePath == ProjectPage;

    public static bool IsWhatsNew(string uri) => new Uri(uri).AbsolutePath == WhatsNew;

    public static string Inbox(string game) => $"{AllClips}?game={Uri.EscapeDataString(game)}";

    public static string Game(string game) => $"{Games}/game?name={Uri.EscapeDataString(game)}";

    public static string Project(string game, string project) =>
        $"{ProjectPage}?game={Uri.EscapeDataString(game)}&name={Uri.EscapeDataString(project)}";
}
