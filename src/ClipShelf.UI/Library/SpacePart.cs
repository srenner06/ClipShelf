using ClipShelf.Core.Storage;

namespace ClipShelf.UI.Library;

internal sealed record SpacePart(string Kind, string Name, long Size)
{
    public string Text => $"{Name}: {Format.FileSize(Size)}";

    public static IReadOnlyList<SpacePart> GetParts(params IReadOnlyList<GameSpace> games) =>
        new SpacePart[]
        {
            new("new", Texts.NewRecordings, games.Sum(g => g.NewRecordings)),
            new("footage", Texts.Footage, games.Sum(g => g.Footage)),
            new("videos", Texts.Videos, games.Sum(g => g.Videos)),
            new("unused", Texts.UnusedClipsTitle, games.Sum(g => g.UnusedClips)),
            new("other", Texts.OtherFiles, games.Sum(g => g.OtherFiles)),
        }
        .Where(p => p.Size > 0)
        .ToArray();
}
