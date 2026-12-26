namespace ClipShelf.UI;

public interface IProgramPicker
{
    Task<string?> PickProgramAsync(string title, string? currentPath);
}
