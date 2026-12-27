namespace ClipShelf.Core.Errors;

public sealed record ErrorCause(string Type, string Message, IReadOnlyList<ErrorFrame> Frames);
