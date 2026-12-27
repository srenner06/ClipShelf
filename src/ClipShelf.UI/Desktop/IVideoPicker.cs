namespace ClipShelf.UI.Desktop;

public interface IVideoPicker
{
    Task<IReadOnlyList<string>> PickVideosAsync(string title, string? folder);
}
