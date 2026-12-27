namespace ClipShelf.Core.Errors;

public sealed record ErrorFrame(string Type, string Method, string? FileName, int Line);
