namespace ClipShelf.Core.Errors;

public sealed record ErrorFeedback(string Comment, bool IsBlocking);
