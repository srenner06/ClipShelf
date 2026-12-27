using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Library;

public sealed record LibrarySummary(int Games, int GamesWithInbox, int UnsortedClips)
{
    public static LibrarySummary Load(string libraryFolder, string inboxFolderName, string projectsFolderName)
    {
        var games = new DirectoryInfo(libraryFolder).GetDirectories().Where(f => GameLibrary.IsGameFolder(f, projectsFolderName)).ToArray();
        return new LibrarySummary(
            games.Length,
            games.Count(game => Directory.Exists(Path.Combine(game.FullName, inboxFolderName))),
            InboxScanner.ScanLibrary(libraryFolder, inboxFolderName, projectsFolderName).Count);
    }
}
