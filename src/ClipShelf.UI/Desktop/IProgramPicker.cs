namespace ClipShelf.UI.Desktop;

public interface IProgramPicker
{
    Task<string?> PickProgramAsync(string title, string? currentPath);
}
