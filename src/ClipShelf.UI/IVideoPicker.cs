namespace ClipShelf.UI;

public interface IVideoPicker
{
    Task<IReadOnlyList<string>> PickVideosAsync(string title, string? folder);
}
