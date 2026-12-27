using ClipShelf.Core.Clips;

namespace ClipShelf.Core.Library;

public sealed record LibrarySummary(int Games, int GamesWithInbox, int UnsortedClips)
{
    public static LibrarySummary Load(string libraryFolder, string inboxFolderName)
    {
        var games = Directory.GetDirectories(libraryFolder);
        return new LibrarySummary(
            games.Length,
            games.Count(game => Directory.Exists(Path.Combine(game, inboxFolderName))),
            InboxScanner.Scan(libraryFolder, inboxFolderName).Count);
    }
}
